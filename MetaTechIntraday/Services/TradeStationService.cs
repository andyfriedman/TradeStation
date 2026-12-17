using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using Polly;
using Polly.Extensions.Http;
using System.Collections.ObjectModel;

namespace MetaTechIntraday.Services
{
    class TradeStationService : ITradeStationService
    {
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        MetaTechIntraday.Services.AppLog ap = new MetaTechIntraday.Services.AppLog();
        int orderFailCount = 0;

        public TradeStationService(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();

            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
        }

        public async Task<IReadOnlyCollection<OrderResponse>> FuturesGTCmarketOrder(string symbol, int quantity, TradeActionType tradeAction)
        {
            var orderRequest = new OrderRequest()
            {
                AssetType = AssetType.FU,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = quantity.ToString(),
                TradeAction = tradeAction,
                Symbol = symbol                
            };

            try
            {
                return await _tradeStationApiClient.SubmitOrderAsync(await GetFuturesAccount(), orderRequest, await GetAuthToken());
            }
            catch 
            {
                try 
                {
                    System.Threading.Thread.Sleep(200);
                    return await _tradeStationApiClient.SubmitOrderAsync(await GetFuturesAccount(), orderRequest, await GetAuthToken());
                }
                catch 
                {
                    try
                    {
                        System.Threading.Thread.Sleep(300);
                        return await _tradeStationApiClient.SubmitOrderAsync(await GetFuturesAccount(), orderRequest, await GetAuthToken());
                    }
                    catch (Exception e)
                    {
                        string Msg = $@"Symbol: {symbol}; Qty:{quantity}; Typ:{tradeAction.ToString()}; Excep: {DateTime.Now.ToString()} {e.ToString()} ";
                        ap.AppLogEntry("Order fail", Msg);

                        orderFailCount += 1;
                        IntradayTradingFORM.mafo.lbl_error.Text = $@"Order fail (# {orderFailCount}) at {DateTime.Now.ToString()} ....  see applog for details";
                        IntradayTradingFORM.mafo.lbl_error.Refresh();
                        IntradayTradingFORM.mafo.Refresh();
                        System.Media.SoundPlayer audio = new System.Media.SoundPlayer(Properties.Resources.Ding);

                        var response = new OrderResponse();
                        response.OrderId = "fail";
                        var responseCollection = new ReadOnlyCollection<OrderResponse>(new List<OrderResponse> { response });

                        return responseCollection;
                    }
                }
            }
        }


        public async Task<IReadOnlyCollection<OrderResponse>> BuyFutures(string symbol)
        {
            var orderRequest = new OrderRequest()
            {
                AssetType = AssetType.FU,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = "1",
                TradeAction = TradeActionType.BUY,
                Symbol = symbol
            };

            return await _tradeStationApiClient.SubmitOrderAsync(await GetFuturesAccount(), orderRequest, await GetAuthToken());
        }

        public async Task<IReadOnlyCollection<OrderResponse>> SellFutures(string symbol)
        {
            var orderRequest = new OrderRequest()
            {
                AssetType = AssetType.FU,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = "1",
                TradeAction = TradeActionType.SELL,
                Symbol = symbol
            };

            return await _tradeStationApiClient.SubmitOrderAsync(await GetFuturesAccount(), orderRequest, await GetAuthToken());
        }

        public async Task<IReadOnlyCollection<ConfirmOrderResponse>> ConfirmFuturesOrder(string symbol)
        {
            var orderRequest = new OrderRequest()
            {
                AssetType = AssetType.FU,
                Duration = DurationType.GTC,
                OrderType = OrderType.Market,
                Quantity = "1",
                TradeAction = TradeActionType.BUY,
                Symbol = symbol
            };

            return await _tradeStationApiClient.ConfirmOrderAsync(await GetFuturesAccount(), orderRequest, await GetAuthToken());
        }

        public async Task<IReadOnlyCollection<AccountOrderResponse>> GetAccountOrdersAsync(DateTimeOffset startDate)
        {
            return await _tradeStationApiClient.GetAccountOrdersAsync(await GetFuturesAccount(), startDate, await GetAuthToken());
        }

        public async Task<IReadOnlyCollection<AccountPositionResponse>> GetAllPositions()
        {
           return await _tradeStationApiClient.GetAccountPositionsAsync(await GetFuturesAccount(), await GetAuthToken());
        }

        private async Task<string> GetAuthToken()
        {
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            return tokenData.AuthToken;
        }

        private async Task<AccountResponse> GetFuturesAccount()
        {
            var authToken = await GetAuthToken();

            // get futures brokerage account 
            IReadOnlyCollection<AccountResponse> allAccounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
            AccountResponse futuresAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Futures);

            if (futuresAccount == null)
            {
                throw new Exception("Futures account not found");
            }

            return futuresAccount;
        }

        public async Task<AccountBalanceResponse> GetAccountBalance()
        {
           return await _tradeStationApiClient.GetAccountBalanceAsync(await GetFuturesAccount(), await GetAuthToken());
        }

    }

}
