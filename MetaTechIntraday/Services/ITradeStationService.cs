using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TradeStation.WebApi.Client.Models;

namespace MetaTechIntraday.Services
{
    public interface ITradeStationService
    {

        Task<IReadOnlyCollection<OrderResponse>> FuturesGTCmarketOrder(string symbol, int quantity, TradeActionType tradeAction);

        Task<IReadOnlyCollection<OrderResponse>> SellFutures(string symbol);

        Task<IReadOnlyCollection<OrderResponse>> BuyFutures(string symbol);

        Task<IReadOnlyCollection<ConfirmOrderResponse>> ConfirmFuturesOrder(string symbol);

        Task<IReadOnlyCollection<AccountPositionResponse>> GetAllPositions();

        Task<IReadOnlyCollection<AccountOrderResponse>> GetAccountOrdersAsync(DateTimeOffset startDate);
        Task<AccountBalanceResponse> GetAccountBalance();
    }
}
