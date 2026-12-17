using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;

namespace TradeStation.WebApi.Client
{
    public class TradeStationApiClient : ITradeStationApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly TradeStationApiClientOptions _tradeStationApiClientOptions;
        private readonly ILogger<TradeStationApiClient> _logger;

        public TradeStationApiClient(
            HttpClient httpClient,
            IOptions<TradeStationApiClientOptions> tradeStationApiClientOptions,
            ILogger<TradeStationApiClient> logger)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _tradeStationApiClientOptions = tradeStationApiClientOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiClientOptions));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<AuthResponse> AcquireTokenAsync(string authCode)
        {
            var values = new Dictionary<string, string>
            {
                { "grant_type", "authorization_code" },
                { "client_id", _tradeStationApiClientOptions.ClientId },
                { "redirect_uri", _tradeStationApiClientOptions.AuthRedirectUrl },
                { "client_secret", _tradeStationApiClientOptions.ClientSecret },
                { "code", authCode },
                { "response_type", "token" }
            };

            var response = await _httpClient.PostAsync("security/authorize", new FormUrlEncodedContent(values));
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                var errorMsg = $"{nameof(RefreshTokenAsync)}: Error trying to authenticate: {error}";
                _logger.LogWarning(errorMsg);
                throw new AuthenticationException(errorMsg);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<AuthResponse>(responseJson);
        }

        public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
        {
            var values = new Dictionary<string, string>
            {
                { "grant_type", "refresh_token" },
                { "client_id", _tradeStationApiClientOptions.ClientId },
                { "refresh_token", refreshToken },
                { "client_secret", _tradeStationApiClientOptions.ClientSecret },
                { "response_type", "token" }
            };

            var response = await _httpClient.PostAsync("security/authorize", new FormUrlEncodedContent(values));
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                var errorMsg = $"{nameof(RefreshTokenAsync)}: Error trying to authenticate: {error}";
                _logger.LogWarning(errorMsg);
                throw new AuthenticationException(errorMsg);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var authResponse = JsonConvert.DeserializeObject<AuthResponse>(responseJson);

            _logger.LogDebug(responseJson);
            authResponse.RefreshToken = refreshToken;

            return authResponse;
        }        

        public async Task<IReadOnlyCollection<QuoteResponse>> GetQuotesAsync(string[] symbols, string authToken)
        {
            var symbolsCommaSeparated = symbols.CommaSeparated().ToUpper();

            var requestUri = $"data/quote/{symbolsCommaSeparated}?access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetQuotesAsync)}: Error trying to get quote for {symbolsCommaSeparated}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<QuoteResponse>>(responseJson).AsReadOnly();
        }

        public async IAsyncEnumerable<BarChartResponse> StreamBarChartsFromDaysBackAsync(
            string symbol, DateTimeOffset lastDate, int daysBack, TimeUnit unit, int interval, string authToken)
        {
            if (interval < 1 || interval > 1440)
            {
                throw new ArgumentOutOfRangeException($"{nameof(interval)} must be between 1 and 1440");
            }
            if (daysBack < 1)
            {
                throw new ArgumentOutOfRangeException($"{nameof(daysBack)} must be at least 1");
            }

            var utcDate = lastDate.UtcDateTime;
            var lastDateFormat = string.Format("{0:00}-{1:00}-{2:00}t{3:00}:{4:00}:{5:00}-0000",
                utcDate.Month, utcDate.Day, utcDate.Year, utcDate.Hour, utcDate.Minute, utcDate.Second);

            /* https://community.tradestation.com/Discussions/Topic.aspx?Topic_ID=192137 
             * changed by REDACTED 03/30/2021 
             * barChartRequestUri = $"stream/barchart/{symbol.ToUpper()}/{interval}/{unit}?SessionTemplate=Default&lastDate={lastDateFormat}&daysBack={daysBack}&heartbeat=true&access_token={authToken}";
             */
            var barChartRequestUri = $"stream/barchart/{symbol.ToUpper()}/{interval}/{unit}?SessionTemplate=Default&lastDate={lastDateFormat}&daysBack={daysBack}&access_token={authToken}";
            var barChartStreamResult = StreamBarChartsAsync(symbol.ToUpper(), barChartRequestUri);

            await foreach (var barChart in barChartStreamResult)
            {
                yield return barChart;
            }
        }

        public async IAsyncEnumerable<BarChartResponse> StreamBarChartsFromBarsBackAsync(
            string symbol, DateTimeOffset lastDate, int barsBack, TimeUnit unit, int interval, string authToken)
        {
            if (interval < 1 || interval > 1440)
            {
                throw new ArgumentOutOfRangeException($"{nameof(interval)} must be between 1 and 1440");
            }
            if (barsBack < 1 || barsBack > 57600)
            {
                throw new ArgumentOutOfRangeException($"{nameof(barsBack)} must be between 1 and 57600");
            }

            var utcDate = lastDate.UtcDateTime;
            var lastDateFormat = string.Format("{0:00}-{1:00}-{2:00}", utcDate.Month, utcDate.Day, utcDate.Year);

            /* https://community.tradestation.com/Discussions/Topic.aspx?Topic_ID=192137 
             * changed by REDACTED 03/30/2021 
             * barChartRequestUri = $"stream/barchart/{symbol.ToUpper()}/{interval}/{unit}/{barsBack}/{lastDateFormat}?SessionTemplate=Default&heartbeat=true&access_token={authToken}";
             */            
            var barChartRequestUri = $"stream/barchart/{symbol.ToUpper()}/{interval}/{unit}/{barsBack}/{lastDateFormat}?SessionTemplate=Default&access_token={authToken}";
            var barChartStreamResult = StreamBarChartsAsync(symbol.ToUpper(), barChartRequestUri);

            await foreach (var barChart in barChartStreamResult)
            {
                yield return barChart;
            }
        }
       
        private async IAsyncEnumerable<BarChartResponse> StreamBarChartsAsync(string symbol, string barChartRequestUri)
        {
            Stream barChartStream = null;
            try
            {
                try
                {
                    barChartStream = await _httpClient.GetStreamAsync(barChartRequestUri);
                }
                catch (HttpRequestException hre)
                {
                    var errorMsg = $"{nameof(StreamBarChartsAsync)}: Error trying to request bar chart stream for {symbol}: {hre.Message}"
                        + $"\r\nRequest: {barChartRequestUri.RedactAccessToken()}";
                    ThrowHttpRequestException(hre, errorMsg);
                }

                using (var reader = new StreamReader(barChartStream))
                {
                    while (!reader.EndOfStream)
                    {
                        var barChartJson = await reader.ReadLineAsync();
                        _logger.LogDebug(barChartJson);

                        if (!string.IsNullOrEmpty(barChartJson) && !barChartJson.Equals("END", StringComparison.InvariantCultureIgnoreCase))
                        {
                            BarChartResponse barChart = null;
                            try
                            {
                                barChart = JsonConvert.DeserializeObject<BarChartResponse>(barChartJson);
                                barChart.Symbol = symbol;
                            }
                            catch (Exception ex)
                            {
                                ValidateBarStreamResponse(symbol, barChartJson);
                                throw new TradeStationApiException($"{nameof(StreamBarChartsAsync)}: Error trying to deserialize response for symbol {symbol}: {barChartJson}", ex);
                            }

                            if (barChart.Status.EndHistoryStream && barChart.TotalVolume == 0)
                            {
                                yield break;
                            }
                            else
                            {
                                yield return barChart;
                            }
                        }
                    }
                }
            }
            finally
            {
                barChartStream?.Dispose();
            }
        }

        public async IAsyncEnumerable<TickBarResponse> StreamTickBarsAsync(string symbol, int intervalQuantity, int barsBack, string authToken)
        {
            if (intervalQuantity < 1 || intervalQuantity > 64999)
            {
                throw new ArgumentOutOfRangeException($"{nameof(intervalQuantity)} must be between 1 and 64999");
            }
            if (barsBack < 1 || barsBack > 10)
            {
                throw new ArgumentOutOfRangeException($"{nameof(barsBack)} must be between 1 and 10");
            }

            Stream tickBarStream = null;
            try
            {
                var tickBarChartRequestUri = $"stream/tickbars/{symbol.ToUpper()}/{intervalQuantity}/{barsBack}?SessionTemplate=Default&access_token={authToken}";
                try
                {
                    tickBarStream = await _httpClient.GetStreamAsync(tickBarChartRequestUri);
                }
                catch (HttpRequestException hre)
                {
                    var errorMsg = $"{nameof(StreamTickBarsAsync)}: Error trying to request tick bar stream for {symbol}: {hre.Message}"
                        + $"\r\nRequest: {tickBarChartRequestUri.RedactAccessToken()}";
                    ThrowHttpRequestException(hre, errorMsg);
                }

                using (var reader = new StreamReader(tickBarStream))
                {
                    while (!reader.EndOfStream)
                    {
                        var tickBarJson = await reader.ReadLineAsync();
                        _logger.LogDebug(tickBarJson);

                        if (!string.IsNullOrEmpty(tickBarJson) && !tickBarJson.Equals("END", StringComparison.InvariantCultureIgnoreCase))
                        {
                            TickBarResponse tickBar = null;
                            try
                            {
                                tickBar = JsonConvert.DeserializeObject<TickBarResponse>(tickBarJson);
                                tickBar.Symbol = symbol;
                            }
                            catch (Exception ex)
                            {
                                ValidateBarStreamResponse(symbol, tickBarJson);
                                throw new TradeStationApiException($"{nameof(StreamTickBarsAsync)}: Error trying to deserialize response for symbol {symbol}: {tickBarJson}", ex);
                            }

                            if (tickBar.Status.EndHistoryStream && tickBar.TotalVolume == 0)
                            {
                                yield break;
                            }
                            else
                            {
                                yield return tickBar;
                            }
                        }
                    }
                }
            }
            finally
            {
                tickBarStream?.Dispose();
            }
        }

        public async Task<SymbolSearchResponse> GetStockInfoAsync(string symbol, string authToken)
        {
            var assetCategoryName = EnumEx.GetName(AssetCategoryType.Stock);
            var requestUri = $"data/symbols/search/N={symbol}&C={assetCategoryName}?access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetStockInfoAsync)}: Error trying to search for symbol {symbol}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<SymbolSearchResponse>>(responseJson).FirstOrDefault();
        }

        public async Task<IReadOnlyCollection<SymbolSearchResponse>> GetOptionsContracts(
            string symbol, DateTime? expirationDateLow, DateTime? expirationDateHigh, double? strikePriceLow, double? strikePriceHigh, string authToken)
        {
            string strikePriceLowParam = string.Empty, strikePriceHighParam = string.Empty;
            if (strikePriceLow.HasValue)
            {
                strikePriceLowParam = $"&Spl={strikePriceLow}";
            }
            if (strikePriceHigh.HasValue)
            {
                strikePriceHighParam = $"&Sph={strikePriceHigh}";
            }

            string expirationDateLowFormatParam = string.Empty, expirationDateHighFormatParam = string.Empty;
            if (expirationDateLow.HasValue)
            {
                var expirationDateLowFormat = string.Format("{0:00}-{1:00}-{2:00}", expirationDateLow.Value.Month, expirationDateLow.Value.Day, expirationDateLow.Value.Year);
                expirationDateLowFormatParam = $"&Edl={expirationDateLowFormat}";
            }
            if (expirationDateHigh.HasValue)
            {
                var expirationDateHighFormat = string.Format("{0:00}-{1:00}-{2:00}", expirationDateHigh.Value.Month, expirationDateHigh.Value.Day, expirationDateHigh.Value.Year);
                expirationDateHighFormatParam = $"&Edh={expirationDateHighFormat}";
            }

            var optionsCategoryName = EnumEx.GetName(AssetCategoryType.StockOption);
            var requestUri = $"data/symbols/search/R={symbol}&C={optionsCategoryName}&OT=Both&Stk=3&Exd=3{strikePriceLowParam}{strikePriceHighParam}{expirationDateLowFormatParam}{expirationDateHighFormatParam}?access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetOptionsContracts)}: Error trying to search for symbol {symbol}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<SymbolSearchResponse>>(responseJson).AsReadOnly();
        }       

        public async Task<IReadOnlyCollection<SymbolSearchResponse>> GetFuturesContractsAsync(string symbol, string authToken)
        {
            var futuresCategoryName = EnumEx.GetName(AssetCategoryType.Future);
            var requestUri = $"data/symbols/search/R={symbol}&C={futuresCategoryName}?access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetFuturesContractsAsync)}: Error trying to search for symbol {symbol}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<SymbolSearchResponse>>(responseJson).AsReadOnly();
        }

        public async Task<IReadOnlyCollection<AccountResponse>> GetAccountsAsync(string authToken)
        {
            var requestUri = $"users/{_tradeStationApiClientOptions.AccountId}/accounts?access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetAccountsAsync)}: Error trying to get account info for {_tradeStationApiClientOptions.AccountId}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<AccountResponse>>(responseJson).AsReadOnly();
        }

        public async Task<IReadOnlyCollection<ConfirmOrderResponse>> ConfirmOrderAsync(AccountResponse account, OrderRequest orderRequest, string authToken)
        {
            if (orderRequest is null)
            {
                throw new ArgumentNullException(nameof(orderRequest));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            orderRequest.AccountKey = account.Key.ToString();
            FillChildOrderDetails(orderRequest.OSOs, orderRequest.AccountKey, false);

            var orderJson = JsonConvert.SerializeObject(orderRequest, Formatting.None,
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            _logger.LogDebug(orderJson);

            var requestUri = $"orders/confirm?access_token={authToken}";
            var response = await _httpClient.PostAsync(requestUri, new StringContent(orderJson));
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(ConfirmOrderAsync)}: Error trying to submit order for {orderRequest.Symbol.ToUpper()}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";

                orderJson = JsonConvert.SerializeObject(orderRequest, Formatting.Indented,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri, orderJson);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<ConfirmOrderResponse>>(responseJson).AsReadOnly();
        }

        public async Task<IReadOnlyCollection<OrderResponse>> SubmitOrderAsync(AccountResponse account, OrderRequest orderRequest, string authToken)
        {
            if (orderRequest is null)
            {
                throw new ArgumentNullException(nameof(orderRequest));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            orderRequest.AccountKey = account.Key.ToString();
            orderRequest.OrderConfirmId = CreateUniqueOrderId(orderRequest.Symbol);
            FillChildOrderDetails(orderRequest.OSOs, orderRequest.AccountKey, true);

            var orderJson = JsonConvert.SerializeObject(orderRequest, Formatting.None,
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            _logger.LogDebug(orderJson);

            var requestUri = $"orders?access_token={authToken}";
            var response = await _httpClient.PostAsync(requestUri, new StringContent(orderJson));
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(SubmitOrderAsync)}: Error trying to submit order for {orderRequest.Symbol.ToUpper()}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";

                orderJson = JsonConvert.SerializeObject(orderRequest, Formatting.Indented,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri, orderJson);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<OrderResponse>>(responseJson).AsReadOnly();
        }        

        public async Task<IReadOnlyCollection<OrderResponse>> SubmitGroupOrderAsync(AccountResponse account, GroupOrderRequest groupOrderRequest, string authToken)
        {
            if (groupOrderRequest is null)
            {
                throw new ArgumentNullException(nameof(groupOrderRequest));
            }
            if (groupOrderRequest.Orders is null)
            {
                throw new ArgumentNullException(nameof(groupOrderRequest.Orders));
            }
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            FillChildOrderDetails(new List<OSO> { groupOrderRequest }, account.Key.ToString(), true);

            var orderJson = JsonConvert.SerializeObject(groupOrderRequest, Formatting.None,
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            _logger.LogDebug(orderJson);

            var requestUri = $"orders/groups?access_token={authToken}";
            var response = await _httpClient.PostAsync(requestUri, new StringContent(orderJson));
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(SubmitGroupOrderAsync)}: Error trying to submit group order for {groupOrderRequest.Orders.Count()} orders: " +
                    $"({response.StatusCode}) {errorResponse.Message}";

                orderJson = JsonConvert.SerializeObject(groupOrderRequest, Formatting.Indented,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri, orderJson);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<OrderResponse>>(responseJson).AsReadOnly();
        }

        public async Task<OrderResponse> UpdateOrderAsync(long orderId, UpdateOrderRequest updateOrderRequest, string authToken)
        {  /*
               Update Rules:

               Original order type                 Fields to update                     Can only change order type to
               -------------------                 ----------------                     -----------------------------
               Limit Order                         Quantity, Stop Price	                Market
               Stop Order                          Quantity, Stop Price	                Market
               Stop Limit Order                    Quantity, Stop Price, Stop Limit	    Market
               Stop Market Trailing Stop Order	   Quantity	                            Market
               Trailing Stop Order	               Offset type and value	            Market
            */

            if (updateOrderRequest is null)
            {
                throw new ArgumentNullException(nameof(updateOrderRequest));
            }

            var orderJson = JsonConvert.SerializeObject(updateOrderRequest, Formatting.None,
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            _logger.LogDebug(orderJson);

            var requestUri = $"orders/{orderId}?access_token={authToken}";
            var response = await _httpClient.PutAsync(requestUri, new StringContent(orderJson));
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(UpdateOrderAsync)}: Error trying to upate order {orderId}: ({response.StatusCode}) {errorResponse.Message}";

                orderJson = JsonConvert.SerializeObject(updateOrderRequest, Formatting.Indented,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri, orderJson);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<OrderResponse>(responseJson);
        }

        public async Task<OrderResponse> CancelOrderAsync(long orderId, string authToken)
        {
            var requestUri = $"orders/{orderId}?access_token={authToken}";
            var response = await _httpClient.DeleteAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(CancelOrderAsync)}: Error trying to cancel order {orderId}: ({response.StatusCode}) {errorResponse.Message}";

                if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    // bad request probably means order id is not valid so don't throw an exception.
                    // it's possible an order id becomes invalid if the order was part of a bracket order that was canceled.
                    return new OrderResponse
                    {
                        OrderId = orderId.ToString(),
                        OrderStatus = OrderSuccessStatusType.Failed,
                        Message = errorResponse.Message
                    };
                }
                else
                {
                    ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
                }
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<OrderResponse>(responseJson);
        }

        public async Task<IReadOnlyCollection<AccountPositionResponse>> GetAccountPositionsAsync(AccountResponse account, string authToken, string symbol = null)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            string symbolFilter = string.Empty;
            if (!string.IsNullOrEmpty(symbol))
            {
                symbolFilter = $"$filter=Symbol eq '{symbol.ToUpper()}'&";
            }

            var requestUri = $"accounts/{account.Key}/positions?{symbolFilter}access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetAccountPositionsAsync)}: Error trying to get account positions for {account.Key}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<AccountPositionResponse>>(responseJson).AsReadOnly();
        }

        public async Task<AccountBalanceResponse> GetAccountBalanceAsync(AccountResponse account, string authToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            var requestUri = $"accounts/{account.Key}/balances?access_token={authToken}";
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                var errorMsg = $"{nameof(GetAccountBalanceAsync)}: Error trying to get account balances for {account.Key}: " +
                    $"({response.StatusCode}) {errorResponse.Message}";
                ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            return JsonConvert.DeserializeObject<List<AccountBalanceResponse>>(responseJson).FirstOrDefault();
        }

        public async Task<IReadOnlyCollection<AccountOrderResponse>> GetAccountOrdersAsync(AccountResponse account, DateTimeOffset startDate, string authToken)
        {
            if (account is null)
            {
                throw new ArgumentNullException(nameof(account));
            }

            int pageNum = 0;
            List<AccountOrderResponse> accountOrdersPage, accountOrders = new List<AccountOrderResponse>();
            var startDateFormat = string.Format("{0:00}-{1:00}-{2:00}", startDate.Month, startDate.Day, startDate.Year);

            do
            {
                var requestUri = $"accounts/{account.Key}/orders?since={startDateFormat}&pageSize=600&pageNum={++pageNum}&access_token={authToken}";
                var response = await _httpClient.GetAsync(requestUri);
                if (!response.IsSuccessStatusCode)
                {
                    var errorJson = await response.Content.ReadAsStringAsync();
                    var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(errorJson);
                    var errorMsg = $"{nameof(GetAccountOrdersAsync)}: Error trying to get account orders for {account.Key}: " +
                        $"({response.StatusCode}) {errorResponse.Message}";
                    ValidateHttpResponse(response.StatusCode, errorResponse, errorMsg, requestUri);
                }

                var responseJson = await response.Content.ReadAsStringAsync();
                _logger.LogDebug(responseJson);

                accountOrdersPage = JsonConvert.DeserializeObject<List<AccountOrderResponse>>(responseJson);
                accountOrders.AddRange(accountOrdersPage);
            } while (accountOrdersPage.Any());

            return accountOrders.AsReadOnly();
        }

        private void ValidateHttpResponse(HttpStatusCode statusCode, ErrorResponse errorResponse, 
            string errorMessage, string requestUri = null, string requestContent = null)
        {
            errorMessage += $"\r\nRequest: {requestUri.RedactAccessToken()}";
          
            if (!string.IsNullOrEmpty(requestContent))
            {
                errorMessage += $"\r\n{requestContent}";
            }

            switch (statusCode)
            {
                case HttpStatusCode.Unauthorized: 
                    _logger.LogWarning(errorMessage);
                    throw new AuthenticationException(errorMessage);

                case HttpStatusCode.Forbidden:
                    _logger.LogWarning(errorMessage);
                    if (errorResponse?.Message?.ToUpper() == "QUOTA EXCEEDED")
                    {
                        throw new TradeStationApiException(statusCode, $"API rate limit exceeded: {errorMessage}");
                    }
                    else
                    {
                        throw new UnauthorizedAccessException(errorMessage);
                    }

                case HttpStatusCode.NotFound:
                case HttpStatusCode.BadRequest:
                    _logger.LogWarning(errorMessage);
                    throw new TradeStationApiException(statusCode, errorMessage);

                default:
                    _logger.LogError(errorMessage);
                    throw new TradeStationApiException(statusCode, errorMessage);
            }
        }       

        private void ValidateBarStreamResponse(string symbol, string barJsonResponse)
        {
            if (barJsonResponse.Equals("ERROR - RESET", StringComparison.InvariantCultureIgnoreCase))
            {
                throw new TradeStationApiException(HttpStatusCode.ResetContent,
                    $"TradeStation API returned reset error while streaming {symbol} data");
            }
            else if (barJsonResponse.Equals("ERROR - The operation has timed out.", StringComparison.InvariantCultureIgnoreCase))
            {
                throw new TradeStationApiException(HttpStatusCode.RequestTimeout,
                    $"TradeStation API timed out while streaming {symbol} data");
            }
            else if (barJsonResponse.ToUpper().Contains("EX_INVALID_SYMBOL") || barJsonResponse.ToUpper().Contains("EX_NOT_ENTITLED"))
            {
                throw new TradeStationApiDataException($"Invalid symbol: {symbol}");
            }
            else if (barJsonResponse.ToUpper().Contains("EX_NO_CCA_DATA"))
            {
                throw new TradeStationApiException(HttpStatusCode.ServiceUnavailable, $"Error retrieving data for {symbol}");
            }
            else if (barJsonResponse.ToUpper().Contains("NO_DATA_AVAILABLE"))
            {
                throw new TradeStationApiDataException($"No data available for {symbol}");
            }
        }

        private void ThrowHttpRequestException(HttpRequestException hre, string errorMessage)
        {
            if (hre.Message.Contains("401"))
            {
                _logger.LogWarning(errorMessage);
                throw new AuthenticationException(errorMessage);
            }
            else if (hre.Message.Contains("403"))
            {
                _logger.LogWarning(errorMessage);
                throw new UnauthorizedAccessException(errorMessage);
            }
            else
            {
                _logger.LogError(errorMessage);
                throw new Exception(errorMessage);
            }
        }

        private void FillChildOrderDetails(List<OSO> OSOs, string accountKey, bool createOrderId)
        {
            void RecurseOrders(List<OrderRequest> orders, string accountKey)
            {
                if (orders != null)
                {
                    orders.ForEach(orderRequest =>
                    {
                        orderRequest.AccountKey = accountKey;
                        if (createOrderId)
                        {
                            orderRequest.OrderConfirmId = CreateUniqueOrderId(orderRequest.Symbol);
                        }
                        FillChildOrderDetails(orderRequest.OSOs, accountKey, createOrderId);
                    });
                }
            }

            if (OSOs != null)
            {
                OSOs.ForEach(oso => RecurseOrders(oso.Orders, accountKey));
            }        
        }

        private string CreateUniqueOrderId(string symbol)
        {
            var uniqueIdAntecedent = $"{_tradeStationApiClientOptions.ClientId}:{symbol}:{Guid.NewGuid()}";
            var uniqueIdBytes = Encoding.UTF8.GetBytes(uniqueIdAntecedent);

            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(uniqueIdBytes);
                var orderIdBase64 = Convert.ToBase64String(hash);
                var regex = new Regex("[^A-Za-z0-9 -]");
                var orderId = regex.Replace(orderIdBase64, string.Empty);
                return new string(orderId.Take(25).ToArray());
            }
        }
    }
}
