using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Functions.Functions.TimedExit
{
    public class TimedExitFunctionEquities : TradeCoordinatorFunctionBase
    {
        private readonly TimedExitService _timedExitService;

        public TimedExitFunctionEquities(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<TimedExitOptions> timedExitOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(TimedExitFunctionEquities))
        {
            _timedExitService = new TimedExitService(tradeStationApiClient, _tokenService, systemOptions, timedExitOptions, tradeStationApiOptions,
                tradeCoordinatorOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("TimedExitFunction_Equities")]
        public async Task RunAsync([TimerTrigger(CronSchedules.TimedExitEquities)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrAnyHoliday())
            {
                _logger.LogInformation($"[{nameof(TimedExitFunctionEquities)}] Timed exit function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            if (!IsWithinTradingHours())
            {
                SendFailureAlert($"Timed exit function executed at {DateTime.Now} but not processing because it's outside of trading hours.");
                return;
            }

            _logger.LogInformation($"[{nameof(TimedExitFunctionEquities)}] Timed exit function executed at {DateTime.Now}");

            await _timedExitService.RunAsync(TradeAssetType.Equity, CancellationToken.None);
            await _timedExitService.RunAsync(TradeAssetType.EquityOTC, CancellationToken.None);
            await _timedExitService.RunAsync(TradeAssetType.Option, CancellationToken.None);
        }
    }
}
