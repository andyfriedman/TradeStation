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
    public class ExitLimitMonitorFunctionEquitiesPostMarket : TradeCoordinatorFunctionBase
    {
        private readonly ExitLimitMonitorService _exitLimitMonitorService;

        public ExitLimitMonitorFunctionEquitiesPostMarket(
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
                  typeof(ExitLimitMonitorFunctionEquitiesPostMarket))
        {
            _exitLimitMonitorService = new ExitLimitMonitorService(tradeStationApiClient, _tokenService, systemOptions, exitLimitMonitorOptions,
                tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("ExitLimitMonitorFunction_Equities_PostMarket")]
        public async Task RunAsync([TimerTrigger(CronSchedules.ExitLimitMonitorEquitiesPostMarket)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrFullHoliday())
            {
                _logger.LogInformation($"[{nameof(ExitLimitMonitorFunctionEquitiesPostMarket)}] Exit monitor function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            _logger.LogInformation($"[{nameof(ExitLimitMonitorFunctionEquitiesPostMarket)}] Exit limit monitor function executed at {DateTime.Now}");

            await _exitLimitMonitorService.RunAsync(TradeAssetType.Equity, false, CancellationToken.None);            
            await _exitLimitMonitorService.RunAsync(TradeAssetType.Option, false , CancellationToken.None);
        }
    }
}
