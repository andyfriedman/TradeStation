using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.TradeManager.Service.Functions
{
    public class VixMonitorFunction : TradeManagerFunctionBase
    {
#if DEBUG
        private const string CronSchedule = "0 */1 * * * *";
#else
        private const string CronSchedule = "0 0 */1 * * *";
#endif

        public VixMonitorFunction(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenStore tokenStore,
            IOptions<TradeManagerOptions> tradeManagerOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<AppInsightsOptions> appInsightsOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, earningsCalendarClient, tokenStore, tradeManagerOptions,
                  tradeStationApiOptions, appInsightsOptions, connectionStrings, loggerFactory, typeof(VixMonitorFunction))
        { }

        [FunctionName(nameof(VixMonitorFunction))]
        public async Task RunAsync([TimerTrigger(CronSchedule)] TimerInfo myTimer, ExecutionContext context)
        {
            _logger.LogInformation($"{nameof(VixMonitorFunction)} triggered at: {DateTime.UtcNow}");

            try
            {
                string message;
                var authToken = await GetAuthTokenAsync();
                if (string.IsNullOrEmpty(authToken))
                {
                    message = $"Unable to obtain auth token. {_tradeStationApiOptions.AccountId} must authenticate. Aborting.";
                    _logger.LogCritical(message);
                    SendAlert("Authentication Error", message);
                    return;
                }

                // get margin account
                var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
                var marginAccount = accounts?.FirstOrDefault(acct => acct.Type == AccountType.Margin && acct.Status == AccountStatusType.Active && acct.CanDayTrade);
                if (marginAccount is null)
                {
                    throw new Exception($"No margin account found for {_tradeStationApiOptions.AccountId}");
                }

                var quotes = await _tradeStationApiClient.GetQuotesAsync(new[] {"$VIX.X"}, authToken);
                var vixQuote = quotes.First();

                message = $"The VIX is currently {vixQuote.LastPriceDisplay}";
                if (vixQuote.Last >= 30)
                {
                    SendAlert("VIX Alert", message);
                }
                else
                {
                    _logger.LogInformation(message);
                }                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
            }
        }
    }
}
