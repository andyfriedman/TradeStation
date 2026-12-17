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

namespace TradeStation.Trading.Service.Functions.Functions.BarChartImporter
{
    public class BarChartImportFunctionFutures : TradeCoordinatorFunctionBase
    {
        private readonly BarChartImportService _barChartImportService;

        public BarChartImportFunctionFutures(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<BarChartImportOptions> barChartImportOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(BarChartImportFunctionFutures))
        {
            _barChartImportService = new BarChartImportService(tradeStationApiClient, _tokenService, systemOptions, tradeStationApiOptions,
                tradeCoordinatorOptions, barChartImportOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("BarChartImportFunction_Futures")]
        public async Task RunAsync([TimerTrigger(CronSchedules.BarchartImportFutures)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrAnyHoliday())
            {
                _logger.LogInformation($"[{nameof(BarChartImportFunctionFutures)}] Bar chart function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            _logger.LogInformation($"[{nameof(BarChartImportFunctionFutures)}] Bar chart import function executed at {DateTime.Now}");
            await _barChartImportService.RunAsync(TradeAssetType.Future, CancellationToken.None);
        }
    }
}
