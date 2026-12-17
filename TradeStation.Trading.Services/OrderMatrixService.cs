using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.TradeLogic;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;

namespace TradeStation.Trading.Services
{
    public class OrderMatrixService : TradingServiceBase, IServiceOptions<OrderMatrixOptions>
    {
        private readonly OrderMatrixOptions _orderMatrixOptions;
        private readonly ILogger<OrderMatrixService> _logger;
        private readonly OrderMatrix _orderMatrix;
        private TradeAssetType _assetTypeFilter;

        public OrderMatrixService(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<OrderMatrixOptions> orderMatrixOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(nameof(OrderMatrixService), tradeStationApiClient, tokenService, systemOptions,
                  tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _orderMatrixOptions = orderMatrixOptions?.Value ?? throw new ArgumentNullException(nameof(orderMatrixOptions));
            _orderMatrix = new OrderMatrix(_connectionStrings.LocalTradingDatabase, 
                _connectionStrings.TradeStationDatabase, _tradeStationApiOptions.IsSimAccount);
            _logger = loggerFactory?.CreateLogger<OrderMatrixService>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            InitializeEventHandlers();
        }

        public OrderMatrixOptions Options => _orderMatrixOptions;

        public void Run(TradeAssetType assetTypeFilter)
        {
            _logger.LogInformation($"[{nameof(OrderMatrixService)}] Starting order matrix for {assetTypeFilter} symbols...");
            _assetTypeFilter = assetTypeFilter;

            var stopWatch = new Stopwatch();
            stopWatch.Start();

            const int maxAttempts = 3;
            int attempt;
            var success = false;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    success = _orderMatrix.SymbolLoop(assetTypeFilter);                    
                    break;
                }
                catch (TaskCanceledException tce)
                {
                    _lastException = tce;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tce, $"[{nameof(OrderMatrixService)}] {tce.Message}{retrying}"); 
                }
                catch (Exception ex)
                {
                    _lastException = ex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(OrderMatrixService)}] Error: {ex.Message}{retrying}");                    
                }

                if (attempt < maxAttempts)
                {
                    Thread.Sleep(500);
                }
            }

            stopWatch.Stop();
            var elapsed = stopWatch.Elapsed;

            var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);
            _logger.LogInformation($"[{nameof(OrderMatrixService)}] Order matrix for {assetTypeFilter} symbols finished, elapsed time: {elapsedTime}");

            if (!success)
            {
                // should only reach here if everything failed
                SendFailureAlert($"Critical failure, no {assetTypeFilter} symbols processed.");
            }
        }
        
        private void InitializeEventHandlers()
        {
            _orderMatrix.Progress += (sender, args) =>
            {
                _logger.LogInformation($"[{nameof(OrderMatrixService)}] Processing {args.Symbol}, {args.CurrentRecord} of {args.TotalRecords} {_assetTypeFilter} symbols...");
            };

            _orderMatrix.ProcessingComplete += (sender, args) =>
            {
                _logger.LogInformation($"[{nameof(OrderMatrixService)}] Finished. Processed a total of {args.TotalRecords} {_assetTypeFilter} symbols, {args.Failures} failures.");
            };

            _orderMatrix.ProcessingError += (sender, args) =>
            {
                if (args.Exception != null)
                {
                    _lastException = args.Exception;
                    _logger.LogError(args.Exception, $"[{nameof(OrderMatrixService)}] {args.Message}.");
                }
                else
                {
                    _lastException = new Exception(args.Message);
                    _logger.LogError($"[{nameof(OrderMatrixService)}] Processing error: {args.Message}.");
                }
            };
        }
    }
}
