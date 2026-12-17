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
using System.Dynamic;

namespace OptimRanking

{
    class OptimRank
    {
        readonly Stopwatch stopWatch = new Stopwatch();
        string Symbol;

        double RecCount_Weight, TotalGainLoss_Weight, StdDev_Weight, WinLossRatio_Weight, ROIpct_Weight;
        double MinTrades, MinRatio;

        public void RankMangerForm_GoButton()
        {
            GetWeights();
            InitializeTables();
            Ranking(Optimization.Data_Management.RankManagerForm.rankManagerForm);
        }

        public void GetWeights() 
        {
            /* Populate weight and other variables from SQL table */
            DataTable rw = DataHelpers.FetchTable("RankingValues");
            foreach (DataRow drow in rw.Rows) 
            {
                string D = drow["Description"].ToString();
                double W = Convert.ToDouble(drow["Value"]);

                switch (D) 
                {
                    case "RecCount_Weight":
                        RecCount_Weight = W;
                        break;

                    case "TotalGainLoss_Weight":
                        TotalGainLoss_Weight = W;
                        break;

                    case "StdDev_Weight":
                        StdDev_Weight = W;
                        break;

                    case "WinLossRatio_Weight":
                        WinLossRatio_Weight = W;
                        break;

                    case "ROIpct_Weight":
                        ROIpct_Weight = W;
                        break;

                    case "MinTrades":
                        MinTrades = W;
                        break;

                    case "MinRatio":
                        MinRatio = W;
                        break;

                    default:
                        /* nothing.. error */
                        break;
                }
            }
        }

        public void InitializeTables() 
        {
            /* Purge records from tables: SummaryRanks, RankingFails */
            SqlCommand sqlCmd;

            using (SqlConnection sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            {
                sqlCmd = new SqlCommand
                {
                    CommandType = CommandType.Text,
                    CommandText = "DELETE FROM SummaryRanks",
                    Connection = sqlConn
                };
                sqlConn.Open();
                sqlCmd.ExecuteNonQuery();
                sqlConn.Close();

                sqlCmd = new SqlCommand
                {
                    CommandType = CommandType.Text,
                    CommandText = "DELETE FROM RankingFails",
                    Connection = sqlConn
                };
                sqlConn.Open();
                sqlCmd.ExecuteNonQuery();
                sqlConn.Close();
            }
        }
    
        public void Ranking(RankManagerForm rankForm)
        {
            const int subSetNumberOfRex = 25;
            bool firstPass = true;
            int rexToDo = 0;
            int rexDone = 0;
            string sqlString;
            string elapsedTime;
            string ListOfFailures = "";
            string sqlFailures = "";

            stopWatch.Start();
            TimeSpan ts = stopWatch.Elapsed;
            DataTable tblSummary = new DataTable();
            DataTable tblSymbols = new DataTable();

            rankForm.Show();
            rankForm.ButtonCloseShow(false);
            rankForm.Text = "Optimization Summary Ranking";

            /* Get list of unique symbols from Summary */
            sqlString = $@"
SELECT DISTINCT Sym
FROM Summary
ORDER BY Sym";

            // // // // // // // TESTING, DEBUG CODE
//            sqlString = $@"
//SELECT DISTINCT Sym
//FROM Summary
//where Sym in ('HPQ','NKE','IAU','TSLA')
//ORDER BY Sym";
            // // // // // // //

            using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblSymbols);
            }
            rexToDo = tblSymbols.Rows.Count;

            /* Iterate thru symbol list, develop ranking for each */
            foreach (DataRow ro in tblSymbols.Rows)
            {
                Symbol = ro["Sym"].ToString().Trim();
                ts = stopWatch.Elapsed;
                elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds);
                
                /* User feedback */
                rankForm.Label1text = "Doing symbol    " + Symbol;
                rankForm.Label1text += "\n  Elapsed time hh:mm:ss =  ";
                rankForm.Label1text += elapsedTime;
                rankForm.Label1text += "\n  Records done =  " + rexDone.ToString() + "  of  " + rexToDo.ToString();

                /* Get Summary records for one symbol */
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

                /* Add columns for ranking first time only; table is re-used */
                if (firstPass)
                {
                    tblSummary.Columns.Add("RecCount_Rank", typeof(double));
                    tblSummary.Columns.Add("TotalGainLoss_Rank", typeof(double));
                    tblSummary.Columns.Add("StdDev_Rank", typeof(double));
                    tblSummary.Columns.Add("WinLossRatio_Rank", typeof(double));
                    tblSummary.Columns.Add("ROIpct_Rank", typeof(double));
                    tblSummary.Columns.Add("Composite_Rank", typeof(double));
                    firstPass = false;
                }

                /* Row ranks for columns noted */
                MakeRank(ref tblSummary, "RecCount", "asc", 15, false);
                MakeRank(ref tblSummary, "TotalGainLoss", "asc", 16, false);
                MakeRank(ref tblSummary, "StdDev", "desc", 17, false);
                MakeRank(ref tblSummary, "WinLossRatio", "asc", 18, false);
                MakeRank(ref tblSummary, "ROIpct", "asc", 19, false); 
                CompositeRank(ref tblSummary, 20, true);
                tblSummary.DefaultView.Sort = "Composite_Rank  desc";
                tblSummary.DefaultView.RowFilter = 
                    "WinLossRatio > " + MinRatio.ToString() + " AND " +
                    "RecCount > " + MinTrades.ToString();
                DataTable tblSortedAndFiltered = tblSummary.DefaultView.ToTable();

                /* Make subset tables of best row(s) and do updates */
                if (tblSortedAndFiltered.Rows.Count > 0)
                {
                    DataTable tblSubset =
                        tblSortedAndFiltered.AsEnumerable()
                        .Where(n => n.Field<double>("Composite_Rank") > 0)
                        .Select(n => n)
                        .OrderByDescending(n => n.Field<double>("Composite_Rank"))
                        .Take(subSetNumberOfRex)
                        .CopyToDataTable();

                    Table2Sql(tblSubset, "SummaryRanks");
                    tblSubset.Clear();

                    DataTable tblTopRow =
                        tblSortedAndFiltered.AsEnumerable()
                        .Where(n => n.Field<double>("Composite_Rank") > 0)
                        .Select(n => n)
                        .OrderByDescending(n => n.Field<double>("Composite_Rank"))
                        .Take(1)
                        .CopyToDataTable();

                    DataRow RowZero = tblTopRow.Rows[0];
                    double ROIpct = Convert.ToDouble(RowZero["ROIpct"]);
                    long DataSetIndex = Convert.ToInt64(RowZero["DataSetIndex"]);
                    UpdateAzureTables(DataSetIndex, ROIpct);
                    tblTopRow.Clear();

                }
                else 
                {
                    //MessageBox.Show("Zero records in table for symbol = " + Symbol, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    ListOfFailures += Symbol + " ";
                    sqlFailures += $@"insert into RankingFails (Symbol) values ('{Symbol}')" + "\n";
                }

                tblSummary.Clear();
                rexDone += 1;
            }

            /* Process done, user feedback */
            if (ListOfFailures.Length > 0) 
            { 
                MessageBox.Show(ListOfFailures, "LIST OF SYMBOLS THAT FAILED TO MEET MINIMUMS", MessageBoxButtons.OK, MessageBoxIcon.Error);

                string connString = Optimization.Properties.Settings.Default.TradingConnectionString;
                SqlConnection conn = new SqlConnection(connString);
                conn.Open();
                SqlCommand cmdUpdate = new SqlCommand(sqlFailures, conn);
                SqlDataAdapter da = new SqlDataAdapter(cmdUpdate);
                da.UpdateCommand = cmdUpdate;
                da.UpdateCommand.ExecuteNonQuery();
                conn.Close();
                da.Dispose();
            }

            System.Media.SystemSounds.Beep.Play();
            elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds);
            rankForm.Label1text = "Done.";
            rankForm.Label1text += "\n  Elapsed time hh:mm:ss = ";
            rankForm.Label1text += elapsedTime;
            rankForm.ButtonCloseShow(true);
        }

        void Table2Sql(DataTable dt, string tableName) 
        {
            DataTable tblSummaryRanks = new DataTable();
            using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            using (var bulkCopy = new SqlBulkCopy(sqlConn))
            {
                sqlConn.Open();
                bulkCopy.DestinationTableName = "dbo." + tableName;
                bulkCopy.WriteToServer(dt);
            }

        }

        void CompositeRank(ref DataTable dt, int KolNum, bool Dump2text) 
        {
            DataRow[] roArray = null;
            roArray = (from r in dt.AsEnumerable()
                       orderby r[KolNum] ascending
                       select r).ToArray();

            /* Iterate thru table rows */
            for (int i = 1; i <= roArray.Length; i++)
            {

                double RecCount_Rank        = Convert.ToDouble(roArray[i - 1][15]);
                double TotalGainLoss_Rank   = Convert.ToDouble(roArray[i - 1][16]);
                double StdDev_Rank          = Convert.ToDouble(roArray[i - 1][17]);
                double WinLossRatio_Rank    = Convert.ToDouble(roArray[i - 1][18]);
                double ROIpct_Rank          = Convert.ToDouble(roArray[i - 1][19]);

                /* Composite weighted rank is calculated */
                double Composite_Rank = 0 +
                    RecCount_Rank * RecCount_Weight +
                    TotalGainLoss_Rank * TotalGainLoss_Weight +
                    StdDev_Rank * StdDev_Weight +
                    WinLossRatio_Rank * WinLossRatio_Weight +
                    ROIpct_Rank * ROIpct_Weight;

                roArray[i - 1][KolNum] = Composite_Rank;
            }

            /* conditionally create diagnostic file */
            if (Dump2text)
            {
                DataRow[] roArray2 = roArray.OrderByDescending(dr => dr[1]).ToArray();
                RowArrayToTable(roArray2, "SummaryRanks");
            }
        }

        void MakeRank(ref DataTable dt, string KolData, string Direction, int KolRank, bool Dump2text)
        {
            DataRow[] roArray = null;

            /* create row array ascending or descending based on designate column Kol */
            switch (Direction) 
            {
                case "asc":
                    roArray = (from r in dt.AsEnumerable()
                                         orderby r[KolData] ascending
                                         select r).ToArray();
                    break;

                case "desc":
                    roArray = (from r in dt.AsEnumerable()
                                         orderby r[KolData] descending
                                         select r).ToArray();
                    break;
            }

            /* iterate thru row array and write rank from 1 to end */
            for (int i = 1; i <= roArray.Length; i++)
            {
                roArray[i - 1][KolRank] = i;
            }

            /* conditionally create diagnostic file */
            if (Dump2text) 
            {
                DataRow[] roArray2 = roArray.OrderByDescending(dr => dr[1]).ToArray();
                RowArrayToText(roArray2, "ranks");
            }
        }

        void UpdateAzureTables(long DataSetIndex, double ROIpct)
        {
            /* Get values from OptimLoop */
            string qry = $@"
SELECT Pkey, Machine, Idx, TimeStamp, Symbol, 
barInterval, sliceSize, lookBack, lookAhead, 
Prcentile, deltaThreshold, 
BailFactor, ExitFactor, MaxPositions
FROM Trading.dbo.OptimLoop
where Symbol = '{Symbol}' and BarInterval = '01 day' and Idx = {DataSetIndex}
";
            string connString = Optimization.Properties.Settings.Default.TradingConnectionString;
            DataTable tblOptimLoop = new DataTable();
            using (var sqlConn = new SqlConnection(connString))
            using (var sqlCmd = new SqlCommand(qry, sqlConn))
            {
                var da = new SqlDataAdapter(sqlCmd); da.Fill(tblOptimLoop);
            }

            if (tblOptimLoop.Rows.Count == 1)
            {
                /* OptimLoop values to TrSettings */
                long Pkey = Convert.ToInt64(tblOptimLoop.Rows[0]["Pkey"]);
                long MaxPositionDepth = Convert.ToInt64(tblOptimLoop.Rows[0]["MaxPositions"]);
                long TimedExitDays = Convert.ToInt64(tblOptimLoop.Rows[0]["lookAhead"]);
                Optimization.OptimizationResults x = new Optimization.OptimizationResults();
                var OptRes = x.optimizationResults;
                OptRes.TrSettings_Update(Pkey);

                /* OptimLoop values to TradeCoordinator (ROI forced to zero because it gets updated by another process) */
                OptRes.TradeCoordinator_Update("TradeCoordinator", Symbol, 0, MaxPositionDepth, TimedExitDays);
                OptRes.TradeCoordinator_Update("TradeCoordinator_Sim", Symbol, 0, MaxPositionDepth, TimedExitDays);
            }
            else
            {
                string Msg = "Not exactly one record found in OptimLoop table for Symbol = ";
                Msg += Symbol;
                Msg += "  DataSetIndex = " + DataSetIndex.ToString();
                MessageBox.Show(Msg, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw new System.Exception(Msg);
            }
        }

        void RowArrayToTable(DataRow[] roArray2, string tableName)
        {
            /* make empty table for diagnostics and debug */
            DataTable tblSummaryRanks = new DataTable();
            string sqlString = $@"
SELECT * 
FROM SummaryRanks  
WHERE Pkey = -1 ";
            using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblSummaryRanks);
            }

            /* stuff table with intermediate data */
            foreach (DataRow row in roArray2)
            {
                tblSummaryRanks.ImportRow(row);
            }

        }

        void RowArrayToText(DataRow[] roArray, string fileName) 
        {
            /* this is module is superseded; was used for diagnostic and debug */
            int Len = -1 + roArray.GetLength(0);
            int Wid = -1 + roArray[0].ItemArray.GetLength(0);
            string csvPath = @"c:\@temp\" + fileName + "_" + Symbol.Trim() + ".csv";
            string bigString = "";
            string txt = "";

            for (int i = 0; i <= Len; i++) 
            {
                for (int j = 0; j <= Wid; j++) 
                {
                    txt = roArray[i].ItemArray[j].ToString().Trim();
                    bigString += txt + ", ";
                }

                bigString += "\r\n";
            }
           
            File.WriteAllText(csvPath, bigString, Encoding.UTF8);

        }

    }
}
