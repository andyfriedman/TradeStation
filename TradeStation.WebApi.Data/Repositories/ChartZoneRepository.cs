using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.WebApi.Data.Repositories
{
    public class ChartZoneRepository
    {
        private readonly string _connectionString;
        private readonly string _orderSentColumn;
        private readonly string _confirmationEntrySentColumn;
        private readonly bool _isSimAccount;

        private readonly ILogger<ChartZoneRepository> _logger;

        public ChartZoneRepository(
            string connectionString,
            TradeStationApiClientOptions tradeStationApiOptions,
            ILogger<ChartZoneRepository> logger)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));

            _isSimAccount = tradeStationApiOptions?.IsSimAccount ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _orderSentColumn = _isSimAccount ? "OrderSent_Sim" : "OrderSent";
            _confirmationEntrySentColumn = _isSimAccount ? "ConfirmationEntrySent_Sim" : "ConfirmationEntrySent";

            _logger = logger;
        }

#pragma warning disable CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        public async IAsyncEnumerable<ChartZone> GetActiveChartZonesAsync(string userId)
#pragma warning restore CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        {
            var sqlQuery =
$@"SELECT cz.[Id]
    ,cz.[UserId]
    ,cz.[Symbol]
    ,[Active]
    ,[BuyZoneProximal]
    ,[BuyZoneDistal]
    ,[SellZoneProximal]
    ,[SellZoneDistal]
    ,[ConfirmationEntry]
    ,[OverrideRewardRisk]
    ,[{_orderSentColumn}]
    ,[{_confirmationEntrySentColumn}]
    ,[LastZoneAlert]
    ,[LastFilledDate]
    ,cz.[LastUpdated]
FROM [dbo].[ChartZones] cz
INNER JOIN [dbo].[ChartZoneStatus] czs
    ON cz.UserId = czs.UserId
    AND UPPER(cz.Symbol) = UPPER(czs.Symbol)
WHERE cz.[UserId] = '{userId}'
AND [Active] = 1";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var symbol = reader.GetString(2).ToUpper();

                            var confirmationEntry = TradeType.None;
                            if (!_isSimAccount) // if sim don't use confirmation entries, just make the trades
                            {
                                var confirmationEntryValue = await reader.IsDBNullAsync(8) ? null : reader.GetString(8);
                                if (!string.IsNullOrWhiteSpace(confirmationEntryValue) && !Enum.TryParse(confirmationEntryValue, true, out confirmationEntry))
                                {
                                    _logger.LogError($"[{nameof(ChartZoneRepository)}] Failed to parse [ConfirmationEntry] value for {symbol}: {confirmationEntryValue}");
                                    continue;
                                }
                            }

                            var overrideRewardRisk = TradeType.None;
                            var overrideRewardRiskValue = await reader.IsDBNullAsync(9) ? null : reader.GetString(9);
                            if (!string.IsNullOrWhiteSpace(overrideRewardRiskValue) && !Enum.TryParse(overrideRewardRiskValue, true, out overrideRewardRisk))
                            {
                                _logger.LogError($"[{nameof(ChartZoneRepository)}] Failed to parse [OverrideRewardRisk] value for {symbol}: {overrideRewardRiskValue}");
                                continue;
                            }

                            yield return new ChartZone
                            {
                                Id = reader.GetInt32(0),
                                UserId = reader.GetString(1),
                                Symbol = symbol,
                                Active = reader.GetBoolean(3),
                                BuyZoneProximal = reader.GetSqlMoney(4).ToDouble(),
                                BuyZoneDistal = reader.GetSqlMoney(5).ToDouble(),
                                SellZoneProximal = reader.GetSqlMoney(6).ToDouble(),
                                SellZoneDistal = reader.GetSqlMoney(7).ToDouble(),
                                ConfirmationEntry = confirmationEntry,
                                OverrideRewardRisk = overrideRewardRisk,
                                OrderSent = (TradeType)reader.GetInt32(10),
                                ConfirmationEntrySent = (TradeType)reader.GetInt32(11),
                                LastZoneAlert = await reader.IsDBNullAsync(12) ? (DateTimeOffset?)null : reader.GetDateTimeOffset(12),
                                LastFilledDate = await reader.IsDBNullAsync(13) ? (DateTimeOffset?)null : reader.GetDateTimeOffset(13),
                                LastUpdated = await reader.IsDBNullAsync(14) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(14)
                            };
                        }
                    }
                }
            }
        }
        
        public async Task AddOrUpdateOrderSentAsync(ChartZone chartZone)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (string.IsNullOrEmpty(chartZone.Symbol))
            {
                throw new ArgumentNullException(nameof(chartZone.Symbol));
            }
            if (string.IsNullOrEmpty(chartZone.UserId))
            {
                throw new ArgumentNullException(nameof(chartZone.UserId));
            }

            var sqlAddUpdate =
@$"IF EXISTS (SELECT [Id] FROM [ChartZoneStatus] WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = '{chartZone.Symbol.ToUpper()}')
BEGIN
    UPDATE [ChartZoneStatus]
    SET [{_orderSentColumn}] = {(int)chartZone.OrderSent}
    WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = '{chartZone.Symbol.ToUpper()}'  
END
ELSE
BEGIN
    INSERT INTO [ChartZoneStatus] ([UserId], [Symbol], [{_orderSentColumn}])
    VALUES ('{chartZone.UserId}', '{chartZone.Symbol.ToUpper()}', {(int)chartZone.OrderSent})
END";            

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlAddUpdate, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task AddOrUpdateConfirmationEntrySentAsync(ChartZone chartZone)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (string.IsNullOrEmpty(chartZone.Symbol))
            {
                throw new ArgumentNullException(nameof(chartZone.Symbol));
            }
            if (string.IsNullOrEmpty(chartZone.UserId))
            {
                throw new ArgumentNullException(nameof(chartZone.UserId));
            }

            var sqlUpdate =
@$"IF EXISTS (SELECT [Id] FROM [ChartZoneStatus] WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = '{chartZone.Symbol.ToUpper()}')
BEGIN
    UPDATE [ChartZoneStatus]
    SET [{_confirmationEntrySentColumn}] = {(int)chartZone.ConfirmationEntrySent}
    WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = '{chartZone.Symbol.ToUpper()}'  
END
ELSE
BEGIN
    INSERT INTO [ChartZoneStatus] ([UserId], [Symbol], [{_confirmationEntrySentColumn}])
    VALUES ('{chartZone.UserId}', '{chartZone.Symbol.ToUpper()}', {(int)chartZone.ConfirmationEntrySent})
END";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlUpdate, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task UpdateActiveStatusAsync(ChartZone chartZone)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (string.IsNullOrEmpty(chartZone.Symbol))
            {
                throw new ArgumentNullException(nameof(chartZone.Symbol));
            }
            if (string.IsNullOrEmpty(chartZone.UserId))
            {
                throw new ArgumentNullException(nameof(chartZone.UserId));
            }

            var activeBit = chartZone.Active ? 1 : 0;
            var sqlUpdate =
@$"UPDATE [ChartZones]
SET [Active] = {activeBit}
WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = '{chartZone.Symbol.ToUpper()}'";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlUpdate, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task UpdateLastZoneAlertAsync(ChartZone chartZone)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (string.IsNullOrEmpty(chartZone.Symbol))
            {
                throw new ArgumentNullException(nameof(chartZone.Symbol));
            }
            if (string.IsNullOrEmpty(chartZone.UserId))
            {
                throw new ArgumentNullException(nameof(chartZone.UserId));
            }

            var sqlUpdate =
@$"UPDATE [ChartZoneStatus]
SET [LastZoneAlert] = GETUTCDATE()
WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = '{chartZone.Symbol.ToUpper()}'";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlUpdate, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task UpdateLastFilledDateAsync(ChartZone chartZone, DateTime? filledDate)
        {
            if (chartZone is null)
            {
                throw new ArgumentNullException(nameof(chartZone));
            }
            if (string.IsNullOrEmpty(chartZone.Symbol))
            {
                throw new ArgumentNullException(nameof(chartZone.Symbol));
            }
            if (string.IsNullOrEmpty(chartZone.UserId))
            {
                throw new ArgumentNullException(nameof(chartZone.UserId));
            }

            var lastFilledDateValue = filledDate.HasValue ? $"TODATETIMEOFFSET('{filledDate.Value}', 0)" : "NULL";

            var sqlUpdate =
$@"UPDATE [ChartZoneStatus]
SET [LastFilledDate] = {lastFilledDateValue}
WHERE [UserId] = '{chartZone.UserId}' AND UPPER([Symbol]) = UPPER('{chartZone.Symbol}')";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlUpdate, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task AddFearGreedIndexAsync(int fearGreedIndex)
        {
            var sqlInsert = $"INSERT INTO [FearGreedIndex] ([Index]) VALUES ({fearGreedIndex})";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlInsert, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }
    }
}
