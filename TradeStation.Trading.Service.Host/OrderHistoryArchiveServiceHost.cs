using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Options;

namespace TradeStation.Trading.Service.Host
{
    public class OrderHistoryArchiveServiceHost : TradingServiceHostBase, IServiceOptions<OrderHistoryArchiveOptions>
    {
        private readonly OrderHistoryArchiveService _orderHistorArchiveService;
        private readonly ILogger<OrderHistoryArchiveServiceHost> _logger;

        public OrderHistoryArchiveServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<OrderHistoryArchiveOptions> orderHistoryArchiveOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions, 
                  tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _orderHistorArchiveService = new OrderHistoryArchiveService(tradeStationApiClient, tokenService, systemOptions,
                orderHistoryArchiveOptions, tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken);
            _logger = loggerFactory?.CreateLogger<OrderHistoryArchiveServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            this.Name = "Order History Archive Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromSeconds(30);
            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(1);
            this.ShutdownWaitTime = TimeSpan.FromSeconds(30);
        }

        public OrderHistoryArchiveOptions Options => _orderHistorArchiveService.Options;

        public override async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning($"[{nameof(OrderHistoryArchiveServiceHost)}] Task cancellation requested, exiting...");
                return;
            }

            if (!Options.DebugRunAnytime && !Options.DebugCanRunOnce())
            {
                if (!Options.StartTime.HasValue)
                {
                    _logger.LogInformation($"[{nameof(OrderHistoryArchiveServiceHost)}] Service has no configured start time. No action taken.");
                    return;
                }    
                else if (!IsWithinStartWindow(Options.StartTime.Value))
                {                    
                    _logger.LogInformation($"[{nameof(OrderHistoryArchiveServiceHost)}] Currently outside of archive window. No action taken.");
                    return;
                }
            }

            await _orderHistorArchiveService.RunAsync(cancellationToken);
        }
    }
}
