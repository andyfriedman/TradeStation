using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Media;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Optimization.Properties;
using TradeStation.TradeLogic;

namespace Optimization
{
    partial class HomeForm 
    {
        void StartETA() 
        {
            Timer("start");
            TradeSim.SerialNum = 1000;
            this.label_iterations.Text = "Iterations done = " + new String(' ', 10);
            this.Refresh();
        }

        void UpdateETA() 
        {
            TimeSpan ts = stopWatch.Elapsed;
            long TixFuture;

            string elapsedTime =
                string.Format("{0:00}d {1:00}:{2:00}:{3:00}",
                ts.Days, ts.Hours, ts.Minutes, ts.Seconds);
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
                ETA.DayOfWeek, ETA.Month, ETA.Day, ETA.Year);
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
        }
       
        static void Table2sql(string tblName, DataTable tbl, long DataSetIndex, bool DeleteOnly = false, string Symbol = "")
        {
            string CmdTxt;

            /* copy tables to SQL server */
            using (SqlConnection con = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            {
                con.Open();

                /* purge out all previous records */
                if (DataSetIndex < 0)
                {
                    if (Symbol.Trim().Length == 0)
                    { 
                        CmdTxt = "DELETE FROM " + tblName 
                            + " WHERE MACHINE = '" + Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length)) + "'"; 
                    }
                    else 
                    { 
                        /* old approach, superseded */
                        CmdTxt = "DELETE FROM " + tblName 
                            + " WHERE MACHINE = '" + Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length)) + "' AND "
                            + " SYM = '" + Symbol.Trim() + "'";

                        /* new approach, no filter for machine */
                        CmdTxt = "DELETE FROM " + tblName
                            + " WHERE "
                            + " SYM = '" + Symbol.Trim() + "'";
                    }

                    SqlCommand sqlCmd = new SqlCommand
                    {
                        CommandType = CommandType.Text,
                        CommandText = CmdTxt,
                        Connection = con,
                        CommandTimeout = 300  /* allow 5 minutes, takes a long time if tables are big */
                    };
                    sqlCmd.ExecuteNonQuery();
                }

                if (DeleteOnly) { return; }

                /* copy table to SQL */
                DataRow[] rowArray;
                rowArray = tbl.Select();

                using (SqlBulkCopy bulkCopy = new SqlBulkCopy(con))
                {
                    bulkCopy.DestinationTableName = tblName;

                    try
                    {
                        bulkCopy.WriteToServer(rowArray);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.ToString(), "SQL error, " + tblName + " :");
                    }
                }
            }
        }

        string GetSym(string tKey)
        {
            string rtn;
            DataTable Dt;
            Dt = DataHelpers.FetchTable("Symbols");
            DataRow[] Dr = Dt.Select("tKey = '" + tKey.PadLeft(3, '0').Trim() + "'");

            if (Dr.Length > 0)
            { rtn = Dr[0]["Sym"].ToString().Trim(); }
            else
            { rtn = "nul"; }
            
            return (rtn);
        }

        int GetInt(string Sym)
        {
            int rtn;
            DataTable Dt;
            Dt = DataHelpers.FetchTable("Symbols");
            DataRow[] Dr = Dt.Select("Sym = '" + Sym.Trim() + "'");

            if (Dr.Length > 0)
            { 
                string tKey = Dr[0]["tKey"].ToString().Trim();
                rtn = Convert.ToInt32(tKey);
            }
            else
            { rtn = -1; }

            return (rtn);
        }

        static void PurgePreviousRex(string Symbol = "") 
        {
            DataTable EmptyTable = new DataTable();
            Table2sql("Summary", EmptyTable, -1, true, Symbol);
            Table2sql("BarCapture", EmptyTable, -1, true, Symbol);
            Table2sql("BarCapture", EmptyTable, -1, true, Symbol);
            Table2sql("tblIter", EmptyTable, -1, true);
        }

        static void SaveSettings() 
        {
            string thisMachine = System.Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
            string SQLtxt = 
                "insert into TrSetSaved " +
                "(Machine, TimeStamp, Symbol, BarInterval, tKey, SliceSize, LookBack, LookAhead, Prcentile, " +
                "DeltaThreshold, BailFactor, ExitFactor, MaxPositions, LossPause, BlockConsecutive, AfterLossPause, RatioBuySel) " +
                "select '" + thisMachine +  "', CURRENT_TIMESTAMP, Symbol, BarInterval, tKey, SliceSize, LookBack, LookAhead, Prcentile, " +
                "DeltaThreshold, BailFactor, ExitFactor, MaxPositions, LossPause, BlockConsecutive, AfterLossPause, RatioBuySel " +
                "from TrSettings " +
                "where not (try_cast(Symbol as int) is null)";

            using (SqlConnection con = new SqlConnection(Properties.Settings.Default.AzureConnString))
            {
                con.Open();

                SqlCommand sqlCmd = new SqlCommand
                {
                    CommandType = CommandType.Text,
                    CommandText = SQLtxt,
                    Connection = con,
                };
                sqlCmd.ExecuteNonQuery();
            }

            }
    }

    enum SymbolType
    /* Equity (NASDAQ, NYSE); OTCmarkets (penny stocks, pink sheets); Futures; Non-data (testing etc); BAD = bad data do not use  */
    {
        EQT,
        OTC,
        FUT,
        NON,
        BAD
    }


    public static class MyModes
    {
        public enum RunMode { Run, Diag };

        public static RunMode mode;

        public enum SettingsAction { First, Run, Restore }

        public static SettingsAction action;
    }
}
