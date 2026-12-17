using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.TradeManager.Service.Functions
{
    public class TradeManagerHttpFunction : TradeManagerFunctionBase
    {
        public TradeManagerHttpFunction(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenStore tokenStore,
            IOptions<TradeManagerOptions> tradeManagerOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<AppInsightsOptions> appInsightsOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, earningsCalendarClient, tokenStore, tradeManagerOptions,
                  tradeStationApiOptions, appInsightsOptions, connectionStrings, loggerFactory, typeof(TradeManagerHttpFunction))
        { }

        [FunctionName(nameof(TradeManagerHttpFunction))]
        public async Task<IActionResult> RunAsync(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = null)] HttpRequest req, ILogger log)
        {
            try
            {            
                IEnumerable<ChartZone> chartZones;                

                // validate chart zones
                if (bool.TryParse(req.Query["validate"], out bool validateCharts) && validateCharts)
                {
                    var errorMessages = new List<string>();
                    chartZones = await GetChartZonesAsync();

                    foreach(var cz in chartZones)
                    {
                        try
                        {
                            ValidateChartZone(cz);
                        }
                        catch (ArgumentException ae)
                        {
                            errorMessages.Add(ae.Message);
                        }
                    }

                    if (errorMessages.Any())
                    {
                        var sb = new StringBuilder();
                        foreach (var errorMessage in errorMessages)
                        {
                            sb.AppendLine(errorMessage);
                        }
                        return new OkObjectResult(sb.ToString());
                    }

                    return new OkObjectResult($"All {chartZones.Count()} chart zones valid.");
                }

                var base64Key = req.Query["key"].ToString();                
                if (!string.IsNullOrEmpty(base64Key))
                {
                    try
                    {
                        var key = new Guid(Convert.FromBase64String(base64Key));
                        if (key != _TradeManagerKey)
                        {
                            return new UnauthorizedResult();
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"{nameof(TradeManagerHttpFunction)} Error trying to parse api key: {base64Key}");
                        return new UnauthorizedResult();
                    }
                }

                var symbol = req.Query["symbol"].ToString().ToUpper();
                if (string.IsNullOrEmpty(symbol))
                {
                    return new BadRequestObjectResult("Missing symbol");
                }

                var tradeActionText = req.Query["action"].ToString().ToUpper();
                if (string.IsNullOrEmpty(tradeActionText))
                {
                    return new BadRequestObjectResult("Missing trade action type");
                }
                var tradeAction = EnumEx.Parse<TradeActionType>(tradeActionText, true);

                var bracketOrder = false;
                double stopLimit = 0, exitLimit = 0;
                double? limitOrder = null;

                if (double.TryParse(req.Query["limit"], out double limitPrice))
                {
                    limitOrder = limitPrice;
                }
                
                if (!double.TryParse(req.Query["exit"], out exitLimit))
                {
                    return new BadRequestObjectResult("Missing exit limit");
                }

                bracketOrder = double.TryParse(req.Query["stop"], out stopLimit);

                if (!double.TryParse(req.Query["trailingStop"], out double trailingStopAmount) && !bracketOrder)
                {
                    return new BadRequestObjectResult("Missing stop limit");
                }

                if (!long.TryParse(req.Query["qty"], out long quantity))
                {
                    return new BadRequestObjectResult("Missing quantity");
                }

                _logger.LogInformation($"{nameof(TradeManagerHttpFunction)} triggered at: {DateTime.UtcNow}. " +
                    $"Parameters: symbol = {symbol}, trade action = {tradeAction}, quantity = {quantity}, exit limit = {exitLimit}, stop limit = {stopLimit}, trailing stop amount = {trailingStopAmount}");

                var authToken = await GetAuthTokenAsync();

                chartZones = await GetChartZonesAsync();
                var chartZone = chartZones.SingleOrDefault(cz => cz.Symbol == symbol);
                if (chartZone is null)
                {
                    return new BadRequestObjectResult($"{symbol} not found in ChartZones table");
                }

                // get margin account
                var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                var marginAccount = accounts?.FirstOrDefault(acct => acct.Type == AccountType.Margin && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                if (marginAccount is null)
                {
                    return new OkObjectResult($"No margin account found for {_tradeStationApiOptions.AccountId}");
                }

                var quote = (await _tradeStationApiClient.GetQuotesAsync(new[] { symbol }, authToken)).FirstOrDefault();
                if (quote is null)
                {
                    return new OkObjectResult($"Unable to retrieve quote for {symbol}");
                }

                var chartParams = await CalculateChartParametersAsync(chartZone, authToken);

                (bool Success, string Message) orderResponse = (false, null);
                if (bracketOrder)
                {
                    if (limitOrder.HasValue)
                    {
                        orderResponse = await SendNewBracketLimitOrderAsync(
                            marginAccount, chartZone, quote, tradeAction, limitOrder.Value, stopLimit, exitLimit, quantity, authToken);
                    }
                    else
                    {
                        orderResponse = await SendNewBracketMarketOrderAsync(
                            marginAccount, chartZone, quote, tradeAction, stopLimit, exitLimit, quantity, authToken);
                    }
                }
                else
                {
                    orderResponse = await SendNewTrailingStopMarketOrderAsync(
                        marginAccount, chartZone, quote, tradeAction, trailingStopAmount, exitLimit, quantity, authToken);
                }

                return new OkObjectResult(orderResponse.Message);
            }
            catch (AuthenticationException ae)
            {
                _logger.LogError(ae, $"{nameof(TradeManagerHttpFunction)} Authentication error: {ae.Message}");
                return new UnauthorizedResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(TradeManagerHttpFunction)} Error: {ex.Message}");
                return new InternalServerErrorObjectResult(ex);
            }
        }

        private async Task<(bool Success, string Message)> SendNewBracketMarketOrderAsync(AccountResponse account, ChartZone chartZone,
            QuoteResponse quote, TradeActionType tradeAction, double stopLimit, double exitLimit, long quantity, string authToken)
        {
            return await SendNewBracketOrderAsync(account, chartZone, quote, tradeAction, null, stopLimit, exitLimit, quantity, authToken);
        }

        private async Task<(bool Success, string Message)> SendNewBracketLimitOrderAsync(AccountResponse account, ChartZone chartZone,
            QuoteResponse quote, TradeActionType tradeAction, double limitOrder, double stopLimit, double exitLimit, long quantity, string authToken)
        {
            return await SendNewBracketOrderAsync(account, chartZone, quote, tradeAction, limitOrder, stopLimit, exitLimit, quantity, authToken);
        }

        private async Task<(bool Success, string Message)> SendNewBracketOrderAsync(AccountResponse account, ChartZone chartZone,
            QuoteResponse quote, TradeActionType tradeAction, double? limitOrder, double stopLimit, double exitLimit, long quantity, string authToken)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            // create and send the order            
            var tradeOrder = CreateBracketOrder(chartZone.Symbol, tradeAction, limitOrder, stopLimit, exitLimit, quantity);
            var orderResponse = await SendOrderAsync(account, tradeOrder, quote, chartZone, authToken);
            if (orderResponse.Success)
            {
                // set this symbol to inactive so it doesn't get traded again
                await UpdateOrderSentStatusAsync(chartZone, tradeAction);

                var priceDisplay = string.IsNullOrEmpty(tradeOrder.LimitPrice) ? quote.LastPriceDisplay : tradeOrder.LimitPrice;
                var sharePrice = tradeOrder.OrderType == OrderType.Limit ? double.Parse(tradeOrder.LimitPrice) : quote.Last;
                var totalCost = sharePrice * quantity;

                var tradesDisabled = !_tradeManagerOptions.TradeOrdersEnabled ? "[TRADES DISABLED] " : string.Empty;
                return (true, $"{tradesDisabled}{OrderType.Market} {tradeOrder.TradeAction} bracket order for {tradeOrder.Quantity} shares of " +
                    $"{tradeOrder.Symbol} @ ${priceDisplay} accepted, total cost: {totalCost.ToMoneyFormat()}");
            }

            return (false, orderResponse.Message);
        }

        private async Task<(bool Success, string Message)> SendNewTrailingStopMarketOrderAsync(AccountResponse account, ChartZone chartZone,
            QuoteResponse quote, TradeActionType tradeAction, double trailingStopAmount, double exitLimit, long quantity, string authToken)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            if (quote is null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            // create and send the order
            var tradeOrder = CreateTrailingStopBracketOrder(chartZone.Symbol, tradeAction, null, trailingStopAmount, exitLimit, quantity);
            var orderResponse = await SendOrderAsync(account, tradeOrder, quote, chartZone, authToken);
            if (orderResponse.Success)
            {
                // set this symbol to inactive so it doesn't get traded again for this trade action
                await UpdateOrderSentStatusAsync(chartZone, tradeAction);

                var priceDisplay = string.IsNullOrEmpty(tradeOrder.LimitPrice) ? quote.LastPriceDisplay : tradeOrder.LimitPrice;
                var sharePrice = tradeOrder.OrderType == OrderType.Limit ? double.Parse(tradeOrder.LimitPrice) : quote.Last;
                var totalCost = sharePrice * quantity;

                var tradesDisabled = !_tradeManagerOptions.TradeOrdersEnabled ? "[TRADES DISABLED] " : string.Empty;
                return (true, $"{tradesDisabled}{OrderType.Market} {tradeOrder.TradeAction} plus trailing stop order for {tradeOrder.Quantity} shares of " +
                    $"{tradeOrder.Symbol} @ ${priceDisplay} accepted, total cost: {totalCost.ToMoneyFormat()}");                
            }

            return (false, orderResponse.Message);
        }

        private OrderRequest CreateBracketOrder(string symbol, TradeActionType tradeAction, double? limitOrder, double stopLimit, double exitLimit, long quantity)
        {
            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;
            switch (tradeAction)
            {
                case TradeActionType.BUY:
                    limitOrderTradeAction = TradeActionType.SELL;
                    break;

                case TradeActionType.SELLSHORT:
                    limitOrderTradeAction = TradeActionType.BUYTOCOVER;
                    break;

                default:
                    throw new ArgumentException("Unsupported TradeActionType", nameof(tradeAction));
            }

            var orderDuration = new OrderDuration(DurationType.GTC);
            var bracketOrder = CreateSingleOrder(symbol, tradeAction, limitOrder, quantity, orderDuration);

            bracketOrder.OSOs = new List<OSO>
            {
                new OSO
                {
                    Type = OSOType.BRK,
                    Orders = CreateExitOrders(symbol, limitOrderTradeAction, exitLimit, stopLimit, quantity, orderDuration)
                }
            };

            return bracketOrder;
        }

        private OrderRequest CreateTrailingStopBracketOrder(string symbol, TradeActionType tradeAction, double? limitOrder, double trailingStopAmount, double exitLimit, long quantity)
        {
            // determine what the exit and stop order types will be
            TradeActionType limitOrderTradeAction;
            switch (tradeAction)
            {
                case TradeActionType.BUY:
                    limitOrderTradeAction = TradeActionType.SELL;
                    break;

                case TradeActionType.SELLSHORT:
                    limitOrderTradeAction = TradeActionType.BUYTOCOVER;
                    break;

                default:
                    throw new ArgumentException("Unsupported TradeActionType", nameof(tradeAction));
            }

            var orderDuration = new OrderDuration(DurationType.GTC);
            var bracketOrder = CreateSingleOrder(symbol, tradeAction, limitOrder, quantity, orderDuration);

            bracketOrder.OSOs = new List<OSO>
            {
                new OSO
                {
                    Type = OSOType.BRK,
                    Orders = CreateTrailingStopAndExitOrder(symbol, limitOrderTradeAction, exitLimit, trailingStopAmount, quantity, orderDuration)
                }
            };

            return bracketOrder;
        }
    }
}
