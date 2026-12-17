using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.Trading.Services
{
    public class ExitLimitMonitorService : TradingServiceBase, IServiceOptions<ExitLimitMonitorOptions>
    {
        private readonly ExitLimitMonitorOptions _exitLimitMonitorOptions;
        private readonly ILogger<ExitLimitMonitorService> _logger;

        public ExitLimitMonitorService(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<ExitLimitMonitorOptions> exitLimitMonitorOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,            
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(nameof(ExitLimitMonitorService), tradeStationApiClient, tokenService, systemOptions,
                  tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _exitLimitMonitorOptions = exitLimitMonitorOptions?.Value ?? throw new ArgumentNullException(nameof(exitLimitMonitorOptions));
            _logger = loggerFactory?.CreateLogger<ExitLimitMonitorService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public ExitLimitMonitorOptions Options => _exitLimitMonitorOptions;

        public async Task RunAsync(TradeAssetType assetTypeFilter, bool moveStopLimitsEnabled, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] Checking exit limit orders...");

            if (!_exitLimitMonitorOptions.StopLimitMoveOffsetPercent.HasValue)
            {
                _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] No stop limits will be moved because the \"StopLimitMoveOffsetPercent\" setting has no configured value.");
            }

            const int maxAttempts = 3;
            int attempt;

            var stopWatch = new Stopwatch();
            stopWatch.Start();

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var authToken = await GetAuthTokenAsync();

                    AccountType accountType;
                    AssetType assetType;
                    
                    switch (assetTypeFilter)
                    {
                        case TradeAssetType.Equity:
                        case TradeAssetType.EquityOTC:
                            accountType = AccountType.Margin;
                            assetType = AssetType.EQ;
                            break;
                        case TradeAssetType.Future:
                            await LoadFuturesValuesAsync();
                            accountType = AccountType.Futures;
                            assetType = AssetType.FU;
                            break;
                        case TradeAssetType.Option:
                            accountType = AccountType.Margin;
                            assetType = AssetType.OP;
                            break;
                        default:
                            throw new ArgumentException($"Unexpected asset type: {assetTypeFilter}");
                    }

                    // get equities account
                    var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                    var account = accounts?.FirstOrDefault(acct => acct.Type == accountType && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                    if (account is null)
                    {
                        throw new Exception($"No valid {accountType} account found for {_tradeStationApiOptions.AccountId}");
                    }                    

                    // get current positions
                    var currentPositions = (await _tradeStationApiClient.GetAccountPositionsAsync(account, authToken))
                        .Where(pos => pos.AssetType == assetType);                   

                    // get all recent orders for account                
                    var ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(30);
                    var allOrders = (await _tradeStationApiClient.GetAccountOrdersAsync(account, ordersFromDate, authToken))
                        .Where(order => order.AssetType == assetType);

                    int stopLimitOrdersMoved = 0, errorCount = 0;
                    var exitOrderAlerts = new List<string>();

                    // check for phantom orders without positions
                    var openOrderSymbols = allOrders.Where(order =>
                        order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON)
                        .Select(order => order.Symbol)
                        .Distinct();

                    var openPositionSymbols = currentPositions.Select(pos => pos.Symbol);
                    var symbolsWithOpenOrders = openOrderSymbols
                        .Except(openPositionSymbols)
                        .OrderBy(symbol => symbol);                   

                    if (symbolsWithOpenOrders.Any())
                    {
                        // go through all the symbols with open orders and determine if there are any open stop limit or exit limit orders without a position
                        foreach (var symbol in symbolsWithOpenOrders)
                        {
                            var openOrdersForSymbol = allOrders.Where(order => order.Symbol.Equals(symbol, StringComparison.InvariantCultureIgnoreCase) &&
                                (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON));

                            var unfilledLimitOrder = openOrdersForSymbol.FirstOrDefault(order =>
                                order.Legs.First().OrderType == OrderTypeEx.Limit && 
                                (order.Type == TradeActionTypeEx.Buy || order.Type == TradeActionTypeEx.BuyToOpen)); // ASSUMES ONLY LONG ORDERS!

                            var openExitOrders = openOrdersForSymbol.Where(order =>
                                (order.Legs.First().OrderType == OrderTypeEx.Limit || order.Legs.First().OrderType == OrderTypeEx.StopMarket) && 
                                (order.Type == TradeActionTypeEx.Sell || order.Type == TradeActionTypeEx.SellToClose)); // ASSUMES ONLY LONG ORDERS!
                                                        
                            if (unfilledLimitOrder is null && openExitOrders.Any())
                            {
                                // there's an open stop limit and/or exit limit order with no order to open the position
                                var openStopLimitOrder = openExitOrders.FirstOrDefault(orders => orders.Legs.First().OrderType == OrderTypeEx.StopLimit);
                                var openTargetLimitOrder = openExitOrders.FirstOrDefault(orders => orders.Legs.First().OrderType == OrderTypeEx.Limit);

                                var alertMessage = "Phantom ";
                                if (openStopLimitOrder != null)
                                {
                                    alertMessage += $"{openStopLimitOrder.Legs.First().OrderType} order";
                                    if (openTargetLimitOrder != null)
                                    {
                                        alertMessage += " and ";
                                    }
                                }

                                if (openTargetLimitOrder != null)
                                {
                                    alertMessage += $"target {openTargetLimitOrder.Legs.First().OrderType} order";
                                }

                                alertMessage += $" found for {symbol} with no position.";
                                exitOrderAlerts.Add(alertMessage);
                            }
                        }
                    }

                    if (currentPositions.Any())
                    {
                        // get quotes for all symbols
                        var symbolsList = currentPositions.Select(item => item.Symbol).ToArray();
                        var quotes = await _tradeStationApiClient.GetQuotesAsync(symbolsList, authToken);

                        // loop through all the positions to determine which ones need to be closed out                
                        foreach (var position in currentPositions)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                _logger.LogWarning($"[{nameof(ExitLimitMonitorService)}] Task cancellation requested, exiting...");
                                return;
                            }

                            try
                            {
                                var quote = quotes.Single(quote => quote.Symbol == position.Symbol);

                                var positionOrders = allOrders.Where(order => order.Symbol == position.Symbol);
                                if (!positionOrders.Any())
                                {
                                    _logger.LogWarning($"[{nameof(ExitLimitMonitorService)}] No orders found for {position.Symbol} position since {ordersFromDate.Date}, skipping...");
                                    continue;
                                }

                                // check if a stop limit already exists                            
                                TradeActionTypeEx stopLimitTradeAction;
                                switch (assetTypeFilter)
                                {
                                    case TradeAssetType.Equity:
                                    case TradeAssetType.EquityOTC:
                                        stopLimitTradeAction = (position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover);
                                        break;
                                    case TradeAssetType.Future:
                                        stopLimitTradeAction = (position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.Buy);
                                        break;
                                    case TradeAssetType.Option:
                                        stopLimitTradeAction = (position.LongShort == PositionType.Long ? TradeActionTypeEx.SellToClose : TradeActionTypeEx.BuyToClose);
                                        break;
                                    default:
                                        throw new ArgumentException($"Unexpected asset type: {assetTypeFilter}");
                                }

                                var targetLimitOrders = positionOrders.Where(order =>
                                    (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                                     order.Type == stopLimitTradeAction && order.Legs.First().OrderType == OrderTypeEx.Limit);
                        
                                // validate target limit order and quantity
                                if (!targetLimitOrders.Any())
                                {
                                    exitOrderAlerts.Add($"{position.Symbol} position does not have a target exit limit order.");
                                }
                                else if (targetLimitOrders.Count() > 1)
                                {
                                    var totalQuantity = targetLimitOrders.Sum(order => order.Quantity);
                                    exitOrderAlerts.Add($"{position.Symbol} position has a quantity of {Math.Abs(position.Quantity)} " +
                                        $"but there are {targetLimitOrders.Count()} target exit limit orders with a combined quantity of {totalQuantity}.");
                                }
                                else if (Math.Abs(targetLimitOrders.Single().Quantity) != Math.Abs(position.Quantity))
                                {
                                    exitOrderAlerts.Add($"{position.Symbol} position has a quantity of {Math.Abs(position.Quantity)} " +
                                        $"but the target exit limit order has a quantity of {Math.Abs(targetLimitOrders.Single().Quantity)} @ ${targetLimitOrders.Single().LimitPriceText}.");
                                }

                                var stopLimitOrders = positionOrders.Where(order =>
                                    (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                                     order.Type == stopLimitTradeAction && order.Legs.First().OrderType == OrderTypeEx.StopMarket);

                                // validate stop limit order and quantity
                                if (!stopLimitOrders.Any())
                                {
                                    if (assetTypeFilter != TradeAssetType.Option) // we often don't have stop limits for options trades so don't send an alert
                                    {
                                        exitOrderAlerts.Add($"{position.Symbol} position does not have a stop limit order.");
                                    }
                                }
                                else if (stopLimitOrders.Count() > 1)
                                {
                                    var totalQuantity = stopLimitOrders.Sum(order => order.Quantity);
                                    exitOrderAlerts.Add($"{position.Symbol} position has a quantity of {Math.Abs(position.Quantity)} " +
                                        $"but there are {stopLimitOrders.Count()} stop limit orders with a combined quantity of {totalQuantity}.");
                                }
                                else if (Math.Abs(stopLimitOrders.Single().Quantity) != Math.Abs(position.Quantity))
                                {
                                    exitOrderAlerts.Add($"{position.Symbol} position has a quantity of {Math.Abs(position.Quantity)} " +
                                        $"but the stop limit order has a quantity of {Math.Abs(stopLimitOrders.Single().Quantity)} @ ${stopLimitOrders.Single().StopPriceText}.");
                                }

                                var targetLimitOrder = targetLimitOrders.FirstOrDefault();
                                var stopLimitOrder = stopLimitOrders.FirstOrDefault();

                                // not moving stop limits for futures since they don't really have an after market to jump around in.
                                // not moving stop limits for options since their prices don't move outside of normal trading hours, even though the underlying stock price does.
                                if (moveStopLimitsEnabled && stopLimitOrder != null && _exitLimitMonitorOptions.StopLimitMoveOffsetPercent.HasValue)
                                {
                                    var priceExceededStopLimit = (position.LongShort == PositionType.Long && quote.Last <= stopLimitOrder.StopPrice) ||
                                        (position.LongShort == PositionType.Short && quote.Last >= stopLimitOrder.StopPrice);

                                    if (priceExceededStopLimit)
                                    {
                                        // price moved past our stop limit price in after market
                                        _logger.LogWarning($"[{nameof(ExitLimitMonitorService)}] Price of {stopLimitOrder.Symbol} (${quote.LastPriceDisplay}) " +
                                            $"has gone beyond the stop limit price of ${stopLimitOrder.StopPrice}.");

                                        // calculate new stop limit % from current price
                                        var tradeDetailItem = new TradeDetailItem { Symbol = position.Symbol };
                                        var offSetMultiplier = (position.LongShort == PositionType.Long ? 1 - _exitLimitMonitorOptions.StopLimitMoveOffsetPercent.Value :
                                            1 + _exitLimitMonitorOptions.StopLimitMoveOffsetPercent.Value);
                                        var newStopLimit = quote.Last * offSetMultiplier;

                                        // set new stop limit price and for the target limit price just copy from existing limit order
                                        if (targetLimitOrder != null)
                                        {
                                            tradeDetailItem.TargetLimit = targetLimitOrder.LimitPrice;
                                        }
                                        tradeDetailItem.StopLimit = Math.Round(newStopLimit, 2, MidpointRounding.AwayFromZero);

                                        // cancel existing exit orders
                                        var openExitOrders = new List<AccountOrderResponse> { stopLimitOrder, targetLimitOrder };
                                        await CancelOrdersAsync(openExitOrders, authToken);
                                        await Task.Delay(OrderFillDelayMs * 2); // give the stupid api enough time to cancel orders

                                        bool sendOrderSuccess;
                                        var tradeAction = position.LongShort == PositionType.Long ? TradeActionType.BUY : TradeActionType.SELLSHORT;

                                        // create and send new exit bracket order
                                        if (targetLimitOrder != null)
                                        {
                                            var exitLimitBracketOrder = CreateExitBracketOrder(tradeDetailItem, assetType, tradeAction, quote, Math.Abs(position.Quantity));
                                            sendOrderSuccess = await SendOrderAsync(account, exitLimitBracketOrder, null, quote, authToken, cancellationToken, autoRetry: true);
                                        }
                                        else
                                        {
                                            // send a new stop limit order even though a target limit order doesn't exist
                                            var exitLimitBracketOrder = CreateExitOrders(tradeDetailItem, assetType, tradeAction, Math.Abs(position.Quantity));
                                            sendOrderSuccess = await SendOrderAsync(account, exitLimitBracketOrder.First(), null, quote, authToken, cancellationToken, autoRetry: true);
                                        }

                                        if (sendOrderSuccess)
                                        {
                                            _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] {position.Symbol} stop limit price moved from {stopLimitOrder.StopPrice} to {tradeDetailItem.StopLimit}.");
                                            ++stopLimitOrdersMoved;
                                        }
                                    }
                                }
                            }
                            catch (AuthenticationException aex)
                            {
                                _lastException = aex;
                                var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                                _logger.LogError(aex, $"[{nameof(ExitLimitMonitorService)}] Authentication error while processing {position.Symbol}{retrying}");
                                ++errorCount;
                            }
                            catch (ApplicationException apx)
                            {
                                _lastException = apx;
                                _logger.LogError(apx, $"[{nameof(TradeCoordinatorService)}] {apx.Message}");
                                ++errorCount;
                                continue;
                            }
                            catch (TimeoutException tex)
                            {
                                _lastException = tex;
                                var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                                var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                                _logger.LogError(tex, $"[{nameof(ExitLimitMonitorService)}] {message} while processing {position.Symbol}{retrying}");
                                ++errorCount;
                            }
                            catch (TaskCanceledException tce)
                            {
                                _lastException = tce;
                                var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                                var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                                _logger.LogError(tce, $"[{nameof(ExitLimitMonitorService)}] {message} while processing {position.Symbol}{retrying}");
                                ++errorCount;
                            }
                            catch (Exception ex)
                            {
                                _lastException = ex;
                                var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                                _logger.LogError(ex, $"[{nameof(ExitLimitMonitorService)}] Error while processing {position.Symbol}: {ex.Message}{retrying}");
                                ++errorCount;
                            }
                        }
                    }
                    else
                    {
                        _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] No position exits to process.");
                        return;
                    }

                    stopWatch.Stop();
                    var elapsed = stopWatch.Elapsed;
                    var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);

                    // send an alert email if exit orders are missing (but not for sim account)
                    if (exitOrderAlerts.Any())
                    {
                        var sb = new StringBuilder();
                        foreach (string message in exitOrderAlerts)
                        {
                            sb.AppendLine(message);
                            sb.AppendLine();
                        }

                        SendEmailAlert("Exit Order Alerts", sb.ToString());
                    }

                    if (stopLimitOrdersMoved > 0)
                    {
                        _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] {stopLimitOrdersMoved} stop limit orders moved, {errorCount} errors, elapsed time: {elapsedTime}");
                        return;
                    }
                    else if (!currentPositions.Any())
                    {
                        _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] No open {assetTypeFilter} positions to monitor, elapsed time: {elapsedTime}");
                        return;
                    }
                    else if (errorCount == 0)
                    {
                        _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] No stop limit orders moved at this time, elapsed time: {elapsedTime}");
                        return;
                    }
                    else
                    {
                        _logger.LogInformation($"[{nameof(ExitLimitMonitorService)}] No stop limit orders moved, {errorCount} errors, elapsed time: {elapsedTime}");
                    }
                }
                catch (AuthenticationException aex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _lastException = aex;
                    _logger.LogError($"[{nameof(ExitLimitMonitorService)}] Authentication error: {aex.Message}{retrying}", aex);
                }
                catch (TimeoutException tex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _lastException = tex;
                    _logger.LogError(tex, $"[{nameof(ExitLimitMonitorService)}] {tex.Message}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _lastException = tce;
                    _logger.LogError(tce, $"[{nameof(ExitLimitMonitorService)}] {tce.Message}{retrying}");
                }
                catch (Exception ex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _lastException = ex;
                    _logger.LogError(ex, $"[{nameof(ExitLimitMonitorService)}] Error: {ex.Message}{retrying}");
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(500);
                }
            }

            if (attempt == maxAttempts)
            {
                _logger.LogCritical($"[{nameof(ExitLimitMonitorService)}] Failed to run main ExitLimitMonitor loop after {attempt} attempts.");
            }
        }
    }
}
