using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data;

namespace TradeStation.Trading.Service.Data.Repositories
{
    public class LocalTradingRepository
    {
        private const string SimSuffix = "_Sim";
        private readonly string _tsChartTable;

        private readonly string _connectionString;
        private readonly ILogger<LocalTradingRepository> _logger;

        private static readonly List<BulkImportColumn> _BarChartTableColumns = new List<BulkImportColumn>
        {
            new BulkImportColumn { ColumnName = "Sym", ColumnType = typeof(string), MaxLength = 16 },
            new BulkImportColumn { ColumnName = "BarInterval", ColumnType = typeof(string), MaxLength = 16 },
            new BulkImportColumn { ColumnName = "Dt", ColumnType = typeof(DateTime) },
            new BulkImportColumn { ColumnName = "Tim", ColumnType = typeof(TimeSpan) },
            new BulkImportColumn { ColumnName = "Ope", ColumnType = typeof(decimal) },
            new BulkImportColumn { ColumnName = "Hi", ColumnType = typeof(decimal) },
            new BulkImportColumn { ColumnName = "Lo", ColumnType = typeof(decimal) },
            new BulkImportColumn { ColumnName = "Clos", ColumnType = typeof(decimal) },
            new BulkImportColumn { ColumnName = "Vol", ColumnType = typeof(decimal) }
        };

        public LocalTradingRepository(
            string connectionString,
            TradeStationApiClientOptions tradeStationApiOptions,
            ILogger<LocalTradingRepository> logger)
        {
            var isSimAccount = tradeStationApiOptions?.IsSimAccount ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tsChartTable = "TSchart" + (isSimAccount ? SimSuffix : string.Empty);
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _logger = logger;
        }

        public async Task BarChartDataBulkInsertAsync(IEnumerable<BarChartResponse> barCharts, ImportParameters importParams, CancellationToken cancellationToken)
        {
            const SqlBulkCopyOptions bulkCopyOptions = SqlBulkCopyOptions.TableLock | SqlBulkCopyOptions.FireTriggers;
            using (var sqlBulkCopy = new SqlBulkCopy(_connectionString, bulkCopyOptions))
            {
                sqlBulkCopy.DestinationTableName = _tsChartTable;
                sqlBulkCopy.BatchSize = 4000; // 4000 is the recommended size for optimal balance of speed vs. memory

                foreach (var bulkImportColumn in _BarChartTableColumns)
                {
                    sqlBulkCopy.ColumnMappings.Add(bulkImportColumn.ColumnName, bulkImportColumn.ColumnName);
                }

                var dataTable = LoadDataTable(barCharts, importParams);
                await sqlBulkCopy.WriteToServerAsync(dataTable, cancellationToken);
            }
        }

        public async Task PurgePreviousBarChartDataAsync(ImportParameters importParams, CancellationToken cancellationToken)
        {
            var sqlQuery = 
$@"DELETE FROM [{_tsChartTable}]
WHERE Sym = '{importParams.Symbol}'
AND BarInterval = '{FormatInterval(importParams.Interval, importParams.TimeUnit)}'";

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                await sqlConn.OpenAsync(cancellationToken);

                // purge all previous records 
                using (var sqlCmd = new SqlCommand
                {
                    CommandType = CommandType.Text,
                    CommandText = sqlQuery,
                    Connection = sqlConn,
                    CommandTimeout = 300 // allow 5 minutes, takes a long time if tables are big
                })
                {
                    await sqlCmd.ExecuteNonQueryAsync(cancellationToken);
                }
            }
        }

        private DataTable LoadDataTable(IEnumerable<BarChartResponse> barCharts, ImportParameters importParams)
        {
            var dataTable = CreateDataTable();
            foreach (var barChart in barCharts)
            {
                var row = dataTable.NewRow();
                row[_BarChartTableColumns[0].ColumnName] = barChart.Symbol;
                row[_BarChartTableColumns[1].ColumnName] = FormatInterval(importParams.Interval, importParams.TimeUnit);
                row[_BarChartTableColumns[2].ColumnName] = barChart.TimeStamp.Value.Date;
                row[_BarChartTableColumns[3].ColumnName] = barChart.TimeStamp.Value.TimeOfDay;
                row[_BarChartTableColumns[4].ColumnName] = barChart.Open;
                row[_BarChartTableColumns[5].ColumnName] = barChart.High;
                row[_BarChartTableColumns[6].ColumnName] = barChart.Low;
                row[_BarChartTableColumns[7].ColumnName] = barChart.Close;
                row[_BarChartTableColumns[8].ColumnName] = barChart.TotalVolume;
                dataTable.Rows.Add(row);
            }
            return dataTable;
        }       

        private DataTable CreateDataTable()
        {
            var dataTable = new DataTable();
            foreach (var bulkImportColumn in _BarChartTableColumns)
            {
                var column = new DataColumn(bulkImportColumn.ColumnName, bulkImportColumn.ColumnType);
                if (bulkImportColumn.MaxLength > 0)
                {
                    column.MaxLength = bulkImportColumn.MaxLength;
                }
                dataTable.Columns.Add(column);
            }
            return dataTable;
        }

        private string FormatInterval(int interval, TimeUnit timeUnit)
        {
            string unit;
            switch (timeUnit)
            {
                case TimeUnit.Minute:
                    unit = "min";
                    break;
                case TimeUnit.Daily:
                    unit = "day";
                    break;
                case TimeUnit.Weekly:
                    unit = "week";
                    break;
                case TimeUnit.Monthly:
                    unit = "month";
                    break;
                default:
                    unit = "sec";
                    break;
            }
            return string.Format("{0:00} {1}", interval, unit);
        }
    }
}
