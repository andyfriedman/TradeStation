using System;
using System.Data;
using System.Data.SqlClient;

namespace TradeStation.TradeLogic
{
    public class DataHelpers
    {
        public static DataTable PoolBarCap;

        public static string LocalConnectionString { get; set; }
        
        public static string AzureConnectionString { get; set; }

        public static DataTable GetIt(string sqlString,string CxnString) 
        {
            DataTable tblSql = new DataTable();
            using (var sqlConn = new SqlConnection(CxnString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblSql);
            }
            return tblSql;
        }

        public static DataTable FetchTable(string TableName)
        {
            DataTable tblSql = new DataTable();
            string sqlString;

            switch (TableName.Trim())
            {

                case "OptionsContracts":
                    sqlString =
$@"SELECT * 
FROM OptionsContracts
ORDER BY SymbolRoot";
                    tblSql = GetIt(sqlString, AzureConnectionString);
                    break;


                case "SymbolTranslation":
                    sqlString =
$@"SELECT * 
FROM SymbolTranslation
ORDER BY TradeStation";
                    using (var sqlConn = new SqlConnection(AzureConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "MonthCode":
                    sqlString =
$@"SELECT * 
FROM MonthCode
ORDER BY MonthNum";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "FuturesValues":
                    sqlString =
$@"SELECT *
FROM FuturesValues
ORDER BY SymbolRoot";
                    using (var sqlConn = new SqlConnection(AzureConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "RankingFails":
                    sqlString =
$@"SELECT * 
FROM RankingFails
ORDER BY Symbol";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "Manifest":
                    sqlString =
$@"SELECT * 
FROM Manifest
ORDER BY tKey";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "RankingValues":
                    sqlString =
$@"SELECT [Description], [Value]
FROM RankingValues
ORDER BY [Description]";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "FuturesXref":
                    sqlString =
$@"SELECT Continuous, Symbol, Active
FROM FuturesXref
ORDER BY Continuous, Symbol";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "BarIntervals":
                    sqlString =
$@"SELECT [Idx], [tKey], [BarInterval], [SkipBoundaries]
FROM [BarIntervals]
ORDER BY cast([tKey] as int)";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "Symbols":
                    sqlString =
$@"SELECT *
FROM [Symbols]
ORDER BY CAST([tKey] as int)";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "TrSettings":
                    sqlString =
$@"SELECT 
[Idx]
 ,[Symbol]
 ,[BarInterval]
 ,[tKey]
 ,[SliceSize]
 ,[LookBack]
 ,[LookAhead]
 ,[Prcentile]
 ,[DeltaThreshold]
 ,[BailFactor]
 ,[ExitFactor]
 ,[MaxPositions]
 ,[LossPause]
 ,[BlockConsecutive]
 ,[AfterLossPause]
 ,[RatioBuySel]
FROM [TrSettings]
ORDER BY
CASE WHEN ISNUMERIC(Symbol) = 0 THEN trim(Symbol) + trim(BarInterval) + trim(tkey) END ASC,
CASE WHEN ISNUMERIC(Symbol) = 1 THEN Idx END ASC";
                    using (var sqlConn = new SqlConnection(AzureConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "TradeCoordinator":
                    sqlString =

$@"SELECT t.[Id]
      ,t.[Symbol]
	  ,s.[Description]
      ,t.[EntryUpper]
      ,t.[EntryLower]
      ,t.[AssetType]
      ,t.[OrderType]
      ,t.[Active]
      ,t.[ROIPercent]
      ,t.[Opportunity]
      ,t.[MaxPositionDepth]
      ,t.[TimedExitDays]
      ,t.[LastUpdated]
  FROM [TradeCoordinator] t
  LEFT JOIN SymbolDescription s
	ON t.Symbol = s.Symbol
  WHERE Active >= 0
  ORDER BY SYMBOL";
                    using (var sqlConn = new SqlConnection(AzureConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "TradeCoordinator_Sim":
                    sqlString =

$@"SELECT t.[Id]
      ,t.[Symbol]
	  ,s.[Description]
      ,t.[EntryUpper]
      ,t.[EntryLower]
      ,t.[OrderType]
      ,t.[AssetType]
      ,t.[Active]
      ,t.[ROIPercent]
      ,t.[Opportunity]
      ,t.[MaxPositionDepth]
      ,t.[TimedExitDays]
      ,t.[LastUpdated]
  FROM [TradeCoordinator_Sim] t
  LEFT JOIN SymbolDescription s
	ON t.Symbol = s.Symbol
  WHERE Active >= 0
  ORDER BY SYMBOL";
                    using (var sqlConn = new SqlConnection(AzureConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "TsChart":
                    sqlString = $@"
SELECT * FROM [TsChart]
ORDER BY SYM, DT";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "TsChart_Sim":
                    sqlString = "SELECT * FROM [TsChart_Sim]";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "_Copy_of_TsChart":
                    sqlString = "SELECT * FROM [_Copy_of_TsChart]";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                case "PoolBarCapture":
                    sqlString = "SELECT * FROM [PoolBarCapture]";
                    using (var sqlConn = new SqlConnection(LocalConnectionString))
                    using (var cmd = new SqlCommand(sqlString, sqlConn))
                    {
                        var myAdapter = new SqlDataAdapter(cmd);
                        myAdapter.Fill(tblSql);
                    }
                    break;

                default:
                    /* tbd: code to intercept parameter not in switch choices */
                    break;
            }

            return tblSql;
        }

        public static void Table2sql(string tblName, DataTable dataTable, bool purgePreviousRecords)
        {
            /* copy tables to SQL server */
            using (SqlConnection conn = new SqlConnection(LocalConnectionString))
            {
                conn.Open();

                /* purge out all previous records */
                if (purgePreviousRecords)
                {
                    SqlCommand sqlCmd = new SqlCommand
                    {
                        CommandType = CommandType.Text,
                        CommandText = "DELETE FROM " + tblName + " WHERE MACHINE = '" + Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length)) + "'",
                        Connection = conn,
                        CommandTimeout = 300  /* allow 5 minutes, takes a long time if tables are big */
                    };
                    sqlCmd.ExecuteNonQuery();
                }

                using (var bulkCopy = new SqlBulkCopy(conn))
                {
                    bulkCopy.DestinationTableName = tblName;
                    bulkCopy.BatchSize = 100 + dataTable.Rows.Count;
                    bulkCopy.WriteToServer(dataTable, DataRowState.Added);
                }
            }
        }

        public static void BarCapPoolpopulate(int Pool, string Symbol, DataTable BarCap)
        {
            if (PoolBarCap == null)
            {
                PoolBarCap = new DataTable();
                PoolBarCap.Columns.Add("Idx", typeof(long));
                PoolBarCap.Columns.Add("Machine", typeof(string));
                PoolBarCap.Columns.Add("Pool", typeof(long));
                PoolBarCap.Columns.Add("Sym", typeof(string));
                PoolBarCap.Columns.Add("BarInterval", typeof(string));
                PoolBarCap.Columns.Add("DataSetIndex", typeof(long));
                PoolBarCap.Columns.Add("DLLCallCount", typeof(long));
                PoolBarCap.Columns.Add("myPositionQuant", typeof(long));
                PoolBarCap.Columns.Add("Clos", typeof(double));
                PoolBarCap.Columns.Add("GainOrLoss", typeof(double));
                PoolBarCap.Columns.Add("NormGainLoss", typeof(double));
            }

            foreach (DataRow CapRow in BarCap.Rows)
            {
                DataRow PoolRow = PoolBarCap.NewRow();
                PoolRow["Idx"] = 0;
                PoolRow["Machine"] = CapRow["Machine"];
                PoolRow["Pool"] = Pool;
                PoolRow["Sym"] = CapRow["Sym"];
                PoolRow["BarInterval"] = CapRow["BarInterval"];
                PoolRow["DataSetIndex"] = CapRow["DataSetIndex"];
                PoolRow["DLLCallCount"] = CapRow["DLLCallCount"];
                PoolRow["myPositionQuant"] = CapRow["myPositionQuant"];
                PoolRow["Clos"] = CapRow["Clos"];
                PoolRow["GainOrLoss"] = CapRow["GainOrLoss"];
                PoolRow["NormGainLoss"] = 0;
                PoolBarCap.Rows.Add(PoolRow);
            }
        }

        public static void PoolBarCap2SQL()
        {
            Table2sql("PoolBarCapture", PoolBarCap, false);
        }

        public static void SettingsFromSQL(string symbol, string barInterval,
            ref long lookBack, ref long sliceSize, ref long lookAhead,
            ref long perentile, ref double deltaThreshold, ref double bailFactor, ref double exitFactor,
            ref long lossPause, ref long blockConsecutive, ref long afterLossPause, ref long ratioBuySel,
            ref long maxPositions)
        {
            var sqlString =
$@"SELECT SliceSize
    ,LookBack
    ,LookAhead
    ,Prcentile
    ,DeltaThreshold
    ,BailFactor
    ,ExitFactor
    ,LossPause
    ,AfterLossPause
    ,BlockConsecutive 
    ,RatioBuySel
    ,MaxPositions 
FROM TrSettings
WHERE SYMBOL = '{symbol}' 
AND BarInterval = '{barInterval}'
AND tKey = 'Live'";

            using (var sqlConn = new SqlConnection(AzureConnectionString))
            using (var sqlCmd = new SqlCommand(sqlString, sqlConn))
            {
                sqlConn.Open();
                using (var reader = sqlCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        sliceSize = Convert.ToInt32(reader[0]);
                        lookBack = Convert.ToInt32(reader[1]);
                        lookAhead = Convert.ToInt32(reader[2]);
                        perentile = Convert.ToInt32(reader[3]);
                        deltaThreshold = Convert.ToDouble(reader[4]);
                        bailFactor = Convert.ToDouble(reader[5]);
                        exitFactor = Convert.ToDouble(reader[6]);
                        lossPause = Convert.ToInt32(reader[7]);
                        afterLossPause = Convert.ToInt32(reader[8]);
                        blockConsecutive = Convert.ToInt32(reader[9]);
                        ratioBuySel = Convert.ToInt32(reader[10]);
                        maxPositions = Convert.ToInt32(reader[11]);
                    }
                    else
                    {
                        throw new DataException($"No record found in [TrSettings] for {symbol} and \"{barInterval}\"");
                    }
                }
            }
        }

        public static bool SkipBoundariesFromSQL(string barInterval)
        {
            var sqlString =
$@"SELECT BarInterval, SkipBoundaries
FROM BarIntervals
WHERE BarInterval = '{barInterval}'";

            using (var sqlConn = new SqlConnection(LocalConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var tblSql = new DataTable();
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblSql);

                return Convert.ToBoolean(tblSql.Rows[0]["SkipBoundaries"]);
            }
        }

        public static void PopulateTradeManagementTable(DataTable tradeMgmtTable)
        {
            var sqlString =
@"SELECT serial 
    ,oldCmd 
    ,schedTrades
    ,positionFlag
    ,command
    ,quantChange
    ,schedTradesChange
    ,At_lookahead
    ,other
FROM TradeManagement";

            using (var sqlConn = new SqlConnection(LocalConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tradeMgmtTable);
            }
        }

        public static void CreateBarCaptureTable(ref DataTable barCaptureTable)
        {
            barCaptureTable = new DataTable();
            barCaptureTable.Columns.Add("Idx", typeof(long));
            barCaptureTable.Columns.Add("DataSetIndex", typeof(long));
            barCaptureTable.Columns.Add("Machine", typeof(string));
            barCaptureTable.Columns.Add("DLLCallCount", typeof(long));
            barCaptureTable.Columns.Add("Sym", typeof(string));
            barCaptureTable.Columns.Add("BarInterval", typeof(string));
            barCaptureTable.Columns.Add("Dat", typeof(DateTime));
            barCaptureTable.Columns.Add("tsTim", typeof(TimeSpan));
            barCaptureTable.Columns.Add("Datim", typeof(DateTime));
            barCaptureTable.Columns.Add("Clos", typeof(double));
            barCaptureTable.Columns.Add("positionQty", typeof(long));
            barCaptureTable.Columns.Add("lastBar", typeof(long));
            barCaptureTable.Columns.Add("TradeCommand", typeof(string));
            barCaptureTable.Columns.Add("DeltaThreshold", typeof(double));
            barCaptureTable.Columns.Add("BuyEvents", typeof(long));
            barCaptureTable.Columns.Add("SellEvents", typeof(long));
            barCaptureTable.Columns.Add("deltaDeviations", typeof(double));
            barCaptureTable.Columns.Add("MyMemo", typeof(string));
            barCaptureTable.Columns.Add("Matched3", typeof(bool));
            barCaptureTable.Columns.Add("oldCmd", typeof(string));
            barCaptureTable.Columns.Add("tradeQty", typeof(long));
            barCaptureTable.Columns.Add("varOldCmd", typeof(string));
            barCaptureTable.Columns.Add("varSchedTrades", typeof(long));
            barCaptureTable.Columns.Add("varPositionQuant", typeof(long));
            barCaptureTable.Columns.Add("myPositionQuant", typeof(long));
            barCaptureTable.Columns.Add("myPositionRev", typeof(long));
            barCaptureTable.Columns.Add("schedTradesZero", typeof(string));
            barCaptureTable.Columns.Add("countPlusLookahead", typeof(long));
            barCaptureTable.Columns.Add("schedTradesNewValue", typeof(long));
            barCaptureTable.Columns.Add("newCmd", typeof(string));
            barCaptureTable.Columns.Add("GainOrLoss", typeof(double));
            barCaptureTable.Columns.Add("Suspension", typeof(long));
        }

        public static void CreateIterTable(ref DataTable tblIterTable)
        {
            tblIterTable = new DataTable();
            tblIterTable.Columns.Add("Idx", typeof(long));
            tblIterTable.Columns.Add("Machine", typeof(string));
            tblIterTable.Columns.Add("DLLCallCount", typeof(long));
            tblIterTable.Columns.Add("iterNum", typeof(long));
            tblIterTable.Columns.Add("arInner", typeof(long));
            tblIterTable.Columns.Add("RoamDelta", typeof(double));
            tblIterTable.Columns.Add("arEucDist", typeof(double));
            tblIterTable.Columns.Add("MyMemo", typeof(string));
        }
    }
}
