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
    public class TradeCoordinatorServiceHost : TradingServiceHostBase, IServiceOptions<TradeCoordinatorOptions>
    {
        private readonly TradeCoordinatorService _tradeCoordinatorService;
        private readonly TimedExitServiceHost _timedExitService;
        private readonly BarChartImportServiceHost _barChartImportService;
        private readonly OrderMatrixServiceHost _orderMatrixService;
        private readonly ExitLimitMonitorServiceHost _exitLimitMonitorService;
        private readonly OrderHistoryArchiveServiceHost _orderHistoryArchiveService;
        private readonly ILogger<TradeCoordinatorServiceHost> _logger;                   

        public TradeCoordinatorServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            IEarningsCalendarClient earningsCalendarClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<TimedExitOptions> timedExitOptions,
            IOptions<BarChartImportOptions> barChartImportOptions,
            IOptions<OrderMatrixOptions> orderMatrixOptions,
            IOptions<ExitLimitMonitorOptions> exitLimitMonitorOptions,
            IOptions<OrderHistoryArchiveOptions> orderHistoryArchiveOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions, 
                  tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _tradeCoordinatorService = new TradeCoordinatorService(tradeStationApiClient, earningsCalendarClient, 
                tokenService, systemOptions, tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);

            _timedExitService = new TimedExitServiceHost(tradeStationApiClient, tokenService, systemOptions, timedExitOptions, 
                tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);

            _barChartImportService = new BarChartImportServiceHost(tradeStationApiClient, tokenService, systemOptions,
               tradeStationApiOptions, tradeCoordinatorOptions, barChartImportOptions, connectionStrings, loggerFactory, cancellationToken);

            _orderMatrixService = new OrderMatrixServiceHost(tradeStationApiClient, tokenService, systemOptions,
               tradeStationApiOptions, tradeCoordinatorOptions, orderMatrixOptions, connectionStrings, loggerFactory, cancellationToken);

            _exitLimitMonitorService = new ExitLimitMonitorServiceHost(tradeStationApiClient, tokenService, systemOptions, exitLimitMonitorOptions,
               tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);

            _orderHistoryArchiveService = new OrderHistoryArchiveServiceHost(tradeStationApiClient, tokenService, systemOptions, orderHistoryArchiveOptions,
               tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);

            _logger = loggerFactory?.CreateLogger<TradeCoordinatorServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            this.Name = "Trade Coordinator Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromMinutes(1);
            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(5);
            this.ShutdownWaitTime = TimeSpan.FromMinutes(1);
        }

        public TradeCoordinatorOptions Options => _tradeCoordinatorOptions;

        protected override void OnStarting()
        {
            (_tokenService as TokenServiceHost).Start();
            if (_barChartImportService.Options.Enabled)
            {
                _barChartImportService.Start();
            }
            if (_timedExitService.Options.Enabled)
            {
                _timedExitService.Start();
            }
            if (_orderMatrixService.Options.Enabled)
            {
                _orderMatrixService.Start();
            }
            if (_exitLimitMonitorService.Options.Enabled)
            {
                _exitLimitMonitorService.Start();
            }
            if (_orderHistoryArchiveService.Options.Enabled)
            {
                _orderHistoryArchiveService.Start();
            }
            base.OnStarting();
        }

        protected override void OnStopping()
        {
            try
            {
                if (_orderHistoryArchiveService.Options.Enabled)
                {
                    _orderHistoryArchiveService.Stop();
                }
                if (_exitLimitMonitorService.Options.Enabled)
                {
                    _exitLimitMonitorService.Stop();
                }
                if (_orderMatrixService.Options.Enabled)
                {
                    _orderMatrixService.Stop();
                }
                if (_timedExitService.Options.Enabled)
                {
                    _timedExitService.Stop();
                }
                if (_barChartImportService.Options.Enabled)
                {
                    _barChartImportService.Stop();
                }
                (_tokenService as TokenServiceHost).Stop();                
            }
            finally
            {
                base.OnStopping();
            }
        }

        public override async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            if (!Options.Enabled)
            {
                return;
            }            

            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(5); // reset normal check interval
            var assetTypeFilter = _systemOptions.DefaultAssetType;

            if (!_tradeCoordinatorOptions.DebugRunAnytime && !_tradeCoordinatorOptions.DebugCanRunOnce())
            {
                if (_tradeCoordinatorOptions.StartTimeEquities.HasValue && IsWithinStartWindow(_tradeCoordinatorOptions.StartTimeEquities.Value))
                {
                    assetTypeFilter = TradeAssetType.Equity;
                }
                else if (_tradeCoordinatorOptions.StartTimeFutures.HasValue && IsWithinStartWindow(_tradeCoordinatorOptions.StartTimeFutures.Value))
                {
                    assetTypeFilter = TradeAssetType.Future;                    
                }
                else
                {
                    if (DateTime.Now.Second > 57 || DateTime.Now.Second < 3)
                    {
                        // only log once per minute to reduce noise
                        _logger.LogInformation($"[{nameof(TradeCoordinatorServiceHost)}] Currently outside of trading window. No action taken.");
                    }
                    return;
                }
            }

            if (assetTypeFilter != TradeAssetType.Equity && assetTypeFilter != TradeAssetType.Future)
            {
                throw new Exception($"Invalid asset type: {assetTypeFilter}");
            }

            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(1); // increase wait time so the next cycle doesn't start again during the same minute window
            await _tradeCoordinatorService.RunAsync(assetTypeFilter, cancellationToken);
        }        
    }
}
