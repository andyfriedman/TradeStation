using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;

namespace TradeStation.Trading.Services
{
    public class OrderHistoryArchiveService : TradingServiceBase, IServiceOptions<OrderHistoryArchiveOptions>
    {
        private readonly OrderHistoryArchiveOptions _orderHistoryArchiveOptions;
        private readonly ILogger<OrderHistoryArchiveService> _logger;

        public OrderHistoryArchiveService(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<OrderHistoryArchiveOptions> orderHistoryArchiveOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(nameof(OrderHistoryArchiveService), tradeStationApiClient, tokenService, systemOptions,
                  tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _orderHistoryArchiveOptions = orderHistoryArchiveOptions?.Value ?? throw new ArgumentNullException(nameof(orderHistoryArchiveOptions));
            _logger = loggerFactory?.CreateLogger<OrderHistoryArchiveService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public OrderHistoryArchiveOptions Options => _orderHistoryArchiveOptions;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation($"[{nameof(OrderHistoryArchiveService)}] Archiving recent account orders for {_tradeStationApiOptions.AccountId}...");            

            const int maxAttempts = 3;
            int attempt;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var stopWatch = new Stopwatch();
                    stopWatch.Start();

                    var authToken = await GetAuthTokenAsync();                    
                    var accounts = await _tradeStationApiClient.GetAccountsAsync(authToken);

                    await ArchiveOrdersAsync(accounts, AccountType.Margin, authToken, cancellationToken);
                    await ArchiveOrdersAsync(accounts, AccountType.Futures, authToken, cancellationToken);

                    stopWatch.Stop();
                    var elapsed = stopWatch.Elapsed;

                    var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);
                    _logger.LogInformation($"[{nameof(OrderHistoryArchiveService)}] Successfully archived recent orders " +
                        $"for {_tradeStationApiOptions.AccountId}, elapsed time: {elapsedTime}");

                    return;
                }
                catch (AuthenticationException aex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError($"[{nameof(OrderHistoryArchiveService)}] Authentication error: {aex.Message}{retrying}", aex);
                }
                catch (TimeoutException tex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tex, $"[{nameof(OrderHistoryArchiveService)}] {tex.Message}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tce, $"[{nameof(OrderHistoryArchiveService)}] {tce.Message}{retrying}");
                }
                catch (Exception ex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(OrderHistoryArchiveService)}] Error: {ex.Message}{retrying}");
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(5000);
                }
            }

            if (attempt == maxAttempts)
            {
                _logger.LogCritical($"[{nameof(OrderHistoryArchiveService)}] Failed to run main order history archive loop after {attempt} attempts.");
            }
        }

        private async Task ArchiveOrdersAsync(IEnumerable<AccountResponse> accounts, AccountType accountType, string authToken, CancellationToken cancellationToken)
        {
            // get account
            var account = accounts?.FirstOrDefault(acct => acct.Type == accountType);
            if (account is null)
            {
                throw new Exception($"No valid {accountType} account found for {_tradeStationApiOptions.AccountId}");
            }

            // get all recent orders and add them to the order history table                
            var ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(Options.BusinessDaysInPast);
            var allOrders = await _tradeStationApiClient.GetAccountOrdersAsync(account, ordersFromDate, authToken);

            if (!allOrders.Any())
            {
                _logger.LogWarning($"[{nameof(OrderHistoryArchiveService)}] No orders found from {_tradeStationApiOptions.AccountId} {accountType} account since {ordersFromDate}.");
                return;
            }

            var earliestOrder = allOrders
                .Where(order => order.FilledCanceled.HasValue)
                .OrderBy(order => order.FilledCanceled)
                .First();

            _logger.LogInformation($"[{nameof(OrderHistoryArchiveService)}] Found {allOrders.Count} orders from " +
                $"{_tradeStationApiOptions.AccountId} {accountType} account since {earliestOrder.FilledCanceled.Value}, query start date: {ordersFromDate.ToShortDateString()}");

            await _tradeCoordinatorRepository.InsertAccountOrdersAsync(_tradeStationApiOptions.AccountId, allOrders, cancellationToken);
        }
    }
}
