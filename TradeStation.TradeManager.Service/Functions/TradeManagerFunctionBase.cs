using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using TradeStation.Logging;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Models;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.Repositories;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.TradeManager.Service.Functions
{
    public class TradeManagerFunctionBase
    {
        protected static readonly Guid _TradeManagerKey = new Guid("REDACTED");

        protected readonly ITradeStationApiClient _tradeStationApiClient;
        protected readonly IEarningsCalendarClient _earningsCalendarClient;
        protected readonly ITokenService _tokenService;
        protected readonly TradeManagerOptions _tradeManagerOptions;
        protected readonly TradeStationApiClientOptions _tradeStationApiOptions;
        protected readonly AppInsightsOptions _appInsightsOptions;        
        protected readonly ConnectionStrings _connectionStrings;
        protected readonly ChartZoneRepository _chartZoneRepository;       
        protected readonly ILogger _logger;        

        protected IEnumerable<EarningsCalendar> _upcomingEarnings;

        public TradeManagerFunctionBase(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenStore tokenStore,
            IOptions<TradeManagerOptions> tradeManagerOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<AppInsightsOptions> appInsightsOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            Type functionAppType)
        {
            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _earningsCalendarClient = earningsCalendarClient ?? throw new ArgumentNullException(nameof(earningsCalendarClient));
            _tradeManagerOptions = tradeManagerOptions?.Value ?? throw new ArgumentNullException(nameof(tradeManagerOptions));
            _tradeStationApiOptions = tradeStationApiOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _appInsightsOptions = appInsightsOptions?.Value ?? throw new ArgumentNullException(nameof(appInsightsOptions));
            _connectionStrings = connectionStrings?.Value ?? throw new ArgumentNullException(nameof(connectionStrings));

            var properties = new Dictionary<string, string>()
            {
                { "ClientId", _tradeStationApiOptions.AccountId },
                { "FunctionApp", _tradeStationApiOptions.IsSimAccount ? $"{functionAppType.Name}-Sim" : functionAppType.Name }
            };

            var appInsightsLoggerFactory = new AppInsightsLoggerFactory(_appInsightsOptions.InstrumentationKey,
               loggerFactory, properties);

            _tokenService = new TokenService(tradeStationApiClient, tradeStationApiOptions, tokenStore, appInsightsLoggerFactory);

            _chartZoneRepository = new ChartZoneRepository(_connectionStrings.TradeStationDatabase,
                _tradeStationApiOptions, appInsightsLoggerFactory.CreateLogger<ChartZoneRepository>());

            _logger = appInsightsLoggerFactory.CreateLogger(functionAppType);
        }

        protected async Task<string> GetAuthTokenAsync()
        {
            string authToken = null;
            const int maxRetries = 3;

            for (var retries = 1; retries <= maxRetries; retries++)
            {
                try
                {
                    authToken = (await _tokenService.GetAuthTokenAsync()).AuthToken;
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
                    _logger.LogError($"TokenService.GetAuthTokenAsync error: {se.Message}{retrying}");
                }
            }

            return authToken;
        }

        protected async Task<(bool Success, string Message)> SendOrderAsync(AccountResponse account, OrderRequest order, QuoteResponse quote, ChartZone chartZone, string authToken)
        {
            if (order is null)
            {
                throw new ArgumentNullException(nameof(order));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            if (order.AdvancedOptions is null)
            {
                order.AdvancedOptions = new AdvancedOptions();
            }
            if (!order.AdvancedOptions.ShowOnlyQuantity.HasValue)
            {
                order.AdvancedOptions.ShowOnlyQuantity = _tradeManagerOptions.ShowOnlyQuantity;
            }

            string logMessage, responseMessage;
            var priceDisplay = string.IsNullOrEmpty(order.LimitPrice) ? (string.IsNullOrEmpty(order.StopPrice) ? quote.LastPriceDisplay : order.StopPrice) : order.LimitPrice;
            if (order.AdvancedOptions?.TrailingStop != null)
            {
                logMessage = $"trailing stop {order.OrderType} {order.TradeAction} order for {order.Quantity} shares of {order.Symbol}";
            }
            else
            {
                logMessage = $"{order.OrderType} {order.TradeAction} order for {order.Quantity} shares of {order.Symbol} @ ${priceDisplay}";
            }

            if (_tradeManagerOptions.TradeOrdersEnabled)
            {
                _logger.LogInformation($"Sending {logMessage}...");
                var orderResponses = await _tradeStationApiClient.SubmitOrderAsync(account, order, authToken);

                // check if any of the submitted orders failed
                if (orderResponses.Any(resp => resp.OrderStatus == OrderSuccessStatusType.Failed))
                {
                    var failedOrder = orderResponses.First(resp => resp.OrderStatus == OrderSuccessStatusType.Failed);
                    responseMessage = $"{order.OrderType} {order.TradeAction} order for {order.Quantity} shares of {order.Symbol} failed: {failedOrder.Message}";
                    _logger.LogWarning(responseMessage);

                    if (failedOrder.Message.Contains("SL0170")) // security is hard to borrow, mark as inactive
                    {
                        chartZone.Active = false;
                        await _chartZoneRepository.UpdateActiveStatusAsync(chartZone);
                    }
                    return (false, responseMessage);
                }

                responseMessage = $"{logMessage} accepted";
                _logger.LogInformation(responseMessage);
            }
            else
            {
                responseMessage = $"[TRADES DISABLED] Sending {logMessage}";
                _logger.LogInformation(responseMessage);
            }
            return (true, responseMessage);
        }

        protected async Task<(bool Success, string Message)> SendOrderAsync(AccountResponse account, GroupOrderRequest groupOrder, QuoteResponse quote, ChartZone chartZone, string authToken)
        {
            if (groupOrder is null)
            {
                throw new ArgumentNullException(nameof(groupOrder));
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

            string responseMessage;
            var firstOrder = groupOrder.Orders.First();
            var logMessage = $"{orderText} orders for {firstOrder.Quantity} shares of {firstOrder.Symbol}";

            if (_tradeManagerOptions.TradeOrdersEnabled)
            {                
                _logger.LogInformation($"Sending {logMessage}...");
                var orderResponses = await _tradeStationApiClient.SubmitGroupOrderAsync(account, groupOrder, authToken);

                // check if any of the submitted orders failed
                if (orderResponses.Any(resp => resp.OrderStatus == OrderSuccessStatusType.Failed))
                {
                    var failedOrder = orderResponses.First(resp => resp.OrderStatus == OrderSuccessStatusType.Failed);
                    responseMessage = $"{logMessage} failed: {failedOrder.Message}";
                    _logger.LogWarning(responseMessage);

                    if (failedOrder.Message.Contains("SL0170")) // security is hard to borrow, mark as inactive
                    {
                        chartZone.Active = false;
                        await _chartZoneRepository.UpdateActiveStatusAsync(chartZone);
                    }
                    return (false, responseMessage);
                }

                responseMessage = $"{logMessage} accepted";
                _logger.LogInformation(responseMessage);
            }
            else
            {
                responseMessage = $"[TRADES DISABLED] Sending {logMessage}";
                _logger.LogInformation(responseMessage);
            }
            return (true, responseMessage);
        }

        protected async Task CancelOpenOrdersAsync(IEnumerable<AccountOrderResponse> openOrders, string authToken)
        {
            if (openOrders is null)
            {
                throw new ArgumentNullException(nameof(openOrders));
            }

            foreach (var openOrder in openOrders)
            {
                var logMessage = $"{openOrder.Legs.First().OrderType} {openOrder.Type} order for {openOrder.Quantity} shares of {openOrder.Symbol} ({openOrder.OrderId})";

                if (_tradeManagerOptions.TradeOrdersEnabled)
                {
                    var cancelResponse = await _tradeStationApiClient.CancelOrderAsync(openOrder.OrderId, authToken);
                    if (cancelResponse.OrderStatus == OrderSuccessStatusType.Failed)
                    {
                        _logger.LogWarning($"Failed to cancel {logMessage}: {cancelResponse.Message}");
                    }
                    else
                    {
                        _logger.LogInformation($"Cancelled {logMessage}");
                    }
                }
                else
                {
                    _logger.LogInformation($"[TRADES DISABLED] Cancelled {logMessage}");
                }
            }
        }          
        
        protected async Task UpdateOrderSentStatusAsync(ChartZone chartZone, TradeActionType tradeAction)
        {
            if (chartZone.OrderSent == TradeType.None)
            {
                chartZone.OrderSent = tradeAction == TradeActionType.BUY ? TradeType.Long : TradeType.Short;
            }
            else
            {
                chartZone.OrderSent = TradeType.Both;
                _logger.LogInformation($"{chartZone.Symbol} traded in both directions.");
            }

            await _chartZoneRepository.AddOrUpdateOrderSentAsync(chartZone);
            await _chartZoneRepository.UpdateLastFilledDateAsync(chartZone, DateTime.UtcNow);
        }

        protected async Task<int> CalculateMaxOrderQuantityAsync(AccountResponse account, double price, string authToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            // get account balance and determine quantity based on budget using % of full margin
            var accountBalance = await _tradeStationApiClient.GetAccountBalanceAsync(account, authToken);

            var buyingPower = Math.Min(_tradeManagerOptions.MaxBuyingPowerDollars, accountBalance.RealTimeAccountBalance);
            var quantity = Convert.ToInt32(Math.Round((buyingPower * _tradeManagerOptions.PercentOfMaxBuyingPower) / price, MidpointRounding.ToZero));
            return quantity;
        }

        protected async Task<IEnumerable<ChartZone>> GetChartZonesAsync()
        {
            var chartZones = new List<ChartZone>();
            var chartZonesAsyncEnumerable = _chartZoneRepository.GetActiveChartZonesAsync(_tradeStationApiOptions.AccountId);

            await foreach (var chartZone in chartZonesAsyncEnumerable)
            {
                chartZones.Add(chartZone);
            }
            return chartZones.OrderBy(cz => cz.Symbol);
        }

        protected void ValidateChartZone(ChartZone chartZone)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }

            // validate chart zone
            if (chartZone.BuyZoneProximal <= chartZone.BuyZoneDistal || chartZone.BuyZoneProximal >= chartZone.SellZoneProximal)
            {
                throw new ArgumentException($"Invalid buy zone for {chartZone.Symbol}");
            }
            else if (chartZone.SellZoneProximal >= chartZone.SellZoneDistal || chartZone.SellZoneProximal <= chartZone.BuyZoneProximal)
            {
                throw new ArgumentException($"Invalid sell zone for {chartZone.Symbol}");
            }
        }

        protected async Task<ChartParameters> CalculateChartParametersAsync(ChartZone chartZone, string authToken)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }

            ValidateChartZone(chartZone);
            var chartParams = new ChartParameters() { Symbol = chartZone.Symbol };

            // calculate risk/reward parameters
            chartParams.AverageTrueRange = await CalculateAverageTrueRangeAsync(chartZone.Symbol, authToken);
            var pctOfAvgTrueRange = chartParams.AverageTrueRange * _tradeManagerOptions.StopMarketPercentATR;
            var pctBelowExitLimit = chartParams.AverageTrueRange * 0.1;

            var reward = chartZone.SellZoneProximal - chartZone.BuyZoneProximal;

            if (reward > 0)
            {
                chartParams.LongStopLimit = Math.Round(chartZone.BuyZoneDistal - pctOfAvgTrueRange, 2, MidpointRounding.AwayFromZero);
                var risk = chartZone.BuyZoneProximal - chartParams.LongStopLimit;

                if (risk > 0)
                {
                    chartParams.LongRewardRiskRatio = Math.Round(reward / risk, 1, MidpointRounding.AwayFromZero);
                    chartParams.LongExitLimit = Math.Round(chartZone.SellZoneProximal - pctBelowExitLimit, 2, MidpointRounding.AwayFromZero);
                    chartParams.LongMaxRiskQuantity = Convert.ToInt32(Math.Round(_tradeManagerOptions.RiskToleranceDollars / risk, MidpointRounding.ToZero));
                }

                chartParams.ShortStopLimit = Math.Round(chartZone.SellZoneDistal + pctOfAvgTrueRange, 2, MidpointRounding.AwayFromZero);
                risk = chartParams.ShortStopLimit - chartZone.SellZoneProximal;

                if (risk > 0)
                {
                    chartParams.ShortRewardRiskRatio = Math.Round(reward / risk, 1, MidpointRounding.AwayFromZero);
                    chartParams.ShortExitLimit = Math.Round(chartZone.BuyZoneProximal + pctBelowExitLimit, 2, MidpointRounding.AwayFromZero);
                    chartParams.ShortMaxRiskQuantity = Convert.ToInt32(Math.Round(_tradeManagerOptions.RiskToleranceDollars / risk, MidpointRounding.ToZero));
                }
            }

            return chartParams;
        }

        protected async Task<double> CalculateAverageTrueRangeAsync(string symbol, string authToken)
        {
            const int maxAttempts = 3;
            var attempts = 1;
            var error = false;
            var barCharts = new List<BarChartResponse>();

            do
            {
                try
                {
                    var barChartStreamResult = _tradeStationApiClient.StreamBarChartsFromBarsBackAsync(
                        symbol, DateTimeOffset.Now, 14, TimeUnit.Daily, 1, authToken);

                    await foreach (var barChart in barChartStreamResult)
                    {
                        barCharts.Add(barChart);
                    }

                    var atr = barCharts.Select(barChart => 
                        Math.Max(barChart.Close, barChart.High) - Math.Min(barChart.Close, barChart.Low)).Average();

                    return Math.Round(atr, 2, MidpointRounding.AwayFromZero);
                }
                catch (TradeStationApiException tae)
                {
                    _logger.LogWarning($"{tae.Message}.");
                    error = true;

                    if (++attempts <= maxAttempts)
                    {
                        barCharts.Clear();
                    }
                    else
                    {
                        throw;
                    }
                }
            } while (error && attempts <= maxAttempts);

            return 0;
        }       

        protected void SendAlert(string subject, string message)
        {
            if (!string.IsNullOrEmpty(_tradeManagerOptions.AlertsFromAddress) && !string.IsNullOrEmpty(_tradeManagerOptions.AlertsToAddress))
            {
                var smtpClient = new SmtpClient()
                {
                    Host = "smtp.sendgrid.net",
                    Port = 587,
                    EnableSsl = true,
                    Credentials = new NetworkCredential("apikey", _tradeManagerOptions.SendGridApiKey)
                };

                if (_tradeStationApiOptions.IsSimAccount)
                {
                    subject += " (Sim)";
                }

                _logger.LogInformation($"[Alert] {subject}: {message}");
                smtpClient.Send(_tradeManagerOptions.AlertsFromAddress, _tradeManagerOptions.AlertsToAddress, subject, message);
            }
            else
            {
                _logger.LogWarning("Alerts from/to address not configured");
            }
        }

        protected async Task<IEnumerable<EarningsCalendar>> GetEarningsCalendarAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                return await _earningsCalendarClient.GetEarningsCalendarsAsync(startDate, endDate);
            }
            catch (NullReferenceException nre)
            {
                _logger.LogError(nre, $"Unexpected response trying to get earnings calendar data from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}");
            }
            catch (TaskCanceledException tce)
            {
                _logger.LogError(tce, $"Task canceled exception trying to get earnings calendar data from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error trying to get earnings calendar data from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}: {ex.Message}");
            }

            return null;
        }

        protected OrderRequest CreateSingleOrder(
            string symbol, TradeActionType tradeAction, double? limitOrder, long quantity, OrderDuration orderDuration)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }
            if (orderDuration is null)
            {
                throw new ArgumentNullException(nameof(orderDuration));
            }

            return new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                LimitPrice = limitOrder.HasValue ? limitOrder.Value.ToString() : null,
                OrderType = limitOrder.HasValue ? OrderType.Limit : OrderType.Market,
                Quantity = Math.Abs(quantity).ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction                
            };
        }

        protected List<OrderRequest> CreateExitOrders(
            string symbol, TradeActionType tradeAction, double exitLimit, double stopLimit, long quantity, OrderDuration orderDuration)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }
            if (orderDuration is null)
            {
                throw new ArgumentNullException(nameof(orderDuration));
            }

            var exitLimitOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                LimitPrice = exitLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = Math.Abs(quantity).ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction
            };

            var stopLimitOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                OrderType = OrderType.StopMarket,
                Quantity = Math.Abs(quantity).ToString(),
                Route = RouteType.Intelligent,
                StopPrice = stopLimit.ToString(),
                Symbol = symbol,
                TradeAction = tradeAction
            };

            return new List<OrderRequest> { exitLimitOrder, stopLimitOrder };
        }

        protected List<OrderRequest> CreateTrailingStopAndExitOrder(
            string symbol, TradeActionType tradeAction, double exitLimit, double trailingStopAmount, long quantity, OrderDuration orderDuration)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }
            if (orderDuration is null)
            {
                throw new ArgumentNullException(nameof(orderDuration));
            }

            var exitLimitOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                LimitPrice = exitLimit.ToString(),
                OrderType = OrderType.Limit,
                Quantity = Math.Abs(quantity).ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction
            };

            var trailingStopOrder = new OrderRequest
            {
                AssetType = AssetType.EQ,
                Duration = orderDuration.Duration,
                GtdDate = orderDuration.GoodTillDate,
                OrderType = OrderType.StopMarket,
                Quantity = Math.Abs(quantity).ToString(),
                Route = RouteType.Intelligent,
                Symbol = symbol,
                TradeAction = tradeAction,
                AdvancedOptions = new AdvancedOptions
                {
                    TrailingStop = new TrailingStop { Amount = trailingStopAmount }
                }
            };

            return new List<OrderRequest> { exitLimitOrder, trailingStopOrder };
        }
    }
}
