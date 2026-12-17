using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;

namespace TradeStation.TradeLogic
{
    public class OrderMatrix
    {
        #region Declarations        
        public event EventHandler<ProgressEventArgs> Progress;
        public event EventHandler<ProcessingCompleteEventArgs> ProcessingComplete;
        public event EventHandler<ProcessingErrorEventArgs> ProcessingError;

        private const double BracketWidthFactor = 1.5;
        private const long MaxDays = 270;   /* business days in one year, plus small buffer */

        private const string SimSuffix = "_Sim";
        private readonly string _localConnectionString;
        private readonly string _azureConnectionString;
        private readonly string _tradeCoordinatorTable;
        private readonly string _orderStatusTable;
        private readonly string _tradeDetailTable;
        private readonly string _tsChartTable;
        #endregion Declarations

        public OrderMatrix(string localConnectionString, string azureConnectionString, bool isSimAccount = true)
        {
            _localConnectionString = localConnectionString;
            _azureConnectionString = azureConnectionString;
            _tradeCoordinatorTable = "TradeCoordinator" + (isSimAccount ? SimSuffix : string.Empty);
            _orderStatusTable = "OrderStatus" + (isSimAccount ? SimSuffix : string.Empty);
            _tradeDetailTable = "TradeDetail" + (isSimAccount ? SimSuffix : string.Empty);
            _tsChartTable = "TSchart" + (isSimAccount ? SimSuffix : string.Empty);
        }

        public bool SymbolLoop(TradeAssetType assetTypeFilter = TradeAssetType.None)
        {            
            long SliceSize, LookAhead;
            double BailFactor, ExitFactor;
            SqlCommand cmdUpdate;
            SqlDataAdapter daSettings = null, daTrCord = null;
            SqlConnection connAzure = null;
            var symbolsList = new List<string>();
            int failures = 0, recCount = 0;
            bool success = false;

            try
            {                
                connAzure = new SqlConnection(_azureConnectionString);
                connAzure.Open();

                // purge any records older than 30 days
                var qryPurgeOldRecords =
$@"DELETE FROM [{_tradeDetailTable}]
WHERE [LastUpdated] < DATEADD(day, -30, GETUTCDATE())";
                cmdUpdate = new SqlCommand(qryPurgeOldRecords, connAzure);
                cmdUpdate.ExecuteNonQuery();                
                
                /* populate Settings table */
                DataTable dtSettings = new DataTable();
                string qryGetSettings = "SELECT * FROM [TrSettings]";
                SqlCommand cmdGetSettings = new SqlCommand(qryGetSettings, connAzure);
                daSettings = new SqlDataAdapter(cmdGetSettings);
                daSettings.Fill(dtSettings);

                /* populate TradeCoordinator table with active symbols */                
                string assetTypeQueryFilter;
                switch (assetTypeFilter)
                {
                    case TradeAssetType.Equity:
                    case TradeAssetType.EquityOTC:
                    case TradeAssetType.Option:
                        assetTypeQueryFilter = $"AND AssetType IN ('{TradeAssetType.Equity}', '{TradeAssetType.EquityOTC}', '{TradeAssetType.Option}')";
                        break;
                    case TradeAssetType.Future:
                        assetTypeQueryFilter = $"AND AssetType = '{TradeAssetType.Future}'";
                        break;
                    default:
                        assetTypeQueryFilter = string.Empty;
                        break;
                }

                string qryGetTrCord =
$@"SELECT Symbol, EntryUpper, EntryLower, OrderType, AssetType 
FROM [{_tradeCoordinatorTable}]
WHERE Active = 1
{assetTypeQueryFilter}
ORDER BY Symbol";
                DataTable dtTradeCoordinator = new DataTable();
                SqlCommand cmdGetTrCord = new SqlCommand(qryGetTrCord, connAzure);
                daTrCord = new SqlDataAdapter(cmdGetTrCord);
                daTrCord.Fill(dtTradeCoordinator);
                var recTotal = dtTradeCoordinator.Rows.Count;

                for (var idx = 0; idx < recTotal; idx++)
                {
                    /* iterate through TradeCoordinator table of active symbols and update SQL for each Symbol */
                    const int maxAttempts = 3;                    
                    string symbol = string.Empty;

                    for (var attempt = 1; attempt <= maxAttempts; attempt++)
                    {
                        try
                        {
                            var rowTC = dtTradeCoordinator.Rows[idx];
                            symbol = rowTC["Symbol"].ToString();
                            var assetType = rowTC["AssetType"].ToString();

                            var rowSettings = dtSettings.Select("Symbol = '" + symbol + "' and BarInterval = '01 day' and tKey = 'Live' ");
                            if (rowSettings.Length == 1)
                            {
                                SliceSize = Convert.ToInt64(rowSettings[0][4]);
                                LookAhead = Convert.ToInt64(rowSettings[0][6]);
                                BailFactor = Convert.ToDouble(rowSettings[0][9]);
                                ExitFactor = Convert.ToDouble(rowSettings[0][10]);

                                recCount = idx + 1;
                                success = PriceLoop(symbol, SliceSize, LookAhead, BailFactor, ExitFactor, assetType, recCount, recTotal);
                                if (success)
                                {
                                    symbolsList.Add(symbol);                                    
                                }
                                else
                                {
                                    ++failures;
                                }                                                               
                            }
                            else if (rowSettings.Length > 1)
                            {
                                ProcessingError?.Invoke(this, new ProcessingErrorEventArgs("[TrSettings] has more than one row for " + symbol));
                            }
                            else
                            {
                                ProcessingError?.Invoke(this, new ProcessingErrorEventArgs("[TrSettings] missing for " + symbol));
                            }
                            break;
                        }
                        catch (Exception ex)
                        {
                            var errorMsg = $"Error processing {symbol}: {ex.Message}";
                            if (attempt == maxAttempts)
                            {
                                ++failures;
                            }
                            else
                            {
                                Thread.Sleep(500);
                                errorMsg += ". Retrying...";
                            }

                            ProcessingError?.Invoke(this, new ProcessingErrorEventArgs(errorMsg, ex));
                        }                        
                    }
                }
            }
            finally
            {
                /* cleanup */
                daSettings?.Dispose();
                connAzure?.Close();
                daTrCord?.Dispose();
            }

            success = symbolsList.Any();
            if (success)
            {
                ProcessingComplete?.Invoke(this,
                    new ProcessingCompleteEventArgs(symbolsList.CommaSeparated(), recCount, failures));
            }

            return success;
        }

        public bool PriceLoop(string symbol, long SliceSize, long LookAhead, 
            double BailFactor, double ExitFactor, string assetType, int recCount = 1, int recTotal = 1)
        {
            if (string.IsNullOrEmpty(symbol))
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            double StdDev;
            double FutureLastClose = 0;
            double savedLastClose = 0;
            string symbolRoot = null;
            int numberOfTicks;
            bool thisIsFuture = false;
            string savedSymbol = "";
            SqlCommand cmdUpdate;
            SqlConnection conn = null, connAzure = null; 
            SqlDataAdapter da = null, daTick = null;
            DataTable dtFutureContract;

            var tradeAssetType = EnumEx.Parse<TradeAssetType>(assetType);

            try
            {
                /* some UI feedback */
                Progress?.Invoke(this, new ProgressEventArgs(symbol, recCount, recTotal));

                connAzure = new SqlConnection(_azureConnectionString);
                connAzure.Open();
                                
                short decimals;
                double tickValue;

                switch (tradeAssetType)
                {
                    case TradeAssetType.Equity:
                    case TradeAssetType.EquityOTC:
                    case TradeAssetType.Option:
                        {
                            decimals = 2;
                            tickValue = 1 / Math.Pow(10, decimals);
                            break;
                        }
                    case TradeAssetType.Future:
                        {
                            /* find symbol root */
                            if (symbol.StartsWith("@"))
                            {
                                /* continuous futures contracts, symbol starts with @ character */
                                symbolRoot = symbol.Substring(1, symbol.Length - 1);
                                thisIsFuture = false;
                            }
                            else
                            {
                                /* this is a Future; set flag; trim MYY characters from symbol */
                                thisIsFuture = true;
                                savedSymbol = symbol;

                                int symbolLength = symbol.Trim().Length;
                                int rootLength = symbolLength - 3;
                                symbolRoot = symbol.Substring(0, rootLength);

                                ///* special situation Sept 2020, symbols @MGC, @SIL are not valid, use alternatives instead */
                                //if (symbolRoot == "MGC") { symbolRoot = "GC"; }
                                //if (symbolRoot == "SIL") { symbolRoot = "SI"; }
                                symbol = "@" + symbolRoot;
                            }

                            /* populate TickValue table */
                            DataTable dtTick = new DataTable();
                            string qryGetTicks =
$@"SELECT [SymbolRoot], [AltSymbol], [Decimals], [Tick]
FROM [FuturesValues]
WHERE [SymbolRoot] = '{symbolRoot}'";
                            SqlCommand cmdGetTicks = new SqlCommand(qryGetTicks, connAzure);
                            daTick = new SqlDataAdapter(cmdGetTicks);
                            daTick.Fill(dtTick);

                            /* Get values for this symbol  */
                            if (dtTick.Rows.Count == 0)
                            {
                                ProcessingError?.Invoke(this, new ProcessingErrorEventArgs("No [FuturesValues] data for " + symbolRoot));
                                return false;
                            }

                            var row = dtTick.Rows[0];
                            decimals = row.Field<short>("Decimals");
                            tickValue = (double)row.Field<decimal>("Tick");

                            var altSymbol = row.Field<string>("AltSymbol");
                            if (!string.IsNullOrEmpty(altSymbol))
                            {
                                symbolRoot = altSymbol;
                                symbol = "@" + symbolRoot;
                            }

                            break;
                        }
                    default:
                        {
                            ProcessingError?.Invoke(this, new ProcessingErrorEventArgs($"Unexpected asset type: {tradeAssetType}"));
                            return false;
                        }
                }

                /* Create empty table for price data */
                DataTable dtDailyPrices = new DataTable();
                dtDailyPrices.Columns.Add("Dt", typeof(DateTime));
                dtDailyPrices.Columns.Add("Ope", typeof(double));
                dtDailyPrices.Columns.Add("Hi", typeof(double));
                dtDailyPrices.Columns.Add("Lo", typeof(double));
                dtDailyPrices.Columns.Add("Clos", typeof(double));

                /* Get prices from sql TSchart */
                string qryGet =
$@"SELECT Dt, Ope, Hi, Lo, Clos FROM [{_tsChartTable}]
WHERE Sym = '{symbol}' 
AND BarInterval = '01 day'  
ORDER BY Dt, Tim";
                conn = new SqlConnection(_localConnectionString);
                SqlCommand cmdGet = new SqlCommand(qryGet, conn);
                conn.Open();
                da = new SqlDataAdapter(cmdGet);
                da.Fill(dtDailyPrices);

                /* Intercept error for missing price data */
                if (dtDailyPrices.Rows.Count == 0)
                {
                    ProcessingError?.Invoke(this, new ProcessingErrorEventArgs($"No [{_tsChartTable}] data for " + symbol));
                    return false;
                }

                /* Future non-composite normal contract price history =============================== */
                if (thisIsFuture) 
                {
                    dtFutureContract = dtDailyPrices.Clone();

                    /* Get prices from sql TSchart */
                    string qryFutureContract =
 $@"SELECT Dt, Ope, Hi, Lo, Clos FROM [{_tsChartTable}]
WHERE Sym = '{savedSymbol}' 
AND BarInterval = '01 day'  
ORDER BY Dt, Tim";
                    SqlCommand cmdFutureContract = new SqlCommand(qryFutureContract, conn);
                    da = new SqlDataAdapter(cmdFutureContract);
                    da.Fill(dtFutureContract);

                    /* Intercept error for missing price data, or get last closing price */
                    if (dtFutureContract.Rows.Count == 0)
                    {
                        ProcessingError?.Invoke(this, new ProcessingErrorEventArgs($"No [{_tsChartTable}] data for future " + savedSymbol));
                        return false;
                    }
                    else 
                    {
                        int lastRec = dtFutureContract.Rows.Count - 1;
                        FutureLastClose = Convert.ToDouble(dtFutureContract.Rows[lastRec]["Clos"]);
                    }
                }
                /* ================================================================================== */

                /* Make array of prices */
                long oneBaseIdx = 0;
                var dayCount = dtDailyPrices.Rows.Count;
                var opHiLoClos = new double[MaxDays, 4];

                foreach (DataRow ro in dtDailyPrices.Rows)
                {
                    oneBaseIdx = 1 + dtDailyPrices.Rows.IndexOf(ro);
                    opHiLoClos[oneBaseIdx, 0] = Convert.ToDouble(ro["Ope"]);
                    opHiLoClos[oneBaseIdx, 1] = Convert.ToDouble(ro["Hi"]);
                    opHiLoClos[oneBaseIdx, 2] = Convert.ToDouble(ro["Lo"]);
                    opHiLoClos[oneBaseIdx, 3] = Convert.ToDouble(ro["Clos"]);
                }

                /* final closing price used for buy/sel order */                
                savedLastClose = thisIsFuture ? FutureLastClose : opHiLoClos[oneBaseIdx, 3];                

                /* Develop standard deviation */
                var priceList = new List<double>();
                for (long i = Math.Max(2, dayCount - SliceSize - LookAhead); i <= dayCount; i++)
                {
                    priceList.Add(opHiLoClos[i, 3] - opHiLoClos[i - 1, 3]);
                }
                StdDev = MathHelpers.StdDev(priceList);

#if DEBUG
                /* Capture StdDev for diagnostic puroposes */
                if (Environment.MachineName.ToString() == "MV5" )
                {
                    string qry =
$@"INSERT INTO StdDevCapture (Symbol, StdDev, LastUpdated)
VALUES ('{symbol.Trim()}', {StdDev.ToString()}, '{DateTime.Now.ToString()}')";

                    SqlCommand cmd = new SqlCommand(qry, conn);
                    cmd.ExecuteNonQuery();
                }
#endif
                /* initialize variables */
                double buyEntryUpper = 0, selEntryUpper = 0;
                double buyEntryLower = 999999, selEntryLower = 999999;
                double newVal, stopLimit = 0, targetLimit = 0;
                double eUpper = 0, eLower = 0;
                var orderType = TradeOrderType.Hold;
                var orderTypeZero = TradeOrderType.Hold;
                                
                /* compute TradeCommand as buy,sell,hold */
                var dllOps = new DLLops(_localConnectionString, _azureConnectionString);
                var tradeCommand = dllOps.GetBSH(symbol, opHiLoClos, dayCount, SliceSize);
                string Tcommand = tradeCommand.ToLower().Substring(0, 3);

                /* if future, convert back from continuous to discreet symbol, before data goes to SQL database  */
                if (thisIsFuture) 
                {
                    symbol = savedSymbol;
                }

                var duplicatePriceErrorCount = 0;
                var tradeDetailLookup = new Dictionary<double, TradeDetail>();
                
                numberOfTicks = tickValue > 0 ? Convert.ToInt32((BracketWidthFactor * StdDev) / tickValue) : 0;

                /* iterate below and above the recent closing price */
                for (int tick = -1 * numberOfTicks; tick <= numberOfTicks; tick++)
                {
                    newVal = savedLastClose + tick * tickValue;
                    newVal = Math.Round(newVal, decimals);
                    opHiLoClos[oneBaseIdx, 3] = newVal;

                    switch (Tcommand)
                    {
                        case "buy":
                            if (newVal < buyEntryLower) { buyEntryLower = newVal; }
                            if (newVal > buyEntryUpper) { buyEntryUpper = newVal; }
                            orderType = TradeOrderType.Buy;
                            stopLimit = newVal - BailFactor * StdDev;
                            targetLimit = newVal + ExitFactor * StdDev;
                            break;

                        case "hol":
                            break;

                        case "sel":
                            if (newVal < selEntryLower) { selEntryLower = newVal; }
                            if (newVal > selEntryUpper) { selEntryUpper = newVal; }
                            orderType = TradeOrderType.Short;
                            stopLimit = newVal + BailFactor * StdDev;
                            targetLimit = newVal - ExitFactor * StdDev;
                            break;
                    }

                    if (tick == 0)
                    {
                        orderTypeZero = orderType;
                    }
                    
                    if (Tcommand == "buy" || Tcommand == "sel") 
                    {
                        if (thisIsFuture) /* symbol is future, express limits as multiple of tick */
                        {
                            stopLimit = stopLimit.RoundTicks(tickValue, decimals);
                            targetLimit = targetLimit.RoundTicks(tickValue, decimals);
                        }
                        else /* assume symbol is stock, simple rounding to penny */
                        {
                            stopLimit = Math.Round(stopLimit, decimals);
                            targetLimit = Math.Round(targetLimit, decimals);
                        }

                        // make sure we don't have duplicate price values
                        if (!tradeDetailLookup.ContainsKey(newVal))
                        {
                            tradeDetailLookup.Add(newVal, new TradeDetail(symbol, newVal, stopLimit, targetLimit));
                        }
                        else
                        {
                            if (++duplicatePriceErrorCount <= 5)
                            {
                                ProcessingError?.Invoke(this, new ProcessingErrorEventArgs($"Duplicate [{_tradeDetailTable}] price calculated for {symbol}: {newVal}"));
                            }
                            else
                            {
                                // if it happens more than 5 times then bail on this symbol so we don't potentially spam the log thousands of times
                                ProcessingError?.Invoke(this, new ProcessingErrorEventArgs($"Duplicate [{_tradeDetailTable}] price calculated for {symbol}: {newVal}. Exit processing for this symbol."));
                                return false;
                            }
                        }
                    }                    
                }                

                // update TradeDetail table
                if (tradeDetailLookup.Any())
                {
                    // only purge existing records for buys and sells, for holds leave the records for data retention
                    var qryDelete = $"DELETE FROM [{_tradeDetailTable}] WHERE [Symbol] = '{symbol.Trim()}'";
                    cmdUpdate = new SqlCommand(qryDelete, connAzure);
                    cmdUpdate.ExecuteNonQuery();

                    var tradeDetailTable = tradeDetailLookup.Values.ToDataTable();

                    /* Bulk Insert into TradeDetail and fix rounding on SQL server */
                    const SqlBulkCopyOptions bulkCopyOptions = SqlBulkCopyOptions.TableLock | SqlBulkCopyOptions.FireTriggers;
                    using (var bulkCopy = new SqlBulkCopy(_azureConnectionString, bulkCopyOptions))
                    {
                        bulkCopy.DestinationTableName = _tradeDetailTable;
                        bulkCopy.BatchSize = 4000; // 4000 is the recommended size for optimal balance of speed vs. memory
                        bulkCopy.WriteToServer(tradeDetailTable, DataRowState.Added);
                    }

                    var qryTradeDetailRoundNums =
 $@"UPDATE [{_tradeDetailTable}] SET 
 Price = ROUND(Price, {decimals}),
 StopLimit = ROUND(StopLimit, {decimals}),
 TargetLimit = ROUND(TargetLimit, {decimals}) 
 WHERE Symbol = '{symbol.Trim()}'";

                    cmdUpdate = new SqlCommand(qryTradeDetailRoundNums, connAzure);
                    cmdUpdate.ExecuteNonQuery();
                }

                /* Update TradeCoordinator */
                if (buyEntryLower == 999999) { buyEntryLower = 0; }
                if (selEntryLower == 999999) { selEntryLower = 0; }
                switch (orderType)
                {
                    case TradeOrderType.Buy:
                        eLower = buyEntryLower;
                        eUpper = buyEntryUpper;
                        break;
                    case TradeOrderType.Short:
                        eLower = selEntryLower;
                        eUpper = selEntryUpper;
                        break;
                }

                var qryUpdateTradeCoordinator =
$@"UPDATE [{_tradeCoordinatorTable}] SET
EntryUpper = {eUpper.ToString("0.##")},  
EntryLower = {eLower.ToString("0.##")},  
OrderType = '{orderTypeZero}',
TimedExitDays = {LookAhead}
WHERE Symbol = '{symbol.Trim()}'";
                cmdUpdate = new SqlCommand(qryUpdateTradeCoordinator, connAzure);
                cmdUpdate.ExecuteNonQuery();

                /* TradeCoordinator rounding */
                var qryTradeCoordinatorRoundNums =
$@"UPDATE [{_tradeCoordinatorTable}] SET
EntryUpper = ROUND(EntryUpper, {decimals}),  
EntryLower = ROUND(EntryLower, {decimals})  
WHERE Symbol = '{symbol.Trim()}'";
                cmdUpdate = new SqlCommand(qryTradeCoordinatorRoundNums, connAzure);
                cmdUpdate.ExecuteNonQuery();

                /* Update Order Status Table for one symbol */
                var qryUpdateOrderStatus =
$@"UPDATE [{_orderStatusTable}] SET [OrderExecuted] = 0, [FailedAttempts] = 0
WHERE Symbol = '{symbol.Trim()}'";
                cmdUpdate = new SqlCommand(qryUpdateOrderStatus, connAzure);
                cmdUpdate.ExecuteNonQuery();
            }
            finally
            {
                /* cleanup */
                conn?.Close();
                da?.Dispose();
                connAzure?.Close();
            }

            return true;
        }
    }
}
