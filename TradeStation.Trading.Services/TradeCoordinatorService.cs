using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.TradeLogic;
using TradeStation.Trading.Services.Models;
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
    public class TradeCoordinatorService : TradingServiceBase, IServiceOptions<TradeCoordinatorOptions>
    {
        private enum PositionActionType
        {
            None,
            CreateNew,
            SupplementExisting,
            ReverseLongToShort,
            ReverseShortToLong
        }

        private readonly EarningsCalendarService _earningsCalendarService;
        private readonly ILogger<TradeCoordinatorService> _logger;        
        private readonly DateTime _ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(20);

        public TradeCoordinatorService(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(nameof(TradeCoordinatorService), tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _earningsCalendarService = new EarningsCalendarService(earningsCalendarClient, loggerFactory);
            _logger = loggerFactory?.CreateLogger<TradeCoordinatorService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public TradeCoordinatorOptions Options => _tradeCoordinatorOptions;

        public async Task RunAsync(TradeAssetType assetTypeFilter, CancellationToken cancellationToken)
        {
            if (_tradeCoordinatorOptions.AllowedTradeType == TradeType.None)
            {
                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No {assetTypeFilter} trades to process because all trade types are disabled.");
                return;
            }

            var tradeType = _tradeCoordinatorOptions.AllowedTradeType != TradeType.Both ? $"{_tradeCoordinatorOptions.AllowedTradeType}" : "trade";
            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Checking for {assetTypeFilter} {tradeType} orders...");

            int successCount = 0, unprocessedCount = 0, errorCount = 0, tradeCoordinatorItemsCount = 0;
            double totalPositionCost = 0, totalPositionCredit = 0;

            TimeSpan elapsed;
            string elapsedTime = null;
            var stopWatch = new Stopwatch();
            stopWatch.Start();

            const int maxAttempts = 3;
            int attempt;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Task cancellation requested, exiting...");
                    return;
                }

                try
                {
                    var authToken = await GetAuthTokenAsync();
                    if (string.IsNullOrEmpty(authToken))
                    {
                        _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Cannot process any trades until {_tradeStationApiOptions.AccountId} authenticates.");
                        return;
                    }

                    TradeOrderType? orderTypeFilter;
                    switch (_tradeCoordinatorOptions.AllowedTradeType)
                    {
                        case TradeType.Long:
                            orderTypeFilter = TradeOrderType.Buy;
                            break;
                        case TradeType.Short:
                            orderTypeFilter = TradeOrderType.Short;
                            break;
                        case TradeType.Both:
                            orderTypeFilter = null;
                            break;
                        default:
                            throw new ArgumentException($"Unexpected order type: {_tradeCoordinatorOptions.AllowedTradeType}");
                    }

                    // get list of trade coordinator items from db
                    var tradeCoordinatorItems = await GetNewTradeCoordinatorItemsAsync(assetTypeFilter, orderTypeFilter, cancellationToken);
                    if (!tradeCoordinatorItems.Any())
                    {
                        _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No new {assetTypeFilter} {tradeType} orders to process.");
                        return;
                    }

                    // load upcoming earnings calendars for equity based assets
                    var upcomingEarningsTradeCoordinatorItems = Enumerable.Empty<TradeCoordinatorItem>();
                    if (assetTypeFilter == TradeAssetType.Equity || assetTypeFilter == TradeAssetType.EquityOTC || assetTypeFilter == TradeAssetType.Option)
                    {
                        try
                        {
                            var maxTimedExitDays = tradeCoordinatorItems.Max(tradeCoordinatorItems => tradeCoordinatorItems.TimedExitDays);
                            var earningsStartDate = DateTime.Now.ToEasternStandardTime().Date;
                            var earningsEndDate = earningsStartDate.AddBusinessDays(maxTimedExitDays - 1);

                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Downloading symbols with earnings from {earningsStartDate.ToShortDateString()} to {earningsEndDate.ToShortDateString()}.");
                            var upcomingEarnings = await _earningsCalendarService.GetEarningsCalendarsAsync(earningsStartDate, earningsEndDate);

                            if (upcomingEarnings != null && upcomingEarnings.Any())
                            {
                                upcomingEarningsTradeCoordinatorItems = tradeCoordinatorItems.Where(tci =>
                                    upcomingEarnings.FirstOrDefault(earnings => earnings.Symbol.Equals(tci.Symbol, StringComparison.InvariantCultureIgnoreCase)) != null);

                                if (upcomingEarningsTradeCoordinatorItems.Any())
                                {
                                    unprocessedCount += upcomingEarningsTradeCoordinatorItems.Count();
                                    var upcomingEarningsSymbols = upcomingEarningsTradeCoordinatorItems.Select(tci => tci.Symbol).OrderBy(symbol => symbol);
                                    _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] The following symbols have upcoming earnings and won't be traded: {upcomingEarningsSymbols.CommaSeparated()}");
                                }
                                else
                                {
                                    _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] No TradeCoordinator symbols have upcoming earnings.");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"[{nameof(TradeCoordinatorService)}] Error downloading earnings calendars: {ex.Message}");
                        }
                    }

                    // rank by opportunity value, excluding symbols with upcoming earnings
                    var rankedTradeCoordinatorItems = tradeCoordinatorItems
                        .Except(upcomingEarningsTradeCoordinatorItems)
                        .Where(tci => tci.Opportunity.HasValue)
                        .OrderBy(tci => tci.Opportunity)
                        .Union(tradeCoordinatorItems.Where(tci => !tci.Opportunity.HasValue))
                        .Take(_tradeCoordinatorOptions.MaxOpportunityNumber);

                    if (!rankedTradeCoordinatorItems.Any())
                    {
                        _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No new {assetTypeFilter} {tradeType} orders to process after ranking and exlcuding upcoming earnings symbols.");
                        return;
                    }

                    tradeCoordinatorItemsCount = rankedTradeCoordinatorItems.Count();
                    var logMessage = $"{tradeCoordinatorItemsCount} {orderTypeFilter} trades selected and ranked for processing.";

                    if (upcomingEarningsTradeCoordinatorItems.Any())
                    {
                        logMessage += $" {upcomingEarningsTradeCoordinatorItems.Count()} symbols excluded due to upcoming earnings.";
                    }
                    _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] {logMessage}");

                    AccountType accountType;
                    AssetType assetType;

                    // map account/asset types and pre-load contract-specific data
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
                         // await LoadOptionsContractsAsync();
                            accountType = AccountType.Margin;
                            assetType = AssetType.OP;
                            break;

                        default:
                            throw new ArgumentException($"Unexpected asset type: {assetTypeFilter}");
                    }

                    // get quotes for all symbols, including options quotes if options is the asset type
                    var compoundQuotes = await GetQuotesAsync(assetTypeFilter, tradeCoordinatorItems, authToken);
                    if (compoundQuotes is null || !compoundQuotes.Any())
                    {
                        _logger.LogError($"[{nameof(TradeCoordinatorService)}] Unable to get quotes for any symbols");
                        errorCount = 1; // make sure errorCount > 0 so it will trigger a critical failure alert
                        break;
                    }

                    // get equities or futures account
                    var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                    var account = accounts?.FirstOrDefault(acct => acct.Type == accountType && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                    if (account is null)
                    {
                        throw new Exception($"No valid {accountType} account found for {_tradeStationApiOptions.AccountId}");
                    }

                    // get recent account orders                    
                    var allRecentOrders = (await _tradeStationApiClient.GetAccountOrdersAsync(account, _ordersFromDate, authToken))
                        .Where(order => order.AssetType == assetType);

                    // get all current equities, futures, or options positions
                    var allPositions = (await _tradeStationApiClient.GetAccountPositionsAsync(account, authToken))
                        .Where(pos => pos.AssetType == assetType);

                    // loop through all the symbols and place appropriate buy, short, sell, buy to cover orders, etc  
                    foreach (var tradeCoordinatorItem in rankedTradeCoordinatorItems)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Task cancellation requested, exiting...");
                            return;
                        }

                        // if time went beyond the closing bell, exit processing and send a failure alert 
                        if (DateTime.Now.AfterTradingHours() && !Debugger.IsAttached)
                        {
                            stopWatch.Stop();
                            elapsed = stopWatch.Elapsed;
                            elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);

                            var unevaluated = tradeCoordinatorItemsCount - successCount - unprocessedCount; // unprocessedCount also includes errorCount
                            SendElevatedAlert("Trade Processing Not Completed", $"{assetTypeFilter} order processing went beyond trading hours, {unevaluated} symbols not evaluated, elapsed time: {elapsedTime}");
                            break;
                        }

                        var compoundQuote = compoundQuotes.SingleOrDefault(quote => quote.UnderlyingSymbol.Equals(tradeCoordinatorItem.Symbol, StringComparison.InvariantCultureIgnoreCase));
                        if (compoundQuote != null)
                        {
                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] {compoundQuote.Symbol} current price: ${compoundQuote.Active.LastPriceDisplay}");
                        }
                        else
                        {
                            _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No quotes found for {tradeCoordinatorItem.Symbol}. Skipping.");
                            ++unprocessedCount;
                            continue;
                        }

                        // note: in the case of options it's fine that we're only filtering orders for the underlying symbol instead of the active position symbol, because
                        // those orders are only used to cancel outstanding limit orders for supplementing and reversing positions - a strategy we don't do with options.
                        var symbolOrders = allRecentOrders.Where(order => order.Symbol.Equals(tradeCoordinatorItem.Symbol, StringComparison.InvariantCultureIgnoreCase));
                        var result = await ProcessTradeCoordinatorItem(tradeCoordinatorItem, account, allPositions, symbolOrders, compoundQuote, assetType, authToken, cancellationToken);

                        if (result.Success && result.PositionCost > 0)
                        {
                            ++successCount;
                            totalPositionCost += result.PositionCost;
                            totalPositionCredit += result.PositionCredit;
                        }
                        else
                        {
                            if (result.ErrorOccurred)
                            {
                                ++errorCount;
                            }
                            ++unprocessedCount;
                        }
                    }

                    break;
                }
                catch (AuthenticationException aex)
                {
                    _lastException = aex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(aex, $"[{nameof(TradeCoordinatorService)}] Authentication error: {aex.Message}{retrying}");
                }
                catch (ApplicationException apx)
                {
                    _lastException = apx;
                    _logger.LogError(apx, $"[{nameof(TradeCoordinatorService)}] {apx.Message}");
                    break;
                }
                catch (TimeoutException tex)
                {
                    _lastException = tex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tex, $"[{nameof(TradeCoordinatorService)}] {tex.Message}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    _lastException = tce;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tce, $"[{nameof(TradeCoordinatorService)}] {tce.Message}{retrying}");
                }
                catch (AggregateException agg)
                {
                    _lastException = agg;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    foreach (var ex in agg.InnerExceptions)
                    {
                        _logger.LogError(ex, $"[{nameof(TradeCoordinatorService)}] DoWorkAsync error: {ex.Message}{retrying}");
                    }
                }
                catch (Exception ex)
                {
                    _lastException = ex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(TradeCoordinatorService)}] DoWorkAsync error: {ex.Message}{retrying}");
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(500);
                }
            }

            if (stopWatch.IsRunning)
            {
                stopWatch.Stop();
                elapsed = stopWatch.Elapsed;
                elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);
            }

            if (successCount > 0)
            {
                _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Sent {successCount} {assetTypeFilter} orders totaling " +
                    $"{totalPositionCost.ToMoneyFormat()}, {unprocessedCount} not processed, {errorCount} errors, elapsed time: {elapsedTime}");
                return;
            }
            else if (successCount == 0 && errorCount == 0)
            {
                _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] No {assetTypeFilter} trades processed, elapsed time: {elapsedTime}");
                return;
            }
            else if (attempt == maxAttempts)
            {
                _logger.LogCritical($"[{nameof(TradeCoordinatorService)}] Failed to run main TradeCoordinator loop after {attempt} attempts, elapsed time: {elapsedTime}");
            }

            if (errorCount > 0 || _lastException != null)
            {
                // should only reach here if everything failed
                SendFailureAlert($"Critical failure, no {assetTypeFilter} trades processed.");
            }
        }

        private async Task<TradeResult> ProcessTradeCoordinatorItem(TradeCoordinatorItem tradeCoordinatorItem,
            AccountResponse account, IEnumerable<AccountPositionResponse> allPositions, IEnumerable<AccountOrderResponse> allOrders,
            CompoundQuote compoundQuote, AssetType assetType, string authToken, CancellationToken cancellationToken)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            if (allPositions is null)
            {
                throw new ArgumentNullException(nameof(allPositions));
            }
            if (allOrders is null)
            {
                throw new ArgumentNullException(nameof(allOrders));
            }
            if (compoundQuote is null)
            {
                throw new ArgumentNullException(nameof(compoundQuote));
            }

            const int maxAttempts = 3;
            int attempt;
            TradeResult tradeResult = null;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Task cancellation requested, exiting...");
                    return tradeResult;
                }

                tradeResult = new TradeResult(); // reset for each retry interation

                try
                {
                    // check if this symbol has repeatedly errored out
                    if (tradeCoordinatorItem.FailedAttempts >= 3)
                    {
                        _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] {tradeCoordinatorItem.Symbol} already has {tradeCoordinatorItem.FailedAttempts} " +
                            $"failed trade attempts, last error: {tradeCoordinatorItem.LastErrorMessage}. Skipping this symbol");
                        return tradeResult;
                    }

                    // only proceeed if this stock is currently within our desired price range
                    if (!compoundQuote.Underlying.Last.Between(tradeCoordinatorItem.EntryLower, tradeCoordinatorItem.EntryUpper))
                    {
                        _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] {tradeCoordinatorItem.Symbol} " +
                            $"is not curently within the desired range of ${tradeCoordinatorItem.EntryLower} to ${tradeCoordinatorItem.EntryUpper}. Skipping this symbol.");
                        return tradeResult;
                    }

                    // buying or selling
                    TradeActionType tradeAction;
                    switch (tradeCoordinatorItem.OrderType)
                    {
                        case TradeOrderType.Buy:
                            {
                                if (_tradeCoordinatorOptions.AllowedTradeType != TradeType.Long && _tradeCoordinatorOptions.AllowedTradeType != TradeType.Both)
                                {
                                    _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] {tradeCoordinatorItem.Symbol} not processed because long orders are disabled.");
                                    return tradeResult;
                                }

                                switch (assetType)
                                {
                                    case AssetType.EQ:
                                        tradeAction = TradeActionType.BUY;
                                        break;
                                    case AssetType.FU:
                                        tradeAction = TradeActionType.BUY;
                                        break;
                                    case AssetType.OP:
                                        tradeAction = TradeActionType.BUYTOOPEN;
                                        break;
                                    default:
                                        throw new ArgumentException($"Unexpected AssetType: {assetType}");
                                }
                                break;
                            }
                        case TradeOrderType.Short:
                            {
                                if (_tradeCoordinatorOptions.AllowedTradeType != TradeType.Short && _tradeCoordinatorOptions.AllowedTradeType != TradeType.Both)
                                {
                                    _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] {tradeCoordinatorItem.Symbol} not processed because short orders are disabled.");
                                    return tradeResult;
                                }

                                switch (assetType)
                                {
                                    case AssetType.EQ:
                                        tradeAction = TradeActionType.SELLSHORT;
                                        break;
                                    case AssetType.FU:
                                        tradeAction = TradeActionType.SELL;
                                        break;
                                    case AssetType.OP:
                                        tradeAction = TradeActionType.SELLTOOPEN;
                                        break;
                                    default:
                                        throw new ArgumentException($"Unexpected AssetType: {assetType}");
                                }
                                break;
                            }
                        default:
                            throw new ApplicationException($"Unsupported TradeOrderType: {tradeCoordinatorItem.OrderType}");
                    }                                       

                    // get pre-calculated stop and exit limits for this symbol
                    var decimals = tradeCoordinatorItem.AssetType == TradeAssetType.Future ? GetFuturesValue(tradeCoordinatorItem.Symbol).Decimals : 2;
                    var lastPrice = Math.Round(compoundQuote.Underlying.Last, decimals, MidpointRounding.AwayFromZero);
                    var tradeDetailItem = await _tradeCoordinatorRepository.GetTradeDetailItemAsync(tradeCoordinatorItem.Symbol, lastPrice, cancellationToken);
                    if (tradeDetailItem is null)
                    {
                        _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No trade detail record found that corresponds to {tradeCoordinatorItem.Symbol} and {lastPrice.ToMoneyFormat()}. Skipping this symbol.");
                        return tradeResult;
                    }

                    _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Found trade detail record for {tradeDetailItem.Symbol} and {lastPrice.ToMoneyFormat()}, " +
                        $"stop limit = {tradeDetailItem.StopLimit.ToMoneyFormat()}, target limit = {tradeDetailItem.TargetLimit.ToMoneyFormat()}");
                                        
                    double? limitOrderPrice = null;
                    if (tradeCoordinatorItem.AssetType == TradeAssetType.EquityOTC)
                    {
                        // calculate limit order price                       
                        limitOrderPrice = CalculateLimitOrderPrice(tradeAction, compoundQuote.Active);
                    } 
                    else if (tradeCoordinatorItem.AssetType == TradeAssetType.Option)
                    {
                        // don't order more options contracts if there's already an existing position based on the underlying stock
                        var existingOptionsPosition = allPositions.FirstOrDefault(position => position.Symbol.StartsWith($"{compoundQuote.UnderlyingSymbol} "));                        
                        if (existingOptionsPosition != null)
                        { 
                            _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No {tradeCoordinatorItem.AssetType} {tradeCoordinatorItem.OrderType} order placed for " +
                                $"{compoundQuote.Symbol} because the underlying symbol ({compoundQuote.UnderlyingSymbol}) already has an open position: {existingOptionsPosition.Symbol}");
                            return tradeResult;
                        }

                        // calculate limit order price
                        limitOrderPrice = CalculateLimitOrderPrice(TradeActionType.BUYTOOPEN, compoundQuote.Active); // always BUYTOOPEN with options since both calls and puts are long orders
                    }

                    // get account buying power
                    var accountBalance = await _tradeStationApiClient.GetAccountBalanceAsync(account, authToken);

                    // see if there's an open position for this symbol
                    var positionAction = PositionActionType.CreateNew;
                    var currentPosition = allPositions.FirstOrDefault(position => position.Symbol.Equals(compoundQuote.Symbol, StringComparison.InvariantCultureIgnoreCase));

                    if (currentPosition != null && tradeCoordinatorItem.AssetType != TradeAssetType.Option) // current open position for this symbol, determine whether to supplement it or reverse it
                    {
                        // determine what action to take based on current position and trade coordinator trade action type      
                        if ((tradeCoordinatorItem.OrderType == TradeOrderType.Buy && currentPosition.LongShort == PositionType.Long) ||
                            (tradeCoordinatorItem.OrderType == TradeOrderType.Short && currentPosition.LongShort == PositionType.Short))
                        {
                            positionAction = PositionActionType.SupplementExisting;
                        }
                        else if (tradeCoordinatorItem.OrderType == TradeOrderType.Buy && currentPosition.LongShort == PositionType.Short)
                        {
                            positionAction = PositionActionType.ReverseShortToLong;
                        }
                        else if (tradeCoordinatorItem.OrderType == TradeOrderType.Short && currentPosition.LongShort == PositionType.Long)
                        {
                            positionAction = PositionActionType.ReverseLongToShort;
                        }
                        else
                        {
                            positionAction = PositionActionType.None;
                        }

                        var positionMarketValue = Math.Abs(currentPosition.MarketValue);
                        var currentQuantity = Math.Abs(currentPosition.Quantity);
                        _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Found existing {currentPosition.LongShort} position for {currentPosition.Symbol} with {currentQuantity} shares.");

                        TradeActionTypeEx tradeActionType;
                        switch (currentPosition.AssetType)
                        {
                            case AssetType.EQ:
                                tradeActionType = currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.SellShort;
                                break;
                            case AssetType.FU:
                                tradeActionType = currentPosition.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.Sell;
                                break;
                            case AssetType.OP:
                            default:
                                throw new ArgumentException($"Unexpected TradeActionType: {currentPosition.AssetType}");
                        }

                        // see if the order was created by us - assume it was us if the filled date and column timestamp are within a few minutes of each other
                        if (_systemOptions.EnforceLastFilledDate && 
                            tradeCoordinatorItem.AssetType != TradeAssetType.EquityOTC && tradeCoordinatorItem.AssetType != TradeAssetType.Option) // don't enforce last filled date for options and OTC stocks
                        {
                            // try to get most recent order that matches the current position
                            var mostRecentOrderForPosition = allOrders.Where(order => order.Status == OrderStatusType.FLL && order.Type == tradeActionType)
                                .OrderByDescending(order => order.FilledCanceled.Value)
                                .FirstOrDefault();

                            if (mostRecentOrderForPosition is null) // no original order found for current position - seems like it shouldn't happen
                            {
                                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No {currentPosition.LongShort} order found since {_ordersFromDate.Date} " +
                                    $"for the {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position. Can't verify last filled date, skipping.");
                                return tradeResult;
                            }
                            else if (!tradeCoordinatorItem.LastFilledDate.HasValue ||
                                !tradeCoordinatorItem.LastFilledDate.Value.UtcDateTime.EqualWithinRange(mostRecentOrderForPosition.FilledCanceled.Value, TimeSpan.FromMinutes(5)))
                            {
                                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] {currentPosition.Symbol} {tradeCoordinatorItem.AssetType} position was not created by MetaTech, skipping.");
                                return tradeResult;
                            }
                        }

                        switch (positionAction)
                        {
                            case PositionActionType.SupplementExisting: // supplement existing long or short position 
                                {
                                    // don't compound a losing position
                                    if (currentPosition.OpenProfitLoss < 0)
                                    {
                                        _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Not supplementing {currentPosition.Symbol} because it's already in a losing position.");
                                        return tradeResult;
                                    }

                                    var additionalQuantity = CalculateQuantity(tradeCoordinatorItem, compoundQuote.Active.Last, 
                                        accountBalance.RealTimeBuyingPower, positionMarketValue, currentPosition.Quantity);

                                    if (additionalQuantity > 0)
                                    {
                                        if (currentPosition.AssetType != AssetType.OP)
                                        {
                                            // first cancel any open orders (typically exit and stop limits)
                                            await CancelOpenOrdersAsync(allOrders, authToken);

                                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Supplementing existing {currentPosition.Symbol} {currentPosition.LongShort} position of " +
                                                $"{currentQuantity} shares with an additional {additionalQuantity} shares.");

                                            // supplement existing position with new limit orders                          
                                            var totalQuantity = currentQuantity + additionalQuantity;
                                            var supplementPositionOrder = CreateSupplementalBracketOrder(tradeDetailItem, assetType, tradeAction, compoundQuote.Underlying.Last, limitOrderPrice, additionalQuantity, totalQuantity);

                                            tradeResult.Success = await SendOrderAsync(account, supplementPositionOrder, tradeCoordinatorItem, compoundQuote.Active, authToken, cancellationToken, autoRetry: true);
                                            if (tradeResult.Success)
                                            {
                                                var costPerUnit = tradeCoordinatorItem.AssetType == TradeAssetType.Future ? GetFuturesValue(tradeCoordinatorItem.Symbol).Margin : compoundQuote.Active.Last;
                                                tradeResult.PositionCost = costPerUnit * additionalQuantity * (tradeCoordinatorItem.AssetType == TradeAssetType.Option ? 100 : 1); // x100 for options contracts
                                            }
                                            else
                                            {
                                                // something went wrong, attempt to restore the exit and stop limit orders for the original position 
                                                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Error supplementing {currentPosition.Symbol} position, attempting to restore original stop and target limits...");
                                                var exitBracketOrder = CreateExitBracketOrder(tradeDetailItem, assetType, tradeAction, compoundQuote.Underlying, currentQuantity);
                                                await SendOrderAsync(account, exitBracketOrder, tradeCoordinatorItem, compoundQuote.Active, authToken, cancellationToken, autoRetry: false);
                                            }
                                        }
                                        else
                                        {
                                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Not supplementing existing {currentPosition.Symbol} {currentPosition.LongShort} {tradeCoordinatorItem.AssetType} position.");
                                        }
                                    }
                                    else
                                    {
                                        await LogInsufficientFundsAsync(tradeCoordinatorItem, tradeAction, compoundQuote.Active.Last, accountBalance.RealTimeBuyingPower, positionMarketValue, cancellationToken, true);
                                    }
                                    break;
                                }

                            case PositionActionType.ReverseShortToLong: // reverse short position to long
                            case PositionActionType.ReverseLongToShort: // reverse long position to short
                                {
                                    var newQuantity = CalculateQuantity(tradeCoordinatorItem, compoundQuote.Active.Last, 
                                        accountBalance.RealTimeBuyingPower, positionMarketValue, currentPosition.Quantity, currentPosition.Quantity);

                                    if (newQuantity > 0)
                                    {
                                        if (currentPosition.AssetType != AssetType.OP)
                                        {
                                            // first cancel any open orders (typically exit and stop limits)
                                            await CancelOpenOrdersAsync(allOrders, authToken);

                                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Reversing existing {currentPosition.Symbol} {currentPosition.LongShort} position " +
                                                $"with a {tradeAction} position of {currentQuantity} shares.");

                                            // close existing position and replace with reverse position                    
                                            var reversePositionOrder = CreateReversePositionBracketOrder(tradeDetailItem, assetType, tradeAction, compoundQuote, limitOrderPrice, currentQuantity, newQuantity);
                                            tradeResult.Success = await SendOrderAsync(account, reversePositionOrder, tradeCoordinatorItem, compoundQuote.Active, authToken, cancellationToken, autoRetry: true);

                                            if (tradeResult.Success)
                                            {
                                                var costPerUnit = tradeCoordinatorItem.AssetType == TradeAssetType.Future ? GetFuturesValue(tradeCoordinatorItem.Symbol).Margin : compoundQuote.Active.Last;
                                                tradeResult.PositionCost = costPerUnit * newQuantity * (tradeCoordinatorItem.AssetType == TradeAssetType.Option ? 100 : 1); // x100 for options contracts;
                                                tradeResult.PositionCredit = costPerUnit * currentQuantity;
                                            }
                                            else
                                            {
                                                // something went wrong, attempt to restore the exit and stop limit orders for the original position 
                                                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Error reversing {currentPosition.Symbol} position, attempting to restore original stop and target limits...");
                                                var exitBracketOrder = CreateExitBracketOrder(tradeDetailItem, assetType, tradeAction, compoundQuote.Active, currentQuantity);
                                                await SendOrderAsync(account, exitBracketOrder, tradeCoordinatorItem, compoundQuote.Active, authToken, cancellationToken, autoRetry: false);
                                            }
                                        }
                                        else
                                        {
                                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Not reversing existing {currentPosition.Symbol} {currentPosition.LongShort} {tradeCoordinatorItem.AssetType} position.");
                                        }
                                    }
                                    else
                                    {
                                        // not enough buying power to reverse the position but we still want to close the existing position anyway
                                        _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Not enough buying power to reverse existing {currentPosition.Symbol} {currentPosition.LongShort} position, closing the position.");
                                        await CloseOppositePositionAsync(account, tradeCoordinatorItem, tradeDetailItem, allOrders, compoundQuote.Active,
                                            assetType, tradeAction, limitOrderPrice, currentQuantity, authToken, cancellationToken);

                                        await LogInsufficientFundsAsync(tradeCoordinatorItem, tradeAction, compoundQuote.Active.Last, accountBalance.RealTimeBuyingPower, positionMarketValue, cancellationToken);
                                    }
                                    break;
                                }

                            default:
                                // should never get here, but...
                                _logger.LogError($"[{nameof(TradeCoordinatorService)}] Unexpected trade position, trade coordinator trade action = {tradeAction}, " +
                                    $"current position type = {currentPosition.LongShort}. Skipping this symbol.");
                                break;
                        }
                    }
                    else if (positionAction == PositionActionType.CreateNew) // no open positions for this symbol, send a new order
                    {
                        var quantity = CalculateQuantity(tradeCoordinatorItem, compoundQuote.Active.Last, accountBalance.RealTimeBuyingPower, 0, 0);
                        if (quantity > 0)
                        {
                            double? optionsDelta = null;
                            if (tradeCoordinatorItem.AssetType == TradeAssetType.Option)
                            {
                                // if it's an option go calculate the delta for this contract
                                var optionType = tradeAction == TradeActionType.BUYTOOPEN ? OptionType.Call : OptionType.Put;
                                optionsDelta = await CalculateOptionsDeltaAsync(optionType, compoundQuote);
                            }

                            // first cancel any unfilled orders if they exist
                            await CancelOpenOrdersAsync(allOrders, authToken);

                            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Ordering new {tradeCoordinatorItem.Symbol} {tradeAction} " +
                                $"position of {quantity} shares.");

                            // send a market order with stop and exit limit orders    
                            var bracketOrder = CreateBracketOrder(tradeDetailItem, assetType, tradeAction, compoundQuote, limitOrderPrice, quantity, optionsDelta);
                            try
                            {
                                tradeResult.Success = await SendOrderAsync(account, bracketOrder, tradeCoordinatorItem, compoundQuote.Active, authToken, cancellationToken, autoRetry: false);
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
                                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] {nameof(InvalidTickValueException)}.{nameof(InvalidTickValueException.RequiredTickValue)} " +
                                        $"is null, using {tickValue} as the default. Original error message: {itex.Message}");
                                }

                                if (limitOrderPrice.HasValue)
                                {
                                    limitOrderPrice = CalculateLimitOrderPrice(TradeActionType.BUYTOOPEN, compoundQuote.Active, 2, tickValue); // always BUYTOOPEN with options since both calls and puts are long orders
                                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Rounding error with {tradeCoordinatorItem.AssetType} {bracketOrder.OrderType} order for {compoundQuote.Symbol}: {itex.Message}." +
                                        $"{Environment.NewLine}Re-rounding limit order price to {limitOrderPrice.Value.ToMoneyFormat()} and exit limit prices using tick value {tickValue} and resending.");
                                }
                                else
                                {
                                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Rounding error with {tradeCoordinatorItem.AssetType} {bracketOrder.OrderType} order for {compoundQuote.Symbol}: {itex.Message}." +
                                        $"{Environment.NewLine}Re-rounding exit limit prices using tick value {tickValue} and resending.");
                                }

                                // try to cancel sent orders and start over with a fresh order
                                var recentOrders = await _tradeStationApiClient.GetAccountOrdersAsync(account, DateTimeOffset.UtcNow.Date, authToken);
                                var recentOptionsContractOrders = recentOrders.Where(order => order.AssetType == AssetType.OP && 
                                    order.Symbol.Equals(compoundQuote.Symbol, StringComparison.InvariantCultureIgnoreCase));
                                await CancelOpenOrdersAsync(recentOptionsContractOrders, authToken);

                                bracketOrder = CreateBracketOrder(tradeDetailItem, assetType, tradeAction, compoundQuote, limitOrderPrice, quantity, optionsDelta, tickValue);
                                tradeResult.Success = await SendOrderAsync(account, bracketOrder, tradeCoordinatorItem, compoundQuote.Active, authToken, cancellationToken, autoRetry: false);
                            }

                            if (tradeResult.Success)
                            {
                                var costPerUnit = tradeCoordinatorItem.AssetType == TradeAssetType.Future ? GetFuturesValue(tradeCoordinatorItem.Symbol).Margin : compoundQuote.Active.Last;
                                tradeResult.PositionCost = costPerUnit * quantity * (tradeCoordinatorItem.AssetType == TradeAssetType.Option ? 100 : 1); // x100 for options contracts;
                            }
                        }
                        else
                        {
                            await LogInsufficientFundsAsync(tradeCoordinatorItem, tradeAction, compoundQuote.Active.Last, accountBalance.RealTimeBuyingPower, 0, cancellationToken);
                        }
                    }
                    else
                    {
                        // should never get here, but...
                        _logger.LogError($"[{nameof(TradeCoordinatorService)}] Unexpected trade position for {tradeCoordinatorItem.Symbol}, " +
                            $"trade coordinator trade action = {tradeAction}, current position type = {currentPosition.LongShort}. Skipping this symbol.");
                    }

                    if (tradeResult.Success && tradeResult.PositionCost > 0)
                    {
                        // update the order executed flag so we don't make this trade again
                        tradeCoordinatorItem.OrderExecuted = true;
                        var updateLastFilledDate = tradeCoordinatorItem.AssetType != TradeAssetType.EquityOTC && tradeCoordinatorItem.AssetType != TradeAssetType.Option;
                        await _tradeCoordinatorRepository.AddOrUpdateOrderExecutedStatusAsync(tradeCoordinatorItem, updateLastFilledDate, cancellationToken);
                    }

                    break;
                }
                catch (AuthenticationException aex)
                {
                    _lastException = aex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(aex, $"[{nameof(TradeCoordinatorService)}] Authentication error while processing {tradeCoordinatorItem.Symbol}{retrying}");

                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(500);
                    }
                    else
                    {
                        tradeResult.Success = false;
                        tradeResult.ErrorOccurred = true;
                    }
                }
                catch (ApplicationException apx)
                {
                    _lastException = apx;
                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Error while processing {tradeCoordinatorItem.Symbol}: {apx.Message}");
                    tradeResult.Success = false;
                    tradeResult.ErrorOccurred = true;
                    break;
                }
                catch (TimeoutException tex)
                {
                    _lastException = tex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                    _logger.LogError(tex, $"[{nameof(TradeCoordinatorService)}] {message} while processing {tradeCoordinatorItem.Symbol}{retrying}");

                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(500);
                    }
                    else
                    {
                        tradeResult.Success = false;
                        tradeResult.ErrorOccurred = true;
                    }
                }
                catch (TaskCanceledException tce)
                {
                    _lastException = tce;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                    _logger.LogError(tce, $"[{nameof(TradeCoordinatorService)}] {message} while processing {tradeCoordinatorItem.Symbol}{retrying}");

                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(500);
                    }
                    else
                    {
                        tradeResult.Success = false;
                        tradeResult.ErrorOccurred = true;
                    }
                }
                catch (Exception ex)
                {
                    _lastException = ex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(TradeCoordinatorService)}] Error while processing {tradeCoordinatorItem.Symbol}: {ex.Message}{retrying}");

                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(500);
                    }
                    else
                    {
                        tradeResult.Success = false;
                        tradeResult.ErrorOccurred = true;
                    }
                }
            }
            return tradeResult;
        }

        private double CalculateLimitOrderPrice(TradeActionType tradeAction, QuoteResponse quote, int decimals = 2, double? tickValue = null)
        {
            double limitPrice;
            if (quote.Ask > 0 && quote.Bid > 0)
            {
                // take the halfway price between bid and ask
                limitPrice = (quote.Ask + quote.Bid) / 2;
            }
            else
            {
                // otherwise just make it a hair under current price
                limitPrice = (tradeAction == TradeActionType.BUY || tradeAction == TradeActionType.BUYTOOPEN ? quote.Last * 0.999 : quote.Last * 1.001);
            }

            return tickValue.HasValue ? limitPrice.RoundTicks(tickValue.Value, decimals) : Math.Round(limitPrice, decimals, MidpointRounding.AwayFromZero);
        }

        private int CalculateQuantity(TradeCoordinatorItem tradeCoordinatorItem, double price,
            double accountSpendingLimit, double positionMarketValue, long currentPositionQuantity, long? closingPositionQuantity = null)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }

            switch (tradeCoordinatorItem.AssetType)
            {
                case TradeAssetType.Equity:
                case TradeAssetType.EquityOTC:
                    return CalculateEquitiesQuantity(tradeCoordinatorItem, price, accountSpendingLimit, positionMarketValue, closingPositionQuantity);
                case TradeAssetType.Future:
                    return CalculateFuturesQuantity(tradeCoordinatorItem, accountSpendingLimit, currentPositionQuantity);
                case TradeAssetType.Option:
                    var quantity = CalculateEquitiesQuantity(tradeCoordinatorItem, price * 100, accountSpendingLimit, positionMarketValue, closingPositionQuantity);
                    return Math.Min(quantity, 3); // maximum of 3 contracts at this time
                default:
                    throw new ArgumentException($"Unsupported AssetType: {tradeCoordinatorItem.AssetType}");
            }
        }

        private int CalculateEquitiesQuantity(TradeCoordinatorItem tradeCoordinatorItem, double price,
            double accountSpendingLimit, double positionMarketValue, long? closingPositionQuantity = null)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }

            if (closingPositionQuantity.HasValue)
            {
                // assume the proceeds from closing the existing position will replenish the total buying power
                accountSpendingLimit += closingPositionQuantity.Value * price;
            }

            // determine quantity based on budget using % of full margin
            var buyingPower = MathHelpers.CalculateBuyingPower(accountSpendingLimit, _tradeCoordinatorOptions.MaxBuyingPowerDollars,
                _tradeCoordinatorOptions.PercentOfMaxBuyingPower, positionMarketValue, tradeCoordinatorItem.MaxPositionDepth);

            return Convert.ToInt32(Math.Round(buyingPower / price));
        }
               
        private int CalculateFuturesQuantity(TradeCoordinatorItem tradeCoordinatorItem, double accountSpendingLimit, long currentPositionQuantity)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }

            // determine how many contracts we can buy based on the position budget
            var futuresValue = GetFuturesValue(tradeCoordinatorItem.Symbol);
            var desiredQuantity = (int)Math.Floor(_tradeCoordinatorOptions.FuturesPositionBudgetDollars / futuresValue.Margin);
            if (desiredQuantity < 1)
            {
                desiredQuantity = 1; // always order a minimum of 1
            }

            // determine the maximum quantity we can buy based on max position depth and account balance
            var maxPositionQuantity = desiredQuantity * tradeCoordinatorItem.MaxPositionDepth;
            if (currentPositionQuantity < maxPositionQuantity)
            {
                var adjustedDesiredQuantity = Math.Min(maxPositionQuantity - (int)currentPositionQuantity, desiredQuantity);
                if (adjustedDesiredQuantity > 0)
                {
                    for (int affordableQuantity = 1; affordableQuantity <= adjustedDesiredQuantity; affordableQuantity++)
                    {
                        if (affordableQuantity * futuresValue.Margin > accountSpendingLimit)
                        {
                            if (--affordableQuantity > 0)
                            {
                                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] Only enough budget to order {affordableQuantity} contracts of " +
                                    $"{tradeCoordinatorItem.Symbol} instead of the desired quantity of {desiredQuantity}.");
                            }
                            else
                            {
                                // if quantity is zero there will be an "insufficient funds" log message from the calling stack, no need to duplicate it here
                            }
                            return affordableQuantity;
                        }
                    }
                    return adjustedDesiredQuantity;
                }
            }            

            return 0;
        }                

        private async Task<IEnumerable<CompoundQuote>> GetQuotesAsync(
            TradeAssetType assetType, IEnumerable<TradeCoordinatorItem> tradeCoordinatorItems, string authToken)
        {
            if (tradeCoordinatorItems is null || !tradeCoordinatorItems.Any())
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItems));
            }

            // get stock quotes
            var symbolsList = tradeCoordinatorItems.Select(tci => tci.Symbol).ToArray();
            _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Retrieving stock quotes for {symbolsList.CommaSeparated().ToUpper()}");
            var stockQuotes = await _tradeStationApiClient.GetQuotesAsync(symbolsList, authToken);

            // if this is an option asset, get options contract quotes too
            List<CompoundQuote> compoundQuotes;            
            if (assetType == TradeAssetType.Option)
            {
                // first get a list of options contracts picked for the underlying symbols
                var contractSymbols = new List<string>();
                foreach (var tradeCoordinatorItem in tradeCoordinatorItems)
                {
                    var quote = stockQuotes.Single(quote => quote.Symbol.Equals(tradeCoordinatorItem.Symbol, StringComparison.InvariantCultureIgnoreCase));
                    var optionsContract = await FindOptionsContractAsync(tradeCoordinatorItem, quote.Last, authToken);
                    if (optionsContract != null)
                    {
                        contractSymbols.Add(optionsContract.Name);
                    }
                }

                if (!contractSymbols.Any())
                {
                    _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No options contracts found for all {tradeCoordinatorItems.Count()} TradeCoordinatorItems.");
                    return null;
                }

                _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Retrieving options quotes for {contractSymbols.CommaSeparated().ToUpper()}");
                var optionsQuotes = await _tradeStationApiClient.GetQuotesAsync(contractSymbols.ToArray(), authToken);

                // then pair up the options quotes with the stock quotes
                compoundQuotes = new List<CompoundQuote>();
                foreach (var stockQuote in stockQuotes)
                {
                    var optionsQuote = optionsQuotes.SingleOrDefault(oq => oq.Underlying == stockQuote.Symbol);
                    if (optionsQuote != null) // if null it means we weren't able to find a contract to trade
                    {
                        compoundQuotes.Add(new CompoundQuote(optionsQuote, stockQuote));
                    }                    
                }
            }
            else
            {
                compoundQuotes = stockQuotes.Select(stockQuote => new CompoundQuote(stockQuote)).ToList();
            }

            return compoundQuotes;
        }

        private async Task<SymbolSearchResponse> FindOptionsContractAsync(TradeCoordinatorItem tradeCoordinatorItem, double currentStockPrice, string authToken)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }

            // looking for calls or puts?
            OptionType optionType;
            switch (tradeCoordinatorItem.OrderType)
            {
                case TradeOrderType.Buy:
                    optionType = OptionType.Call;
                    break;
                case TradeOrderType.Short:
                    optionType = OptionType.Put;
                    break;
                default:
                    throw new ArgumentException($"Invalid TradeOrderType: {tradeCoordinatorItem.OrderType}");
            }

            /*
            // see if a pre-selected options contract is available in the db. if not we'll find one programmatically
            var optionsContract = GetOptionsContract(tradeCoordinatorItem.Symbol, optionType);
            if (optionsContract != null)
            {
                _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Found options {optionType} contract in [OptionsContracts] table for " +
                    $"{tradeCoordinatorItem.Symbol}, symbol: {optionsContract.ContractSymbol}, current price: {currentStockPrice.ToMoneyFormat()}");                
            }
            else
            {
                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No options {optionType} contract found in [OptionsContracts] table for {tradeCoordinatorItem.Symbol}");
            }

            return optionsContract?.ContractSymbol;
            */
            
            // get available options contracts for a symbol
            var now = DateTime.UtcNow;
            var expirationDateLow = now.AddBusinessDays(10);
            var expirationDateHigh = now.AddBusinessDays(35);            

            var stockOptionResponse = await _tradeStationApiClient.GetOptionsContracts(
                tradeCoordinatorItem.Symbol, expirationDateLow, expirationDateHigh, null, null, authToken);

            // order the contracts by expiration 
            var optionsContracts = stockOptionResponse
                .Where(contract => contract.OptionType == optionType &&
                    contract.ExpirationDate > DateTime.UtcNow &&
                    contract.Root == contract.Underlying); // filter out unusual scenario where a contract will have a different root name than the underlying symbol (ex. "CRM" and "CRM2 210115C220")

            // group by expiration date and pick the closest one with the closest strike price
            SymbolSearchResponse closestContract = null;
            if (optionsContracts.Any())
            {
                var contractGroups = optionsContracts
                    .GroupBy(contract => contract.ExpirationDate.Date)
                    .OrderBy(grp => grp.Key);

                // get the contracts in the first expiration group
                var closestExpirationContractGroup = contractGroups.First();

                // get the closet strike price contract below current price (in the money)
                SymbolSearchResponse closestContractBelowCurrentPrice;
                if (optionType == OptionType.Call)
                {
                    closestContractBelowCurrentPrice = closestExpirationContractGroup
                        .Where(contract => contract.StrikePrice <= currentStockPrice)
                        .OrderByDescending(contract => contract.StrikePrice)
                        .FirstOrDefault();
                }
                else
                {
                    closestContractBelowCurrentPrice = closestExpirationContractGroup
                        .Where(contract => contract.StrikePrice >= currentStockPrice)
                        .OrderBy(contract => contract.StrikePrice)
                        .FirstOrDefault();
                }

                if (_tradeCoordinatorOptions.OptionsUseAbsoluteClosestStrikePrice)
                {
                    // now get the closet strike price contract on the other side of current price and take whichever is closest.
                    // trying to get the best deal on options premiums while staying in or close to in the money.
                    SymbolSearchResponse closestContractAboveCurrentPrice;
                    if (optionType == OptionType.Call)
                    {
                        closestContractAboveCurrentPrice = closestExpirationContractGroup
                            .Where(contract => contract.StrikePrice > currentStockPrice)
                            .OrderBy(contract => contract.StrikePrice)
                            .FirstOrDefault();
                    }
                    else
                    {
                        closestContractAboveCurrentPrice = closestExpirationContractGroup
                            .Where(contract => contract.StrikePrice < currentStockPrice)
                            .OrderByDescending(contract => contract.StrikePrice)
                            .FirstOrDefault();
                    }

                    if (closestContractBelowCurrentPrice is null)
                    {
                        closestContract = closestContractAboveCurrentPrice;
                    }
                    else if (closestContractAboveCurrentPrice != null)
                    {
                        // take whichever contract is closest to current price
                        var strikeBelowDiff = Math.Abs(currentStockPrice - closestContractBelowCurrentPrice.StrikePrice);
                        var strikeAboveDiff = Math.Abs(currentStockPrice - closestContractAboveCurrentPrice.StrikePrice);
                        closestContract = strikeBelowDiff < strikeAboveDiff ? closestContractBelowCurrentPrice : closestContractAboveCurrentPrice;
                    }
                    else
                    {
                        closestContract = closestContractBelowCurrentPrice;
                    }
                }
                else
                {
                    closestContract = closestContractBelowCurrentPrice;
                }
            }

            if (closestContract != null)
            {
                _logger.LogInformation($"[{nameof(TradeCoordinatorService)}] Found options contract for {tradeCoordinatorItem.Symbol} ({closestContract.Name}), " +
                    $"strike price: {closestContract.StrikePrice.ToMoneyFormat()}, current price: {currentStockPrice.ToMoneyFormat()}");
            }
            else
            {
                _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] No options contracts found for {tradeCoordinatorItem.Symbol} " +
                    $"with an expiration range of {expirationDateLow} to {expirationDateHigh}");
            }

            return closestContract;             
        }

        private async Task<IEnumerable<TradeCoordinatorItem>> GetNewTradeCoordinatorItemsAsync(
            TradeAssetType assetType, TradeOrderType? orderType, CancellationToken cancellationToken)
        {
            var tradeCoordinatorItems = new List<TradeCoordinatorItem>();
            var tradeCoordinatorItemAsyncList = _tradeCoordinatorRepository.GetActiveUserTradeCoordinatorItemsAsync(
                _tradeStationApiOptions.AccountId, assetType, orderType, cancellationToken);

            await foreach (var tradeCoordinatorItem in tradeCoordinatorItemAsyncList)
            {
                tradeCoordinatorItems.Add(tradeCoordinatorItem);
            }

            return tradeCoordinatorItems;
        }

        private async Task LogInsufficientFundsAsync(TradeCoordinatorItem tradeCoordinatorItem, TradeActionType tradeAction, double stockPrice,
            double accountSpendingLimit, double marketValue, CancellationToken cancellationToken, bool additionalInsteadOfAny = false)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }

            if (tradeCoordinatorItem.AssetType == TradeAssetType.Option)
            {
                stockPrice *= 100; // total cost is premium x 100 shares/contract
            }

            var anyOrAdditional = additionalInsteadOfAny ? "additional" : "any";
            tradeCoordinatorItem.FailedAttempts++;
            tradeCoordinatorItem.LastErrorMessage =
@$"Not enough calculated buying power to {tradeAction} {anyOrAdditional} shares of {tradeCoordinatorItem.Symbol}.
Asset price: {stockPrice.ToMoneyFormat()}
Real-time buying power: {accountSpendingLimit.ToMoneyFormat()}
Configured max buying power: ${_tradeCoordinatorOptions.MaxBuyingPowerDollars}
Percent of max buying power: {_tradeCoordinatorOptions.PercentOfMaxBuyingPower}
Position market value: ${marketValue}
Max position depth: {tradeCoordinatorItem.MaxPositionDepth}";

            if (string.IsNullOrEmpty(tradeCoordinatorItem.UserId))
            {
                tradeCoordinatorItem.UserId = _tradeStationApiOptions.AccountId;
            }

            await _tradeCoordinatorRepository.AddOrUpdateFailedAttemptsAsync(tradeCoordinatorItem, cancellationToken);
            _logger.LogWarning($"[{nameof(TradeCoordinatorService)}] {tradeCoordinatorItem.LastErrorMessage}");
        }

        private OrderRequest CreateSupplementalBracketOrder(TradeDetailItem tradeDetailItem, AssetType assetType,
            TradeActionType tradeAction, double currentPrice, double? limitPrice, long additionalQuantity, long totalQuantity)
        {
#if USE_TRAILING_STOPS
            var exitOrders = CreateTrailingStopAndExitOrders(tradeDetailItem, assetType, tradeAction, currentPrice, totalQuantity);
#else
            var exitOrders = CreateExitOrders(tradeDetailItem, assetType, tradeAction, totalQuantity);
#endif
            var bracketOrder = CreateSingleOrder(tradeDetailItem.Symbol, assetType, tradeAction, limitPrice, new OrderDuration(DurationType.GTC), additionalQuantity);

            bracketOrder.OSOs = new List<OSO>
            {
                new OSO
                {
                    Type = OSOType.BRK,
                    Orders = exitOrders
                }
            };

            return bracketOrder;
        }

        private OrderRequest CreateReversePositionBracketOrder(TradeDetailItem tradeDetailItem, AssetType assetType,
            TradeActionType tradeAction, CompoundQuote quote, double? limitPrice, long existingQuantity, long newQuantity)
        {
            var newPositionBracketOrder = CreateBracketOrder(tradeDetailItem, assetType, tradeAction, quote, limitPrice, newQuantity);
            var reversePositionOrder = CreateCloseOppositePositionOrder(tradeDetailItem, assetType, tradeAction, limitPrice, existingQuantity);

            reversePositionOrder.OSOs = new List<OSO>
            {
                new OSO
                {
                    Type = OSOType.NORMAL,
                    Orders = new List<OrderRequest> { newPositionBracketOrder }
                }
            };

            return reversePositionOrder;
        }

        private async Task CloseOppositePositionAsync(AccountResponse account, TradeCoordinatorItem tradeCoordinatorItem, TradeDetailItem tradeDetailItem,
            IEnumerable<AccountOrderResponse> orders, QuoteResponse quote, AssetType assetType, TradeActionType tradeAction, double? limitPrice, long quantity,
            string authToken, CancellationToken cancellationToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }
            if (orders is null)
            {
                throw new ArgumentNullException(nameof(orders));
            }
            if (tradeDetailItem is null)
            {
                throw new ArgumentNullException(nameof(tradeDetailItem));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            await CancelOpenOrdersAsync(orders, authToken);
            var closePositionOrder = CreateCloseOppositePositionOrder(tradeDetailItem, assetType, tradeAction, limitPrice, quantity);
            await SendOrderAsync(account, closePositionOrder, tradeCoordinatorItem, quote, authToken, cancellationToken, autoRetry: true);
        }

        private OrderRequest CreateCloseOppositePositionOrder(TradeDetailItem tradeDetailItem,
            AssetType assetType, TradeActionType tradeAction, double? limitPrice, long quantity)
        {
            // determine what the closing position order type will be
            TradeActionType closePositionTradeAction;
            switch (assetType)
            {
                case AssetType.EQ:
                    closePositionTradeAction = (tradeAction == TradeActionType.BUY ? TradeActionType.BUYTOCOVER : TradeActionType.SELL);
                    break;
                case AssetType.FU:
                    closePositionTradeAction = (tradeAction == TradeActionType.BUY ? TradeActionType.BUY : TradeActionType.SELL);
                    break;
                case AssetType.OP:
                    closePositionTradeAction = (tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.BUYTOCLOSE : TradeActionType.SELLTOCLOSE);
                    break;
                default:
                    throw new ArgumentException("Unsupported AssetType", nameof(assetType));
            }

            return CreateSingleOrder(tradeDetailItem.Symbol, assetType, closePositionTradeAction, limitPrice, new OrderDuration(DurationType.GTC), quantity);
        }
    }
}
