using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Authentication;
using System.Threading.Tasks;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Config;
using TradeStation.WebApi.Data.TokenStore;
using Cmd = System.Console;

namespace TradeStation.WebApi.Console
{
    class Program
    {
        private static ITradeStationApiClient _tradeStationApiClient;
        private static ITokenStore _tokenStore;
        private static IEarningsCalendarClient _earningsCalendarClient;
        private static TradeStationApiClientOptions _tradeStationApiOptions;
        private static TradeCoordinatorRepository _tradeCoordinatorRepository;

        static async Task Main(string[] args)
        {            
            Initialize();

            // get auth token
            var authToken = await RefreshAuthTokenAsync();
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

            // get earnings data
            var earningsCalendars = await _earningsCalendarClient.GetEarningsCalendarsAsync(DateTime.Today, DateTime.Today.AddBusinessDays(4));
            var earningsSymbols = earningsCalendars.Select(earnings => earnings.Symbol).OrderBy(symbol => symbol);
            Cmd.WriteLine($"The following symbols have upcoming earnings: {earningsSymbols.CommaSeparated()}");
            Cmd.WriteLine();

            Cmd.Write("Enter symbols for quotes (separate by commas for multiple symbols): ");
            var symbols = Cmd.ReadLine();
            if (string.IsNullOrWhiteSpace(symbols))
            {
                symbols = "AAPL";
            }
            var symbolsList = symbols.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(symbol => symbol.Trim().ToUpper()).ToArray();
            
            try
            {
                var firstSymbol = symbolsList.First().ToUpper();
                
                // get quotes
                var quotes = await _tradeStationApiClient.GetQuotesAsync(symbolsList, authToken);
                foreach (var quote in quotes)
                {
                    Cmd.WriteLine("{0} current price: ${1}, decimal places: {2}", quote.Description, quote.LastPriceDisplay, quote.DisplayType);
                }

                // stream historical data                
                foreach (var symbol in symbolsList)
                {
                    Cmd.WriteLine();

                    //Cmd.WriteLine("Streaming tick bars for {0}...", symbol);
                    //var tickBarCollection = _tradeStationApiClient.StreamTickBarsAsync(symbol, 100, 5, authToken);
                    //await foreach (var tickBar in tickBarCollection)
                    //{
                    //    Cmd.WriteLine($"{tickBar.TimeStamp} {tickBar.Symbol}: {tickBar.Close} {tickBar.TotalVolume}");
                    //}

                    Cmd.WriteLine("Streaming bar charts for {0}...", symbol);
                    var barChartCollection = _tradeStationApiClient.StreamBarChartsFromDaysBackAsync(symbol, DateTimeOffset.Now, 10, TimeUnit.Daily, 1, authToken);
                    await foreach (var barChart in barChartCollection)
                    {
                        Cmd.WriteLine($"{barChart.TimeStamp} {barChart.Symbol}: {barChart.Close} {barChart.High} {barChart.Low}");
                    }
                }

                // get margin account
                var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                var marginAccount = accounts?.FirstOrDefault(acct => acct.Type == AccountType.Margin && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                var futuresAccount = accounts?.FirstOrDefault(acct => acct.Type == AccountType.Futures && acct.Status == AccountStatusType.Active && acct.CanDayTrade);

                // get all account orders
                var accountOrders = await _tradeStationApiClient.GetAccountOrdersAsync(marginAccount, DateTimeOffset.UtcNow.Date, authToken);

                var positions = await _tradeStationApiClient.GetAccountPositionsAsync(marginAccount, authToken);
                var optionsPositions = positions.Where(pos => pos.AssetType == AssetType.OP);

                // get options contracts
                var now = DateTime.Now;
                var expirationDateLow = now.AddBusinessDays(5);
                var expirationDateHigh = now.AddBusinessDays(20);
                var currentPrice = quotes.First().Last;
                var strikePriceLow = (double?)null;// currentPrice * 0.95;
                var strikePriceHigh = (double?)null; // currentPrice; // + (currentPrice * .1);

                // see if a pre-selected contract is available in the db
                var optionsContracts = await _tradeCoordinatorRepository.GetOptionsContractsAsync();

                var stockOptionResponse = await _tradeStationApiClient.GetOptionsContracts(
                    firstSymbol, expirationDateLow, expirationDateHigh, strikePriceLow, strikePriceHigh, authToken);
                
                var callContracts = stockOptionResponse
                    .Where(opt => opt.OptionType == OptionType.Call && opt.ExpirationDate > DateTime.UtcNow)
                    .OrderBy(opt => opt.ExpirationDate)
                    .ThenByDescending(opt => opt.StrikePrice);

                if (callContracts.Any())
                {
                    var optionsSymbolsList = callContracts.Select(opt => opt.Name).ToArray();
                    var optionsQuotes = await _tradeStationApiClient.GetQuotesAsync(optionsSymbolsList, authToken);

                    var quote = optionsQuotes.First();
                    var expirationDateMinus3Days = quote.ExpirationDate.Value.SubtractBusinessDays(3).Date;
                   
                    Cmd.WriteLine($"\n\r{firstSymbol} call contracts:");
                    foreach (var callContract in callContracts)
                    {
                        var optionQuote = optionsQuotes.SingleOrDefault(opt => opt.Symbol == callContract.Name);
                        Cmd.WriteLine($"{callContract.ExpirationDate.Date}\t${callContract.StrikePrice}\t${optionQuote.Ask}\t{optionQuote.DailyOpenInterest}");
                    }                   

                    var contractGroups = callContracts.GroupBy(opt => opt.ExpirationDate.Date).OrderBy(opt => opt.Key);
                    var closestExpirationContractGroup = contractGroups.First();

                    var closestContractBelowCurrentPrice = closestExpirationContractGroup
                        .Where(contract => contract.StrikePrice <= currentPrice)
                        .OrderByDescending(contract => contract.StrikePrice)
                        .FirstOrDefault();

                    var closestContractAboveCurrentPrice = closestExpirationContractGroup
                        .Where(contract => contract.StrikePrice >= currentPrice)
                        .OrderBy(contract => contract.StrikePrice)
                        .FirstOrDefault();
                                        
                    var strikeBelowDiff = currentPrice - closestContractBelowCurrentPrice.StrikePrice;
                    var strikeAboveDiff = closestContractAboveCurrentPrice.StrikePrice - currentPrice;
                    var closestContract = strikeBelowDiff < strikeAboveDiff ? closestContractBelowCurrentPrice : closestContractAboveCurrentPrice;

                    var closestStrikePriceOptionQuote = optionsQuotes.SingleOrDefault(opt => opt.Symbol == closestContract.Name);

                    // existing orders?
                    var contractOrders = accountOrders.Where(order => order.Symbol == closestContract.Name);

                    var contractCloseOrder = contractOrders.Where(order =>
                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                            order.Type == TradeActionTypeEx.SellToClose && order.Legs.First().OrderType == OrderTypeEx.Market && order.MarketActivationRules != null);
                       // .FirstOrDefault();

                    var stopLimitPrice = Math.Round(currentPrice - .10, 2, MidpointRounding.AwayFromZero);
                    var targetLimitPrice = Math.Round(currentPrice + .10, 2, MidpointRounding.AwayFromZero);

                    var optionsBracketOrder = CreateBracketOrder(closestContract.Name, null, targetLimitPrice, stopLimitPrice, AssetType.OP, TradeActionType.BUYTOOPEN, 1);
                    var optionsConfirmOrderResponse = await _tradeStationApiClient.ConfirmOrderAsync(marginAccount, optionsBracketOrder, authToken);
                    //  var optionsOrderResponse = await _tradeStationApiClient.SubmitOrderAsync(marginAccount, optionsBracketOrder, authToken);
                }                

                // get account balances
                var accountBalance = await _tradeStationApiClient.GetAccountBalanceAsync(marginAccount, authToken);
                var negativeChar = accountBalance.RealTimeAccountBalance < 0 ? "-" : string.Empty;
                Cmd.WriteLine("\n\rAccount balance = {0}${1:0.00}, buying power = ${2:0.00}", 
                    negativeChar, Math.Abs(accountBalance.RealTimeAccountBalance), accountBalance.RealTimeBuyingPower);

                // get equities orders from past 5 days                
                var stockOrders = accountOrders.Where(order => order.Symbol == firstSymbol);
                if (stockOrders.Any())
                {
                    Cmd.WriteLine("\n\r{0} orders from the past 5 days:", firstSymbol);
                    foreach (var order in stockOrders.OrderByDescending(order => order.TimeStamp))
                    {
                        Cmd.WriteLine("[{0}] Order id {1}, number of shares = {2}, order type = {3}, status = {4}",
                            order.TimeStamp.ToDateTimeOffset().LocalDateTime, order.OrderId, order.Quantity, order.Type, order.StatusDescription);
                    }
                }

                // get options orders from past 5 days
                var optionsOrders = accountOrders.Where(order => order.Symbol.StartsWith($"{firstSymbol} ") && order.AssetType == AssetType.OP);
                if (optionsOrders.Any())
                {
                    Cmd.WriteLine("\n\r{0} orders from the past 5 days:", optionsOrders.First().Symbol);
                    foreach (var order in optionsOrders.OrderByDescending(order => order.TimeStamp))
                    {
                        Cmd.WriteLine("[{0}] Order id {1}, number of shares = {2}, order type = {3}, status = {4}",
                            order.TimeStamp.ToDateTimeOffset().LocalDateTime, order.OrderId, order.Quantity, order.Type, order.StatusDescription);
                    }
                }

                // get current positions
                var currentPositions = await _tradeStationApiClient.GetAccountPositionsAsync(marginAccount, authToken);
                if (currentPositions.Any())
                {
                    Cmd.WriteLine("\n\rCurrent positions:");
                    foreach (var position in currentPositions)
                    {
                        negativeChar = position.TodaysProfitLoss < 0 ? "-" : string.Empty;
                        Cmd.WriteLine("{0}: Number of shares = {1}, market value = ${2:0.00}, today's profit/loss = {3}${4:0.00}",
                            position.Symbol, position.Quantity, position.MarketValue, negativeChar, Math.Abs(position.TodaysProfitLoss));
                    }
                }

                // options orders
                //await CancelOpenOrdersAsync(optionsOrders, authToken);
                //var optionsPosition = currentPositions.FirstOrDefault(pos => pos.Symbol == optionsOrders.First().Symbol);
                //if (optionsPosition != null)
                //{
                //    var closePositionOrder = CreateSingleOrder(optionsOrders.First().Symbol, AssetType.OP, TradeActionType.SELLTOCLOSE, Math.Abs(optionsPosition.Quantity));
                //    var closePositionResponse = await _tradeStationApiClient.SubmitOrderAsync(marginAccount, closePositionOrder, authToken);
                //    var exitBracketOrder = CreateExitBracketOrder(optionsOrders.First().Symbol, 14, 8, AssetType.OP, TradeActionType.BUYTOOPEN, Math.Abs(optionsPosition.Quantity));
                //    var exitOrderResponse = await _tradeStationApiClient.SubmitGroupOrderAsync(marginAccount, exitBracketOrder, authToken);
                //}               

                // supplemental bracket orer
                //await CancelOpenOrdersAsync(marginAccount, accountOrders.ToList(), "AAL", authToken);
                //var supplementalBracketOrder = CreateSupplementalBracketOrder("AAL", null, 14.2, 12.8, AssetType.EQ, TradeActionType.BUY, 4, 8);
                //var supplementalOrderResponse = await _tradeStationApiClient.SubmitOrderAsync(marginAccount, supplementalBracketOrder, authToken);

                // position reverse order
                //accountOrders = await _tradeStationApiClient.GetAccountOrdersAsync(marginAccount, DateTimeOffset.UtcNow.Date, authToken);
                //await CancelOpenOrdersAsync(marginAccount, accountOrders.ToList(), "AAL", authToken);
                //var reversePositionOrder = CreateReversePositionBracketOrder("AAL", 12.5, 14.4, AssetType.EQ, TradeActionType.SELLSHORT, 8, 6);
                //var reverseOrderResponse = await _tradeStationApiClient.SubmitOrderAsync(marginAccount, reversePositionOrder, authToken);               

                //  var orderWithTrailingStop = CreateOrderWithTrailingStop("AAPL", TradeActionType.BUY, 10, 0.05);
                //  var orderWithTrailingStopResponse = await _tradeStationApiClient.SubmitOrderAsync(marginAccount, orderWithTrailingStop, authToken);

                //var exitTrailingStopBracketOrder = CreateExitOrderWithTrailingStop("AAL", TradeActionType.SELLSHORT, 13, 6, 0.5);
                //var exitTrailingStopOrderResponse = await _tradeStationApiClient.SubmitGroupOrderAsync(marginAccount, exitTrailingStopBracketOrder, authToken);

                // Futures  
                var rootSymbols = new List<string> { "CL", "C", "EC", "ES", "GC", "NG", "SI", "TY", "S", "VX", "BP", "MES", "MGC", "VXM", "SIL", "W", "HG", "BTM", "JY", "SB" };
                foreach (var rootSymbol in rootSymbols)
                {
              //      var futuresContracts = await _tradeStationApiClient.GetFuturesContractsAsync(rootSymbol, authToken);
              //      Cmd.WriteLine("{0} decimal places: {1}", rootSymbol, futuresContracts.First().DisplayType);
                }

                var futuresQuotes = await _tradeStationApiClient.GetQuotesAsync(new[] { "CLV20", "CLX20", "CLZ20" }, authToken);                
                var futuresAccountBalance = await _tradeStationApiClient.GetAccountBalanceAsync(futuresAccount, authToken);
                var futuresPositions = await _tradeStationApiClient.GetAccountPositionsAsync(futuresAccount, authToken);

                var futuresQuote = futuresQuotes.First();

                var futuresOrder = new OrderRequest
                {
                    AssetType = AssetType.FU,
                    Duration = DurationType.GTC,
                    OrderType = OrderType.Limit,
                    LimitPrice = futuresQuote.AskPriceDisplay,
                    Quantity = 1.ToString(),
                    Route = RouteType.Intelligent,
                    Symbol = futuresQuote.Symbol,
                    TradeAction = TradeActionType.BUY,
                    OSOs = new List<OSO>()     
                };

             //   await CancelOpenOrdersAsync(futuresAccount, futuresQuote.Symbol, authToken);
             //   await Task.Delay(1000);
                var futuresBracketOrder = CreateBracketOrder(futuresQuote.Symbol, futuresQuote.Ask, futuresQuote.Ask + 1, futuresQuote.Ask - 1, AssetType.FU, TradeActionType.BUY, 1);
                var futuresConfirmOrderResponse = await _tradeStationApiClient.ConfirmOrderAsync(futuresAccount, futuresBracketOrder, authToken);
                //    var futuresBracketOrder = CreateSupplementalBracketOrder(futuresQuote.Symbol, futuresQuote.Ask, futuresQuote.Ask + 5, futuresQuote.Ask - 5, AssetType.FU, TradeActionType.BUY, 2, 3);
                //    var futuresBracketOrder = CreateReversePositionBracketOrder(futuresQuote.Symbol, futuresQuote.Ask, futuresQuote.Ask - 5, futuresQuote.Ask + 5, AssetType.FU, TradeActionType.SELL, 1, 2);
                //    var futuresOrderResponses = await _tradeStationApiClient.SubmitOrderAsync(futuresAccount, futuresBracketOrder, authToken);


                // group order
                var bracketOrder1 = CreateBracketOrder("AAL", null, 100.4543, 1.213, AssetType.EQ, TradeActionType.BUY, 100);
                var bracketOrder1ConfirmOrderResponse = await _tradeStationApiClient.ConfirmOrderAsync(marginAccount, bracketOrder1, authToken);

                var bracketOrder2 = CreateBracketOrder("MSFT", null, 300, 10, AssetType.EQ, TradeActionType.BUY, 10);
                var bracketOrder3 = CreateBracketOrder("T", null, 80, 5, AssetType.EQ, TradeActionType.BUY, 15);
                var batchOrder = new GroupOrderRequest
                {
                    Type = OSOType.NORMAL,
                    Orders = new List<OrderRequest> {  bracketOrder1, bracketOrder2, bracketOrder3 }
                };
                var orderResponse = await _tradeStationApiClient.SubmitGroupOrderAsync(marginAccount, batchOrder, authToken);                

                // see if we have an open position for this symbol
                var openPosition = currentPositions.FirstOrDefault(position => position.Symbol == firstSymbol);
                if (openPosition != null)
                {
                    // get order ids of all unfilled orders for this symbol (ie. exit and stop limit)
                    var openOrders = accountOrders.Where(order => order.Symbol == firstSymbol && 
                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON));

                    var orderIds = openOrders.Select(order => order.OrderId).ToList();

                    // if this is a long position see if a stop market order exists and update it
                    if (openPosition.LongShort == PositionType.Long)
                    {
                        var stopMarketOrder = openOrders.FirstOrDefault(order =>
                            order.Type == TradeActionTypeEx.Sell && order.Legs.First().OrderType == OrderTypeEx.StopMarket);

                        if (stopMarketOrder != null)
                        {
                            // add $1 to existing stop market order and update it
                            var updateOrder = new UpdateOrderRequest
                            {
                                Symbol = stopMarketOrder.Symbol,
                                Quantity = stopMarketOrder.Quantity.ToString(),
                                OrderType = OrderType.StopMarket,
                                StopPrice = (stopMarketOrder.StopPrice + 1.00).ToString()
                            };
                            var updateResponse = await _tradeStationApiClient.UpdateOrderAsync(stopMarketOrder.OrderId, updateOrder, authToken);
                            Cmd.Write("\n\rUpdated stop market order for {0}, new limit = ${1}", firstSymbol, updateOrder.StopPrice);
                        }
                    }
                }

                // place a trade order
                Cmd.Write("\n\rBuy or sell {0}? (B)uy, (S)ell), [Enter] = Do nothing: ", firstSymbol);
                var orderType = Cmd.ReadLine();
                var buy = orderType.ToUpper() == "B";
                var sell = orderType.ToUpper() == "S";

                if (buy || sell)
                {
                    Cmd.Write("\n\rNumber of shares to trade: ");
                    var numShares = ushort.Parse(Cmd.ReadLine());

                    var order = new OrderRequest
                    {
                        AssetType = AssetType.EQ,
                        Duration = DurationType.GTC,
                        OrderType = OrderType.Market,
                        Quantity = numShares.ToString(),
                        Route = RouteType.Intelligent,
                        Symbol = firstSymbol,
                        TradeAction = buy ? TradeActionType.BUY : TradeActionType.SELL
                    };

                    var orderResponses = await _tradeStationApiClient.SubmitOrderAsync(marginAccount, order, authToken);                                        
                    Cmd.WriteLine("Order placed to {0} {1} shares of {2}, order id = {3}, message = {4}",
                        buy ? "buy" : "sell", numShares, firstSymbol, orderResponses.First().OrderId, orderResponses.First().Message);
                }
            }
            catch (AuthenticationException)
            {
                LaunchTradeStationLoginPage(_tradeStationApiOptions.AccountId, _tradeStationApiOptions.AuthRedirectUrl);
            }
        }

        private static void Initialize()
        {
            var serviceProvider = ServiceBootstrapper.RegisterServices();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _earningsCalendarClient = serviceProvider.GetRequiredService<IEarningsCalendarClient>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>().Value;
            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>().Value;
            _tradeCoordinatorRepository = new TradeCoordinatorRepository(connectionStrings.TradeStationDatabase, 
                _tradeStationApiOptions, new LoggerFactory().CreateLogger<TradeCoordinatorRepository>());
        }

        private static void LaunchTradeStationLoginPage(string username, string loginUrl)
        {
            Cmd.WriteLine("Auth token expired or doesn't exist for {0}.", username);
            Cmd.Write("Press enter to launch the TradeStation login page and then re-run this app.");
            Cmd.ReadLine();
            Process.Start(new ProcessStartInfo(loginUrl) { UseShellExecute = true });
        }

        private static async Task CancelOpenOrdersAsync(IEnumerable<AccountOrderResponse> accountOrders, string authToken)
        {
            var openOrders = accountOrders.Where(order => 
                (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON));

            foreach (var openOrder in openOrders)
            {
                await _tradeStationApiClient.CancelOrderAsync(openOrder.OrderId, authToken);
            }
        }

        private static OrderRequest CreateBracketOrder(
            string symbol, double? limitPrice, double targetLimit, double stopLimit, AssetType assetType, TradeActionType tradeAction, long quantity)
        {
            return CreateSupplementalBracketOrder(symbol, limitPrice, targetLimit, stopLimit, assetType, tradeAction, quantity, quantity);
        }

        private static OrderRequest CreateSupplementalBracketOrder(
            string symbol, double? limitPrice, double targetLimit, double stopLimit, AssetType assetType, TradeActionType tradeAction, long additionalQuantity, long totalQuantity)
        {
            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;
            switch (assetType)
            {
                case AssetType.EQ:
                    limitOrderTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUYTOCOVER;
                    break;
                case AssetType.FU:
                    limitOrderTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUY;
                    break;
                case AssetType.OP:
                    limitOrderTradeAction = tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE;
                    break;
                default:
                    throw new ArgumentException(nameof(assetType));
            }

            var exitLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                LimitPrice = targetLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = totalQuantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = limitOrderTradeAction
            };

            var stopLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = totalQuantity.ToString(),
                Route = RouteType.Intelligent,
                StopPrice = stopLimit.ToString(),
                Symbol = symbol,
                TradeAction = limitOrderTradeAction
            };

            var bracketOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = limitPrice.HasValue ? OrderType.Limit : OrderType.Market,
                LimitPrice = limitPrice.HasValue ? limitPrice.Value.ToString() : null,
                Quantity = additionalQuantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction,
                OSOs = new List<OSO>
                {
                    new OSO
                    {
                        Type = OSOType.BRK,
                        Orders = new List<OrderRequest> { exitLimitOrder, stopLimitOrder }
                    }
                }
            };

            return bracketOrder;
        }

        private static OrderRequest CreateOptionsBracketOrder(
            string symbol, string rootSymbol, double? limitPrice, double targetLimit, double stopLimit, TradeActionType tradeAction, long quantity)
        {
            if (tradeAction != TradeActionType.BUYTOOPEN && tradeAction != TradeActionType.BUYTOCLOSE)
            {
                throw new ArgumentException($"Invalid TradeActionType: {tradeAction}");
            }
           
            // determine what the exit and stop order types will be
            var limitOrderTradeAction = (tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE);

            var closeMarketOrder = new OrderRequest
            {
                AssetType = AssetType.OP,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = limitOrderTradeAction,
                AdvancedOptions = new AdvancedOptions
                {
                    // use activation rules to trigger a market close instead of individual stop and exit limit orders.
                    // this way we can use the underlying stock price instead of options prices.
                    MarketActivationRules = new List<MarketActivationRule>
                    {
                        new MarketActivationRule
                        {
                            // stop limit activation rule
                            Predicate = (limitOrderTradeAction == TradeActionType.SELLTOCLOSE ? PredicateType.Lte : PredicateType.Gte),
                            Price = stopLimit.ToString(),
                            RuleType = RuleType.PRICE,
                            Symbol = rootSymbol,
                            TriggerKey = TriggerKeyType.STT
                        },
                        new MarketActivationRule
                        {
                            // target limit activation rule
                            LogicOperator = LogicOperatorType.Or,
                            Predicate = (limitOrderTradeAction == TradeActionType.SELLTOCLOSE ? PredicateType.Gte : PredicateType.Lte),
                            Price = targetLimit.ToString(),
                            RuleType = RuleType.PRICE,
                            Symbol = rootSymbol,
                            TriggerKey = TriggerKeyType.STT
                        }
                    }
                }                
            };

            var bracketOrder = new OrderRequest
            {
                AssetType = AssetType.OP,
                Duration = DurationType.GTC,
                OrderType = limitPrice.HasValue ? OrderType.Limit : OrderType.Market,
                LimitPrice = limitPrice.HasValue ? limitPrice.Value.ToString() : null,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction,
                OSOs = new List<OSO>
                {
                    new OSO
                    {
                        Type = OSOType.BRK,
                        Orders = new List<OrderRequest> { closeMarketOrder }
                    }
                }
            };

            return bracketOrder;
        }

        private static OrderRequest CreateOptionsLimitOrder(
            string symbol, string rootSymbol, double limitPrice, TradeActionType tradeAction, long quantity)
        {
            if (tradeAction != TradeActionType.BUYTOOPEN && tradeAction != TradeActionType.BUYTOCLOSE)
            {
                throw new ArgumentException($"Invalid TradeActionType: {tradeAction}");
            }

            var limitOrder = new OrderRequest
            {
                AssetType = AssetType.OP,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction,
                AdvancedOptions = new AdvancedOptions
                {
                    // use activation rules to trigger a market buy, this way we can use the underlying stock price to set the limit instead of options prices.
                    MarketActivationRules = new List<MarketActivationRule>
                    {
                        new MarketActivationRule
                        {
                            // stop limit activation rule
                            Predicate = (tradeAction == TradeActionType.BUYTOOPEN ? PredicateType.Lte : PredicateType.Gte),
                            Price = limitPrice.ToString(),
                            RuleType = RuleType.PRICE,
                            Symbol = rootSymbol,
                            TriggerKey = TriggerKeyType.STT
                        }
                    }
                }
            };

            return limitOrder;
        }

        private static OrderRequest CreateOrderWithTrailingStop(
            string symbol, TradeActionType tradeAction, long quantity, double trailingStopAmount)
        {
            // determine what the exit and stop order types will be
            var trailingStopTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUYTOCOVER;                       
            var trailingStopOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = trailingStopTradeAction,
                AdvancedOptions = new AdvancedOptions
                {
                    TrailingStop = new TrailingStop { Amount = trailingStopAmount }
                }
            };

            var bracketOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction,
                OSOs = new List<OSO>
                {
                    new OSO
                    {
                        Type = OSOType.NORMAL,
                        Orders = new List<OrderRequest> { trailingStopOrder }
                    }
                }
            };

            return bracketOrder;
        }              

        private static OrderRequest CreateSingleOrder(
            string symbol, AssetType assetType, TradeActionType tradeAction, long quantity)
        {
            var bracketOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction                
            };

            return bracketOrder;
        }

        private static OrderRequest CreateReversePositionBracketOrder(
            string symbol, double? limitPrice, double targetLimit, double stopLimit, AssetType assetType, TradeActionType tradeAction, long existingQuantity, long newQuantity)
        {
           // var newPositionTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.BUY : TradeActionType.SELLSHORT;
            var newPositionBracketOrder = CreateBracketOrder(symbol, limitPrice, targetLimit, stopLimit, assetType, tradeAction, newQuantity);

            var reversePositionTradeAction = tradeAction == TradeActionType.BUY ? (assetType == AssetType.FU ? TradeActionType.BUY : TradeActionType.BUYTOCOVER) : TradeActionType.SELL;
            var reversePositionBracketOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = limitPrice.HasValue ? OrderType.Limit : OrderType.Market,
                LimitPrice = limitPrice.HasValue ? limitPrice.Value.ToString() : null,
                Quantity = existingQuantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = reversePositionTradeAction,
                OSOs = new List<OSO>
                {
                    new OSO
                    {
                        Type = OSOType.NORMAL,
                        Orders = new List<OrderRequest> { newPositionBracketOrder }
                    }
                }
            };

            return reversePositionBracketOrder;
        }

        private static GroupOrderRequest CreateExitBracketOrder(
            string symbol, double targetLimit, double stopLimit, AssetType assetType, TradeActionType tradeAction, long quantity)
        {
            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;            
            switch (assetType)
            {
                case AssetType.EQ:
                    limitOrderTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUYTOCOVER;
                    break;
                case AssetType.FU:
                    limitOrderTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUY;
                    break;
                case AssetType.OP:
                    limitOrderTradeAction = tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE;
                    break;
                default:
                    throw new ArgumentException(nameof(tradeAction));
            }

            var stopLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                StopPrice = stopLimit.ToString(),
                Symbol = symbol,
                TradeAction = limitOrderTradeAction
            };

            var exitLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                LimitPrice = targetLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = limitOrderTradeAction,
            };

            return new GroupOrderRequest
            {
                Type = OSOType.BRK,
                Orders = new List<OrderRequest> { exitLimitOrder, stopLimitOrder }
            };
        }

        private static GroupOrderRequest CreateOptionsExitBracketOrder(
            string symbol, double targetLimit, double stopLimit, TradeActionType tradeAction, long quantity)
        {
            // determine what the exit and stop order types will be
            var limitOrderTradeAction = tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE;

            var stopLimitOrder = new OrderRequest
            {
                AssetType = AssetType.OP,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                StopPrice = stopLimit.ToString(),
                Symbol = symbol,
                TradeAction = limitOrderTradeAction
            };

            var exitLimitOrder = new OrderRequest
            {
                AssetType = AssetType.OP,
                Duration = DurationType.GTC,
                LimitPrice = targetLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = limitOrderTradeAction,
            };

            return new GroupOrderRequest
            {
                Type = OSOType.BRK,
                Orders = new List<OrderRequest> { exitLimitOrder, stopLimitOrder }
            };
        }

        private static GroupOrderRequest CreateExitOrderWithTrailingStop(
            string symbol, TradeActionType tradeAction, double targetLimit, long quantity, double trailingStopAmount)
        {
            // determine what the exit and stop order types will be
            var trailingStopTradeAction = tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUYTOCOVER;
            var trailingStopOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = trailingStopTradeAction,
                AdvancedOptions = new AdvancedOptions
                {
                    TrailingStop = new TrailingStop { Amount = trailingStopAmount }
                }
            };

            var exitLimitOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = DurationType.GTC,
                LimitPrice = targetLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = trailingStopTradeAction,
            };

            return new GroupOrderRequest
            {
                Type = OSOType.BRK,
                Orders = new List<OrderRequest> { exitLimitOrder, trailingStopOrder }
            };
        }

        static async Task<string> RefreshAuthTokenAsync()
        {
            var authority = new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host;
            var tokenData = await _tokenStore.GetTokenAsync(authority, _tradeStationApiOptions.AccountId);
            if (tokenData is null)
            {
                throw new AuthenticationException($"No token exists for {_tradeStationApiOptions.AccountId} in the token store. " +
                    $"{_tradeStationApiOptions.AccountId} needs to authenticate at {_tradeStationApiOptions.AuthRedirectUrl}.");
            }

            var authResponse = await _tradeStationApiClient.RefreshTokenAsync(tokenData.RefreshToken);

            tokenData = _tokenStore.CreateTokenData(
                new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host,
                authResponse.UserId,
                authResponse.AccessToken,
                authResponse.RefreshToken,
                DateTimeOffset.Now.AddSeconds(authResponse.ExpiresIn));

            await _tokenStore.AddOrUpdateTokenAsync(tokenData);
            return tokenData?.AuthToken;
        }
    }
}
