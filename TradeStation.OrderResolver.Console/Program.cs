using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Config;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using Cmd = System.Console;

namespace TradeStation.OrderResolver.Console
{
    class Program
    {
        static ITradeStationApiClient _tradeStationApiClient;
        static ITokenService _tokenService;
        static ILoggerFactory _loggerFactory;
        static SystemOptions _systemOptions;
        static TradeStationApiClientOptions _tradeStationApiOptions;
        static ConnectionStrings _connectionStrings;
        static TradeCoordinatorRepository _tradeCoordinatorRepository;

        static async Task Main(string[] args)
        {
            InitializeServices();

            var liveOrSim = _tradeStationApiOptions.IsSimAccount ? "Sim" : "Live";
            Cmd.WriteLine($"TradeStation Order Resolver ({liveOrSim})");
            Cmd.WriteLine("==================================");
            Cmd.WriteLine();

            try
            {
                var authToken = await GetAuthTokenAsync();
                if (string.IsNullOrEmpty(authToken))
                {
                    LaunchTradeStationLoginPage(_tradeStationApiOptions.AccountId, _tradeStationApiOptions.AuthRedirectUrl);
                    return;
                }
                else
                {
                    Cmd.WriteLine($"Auth token refreshed for {_tradeStationApiOptions.AccountId}.");
                    Cmd.WriteLine();
                }

                Cmd.Write("[E]quities or [F]utures? ");
                var assetTypeInput = Cmd.ReadLine();
                Cmd.WriteLine();
                var assetType = assetTypeInput.ToUpper() == "F" ? TradeAssetType.Future : TradeAssetType.Equity;                

                // get account
                Cmd.WriteLine("Fetching trade account...");
                var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                var accountType = assetType == TradeAssetType.Future ? AccountType.Futures : AccountType.Margin;
                var account = accounts?.FirstOrDefault(acct => acct.Type == accountType && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                if (account is null)
                {
                    Cmd.WriteLine($"No valid {accountType} account found for {_tradeStationApiOptions.AccountId}. Exiting.");
                    return;
                }

                // get recent account orders
                var ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(30);
                Cmd.WriteLine($"Fetching all orders since {ordersFromDate.ToShortDateString()}...");                
                var allOrders = await _tradeStationApiClient.GetAccountOrdersAsync(account, ordersFromDate, authToken);

                // get all current equities or futures positions
                Cmd.WriteLine("Fetching open positions...");
                var positions = (await _tradeStationApiClient.GetAccountPositionsAsync(account, authToken))
                    .Where(pos => pos.AssetType == (assetType == TradeAssetType.Future ? AssetType.FU : AssetType.EQ))
                    .OrderBy(pos => pos.Symbol);

                Cmd.WriteLine("Fetching quotes...");
                var symbols = positions.Select(position => position.Symbol).ToArray();
                var quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, authToken);

                int unableToProcessCount = 0;
                var exitOrders = new List<GroupOrderRequest>();
                var atLeastOneLastOrderFilleDateUpdated = false;

                Cmd.WriteLine("Resolving missing orders...");
                foreach (var position in positions)
                {
                    Cmd.WriteLine();

                    // try to get most recent order that matches the current position
                    var tradeAction = position.LongShort == PositionType.Long ? TradeActionTypeEx.Buy :
                        (assetType == TradeAssetType.Future ? TradeActionTypeEx.Sell : TradeActionTypeEx.SellShort);

                    var originalOrder = allOrders
                        .Where(order => order.Symbol.Equals(position.Symbol, StringComparison.InvariantCultureIgnoreCase) &&
                            order.Status == OrderStatusType.FLL && order.Type == tradeAction)
                        .OrderByDescending(order => order.FilledCanceled.Value)
                        .FirstOrDefault();

                    if (originalOrder is null)
                    {
                        Cmd.WriteLine($"No {tradeAction} order found for {position.Symbol}, can't create stop and target exit orders. Skipping this symbol.");
                        ++unableToProcessCount;
                        continue;
                    }

                    // optionally reset the [OrderStatus].[LastOrderFilled] column                
                    if (_systemOptions.EnforceLastFilledDate)
                    {
                        var orderStatusTradeCoordinatorItems = await _tradeCoordinatorRepository.GetOrderStatusTradeCoordinatorItemsAsync(
                            _tradeStationApiOptions.AccountId, CancellationToken.None);

                        var orderStatusTradeCoordinatorItem = orderStatusTradeCoordinatorItems.SingleOrDefault(tci => tci.Symbol == position.Symbol);
                        if (orderStatusTradeCoordinatorItem != null)
                        {
                            string lastFilledDateValue = null;
                            if (orderStatusTradeCoordinatorItem.LastFilledDate.HasValue)
                            {
                                // only prompt for update if the two values differ by more than a minute
                                var lastFilledDate = orderStatusTradeCoordinatorItem.LastFilledDate.Value.UtcDateTime;
                                if (!lastFilledDate.EqualWithinRange(originalOrder.FilledCanceled.Value, TimeSpan.FromMinutes(1)))
                                {
                                    lastFilledDateValue = $"{lastFilledDate.ToShortDateString()} {lastFilledDate.ToShortTimeString()} UTC";
                                }
                            }
                            else
                            {
                                lastFilledDateValue = "NULL";
                            }

                            if (lastFilledDateValue != null)
                            {
                                Cmd.Write($"Replace {position.Symbol} [LastFilledDate] value of \"{lastFilledDateValue}\" with \"{originalOrder.FilledCanceled.Value} UTC\" (Y/N)? ");
                                var updateLastFilledDate = Cmd.ReadLine();
                                if (updateLastFilledDate.ToUpper() == "Y")
                                {
                                    await _tradeCoordinatorRepository.UpdateLastFilledDateAsync(
                                       _tradeStationApiOptions.AccountId, position.Symbol, originalOrder.FilledCanceled.Value, CancellationToken.None);
                                    atLeastOneLastOrderFilleDateUpdated = true;
                                }
                            }
                        }
                    }

                    // get any open orders (typically exit and stop limits)   
                    var exitOrderTradeAction = position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell :
                        (assetType == TradeAssetType.Future ? TradeActionTypeEx.Buy : TradeActionTypeEx.BuyToCover);
                    
                    var openExitOrders = allOrders.Where(order => order.Symbol.Equals(position.Symbol, StringComparison.InvariantCultureIgnoreCase) &&
                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                         order.Type == exitOrderTradeAction);

                    // check to see if the target limit price is on the right side of the current price
                    var targetLimitOrder = openExitOrders.FirstOrDefault(order => order.Legs.First().OrderType == OrderTypeEx.Limit);
                    if (targetLimitOrder != null)
                    {
                        var quote = quotes.SingleOrDefault(quote => quote.Symbol == targetLimitOrder.Symbol);
                        if (position.LongShort == PositionType.Long)
                        {
                            if (targetLimitOrder.LimitPrice < quote.Last)
                            {
                                Cmd.Write($"{position.Symbol} {position.LongShort} position has a target limit price (${targetLimitOrder.LimitPriceText}) that is lower than current price (${quote.LastPriceDisplay}). Press enter to acknowledge. ");
                                Cmd.ReadLine();
                                targetLimitOrder = null;
                            }
                        }
                        else
                        {
                            if (targetLimitOrder.LimitPrice > quote.Last)
                            {
                                Cmd.Write($"{position.Symbol} {position.LongShort} position has a target limit price (${targetLimitOrder.LimitPriceText}) that is higher than current price (${quote.LastPriceDisplay}). Press enter to acknowledge. ");
                                Cmd.ReadLine();
                                targetLimitOrder = null;
                            }
                        }
                    }
                    else
                    {
                        Cmd.WriteLine($"{position.Symbol} {position.LongShort} position is missing a target limit order.");
                    }

                    // check to see if the stop market price is on the right side of the current price
                    var stopMarketOrder = openExitOrders.FirstOrDefault(order => order.Legs.First().OrderType == OrderTypeEx.StopMarket);
                    if (stopMarketOrder != null)
                    {
                        var quote = quotes.SingleOrDefault(quote => quote.Symbol == stopMarketOrder.Symbol);
                        if (position.LongShort == PositionType.Long)
                        {
                            if (stopMarketOrder.StopPrice > quote.Last)
                            {
                                Cmd.Write($"{position.Symbol} {position.LongShort} position has a stop market price (${stopMarketOrder.StopPriceText}) that is higher than current price (${quote.LastPriceDisplay}). Press enter to acknowledge. ");
                                Cmd.ReadLine();
                                stopMarketOrder = null;
                            }
                        }
                        else
                        {
                            if (stopMarketOrder.StopPrice < quote.Last)
                            {
                                Cmd.Write($"{position.Symbol} {position.LongShort} position has a stop market price (${stopMarketOrder.StopPriceText}) that is lower than current price (${quote.LastPriceDisplay}). Press enter to acknowledge. ");
                                Cmd.ReadLine();
                                stopMarketOrder = null;
                            }
                        }
                    }
                    else
                    {
                        Cmd.WriteLine($"{position.Symbol} {position.LongShort} position is missing a stop market order.");
                    }

                    // check to see if the stop limit price is on the right side of the current price
                    var stopLimitOrder = openExitOrders.FirstOrDefault(order => order.Legs.First().OrderType == OrderTypeEx.StopLimit);
                    if (stopLimitOrder != null)
                    {
                        var quote = quotes.SingleOrDefault(quote => quote.Symbol == stopLimitOrder.Symbol);
                        if (position.LongShort == PositionType.Long)
                        {
                            if (stopLimitOrder.LimitPrice < quote.Last)
                            {
                                Cmd.Write($"{position.Symbol} {position.LongShort} position has a stop limit price (${stopLimitOrder.LimitPriceText}) that is lower than current price (${quote.LastPriceDisplay}). Press enter to acknowledge. ");
                                Cmd.ReadLine();
                                stopLimitOrder = null;
                            }
                        }
                        else
                        {
                            if (stopLimitOrder.LimitPrice > quote.Last)
                            {
                                Cmd.Write($"{position.Symbol} {position.LongShort} position has a stop limit price (${stopLimitOrder.LimitPriceText}) that is higher than current price (${quote.LastPriceDisplay}). Press enter to acknowledge. ");
                                Cmd.ReadLine();
                                stopLimitOrder = null;
                            }
                        }
                    }

                    // if we have exactly two open orders and the quantities match up then this position is good
                    var wrongQuantityOrders = openExitOrders.Any(order => Math.Abs(order.Quantity) != Math.Abs(position.Quantity));
                    if (openExitOrders.Count() == 2 && !wrongQuantityOrders && stopMarketOrder != null && targetLimitOrder != null)
                    {
                        Cmd.WriteLine($"{position.Symbol} already has stop and target exit orders.");
                        continue;
                    }                    

                    // cancel existing orders if they don't add up
                    if (openExitOrders.Any())
                    {
                        if (wrongQuantityOrders) // offer to cancel orders if the order quantity doesn't match the position quantity
                        {
                            Cmd.Write($"{position.Symbol} position currently has {openExitOrders.Count()} open {exitOrderTradeAction} orders, " +
                                $"but the quantity on those orders doesn't match the position quantity of {Math.Abs(position.Quantity)}. " +
                                $"Cancel and send new stop and target exit orders (Y/N)? ");

                            var cancelOrders = Cmd.ReadLine();
                            if (cancelOrders.ToUpper() == "Y")
                            {
                                await CancelOpenOrdersAsync(position.Symbol, openExitOrders, authToken);
                                Cmd.WriteLine();
                            }
                        }
                        else if (openExitOrders.Count() != 2 && (targetLimitOrder is null || stopMarketOrder is null)) // offer to cancel orders if the position doesn't already have exactly two
                        {
                            Cmd.Write($"{position.Symbol} position currently has {openExitOrders.Count()} open {exitOrderTradeAction} orders and has missing or incorrect stop and/or target limit orders. " +
                                $"Cancel and send new stop and target exit orders (Y/N)? ");

                            var cancelOrders = Cmd.ReadLine();
                            if (cancelOrders.ToUpper() == "Y")
                            {
                                await CancelOpenOrdersAsync(position.Symbol, openExitOrders, authToken);
                                Cmd.WriteLine();
                            }
                        }
                    }

                    // offer to cancel any remaining exit orders that are still dangling from partially filled orders 
                    var partiallyFilledExitOrders = allOrders.Where(order => order.Symbol.Equals(position.Symbol, StringComparison.InvariantCultureIgnoreCase) && 
                        (order.Status == OrderStatusType.FLP || order.Status == OrderStatusType.FPR) &&
                         order.Type == exitOrderTradeAction);

                    var partiallyFilledExitOrder = partiallyFilledExitOrders.FirstOrDefault(order => 
                        order.Legs.First().OrderType == OrderTypeEx.StopMarket || order.Legs.First().OrderType == OrderTypeEx.Limit);

                    if (partiallyFilledExitOrder != null && openExitOrders.Any())
                    {
                        Cmd.Write($"{position.Symbol} position has a partially filled {partiallyFilledExitOrder.Legs.First().OrderType} {exitOrderTradeAction} order of " +
                            $"{Math.Abs(partiallyFilledExitOrder.ExecuteQuantity)} shares with {Math.Abs(position.Quantity)} shares still remaining. " +
                            $"Cancel any remaining exit orders and send new stop and target exit orders (Y/N)? ");
                        
                        var cancelOrders = Cmd.ReadLine();
                        if (cancelOrders.ToUpper() == "Y")
                        {
                            await CancelOpenOrdersAsync(position.Symbol, openExitOrders, authToken);
                            Cmd.WriteLine();
                        }
                    }

                    // get the stop and exit prices from TradeDetail table
                    var price = Math.Round(originalOrder.FilledPrice, 2, MidpointRounding.AwayFromZero);
                    var tradeDetailItem = await _tradeCoordinatorRepository.GetTradeDetailItemAsync(position.Symbol, price, CancellationToken.None);
                    if (tradeDetailItem != null)
                    {
                        // if there's already either a stop limit order or a target limit order, use those values instead
                        if (targetLimitOrder != null)
                        {
                            tradeDetailItem.TargetLimit = targetLimitOrder.LimitPrice;
                        }
                        if (stopMarketOrder != null)
                        {
                            tradeDetailItem.StopLimit = stopMarketOrder.StopPrice;
                        }
                    }
                    else
                    {
                        // no trade details found, prompt for stop and target limits
                        tradeDetailItem = new TradeDetailItem { Symbol = position.Symbol };
                        Cmd.WriteLine($"No trade details record found that corresponds to {position.Symbol} and ${price}.");
                        Cmd.Write("Enter a stop limit price: ");
                        tradeDetailItem.StopLimit = double.Parse(Cmd.ReadLine());
                        Cmd.Write("Enter a target limit price: ");
                        tradeDetailItem.TargetLimit = double.Parse(Cmd.ReadLine());
                        Cmd.WriteLine();
                    }

                    // create the stop and exit bracket order
                    var orderAssetType = assetType == TradeAssetType.Future ? AssetType.FU : AssetType.EQ;
                    var orderTradeAction = position.LongShort == PositionType.Long ? TradeActionType.BUY : TradeActionType.SELLSHORT;

                    var exitOrder = CreateExitBracketOrder(tradeDetailItem, orderAssetType, orderTradeAction, Math.Abs(position.Quantity));
                    var stopLimitPrice = exitOrder.Orders.Single(order => order.OrderType == OrderType.StopMarket).StopPrice;
                    var targetLimitPrice = exitOrder.Orders.Single(order => order.OrderType == OrderType.Limit).LimitPrice;
                    Cmd.WriteLine($"Creating stop ({stopLimitPrice}) and target ({targetLimitPrice}) exit orders for {position.Symbol} {position.LongShort} position.");
                    exitOrders.Add(exitOrder);
                }

                Cmd.WriteLine();

                if (_systemOptions.EnforceLastFilledDate && !atLeastOneLastOrderFilleDateUpdated)
                {
                    Cmd.WriteLine("No [LastOrderFilled] values needed updating.");
                    Cmd.WriteLine();
                }

                if (!exitOrders.Any())
                {
                    var unableToProcessMsg = unableToProcessCount > 0 ? $"{unableToProcessCount} symbols could not be processed." : string.Empty;
                    Cmd.WriteLine($"No new exit orders to send. {unableToProcessMsg}");
                    Cmd.WriteLine();
                }
                else
                {
                    Cmd.Write($"Send {exitOrders.Count()} stop and exit orders (Y/N)? ");
                    var sendOrders = Cmd.ReadLine();

                    if (sendOrders.ToUpper() == "Y")
                    {
                        foreach (var exitGroupOrder in exitOrders)
                        {
                            Cmd.WriteLine($"Sending {OrderType.Limit} and {OrderType.StopMarket} orders for {exitGroupOrder.Orders.First().Symbol}...");
                            var orderResponses = await _tradeStationApiClient.SubmitGroupOrderAsync(account, exitGroupOrder, authToken);

                            foreach (var orderResponse in orderResponses)
                            {
                                Cmd.WriteLine($"[{orderResponse.OrderStatus.ToString().ToUpper()}] {orderResponse.Message}");
                            }
                            Cmd.WriteLine();
                        }
                    }
                    else
                    {
                        Cmd.WriteLine();
                    }
                }

                // check for open orders without positions and prompt to cancel them
                Cmd.WriteLine($"Checking for orphaned exit orders without positions...");
                var openOrderSymbols = allOrders.Where(order =>
                    order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON)
                    .Select(order => order.Symbol)
                    .Distinct();

                var openPositionSymbols = positions.Select(pos => pos.Symbol);
                var symbolsWithOpenOrders = openOrderSymbols
                    .Except(openPositionSymbols)
                    .OrderBy(symbol => symbol);

                if (symbolsWithOpenOrders.Any())
                {
                    Cmd.WriteLine();
                    foreach (var symbol in symbolsWithOpenOrders)
                    {
                        var openOrdersForSymbol = allOrders.Where(order => order.Symbol.Equals(symbol, StringComparison.InvariantCultureIgnoreCase) &&
                            (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON));

                        var unfilledLimitOrder = openOrdersForSymbol.FirstOrDefault(order => 
                            order.Legs.First().OrderType == OrderTypeEx.Limit && order.Type == TradeActionTypeEx.Buy); // ASSUMES ONLY LONG STOCK/FUTURES ORDERS!

                        var openExitOrders = openOrdersForSymbol.Where(order => 
                            (order.Legs.First().OrderType == OrderTypeEx.Limit || order.Legs.First().OrderType == OrderTypeEx.StopMarket) && order.Type == TradeActionTypeEx.Sell); // ASSUMES ONLY LONG STOCK/FUTURES ORDERS!

                        if (unfilledLimitOrder != null)
                        {
                            // just a bracket limit order that hasn't filled yet
                            var bracket = openOrdersForSymbol.Count() > 1 ? " bracket" : string.Empty;
                            Cmd.WriteLine($"Found an unfilled {bracket} order to {unfilledLimitOrder.Type} {unfilledLimitOrder.Quantity} shares of {symbol}, skipping.");
                            Cmd.WriteLine();
                            continue;
                        }
                        else if (openExitOrders.Any())
                        {
                            // unusual situation but happens
                            Cmd.Write($"Found {openExitOrders.Count()} open exit orders for {symbol} with no position. Cancel orders (Y/N)? ");
                            var cancelOrders = Cmd.ReadLine();
                            if (cancelOrders.ToUpper() == "Y")
                            {
                                await CancelOpenOrdersAsync(symbol, openExitOrders, authToken);
                                Cmd.WriteLine();
                            }
                            else
                            {
                                Cmd.WriteLine();
                            }
                        }
                    }
                }
                else
                {
                    Cmd.WriteLine("No orphaned exit orders without positions were found.");
                    Cmd.WriteLine();
                }
            }
            catch (Exception ex)
            {
                Cmd.WriteLine();
                Cmd.WriteLine($"ERROR: {ex.Message}");
                Cmd.WriteLine();
            }

            Cmd.Write($"Done. Press Enter to exit. ");
            Cmd.ReadLine();
        }

        static async Task CancelOpenOrdersAsync(string symbol, IEnumerable<AccountOrderResponse> openOrders, string authToken)
        {
            Cmd.WriteLine($"Cancelling open orders for {symbol}...");
            foreach (var openOrder in openOrders)
            {
                var cancelResponse = await _tradeStationApiClient.CancelOrderAsync(openOrder.OrderId, authToken);
                if (cancelResponse.Message == "Not an open order.")
                {
                    Cmd.WriteLine($"[{OrderSuccessStatusType.Ok.ToString().ToUpper()}]");
                }
                else
                {
                    Cmd.WriteLine($"[{cancelResponse.OrderStatus.ToString().ToUpper()}] {cancelResponse.Message}");
                }
            }
            await Task.Delay(1000);
        }      

        static GroupOrderRequest CreateExitBracketOrder(TradeDetailItem tradeDetailItem, AssetType assetType, TradeActionType tradeAction, long quantity)
        {
            if (tradeDetailItem is null)
            {
                throw new ArgumentNullException(nameof(tradeDetailItem));
            }

            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;
            switch (tradeAction)
            {
                case TradeActionType.BUY:
                    limitOrderTradeAction = TradeActionType.SELL;
                    break;

                case TradeActionType.SELLSHORT:
                    limitOrderTradeAction = (assetType == AssetType.FU ? TradeActionType.BUY : TradeActionType.BUYTOCOVER);
                    break;

                default:
                    throw new ArgumentException("Unsupported TradeActionType", nameof(tradeAction));
            }

            var stopLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                StopPrice = tradeDetailItem.StopLimit.ToString(),
                Symbol = tradeDetailItem.Symbol,
                TradeAction = limitOrderTradeAction
            };

            var exitLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                LimitPrice = tradeDetailItem.TargetLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = tradeDetailItem.Symbol,
                TradeAction = limitOrderTradeAction            
            };

            return new GroupOrderRequest
            {
                Type = OSOType.BRK,
                Orders = new List<OrderRequest> { exitLimitOrder, stopLimitOrder }
            };
        }

        static async Task<string> GetAuthTokenAsync()
        {
            var tokenData = await _tokenService.GetAuthTokenAsync();                
            return tokenData?.AuthToken;
        }

        static void LaunchTradeStationLoginPage(string username, string loginUrl)
        {
            Cmd.WriteLine("Auth token expired or doesn't exist for {0}.", username);
            Cmd.Write("Press enter to launch the TradeStation login page and then re-run this app.");
            Cmd.ReadLine();
            Process.Start(new ProcessStartInfo(loginUrl) { UseShellExecute = true });
        }

        static void InitializeServices()
        {
            var serviceProvider = ServiceBootstrapper.RegisterServices();

            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>().Value;
            _loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();

            var systemOptions = serviceProvider.GetRequiredService<IOptions<SystemOptions>>();
            _systemOptions = systemOptions.Value;

            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiOptions = tradeStationApiOptions.Value;

            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, tokenStore, _loggerFactory);

            _tradeCoordinatorRepository = new TradeCoordinatorRepository(
                _connectionStrings.TradeStationDatabase, _tradeStationApiOptions,
                _loggerFactory.CreateLogger<TradeCoordinatorRepository>());
        }
    }
}
