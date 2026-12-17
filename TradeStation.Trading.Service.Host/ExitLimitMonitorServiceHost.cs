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
    public class ExitLimitMonitorServiceHost : TradingServiceHostBase, IServiceOptions<ExitLimitMonitorOptions>
    {
        private readonly ExitLimitMonitorService _exitLimitMonitorService;
        private readonly ILogger<ExitLimitMonitorServiceHost> _logger;

        public ExitLimitMonitorServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<ExitLimitMonitorOptions> exitLimitMonitorOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions, 
                  tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _exitLimitMonitorService = new ExitLimitMonitorService(tradeStationApiClient, tokenService, systemOptions,
                exitLimitMonitorOptions, tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);
            _logger = loggerFactory?.CreateLogger<ExitLimitMonitorServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            this.Name = "Exit Limit Monitor Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromSeconds(30);
            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15);
            this.ShutdownWaitTime = TimeSpan.FromSeconds(30);
        }

        public ExitLimitMonitorOptions Options => _exitLimitMonitorService.Options;

        public override async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning($"[{nameof(ExitLimitMonitorServiceHost)}] Task cancellation requested, exiting...");
                return;
            }

            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15); // reset normal check interval
            TradeAssetType assetTypeFilter = _systemOptions.DefaultAssetType;
            bool moveStopLimitsEnabled = false;

            if (!Options.DebugRunAnytime && !Options.DebugCanRunOnce())
            {
                if (Options.StartTimeEquities.HasValue && IsWithinStartWindow(Options.StartTimeEquities.Value))
                {
                    assetTypeFilter = TradeAssetType.Equity;
                    moveStopLimitsEnabled = true;
                }
                else if (Options.StartTimeFutures.HasValue && IsWithinStartWindow(Options.StartTimeFutures.Value))
                {
                    assetTypeFilter = TradeAssetType.Future;
                    moveStopLimitsEnabled = false;
                }
                else
                {
                    if (DateTime.Now.Second > 52 || DateTime.Now.Second < 8)
                    {
                        // only log once per minute to reduce noise
                        _logger.LogInformation($"[{nameof(ExitLimitMonitorServiceHost)}] Currently outside of trading window. No action taken.");
                    }
                    return;
                }
            }

            if (assetTypeFilter != TradeAssetType.Equity && assetTypeFilter != TradeAssetType.Future)
            {
                throw new Exception($"Invalid asset type: {assetTypeFilter}");
            }

            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(1); // increase wait time so the next cycle doesn't start again during the same minute window
            await _exitLimitMonitorService.RunAsync(assetTypeFilter, moveStopLimitsEnabled, cancellationToken);
        }
    }
}
