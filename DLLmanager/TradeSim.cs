using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using TradeStation.TradeLogic;
using System.Data.SqlClient;

namespace Optimization
{
    public partial class TradeSim
    {
        #region Declarations
        public static bool BarCapSave;
        public static long SerialNum;
        public static long Idx = 0;
        public double deltaDeviations;
        public static string previousSymbol = "none";
        public static DataTable dtTblGo;
        #endregion Declarations

        public string RunSim(
            string Symbol, 
            string barInterval,
            long sliceSize, 
            long lookBack, 
            long lookAhead, 
            long Prcentile,
            double deltaThreshold, 
            double bailFactor, 
            double exitFactor,
            long MaxPositions, 
            long lossPause,
            long AfterLossPause, 
            double RatioBuySel)
            {
                TradeSim.SerialNum += 1;

                SimLoop(
                    Symbol, barInterval,
                    sliceSize, lookBack, lookAhead, Prcentile,
                    deltaThreshold, bailFactor, exitFactor, MaxPositions, lossPause,
                    AfterLossPause, RatioBuySel);

                return String.Empty;
            }


        public void SimLoop
            (string Symbol,
            string barInterval,
            long sliceSize,
            long lookBack,
            long lookAhead,
            long Prcentile,
            double deltaThreshold,
            double bailFactor,
            double exitFactor,
            long MaxPositions,
            long lossPause,
            long AfterLossPause,
            double RatioBuySel,
            bool FormLabelUpdate = true,
            string Other = "")
        {

            long DisplayInterval = 1000;
            long BarNum = 0;
            double Clos;
            DateTime Dat;
            string strTim;
            DateTime dtTim;
            TimeSpan tsTim;
            DateTime dtToday;
            string sToday;
            long tixToday;
            long positionQty;
            long lastBar;
            var HomeFormlblStatus = HomeForm.homeForm.Controls["lblStatus"];

            /* new dtTblGo if symbol changes  */
            if (Symbol.Trim() != previousSymbol.Trim())
            {
                // DataTable dtTbTsChart = DataHelpers.FetchTable("TsChart"); 
                DataTable dtTbTsChart = DataHelpers.FetchTable("_Copy_of_TsChart"); 
                try
                {
                    dtTblGo =
                            dtTbTsChart.AsEnumerable()
                            .Where(x =>
                                x.Field<string>("Sym").Trim() == Symbol.Trim() &&
                                x.Field<string>("BarInterval").Trim() == barInterval.Trim()
                                )
                            .Select(x => x)
                            .OrderBy(r => r.Field<DateTime>("Dt"))
                            .ThenBy(s => s.Field<TimeSpan>("Tim"))
                            .CopyToDataTable();
                }
                catch (Exception ex)
                {
                    dtTblGo = new DataTable();
                    MessageBox.Show(ex.ToString(), "PROGRAM ENDS -- Error getting records from TsChart...");
                    Application.ExitThread();
                    Application.Exit();
                    Environment.Exit(0);
                    HomeForm.homeForm.Close();
                }
            }

            foreach (DataRow ro in dtTblGo.Rows)
            {
                BarNum += 1;
                Clos = Convert.ToDouble(ro["Clos"].ToString());
                Dat = Convert.ToDateTime(ro["Dt"].ToString());

                strTim = ro["Tim"].ToString();
                dtTim = Convert.ToDateTime(strTim);
                tsTim = new TimeSpan();
                dtToday = DateTime.Today;
                sToday = dtToday.ToString("MM/dd/yyyy");
                tixToday = Convert.ToDateTime(sToday).Ticks;
                tsTim = TimeSpan.FromTicks(dtTim.Ticks - tixToday);

                positionQty = 0;
                lastBar = 0;

                if (FormLabelUpdate && BarNum % DisplayInterval == 0)
                {
                    HomeFormlblStatus.Text = "At rec: " + BarNum.ToString();
                    HomeFormlblStatus.Refresh();
                    HomeForm.homeForm.Refresh();
                }

                var ddlOps = new DLLops(Properties.Settings.Default.TradingConnectionString, Properties.Settings.Default.AzureConnString);
                _ = ddlOps.GetBSH(Symbol, barInterval, 0, 0, 0, Clos, 0,
                        Dat.ToString(), tsTim.ToString(), positionQty, (int)lastBar, Other, HomeForm.skipBoundaries);
            }

            if (FormLabelUpdate)
            {
                HomeFormlblStatus.Text = "At rec: " + BarNum.ToString();
                HomeFormlblStatus.Refresh();
                HomeForm.homeForm.Refresh();
            }

            /* empty record sent for last bar */
            var dllOps = new DLLops(Properties.Settings.Default.TradingConnectionString, Properties.Settings.Default.AzureConnString);
            _ = dllOps.GetBSH(Symbol, barInterval, 0, 0, 0, 0, 0, "12/31/2001", "00:00:01", 0.0, 2, "", BarCapSave);

            /* set Idx = zero if symbol changes  */
            if (Symbol.Trim() == previousSymbol.Trim())
            { /* do nothing */ }
            else
            { Idx = 0; }
            previousSymbol = Symbol.Trim();

            /* write results to OptimLoop */
            string Machine = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
            var TimeStamp = DateTime.Now;
            string qryUpdate =
$@"INSERT INTO [OptimLoop] 
(Machine, Idx, TimeStamp, Symbol, barInterval, sliceSize, lookBack, lookAhead, Prcentile, 
deltaThreshold, BailFactor, ExitFactor, MaxPositions, lossPause, AfterLossPause, RatioBuySel) 
VALUES
('{Machine}', {Idx}, '{TimeStamp}', '{Symbol}', '{barInterval}', {sliceSize}, {lookBack}, {lookAhead}, {Prcentile}, 
{deltaThreshold}, {bailFactor}, {exitFactor}, {MaxPositions}, {lossPause}, {AfterLossPause}, {RatioBuySel})";
            SqlConnection conn = new SqlConnection(DataHelpers.LocalConnectionString);
            conn.Open();
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            cmdUpdate.ExecuteNonQuery();

            /* increment index */
            Idx += 1;
        }
    }
}
