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

namespace TradeStation.Trading.Service.Functions.Functions.TradeCoordinator
{
    public class TradeCoordinatorFunctionFutures : TradeCoordinatorFunctionBase
    {
        private readonly TradeCoordinatorService _tradeCoordinatorService;

        public TradeCoordinatorFunctionFutures(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(TradeCoordinatorFunctionFutures))
        {
            _tradeCoordinatorService = new TradeCoordinatorService(tradeStationApiClient, earningsCalendarClient,
                _tokenService, systemOptions, tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("TradeCoordinatorFunction_Futures")]
        public async Task RunAsync([TimerTrigger(CronSchedules.TradeCoordinatorFutures)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrAnyHoliday())
            {
                _logger.LogInformation($"[{nameof(TradeCoordinatorFunctionFutures)}] Trade coordinator function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            if (!IsWithinTradingHours())
            {
                SendFailureAlert($"Trade coordinator function executed at {DateTime.Now} but not processing because it's outside of trading hours.");
                return;
            }

            _logger.LogInformation($"[{nameof(TradeCoordinatorFunctionFutures)}] Trade coordinator function executed at {DateTime.Now}");
            await _tradeCoordinatorService.RunAsync(TradeAssetType.Future, CancellationToken.None);
        }
    }
}
