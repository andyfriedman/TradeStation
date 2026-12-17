using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.Trading.Service.Data.Repositories
{
    public class TradeCoordinatorRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<TradeCoordinatorRepository> _logger;

        private const string SimSuffix = "_Sim";
        private readonly bool _isSimAccount;
        private readonly string _tradeCoordinatorTable;
        private readonly string _orderStatusTable;
        private readonly string _tradeDetailTable;
        private readonly string _tsChartTable;

        public TradeCoordinatorRepository(
            string connectionString,
            TradeStationApiClientOptions tradeStationApiOptions,
            ILogger<TradeCoordinatorRepository> logger)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));

            _isSimAccount = tradeStationApiOptions?.IsSimAccount ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tradeCoordinatorTable = "TradeCoordinator" + (_isSimAccount ? SimSuffix : string.Empty);
            _orderStatusTable = "OrderStatus" + (_isSimAccount ? SimSuffix : string.Empty);
            _tradeDetailTable = "TradeDetail" + (_isSimAccount ? SimSuffix : string.Empty);
            _tsChartTable = "TSchart" + (_isSimAccount ? SimSuffix : string.Empty);

            _logger = logger;
        }

#pragma warning disable CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        public async IAsyncEnumerable<TradeCoordinatorItem> GetAllTradeCoordinatorItemsAsync(TradeAssetType assetType, CancellationToken cancellationToken)
#pragma warning restore CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        {
            string assetTypeQueryFilter;
            switch (assetType)
            {
                case TradeAssetType.Equity:
                case TradeAssetType.EquityOTC:
                case TradeAssetType.Option:
                    assetTypeQueryFilter = $"WHERE [AssetType] IN ('{TradeAssetType.Equity}', '{TradeAssetType.EquityOTC}', '{TradeAssetType.Option}')";
                    break;
                case TradeAssetType.Future:
                    assetTypeQueryFilter = $"WHERE [AssetType] = '{TradeAssetType.Future}'";
                    break;
                default:
                    assetTypeQueryFilter = string.Empty;
                    break;
            }

            var sqlQuery =
$@"SELECT [Id]
    ,[Symbol]
    ,[EntryUpper]
    ,[EntryLower]
    ,[AssetType]
    ,[OrderType]
    ,[Opportunity]
    ,[Active]
    ,[TimedExitDays]
    ,[LastUpdated] 
FROM [{_tradeCoordinatorTable}]
{assetTypeQueryFilter}
ORDER BY [Symbol]";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            yield return new TradeCoordinatorItem
                            {
                                Id = reader.GetInt32(0),
                                Symbol = reader.GetString(1),
                                EntryUpper = reader.GetSqlDecimal(2).ToDouble(),
                                EntryLower = reader.GetSqlDecimal(3).ToDouble(),
                                AssetType = EnumEx.Parse<TradeAssetType>(reader.GetString(4), true),
                                OrderType = EnumEx.Parse<TradeOrderType>(reader.GetString(5), true),
                                Opportunity = await reader.IsDBNullAsync(6, cancellationToken) ? null : (int?)reader.GetInt32(6),
                                Active = reader.GetBoolean(7),
                                TimedExitDays = reader.GetInt32(8),
                                LastUpdated = await reader.IsDBNullAsync(9, cancellationToken) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(9)
                            };
                        }
                    }
                }
            }
        }

#pragma warning disable CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        public async IAsyncEnumerable<TradeCoordinatorItem> GetTimedExitTradeCoordinatorItemsAsync(string userId, TradeAssetType assetType, CancellationToken cancellationToken)
#pragma warning restore CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        {
            var sqlOrderStatusQuery =
$@"SELECT [Symbol], [UserId], [LastFilledDate]
FROM [dbo].[{_orderStatusTable}]
WHERE [UserId] = '{userId}'";

            var orderStatusTradeCoordinatorItems = new List<TradeCoordinatorItem>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlOrderStatusQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            orderStatusTradeCoordinatorItems.Add(new TradeCoordinatorItem
                            {
                                Symbol = reader.GetString(0),
                                UserId = reader.GetString(1),
                                LastFilledDate = await reader.IsDBNullAsync(2, cancellationToken) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(2),
                            });
                        }
                    }
                }
            }

            var sqlTradeCoordinatorQuery =
$@"SELECT [Id]
    ,[Symbol]
    ,[EntryUpper]
    ,[EntryLower]
    ,[AssetType]
    ,[OrderType]
    ,[Opportunity]
    ,[Active]
    ,[TimedExitDays]
    ,[LastUpdated] 
FROM [{_tradeCoordinatorTable}]
WHERE [AssetType] = '{assetType}'
AND [TimedExitDays] > 0";

            var tradeCoordinatorItems = new List<TradeCoordinatorItem>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlTradeCoordinatorQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            tradeCoordinatorItems.Add(new TradeCoordinatorItem
                            {
                                Id = reader.GetInt32(0),
                                Symbol = reader.GetString(1),
                                EntryUpper = reader.GetSqlDecimal(2).ToDouble(),
                                EntryLower = reader.GetSqlDecimal(3).ToDouble(),
                                AssetType = EnumEx.Parse<TradeAssetType>(reader.GetString(4), true),
                                OrderType = EnumEx.Parse<TradeOrderType>(reader.GetString(5), true),
                                Opportunity = await reader.IsDBNullAsync(6, cancellationToken) ? null : (int?)reader.GetInt32(6),
                                Active = reader.GetBoolean(7),
                                TimedExitDays = reader.GetInt32(8),
                                LastUpdated = await reader.IsDBNullAsync(9, cancellationToken) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(9)
                            });
                        }
                    }
                }
            }

            foreach (var tradeCoordinatorItem in tradeCoordinatorItems)
            {
                var orderStatusTradeCoordinatorItem = orderStatusTradeCoordinatorItems.SingleOrDefault(tci =>
                    tci.Symbol.Equals(tradeCoordinatorItem.Symbol, StringComparison.InvariantCultureIgnoreCase));

                if (orderStatusTradeCoordinatorItem != null)
                {
                    tradeCoordinatorItem.UserId = userId;
                    tradeCoordinatorItem.LastFilledDate = orderStatusTradeCoordinatorItem.LastFilledDate;
                    yield return tradeCoordinatorItem;
                }
            }
        }

#pragma warning disable CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        public async IAsyncEnumerable<TradeCoordinatorItem> GetActiveTradeCoordinatorItemsAsync(
            TradeAssetType assetType, TradeOrderType? orderTypeFilter, CancellationToken cancellationToken)
#pragma warning restore CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        {
            var orderTypeQueryFilter = orderTypeFilter.HasValue ? $"= '{orderTypeFilter}'" : $"<> '{TradeOrderType.Hold}'";
            var sqlQuery =
$@"SELECT [Id]
    ,[Symbol]
    ,[EntryUpper]
    ,[EntryLower]
    ,[AssetType]
    ,[OrderType]    
    ,[Active]
    ,[TimedExitDays]
    ,[Opportunity]
    ,[MaxPositionDepth]
    ,[LastUpdated]
FROM [dbo].[{_tradeCoordinatorTable}]
WHERE [Active] = 1
AND [AssetType] = '{assetType}'
AND [OrderType] {orderTypeQueryFilter}
AND [ROIPercent] > 0";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            yield return new TradeCoordinatorItem
                            {
                                Id = reader.GetInt32(0),
                                Symbol = reader.GetString(1),
                                EntryUpper = reader.GetSqlDecimal(2).ToDouble(),
                                EntryLower = reader.GetSqlDecimal(3).ToDouble(),
                                AssetType = EnumEx.Parse<TradeAssetType>(reader.GetString(4), true),
                                OrderType = EnumEx.Parse<TradeOrderType>(reader.GetString(5), true),
                                Active = reader.GetBoolean(6),
                                TimedExitDays = reader.GetInt32(7),
                                Opportunity = await reader.IsDBNullAsync(8, cancellationToken) ? null : (int?)reader.GetInt32(8),
                                MaxPositionDepth = reader.GetInt32(9),
                                LastUpdated = await reader.IsDBNullAsync(10, cancellationToken) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(10)
                            };
                        }
                    }
                }
            }
        }

#pragma warning disable CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        public async IAsyncEnumerable<TradeCoordinatorItem> GetActiveUserTradeCoordinatorItemsAsync(
            string userId, TradeAssetType assetType, TradeOrderType? orderTypeFilter, CancellationToken cancellationToken)
#pragma warning restore CS8425 // Async-iterator member has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute, so the cancellation token parameter from the generated 'IAsyncEnumerable<>.GetAsyncEnumerator' will be unconsumed
        {
            if (string.IsNullOrEmpty(userId))
            {
                throw new ArgumentNullException(nameof(userId));
            }

            var orderStatusTradeCoordinatorItems = await GetOrderStatusTradeCoordinatorItemsAsync(userId, cancellationToken);
               
            // return the active symbols from the TradeCoordinator table where the user either:
            // a) never ordered that stock before, or b) their OrderExecuted flag for that stock is false.
            var activeTradeCoordinatorItems = GetActiveTradeCoordinatorItemsAsync(assetType, orderTypeFilter, cancellationToken);
            await foreach (var activeTradeCoordinatorItem in activeTradeCoordinatorItems)
            {
                var orderStatusTradeCoordinatorItem = orderStatusTradeCoordinatorItems.SingleOrDefault(tci => 
                    tci.Symbol.Equals(activeTradeCoordinatorItem.Symbol, StringComparison.InvariantCultureIgnoreCase));

                if (orderStatusTradeCoordinatorItem is null || !orderStatusTradeCoordinatorItem.OrderExecuted)
                {
                    activeTradeCoordinatorItem.UserId = userId;
                    activeTradeCoordinatorItem.OrderExecuted = false;
                    activeTradeCoordinatorItem.LastFilledDate = orderStatusTradeCoordinatorItem?.LastFilledDate;
                    activeTradeCoordinatorItem.FailedAttempts = orderStatusTradeCoordinatorItem is null ? 0 : orderStatusTradeCoordinatorItem.FailedAttempts;
                    activeTradeCoordinatorItem.LastErrorMessage = orderStatusTradeCoordinatorItem?.LastErrorMessage;

                    yield return activeTradeCoordinatorItem;
                }
            }
        }

        public async Task<IEnumerable<TradeCoordinatorItem>> GetOrderStatusTradeCoordinatorItemsAsync(string userId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(userId))
            {
                throw new ArgumentNullException(nameof(userId));
            }

            var sqlQuery =
$@"SELECT [Symbol]
    ,[UserId]
    ,[OrderExecuted] 
    ,[LastFilledDate]
    ,[FailedAttempts]
    ,[LastErrorMessage]
FROM [dbo].[{_orderStatusTable}]
WHERE [UserId] = '{userId}'";

            var orderStatusTradeCoordinatorItems = new List<TradeCoordinatorItem>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            orderStatusTradeCoordinatorItems.Add(new TradeCoordinatorItem
                            {
                                Symbol = reader.GetString(0),
                                UserId = reader.GetString(1),
                                OrderExecuted = reader.GetBoolean(2),
                                LastFilledDate = await reader.IsDBNullAsync(3, cancellationToken) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(3),
                                FailedAttempts = reader.GetInt32(4),
                                LastErrorMessage = await reader.IsDBNullAsync(5, cancellationToken) ? null : reader.GetString(5)
                            });
                        }
                    }
                }
            }

            return orderStatusTradeCoordinatorItems;
        }

        public async Task<TradeDetailItem> GetTradeDetailItemAsync(string symbol, double price, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            var sqlQuery =
$@"SELECT [Id]
    ,[Symbol]
    ,[Price]
    ,[StopLimit]
    ,[TargetLimit]
    ,[LastUpdated]
FROM [dbo].[{_tradeDetailTable}]
WHERE UPPER([Symbol]) = '{symbol.ToUpper()}' AND [PRICE] = {price}";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync(cancellationToken))
                    {
                        if (await reader.ReadAsync(cancellationToken))
                        {
                            return new TradeDetailItem
                            {
                                Id = reader.GetInt32(0),
                                Symbol = reader.GetString(1),
                                Price = reader.GetSqlDecimal(2).ToDouble(),
                                StopLimit = reader.GetSqlDecimal(3).ToDouble(),
                                TargetLimit = reader.GetSqlDecimal(4).ToDouble(),
                                LastUpdated = await reader.IsDBNullAsync(5, cancellationToken) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(5)
                            };
                        }
                    }
                }
            }

            return null;
        }

        public async Task AddOrUpdateOrderExecutedStatusAsync(TradeCoordinatorItem tradeCoordinatorItem, 
            bool updateLastFilledDate, CancellationToken cancellationToken)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }
            if (string.IsNullOrEmpty(tradeCoordinatorItem.Symbol))
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem.Symbol));
            }
            if (string.IsNullOrEmpty(tradeCoordinatorItem.UserId))
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem.UserId));
            }

            string sqlAddOrUpdate;
            var symbol = tradeCoordinatorItem.Symbol.ToUpper();            

            if (tradeCoordinatorItem.OrderExecuted)
            {
                string lastFilledDateSet = string.Empty, lastFilledDateInsert = string.Empty, lastFilledDateValue = string.Empty;
                if (updateLastFilledDate)
                {
                    lastFilledDateSet = ", [LastFilledDate] = GETUTCDATE()";
                    lastFilledDateInsert = ", [LastFilledDate]";
                    lastFilledDateValue = ", GETUTCDATE()";
                }                

                sqlAddOrUpdate =
@$"IF EXISTS (SELECT [Id] FROM [{_orderStatusTable}] WHERE [UserId] = '{tradeCoordinatorItem.UserId}' AND UPPER([Symbol]) = '{symbol}')
BEGIN
    UPDATE [{_orderStatusTable}]
    SET [OrderExecuted] = 1, [FailedAttempts] = 0{lastFilledDateSet}
    WHERE [UserId] = '{tradeCoordinatorItem.UserId}' AND UPPER([Symbol]) = '{symbol}'  
END
ELSE
BEGIN
    INSERT INTO [{_orderStatusTable}] ([UserId], [Symbol], [OrderExecuted]{lastFilledDateInsert})
    VALUES ('{tradeCoordinatorItem.UserId}', '{symbol}', 1{lastFilledDateValue})
END";
            }
            else
            {
                sqlAddOrUpdate =
@$"IF EXISTS (SELECT [Id] FROM [{_orderStatusTable}] WHERE [UserId] = '{tradeCoordinatorItem.UserId}' AND UPPER([Symbol]) = '{symbol}')
BEGIN
    UPDATE [{_orderStatusTable}]
    SET [OrderExecuted] = 0
    WHERE [UserId] = '{tradeCoordinatorItem.UserId}' AND UPPER([Symbol]) = '{symbol}'  
END
ELSE
BEGIN
    INSERT INTO [{_orderStatusTable}] ([UserId], [Symbol], [OrderExecuted])
    VALUES ('{tradeCoordinatorItem.UserId}', '{symbol}', 0)
END";
            }

            await ExecuteNonQueryAsync(sqlAddOrUpdate, cancellationToken);
        }

        public async Task UpdateLastFilledDateAsync(string userId, string symbol, DateTime? filledDate, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }
            if (string.IsNullOrEmpty(userId))
            {
                throw new ArgumentNullException(nameof(userId));
            }

            var lastFilledDateSqlValue = filledDate.HasValue ? $"TODATETIMEOFFSET('{filledDate.Value}', 0)" : "NULL";

            var sqlUpdate =
$@"UPDATE [{_orderStatusTable}]
SET [LastFilledDate] = {lastFilledDateSqlValue}
WHERE [UserId] = '{userId}' AND UPPER([Symbol]) = UPPER('{symbol}')";

            await ExecuteNonQueryAsync(sqlUpdate, cancellationToken);
        }

        public async Task AddOrUpdateFailedAttemptsAsync(TradeCoordinatorItem tradeCoordinatorItem, CancellationToken cancellationToken)
        {
            if (tradeCoordinatorItem is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem));
            }
            if (string.IsNullOrEmpty(tradeCoordinatorItem.Symbol))
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem.Symbol));
            }
            if (string.IsNullOrEmpty(tradeCoordinatorItem.UserId))
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItem.UserId));
            }

            var symbol = tradeCoordinatorItem.Symbol.ToUpper();
            var sqlAddOrUpdate =
@$"IF EXISTS (SELECT [Id] FROM [{_orderStatusTable}] WHERE [UserId] = '{tradeCoordinatorItem.UserId}' AND UPPER([Symbol]) = '{symbol}')
BEGIN
    UPDATE [{_orderStatusTable}]
    SET [FailedAttempts] = {tradeCoordinatorItem.FailedAttempts}, [LastErrorMessage] = '{tradeCoordinatorItem.LastErrorMessage}'
    WHERE [UserId] = '{tradeCoordinatorItem.UserId}' AND UPPER([Symbol]) = '{symbol}'  
END
ELSE
BEGIN
    INSERT INTO [{_orderStatusTable}] ([UserId], [Symbol], [FailedAttempts], [LastErrorMessage])
    VALUES ('{tradeCoordinatorItem.UserId}', '{symbol}', {tradeCoordinatorItem.FailedAttempts}, '{tradeCoordinatorItem.LastErrorMessage}')
END";

            await ExecuteNonQueryAsync(sqlAddOrUpdate, cancellationToken);
        }

        public async Task<IEnumerable<FuturesValues>> GetFuturesValuesAsync()
        {
            var sqlQuery =
$@"SELECT [Id], [SymbolRoot], [AltSymbol], [Decimals], [Margin], [Tick], [Multiplier], [LastUpdated]
FROM [FuturesValues]";

            var futuresValues = new List<FuturesValues>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            futuresValues.Add(new FuturesValues
                            {
                                Id = reader.GetInt32(0),
                                SymbolRoot = reader.GetString(1),
                                AltSymbol = await reader.IsDBNullAsync(2) ? null : reader.GetString(2),
                                Decimals = reader.GetInt16(3),
                                Margin = reader.GetSqlMoney(4).ToDouble(),
                                Tick = reader.GetSqlDecimal(5).ToDouble(),
                                Multiplier = reader.GetDouble(6),
                                LastUpdated = await reader.IsDBNullAsync(7) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(7)
                            });
                        }
                    }
                }
            }

            return futuresValues;
        }

        public async Task UpdateFuturesDecimalsAsync(string symbolRoot, short decimals, CancellationToken cancellationToken)
        {
            var sqlUpdate =
@$"IF EXISTS 
(
    SELECT [Id] FROM [FuturesValues] 
    WHERE UPPER([SymbolRoot]) = '{symbolRoot}'
    AND [Decimals] <> {decimals}
)
BEGIN
    UPDATE [FuturesValues]
    SET [Decimals] = {decimals}
    WHERE UPPER([SymbolRoot]) = '{symbolRoot}' 
END";
            await ExecuteNonQueryAsync(sqlUpdate, cancellationToken);
        }

        public async Task DeleteSymbolAsync(string symbol, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            var sqlDelete =
$@"DELETE FROM [{_tradeCoordinatorTable}]
WHERE UPPER([Symbol]) = UPPER('{symbol}')";

            await ExecuteNonQueryAsync(sqlDelete, cancellationToken);
        }

        public async Task<IEnumerable<OptionsContract>> GetOptionsContractsAsync()
        {
            var sqlQuery =
$@"SELECT [Id], [SymbolRoot], [OptionType], [ContractSymbol], [Enabled], [Delta], [Theta], [Volatility], [LastUpdated]
FROM [OptionsContracts]";

            var optionsContracts = new List<OptionsContract>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            optionsContracts.Add(new OptionsContract
                            {
                                Id = reader.GetInt32(0),
                                SymbolRoot = reader.GetString(1),
                                OptionType = EnumEx.Parse<OptionType>(reader.GetString(2), true),
                                ContractSymbol = reader.GetString(3),
                                Enabled = reader.GetBoolean(4),
                                Delta = reader.GetDouble(5),
                                Theta = reader.GetDouble(6),
                                Volatility = reader.GetDouble(7),
                                LastUpdated = await reader.IsDBNullAsync(8) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(8)
                            });
                        }
                    }
                }
            }

            return optionsContracts;
        }

        public async Task<IEnumerable<OrderHistoryItem>> GetOrderHistoryAsync(
            string userId, TradeAssetType assetType, DateTimeOffset? fromFilledDate)
        {
            if (string.IsNullOrEmpty(userId))
            {
                throw new ArgumentNullException(nameof(userId));
            }
            if (assetType != TradeAssetType.Equity && assetType != TradeAssetType.Future && assetType != TradeAssetType.Option)
            {
                throw new ArgumentException($"Invalid asset type: {assetType}. Must be {TradeAssetType.Equity}, {TradeAssetType.Future} or {TradeAssetType.Option}");
            }

            var fromFilledDateQueryFilter = fromFilledDate.HasValue ? $"[FilledDate] >= TODATETIMEOFFSET('{fromFilledDate.Value.UtcDateTime}', 0)" : "[FilledDate] IS NULL";
            var sqlQuery =
$@"SELECT [Id], [UserId], [OriginatorId], [OrderId], [FilledDate], [OrderData], [LastUpdated]
FROM [OrderHistory]
WHERE [UserId] = '{userId}'
AND [AssetType] = '{assetType}'
AND ({fromFilledDateQueryFilter})";

            var orderHistoryItems = new List<OrderHistoryItem>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            orderHistoryItems.Add(new OrderHistoryItem
                            {
                                Id = reader.GetInt32(0),
                                UserId = reader.GetString(1),
                                OriginatorId = reader.GetInt64(2),
                                OrderId = reader.GetInt64(3),                                
                                FilledDate = await reader.IsDBNullAsync(4) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(4),                                
                                Order = JsonConvert.DeserializeObject<AccountOrderResponse>(Encoding.UTF8.GetString(Convert.FromBase64String(reader.GetString(5)))),
                                LastUpdated = await reader.IsDBNullAsync(6) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(6),
                            });
                        }
                    }
                }
            }

            return orderHistoryItems;
        }

        public async Task InsertAccountOrderAsync(string userId, AccountOrderResponse accountOrder, CancellationToken cancellationToken)
        {
            await InsertAccountOrdersAsync(userId, new List<AccountOrderResponse> { accountOrder }, cancellationToken);
        }

        public async Task InsertAccountOrdersAsync(string userId, IEnumerable<AccountOrderResponse> accountOrders, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(userId))
            {
                throw new ArgumentNullException(nameof(userId));
            }
            if (accountOrders is null)
            {
                throw new ArgumentNullException(nameof(accountOrders));
            }

            if (_isSimAccount)
            {
                throw new Exception("Adding Sim orders to [OrderHistory] not allowed");
            }

            var sqlInsertBuilder = new StringBuilder();
            foreach (var accountOrder in accountOrders)
            {
                TradeAssetType assetType;
                switch (accountOrder.AssetType)
                {
                    case AssetType.EQ:
                        assetType = TradeAssetType.Equity;
                        break;
                    case AssetType.FU:
                        assetType = TradeAssetType.Future;
                        break;
                    case AssetType.OP:
                        assetType = TradeAssetType.Option;
                        break;
                    default:
                        throw new ArgumentException($"Unknown asset type: {accountOrder.AssetType}");
                }

                var filledDateSqlValue = accountOrder.FilledCanceled.HasValue ? $"TODATETIMEOFFSET('{accountOrder.FilledCanceled.Value}', 0)" : "NULL";
                var orderData = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(accountOrder)));

                var sqlInsert =
@$"IF EXISTS (SELECT [Id] FROM [OrderHistory] WHERE [OriginatorId] = {accountOrder.Originator} AND [OrderId] = {accountOrder.OrderId})
BEGIN
    UPDATE [OrderHistory]
    SET [FilledDate] = {filledDateSqlValue}, [OrderData] = '{orderData}'
    WHERE [OriginatorId] = {accountOrder.Originator} AND [OrderId] = {accountOrder.OrderId}  
END
ELSE
BEGIN
    INSERT INTO [OrderHistory] ([UserId], [AssetType], [OriginatorId], [OrderId], [FilledDate], [OrderData])
    VALUES ('{userId}', '{assetType}', {accountOrder.Originator}, {accountOrder.OrderId}, {filledDateSqlValue}, '{orderData}')
END";            
                sqlInsertBuilder.AppendLine(sqlInsert);
            }

            if (sqlInsertBuilder.Length > 0)
            {
                await ExecuteNonQueryAsync(sqlInsertBuilder.ToString(), cancellationToken);
            }
        }

        public async Task<IEnumerable<double>> GetClosingPriceHistoryAsync(string symbol)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            var sqlQuery = 
$@"SELECT [Clos] FROM [{_tsChartTable}] 
WHERE UPPER([Sym]) = UPPER('{symbol}')
ORDER BY [Dt], [Tim]";

            var closingPrices = new List<double>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            closingPrices.Add(reader.GetDouble(0));
                        }
                    }
                }
                return closingPrices;
            }
        }

        private async Task ExecuteNonQueryAsync(string sqlQuery, CancellationToken cancellationToken)
        {
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    sqlCmd.CommandTimeout = 180;
                    await sqlCmd.ExecuteNonQueryAsync(cancellationToken);
                }
            }
        }
    }
}