using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Security.Authentication;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Functions.Functions
{
    public class TokenServiceFunction : TradeCoordinatorFunctionBase
    {
        public TokenServiceFunction(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(TokenServiceFunction))
        { }

        [FunctionName(nameof(TokenServiceFunction))]
        public async Task RunAsync([TimerTrigger(CronSchedules.TokenService)]TimerInfo myTimer, ILogger log)
        {
            _logger.LogInformation($"[{nameof(TokenServiceFunction)}] Token service function executed at {DateTime.Now}");
            var statusMessage = string.Empty;

            const int maxAttempts = 3;
            int attempt;
            var success = false;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    statusMessage = $"getting {_tradeStationApiOptions.AccountId}'s token from token store";
                    var tokenData = await _tokenService.GetAuthTokenAsync();

                    statusMessage = $"refreshing {_tradeStationApiOptions.AccountId}'s token";
                    tokenData = await _tokenService.RefreshTokenAsync(tokenData.RefreshToken);

                    // fetch a quote just to validate the token
                    statusMessage = "fetching test quote to validate refreshed token";
                    _ = await _tradeStationApiClient.GetQuotesAsync(new[] { "AAL" }, tokenData.AuthToken);

                    _logger.LogInformation($"[{nameof(TokenServiceFunction)}] Successfully refreshed and validated {_tradeStationApiOptions.AccountId}'s auth token.");
                    success = true;
                    break;
                }
                catch (AuthenticationException aex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogWarning(aex, $"[{nameof(TokenServiceFunction)}] Authentication error {statusMessage}: {aex.Message}{retrying}");
                }
                catch (TimeoutException tex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                    _logger.LogError(tex, $"[{nameof(TokenServiceFunction)}] {message}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                    _logger.LogError(tce, $"[{nameof(TokenServiceFunction)}] {message}{retrying}");
                }
                catch (Exception ex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(TokenServiceFunction)}] Error {statusMessage}: {ex.Message}");
                }

                await Task.Delay(1000);
            }

            if (!success)
            {
                SendFailureAlert($"Critical error {statusMessage}.");
            }
        }
    }
}
