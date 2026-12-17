using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using TradeStation.TradeLogic;
using System.Runtime.CompilerServices;
using Optimization;
using Optimization.Data_Management;
using Microsoft.Azure.Documents.SystemFunctions;

namespace DataManagement
{
    public class DataMgmt
    {
        public void VolatilityBySymbol_OLD() 
        {
            double thisclose;
            DataTable[] trCo = new DataTable[2];
            DataTable tsCh = DataHelpers.FetchTable("TsChart");

            trCo[0] = DataHelpers.FetchTable("TradeCoordinator");
            trCo[1] = DataHelpers.FetchTable("TradeCoordinator_Sim");

            /* iterate thru both tables; probably duplicates but it's ok */
            for (int j = 0; j <= 1; j++) 
            {
                /* iterate thru all symbols */
                foreach (DataRow dr in trCo[j].Rows)
                {
                    string Sym = dr["Symbol"].ToString();
                    string filter;
                    filter = $@"Sym = '{Sym}'";
                    DataRow[] TsChartRowArray;
                    TsChartRowArray = tsCh.Select(filter);

                    if (TsChartRowArray.Length > 0)
                    {
                        double prevClos = Convert.ToDouble(TsChartRowArray[0]["Clos"]);
                        var priceList = new List<double>();

                        /* iterate thru all closing prices */
                        /* volatility calc... https://www.investopedia.com/ask/answers/021015/how-can-you-calculate-volatility-excel.asp */
                        for (long i = 1; i <= TsChartRowArray.Length - 1; i++)
                        {
                            thisclose = Convert.ToDouble(TsChartRowArray[i]["Clos"]);
                             priceList.Add((thisclose / prevClos) - 1);
                            // // //                            
                            // alternative calc... seems to yield same results
                            // priceList.Add((thisclose / prevClos) );
                            // // //                            

                            prevClos = thisclose;
                        }
                        double StdDev = MathHelpers.StdDev(priceList);

                        /* save value to local Symbols table */
                        string qryUpdate = $@"
update Symbols set 
[Volatility] = '{StdDev}'
where Sym = '{Sym}'";
                        HomeForm.MyUpdate(qryUpdate);
                    }
                    else
                    {
                        MessageBox.Show("Missing data for symbol: " + Sym, 
                            "ERROR (process will continue)", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            MessageBox.Show("Volatility by Symbol", "Done", MessageBoxButtons.OK);
        }
       
        public void VolatilityBySymbol()
        {
            double thisclose;
            double Volatility = 0;
            DataTable[] trCo = new DataTable[2];
            DataTable tsCh = DataHelpers.FetchTable("TsChart");
            UtilityForm Util = new UtilityForm();

            Util.Show();
            Util.ButtonCloseShow(false);
            Util.Text = "Volatility Calculations";
            Util.Label1text = "Starting...";

            trCo[0] = DataHelpers.FetchTable("TradeCoordinator");
            trCo[1] = DataHelpers.FetchTable("TradeCoordinator_Sim");

            /* iterate thru both tables; probably duplicates but it's ok */
            for (int j = 0; j <= 1; j++)
            {
                /* iterate thru all symbols */
                foreach (DataRow dr in trCo[j].Rows)
                {
                    string Sym = dr["Symbol"].ToString();
                    string filter;
                    filter = $@"Sym = '{Sym}'";
                    Util.Label1text = $@"Calculating... {Sym}";
                    DataRow[] TsChartRowArray;
                    TsChartRowArray = tsCh.Select(filter);

                    if (TsChartRowArray.Length > 0)
                    {
                        //double prevClos = Convert.ToDouble(TsChartRowArray[0]["Clos"]);
                        var priceList = new List<double>();

                        /* iterate thru all closing prices */
                        /* volatility calc... https://www.investopedia.com/ask/answers/021015/how-can-you-calculate-volatility-excel.asp */
                        for (long i = 0; i <= TsChartRowArray.Length - 1; i++)
                        {
                            thisclose = Convert.ToDouble(TsChartRowArray[i]["Clos"]);
                            priceList.Add(thisclose);
                        }

                        Volatility = OptionsMath.CalculateVolatility(priceList);
                        if (Double.IsNaN(Volatility)) { Volatility = -1.0; }

                        /* save value to local Symbols table */
                        string qryUpdate = $@"
update Symbols set 
[Volatility] = '{Volatility}'
where Sym = '{Sym}'";
                        HomeForm.MyUpdate(qryUpdate);
                    }
                    else
                    {
                        MessageBox.Show("Missing data for symbol: " + Sym,
                            "ERROR (process will continue)", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            //MessageBox.Show("Volatility by Symbol", "Done", MessageBoxButtons.OK);
            Util.Label1text = $@"Done.";
            Util.ButtonCloseShow(true);
        }

        public void FuturesContinuousRolldown()
        {
            string Continuous, xSymbol, FilterSettings;
            string Symbol, BarInterval, tKey;
            string OrderType;
            long SliceSize, LookBack, LookAhead, Prcentile;
            double DeltaThreshold, BailFactor, ExitFactor, EntryUpper, EntryLower, ROIPercent;
            long MaxPositions, LossPause, BlockConsecutive, AfterLossPause;
            double RatioBuySel;
            int MaxPositionDepth, TimedExitDays;
            string[] TCtable = new string[3];
            DateTime LastUpdated;

            DataTable tblFuturesXref = DataHelpers.FetchTable("FuturesXref");
            DataTable tblTrSettings = DataHelpers.FetchTable("TrSettings");
            // // DataTable tblTradeCoordinator_Sim = DataHelpers.FetchTable("TradeCoordinator_Sim");

            UtilityForm Util = new UtilityForm();
            Util.Show();
            Util.ButtonCloseShow(false);
            Util.Text = "Futures Continuous Rolldown";
            Util.Label1text = "Starting...";

            /* Futures continuous symbols settings to futures contracts */
            foreach (DataRow dr in tblFuturesXref.Rows)
            {
                Continuous = dr["Continuous"].ToString();
                xSymbol = dr["Symbol"].ToString();
                Util.Label1text = Continuous + " => " + xSymbol;

                FilterSettings = $@"Symbol = '{Continuous.Trim()}'";
                DataRow[] SettingsArray = tblTrSettings.Select(FilterSettings);

                if (SettingsArray.Length == 1)
                {
                    Symbol = SettingsArray[0][1].ToString();
                    BarInterval = SettingsArray[0][2].ToString();
                    tKey = SettingsArray[0][3].ToString();
                    SliceSize = Convert.ToInt32(SettingsArray[0][4]);
                    LookBack = Convert.ToInt32(SettingsArray[0][5]);
                    LookAhead = Convert.ToInt32(SettingsArray[0][6]);
                    Prcentile = Convert.ToInt32(SettingsArray[0][7]);
                    DeltaThreshold = Convert.ToDouble(SettingsArray[0][8]);
                    BailFactor = Convert.ToDouble(SettingsArray[0][9]);
                    ExitFactor = Convert.ToDouble(SettingsArray[0][10]);
                    MaxPositions = Convert.ToInt32(SettingsArray[0][11]);
                    LossPause = Convert.ToInt32(SettingsArray[0][12]);
                    BlockConsecutive = Convert.ToInt32(SettingsArray[0][13]);
                    AfterLossPause = Convert.ToInt32(SettingsArray[0][14]);
                    RatioBuySel = Convert.ToDouble(SettingsArray[0][15]);

                    string qryUpdate = $@"
update TrSettings set 
[SliceSize] = '{SliceSize}',
[LookBack] = '{LookBack}',
[LookAhead] = '{LookAhead}',
[Prcentile] = '{Prcentile}',
[DeltaThreshold] = '{DeltaThreshold}',
[BailFactor] = '{BailFactor}',
[ExitFactor] = '{ExitFactor}',
[MaxPositions] = '{MaxPositions}',
[LossPause] = '{LossPause}',
[BlockConsecutive] = '{BlockConsecutive}',
[AfterLossPause] = '{AfterLossPause}',
[RatioBuySel] = '{RatioBuySel}'
where Symbol = '{xSymbol}' and BarInterval = '{BarInterval}' and tKey = '{tKey}'  ";
                    HomeForm.MyUpdate(qryUpdate, Optimization.Properties.Settings.Default.AzureConnString);
                }
                else
                {
                    Util.Close();
                    MessageBox.Show("Could not get record from TrSettings for  " + Continuous,
                        "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            TCtable[1] = "TradeCoordinator";
            TCtable[2] = "TradeCoordinator_Sim";

            for (int n = 1; n <= 2; n++)
            {
                DataTable tblTradeCoordinator = DataHelpers.FetchTable(TCtable[n]);

                foreach (DataRow dr in tblFuturesXref.Rows)
                {
                    Continuous = dr["Continuous"].ToString();
                    xSymbol = dr["Symbol"].ToString();
                    Util.Label1text = Continuous + " => " + xSymbol;

                    FilterSettings = $@"Symbol = '{Continuous.Trim()}'";
                    DataRow[] SettingsArray = tblTradeCoordinator.Select(FilterSettings);

                    if (SettingsArray.Length == 1)
                    {
                        Symbol = SettingsArray[0]["Symbol"].ToString();
                        EntryUpper = Convert.ToDouble(SettingsArray[0]["EntryUpper"]);
                        EntryLower = Convert.ToDouble(SettingsArray[0]["EntryLower"]);
                        OrderType = SettingsArray[0]["OrderType"].ToString();
                        ROIPercent = Convert.ToDouble(SettingsArray[0]["ROIPercent"]);
                        MaxPositionDepth = Convert.ToInt32(SettingsArray[0]["MaxPositionDepth"]);
                        TimedExitDays = Convert.ToInt32(SettingsArray[0]["TimedExitDays"]);
                        LastUpdated = DateTime.Now;

                        string qryUpdate = $@"
update {TCtable[n]} set 
[EntryUpper] = {EntryUpper},
[EntryLower] = {EntryLower},
[OrderType] = '{OrderType}',
[ROIPercent] = {ROIPercent},
[MaxPositionDepth] = {MaxPositionDepth},
[TimedExitDays] = {TimedExitDays},
[LastUpdated] = '{LastUpdated}'
where Symbol = '{xSymbol}' ";
                        HomeForm.MyUpdate(qryUpdate, Optimization.Properties.Settings.Default.AzureConnString);
                    }
                }

                Util.Label1text = "Computing opportunity values for table:  " + TCtable[n];
                Optimization.OptimizationResults Oo = new Optimization.OptimizationResults();
                Oo.TradeCoordinator_Opportunity_Sort(TCtable[n]);
            }

            Util.Label1text = "Done";
            Util.ButtonCloseShow(true);
        }

        public void SQLstoredProcedure() 
        {
            //string LocalConnectionString = Optimization.Properties.Settings.Default.TradingConnectionString;

            //using (SqlConnection conn = new SqlConnection(LocalConnectionString))
            //{
            //    /* code model... http://csharp-station.com/Tutorial/AdoDotNet/Lesson07 */
            //    conn.Open(); 
            //    SqlCommand cmd = new SqlCommand($@"MyProcedure", conn);
            //    cmd.CommandType = CommandType.StoredProcedure;
            //    var rdr = cmd.ExecuteReader();
            //}
       
            MessageBox.Show("Demo01", "Done");
        }

        public void Symbol_Data_Purge() 
        {
            Optimization.DataManagement.Symbol_Data sform = new Optimization.DataManagement.Symbol_Data();
            sform.Show();
        }

        public void CorrelationStudy() 
        {
            string sqlString;
            string Symbol;
            double TotalGainLoss, WinLossRatio;
            DataTable tblSummary = new DataTable();
            DataTable tblSymbols = new DataTable();

            UtilityForm Util = new UtilityForm();
            Util.Show();
            Util.ButtonCloseShow(false);
            Util.Text = "Coorelation Study";

            Util.Label1text = "Starting...";

            /* Sql connection for correlation capture */
            SqlConnection conn2 = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString);
            conn2.Open();

            /* Purge previous records */
            string sqlPurge = $@"Delete from CorrelationCapture";
            SqlCommand cmdPurge = new SqlCommand(sqlPurge, conn2);
            cmdPurge.ExecuteNonQuery();

            /* Get list of unique symbols from Summary */
            sqlString = $@"
SELECT DISTINCT Sym
FROM Summary
ORDER BY Sym";
            using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblSymbols);
            }

            /* Iterate thru list, compute Correlation for each Symbol */
            foreach (DataRow ro in tblSymbols.Rows) 
            {
                Symbol = ro["Sym"].ToString();
                Util.Label1text = "doing... " + Symbol;

                sqlString = $@"
SELECT * 
FROM Summary  
WHERE Sym = '{Symbol}' 
ORDER BY DataSetIndex";
                using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
                using (var cmd = new SqlCommand(sqlString, sqlConn))
                {
                    var myAdapter = new SqlDataAdapter(cmd);
                    myAdapter.Fill(tblSummary);
                }

                int i = 0;
                int j = 0;
                int n = tblSummary.Rows.Count;
                double[] tGain = new double[n];
                double[] wRatio = new double[n];
                foreach (DataRow roe in tblSummary.Rows) 
                {
                    j = i++;
                    TotalGainLoss = Convert.ToDouble(roe["TotalGainLoss"]);
                    WinLossRatio = Convert.ToDouble(roe["WinLossRatio"]);
                    tGain[j] = TotalGainLoss;
                    wRatio[j] = WinLossRatio;
                }

                var Correlation = CorrelationCoeff(tGain, wRatio);
                string qry =
$@"INSERT INTO [CorrelationCapture] 
([Symbol], [Correlation])
VALUES
('{Symbol.Trim()}', {Correlation})";
                SqlCommand cmd2 = new SqlCommand(qry, conn2);
                cmd2.ExecuteNonQuery();
                tblSummary.Clear();
            }

            Util.Label1text = "Done.";
            Util.ButtonCloseShow(true);
        }

        public double CorrelationCoeff(double[] array1, double[] array2)
        {
            /* https://stackoverflow.com/questions/17447817/correlation-of-two-arrays-in-c-sharp */
            /* https://www.socscistatistics.com/tests/pearson/default2.aspx */

            if (array1.Length != array2.Length)
                throw new ArgumentException("values must be the same length");

            var avg1 = array1.Average();
            var avg2 = array2.Average();

            var sum1 = array1.Zip(array2, (x1, y1) => (x1 - avg1) * (y1 - avg2)).Sum();

            var sumSqr1 = array1.Sum(x => Math.Pow((x - avg1), 2.0));
            var sumSqr2 = array2.Sum(y => Math.Pow((y - avg2), 2.0));

            var result = sum1 / Math.Sqrt(sumSqr1 * sumSqr2);

            return result;
        }
    }
}
