using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace DataImporter.Importer
{
    public class BarChartImporter
    {
        private const string _MoveDataSql =
            @"INSERT INTO TSChart(Sym, BarInterval, Dt, Tim, Ope, Hi, Lo, Clos, Vol)
              SELECT 
                  import.Sym
                  ,import.BarInterval
                  ,import.Dt
                  ,import.Tim
                  ,import.Ope
                  ,import.Hi
                  ,import.Lo
                  ,import.Clos
                  ,import.Vol
	              
              FROM Trading.dbo.BarChartImport import
              LEFT outer JOIN  Trading.dbo.TSChart chart
              ON import.Sym = chart.Sym
	            AND import.BarInterval = chart.BarInterval
	            AND	import.Tim = chart.Tim
	            AND import.Dt = chart.Dt
              WHERE chart.Ix IS null";

        private readonly List<BulkImportColumn> _barChartTableColumns = new List<BulkImportColumn>
        {
            new BulkImportColumn {ColumnName = "Sym", ColumnType = typeof(string), MaxLength = 16},
            new BulkImportColumn {ColumnName = "BarInterval", ColumnType = typeof(string), MaxLength = 16},
            new BulkImportColumn {ColumnName = "Dt", ColumnType = typeof(DateTime)},
            new BulkImportColumn {ColumnName = "Tim", ColumnType = typeof(TimeSpan)},
            new BulkImportColumn {ColumnName = "Ope", ColumnType = typeof(decimal)},
            new BulkImportColumn {ColumnName = "Hi", ColumnType = typeof(decimal)},
            new BulkImportColumn {ColumnName = "Lo", ColumnType = typeof(decimal)},
            new BulkImportColumn {ColumnName = "Clos", ColumnType = typeof(decimal)},
            new BulkImportColumn {ColumnName = "Vol", ColumnType = typeof(decimal)}
        };

        private readonly string _connectionString;
        private readonly string _destinationTableName;
        private int _currentRow;

        private BarChartImportResult _importResult;

        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;

        public event EventHandler<ImportProgressEventArgs> Progress;

        public BarChartImporter(IServiceProvider serviceProvider, string connectionString, string destinationTableName)
        {
            _connectionString = connectionString;
            _destinationTableName = destinationTableName;
                       
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, tokenStore, new LoggerFactory());
        }

        private void SqlBulk_SqlRowsCopied(object sender, SqlRowsCopiedEventArgs e)
        {
            _currentRow++;
            OnDatabaseBulkCopyProgress(_currentRow);
        }

        protected void OnDatabaseBulkCopyProgress(int currentRow)
        {
            var args = new ImportProgressEventArgs(ImportStateType.DbBulkCopy, _importResult.BarChartCount, currentRow);
            Progress?.Invoke(this, args);
        }

        protected void OnDownloadProgress(int daysBack, TimeUnit timeUnit, int currentBarChart)
        {
            const int MinutesPerTradingDay = 390;
            ImportProgressEventArgs args = null;
            
            if (timeUnit == TimeUnit.Minute)
            {
                args = new ImportProgressEventArgs(ImportStateType.Download, daysBack * MinutesPerTradingDay, currentBarChart);
            }
            else if (timeUnit == TimeUnit.Daily)
            {
                args = new ImportProgressEventArgs(ImportStateType.Download, daysBack, currentBarChart);
            }
            else
            {
                args = new ImportProgressEventArgs(ImportStateType.Download, 1, 1);
            }

            Progress?.Invoke(this, args);
        }
        
        public async Task<BarChartImportResult> ImportAsync(ImportParameters importParams)
        {
            var tableCreator = new ImportTableCreator(_connectionString);
            tableCreator.CreateImportTableIfNotExist();
            tableCreator.PurgeBarChartImportTable();

            _importResult = new BarChartImportResult();
            var barCharts = await StreamBarChartDataAsync(importParams);            
            var dataTable = LoadDataTable(barCharts, importParams);         

            using (var sqlBulk = ConfigureSqlBulkCopy(_connectionString))
            {
                try
                {
                    await sqlBulk.WriteToServerAsync(dataTable);
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        _ = await connection.ExecuteAsync(_MoveDataSql);
                        _importResult.ImportedRecordCount = _currentRow;
                    }
                }
                catch (Exception e)
                {
                    _importResult.IsError = true;
                    _importResult.ErrorRow = _currentRow + 1;
                    _importResult.ErrorMessage = e.Message;
                    MessageBox.Show(e.ToString(), "SQL ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            return _importResult;
        }
      
        private DataTable LoadDataTable(IEnumerable<BarChartResponse> barCharts, ImportParameters importParams)
        {
            _importResult.BarChartCount = barCharts.Count();
            var dataTable = CreateDataTable();

            foreach (var barChart in barCharts)
            {
                var row = dataTable.NewRow();
                row[_barChartTableColumns[0].ColumnName] = barChart.Symbol;
                row[_barChartTableColumns[1].ColumnName] = FormatInterval(importParams.Interval, importParams.TimeUnit);
                row[_barChartTableColumns[2].ColumnName] = barChart.TimeStamp.Value.Date;
                row[_barChartTableColumns[3].ColumnName] = barChart.TimeStamp.Value.TimeOfDay; //$"{barChart.TimeStamp.Value.Hour.ToString().PadLeft(2, '0')}:{barChart.TimeStamp.Value.Minute.ToString().PadLeft(2, '0')}:{barChart.TimeStamp.Value.Second.ToString().PadLeft(2, '0')}";
                row[_barChartTableColumns[4].ColumnName] = barChart.Open;
                row[_barChartTableColumns[5].ColumnName] = barChart.High;
                row[_barChartTableColumns[6].ColumnName] = barChart.Low;
                row[_barChartTableColumns[7].ColumnName] = barChart.Close;
                row[_barChartTableColumns[8].ColumnName] = barChart.TotalVolume;
                dataTable.Rows.Add(row);
            }

            return dataTable;
        }

        private SqlBulkCopy ConfigureSqlBulkCopy(string connectionString)
        {
            var sqlBulk = new SqlBulkCopy(connectionString)
            {
                DestinationTableName = _destinationTableName,
                NotifyAfter = 1
            };

            foreach (var bulkImportColumn in _barChartTableColumns)
            {
                sqlBulk.ColumnMappings.Add(bulkImportColumn.ColumnName, bulkImportColumn.ColumnName);
            }

            sqlBulk.SqlRowsCopied += SqlBulk_SqlRowsCopied;
            return sqlBulk;
        }

        private DataTable CreateDataTable()
        {
            var dataTable = new DataTable();

            foreach (var bulkImportColumn in _barChartTableColumns)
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

        private async Task<IEnumerable<BarChartResponse>> StreamBarChartDataAsync(ImportParameters importParams)
        {
            var tokenData = await _tokenService.GetAuthTokenAsync();
            if (tokenData is null || tokenData.TokenExpiration.LocalDateTime < DateTime.Now)
            {
                throw new AuthenticationException();
            }

            var barChartCount = 0;
            var barCharts = new List<BarChartResponse>();
            var barChartStreamResult = _tradeStationApiClient.StreamBarChartsFromDaysBackAsync(
                importParams.Symbol, DateTimeOffset.Now, importParams.DaysBack, importParams.TimeUnit, importParams.Interval, tokenData.AuthToken);

            await foreach (var barChart in barChartStreamResult)
            {
                barCharts.Add(barChart);
                OnDownloadProgress(importParams.DaysBack, importParams.TimeUnit, ++barChartCount);
            }

            return barCharts;
        } 

        public static string FormatResult(BarChartImportResult result)
        {
            if (result is null)
            {
                return "Error importing data";
            }
            if (result.IsError)
            {
                return string.Format($"An error occurred processing row {result.ErrorRow}:  {result.ErrorMessage}");
            }

            var builder = new StringBuilder();
            builder.AppendLine($"Rows imported: {result.BarChartCount}");
            builder.AppendLine($"Rejected duplicate records: {result.DuplicateRecordCount}");
            builder.AppendLine($"Total records inserted into database: {result.ImportedRecordCount}");
            //return builder.ToString();
            return "Done";
        }

        public static string FormatInterval(int interval, TimeUnit timeUnit)
        {
            string unit = null;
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
            return $"{interval.ToString().PadLeft(2, '0')} {unit}";
        }

        private class BulkImportColumn
        {
            public string ColumnName { get; set; }
            public Type ColumnType { get; set; }
            public int MaxLength { get; set; }
        }
    }
}