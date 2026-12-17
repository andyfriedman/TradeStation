using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.Trading.Services
{
    public class TimedExitService : TradingServiceBase, IServiceOptions<TimedExitOptions>
    {
        private readonly TimedExitOptions _timedExitOptions;
        private readonly ILogger<TimedExitService> _logger;

        public TimedExitService(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TimedExitOptions> timedExitOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(nameof(TimedExitService), tradeStationApiClient, tokenService, systemOptions,
                  tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _timedExitOptions = timedExitOptions?.Value ?? throw new ArgumentNullException(nameof(timedExitOptions));
            _logger = loggerFactory?.CreateLogger<TimedExitService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public TimedExitOptions Options => _timedExitOptions;

        public async Task RunAsync(TradeAssetType assetTypeFilter, CancellationToken cancellationToken)
        {           
            _logger.LogInformation($"[{nameof(TimedExitService)}] Checking for {assetTypeFilter} positions to exit...");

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

            const int maxAttempts = 3;
            int attempt, errorCount = 0;

            var stopWatch = new Stopwatch();
            stopWatch.Start();

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var authToken = await GetAuthTokenAsync();

                    // get equities or futures account
                    var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                    var account = accounts?.FirstOrDefault(acct => acct.Type == accountType && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                    if (account is null)
                    {
                        throw new Exception($"No valid {accountType} account found for {_tradeStationApiOptions.AccountId}");
                    }

                    // get current equities, futures, or options positions and list of trade coordinator items from db
                    var tradeCoordinatorItems = await GetTimedExitTradeCoordinatorItemsAsync(assetTypeFilter, cancellationToken);
                    var currentPositions = (await _tradeStationApiClient.GetAccountPositionsAsync(account, authToken))
                        .Where(pos => pos.AssetType == assetType);

                    if (!tradeCoordinatorItems.Any() || !currentPositions.Any())
                    {
                        _logger.LogInformation($"[{nameof(TimedExitService)}] No trade exits to process.");
                        return;
                    }

                    // load futures data (decimals, margins, etc)
                    if (assetTypeFilter == TradeAssetType.Future)
                    {
                        await LoadFuturesValuesAsync();
                    }

                    // get quotes for all symbols
                    var symbolsList = currentPositions.Select(item => item.Symbol).ToArray();
                    var quotes = await _tradeStationApiClient.GetQuotesAsync(symbolsList, authToken);

                    // get all recent orders for account                
                    var ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(20);
                    var allOrders = (await _tradeStationApiClient.GetAccountOrdersAsync(account, ordersFromDate, authToken))
                        .Where(order => order.AssetType == assetType);

                    if (!allOrders.Any())
                    {
                        _logger.LogWarning($"[{nameof(TimedExitService)}] No {assetTypeFilter} orders found in the {accountType} account from {ordersFromDate} to now. Exiting.");
                        return;
                    }

                    bool sendOrderSuccess = false;
                    int positionsClosed = 0, unprocessedCount = 0, stopLimitOrdersMoved = 0;

                    // loop through all the positions to determine which ones need to be closed out                
                    foreach (var currentPosition in currentPositions)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            _logger.LogWarning($"[{nameof(TimedExitService)}] Task cancellation requested, exiting...");
                            return;
                        }

                        try
                        {
                            var quote = quotes.Single(quote => quote.Symbol.Equals(currentPosition.Symbol, StringComparison.InvariantCultureIgnoreCase));

                            var underlyingSymbol = currentPosition.AssetType == AssetType.OP ? quote.Underlying : currentPosition.Symbol;
                            var tradeCoordinatorItem = tradeCoordinatorItems
                                .SingleOrDefault(tci => tci.Symbol.Equals(underlyingSymbol, StringComparison.InvariantCultureIgnoreCase));

                            if (tradeCoordinatorItem is null)
                            {
                                // no trade coordinator entry that matches this position. this can happen because equities and OTCs are processed separately 
                                // and the db query filters out those specific assets
                                continue;
                            }
                            
                            if (tradeCoordinatorItem.TimedExitDays < 1)
                            {
                                _logger.LogWarning($"[{nameof(TimedExitService)}] {underlyingSymbol} does not have a valid ExitTradeDays setting, using the default value of 5.");
                                tradeCoordinatorItem.TimedExitDays = 5;
                            }

                            TradeActionTypeEx tradeAction;
                            
                            switch (currentPosition.AssetType)
                            {
                                case AssetType.EQ:
                                    tradeAction = currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.SellShort;                                    
                                    break;
                                case AssetType.FU:
                                    tradeAction = currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.Sell;                                    
                                    break;
                                case AssetType.OP:
                                    tradeAction = currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.BuyToOpen : TradeActionTypeEx.SellToOpen;                                    
                                    break;
                                default:
                                    throw new ArgumentException($"Unexpected TradeActionType: {currentPosition.AssetType}");
                            }

                            // try to get most recent order that matches the current position
                            var positionOrders = allOrders.Where(order => order.Symbol.Equals(currentPosition.Symbol, StringComparison.InvariantCultureIgnoreCase));
                            var mostRecentOrderForPosition = positionOrders
                                .Where(order => order.Status == OrderStatusType.FLL && order.Type == tradeAction)
                                .OrderByDescending(order => order.FilledCanceled.Value)
                                .FirstOrDefault();

                            if (mostRecentOrderForPosition is null) 
                            {
                                // no original order found for current position - seems like it shouldn't happen
                                _logger.LogWarning($"[{nameof(TimedExitService)}] No {currentPosition.LongShort} order found since {ordersFromDate.Date} " +
                                    $"for the {currentPosition.Symbol} position. Can't verify duration of position, skipping.");
                                continue;
                            }

                            // see if the order was created by us - assume it was us if the filled date and column timestamp are within a few minutes of each other
                            if (_systemOptions.EnforceLastFilledDate && 
                                tradeCoordinatorItem.AssetType != TradeAssetType.EquityOTC && tradeCoordinatorItem.AssetType != TradeAssetType.Option && // don't enforce last filled date for options and OTC stocks
                                (!tradeCoordinatorItem.LastFilledDate.HasValue ||
                                 !tradeCoordinatorItem.LastFilledDate.Value.UtcDateTime.EqualWithinRange(mostRecentOrderForPosition.FilledCanceled.Value, TimeSpan.FromMinutes(5))))
                            {
                                _logger.LogWarning($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position was not created by MetaTech, skipping.");
                                continue;
                            }                           

                            // if the filled date is more than timed exit days old, consider closing this position
                            var timedExitFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(tradeCoordinatorItem.TimedExitDays);
                            if (mostRecentOrderForPosition.FilledCanceled.Value.Date <= timedExitFromDate)
                            {
                                _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position triggered for timed exit, " +
                                    $"filled on {mostRecentOrderForPosition.FilledCanceled.Value}.");                                

                                var optionExpiringSoon = currentPosition.AssetType == AssetType.OP && 
                                    quote.ExpirationDate.Value.SubtractBusinessDays(2).Date >= DateTime.Now.Date;

                                // if position is an options contract and is worthless let the position remain - nothing to lose at this point.
                                if (currentPosition.AssetType == AssetType.OP && quote.Last <= .01)
                                {
                                    _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position currently has no value, no action taken.");
                                    continue;
                                } 
                                // if position is in the profit or it's an options position expiring soon go ahead and close it
                                else if (currentPosition.OpenProfitLoss >= 0 || optionExpiringSoon || !_timedExitOptions.StopLimitMoveOffsetPercent.HasValue)
                                {
                                    if (currentPosition.OpenProfitLoss >= 0)
                                    {
                                        _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position is in the profit, closing...");
                                    }
                                    else if (optionExpiringSoon)
                                    {
                                        _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position expires on {quote.ExpirationDate.Value}, closing...");
                                    }

                                    TradeActionType exitTradeAction;
                                    switch (assetTypeFilter)
                                    {
                                        case TradeAssetType.Equity:
                                        case TradeAssetType.EquityOTC:
                                            exitTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionType.SELL : TradeActionType.BUYTOCOVER);
                                            break;
                                        case TradeAssetType.Future:
                                            exitTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionType.SELL : TradeActionType.BUY);
                                            break;
                                        case TradeAssetType.Option:
                                            exitTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE);
                                            break;
                                        default:
                                            throw new ArgumentException($"Unexpected asset type: {assetTypeFilter}");
                                    }

                                    // first cancel existing limit orders
                                    await CancelOpenOrdersAsync(positionOrders, authToken);
                                    await Task.Delay(OrderFillDelayMs * 2); // give the stupid api enough time to cancel orders

                                    // calculate limit price for OTC stocks
                                    double? limitPrice = null;
                                    if (tradeCoordinatorItem.AssetType == TradeAssetType.EquityOTC)
                                    {
                                        limitPrice = Math.Round(quote.Last, 2, MidpointRounding.AwayFromZero);
                                    }

                                    // now sell or buy to cover to get out of this position
                                    var closePositionOrder = CreateSingleOrder(currentPosition.Symbol, currentPosition.AssetType, exitTradeAction, limitPrice, new OrderDuration(DurationType.GTC), currentPosition.Quantity);
                                    sendOrderSuccess = await SendOrderAsync(account, closePositionOrder, tradeCoordinatorItem, quote, authToken, cancellationToken, autoRetry: true);
                                    if (sendOrderSuccess)
                                    {
                                        var profitOrLoss = currentPosition.OpenProfitLoss >= 0 ? "profit" : "loss";
                                        _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position closed, " +
                                            $"{profitOrLoss}: {currentPosition.OpenProfitLoss.ToMoneyFormat()}.");
                                        ++positionsClosed;
                                    }
                                    else
                                    {
                                        ++unprocessedCount;
                                    }
                                }
                                else // position is in the red, instead of closing we'll move the stop limit closer to current price to at least give it a chance to recover.
                                {  
                                    _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} is in a losing position, moving stop limit...");
                                    
                                    TradeActionType exitOrderTradeAction;
                                    TradeActionTypeEx stopLimitTradeAction;

                                    switch (assetTypeFilter)
                                    {
                                        case TradeAssetType.Equity:
                                        case TradeAssetType.EquityOTC:                                            
                                            exitOrderTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionType.BUY : TradeActionType.SELLSHORT);
                                            stopLimitTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover);
                                            break;
                                        case TradeAssetType.Future:                                            
                                            exitOrderTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionType.BUY : TradeActionType.SELL);
                                            stopLimitTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.Buy);
                                            break;
                                        case TradeAssetType.Option:
                                            exitOrderTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionType.BUYTOOPEN : TradeActionType.SELLTOOPEN);
                                            stopLimitTradeAction = (currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.SellToClose : TradeActionTypeEx.BuyToClose);
                                            break;
                                        default:
                                            throw new ArgumentException($"Unexpected asset type: {assetTypeFilter}");
                                    }

                                    // calculate new stop limit % from current price
                                    var tradeDetailItem = new TradeDetailItem { Symbol = currentPosition.Symbol };
                                    var offSetMultiplier = (currentPosition.LongShort == PositionType.Long ? 1 - _timedExitOptions.StopLimitMoveOffsetPercent.Value :
                                        1 + _timedExitOptions.StopLimitMoveOffsetPercent.Value);
                                    var newStopLimit = quote.Last * offSetMultiplier;
                                    
                                    // round to correct decimal/tick value
                                    if (tradeCoordinatorItem.AssetType == TradeAssetType.Future)
                                    {
                                        var futuresValue = GetFuturesValue(tradeCoordinatorItem.Symbol);
                                        tradeDetailItem.StopLimit = newStopLimit.RoundTicks(futuresValue.Tick, futuresValue.Decimals, TickRounding.RoundClosest);
                                    }
                                    else
                                    {
                                        tradeDetailItem.StopLimit = Math.Round(newStopLimit, 2, MidpointRounding.AwayFromZero);
                                    }

                                    // get current stop limit order
                                    var stopLimitOrder = positionOrders.Where(order =>
                                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                                         order.Type == stopLimitTradeAction && order.Legs.First().OrderType == OrderTypeEx.StopMarket)
                                        .FirstOrDefault();

                                    // see if we're going to use the new calculated price or stick with the existing stop limit
                                    if (stopLimitOrder != null)
                                    {
                                        var keepExistingStopLimit = (currentPosition.LongShort == PositionType.Long && stopLimitOrder.StopPrice > tradeDetailItem.StopLimit) ||
                                            (currentPosition.LongShort == PositionType.Short && stopLimitOrder.StopPrice < tradeDetailItem.StopLimit);

                                        if (keepExistingStopLimit)
                                        {
                                            ++unprocessedCount;
                                            _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position existing stop limit of " +
                                                $"({stopLimitOrder.StopPriceText}) is closer to current price than recalculated stop limit ({tradeDetailItem.StopLimit}). No changes.");
                                            continue;
                                        }
                                    }
                                    else
                                    {
                                        _logger.LogWarning($"[{nameof(TimedExitService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position does not have a stop limit order. Creating one.");
                                    }

                                    // try to get existing target limit price
                                    var targetLimitOrder = positionOrders.Where(order =>
                                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                                         order.Type == stopLimitTradeAction && order.Legs.First().OrderType == OrderTypeEx.Limit)
                                        .FirstOrDefault();

                                    if (targetLimitOrder != null)
                                    {
                                        tradeDetailItem.TargetLimit = targetLimitOrder.LimitPrice;
                                    }
                                    else
                                    {
                                        SendEmailAlert("Missing Target Limit Order", 
                                            $"{currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position does not have a target exit limit order. Moving stop limit without a target limit.");
                                    }

                                    // cancel existing exit orders
                                    var openExitOrders = new List<AccountOrderResponse>() { stopLimitOrder, targetLimitOrder };
                                    await CancelOrdersAsync(openExitOrders, authToken);
                                    await Task.Delay(OrderFillDelayMs * 2); // give the stupid api enough time to cancel orders

                                    try
                                    {
                                        // create and send new exit bracket order
                                        if (targetLimitOrder != null)
                                        {
                                            var exitLimitBracketOrder = CreateExitBracketOrder(tradeDetailItem, currentPosition.AssetType, exitOrderTradeAction, quote, Math.Abs(currentPosition.Quantity));
                                            sendOrderSuccess = await SendOrderAsync(account, exitLimitBracketOrder, null, quote, authToken, cancellationToken, autoRetry: false);
                                        }
                                        else
                                        {
                                            // send a new stop limit order even though a target limit order doesn't exist
                                            var exitLimitBracketOrder = CreateExitOrders(tradeDetailItem, currentPosition.AssetType, exitOrderTradeAction, Math.Abs(currentPosition.Quantity));
                                            sendOrderSuccess = await SendOrderAsync(account, exitLimitBracketOrder.First(), null, quote, authToken, cancellationToken, autoRetry: false);
                                        }
                                    }
                                    catch (InvalidTickValueException itex) when (tradeCoordinatorItem.AssetType == TradeAssetType.Option)
                                    {
                                        // this can happen with options contracts where the limit prices have to be in demoninations of .05 or whatever.
                                        // recalculate the limit prices with the correct tick value and send the order again.
                                        double tickValue;
                                        if (itex.RequiredTickValue.HasValue)
                                        {
                                            tickValue = itex.RequiredTickValue.Value;
                                        }
                                        else
                                        {
                                            tickValue = 0.05; // use this as the default value
                                            _logger.LogWarning($"[{nameof(TimedExitService)}] {nameof(InvalidTickValueException)}.{nameof(InvalidTickValueException.RequiredTickValue)} " +
                                                $"is null, using {tickValue} as the default. Original error message: {itex.Message}");
                                        }

                                        _logger.LogWarning($"[{nameof(TimedExitService)}] Rounding error with {currentPosition.AssetType} exit order(s) for {quote.Symbol}: {itex.Message}." +
                                            $"{Environment.NewLine}Re-rounding exit limit prices using tick value {tickValue} and resending.");                                                                             

                                        // try to cancel sent orders and start over with a fresh order
                                        var recentOrders = await _tradeStationApiClient.GetAccountOrdersAsync(account, DateTimeOffset.UtcNow.Date, authToken);
                                        var recentOptionsContractOrders = recentOrders.Where(order => order.AssetType == AssetType.OP &&
                                            order.Symbol.Equals(currentPosition.Symbol, StringComparison.InvariantCultureIgnoreCase));
                                        await CancelOpenOrdersAsync(recentOptionsContractOrders, authToken);
                                        await Task.Delay(OrderFillDelayMs); // give the stupid api enough time to cancel orders

                                        tradeDetailItem.StopLimit = tradeDetailItem.StopLimit.RoundTicks(tickValue, 2);

                                        // create and send new exit bracket order
                                        if (targetLimitOrder != null)
                                        {
                                            tradeDetailItem.TargetLimit = tradeDetailItem.TargetLimit.RoundTicks(tickValue, 2);
                                            var exitLimitBracketOrder = CreateExitBracketOrder(tradeDetailItem, currentPosition.AssetType, exitOrderTradeAction, quote, Math.Abs(currentPosition.Quantity));
                                            sendOrderSuccess = await SendOrderAsync(account, exitLimitBracketOrder, null, quote, authToken, cancellationToken, autoRetry: false);
                                        }
                                        else
                                        {
                                            // send a new stop limit order even though a target limit order doesn't exist
                                            var exitLimitBracketOrder = CreateExitOrders(tradeDetailItem, currentPosition.AssetType, exitOrderTradeAction, Math.Abs(currentPosition.Quantity));
                                            sendOrderSuccess = await SendOrderAsync(account, exitLimitBracketOrder.First(), null, quote, authToken, cancellationToken, autoRetry: false);
                                        }
                                    }

                                    if (sendOrderSuccess)
                                    {
                                        var stopLimitPrice = stopLimitOrder?.StopPriceText ?? "(none)";
                                        _logger.LogInformation($"[{nameof(TimedExitService)}] {currentPosition.Symbol} stop limit price moved from {stopLimitPrice} to {tradeDetailItem.StopLimit}.");
                                        ++stopLimitOrdersMoved;
                                    } 
                                }
                            }
                        }
                        catch (AuthenticationException aex)
                        {
                            _lastException = aex;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            _logger.LogError(aex, $"[{nameof(TimedExitService)}] Authentication error while processing {currentPosition.Symbol}{retrying}");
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
                            _logger.LogError(tex, $"[{nameof(TimedExitService)}] {message} while processing {currentPosition.Symbol}{retrying}");
                            ++errorCount;
                        }
                        catch (TaskCanceledException tce)
                        {
                            _lastException = tce;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                            _logger.LogError(tce, $"[{nameof(TimedExitService)}] {message} while processing {currentPosition.Symbol}{retrying}");
                            ++errorCount;
                        }
                        catch (Exception ex)
                        {
                            _lastException = ex;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            _logger.LogError(ex, $"[{nameof(TimedExitService)}] Error while processing {currentPosition.Symbol}: {ex.Message}{retrying}");
                            ++errorCount;
                        }
                    }

                    stopWatch.Stop();
                    var elapsed = stopWatch.Elapsed;
                    var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);

                    if (positionsClosed > 0 || stopLimitOrdersMoved > 0)
                    {
                        _logger.LogInformation($"[{nameof(TimedExitService)}] {positionsClosed} {assetTypeFilter} positions closed, " +
                            $"{stopLimitOrdersMoved} stop limit orders moved, {unprocessedCount} unprocessed, {errorCount} errors, elapsed time: {elapsedTime}");
                        return;
                    }
                    else if (!currentPositions.Any())
                    {
                        _logger.LogInformation($"[{nameof(TimedExitService)}] No open {assetTypeFilter} positions to close, elapsed time: {elapsedTime}");
                        return;
                    }
                    else if (errorCount == 0)
                    {
                        _logger.LogInformation($"[{nameof(TimedExitService)}] No {assetTypeFilter} positions closed or modified at this time, elapsed time: {elapsedTime}");
                        return;
                    }
                    else
                    {
                        _logger.LogInformation($"[{nameof(TimedExitService)}] No {assetTypeFilter} positions closed or modified but {errorCount} errors, elapsed time: {elapsedTime}");
                    }
                }
                catch (AuthenticationException aex)
                {
                    _lastException = aex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError($"[{nameof(TimedExitService)}] Authentication error: {aex.Message}{retrying}", aex);
                }
                catch (TimeoutException tex)
                {
                    _lastException = tex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tex, $"[{nameof(TimedExitService)}] {tex.Message}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    _lastException = tce;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tce, $"[{nameof(TimedExitService)}] {tce.Message}{retrying}");
                }
                catch (Exception ex)
                {
                    _lastException = ex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(TimedExitService)}] Error: {ex.Message}{retrying}");
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(500);
                }
            }

            if (attempt == maxAttempts)
            {
                _logger.LogCritical($"[{nameof(TimedExitService)}] Failed to run main TimedExit loop after {attempt} attempts.");
            }

            if (errorCount > 0 || _lastException != null)
            {
                // should only reach here if everything failed
                SendFailureAlert($"Critical failure, no {assetTypeFilter} positions closed.");
            }
        }

        private async Task<IEnumerable<TradeCoordinatorItem>> GetTimedExitTradeCoordinatorItemsAsync(TradeAssetType assetType, CancellationToken cancellationToken)
        {
            var tradeCoordinatorItems = new List<TradeCoordinatorItem>();
            var tradeCoordinatorItemAsyncList =
                _tradeCoordinatorRepository.GetTimedExitTradeCoordinatorItemsAsync(_tradeStationApiOptions.AccountId, assetType, cancellationToken);

            await foreach (var tradeCoordinatorItem in tradeCoordinatorItemAsyncList)
            {
                tradeCoordinatorItems.Add(tradeCoordinatorItem);
            }

            return tradeCoordinatorItems;
        }
    }
}
