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

namespace TradeStation.Trading.Service.Functions.Functions.ExitLimitMonitor
{
    public class ExitLimitMonitorFunctionEquitiesPreMarket : TradeCoordinatorFunctionBase
    {
        private readonly ExitLimitMonitorService _exitLimitMonitorService;

        public ExitLimitMonitorFunctionEquitiesPreMarket(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ExitLimitMonitorOptions> exitLimitMonitorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(ExitLimitMonitorFunctionEquitiesPreMarket))
        {
            _exitLimitMonitorService = new ExitLimitMonitorService(tradeStationApiClient, _tokenService, systemOptions, exitLimitMonitorOptions,
                tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("ExitLimitMonitorFunction_Equities_PreMarket")]
        public async Task RunAsync([TimerTrigger(CronSchedules.ExitLimitMonitorEquitiesPreMarket)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrFullHoliday())
            {
                _logger.LogInformation($"[{nameof(ExitLimitMonitorFunctionEquitiesPreMarket)}] Exit monitor function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            _logger.LogInformation($"[{nameof(ExitLimitMonitorFunctionEquitiesPreMarket)}] Exit limit monitor function executed at {DateTime.Now}");

            await _exitLimitMonitorService.RunAsync(TradeAssetType.Equity, true, CancellationToken.None);            
            await _exitLimitMonitorService.RunAsync(TradeAssetType.Option, false , CancellationToken.None);
        }
    }
}
