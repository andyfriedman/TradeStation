using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Security.Authentication;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.WebApi.Auth
{
    public class TokenService : ITokenService
    {
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly TradeStationApiClientOptions _tradeStationApiOptions;
        private readonly ITokenStore _tokenStore;
        private readonly ILogger<TokenService> _logger;

        public TokenService(
            ITradeStationApiClient tradeStationApiClient,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            ITokenStore tokenStore,
            ILoggerFactory loggerFactory)
        {
            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _tradeStationApiOptions = tradeStationApiOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
            _logger = loggerFactory?.CreateLogger<TokenService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public async Task<ITokenData> GetAuthTokenAsync()
        {
            var authority = new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host;
            var tokenData = await _tokenStore.GetTokenAsync(authority, _tradeStationApiOptions.AccountId);
            
            if (tokenData?.RefreshToken is null)
            {
                throw new AuthenticationException($"[{nameof(TokenService)}] No token exists for {_tradeStationApiOptions.AccountId} in the token store. " +
                    $"{_tradeStationApiOptions.AccountId} needs to authenticate at {_tradeStationApiOptions.AuthRedirectUrl}.");
            }         

            return tokenData;
        }

        public async Task<ITokenData> RefreshTokenAsync(string refreshToken)
        {
            var authResponse = await _tradeStationApiClient.RefreshTokenAsync(refreshToken);

            var tokenData = _tokenStore.CreateTokenData(
                new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host,
                authResponse.UserId,
                authResponse.AccessToken,
                authResponse.RefreshToken,
                DateTimeOffset.Now.AddSeconds(authResponse.ExpiresIn));

            await _tokenStore.AddOrUpdateTokenAsync(tokenData);

            _logger.LogInformation($"[{nameof(TokenService)}] Auth token refreshed for {_tradeStationApiOptions.AccountId}.");
            return tokenData;
        }
    }
}
