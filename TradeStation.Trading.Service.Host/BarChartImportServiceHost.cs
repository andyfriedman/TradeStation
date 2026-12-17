using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;

namespace TradeStation.Trading.Service.Host
{
    public class BarChartImportServiceHost : TradingServiceHostBase, IServiceOptions<BarChartImportOptions>
    {
        private readonly BarChartImportService _barChartImportService;
        private readonly ILogger<BarChartImportServiceHost> _logger;

        public BarChartImportServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<BarChartImportOptions> barChartImportOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions, 
                  tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _barChartImportService = new BarChartImportService(tradeStationApiClient, tokenService, systemOptions, 
                tradeStationApiOptions, tradeCoordinatorOptions, barChartImportOptions, connectionStrings, loggerFactory, cancellationToken);
            _logger = loggerFactory?.CreateLogger<BarChartImportServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            this.Name = "Bar Chart Import Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromMinutes(1);
            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15);
            this.ShutdownWaitTime = TimeSpan.FromMinutes(1);
        }

        public BarChartImportOptions Options => _barChartImportService.Options;

        public override async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning($"[{nameof(BarChartImportServiceHost)}] Task cancellation requested, exiting...");
                return;
            }

            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15); // reset normal check interval

            if (!IsWithinAnyStartWindow(Options.ImportTimes) && !Options.DebugRunAnytime && !Options.DebugCanRunOnce())
            {
                if (DateTime.Now.Second > 52 || DateTime.Now.Second < 8)
                {
                    // only log once per minute to reduce noise
                    _logger.LogInformation($"[{nameof(BarChartImportServiceHost)}] Currently outside of importing window. No action taken.");
                }
                return;
            }
            
            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(1); // increase wait time so the next cycle doesn't start again during the same minute window
            await _barChartImportService.RunAsync(TradeAssetType.None, cancellationToken);
        }        
    }
}
