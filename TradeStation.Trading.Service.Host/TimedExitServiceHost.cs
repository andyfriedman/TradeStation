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
    public class TimedExitServiceHost : TradingServiceHostBase, IServiceOptions<TimedExitOptions>
    {
        private readonly TimedExitService _timedExitService;
        private readonly ILogger<TimedExitServiceHost> _logger;

        public TimedExitServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TimedExitOptions> timedExitOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions, 
                  tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _timedExitService = new TimedExitService(tradeStationApiClient, tokenService, systemOptions, timedExitOptions,
                tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);
            _logger = loggerFactory?.CreateLogger<TimedExitServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            this.Name = "Timed Exit Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromSeconds(30);
            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15);
            this.ShutdownWaitTime = TimeSpan.FromSeconds(30);
        }

        public TimedExitOptions Options => _timedExitService.Options;

        public override async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning($"[{nameof(TimedExitServiceHost)}] Task cancellation requested, exiting...");
                return;
            }

            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15); // reset normal check interval
            TradeAssetType assetTypeFilter = _systemOptions.DefaultAssetType;

            if (!Options.DebugRunAnytime && !Options.DebugCanRunOnce())
            {
                if (Options.StartTimeEquities.HasValue && IsWithinStartWindow(Options.StartTimeEquities.Value))
                {
                    assetTypeFilter = TradeAssetType.Equity;
                }
                else if (Options.StartTimeFutures.HasValue && IsWithinStartWindow(Options.StartTimeFutures.Value))
                {
                    assetTypeFilter = TradeAssetType.Future;
                }
                else
                {
                    if (DateTime.Now.Second > 52 || DateTime.Now.Second < 8)
                    {
                        // only log once per minute to reduce noise
                        _logger.LogInformation($"[{nameof(TimedExitServiceHost)}] Currently outside of trading window. No action taken.");
                    }
                    return;
                }
            }

            if (assetTypeFilter != TradeAssetType.Equity && assetTypeFilter != TradeAssetType.Future)
            {
                throw new Exception($"Invalid asset type: {assetTypeFilter}");
            }

            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(1); // increase wait time so the next cycle doesn't start again during the same minute window
            await _timedExitService.RunAsync(assetTypeFilter, cancellationToken);
        }
    }
}
