using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.TradeLogic;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.Trading.Services.Models;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.Trading.Services
{
    public class TradingServiceBase
    {
        public const int OrderFillDelayMs = 1000;

        protected readonly ITradeStationApiClient _tradeStationApiClient;   
        protected readonly SystemOptions _systemOptions;
        protected readonly TradeStationApiClientOptions _tradeStationApiOptions;
        protected readonly TradeCoordinatorOptions _tradeCoordinatorOptions;
        protected readonly ConnectionStrings _connectionStrings;
        protected readonly TradeCoordinatorRepository _tradeCoordinatorRepository;
        protected readonly LocalTradingRepository _localTradingRepository;
        protected readonly ITokenService _tokenService;

        private readonly ILogger<TradingServiceBase> _logger;
        protected readonly CancellationToken _cancellationToken;

        private IEnumerable<FuturesValues> _futuresValues;
        private IEnumerable<OptionsContract> _optionsContracts;

        private readonly string _serviceName;
        protected Exception _lastException = null;

        public TradingServiceBase(
            string serviceName,
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
        {
            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _tokenService = tokenService;
            _systemOptions = systemOptions?.Value ?? throw new ArgumentNullException(nameof(systemOptions));
            _tradeStationApiOptions = tradeStationApiOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tradeCoordinatorOptions = tradeCoordinatorOptions?.Value ?? throw new ArgumentNullException(nameof(_tradeCoordinatorOptions));
            _connectionStrings = connectionStrings?.Value ?? throw new ArgumentNullException(nameof(connectionStrings));
            _logger = loggerFactory?.CreateLogger<TradingServiceBase>() ?? throw new ArgumentNullException(nameof(loggerFactory));
            _cancellationToken = cancellationToken;

            _tradeCoordinatorRepository = new TradeCoordinatorRepository(_connectionStrings.TradeStationDatabase,
                _tradeStationApiOptions, loggerFactory.CreateLogger<TradeCoordinatorRepository>());

            _localTradingRepository = new LocalTradingRepository(_connectionStrings.TradeStationDatabase,
                _tradeStationApiOptions, loggerFactory.CreateLogger<LocalTradingRepository>());

            _serviceName = serviceName;
        }

        protected async Task<string> GetAuthTokenAsync()
        {
            const int maxRetries = 3;
            ITokenData tokenData = null;

            for (var retries = 1; retries <= maxRetries; retries++)
            {
                try
                {
                    // try to get auth token
                    tokenData = await _tokenService.GetAuthTokenAsync();

                    // rare but if token didn't get refreshed by token service than attempt refresh here (make sure token has at least a minute left on it)
                    if (tokenData != null && DateTime.UtcNow >= tokenData.TokenExpiration.UtcDateTime.Subtract(TimeSpan.FromMinutes(1)))
                    {
                        _logger.LogWarning($"[{_serviceName}] Auth token expired. Refreshing...");
                        tokenData = await _tokenService.RefreshTokenAsync(tokenData.RefreshToken);
                    }

                    break;
                }
                catch (SqlException se)
                {
                    string retrying = string.Empty;
                    if (retries < maxRetries)
                    {
                        retrying = ". Retrying...";
                        await Task.Delay(5000);
                    }
                    _logger.LogError($"[{_serviceName}] TokenService.GetAuthTokenAsync error: {se.Message}{retrying}");
                }
            }

            return tokenData?.AuthToken;
        }

        protected async Task<bool> SendOrderAsync(AccountResponse account, OrderRequest order,
            TradeCoordinatorItem tradeCoordinatorItem, QuoteResponse quote, string authToken,
            CancellationToken cancellationToken, bool autoRetry = false)
        {
            if (order is null)
            {
                throw new ArgumentNullException(nameof(order));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            var bracketOrderText = string.Empty;
            var bracketOrders = order.OSOs?.FirstOrDefault()?.Orders;
            if (bracketOrders != null && bracketOrders.Any())
            {
                bracketOrderText = "(with ";                            
                for (var idx = 0; idx < bracketOrders.Count(); idx++)
                {
                    var bracketOrder = bracketOrders[idx];                    
                    bracketOrderText += bracketOrder.OrderType.ToString();
                    if (idx < bracketOrders.Count() - 1)
                    {
                        bracketOrderText += " and ";
                    }
                }
                bracketOrderText += $" {bracketOrders.First().TradeAction}) ";                
            }

            var priceDisplay = string.IsNullOrEmpty(order.LimitPrice) ? (string.IsNullOrEmpty(order.StopPrice) ? quote.LastPriceDisplay : order.StopPrice) : order.LimitPrice;
            var logMessage = $"{order.OrderType} {order.TradeAction} {bracketOrderText}order for {order.Quantity} shares of {order.Symbol} @ ${priceDisplay}";

            const int maxAttempts = 3;
            var numAttempts = autoRetry ? maxAttempts : 1;
            
            for (var attempt = 1; attempt <= numAttempts; attempt++)
            {
                if (_systemOptions.SendOrdersEnabled)
                {
                    try
                    {
                        var sendOrRetry = attempt == 1 ? "Sending" : "Retrying";
                        _logger.LogInformation($"[{_serviceName}] {sendOrRetry} {logMessage}...");
                        var orderResponses = await _tradeStationApiClient.SubmitOrderAsync(account, order, authToken);

                        // check if any of the submitted orders failed
                        var failedOrders = orderResponses.Where(resp => resp.OrderStatus == OrderSuccessStatusType.Failed);
                        if (failedOrders.Any())
                        {
                            for (var failedOrderIndex = 0; failedOrderIndex < failedOrders.Count(); failedOrderIndex++)
                            {
                                var failedOrder = failedOrders.ElementAt(failedOrderIndex);
                                if (failedOrderIndex > 0)
                                {
                                    // don't repeat the same error message
                                    if (failedOrder.Message == failedOrders.First().Message ||
                                        failedOrder.Message.Contains("duplicate order"))
                                    {
                                        continue;
                                    }
                                }

                                _logger.LogWarning($"[{_serviceName}] {order.OrderType} {order.TradeAction} {bracketOrderText}" +
                                    $"order for {order.Quantity} shares of {order.Symbol} failed: {failedOrder.Message}");

                                var failureResponse = CheckFailureResponse(failedOrder);
                                if (failureResponse.HasValue)
                                {
                                    return failureResponse.Value;
                                }
                            }

                            if (tradeCoordinatorItem != null)
                            {
                                await IncrementFailedAttemptAsync(tradeCoordinatorItem, failedOrders.First().Message, cancellationToken);
                            }
                        }
                        else
                        {
                            _logger.LogInformation($"[{_serviceName}] {logMessage} accepted");
                            return true;
                        }
                    }
                    catch (SocketException se)
                    {
                        // auto retry for socket exception
                        _lastException = se;
                        numAttempts = maxAttempts;
                        if (attempt < numAttempts)
                        {
                            _logger.LogError($"[{_serviceName}] Socket exception while sending {order.Symbol} order. Retrying...");
                        }
                        else
                        {
                            throw;
                        }
                    }
                    catch (TimeoutException tex)
                    {
                        // auto retry for timeout exception
                        _lastException = tex;
                        numAttempts = maxAttempts;
                        if (attempt < numAttempts)
                        {
                            var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                            _logger.LogError($"[{_serviceName}] {message} while sending {order.Symbol} order. Retrying...");
                        }
                        else
                        {
                            throw;
                        }
                    }
                    catch (TaskCanceledException tce)
                    {
                        // auto retry for task canceled exception
                        _lastException = tce;
                        numAttempts = maxAttempts;
                        if (attempt < numAttempts)                        
                        {
                            var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                            _logger.LogError($"[{_serviceName}] {message} while sending {order.Symbol} order. Retrying...");
                        }
                        else
                        {
                            throw;
                        }
                    }
                }
                else
                {
                    _logger.LogInformation($"[{_serviceName}] [TRADES DISABLED] Sending {logMessage}");
                    return true;
                }

                if (attempt < numAttempts)
                {
                    await Task.Delay(attempt * 500);
                }
            }
            return false;
        }

        protected async Task<bool> SendOrderAsync(AccountResponse account, GroupOrderRequest groupOrder,
            TradeCoordinatorItem tradeCoordinatorItem, QuoteResponse quote, string authToken,
            CancellationToken cancellationToken, bool autoRetry = false)
        {
            if (groupOrder is null)
            {
                throw new ArgumentNullException(nameof(groupOrder));
            }
            if (groupOrder.Orders is null)
            {
                throw new ArgumentNullException(nameof(groupOrder.Orders));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            var orderText = string.Empty;
            for (var idx = 0; idx < groupOrder.Orders.Count(); idx++)
            {
                var siblingOrder = groupOrder.Orders[idx];
                orderText += $"{siblingOrder.OrderType} {siblingOrder.TradeAction}";
                if (idx < groupOrder.Orders.Count() - 1)
                {
                    orderText += " and ";
                }
            }

            var firstOrder = groupOrder.Orders.First();
            var logMessage = $"{orderText} orders for {firstOrder.Quantity} shares of {firstOrder.Symbol}";

            const int maxAttempts = 3;
            var numAttempts = autoRetry ? maxAttempts : 1;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                if (_systemOptions.SendOrdersEnabled)
                {
                    try
                    {
                        var sendOrRetry = attempt == 1 ? "Sending" : "Retrying";
                        _logger.LogInformation($"[{_serviceName}] {sendOrRetry} {logMessage}...");
                        var orderResponses = await _tradeStationApiClient.SubmitGroupOrderAsync(account, groupOrder, authToken);

                        // check if any of the submitted orders failed
                        var failedOrders = orderResponses.Where(resp => resp.OrderStatus == OrderSuccessStatusType.Failed);
                        if (failedOrders.Any())
                        {
                            for (var failedOrderIndex = 0; failedOrderIndex < failedOrders.Count(); failedOrderIndex++)
                            {
                                var failedOrder = failedOrders.ElementAt(failedOrderIndex);
                                if (failedOrderIndex > 0)
                                {
                                    // don't repeat the same error message
                                    if (failedOrder.Message == failedOrders.First().Message ||
                                        failedOrder.Message.Contains("duplicate order"))
                                    {
                                        continue;
                                    }
                                }

                                _logger.LogWarning($"[{_serviceName}] {logMessage} failed: {failedOrder.Message}");

                                var failureResponse = CheckFailureResponse(failedOrder);
                                if (failureResponse.HasValue)
                                {
                                    return failureResponse.Value;
                                }
                            }

                            if (tradeCoordinatorItem != null)
                            {
                                await IncrementFailedAttemptAsync(tradeCoordinatorItem, failedOrders.First().Message, cancellationToken);
                            }
                        }
                        else
                        {
                            _logger.LogInformation($"[{_serviceName}] {logMessage} accepted");
                            return true;
                        }
                    }
                    catch (SocketException se)
                    {
                        // auto retry for socket exception
                        _lastException = se;
                        numAttempts = maxAttempts;
                        if (attempt < numAttempts)
                        {
                            _logger.LogError($"[{_serviceName}] Socket exception while sending {firstOrder.Symbol} order. Retrying...");
                        }
                        else
                        {
                            throw;
                        }
                    }
                    catch (TimeoutException tex)
                    {
                        // auto retry for timeout exception
                        _lastException = tex;
                        numAttempts = maxAttempts;
                        if (attempt < numAttempts)
                        {
                            var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                            _logger.LogError($"[{_serviceName}] {message} while sending {firstOrder.Symbol} order. Retrying...");
                        }
                        else
                        {
                            throw;
                        }
                    }
                    catch (TaskCanceledException tce)
                    {
                        // auto retry for task canceled exception
                        _lastException = tce;
                        numAttempts = maxAttempts;
                        if (attempt < numAttempts)
                        {
                            var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                            _logger.LogError($"[{_serviceName}] {message} while sending {firstOrder.Symbol} order. Retrying...");
                        }
                        else
                        {
                            throw;
                        }
                    }
                }
                else
                {
                    _logger.LogInformation($"[{_serviceName}] [TRADES DISABLED] Sending {logMessage}");
                    return true;
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(attempt * 500);
                }
            }
            return false;
        }        

        private bool? CheckFailureResponse(OrderResponse failedOrder)
        {            
            if (failedOrder.Message.Contains(" 0.00 shares"))
            {                
                return true; // seems like a timing issue from trying to close out a position, api is saying we have 0 shares to sell/buy-to-cover, so assume success
            }
            else if (failedOrder.Message.Contains("duplicate order"))
            {
                return true; // don't know why we sometimes get a duplicate order error, but it seems like the order still goes through so i guess ignore this error
            }
            else if (failedOrder.Message.Contains("SL0170") || // SL0170 = hard to borrow (HB)
                failedOrder.Message.Contains("this exceeds your available Purchasing Power") ||
                failedOrder.Message.Contains("Trading is restricted for this Symbol")) // possible contract expiring
            {                
                return false; // these types of errors we don't want to keep retrying and/or increment failed attempts so just return false
            }
            else if (failedOrder.Message.Contains("not rounded to a valid price increment"))
            {
                throw new InvalidTickValueException(failedOrder.Message);
            }

            return null;
        }

        protected async Task CancelOpenOrdersAsync(IEnumerable<AccountOrderResponse> orders, string authToken)
        {
            if (orders != null && orders.Any())
            {
                // cancel any open orders (typically exit and stop limits)
                var openOrders = orders.Where(order =>
                    order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON);

                if (openOrders != null && openOrders.Any())
                {
                    _logger.LogInformation($"[{_serviceName}] Found {openOrders.Count()} open orders for {openOrders.First().Symbol}. Cancelling...");
                    await CancelOrdersAsync(openOrders, authToken);
                    await Task.Delay(OrderFillDelayMs);
                }
            }
        }

        protected async Task CancelOrdersAsync(IEnumerable<AccountOrderResponse> openOrders, string authToken)
        {
            if (openOrders is null)
            {
                throw new ArgumentNullException(nameof(openOrders));
            }          

            foreach (var openOrder in openOrders.Where(order => order != null))
            {
                var logMessage = $"{openOrder.Legs.First().OrderType} {openOrder.Type} order for {openOrder.Quantity} shares of {openOrder.Symbol} ({openOrder.OrderId})";

                if (_systemOptions.SendOrdersEnabled)
                {
                    var cancelResponse = await _tradeStationApiClient.CancelOrderAsync(openOrder.OrderId, authToken);
                    if (cancelResponse.OrderStatus == OrderSuccessStatusType.Failed)
                    {
                        _logger.LogWarning($"[{_serviceName}] Failed to cancel {logMessage}: {cancelResponse.Message}");
                    }
                    else
                    {
                        _logger.LogInformation($"[{_serviceName}] Canceled {logMessage}");
                    }
                }
                else
                {
                    _logger.LogInformation($"[{_serviceName}] [TRADES DISABLED] Canceled {logMessage}");
                }
            }
        }

        private async Task<bool> WaitForPositionToFillAsync(AccountResponse account, OrderRequest order, long expectedQuantity, string authToken)
        {
            if (order is null)
            {
                throw new ArgumentNullException(nameof(order));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            if (!_systemOptions.SendOrdersEnabled)
            {
                return true;
            }

            try
            {
                var exponentialBackoffDelay = 500;
                for (var retries = 0; retries < 3; retries++)
                {
                    var positions = (await _tradeStationApiClient.GetAccountPositionsAsync(account, authToken, order.Symbol))
                        .Where(pos => pos.AssetType == AssetType.EQ || pos.AssetType == AssetType.FU);

                    if (positions != null && positions.Any())
                    {
                        var position = positions.First();
                        var positionType = order.TradeAction == TradeActionType.BUY ? PositionType.Long : PositionType.Short;
                        if (position.LongShort == positionType && Math.Abs(position.Quantity) == expectedQuantity)
                        {
                            return true;
                        }
                    }

                    await Task.Delay(exponentialBackoffDelay);
                    exponentialBackoffDelay *= 2;
                }
            }
            catch (TradeStationApiException tae) when (tae.StatusCode == HttpStatusCode.Forbidden)
            {
                // got the quota exceeded error from the api - assume the original order went through and return a success
                _lastException = tae;
                _logger.LogWarning($"[{_serviceName}] Error waiting for {order.Symbol} " +
                    $"{order.TradeAction} position of {order.Quantity} shares to fill: {tae.Message}");
                return true;
            }

            _logger.LogWarning($"[{_serviceName}] Timed out waiting for {order.Symbol} " +
                $"{order.TradeAction} position of {order.Quantity} shares to fill.");
            return false;
        }

        private async Task<bool> WaitForPositionToCloseAsync(AccountResponse account, string symbol, string authToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            if (!_systemOptions.SendOrdersEnabled)
            {
                return true;
            }

            try
            {
                var exponentialBackoffDelay = 500;
                for (var retries = 0; retries < 3; retries++)
                {
                    var positions = (await _tradeStationApiClient.GetAccountPositionsAsync(account, authToken, symbol))
                        .Where(pos => pos.AssetType == AssetType.EQ || pos.AssetType == AssetType.FU);

                    if (positions is null || !positions.Any())
                    {
                        return true;
                    }

                    await Task.Delay(exponentialBackoffDelay);
                    exponentialBackoffDelay *= 2;
                }
            }
            catch (TradeStationApiException tae) when (tae.StatusCode == HttpStatusCode.Forbidden)
            {
                // got the quota exceeded error from the api - assume the original order went through and return a success
                _lastException = tae;
                _logger.LogWarning($"[{_serviceName}] Error waiting for {symbol} position to close: {tae.Message}");
                return true;
            }

            _logger.LogWarning($"[{_serviceName}] Timed out waiting for {symbol} position to close.");
            return false;
        }

        protected async Task LoadFuturesValuesAsync()
        {
            _futuresValues = await _tradeCoordinatorRepository.GetFuturesValuesAsync();
        }

        protected FuturesValues GetFuturesValue(string symbol)
        {
            if (_futuresValues is null)
            {
                throw new ApplicationException("Futures values data not loaded");
            }

            var symbolRoot = symbol.Substring(0, symbol.Length - 3);
            var futuresValue = _futuresValues.SingleOrDefault(future => future.SymbolRoot.Equals(symbolRoot, StringComparison.InvariantCultureIgnoreCase));
            if (futuresValue is null)
            {
                throw new ApplicationException($"No futures values found for {symbolRoot}");
            }
            return futuresValue;
        }

        protected async Task LoadOptionsContractsAsync()
        {
            _optionsContracts = await _tradeCoordinatorRepository.GetOptionsContractsAsync();
        }

        protected OptionsContract GetOptionsContract(string symbolRoot, OptionType optionType)
        {
            if (_optionsContracts is null)
            {
                throw new ApplicationException("Options contract data not loaded");
            }

            return _optionsContracts.SingleOrDefault(option =>
                option.SymbolRoot.Equals(symbolRoot, StringComparison.InvariantCultureIgnoreCase) && 
                option.OptionType == optionType && option.Enabled);
        }

        protected async Task<double> CalculateOptionsDeltaAsync(OptionType optionType, CompoundQuote quote)
        {
            var closingPrices = await _tradeCoordinatorRepository.GetClosingPriceHistoryAsync(quote.UnderlyingSymbol);
            if (!closingPrices.Any())
            {
                throw new ApplicationException($"No barchart data found for {quote.UnderlyingSymbol} while trying to calculate options delta");
            }

            var volatility = OptionsMath.CalculateVolatility(closingPrices) / 100;
            var daysToExpire = quote.Active.ExpirationDate.Value.Subtract(DateTime.Today).Days;
            var yearFractionToExpire = daysToExpire / 365.25;
            var delta = OptionsMath.CalculateDelta(optionType, quote.Underlying.Last, quote.Active.StrikePrice, yearFractionToExpire, volatility);

            _logger.LogInformation($"[{_serviceName}] Delta calculated for {quote.Symbol} contract: {delta}, current price: {quote.Underlying.LastPriceDisplay}, " +
                $"strike price: {quote.Active.StrikePriceDisplay}, volatility: {volatility}, expiration: {quote.Active.ExpirationDate.Value.Date.ToShortDateString()}");
            return delta;
        }

        protected TradeDetailItem RecalculateOptionsExitLimitPrices(TradeDetailItem tradeDetailItem, 
            TradeActionType tradeAction, CompoundQuote quote, double optionsDelta, double? limitPrice, double? tickValue = null)
        {
            if (tradeAction != TradeActionType.BUYTOOPEN && tradeAction != TradeActionType.SELLTOOPEN)
            {
                throw new ArgumentException($"Invalid TradeActionType: {tradeAction}");
            }

            //var optionType = tradeAction == TradeActionType.BUYTOOPEN ? OptionType.Call : OptionType.Put;
            //var optionsContract = GetOptionsContract(quote.UnderlyingSymbol, optionType);
            //if (optionsContract is null)
            //{
            //    throw new ApplicationException($"No {optionType} options contract found in [OptionsContracts] for {quote.UnderlyingSymbol} and {quote.Symbol}. " +
            //        $"Can't create bracket order because greek delta value is not available.");
            //}
            
            var optionTradeDetailItem = new TradeDetailItem 
            { 
                Symbol = quote.Symbol,
                Price = limitPrice.HasValue ? limitPrice.Value : Math.Round(quote.Active.Last, 2, MidpointRounding.AwayFromZero)
            };

            // convert underlying stock prices to options prices by recalculating stop and target limit prices based on greek delta value
            // first calculate new target limit price
            var targetLimitDiff = Math.Abs(tradeDetailItem.TargetLimit - tradeDetailItem.Price); // get absolute value because for shorts the numbers would be inverted
            var optionTargetLimit = optionTradeDetailItem.Price + (targetLimitDiff * Math.Abs(optionsDelta));
            optionTradeDetailItem.TargetLimit = tickValue.HasValue ? optionTargetLimit.RoundTicks(tickValue.Value, 2) : 
                Math.Round(optionTargetLimit, 2, MidpointRounding.AwayFromZero);

            if (optionTradeDetailItem.TargetLimit <= optionTradeDetailItem.Price)
            {
                // whoops - target limit calculation/logic error
                throw new ApplicationException($"Invalid target limit of {optionTradeDetailItem.TargetLimit.ToMoneyFormat()} " +
                    $"calculated for {quote.Symbol}, current price: {optionTradeDetailItem.Price.ToMoneyFormat()}, trade detail price: " +
                    $"{tradeDetailItem.Price.ToMoneyFormat()}, trade detail target limit: {tradeDetailItem.TargetLimit.ToMoneyFormat()}, delta: {Math.Abs(optionsDelta)}");
            }

            // calculate new stop limit price
            var stopLimitDiff = Math.Abs(tradeDetailItem.Price - tradeDetailItem.StopLimit); // get absolute value because for shorts the numbers would be inverted
            var optionStopLimit = optionTradeDetailItem.Price - (stopLimitDiff * Math.Abs(optionsDelta));
            optionTradeDetailItem.StopLimit = tickValue.HasValue ? optionStopLimit.RoundTicks(tickValue.Value, 2) : 
                Math.Max(Math.Round(optionStopLimit, 2, MidpointRounding.AwayFromZero), 0); // with the stop limit we could end up with a negative, so take zero zero is the lowest possible value

            if (optionTradeDetailItem.StopLimit >= optionTradeDetailItem.Price)
            {
                // whoops - stop limit calculation/logic error
                throw new ApplicationException($"Invalid stop limit of {optionTradeDetailItem.StopLimit.ToMoneyFormat()} " +
                    $"calculated for {quote.Symbol}, current price: {optionTradeDetailItem.Price.ToMoneyFormat()}, delta: {Math.Abs(optionsDelta)}");
            }

            return optionTradeDetailItem;
        }

        protected OrderRequest CreateBracketOrder(TradeDetailItem tradeDetailItem, AssetType assetType, 
            TradeActionType tradeAction, CompoundQuote quote, double? limitPrice, long quantity, double? optionsDelta = null, double? tickValue = null)
        {
            OrderRequest bracketOrder;
            List<OrderRequest> exitOrders;
            
            if (assetType == AssetType.OP)
            {
                if (!optionsDelta.HasValue)
                {
                    throw new ArgumentNullException(nameof(optionsDelta));
                }

                // for options orders we need to recalculate the exit orders to be options prices, not stock prices
                tradeDetailItem = RecalculateOptionsExitLimitPrices(tradeDetailItem, tradeAction, quote, optionsDelta.Value, limitPrice, tickValue);
                                
                tradeAction = TradeActionType.BUYTOOPEN; // hardcode this to BUYTOOPEN because with options we're always going long, whether it's calls or puts
                bracketOrder = CreateSingleOrder(quote.Symbol, assetType, tradeAction, limitPrice, new OrderDuration(DateTime.Today.AddDays(2)), quantity);
                exitOrders = CreateExitOrders(tradeDetailItem, assetType, tradeAction, quantity);

                string logMessage;
                if (limitPrice.HasValue)
                {
                    logMessage = $"[{_serviceName}] Created {bracketOrder.OrderType} {tradeAction} bracket order for {quantity} contracts of {quote.Symbol} @ {limitPrice.Value.ToMoneyFormat()}, " +
                        $"stop limit = {tradeDetailItem.StopLimit.ToMoneyFormat()}, target limit = {tradeDetailItem.TargetLimit.ToMoneyFormat()}";
                }
                else
                {
                    logMessage = $"[{_serviceName}] Created {bracketOrder.OrderType} {tradeAction} bracket order for {quantity} contracts of {quote.Symbol}, " +
                        $"current price = { quote.Active.Last.ToMoneyFormat() }, stop limit = {tradeDetailItem.StopLimit.ToMoneyFormat()}, target limit = {tradeDetailItem.TargetLimit.ToMoneyFormat()}";
                }
                _logger.LogInformation(logMessage);
            }
            else
            {
                bracketOrder = CreateSingleOrder(tradeDetailItem.Symbol, assetType, tradeAction, limitPrice, new OrderDuration(DurationType.GTC), quantity);
#if USE_TRAILING_STOPS
                exitOrders = CreateTrailingStopAndExitOrders(tradeDetailItem, quote, assetType, tradeAction, quantity);
#else
                exitOrders = CreateExitOrders(tradeDetailItem, assetType, tradeAction, quantity);
#endif
            }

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

        protected GroupOrderRequest CreateExitBracketOrder(TradeDetailItem tradeDetailItem,
            AssetType assetType, TradeActionType tradeAction, QuoteResponse quote, long quantity)
        {
#if USE_TRAILING_STOPS
            var exitOrders = CreateTrailingStopAndExitOrders(tradeDetailItem, quote, assetType, tradeAction, quantity);
#else
            var exitOrders = CreateExitOrders(tradeDetailItem, assetType, tradeAction, quantity);
#endif
            return new GroupOrderRequest
            {
                Type = OSOType.BRK,
                Orders = exitOrders
            };
        }

        protected OrderRequest CreateOptionsExitOrder(TradeDetailItem tradeDetailItem,
            string contractSymbol, TradeActionType tradeAction, long quantity)
        {
            if (tradeDetailItem is null)
            {
                throw new ArgumentNullException(nameof(tradeDetailItem));
            }

            // determine what the exit and stop order types will be
            var limitOrderTradeAction = (tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE);

            return new OrderRequest
            {
                AssetType = AssetType.OP,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = contractSymbol,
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
                            Price = tradeDetailItem.StopLimit.ToString(),
                            RuleType = RuleType.PRICE,
                            Symbol = tradeDetailItem.Symbol,
                            TriggerKey = TriggerKeyType.STT
                        },
                        new MarketActivationRule
                        {
                            // target limit activation rule
                            LogicOperator = LogicOperatorType.Or,
                            Predicate = (limitOrderTradeAction == TradeActionType.SELLTOCLOSE ? PredicateType.Gte : PredicateType.Lte),
                            Price = tradeDetailItem.TargetLimit.ToString(),
                            RuleType = RuleType.PRICE,
                            Symbol = tradeDetailItem.Symbol,
                            TriggerKey = TriggerKeyType.STT
                        }
                    }
                }
            };
        }

        protected OrderRequest CreateSingleOrder(
            string symbol, AssetType assetType, TradeActionType tradeAction, double? limitPrice, OrderDuration orderDuration, long quantity)
        {
            return new OrderRequest
            {
                AssetType = assetType,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                OrderType = limitPrice.HasValue ? OrderType.Limit : OrderType.Market,
                LimitPrice = limitPrice.HasValue ? limitPrice.Value.ToString() : null,
                Quantity = Math.Abs(quantity).ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction
            };
        }

        private static OrderRequest CreateOptionsLimitOrder(
            string symbol, string underlyingSymbol, TradeActionType tradeAction, double limitPrice, long quantity)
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
                            Symbol = underlyingSymbol,
                            TriggerKey = TriggerKeyType.STT
                        }
                    }
                }
            };

            return limitOrder;
        }

        protected List<OrderRequest> CreateExitOrders(TradeDetailItem tradeDetailItem, 
            AssetType assetType, TradeActionType tradeAction, long quantity)
        {
            if (tradeDetailItem is null)
            {
                throw new ArgumentNullException(nameof(tradeDetailItem));
            }

            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;
            switch (assetType)
            {
                case AssetType.EQ:
                    limitOrderTradeAction = (tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUYTOCOVER);
                    break;
                case AssetType.FU:
                    limitOrderTradeAction = (tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUY);
                    break;
                case AssetType.OP:
                    limitOrderTradeAction = (tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE);
                    break;
                default:
                    throw new ArgumentException($"Unsupported AssetType: {assetType}");
            }

            var exitOrders = new List<OrderRequest>();

            if (tradeDetailItem.StopLimit > 0)
            {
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
                exitOrders.Add(stopLimitOrder);
            }

            if (tradeDetailItem.TargetLimit > 0)
            {
                var exitLimitOrder = new OrderRequest
                {
                    AssetType = assetType,
                    Duration = DurationType.GTC,
                    LimitPrice = tradeDetailItem.TargetLimit.ToString(),
                    OrderType = OrderType.Limit,
                    Quantity = quantity.ToString(),
                    Route = RouteType.Intelligent,
                    Symbol = tradeDetailItem.Symbol,
                    TradeAction = limitOrderTradeAction,
                };
                exitOrders.Add(exitLimitOrder);
            }

            return exitOrders;
        }

        protected List<OrderRequest> CreateTrailingStopAndExitOrders(TradeDetailItem tradeDetailItem,
            AssetType assetType, TradeActionType tradeAction, double currentPrice, long quantity)
        {
            if (tradeDetailItem is null)
            {
                throw new ArgumentNullException(nameof(tradeDetailItem));
            }

            // determine what the exit and stop order types will be
            TradeActionType exitOrderTradeAction;
            switch (assetType)
            {
                case AssetType.EQ:
                    exitOrderTradeAction = (tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUYTOCOVER);
                    break;
                case AssetType.FU:
                    exitOrderTradeAction = (tradeAction == TradeActionType.BUY ? TradeActionType.SELL : TradeActionType.BUY);
                    break;
                case AssetType.OP:
                    exitOrderTradeAction = (tradeAction == TradeActionType.BUYTOOPEN ? TradeActionType.SELLTOCLOSE : TradeActionType.BUYTOCLOSE);
                    break;
                default:
                    throw new ArgumentException($"Unsupported AssetType: {assetType}");
            }

            var exitLimitOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                LimitPrice = tradeDetailItem.TargetLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = tradeDetailItem.Symbol,
                TradeAction = exitOrderTradeAction,
            };

            var trailingStopAmount = Math.Round(Math.Abs(currentPrice - tradeDetailItem.StopLimit), 2, MidpointRounding.AwayFromZero);
            var trailingStopOrder = new OrderRequest
            {
                AssetType = assetType,
                Duration = DurationType.GTC,
                OrderType = OrderType.StopMarket,
                Quantity = quantity.ToString(),
                Route = RouteType.Intelligent,
                Symbol = tradeDetailItem.Symbol,
                TradeAction = exitOrderTradeAction,
                AdvancedOptions = new AdvancedOptions
                {
                    TrailingStop = new TrailingStop { Amount = trailingStopAmount }
                }
            };

            return new List<OrderRequest> { exitLimitOrder, trailingStopOrder };
        }
                
        protected async Task IncrementFailedAttemptAsync(TradeCoordinatorItem tradeCoordinatorItem, string message, CancellationToken cancellationToken)
        {
            tradeCoordinatorItem.FailedAttempts++;
            tradeCoordinatorItem.LastErrorMessage = message;
            if (string.IsNullOrEmpty(tradeCoordinatorItem.UserId))
            {
                tradeCoordinatorItem.UserId = _tradeStationApiOptions.AccountId;
            }
            await _tradeCoordinatorRepository.AddOrUpdateFailedAttemptsAsync(tradeCoordinatorItem, cancellationToken);
        }
        
        protected void SendFailureAlert(string message)
        {
            if (_lastException != null)
            {
                message += Environment.NewLine + $"Last error: {_lastException}";
            }

            SendElevatedAlert("Failed", message);
        }

        protected void SendElevatedAlert(string subject, string message)
        {
            _logger.LogCritical($"[{_serviceName}] {subject}: {message}");
            var sim = _tradeStationApiOptions.IsSimAccount ? " Sim" : string.Empty;
            subject = $"{_serviceName} ({_tradeStationApiOptions.AccountId}{sim}) {subject}";

            SendEmail(_systemOptions.AlertEmailAddress, subject, message);
            if (!_tradeStationApiOptions.IsSimAccount)
            {
                // only text for live account
               // SendEmail("REDACTED@example.com", subject, message);
            }
        }

        protected void SendEmailAlert(string subject, string message)
        {
            _logger.LogWarning($"[{_serviceName}] {subject}: {message}");

            var sim = _tradeStationApiOptions.IsSimAccount ? " Sim" : string.Empty;
            subject = $"{_serviceName} ({_tradeStationApiOptions.AccountId}{sim}) {subject}";

            if (!string.IsNullOrEmpty(_systemOptions.AlertEmailAddress))
            {                
                SendEmail(_systemOptions.AlertEmailAddress, subject, message);
            }
            else
            {
                _logger.LogWarning($"[{_serviceName}] Can't send alert email for \"{subject}\", no email address specified.");
            }
        }               

        protected void SendEmail(string to, string subject, string message)
        {
            try
            {
                var smtpClient = new SmtpClient()
                {
                    Host = "smtp.sendgrid.net",
                    Port = 587,
                    EnableSsl = true,
                    Credentials = new NetworkCredential("apikey", _systemOptions.SendGridApiKey)
                };

                smtpClient.Send("REDACTED@example.com", to, subject, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[{_serviceName}] Failed to send alert message: {ex.Message}");
            }
        }

        public static bool IsWithinAnyStartWindow(List<TimeSpan> startTimes)
        {
            foreach (var startTime in startTimes)
            {
                if (IsWithinStartWindow(startTime))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsWithinStartWindow(TimeSpan startTime)
        {
            var nowEST = DateTime.Now.ToEasternStandardTime();
            var holiday = nowEST.HolidayInfo();

            if (holiday.Date.HasValue)
            {                
                if (holiday.Time.HasValue)
                {
                    // if it's a partial holiday automatically adjust the service start time to match the holiday hours
                    const int MarketClosingHour = 16;
                    var hourDiff = MarketClosingHour - holiday.Time.Value.Hours;
                    startTime = new TimeSpan(startTime.Hours - hourDiff, startTime.Minutes, startTime.Seconds);
                }
                else
                {
                    return false;
                }
            }

            return (nowEST.DayOfWeek > DayOfWeek.Sunday && nowEST.DayOfWeek < DayOfWeek.Saturday) &&
                (nowEST.TimeOfDay.Hours == startTime.Hours && nowEST.TimeOfDay.Minutes == startTime.Minutes &&
                 nowEST.TimeOfDay.Seconds >= startTime.Seconds);
        }        
    }
}
