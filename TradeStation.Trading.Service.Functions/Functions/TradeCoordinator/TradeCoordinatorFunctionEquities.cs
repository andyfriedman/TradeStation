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
    public class TradeCoordinatorFunctionEquities : TradeCoordinatorFunctionBase
    {
        private readonly TradeCoordinatorService _tradeCoordinatorService;

        public TradeCoordinatorFunctionEquities(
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
                  typeof(TradeCoordinatorFunctionEquities))
        {
            _tradeCoordinatorService = new TradeCoordinatorService(tradeStationApiClient, earningsCalendarClient,
                _tokenService, systemOptions, tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("TradeCoordinatorFunction_Equities")]
        public async Task RunAsync([TimerTrigger(CronSchedules.TradeCoordinatorEquities)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrAnyHoliday())
            {
                _logger.LogInformation($"[{nameof(TradeCoordinatorFunctionEquities)}] Trade coordinator function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            if (!IsWithinTradingHours())
            {
                SendFailureAlert($"Trade coordinator function executed at {DateTime.Now} but not processing because it's outside of trading hours.");
                return;
            }

            _logger.LogInformation($"[{nameof(TradeCoordinatorFunctionEquities)}] Trade coordinator function executed at {DateTime.Now}");

            await _tradeCoordinatorService.RunAsync(TradeAssetType.Option, CancellationToken.None);
            await _tradeCoordinatorService.RunAsync(TradeAssetType.Equity, CancellationToken.None);            
            await _tradeCoordinatorService.RunAsync(TradeAssetType.EquityOTC, CancellationToken.None);
        }
    }
}
