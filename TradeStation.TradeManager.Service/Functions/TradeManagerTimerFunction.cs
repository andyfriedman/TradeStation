using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Models;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.TradeManager.Service.Functions
{
    public class TradeManagerTimerFunction : TradeManagerFunctionBase
    {
#if DEBUG
        private const string CronSchedule = "0 */1 * * * *";
#else
        private const string CronSchedule = "0 */5 * * * *";
#endif

        public const int OrderFillDelayMs = 1000;

        private readonly List<string> _stopLimitAlerts = new List<string>();
        private readonly List<string> _targetLimitAlerts = new List<string>();

        public TradeManagerTimerFunction(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenStore tokenStore,
            IOptions<TradeManagerOptions> tradeManagerOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<AppInsightsOptions> appInsightsOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, earningsCalendarClient, tokenStore, tradeManagerOptions,
                  tradeStationApiOptions, appInsightsOptions, connectionStrings, loggerFactory, typeof(TradeManagerTimerFunction))
        { }

        [FunctionName(nameof(TradeManagerTimerFunction))]
        public async Task RunAsync([TimerTrigger(CronSchedule)] TimerInfo myTimer, ExecutionContext context)
        {
            _logger.LogInformation($"{nameof(TradeManagerTimerFunction)} triggered at: {DateTime.UtcNow}");

            try
            {
                var authToken = await GetAuthTokenAsync();
                if (string.IsNullOrEmpty(authToken))
                {
                    var message = $"Unable to obtain auth token. {_tradeStationApiOptions.AccountId} must authenticate. Aborting.";
                    _logger.LogCritical(message);
                    SendAlert("Authentication Error", message);
                    return;
                }

                var now = DateTime.Now;
                if (!now.WithinTradingHours(true) && !Debugger.IsAttached)
                {
                    _logger.LogInformation($"Outside of extended trading hours, no action taken.");
                    return;
                }

                // get margin account
                var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                var marginAccount = accounts?.FirstOrDefault(acct => acct.Type == AccountType.Margin && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                if (marginAccount is null)
                {
                    throw new Exception($"No margin account found for {_tradeStationApiOptions.AccountId}");
                }

                var ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(20);
                var allOrders = await _tradeStationApiClient.GetAccountOrdersAsync(marginAccount, ordersFromDate, authToken);
                var allPositions = await _tradeStationApiClient.GetAccountPositionsAsync(marginAccount, authToken);

                var chartZones = await GetChartZonesAsync();
                var chartSymbols = chartZones.Select(chartZone => chartZone.Symbol);
                var positionSymbols = allPositions.Select(position => position.Symbol);

                // get quotes for all position and chart zone symbols
                var symbols = new HashSet<string>(chartSymbols);
                foreach (var symbol in positionSymbols)
                {
                    symbols.Add(symbol);
                }
                var quotes = await _tradeStationApiClient.GetQuotesAsync(symbols.ToArray(), authToken);

                if (IsBeforeMarketOpen() || IsBeforeExtendedMarketCloses())
                {
                    // send an alert if price gapped past our stop or target limit price (ie. extended hours trading)
                    _logger.LogInformation($"Checking if any positions gapped past their stop limits.");
                    CheckForExceededStopLimits(allPositions, allOrders, quotes);
                    CheckForExceededTargetLimits(allPositions, allOrders, quotes);
                }

                if (IsBeforeExtendedMarketCloses())
                {
                    // send an alert if any positions are trading at their 14 day high or low
                    _logger.LogInformation("Checking if any positions are trading at their 14 day high or low.");
                    await CheckPositionHighsAndLows(allPositions, quotes, 14, authToken);

                    // see if there are any orphaned exit orders from previous GTD orders that expired
                    _logger.LogInformation("Checking for any orphaned exit orders that need to be cancelled.");
                    await CancelOrphanedExitOrdersAsync(allPositions, allOrders, authToken);
                }

                var isWithinTradingHours = DateTime.Now.WithinTradingHours() || Debugger.IsAttached;

                foreach (var chartZone in chartZones)
                {
                    // iterate through every charted symbol and determine if we want to place a new trade, cancel an existing trade order, or set a trailing stop on an existing position
                    try
                    {
                        var quote = quotes.Single(quote => quote.Symbol == chartZone.Symbol);
                        var currentPosition = allPositions.FirstOrDefault(position => position.Symbol.Equals(chartZone.Symbol, StringComparison.InvariantCultureIgnoreCase));
                        var orders = allOrders.Where(order => order.Symbol.Equals(chartZone.Symbol, StringComparison.InvariantCultureIgnoreCase));
                        var chartParams = await CalculateChartParametersAsync(chartZone, authToken);

                        // if a current position already exists for this symbol then check if we should close it or add a trailing stop
                        if (currentPosition != null)
                        {
                            if (_tradeManagerOptions.ClosePositionAtMinimumProfit && await TakeMinimumProfitAndClosePosition(marginAccount, chartZone, currentPosition, orders, quote, authToken))
                            {
                                _logger.LogInformation($"Closed {chartZone.Symbol} position for minimum ${_tradeManagerOptions.MinimumLongProfitDollars.Value} profit.");
                                continue;
                            }

                            if (_tradeManagerOptions.TrailingStopPercentATR.HasValue)
                            {
                                // only try to add a trailing stop to positions that were originally created by this service
                                _logger.LogInformation($"Checking for trailing stop for {chartZone.Symbol} position...");
                                await CheckForTrailingStopAsync(marginAccount, chartParams, currentPosition, orders, quote, chartZone, authToken);
                            }

                            if (IsBeforeMarketOpen())
                            {
                                await AlertUpcomingEarnings(chartZones, currentPosition.Symbol);
                            }
                        }
                        else
                        {
                            if (IsBeforeMarketOpen() || IsBeforeExtendedMarketCloses())
                            {
                                // send an alert if any positions are trading at their 14 day high or low
                                _logger.LogInformation($"Checking if {chartZone.Symbol} has gone past a buy or sell zone.");
                                CheckIfPriceExceededZone(chartZone, quote);
                            }

                            //  await AuditOrderSentStatusAsync(chartZone, orders);
                            var previouslySentConfirmationEntry = chartZone.ConfirmationEntrySent;

                            TradeType confirmationEntrySent = TradeType.None;
                            if (isWithinTradingHours || IsBeforeMarketOpen())
                            {
                                _logger.LogInformation($"Checking for confirmation entry for {chartZone.Symbol}, current price: ${quote.LastPriceDisplay}");
                                confirmationEntrySent = await CheckForConfirmationEntryAsync(marginAccount, chartZones, chartZone, chartParams, quote, authToken);
                            }

                            if (isWithinTradingHours)
                            {
                                _logger.LogInformation($"Checking for potential trade for {chartZone.Symbol}, current price: ${quote.LastPriceDisplay}");
                                var tradeCommand = await CalculateTradeCommandAsync(chartZone, chartParams, quote);

                                // if the calculations say we're near a buy or sell zone then attempt to send the trade order
                                if (tradeCommand != null)
                                {
                                    // if we need a confirmation entry then it means the order will have to be placed manually
                                    var needConfirmationEntry = confirmationEntrySent == TradeType.Both ||
                                        (confirmationEntrySent == TradeType.Long && tradeCommand.TradeAction == TradeActionType.BUY) ||
                                        (confirmationEntrySent == TradeType.Short && tradeCommand.TradeAction == TradeActionType.SELLSHORT);

                                    // if there's already a queued trade order and it's a different trade action from when it was originally calculated 
                                    // then cancel it and create a new trade order based on the new calculation
                                    var oppositeTradeAction = tradeCommand.TradeAction == TradeActionType.BUY ? TradeActionTypeEx.SellShort : TradeActionTypeEx.Buy;
                                    var openOppositeOrders = orders.Where(order =>
                                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                                            order.Type == oppositeTradeAction && (order.Legs.First().OrderType == OrderTypeEx.Limit || order.Legs.First().OrderType == OrderTypeEx.Market));

                                    var sameTypeOrderSent = (tradeCommand.TradeAction == TradeActionType.BUY && chartZone.OrderSent == TradeType.Long) ||
                                        (tradeCommand.TradeAction == TradeActionType.SELLSHORT && chartZone.OrderSent == TradeType.Short) ||
                                         chartZone.OrderSent == TradeType.Both;

                                    if ((!sameTypeOrderSent && !needConfirmationEntry) || openOppositeOrders.Any())
                                    {
                                        // check for upcoming earnings
                                        var upcomingEarnings = await GetUpcomingEarningsAsync(chartZones, chartZone.Symbol);
                                        if (upcomingEarnings != null)
                                        {
                                            _logger.LogInformation($"{upcomingEarnings.Symbol} has upcoming earnings on {upcomingEarnings.Date}, skipping this trade.");
                                            continue;
                                        }

                                        // first cancel any existing open orders                                    
                                        await CancelAnyOpenOrdersAsync(orders, authToken);
                                        await SendNewTradeOrderAsync(marginAccount, chartZone, chartParams, tradeCommand, quote, authToken);
                                    }
                                    else
                                    {
                                        _logger.LogInformation($"No trades for {chartZone.Symbol} because a previous order and/or confirmation entry was already sent");
                                    }
                                }
                                else
                                {
                                    _logger.LogInformation($"No trades determined for {chartZone.Symbol} at this time");
                                }
                            }

                            await CheckForZoneAlertsAsync(chartZone, quote, previouslySentConfirmationEntry);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, ex.Message);
                    }
                }

                if (!isWithinTradingHours)
                {
                    _logger.LogInformation($"Outside of normal trading hours, no orders placed");
                }

                SendStopLimitAlerts();
                SendTargetLimitAlerts();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);

                if (!_tradeStationApiOptions.IsSimAccount)
                {
                    SendAlert($"{nameof(TradeManagerTimerFunction)} Exception", ex.ToString());
                }
            }
        }

        private async Task AlertUpcomingEarnings(IEnumerable<ChartZone> chartZones, string symbol)
        {
            var upcomingEarnings = await GetUpcomingEarningsAsync(chartZones, symbol);
            if (upcomingEarnings != null)
            {
                var today = DateTime.Now.ToEasternStandardTime().Date;
                var tomorrow = today.AddBusinessDays(1);

                if (upcomingEarnings.Date == today || upcomingEarnings.Date == tomorrow)
                {
                    SendAlert("Earnings Alert", $"{symbol} has earnings on {upcomingEarnings.Date.ToShortDateString()}");
                }
            }
        }

        private async Task<EarningsCalendar> GetUpcomingEarningsAsync(IEnumerable<ChartZone> chartZones, string symbol)
        {
            if (chartZones is null)
            {
                throw new ArgumentNullException(nameof(chartZones));
            }

            if (_upcomingEarnings is null || !_upcomingEarnings.Any())
            {
                try
                {
                    // load upcoming earnings calendar                        
                    var earningsStartDate = DateTime.Now.ToEasternStandardTime().Date;
                    var earningsEndDate = earningsStartDate.AddBusinessDays(_tradeManagerOptions.EarningsLookAheadDays);

                    _logger.LogInformation($"Downloading symbols with earnings from {earningsStartDate.ToShortDateString()} to {earningsEndDate.ToShortDateString()}.");
                    _upcomingEarnings = await GetEarningsCalendarAsync(earningsStartDate, earningsEndDate);

                    if (_upcomingEarnings != null)
                    {
                        var upcomingEarningsChartZones = chartZones.Where(cz =>
                            _upcomingEarnings.FirstOrDefault(earnings => earnings.Symbol.Equals(cz.Symbol, StringComparison.InvariantCultureIgnoreCase)) != null);

                        if (upcomingEarningsChartZones.Any())
                        {
                            var upcomingEarningsSymbols = upcomingEarningsChartZones.Select(cz => cz.Symbol).OrderBy(symbol => symbol).ToArray();
                            _logger.LogInformation($"The following symbols have upcoming earnings: {upcomingEarningsSymbols.CommaSeparated()}");
                        }
                        else
                        {
                            _logger.LogInformation($"No ChartZone symbols have upcoming earnings.");
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"Unable to retrieve earnings calendar data from {earningsStartDate.ToShortDateString()} to {earningsEndDate.ToShortDateString()}.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error downloading earnings calendars: {ex.Message}");
                }
            }

            if (_upcomingEarnings != null && _upcomingEarnings.Any())
            {
                return _upcomingEarnings.FirstOrDefault(earnings => earnings.Symbol.Equals(symbol, StringComparison.InvariantCultureIgnoreCase));
            }

            return null;
        }

        private async Task<bool> SendNewTradeOrderAsync(AccountResponse account, ChartZone chartZone,
            ChartParameters chartParams, TradeCommand tradeCommand, QuoteResponse quote, string authToken)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }
            if (tradeCommand is null)
            {
                throw new ArgumentNullException(nameof(tradeCommand));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            // create and send the order            
            var maxBudgetQuantity = await CalculateMaxOrderQuantityAsync(account, quote.Last, authToken);
            var maxRiskQuantity = (tradeCommand.TradeAction == TradeActionType.BUY ? chartParams.LongMaxRiskQuantity : chartParams.ShortMaxRiskQuantity);
            var quantity = Math.Min(maxBudgetQuantity, maxRiskQuantity);
            var orderSuccess = false;

            if (quantity > 0)
            {
                var tradeOrder = CreateBracketOrder(chartParams, chartZone, tradeCommand.OrderType, tradeCommand.TradeAction, quantity);
                var orderResponse = await SendOrderAsync(account, tradeOrder, quote, chartZone, authToken);
                orderSuccess = orderResponse.Success;
                if (orderSuccess)
                {
                    // set this symbol to inactive so it doesn't get traded again for this tradeaction
                    await UpdateOrderSentStatusAsync(chartZone, tradeCommand.TradeAction);

                    if (_tradeManagerOptions.SendOrderAlerts)
                    {
                        var priceDisplay = string.IsNullOrEmpty(tradeOrder.LimitPrice) ? quote.LastPriceDisplay : tradeOrder.LimitPrice;
                        var sharePrice = tradeOrder.OrderType == OrderType.Limit ? double.Parse(tradeOrder.LimitPrice) : quote.Last;
                        var totalCost = sharePrice * quantity;

                        SendAlert("Trade Order", $"{tradeCommand.OrderType} {tradeOrder.TradeAction} order for {tradeOrder.Quantity} shares of " +
                            $"{tradeOrder.Symbol} @ ${priceDisplay}, total cost: {totalCost.ToMoneyFormat()}");
                    }
                }
            }
            else
            {
                _logger.LogWarning($"Not enough calculated buying power to {tradeCommand.TradeAction} any shares of {chartZone.Symbol}.");
            }

            return orderSuccess;
        }

        private async Task<bool> ClosePositionAsync(AccountResponse account, AccountPositionResponse position,
            IEnumerable<AccountOrderResponse> orders, ChartZone chartZone, QuoteResponse quote, string authToken)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (position is null)
            {
                throw new ArgumentNullException(nameof(position));
            }
            if (orders is null)
            {
                throw new ArgumentNullException(nameof(orders));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            await CancelAnyOpenOrdersAsync(orders, authToken);

            var closePositionOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = Math.Abs(position.Quantity).ToString(),
                Route = RouteType.Intelligent,
                Symbol = position.Symbol,
                TradeAction = position.LongShort == PositionType.Long ? TradeActionType.SELL : TradeActionType.BUYTOCOVER
            };

            var sendResult = await SendOrderAsync(account, closePositionOrder, quote, chartZone, authToken);
            return sendResult.Success;
        }

        private async Task<TradeType> CheckForConfirmationEntryAsync(AccountResponse account, 
            IEnumerable<ChartZone> chartZones, ChartZone chartZone, ChartParameters chartParams, QuoteResponse quote, string authToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            if (chartZones is null)
            {
                throw new ArgumentNullException(nameof(chartZones));
            }
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            string message = null;
            var confirmationEntryType = TradeType.None;
            TradeActionType? tradeAction = null;
            var currentPrice = quote.Last;
            const double percentOfProximalRange = 0.1;

            // calculate whether we're close or in a buy or sell zone. even though we're placing bracket orders,
            // waiting until we're close to a buy or sell zone will help prevent premature maxxing out of buying power.
            var buyToSellZoneSpread = chartZone.SellZoneProximal - chartZone.BuyZoneProximal;

            var inBuyZone = currentPrice > chartZone.BuyZoneDistal && currentPrice <= chartZone.BuyZoneProximal;
            var withinBuyZoneRange = currentPrice > chartZone.BuyZoneProximal &&
                currentPrice <= (chartZone.BuyZoneProximal + (buyToSellZoneSpread * percentOfProximalRange));

            var inSellZone = currentPrice >= chartZone.SellZoneProximal && currentPrice < chartZone.SellZoneDistal;
            var withinSellZoneRange = currentPrice >= (chartZone.SellZoneProximal - (buyToSellZoneSpread * percentOfProximalRange)) &&
                currentPrice < chartZone.SellZoneProximal;

            if ((inBuyZone || withinBuyZoneRange) && (chartZone.ConfirmationEntry == TradeType.Long || chartZone.ConfirmationEntry == TradeType.Both) &&
                (chartZone.ConfirmationEntrySent != TradeType.Long && chartZone.ConfirmationEntrySent != TradeType.Both))
            {
                var inOrCloseTo = withinBuyZoneRange ? "close to" : "in";
                message = $"{chartZone.Symbol} is {inOrCloseTo} the buy zone.";
                confirmationEntryType = (chartZone.ConfirmationEntrySent == TradeType.Short || chartZone.ConfirmationEntrySent == TradeType.Both) ? TradeType.Both : TradeType.Long;
                tradeAction = TradeActionType.BUY;
            }

            if ((inSellZone || withinSellZoneRange) && (chartZone.ConfirmationEntry == TradeType.Short || chartZone.ConfirmationEntry == TradeType.Both) &&
                (chartZone.ConfirmationEntrySent != TradeType.Short && chartZone.ConfirmationEntrySent != TradeType.Both))
            {
                var inOrCloseTo = withinSellZoneRange ? "close to" : "in";
                message = $"{chartZone.Symbol} is {inOrCloseTo} the sell zone.";
                confirmationEntryType = (chartZone.ConfirmationEntrySent == TradeType.Long || chartZone.ConfirmationEntrySent == TradeType.Both) ? TradeType.Both : TradeType.Short;
                tradeAction = TradeActionType.SELLSHORT;
            }

            var upcomingEarnings = await GetUpcomingEarningsAsync(chartZones, chartZone.Symbol);
            if (upcomingEarnings != null)
            {
                message += $". Earnings on {upcomingEarnings.Date.Date}.";
            }

            if ((confirmationEntryType != TradeType.None || upcomingEarnings != null) && tradeAction.HasValue)
            {
                // don't send confirmation entry if order was already placed
                var sameTypeOrderSent = (tradeAction == TradeActionType.BUY && chartZone.OrderSent == TradeType.Long) ||
                    (tradeAction == TradeActionType.SELLSHORT && chartZone.OrderSent == TradeType.Short) ||
                     chartZone.OrderSent == TradeType.Both;

                if (!sameTypeOrderSent)
                {
                    _logger.LogInformation(message);

                    // mark the confirmation entry as sent
                    chartZone.ConfirmationEntrySent = confirmationEntryType;
                    await _chartZoneRepository.AddOrUpdateConfirmationEntrySentAsync(chartZone);

                    if (_tradeManagerOptions.SendOrderAlerts)
                    {
                        var maxBudgetQuantity = await CalculateMaxOrderQuantityAsync(account, quote.Last, authToken);
                        var maxRiskQuantity = (tradeAction == TradeActionType.BUY ? chartParams.LongMaxRiskQuantity : chartParams.ShortMaxRiskQuantity);
                        var quantity = Math.Max(Math.Min(maxBudgetQuantity, maxRiskQuantity), 1); // make sure at least one share, even if it doesn't meet the risk/reward ratio

                        var limitPrice = tradeAction == TradeActionType.BUY ? chartZone.BuyZoneProximal : chartZone.SellZoneProximal;
                        var stopLimit = tradeAction == TradeActionType.BUY ? chartParams.LongStopLimit : chartParams.ShortStopLimit;
                        var exitLimit = tradeAction == TradeActionType.BUY ? chartParams.LongExitLimit : chartParams.ShortExitLimit;

                        var sim = _tradeStationApiOptions.IsSimAccount ? "_sim" : string.Empty;
                        var base64Key = Convert.ToBase64String(_TradeManagerKey.ToByteArray());
                        
                        message += $"\r\n\r\nSend market {tradeAction} bracket order for {quantity} shares of {chartZone.Symbol}:\r\n";
                        message += $"https://trademanagerservice{sim}.azurewebsites.net/api/TradeManagerHttpFunction?symbol={chartZone.Symbol}&action={tradeAction}&stop={stopLimit}&exit={exitLimit}&qty={quantity}&key={base64Key}";
                        
                        message += $"\r\n\r\nSend limit {tradeAction} bracket order for {quantity} shares of {chartZone.Symbol} at {limitPrice.ToMoneyFormat()}:\r\n";
                        message += $"https://trademanagerservice{sim}.azurewebsites.net/api/TradeManagerHttpFunction?symbol={chartZone.Symbol}&action={tradeAction}&limit={limitPrice}&stop={stopLimit}&exit={exitLimit}&qty={quantity}&key={base64Key}";

                        var trailingStopAmount = CreateInitialTrailingStopAmount(chartZone, chartParams, tradeAction.Value);
                        message += $"\r\n\r\nSend market {tradeAction} trailing stop order for {quantity} shares of {chartZone.Symbol} with trailing stop amount of {trailingStopAmount.ToMoneyFormat()}:\r\n";
                        message += $"https://trademanagerservice{sim}.azurewebsites.net/api/TradeManagerHttpFunction?symbol={chartZone.Symbol}&action={tradeAction}&trailingStop={trailingStopAmount}&exit={exitLimit}&qty={quantity}&key={base64Key}";

                        SendAlert($"Confirmation Entry", message);
                    }
                }
                else
                {
                    _logger.LogInformation($"Confirmation entry already sent for {chartZone.Symbol}");
                }
            }
            else
            {
                _logger.LogInformation($"No confirmation entry for {chartZone.Symbol}");
            }

            return chartZone.ConfirmationEntrySent;
        }

        private async Task<bool> TakeMinimumProfitAndClosePosition(AccountResponse account, ChartZone chartZone,
            AccountPositionResponse position, IEnumerable<AccountOrderResponse> orders, QuoteResponse quote, string authToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            if (position is null)
            {
                throw new ArgumentNullException(nameof(position));
            }
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (orders is null)
            {
                throw new ArgumentNullException(nameof(orders));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            var takeLongProfit = position.LongShort == PositionType.Long && _tradeManagerOptions.MinimumLongProfitDollars.HasValue &&
                position.OpenProfitLoss >= _tradeManagerOptions.MinimumLongProfitDollars.Value;

            var takeShortProfit = position.LongShort == PositionType.Short && _tradeManagerOptions.MinimumShortProfitDollars.HasValue &&
                position.OpenProfitLoss >= _tradeManagerOptions.MinimumShortProfitDollars.Value;

            if (takeLongProfit || takeShortProfit)
            {
                // try to get most recent order that matches the current position
                if (!(await PositionCreatedHereAsync(chartZone, position, orders)))
                {
                    _logger.LogWarning($"Can't take minimum profit for {position.Symbol} because TradeManager didn't create the position.");
                    return false;
                }

                // close the position for minumum profit
                var sendOrderSuccess = await ClosePositionAsync(account, position, orders, chartZone, quote, authToken);
                if (sendOrderSuccess)
                {
                    _logger.LogInformation($"Closed {chartZone.Symbol} position for minimum ${_tradeManagerOptions.MinimumLongProfitDollars.Value} profit.");
                }
                return true;
            }

            return false;
        }

        private async Task<bool> PositionCreatedHereAsync(ChartZone chartZone, AccountPositionResponse position, IEnumerable<AccountOrderResponse> orders)
        {
            // try to get most recent order that matches the current position
            var mostRecentFilledOrderForPosition = orders
                .Where(order => order.Status == OrderStatusType.FLL &&
                    order.Type == (position.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.SellShort))
                .OrderByDescending(order => order.FilledCanceled.Value)
                .FirstOrDefault();

            if (mostRecentFilledOrderForPosition is null)
            {
                _logger.LogWarning($"No {position.LongShort} order found for the {position.Symbol} position of {position.Quantity} shares.");
                return false;
            }

            // see if the order was created by us - assume it was us if the filled date and column timestamp are within a few minutes of each other
            if (!chartZone.LastFilledDate.HasValue)
            {
                return false;
            }

            var orderCreatedHere = false;
            // good chance filled date/time won't match if orginal order was a limit order
            if (chartZone.LastFilledDate.Value.UtcDateTime.EqualWithinRange(mostRecentFilledOrderForPosition.FilledCanceled.Value, TimeSpan.FromMinutes(5)))
            {
                orderCreatedHere = true;
            }
            else if (chartZone.LastFilledDate.Value.UtcDateTime.EqualWithinRange(mostRecentFilledOrderForPosition.TimeStamp, TimeSpan.FromMinutes(5)))
            {
                // if we can match up the date the order was created, update with the actual filled date
                await _chartZoneRepository.UpdateLastFilledDateAsync(chartZone, mostRecentFilledOrderForPosition.FilledCanceled);
                _logger.LogInformation($"Replaced order timestamp {mostRecentFilledOrderForPosition.TimeStamp} with filled date {mostRecentFilledOrderForPosition.FilledCanceled.Value} for {position.Symbol} position.");
                orderCreatedHere = true;
            }
            else
            {
                _logger.LogWarning($"Could not determine if {position.Symbol} position originated here. LastFilledDate = {chartZone.LastFilledDate.Value.DateTime}, " +
                    $"order timestamp = {mostRecentFilledOrderForPosition.TimeStamp}, filled date = {mostRecentFilledOrderForPosition.FilledCanceled.Value} for {position.Symbol} position.");
            }

            return orderCreatedHere;
        }

        private async Task AuditOrderSentStatusAsync(ChartZone chartZone, IEnumerable<AccountOrderResponse> orders)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (orders is null)
            {
                throw new ArgumentNullException(nameof(orders));
            }

            // if the OrderSent flag is true but no position or orders exist any longer, reset OrderSent
            var openLongOrShortOrders = orders.Where(order => (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                (order.Type == TradeActionTypeEx.Buy || order.Type == TradeActionTypeEx.SellShort));

            if (chartZone.OrderSent != TradeType.None && chartZone.ConfirmationEntrySent == TradeType.None && !openLongOrShortOrders.Any())
            {
                chartZone.OrderSent = TradeType.None;
                await _chartZoneRepository.AddOrUpdateOrderSentAsync(chartZone);
                _logger.LogInformation($"Reset order sent status for {chartZone.Symbol} since no open positions or pending long/short orders were found.");
            }
        }

        private async Task CheckForZoneAlertsAsync(ChartZone chartZone, QuoteResponse quote, TradeType previouslySentConfirmationEntry)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            string buyOrSellZone = null;
            var currentPrice = quote.Last;
            var inBuyZone = currentPrice >= chartZone.BuyZoneDistal && currentPrice <= chartZone.BuyZoneProximal;
            var belowBuyZone = currentPrice > 0 && currentPrice < chartZone.BuyZoneDistal;
            var inSellZone = currentPrice >= chartZone.SellZoneProximal && currentPrice <= chartZone.SellZoneDistal;
            var aboveSellZone = currentPrice > 0 && currentPrice > chartZone.SellZoneDistal;

            if (previouslySentConfirmationEntry != TradeType.Long && 
                chartZone.OrderSent != TradeType.Long && chartZone.OrderSent != TradeType.Both)
            {
                if (inBuyZone)
                {
                    buyOrSellZone = "in the buy";
                }
                else if (belowBuyZone)
                {
                    buyOrSellZone = "below the buy";
                }
            }
            else if (previouslySentConfirmationEntry != TradeType.Short &&
                chartZone.OrderSent != TradeType.Short && chartZone.OrderSent != TradeType.Both)
            {
                if (inSellZone)
                {
                    buyOrSellZone = "in the sell";
                }
                else if (aboveSellZone)
                {
                    buyOrSellZone = "above the sell";
                }
            }

            if (!string.IsNullOrEmpty(buyOrSellZone))
            {
                var message = $"{chartZone.Symbol} is {buyOrSellZone} zone";
                _logger.LogInformation(message);

                if (_tradeManagerOptions.SendZoneAlerts &&
                   (!chartZone.LastZoneAlert.HasValue || chartZone.LastZoneAlert.Value.UtcDateTime.Date < DateTimeOffset.UtcNow.Date))
                {
                    SendAlert($"Zone Alert", message);
                    await _chartZoneRepository.UpdateLastZoneAlertAsync(chartZone);
                }
            }
        }

        private void CheckIfPriceExceededZone(ChartZone chartZone, QuoteResponse quote)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            var passedZone = PriceExceededZone(chartZone, quote);
            if (passedZone != TradeType.None)
            {
                var zone = passedZone == TradeType.Long ? "buy" : "sell";
                SendAlert("Zone Passed", $"{chartZone.Symbol} went past the {zone} zone");
            }
        }

        private TradeType PriceExceededZone(ChartZone chartZone, QuoteResponse quote, double percentOfZoneSpread = 0)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            // calculate whether we're close or in a buy or sell zone. even though we're placing bracket orders,
            // waiting until we're close to a buy or sell zone will help prevent premature maxxing out of buying power.
            var buyZoneSpread = chartZone.BuyZoneProximal - chartZone.BuyZoneDistal;
            var sellZoneSpread = chartZone.SellZoneDistal - chartZone.SellZoneProximal;

            // make sure buy/sell zones are still valid. if price shoots past the distal line by more than 50% 
            // of the zone spread, we're calling this zone invalid and therefore the trade is marked as inactive.
            if ((quote.Last < (chartZone.BuyZoneDistal - (buyZoneSpread * percentOfZoneSpread)) ||
                 chartZone.BuyZoneProximal <= 0 || chartZone.BuyZoneDistal <= 0) &&
                 chartZone.OrderSent != TradeType.Long && chartZone.OrderSent != TradeType.Both && chartZone.ConfirmationEntrySent == TradeType.Long)
            {
                return TradeType.Long;
            }
            else if ((quote.Last > (chartZone.SellZoneDistal + (sellZoneSpread * percentOfZoneSpread)) ||
                 chartZone.SellZoneProximal <= 0 || chartZone.SellZoneDistal <= 0) &&
                 chartZone.OrderSent != TradeType.Short && chartZone.OrderSent != TradeType.Both && chartZone.ConfirmationEntrySent != TradeType.Short)
            {
                return TradeType.Short;
            }

            return TradeType.None;
        }

        private async Task<TradeCommand> CalculateTradeCommandAsync(ChartZone chartZone, ChartParameters chartParams, QuoteResponse quote)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            TradeCommand tradeCommand = null;
            var currentPrice = quote.Last;

            // calculate whether we're close or in a buy or sell zone. even though we're placing bracket orders,
            // waiting until we're close to a buy or sell zone will help prevent premature maxxing out of buying power.
            var buyZoneSpread = chartZone.BuyZoneProximal - chartZone.BuyZoneDistal;
            var sellZoneSpread = chartZone.SellZoneDistal - chartZone.SellZoneProximal;
            var buyToSellZoneSpread = chartZone.SellZoneProximal - chartZone.BuyZoneProximal;

            // make sure buy/sell zones are still valid. if price shoots past the distal line by more than 50% 
            // of the zone spread, we're calling this zone invalid and therefore the symbol is marked as inactive.
            const double percentOfZoneSpread = 0.5;
            var invalidZone = PriceExceededZone(chartZone, quote, percentOfZoneSpread);
            if (invalidZone != TradeType.None)
            {
                // zone not valid, set the symbol to inactive
                chartZone.Active = false;
                await _chartZoneRepository.UpdateActiveStatusAsync(chartZone);
                var zone = invalidZone == TradeType.Long ? "buy" : "sell";
                _logger.LogInformation($"{chartZone.Symbol} {zone} zone no longer valid, marking as inactive");
                return tradeCommand;
            }

            const double percentOfProximalRange = 0.1;
            const double percentOfZoneRange = 0.2;
            bool withinLongLimitRange, withinLongMarketRange = false, withinShortLimitRange = false, withinShortMarketRange = false;

            // within 10% of the buy zone
            withinLongLimitRange = currentPrice > chartZone.BuyZoneProximal &&
                currentPrice <= (chartZone.BuyZoneProximal + (buyToSellZoneSpread * percentOfProximalRange));

            if (!withinLongLimitRange)
            {
                // in the buy zone with a 20% margin on the distal side
                withinLongMarketRange = currentPrice > (chartZone.BuyZoneDistal + (buyZoneSpread * percentOfZoneRange)) &&
                    currentPrice <= chartZone.BuyZoneProximal;

                if (!withinLongMarketRange)
                {
                    // within 10% of the sell zone
                    withinShortLimitRange = currentPrice >= (chartZone.SellZoneProximal - (buyToSellZoneSpread * percentOfProximalRange)) &&
                        currentPrice < chartZone.SellZoneProximal;

                    if (!withinShortLimitRange)
                    {
                        // in the sell zone with a 20% margin on the distal side
                        withinShortMarketRange = currentPrice >= chartZone.SellZoneProximal &&
                            currentPrice < (chartZone.SellZoneDistal - (sellZoneSpread * percentOfZoneRange));
                    }
                }
            }

            var longConfirmationEntryRequired = chartZone.ConfirmationEntry == TradeType.Long || chartZone.ConfirmationEntry == TradeType.Both;
            var shortConfirmationEntryRequired = chartZone.ConfirmationEntry == TradeType.Short || chartZone.ConfirmationEntry == TradeType.Both;

            // if long reward/risk ratio is good and we're close to a buy zone and then make the trade 
            if (chartParams.LongRewardRiskRatio >= _tradeManagerOptions.MinRewardRiskRatio ||
                chartZone.OverrideRewardRisk == TradeType.Long || chartZone.OverrideRewardRisk == TradeType.Both)
            {
                _logger.LogInformation($"{chartZone.Symbol} {TradeActionType.BUY} reward/risk ratio: {chartParams.LongRewardRiskRatio}");

                if (withinLongLimitRange)
                {
                    if (!longConfirmationEntryRequired)
                    {
                        // set limit order parameters
                        tradeCommand = new TradeCommand
                        {
                            OrderType = OrderType.Limit,
                            TradeAction = TradeActionType.BUY
                        };
                    }
                }
                else if (withinLongMarketRange)
                {
                    if (!longConfirmationEntryRequired)
                    {
                        // set market order parameters
                        tradeCommand = new TradeCommand
                        {
                            OrderType = OrderType.Market,
                            TradeAction = TradeActionType.BUY
                        };
                    }
                }
                else
                {
                    _logger.LogInformation($"{chartZone.Symbol} not close enough to a buy zone to {TradeActionType.BUY}");
                }
            }
            else
            {
                _logger.LogInformation($"{chartZone.Symbol} doesn't meet the minimum reward/risk ratio ({chartParams.LongRewardRiskRatio}) to {TradeActionType.BUY}.");
            }

            // if short reward/risk ratio is good and we're close to a sell zone and then make the trade 
            if (chartParams.ShortRewardRiskRatio >= _tradeManagerOptions.MinRewardRiskRatio ||
                chartZone.OverrideRewardRisk == TradeType.Short || chartZone.OverrideRewardRisk == TradeType.Both)
            {
                _logger.LogInformation($"{chartZone.Symbol} {TradeActionType.SELLSHORT} reward/risk ratio: {chartParams.ShortRewardRiskRatio}");

                if (withinShortLimitRange)
                {
                    if (!shortConfirmationEntryRequired)
                    {
                        // set limit order parameters
                        tradeCommand = new TradeCommand
                        {
                            OrderType = OrderType.Limit,
                            TradeAction = TradeActionType.SELLSHORT
                        };
                    }
                }
                else if (withinShortMarketRange)
                {
                    if (!shortConfirmationEntryRequired)
                    {
                        // set market order parameters
                        tradeCommand = new TradeCommand
                        {
                            OrderType = OrderType.Market,
                            TradeAction = TradeActionType.SELLSHORT
                        };
                    }
                }
                else
                {
                    _logger.LogInformation($"{chartZone.Symbol} not close enough to a sell zone to {TradeActionType.SELLSHORT}");
                }
            }
            else
            {
                _logger.LogInformation($"{chartZone.Symbol} doesn't meet the minimum reward/risk ratio ({chartParams.ShortRewardRiskRatio}) to {TradeActionType.SELLSHORT}.");
            }

            return tradeCommand;
        }

        private async Task CancelAnyOpenOrdersAsync(IEnumerable<AccountOrderResponse> orders, string authToken)
        {
            if (orders != null && orders.Any())
            {
                var openOrders = orders.Where(order =>
                    order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON);

                if (openOrders.Any())
                {
                    _logger.LogInformation($"Found {openOrders.Count()} open orders for {openOrders.First().Symbol}.");
                    await CancelOpenOrdersAsync(openOrders, authToken);
                    await Task.Delay(OrderFillDelayMs);
                }
            }
        }

        private void CheckForExceededStopLimits(IEnumerable<AccountPositionResponse> allPositions,
            IEnumerable<AccountOrderResponse> allOrders, IEnumerable<QuoteResponse> quotes)
        {
            if (allPositions is null)
            {
                throw new ArgumentNullException(nameof(allPositions));
            }
            if (allOrders is null)
            {
                throw new ArgumentNullException(nameof(allOrders));
            }
            if (quotes is null)
            {
                throw new ArgumentNullException(nameof(quotes));
            }

            foreach (var position in allPositions)
            {
                var quote = quotes.Single(quote => quote.Symbol == position.Symbol);

                // check if a stop limit already exists
                var stopLimitTradeAction = position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover;
                var stopLimitOrders = allOrders.Where(order => order.Symbol == position.Symbol &&
                    (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                     order.Type == stopLimitTradeAction && order.Legs.First().OrderType == OrderTypeEx.StopMarket);

                if (stopLimitOrders.Any())
                {
                    var stopLimitOrder = stopLimitOrders.First();
                    if ((stopLimitOrder.Type == TradeActionTypeEx.Sell && quote.Last <= stopLimitOrder.StopPrice) ||
                        (stopLimitOrder.Type == TradeActionTypeEx.BuyToCover && quote.Last >= stopLimitOrder.StopPrice))
                    {
                        // somehow price moved past our stop limit price (globex)
                        var message = $"Price of {stopLimitOrder.Symbol} (${quote.LastPriceDisplay}) has gone beyond the stop limit price of ${stopLimitOrder.StopPrice}.";
                        _stopLimitAlerts.Add(message);
                        _logger.LogWarning(message);
                    }
                }
            }
        }

        private void CheckForExceededTargetLimits(IEnumerable<AccountPositionResponse> allPositions,
            IEnumerable<AccountOrderResponse> allOrders, IEnumerable<QuoteResponse> quotes)
        {
            if (allPositions is null)
            {
                throw new ArgumentNullException(nameof(allPositions));
            }
            if (allOrders is null)
            {
                throw new ArgumentNullException(nameof(allOrders));
            }
            if (quotes is null)
            {
                throw new ArgumentNullException(nameof(quotes));
            }

            foreach (var position in allPositions)
            {
                var quote = quotes.Single(quote => quote.Symbol == position.Symbol);

                // check if a stop limit already exists
                var exitLimitTradeAction = position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover;
                var exitLimitOrders = allOrders.Where(order => order.Symbol == position.Symbol &&
                    (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                     order.Type == exitLimitTradeAction && order.Legs.First().OrderType == OrderTypeEx.Limit);

                if (exitLimitOrders.Any())
                {
                    var exitLimitOrder = exitLimitOrders.First();
                    if ((exitLimitOrder.Type == TradeActionTypeEx.Sell && quote.Last > exitLimitOrder.LimitPrice) ||
                        (exitLimitOrder.Type == TradeActionTypeEx.BuyToCover && quote.Last < exitLimitOrder.LimitPrice))
                    {
                        // somehow price moved past our target limit price (globex)
                        var message = $"Price of {exitLimitOrder.Symbol} (${quote.LastPriceDisplay}) has gone beyond the target limit price of ${exitLimitOrder.LimitPrice}.";
                        _targetLimitAlerts.Add(message);
                        _logger.LogInformation(message);
                    }
                }
            }
        }

        private async Task CheckForTrailingStopAsync(AccountResponse account, ChartParameters chartParams,
            AccountPositionResponse position, IEnumerable<AccountOrderResponse> orders, QuoteResponse quote, ChartZone chartZone, string authToken)
        {
            if (position is null)
            {
                throw new ArgumentNullException(nameof(position));
            }
            if (orders is null)
            {
                throw new ArgumentNullException(nameof(orders));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            // check if a trailing stop order already exists
            var stopTradeAction = position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover;
            var openTrailingStopOrders = orders.Where(order =>
                (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                 order.Type == stopTradeAction && order.TrailingStop != null);

            if (openTrailingStopOrders.Any())
            {
                _logger.LogInformation($"Trailing stop order already exists for {position.Symbol}.");
                return;
            }

            // try to get most recent order that matches the current position
            var tradeAction = position.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.SellShort;
            var mostRecentOrderForPosition = orders
                .Where(order => order.Status == OrderStatusType.FLL && order.Type == tradeAction)
                .OrderByDescending(order => order.FilledCanceled.Value)
                .FirstOrDefault();

            if (mostRecentOrderForPosition is null)
            {
                _logger.LogWarning($"No {tradeAction} order found for {position.Symbol}, can't create trailing stop.");
                return;
            }

            // use percent of trailing stop amount or one third the distance between buy and sell zones, whichever is less
            //const double distalLinePercent = 0.1;
            //var buySellZoneSpread = chartZone.SellZoneProximal - chartZone.BuyZoneProximal;
            //var trailingStopAmount = CalculateTrailingStopAmount(chartZone, chartParams);

            //// see if this position already has a stop market order
            //var stopMarketOrder = orders.Where(order =>
            //    (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
            //     order.Type == stopTradeAction && order.Legs?.FirstOrDefault()?.OrderType == OrderTypeEx.StopMarket)
            //    .FirstOrDefault();

            //// create a trailing stop if the current price is higher than the filled price and the trailing stop amount from the distal
            //bool createTrailingStop;
            //if (position.LongShort == PositionType.Long)
            //{
            //    // use current stop market limit price if it's higher than zone distal line
            //    double stopLimitPrice;
            //    if (stopMarketOrder != null && stopMarketOrder.StopPrice > 0)
            //    {
            //        stopLimitPrice = Math.Max(chartZone.BuyZoneDistal, stopMarketOrder.StopPrice);
            //    }
            //    else
            //    {
            //        stopLimitPrice = chartZone.BuyZoneDistal;
            //    }

            //    var trailingStopEntryPrice = stopLimitPrice + trailingStopAmount;
            //    var distanceFromFillPrice = mostRecentOrderForPosition.FilledPrice + (buySellZoneSpread * distalLinePercent);
            //    createTrailingStop = quote.Last >= Math.Max(distanceFromFillPrice, trailingStopEntryPrice);
            //}
            //else
            //{
            //    // use current stop market limit price if it's lower than zone distal line
            //    double stopLimitPrice;
            //    if (stopMarketOrder != null && stopMarketOrder.StopPrice > 0)
            //    {
            //        stopLimitPrice = Math.Min(chartZone.BuyZoneDistal, stopMarketOrder.StopPrice);
            //    }
            //    else
            //    {
            //        stopLimitPrice = chartZone.BuyZoneDistal;
            //    }

            //    var trailingStopEntryPrice = stopLimitPrice - trailingStopAmount;
            //    var distanceFromFillPrice = mostRecentOrderForPosition.FilledPrice - (buySellZoneSpread * distalLinePercent);
            //    createTrailingStop = quote.Last <= Math.Max(distanceFromFillPrice, trailingStopEntryPrice);
            //}

            bool createTrailingStop = false;
            var trailingStopAmount = Math.Round(chartParams.AverageTrueRange * _tradeManagerOptions.TrailingStopPercentATR.Value, 2, MidpointRounding.AwayFromZero);
            var trailingStopAmountCost = trailingStopAmount * Math.Abs(position.Quantity);
            double minProfit = 0, minProfitForTrailingStop = 0;

            // if we've met our minimum profit + the dollar amount of the trailing stop, add the trailing stop
            if (position.LongShort == PositionType.Long)
            {
                if (_tradeManagerOptions.MinimumLongProfitDollars.HasValue)
                {
                    minProfit = _tradeManagerOptions.MinimumLongProfitDollars.Value;
                    minProfitForTrailingStop = minProfit + trailingStopAmountCost;
                    createTrailingStop = position.OpenProfitLoss >= minProfitForTrailingStop;
                }
                else
                {
                    _logger.LogInformation($"\"MinimumLongProfitDollars\" config setting missing, can't create trailing stop for {position.Symbol}.");
                    return;
                }
            }
            else if (position.LongShort == PositionType.Short)
            {
                if (_tradeManagerOptions.MinimumShortProfitDollars.HasValue)
                {
                    minProfit = _tradeManagerOptions.MinimumShortProfitDollars.Value;
                    minProfitForTrailingStop = minProfit + trailingStopAmountCost;
                    createTrailingStop = position.OpenProfitLoss >= minProfitForTrailingStop;
                }
                else
                {
                    _logger.LogInformation($"\"MinimumShortProfitDollars\" config setting missing, can't create trailing stop for {position.Symbol}.");
                    return;
                }
            }

            // see if the order was created by us - assume it was us if the filled date and column timestamp are within a few minutes of each other
            if (!(await PositionCreatedHereAsync(chartZone, position, orders)))
            {
                _logger.LogInformation($"{position.Symbol} position was not created by TradeManager, can't create trailing stop.");
            }
            else if (createTrailingStop)
            {
                // first cancel any existing limit orders
                await CancelAnyOpenOrdersAsync(orders, authToken);

                // send an exit limit + trailing stop order
                var positionTradeAction = position.LongShort == PositionType.Long ? TradeActionType.BUY : TradeActionType.SELLSHORT;
                var trailingStopExitOrder = new GroupOrderRequest
                {
                    Type = OSOType.BRK,
                    Orders = CreateTrailingStopAndExitOrder(chartParams, positionTradeAction, position.Quantity, new OrderDuration(DurationType.GTC), trailingStopAmount)
                };

                var orderResponse = await SendOrderAsync(account, trailingStopExitOrder, quote, chartZone, authToken);
                if (orderResponse.Success && _tradeManagerOptions.SendOrderAlerts)
                {
                    SendAlert("Trailing Stop", $"Trailing stop ordered for {position.Symbol}. Trailing stop amount: ${trailingStopAmount}");
                }
            }
            else
            {
                _logger.LogInformation($"{position.Symbol} needs to reach {minProfitForTrailingStop.ToString("$#,###.00")} " +
                    $"profit to enable trailing stop for minumum {minProfit.ToMoneyFormat()} profit.");
            }
        }

        private async Task CancelOrphanedExitOrdersAsync(IEnumerable<AccountPositionResponse> allPositions, IEnumerable<AccountOrderResponse> allOrders, string authToken)
        {
            if (allPositions is null)
            {
                throw new ArgumentNullException(nameof(allPositions));
            }
            if (allOrders is null)
            {
                throw new ArgumentNullException(nameof(allOrders));
            }

            var openPositionSymbols = allPositions.Select(pos => pos.Symbol);

            var openOrderSymbols = allOrders.Where(order =>
                order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON)
                .Select(order => order.Symbol)
                .Distinct();

            var symbolsWithOpenOrders = openOrderSymbols
                .Except(openPositionSymbols)
                .OrderBy(symbol => symbol);

            if (symbolsWithOpenOrders.Any())
            {
                foreach (var symbol in symbolsWithOpenOrders)
                {
                    var openOrders = allOrders.Where(order => order.Symbol.Equals(symbol, StringComparison.InvariantCultureIgnoreCase) &&
                        (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON));

                    var openBracketOrder = openOrders.FirstOrDefault(order => order.Type == TradeActionTypeEx.Buy || order.Type == TradeActionTypeEx.SellShort);
                    if (openBracketOrder != null)
                    {
                        var bracket = openOrders.Count() > 1 ? " bracket" : string.Empty;
                        _logger.LogInformation($"Found an unfilled {openBracketOrder.Type}{bracket} order for {symbol}, leaving.");
                    }
                    else
                    {
                        _logger.LogInformation($"Found {openOrders.Count()} open exit orders for {symbol} with no position, canceling...");
                        await CancelOpenOrdersAsync(openOrders, authToken);
                    }
                }
            }
        }

        private async Task CheckPositionHighsAndLows(IEnumerable<AccountPositionResponse> positions, IEnumerable<QuoteResponse> quotes, int daysBack, string authToken)
        {
            if (positions is null)
            {
                throw new ArgumentNullException(nameof(positions));
            }
            if (quotes is null)
            {
                throw new ArgumentNullException(nameof(quotes));
            }

            var fourteenDayLowAlerts = new List<string>();
            var fourteenDayHighAlerts = new List<string>();

            foreach (var position in positions)
            {
                var positionQuote = quotes.Single(quote => quote.Symbol == position.Symbol);
                var barCharts = await GetBarChartDataAsync(position.Symbol, daysBack, authToken);

                if (barCharts.Any())
                {
                    var periodHighs = barCharts.Select(barChart => barChart.High).OrderByDescending(high => high);
                    var periodLows = barCharts.Select(barCharts => barCharts.Low).OrderBy(low => low);

                    if (position.LongShort == PositionType.Long)
                    {
                        if (positionQuote.Last >= periodHighs.First())
                        {
                            fourteenDayHighAlerts.Add($"{position.Symbol} is trading at its 14 day high");
                        }
                        else if (positionQuote.Last >= periodHighs.ElementAt(1))
                        {
                            fourteenDayHighAlerts.Add($"{position.Symbol} is trading near its 14 day high");
                        }
                    }
                    else
                    {
                        if (positionQuote.Last <= periodLows.First())
                        {
                            fourteenDayLowAlerts.Add($"{position.Symbol} is trading at its 14 day low");
                        }
                        else if (positionQuote.Last <= periodLows.ElementAt(1))
                        {
                            fourteenDayLowAlerts.Add($"{position.Symbol} is trading near its 14 day low");
                        }
                    }
                }
            }

            if ((fourteenDayLowAlerts.Any() || fourteenDayHighAlerts.Any()) && _tradeManagerOptions.SendOrderAlerts)
            {
                string message = string.Empty;

                fourteenDayLowAlerts.ForEach(alert =>
                {
                    message += alert + Environment.NewLine;
                });

                fourteenDayHighAlerts.ForEach(alert =>
                {
                    message += alert + Environment.NewLine;
                });

                SendAlert("14 Day High/Low Alerts", message);
            }
        }

        private async Task<IEnumerable<BarChartResponse>> GetBarChartDataAsync(string symbol, int daysBack, string authToken)
        {
            const int maxAttempts = 3;
            int attempt;
            var barCharts = new List<BarChartResponse>();

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var barChartStreamResult = _tradeStationApiClient.StreamBarChartsFromDaysBackAsync(
                        symbol, DateTimeOffset.Now, daysBack, TimeUnit.Daily, 1, authToken);

                    await foreach (var barChart in barChartStreamResult)
                    {
                        if (barChart.Open > 0 && barChart.Close > 0)
                        {
                            barCharts.Add(barChart);
                        }
                    }
                    break;
                }
                catch (TradeStationApiException tae) when (tae.StatusCode == HttpStatusCode.ResetContent)
                {
                    _logger.LogWarning(tae.Message);
                    if (attempt < maxAttempts)
                    {
                        barCharts.Clear();
                        await Task.Delay(500);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error streaming {symbol} bar chart data: {ex.Message}");
                    if (attempt < maxAttempts)
                    {
                        barCharts.Clear();
                        await Task.Delay(500);
                    }
                }
            }
            return barCharts;
        }

        private double CreateInitialTrailingStopAmount(ChartZone chartZone, ChartParameters chartParams, TradeActionType tradeAction)
        {
            // for the initial order, use normal trailing stop amount or the buy/zell zone risk amount, whichever is higher
            var trailingStopAmount = CalculateTrailingStopAmount(chartZone, chartParams);
            var initialRiskAmount = tradeAction == TradeActionType.BUY ?
                (chartZone.BuyZoneProximal - chartParams.LongStopLimit) : (chartZone.SellZoneProximal - chartParams.ShortStopLimit);

            return Math.Max(trailingStopAmount, Math.Round(initialRiskAmount, 2, MidpointRounding.AwayFromZero));
        }

        private double CalculateTrailingStopAmount(ChartZone chartZone, ChartParameters chartParams)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }

            // take the percentage of ATR or 1/4 the buy/sell zone spread, whichever is less
            var percentOfAverageTrueRange = Math.Round(chartParams.AverageTrueRange * _tradeManagerOptions.TrailingStopPercentATR.Value, 2, MidpointRounding.AwayFromZero);

            var buySellZoneSpread = chartZone.SellZoneProximal - chartZone.BuyZoneProximal;
            var percentOfBuySellZoneSpread = Math.Round(buySellZoneSpread / 4, 2, MidpointRounding.AwayFromZero);

            return Math.Min(percentOfAverageTrueRange, percentOfBuySellZoneSpread);
        }

        private OrderRequest CreateBracketOrder(ChartParameters chartParams, ChartZone chartZone, OrderType orderType, TradeActionType tradeAction, long quantity)
        {
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (orderType != OrderType.Limit && orderType != OrderType.Market)
            {
                throw new ArgumentNullException("Unsupported OrderType", nameof(orderType));
            }

            double entryLimit;
            switch (tradeAction)
            {
                case TradeActionType.BUY:
                    entryLimit = chartZone.BuyZoneProximal;
                    break;

                case TradeActionType.SELLSHORT:
                    entryLimit = chartZone.SellZoneProximal;
                    break;

                default:
                    throw new ArgumentException("Unsupported TradeActionType", nameof(tradeAction));
            }

            OrderDuration orderDuration = null;
            if (_tradeManagerOptions.GTDExpirationDays.HasValue)
            {
                var gtdDate = DateTime.UtcNow.Date.AddBusinessDays(_tradeManagerOptions.GTDExpirationDays.Value);
                orderDuration = new OrderDuration(DurationType.GTD, gtdDate);
            }
            else
            {
                orderDuration = new OrderDuration(DurationType.DAY);
            }

            var bracketOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                LimitPrice = orderType == OrderType.Limit ? entryLimit.ToString() : null,
                OrderType = orderType,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = chartParams.Symbol,
                TradeAction = tradeAction,
                OSOs = new List<OSO>
                {
                    new OSO
                    {
                        Type = OSOType.BRK,
#if USE_TRAILING_STOPS
                        Orders = CreateTrailingStopAndExitOrder(chartParams, tradeAction, quantity, 
                            new OrderDuration(DurationType.GTC), CreateInitialTrailingStopAmount(chartZone, chartParams, tradeAction))
#else                        
                        Orders = CreateExitOrders(chartParams, tradeAction, quantity, new OrderDuration(DurationType.GTC))
#endif
                    }
                }
            };

            return bracketOrder;
        }

        private List<OrderRequest> CreateExitOrders(ChartParameters chartParams,
            TradeActionType tradeAction, long quantity, OrderDuration orderDuration)
        {
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }
            if (orderDuration is null)
            {
                throw new ArgumentNullException(nameof(orderDuration));
            }

            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;
            double stopLimit, exitLimit;

            switch (tradeAction)
            {
                case TradeActionType.BUY:
                    limitOrderTradeAction = TradeActionType.SELL;
                    exitLimit = chartParams.LongExitLimit;
                    stopLimit = chartParams.LongStopLimit;
                    break;

                case TradeActionType.SELLSHORT:
                    limitOrderTradeAction = TradeActionType.BUYTOCOVER;
                    exitLimit = chartParams.ShortExitLimit;
                    stopLimit = chartParams.ShortStopLimit;
                    break;

                default:
                    throw new ArgumentException("Unsupported TradeActionType", nameof(tradeAction));
            }

            return base.CreateExitOrders(chartParams.Symbol, limitOrderTradeAction, exitLimit, stopLimit, quantity, orderDuration);
        }

        private List<OrderRequest> CreateTrailingStopAndExitOrder(ChartParameters chartParams,
            TradeActionType tradeAction, long quantity, OrderDuration orderDuration, double trailingStopAmount)
        {
            if (chartParams is null)
            {
                throw new ArgumentNullException(nameof(chartParams));
            }

            // determine what the exit and stop order types will be
            TradeActionType exitOrderTradeAction;
            double exitLimit;

            switch (tradeAction)
            {
                case TradeActionType.BUY:
                    exitOrderTradeAction = TradeActionType.SELL;
                    exitLimit = chartParams.LongExitLimit;
                    break;

                case TradeActionType.SELLSHORT:
                    exitOrderTradeAction = TradeActionType.BUYTOCOVER;
                    exitLimit = chartParams.ShortExitLimit;
                    break;

                default:
                    throw new ArgumentException("Unsupported TradeActionType", nameof(tradeAction));
            }

            return base.CreateTrailingStopAndExitOrder(chartParams.Symbol, exitOrderTradeAction, exitLimit, trailingStopAmount, quantity, orderDuration);
        }

        private void SendStopLimitAlerts()
        {
            if (_stopLimitAlerts.Any() && _tradeManagerOptions.SendOrderAlerts)
            {
                string subject = "Stop Limit Alert";
                if (_stopLimitAlerts.Count() > 1)
                {
                    subject += "s";
                }

                string message = string.Empty;
                _stopLimitAlerts.ForEach(alert =>
                {
                    message += alert + Environment.NewLine;
                });

                SendAlert(subject, message);
            }
        }

        private void SendTargetLimitAlerts()
        {
            if (_targetLimitAlerts.Any() && _tradeManagerOptions.SendOrderAlerts)
            {
                string subject = "Target Limit Alert";
                if (_targetLimitAlerts.Count() > 1)
                {
                    subject += "s";
                }

                string message = string.Empty;
                _targetLimitAlerts.ForEach(alert =>
                {
                    message += alert + Environment.NewLine;
                });

                SendAlert(subject, message);
            }
        }

        private bool IsBeforeMarketOpen()
        {
            var nowEST = DateTime.Now.ToEasternStandardTime();
            var targetTime = new DateTime(nowEST.Year, nowEST.Month, nowEST.Day, 9, 0, 0); // 9:00AM EST
            return IsWithinTargetWindow(targetTime);
        }

        private bool IsBeforeExtendedMarketCloses()
        {
            var nowEST = DateTime.Now.ToEasternStandardTime();
            var targetTime = new DateTime(nowEST.Year, nowEST.Month, nowEST.Day, 19, 30, 0); // 7:30PM EST
            return IsWithinTargetWindow(targetTime);
        }

        private bool IsWithinTargetWindow(DateTime targetTime)
        {
            var nowEST = DateTime.Now.ToEasternStandardTime();
            var startWindow = targetTime.AddMinutes(-1);
            var endWindow = targetTime.AddMinutes(1);

            return (nowEST.DayOfWeek > DayOfWeek.Sunday && nowEST.DayOfWeek < DayOfWeek.Saturday) &&
                (nowEST >= startWindow && nowEST <= endWindow);
        }
    }
}
