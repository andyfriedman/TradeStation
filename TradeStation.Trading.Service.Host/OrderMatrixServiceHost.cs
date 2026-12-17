using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Common.Threading;

namespace TradeStation.Trading.Service.Host
{
    public class OrderMatrixServiceHost : DynamicTimedMethod, IServiceOptions<OrderMatrixOptions>
    {
        private readonly OrderMatrixService _orderMatrixService;
        private readonly ILogger<OrderMatrixServiceHost> _logger;        

        public OrderMatrixServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<OrderMatrixOptions> orderMatrixOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(DynamicTimedMethodType.DedicatedThread)
        {
            _orderMatrixService = new OrderMatrixService(tradeStationApiClient, tokenService, systemOptions, tradeStationApiOptions,
                tradeCoordinatorOptions, orderMatrixOptions, connectionStrings, loggerFactory, cancellationToken);
            _logger = loggerFactory?.CreateLogger<OrderMatrixServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            this.Name = "Order Matrix Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromMinutes(5);
            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15);
            this.ShutdownWaitTime = TimeSpan.FromMinutes(5);
        }

        public OrderMatrixOptions Options => _orderMatrixService.Options;

        protected override void OnStarting()
        {
            _logger.LogInformation($"[{nameof(OrderMatrixServiceHost)}] Service starting...");
            base.OnStarting();
        }

        protected override void OnStopping()
        {
            _logger.LogInformation($"[{nameof(OrderMatrixServiceHost)}] Service stopping...");
            base.OnStopping();
        }

        protected override void OnAbort(Exception ex)
        {
            _logger.LogError(ex, $"[{nameof(OrderMatrixServiceHost)}] Aborted: {ex.Message}");
        }

        protected override void OnException(Exception ex)
        {
            _logger.LogError(ex, $"[{nameof(OrderMatrixServiceHost)}] Error: {ex.Message}");
        }

        public override void DoWork()
        {
            this.WorkerThreadWaitTime = TimeSpan.FromSeconds(15); // reset normal check interval

            if (!TradingServiceHostBase.IsWithinAnyStartWindow(Options.StartTimes) && 
                !Options.DebugRunAnytime && !Options.DebugCanRunOnce())
            {
                if (DateTime.Now.Second > 52 || DateTime.Now.Second < 8)
                {
                    // only log once per minute to reduce noise
                    _logger.LogInformation($"[{nameof(OrderMatrixServiceHost)}] Currently outside of order matrix window. No action taken.");
                }
                return;
            }

            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(1); // increase wait time so the next cycle doesn't start again during the same minute window
            _orderMatrixService.Run(TradeAssetType.None);
        }       
    }
}
