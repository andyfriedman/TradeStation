using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Data.SqlClient;
using System.Media;
using System.Diagnostics;
using System.Threading;
using System.Globalization;
using System.Reflection;
using TradeStation.TradeLogic;

namespace Optimization
{
    partial class HomeForm
    {
        public static string ParamSet;
        public static DataTable tblLoopCume = new DataTable();
        public static DataTable tblTrSettings;
        public static long iterationGoal;
        public static string[,] ParamsArray = new string[999000, 12];    /* arbitrary limit */
        public static string[] ParamsType = new string[12]
            {"int", "int", "long", "long", "long","long", "double", "double", "long","double", "double", "long" };

        void CommonStart(string Action)
        {
            int MyIntSymbol = 0;
            string MyStringSymbol = "";
            string AssetType = "";
            int MyIntBarInterval = 0;
            string MyStringBarInterval = "";
            bool foundLiveRec = false;
            long sliceSize = 0;
            long lookBack = 0;
            long lookAhead = 0;
            long Prcentile = 0;
            double deltaThreshold = 0;
            double BailFactor = 0;
            double ExitFactor = 0;
            long lossPause;
            long BlockConsecutive;
            long AfterLossPause = 0;
            double RatioBuySel = 0;
            long MaxPositions = 0;

            TradeSim.BarCapSave = true;


            foreach (DataGridViewRow dr in dgvSymbols2.Rows)
            {
                if ((dr.Cells[0].Value ?? false).ToString().ToLower().Trim() == "true")
                {
                    MyIntSymbol = Convert.ToInt32(dr.Cells[2].Value);
                    MyStringSymbol = (dr.Cells[3].Value.ToString().Trim());
                }
            }

            if (MyIntSymbol == 0)
            {
                _ = MessageBox.Show("No symbol selected.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (DataGridViewRow dr in dgvBarInterval2.Rows)
            {
                if ((dr.Cells[0].Value ?? false).ToString().ToLower().Trim() == "true")
                {
                    MyIntBarInterval = Convert.ToInt32(dr.Cells[2].Value);
                    MyStringBarInterval = (dr.Cells[3].Value.ToString().Trim());
                }
            }

            if (MyIntBarInterval == 0)
            {
                _ = MessageBox.Show("No interval selected.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (DataGridViewRow dr in dgvTrSettings2.Rows)
            {
                //Debug.Print((dr.Cells[1].Value ?? "--").ToString().Trim());
                //Debug.Print((dr.Cells[2].Value ?? "--").ToString().Trim());
                //Debug.Print((dr.Cells[3].Value ?? "--").ToString().Trim());

                if (
                    (dr.Cells[1].Value ?? String.Empty).ToString().Trim() == MyStringSymbol
                    && (dr.Cells[2].Value ?? String.Empty).ToString().Trim() == MyStringBarInterval
                    && (dr.Cells[3].Value ?? String.Empty).ToString().Trim() == "Live".Trim()
                    )
                {
                    foundLiveRec = true;

                    sliceSize = Convert.ToInt64(dr.Cells[4].Value);
                    lookBack = Convert.ToInt64(dr.Cells[5].Value);
                    lookAhead = Convert.ToInt64(dr.Cells[6].Value);
                    Prcentile = Convert.ToInt64(dr.Cells[7].Value);
                    deltaThreshold = Convert.ToDouble(dr.Cells[8].Value);
                    BailFactor = Convert.ToDouble(dr.Cells[9].Value);
                    ExitFactor = Convert.ToDouble(dr.Cells[10].Value);
                    lossPause = Convert.ToInt64(dr.Cells[11].Value);
                    BlockConsecutive = Convert.ToInt64(dr.Cells[12].Value);
                    AfterLossPause = Convert.ToInt64(dr.Cells[13].Value);
                    RatioBuySel = Convert.ToDouble(dr.Cells[14].Value);
                    MaxPositions = Convert.ToInt64(dr.Cells[15].Value);
                }
            }

            if (foundLiveRec == false)
            {
                _ = MessageBox.Show("Cannot locate 'Live' record type.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var symbol = GetSym(MyIntSymbol.ToString());
            switch (Action)
            {
                case "SingleLoop":
                    if (btnDelThisSym.Checked) { PurgePreviousRex(symbol); }
                    Table2sql("BarCapture", new DataTable(), -1, true, symbol);

                    string GotProblem = SymParameters(MyIntSymbol, MyIntBarInterval, sliceSize, lookBack, lookAhead,
                            Prcentile, BailFactor, ExitFactor, MaxPositions,
                            deltaThreshold, RatioBuySel, AfterLossPause);

                    if (GotProblem.Length > 0)
                    { MessageBox.Show(GotProblem, "ERROR!"); }
                    else 
                    { 
                        //_ = MessageBox.Show("Single loop DONE", "DONE", MessageBoxButtons.OK, MessageBoxIcon.Exclamation); 
                    }

                    this.label_iterations.Text = "Single loop done.";
                    break;

                case "OrderMatrix":
                    this.BackColor = Color.LightCyan;
                    this.Refresh();

                    /* Symbols table row for this symbol */
                    DataRow[] symRow;
                    Symbols = DataHelpers.FetchTable("Symbols");
                    symRow = Symbols.Select($@"tKey = '{MyIntSymbol.ToString().PadLeft(3, '0')}'");
                    string category = symRow[0]["Category"].ToString();

                    /* Set default asset type for Equities */
                    if (category == "EQT" || category == "OTC") { AssetType = "Equity"; }
                    else { AssetType = "Future"; }

                    /* Delete all previous records in detail table for one Symbol  */
                    SqlConnection connAzure = new SqlConnection(Properties.Settings.Default.AzureConnString);
                    connAzure.Open();
                    var qryDelete = $@"DELETE FROM [TradeDetail_Sim] where Symbol = '{symbol.ToString()}' ";
                    SqlCommand cmdUpdate = new SqlCommand(qryDelete, connAzure) { CommandTimeout = 60 }; /* allow one minute to purge large file over internet */
                    cmdUpdate.ExecuteNonQuery();

                    /* OrderMatrix for one Symbol  */
                    var orderMatrix = new OrderMatrix(Properties.Settings.Default.TradingConnectionString, Properties.Settings.Default.AzureConnString);
                    orderMatrix.Progress += OrderMatrix_Progress;
                    orderMatrix.ProcessingError += OrderMatrix_ProcessingError;
                    orderMatrix.PriceLoop(symbol, sliceSize, lookAhead, BailFactor, ExitFactor, AssetType);

                    this.BackColor = Color.FromName("Control");
                    this.lblStatus.Text = "DONE - " + symbol.ToString().Trim();
                    this.Refresh();
                    break;
            }
        }

        void SerialOptimizer()
        {
            object[] Prm = new object[12];
            TradeSim.BarCapSave = false;

            _ = Iterate("count");
            _ = Iterate("make array");
            if (btnDelThisSym.Checked) { PurgePreviousRex(GetSym(ParamsArray[1, 1].ToString())); }
            StartETA();

            /* loop thru parameters array until empty cell */
            for (int i = 0; i < ParamsArray.GetLength(0); i++)
            {
                if (ParamsArray[i, 0] == null) { return; }

                for (int j = 1; j < ParamsType.Length; j++)
                {
                    switch (ParamsType[j - 1])
                    {
                        case "int":
                            Prm[j] = Convert.ToInt32(ParamsArray[i, j]);
                            break;
                        case "long":
                            Prm[j] = Convert.ToInt64(ParamsArray[i, j]);
                            break;
                        case "double":
                            Prm[j] = Convert.ToDouble(ParamsArray[i, j]);
                            break;
                    }
                }

                int Symbol = (int)Prm[1];
                int BarInterval = (int)Prm[2];
                long SliceSize = (long)Prm[3];
                long LookBack = (long)Prm[4];
                long LookAhead = (long)Prm[5];
                long Prcentile = (long)Prm[6];
                double BailFactor = (double)Prm[7];
                double ExitFactor = (double)Prm[8];
                long MaxPositions = (long)Prm[9];
                double DeltaThreshold = (double)Prm[10];
                double RatioBuySel = (double)Prm[11];
                long LossPause = 0;
                long AfterLossPause = 0;
                string StringSymbol = "none";
                string StringBarinterval = "none";
                TradeSim tradeSim = new TradeSim();

                foreach (DataRow roSym in Symbols.Rows)
                {
                    if (Symbol.ToString().PadLeft(3, '0').Trim() == roSym["tKey"].ToString().PadLeft(3, '0').Trim())
                    {
                        StringSymbol = roSym["Sym"].ToString().Trim();
                    }
                }

                foreach (DataRow roBar in BarIntervals.Rows)
                {
                    if (BarInterval.ToString().Trim() == roBar["tKey"].ToString().Trim())
                    {
                        StringBarinterval = roBar["BarInterval"].ToString().Trim();
                        skipBoundaries = (Boolean)roBar["skipBoundaries"];
                    }
                }

                ParamSet = "";
                ParamSet += StringSymbol + ",";
                ParamSet += StringBarinterval + ",";
                ParamSet += SliceSize.ToString() + ",";
                ParamSet += LookBack.ToString() + ",";
                ParamSet += LookAhead.ToString() + ",";
                ParamSet += Prcentile.ToString() + ",";
                ParamSet += BailFactor.ToString() + ",";
                ParamSet += ExitFactor.ToString() + ",";
                ParamSet += MaxPositions.ToString() + ",";
                ParamSet += DeltaThreshold.ToString();

                tradeSim.SimLoop(
                    StringSymbol, StringBarinterval,
                    SliceSize, LookBack, LookAhead, Prcentile,
                    DeltaThreshold, BailFactor, ExitFactor, MaxPositions, LossPause,
                    AfterLossPause, RatioBuySel, false, ParamSet);

                TradeSim.SerialNum += 1;
                UpdateETA();

                ParamsArray[i, 0] = "d";  /* d = done */
            }
        }

        private string Iterate(string Goal)
        {
            // // tblTrSettings = trSettingsTableAdapter.GetData();
            // // tblTrSettings = DataHelpers.FetchTable("TrSettings");

            tblTrSettings = new DataTable();
            string sqlString =
            $@"
SELECT 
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
FROM {_SQLtempTableName}
ORDER BY
CASE WHEN ISNUMERIC(Symbol) = 0 THEN trim(Symbol) + trim(BarInterval) + trim(tkey) END ASC,
CASE WHEN ISNUMERIC(Symbol) = 1 THEN Idx END ASC";
            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString)) 
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblTrSettings);
            }



            string GotProblem;
            int i = 0;

            Debug.Print("=====================");
            for (var num1 = Prms("Symbol").Strt; num1 <= Prms("Symbol").Trgt; num1 += Prms("Symbol").Incr)
            {
                for (var num2 = Prms("BarInterval").Strt; num2 <= Prms("BarInterval").Trgt; num2 += Prms("BarInterval").Incr)
                {
                    for (var num3 = Prms("SliceSize").Strt; num3 <= Prms("SliceSize").Trgt; num3 += Prms("SliceSize").Incr)
                    {
                        for (var num4 = Prms("LookBack").Strt; num4 <= Prms("LookBack").Trgt; num4 += Prms("LookBack").Incr)
                        {
                            for (var num5 = Prms("LookAhead").Strt; num5 <= Prms("LookAhead").Trgt; num5 += Prms("LookAhead").Incr)
                            {
                                for (double num6 = Prms("Prcentile").Strt; num6 <= Prms("Prcentile").Trgt; num6 += Prms("Prcentile").Incr)
                                {
                                    for (var num7 = Prms("BailFactor").Strt; num7 <= Prms("BailFactor").Trgt; num7 += Prms("BailFactor").Incr)
                                    {
                                        for (var num8 = Prms("ExitFactor").Strt; num8 <= Prms("ExitFactor").Trgt; num8 += Prms("ExitFactor").Incr)
                                        {
                                            for (var num9 = Prms("MaxPositions").Strt; num9 <= Prms("MaxPositions").Trgt; num9 += Prms("MaxPositions").Incr)
                                            {
                                                for (var num10 = Prms("DeltaThreshold").Strt; num10 <= Prms("DeltaThreshold").Trgt; num10 += Prms("DeltaThreshold").Incr)
                                                {
                                                    for (var num11 = Prms("RatioBuySel").Strt; num11 <= Prms("RatioBuySel").Trgt; num11 += Prms("RatioBuySel").Incr)
                                                    {
                                                        if (Goal == "calc")
                                                        {
                                                            //Debug.Print(
                                                            //    " " + num1.ToString().Trim() + ", " +
                                                            //    " " + num2.ToString().Trim() + ", " +
                                                            //    " " + num3.ToString().Trim() + ", " +
                                                            //    " " + num4.ToString().Trim() + ", " +
                                                            //    " " + num5.ToString().Trim() + ", " +
                                                            //    " " + num6.ToString().Trim() + ", " +
                                                            //    " " + num7.ToString().Trim() + ", " +
                                                            //    " " + num8.ToString().Trim() + ", " +
                                                            //    " " + num9.ToString().Trim() + ", " +
                                                            //    " " + num10.ToString().Trim() + ", " +
                                                            //    " " + num11.ToString().Trim());
                                                            GotProblem = SymParameters(
                                                                (int)num1, (int)num2, (long)num3, (long)num4, (long)num5,
                                                                (long)num6, (double)num7, (double)num8, (long)num9,
                                                                (double)num10, (double)num11, (long)0);

                                                            if (GotProblem.Length > 0) { return GotProblem; }
                                                        }
                                                        else if (Goal == "count")
                                                        {
                                                            //Debug.Print(
                                                            //    " " + num1.ToString().Trim() + ", " +
                                                            //    " " + num2.ToString().Trim() + ", " +
                                                            //    " " + num3.ToString().Trim() + ", " +
                                                            //    " " + num4.ToString().Trim() + ", " +
                                                            //    " " + num5.ToString().Trim() + ", " +
                                                            //    " " + num6.ToString().Trim() + ", " +
                                                            //    " " + num7.ToString().Trim() + ", " +
                                                            //    " " + num8.ToString().Trim() + ", " +
                                                            //    " " + num9.ToString().Trim() + ", " +
                                                            //    " " + num10.ToString().Trim() + ", " +
                                                            //    " " + num11.ToString().Trim());
                                                            iterationGoal += 1;

                                                            if (iterationGoal >= ParamsArray.GetLength(0))
                                                            {
                                                                MessageBox.Show("ERROR: Too many rows for ParamsArray.", "PROGRAM ENDS");
                                                                Application.ExitThread();
                                                                Application.Exit();
                                                                Environment.Exit(0);
                                                                HomeForm.homeForm.Close();
                                                            }
                                                        }

                                                        else if (Goal == "make array") 
                                                        {
                                                            ParamsArray[i, 0] = "u";
                                                            ParamsArray[i, 1] = num1.ToString().Trim();
                                                            ParamsArray[i, 2] = num2.ToString().Trim();
                                                            ParamsArray[i, 3] = num3.ToString().Trim();
                                                            ParamsArray[i, 4] = num4.ToString().Trim();
                                                            ParamsArray[i, 5] = num5.ToString().Trim();
                                                            ParamsArray[i, 6] = num6.ToString().Trim();
                                                            ParamsArray[i, 7] = num7.ToString().Trim();
                                                            ParamsArray[i, 8] = num8.ToString().Trim();
                                                            ParamsArray[i, 9] = num9.ToString().Trim();
                                                            ParamsArray[i, 10] = num10.ToString().Trim();
                                                            ParamsArray[i, 11] = num11.ToString().Trim();

                                                            i += 1;
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }  /* end of looping */

            return String.Empty;
        }

        string SymParameters
            (int Symbol, int BarInterval, long SliceSize, long LookBack, long LookAhead,
            long Prcentile, double BailFactor, double ExitFactor, long MaxPositions,
            double DeltaThreshold, double RatioBuySel, long AfterLossPause)
        {
            string MySymbol = "none";
            string MyBarinterval = "none";
            string GotProblem;

            TradeSim tradeSim = new TradeSim();

            DataTable Symbols = DataHelpers.FetchTable("Symbols");
            foreach (DataRow roSym in Symbols.Rows)
            {
                if (Symbol.ToString().Trim() == roSym["tKey"].ToString().Trim())
                {
                    MySymbol = roSym["Sym"].ToString().Trim();
                }
            }

            DataTable BarIntervals = DataHelpers.FetchTable("BarIntervals");
            foreach (DataRow roBar in BarIntervals.Rows)
            {
                if (BarInterval.ToString().Trim() == roBar["tKey"].ToString().Trim())
                {
                    MyBarinterval = roBar["BarInterval"].ToString().Trim();
                    skipBoundaries = (Boolean)roBar["skipBoundaries"];
                }
            }

            GotProblem = tradeSim.RunSim(
                MySymbol,
                MyBarinterval,
                SliceSize,
                LookBack,
                LookAhead,
                Prcentile,
                DeltaThreshold,
                BailFactor,
                ExitFactor,
                MaxPositions,
                0,
                AfterLossPause,
                RatioBuySel
                );

            if (GotProblem.Length > 0) 
            { return GotProblem; }
                     
            TimeSpan ts = stopWatch.Elapsed;
            long TixFuture;

            string elapsedTime =
                string.Format("{0:00}:{1:00}:{2:00}",
                ts.Hours, ts.Minutes, ts.Seconds);
            this.label_Stopwatch.Text = "Elapsed time hh:mm:ss = ";
            this.label_Stopwatch.Text += elapsedTime;

            long TixElapsed = stopWatch.Elapsed.Ticks;
            if (TradeSim.SerialNum - 1000 > 0)
            { TixFuture = TixElapsed * (iterationGoal - (TradeSim.SerialNum - 1000)) / (TradeSim.SerialNum - 1000); }
            else 
            { TixFuture = 0; }
            DateTime ETA = new DateTime(TixFuture + DateTime.Now.Ticks);
            string ETAstring =
                string.Format("{0:00}:{1:00}:{2:00}  {3}  {4:00}/{5:00}/{6:00}",
                ETA.Hour, ETA.Minute, ETA.Second,
                ETA.DayOfWeek,  ETA.Month, ETA.Day, ETA.Year);
            this.label_ETA.Text = "Now = ";
            this.label_ETA.Text +=
                string.Format("{0:00}:{1:00}:{2:00}",
                DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second);
            this.label_ETA.Text += "     Est. completion = ";
            this.label_ETA.Text += ETAstring;

            this.label_iterations.Text =
              "Iterations done = "
              + (TradeSim.SerialNum - 1000).ToString()
              + "  of  " + iterationGoal.ToString();
            this.label_iterations.Update();
            this.label_iterations.Refresh();

            System.Threading.Thread.Sleep(20);
            try
            {
                System.Windows.Forms.Application.DoEvents();
            }
            catch
            {
                MessageBox.Show("Caught DoEvents exception.", "???");
            }
            System.Threading.Thread.Sleep(20);

            return GotProblem;
        }

        (double Strt, double Incr, double Trgt, Type Typ) Prms(string kol)
        {
            string filt;
            double strt, incr, trgt;
            DataRow[] rowArray;

            filt = @"tKey " + @" = '" + "Start" + @"'";
            rowArray = tblTrSettings.Select(filt);
            strt = Convert.ToDouble((rowArray[0][kol]));

            filt = @"tKey " + @" = '" + "Increment" + @"'";
            rowArray = tblTrSettings.Select(filt);
            incr = Convert.ToDouble(rowArray[0][kol]);

            filt = @"tKey " + @" = '" + "Target" + @"'";
            rowArray = tblTrSettings.Select(filt);
            trgt = Convert.ToDouble(rowArray[0][kol]);

            Type typ = rowArray[0][kol].GetType();

            if (incr == 0) incr = 999999;

            return (strt, incr, trgt, typ);
           
        }
    }
}
