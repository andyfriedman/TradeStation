using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Functions.Functions
{
    public class OrderHistoryArchiveFunction : TradeCoordinatorFunctionBase
    {
        private readonly OrderHistoryArchiveService _orderHistoryArchiveService;

        public OrderHistoryArchiveFunction(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<OrderHistoryArchiveOptions> orderHistoryArchiveOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory)
            : base(tradeStationApiClient, tokenStore, systemOptions, tradeStationApiOptions,
                  tradeCoordinatorOptions, connectionStrings, appInsightsOptions, loggerFactory, 
                  typeof(OrderHistoryArchiveFunction))
        {
            _orderHistoryArchiveService = new OrderHistoryArchiveService(tradeStationApiClient, _tokenService, systemOptions, orderHistoryArchiveOptions,
                tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, _loggerFactory, CancellationToken.None);
        }

        [FunctionName(nameof(OrderHistoryArchiveFunction))]
        public async Task RunAsync([TimerTrigger(CronSchedules.OrderHistoryArchive)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrAnyHoliday())
            {
                _logger.LogInformation($"[{nameof(OrderHistoryArchiveFunction)}] Order history archive function executed at {DateTime.Now} but not processing because it's a weekend or holiday.");
                return;
            }

            _logger.LogInformation($"[{nameof(OrderHistoryArchiveFunction)}] Order history archive function executed at {DateTime.Now}");
            await _orderHistoryArchiveService.RunAsync(CancellationToken.None);
        }
    }
}
