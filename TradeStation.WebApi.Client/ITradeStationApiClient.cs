using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Client
{
    public interface ITradeStationApiClient
    {
        // token management
        Task<AuthResponse> AcquireTokenAsync(string authCode);
        Task<AuthResponse> RefreshTokenAsync(string refreshToken);

        // accounts and positions
        Task<IReadOnlyCollection<AccountResponse>> GetAccountsAsync(string authToken);
        Task<AccountBalanceResponse> GetAccountBalanceAsync(AccountResponse account, string authToken);
        Task<IReadOnlyCollection<AccountOrderResponse>> GetAccountOrdersAsync(AccountResponse account, DateTimeOffset startDate, string authToken);
        Task<IReadOnlyCollection<AccountPositionResponse>> GetAccountPositionsAsync(AccountResponse account, string authToken, string symbolFilter = null);

        // options, futures and quotes
        Task<IReadOnlyCollection<QuoteResponse>> GetQuotesAsync(string[] symbols, string authToken);
        IAsyncEnumerable<BarChartResponse> StreamBarChartsFromDaysBackAsync(
            string symbol, DateTimeOffset lastDate, int daysBack, TimeUnit unit, int interval, string authToken);
        IAsyncEnumerable<BarChartResponse> StreamBarChartsFromBarsBackAsync(
            string symbol, DateTimeOffset lastDate, int barsBack, TimeUnit unit, int interval, string authToken);
        IAsyncEnumerable<TickBarResponse> StreamTickBarsAsync(string symbol, int intervalQuantity, int barsBack, string authToken);
        Task<SymbolSearchResponse> GetStockInfoAsync(string symbol, string authToken);
        Task<IReadOnlyCollection<SymbolSearchResponse>> GetOptionsContracts(
            string symbol, DateTime? expirationDateLow, DateTime? expirationDateHigh, double? strikePriceLow, double? strikePriceHigh, string authToken);
        Task<IReadOnlyCollection<SymbolSearchResponse>> GetFuturesContractsAsync(string symbol, string authToken);

        // sending and cancelling orders
        Task<IReadOnlyCollection<ConfirmOrderResponse>> ConfirmOrderAsync(AccountResponse account, OrderRequest orderRequest, string authToken);
        Task<IReadOnlyCollection<OrderResponse>> SubmitOrderAsync(AccountResponse account, OrderRequest orderRequest, string authToken);
        Task<IReadOnlyCollection<OrderResponse>> SubmitGroupOrderAsync(AccountResponse account, GroupOrderRequest groupOrderRequest, string authToken);
        Task<OrderResponse> UpdateOrderAsync(long orderId, UpdateOrderRequest updateOrderRequest, string authToken);
        Task<OrderResponse> CancelOrderAsync(long orderId, string authToken);        
    }
}
