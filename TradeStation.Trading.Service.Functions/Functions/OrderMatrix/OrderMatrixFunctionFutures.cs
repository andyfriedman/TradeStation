using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Functions.Functions.OrderMatrix
{
    public class OrderMatrixFunctionFutures : TradeCoordinatorFunctionBase
    {
        private readonly OrderMatrixService _orderMatrixService;

        public OrderMatrixFunctionFutures(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<OrderMatrixOptions> orderMatrixOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(OrderMatrixFunctionFutures))
        {
            _orderMatrixService = new OrderMatrixService(tradeStationApiClient, _tokenService, systemOptions, tradeStationApiOptions,
                tradeCoordinatorOptions, orderMatrixOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName("OrderMatrixFunction_Futures")]
        public void Run([TimerTrigger(CronSchedules.OrderMatrixFutures)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrAnyHoliday())
            {
                _logger.LogInformation($"[{nameof(OrderMatrixFunctionFutures)}] Order matrix function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            _logger.LogInformation($"[{nameof(OrderMatrixFunctionFutures)}] Order matrix function executed at {DateTime.Now}");
            _orderMatrixService.Run(TradeAssetType.Future);
        }
    }
}
