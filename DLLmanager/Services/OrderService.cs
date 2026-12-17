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

namespace Optimization.Services
{
    class OrderService
    {
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        public OrderService(IServiceProvider serviceProvider)
        {
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, tokenStore, new LoggerFactory());
        }
        
        public async Task<List<AccountOrderResponse>> GetFutures(DateTime fromDate)
        {
            /* get the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            /* get TS accounts */
            IReadOnlyCollection<AccountResponse> allAccounts = await _tradeStationApiClient.GetAccountsAsync(authToken);

            /* get all recent Futures orders */
            
            AccountResponse futuresAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Futures);
            IReadOnlyCollection<AccountOrderResponse> recentOrders = await _tradeStationApiClient.GetAccountOrdersAsync(futuresAccount, fromDate, authToken);

            return recentOrders.ToList();
        }
    }
}
