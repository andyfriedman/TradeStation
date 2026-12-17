using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace MetaTechIntraday
{
    partial class IntradayOptimization
    {
        /* These are obsolete modules */

        public void TopJob()
        {
            ElapsedTimeUpdate();
            IntradayOptimizationFORM.mafo.BackColor = Color.LightCyan;
            IntradayOptimizationFORM.mafo.Refresh();

            HistDate1 = new DateTime(2021, 01, 22).Date;
            NowDate1 = new DateTime(2021, 01, 25).Date;
            MaxPositions = 5;
            Symbol = "ES";
            BarInterval = "10 sec";
            PrepData();

            for (int NUMslice = 5; NUMslice <= 5; NUMslice += 2)
            {
                for (int NUMlookahead = 5; NUMlookahead <= 5; NUMlookahead += 2)
                {
                    if (NUMlookahead > NUMslice) { continue; }
                    else
                    {
                        SliceSize = NUMslice;
                        LookAhead = NUMlookahead;
                        Loops();
                    }

                    for (double NUMPcentile = 0.14; NUMPcentile <= 0.14001; NUMPcentile += .02)
                    {
                        for (double NUMbuyThreshold = 0.2; NUMbuyThreshold <= 0.2; NUMbuyThreshold += 0.2)
                        {
                            for (double NumselThreshold = -0.2; NumselThreshold >= -0.2; NumselThreshold += (-0.2))
                            {
                                buyThreshold = NUMbuyThreshold;
                                selThreshold = NumselThreshold;
                                Percentile = NUMPcentile;
                                SubJob();
                            }
                        }
                    }
                }
            }

            ElapsedTimeUpdate();
            IntradayOptimizationFORM.mafo.BackColor = Color.FromName("Control");
            IntradayOptimizationFORM.mafo.Refresh();
        }

        private void SubJob()
        {
            ComputeStdDev();
            CalculatePcentileVal(Percentile, loopResults);
            GetResults();
            SaveResultsSQL();
            if (CAPTUREdiagnostics) { TablesToExcel(); }
        }

        /* Outer slice compared to Inner slice  */
        public void Loops()
        {
            CreateHISTarrays(_hstOHLC);
            CreateNOWarrays(_nowOHLC);

            bool outerFail = false;
            bool innerFail = false;

            double[,] outerSlice = new double[SliceSize - 1, 4];
            double[,] innerSlice = new double[SliceSize - 1, 4];
            loopResults = new double[(int)(h_rexCount * n_rexCount), 6];
            double eucDist;
            long rNum = 0;

            /* Outer Loop, NOW arrays */
            for (int outerRow = 0; outerRow < n_rexCount - SliceSize; outerRow++)
            {
                outerFail = false;

                /* Make outer slice */
                outerSlice = MakeSlice(outerRow, SliceSize, ref outerFail, "now");

                /* Outer results */
                outerLookaheadIx = outerRow + LookAhead;
                if (outerLookaheadIx >= n_rexCount)
                { outerFail = true; }
                else
                { outerResult = n_Clos[LookAhead + outerRow] - n_Clos[outerRow]; }

                /* Inner Loop, HIST arrays */
                for (int innerRow = 0; innerRow < h_rexCount - SliceSize; innerRow++)
                {
                    innerFail = false;

                    /* Make inner slice */
                    innerSlice = MakeSlice(innerRow, SliceSize, ref innerFail, "hist");

                    /* Inner results */
                    innerLookaheadIx = innerRow + LookAhead;
                    if (innerLookaheadIx >= h_rexCount)
                    { innerFail = true; }
                    else
                    { innerResult = h_Clos[LookAhead + innerRow] - h_Clos[innerRow]; }

                    /* Compute Euc dist */
                    if (!innerFail)
                    { eucDist = EucDist(outerSlice, innerSlice); }
                    else
                    { eucDist = 0; }

                    /* Gather results into loopResults array */
                    if (outerRow == innerRow)
                    { innerFail = true; }

                    if (!outerFail && !innerFail)
                    {
                        loopResults[rNum, 0] = rNum;
                        loopResults[rNum, 1] = eucDist;
                        loopResults[rNum, 2] = outerResult;
                        loopResults[rNum, 3] = innerResult;
                        loopResults[rNum, 4] = outerRow;
                        loopResults[rNum, 5] = innerRow;
                        rNum += 1;
                    }
                }
            }

            long indx = 0;
            if (CAPTUREdiagnostics)
            {
                try
                {
                    for (long n = 0; n < loopResults.GetLength(0); n++)
                    {
                        //if (loopResults[n, 0] >= 1 && indx < Math.Pow(10, 5))
                        if (loopResults[n, 0] >= 1 && indx < Math.Pow(10, 4))
                        {
                            indx += 1;
                            DataRow dr = _diagTbl01.NewRow();
                            dr["Index"] = loopResults[n, 0];
                            dr["OuterRow"] = loopResults[n, 4];
                            dr["OuterResult"] = loopResults[n, 2];
                            dr["InnerRow"] = loopResults[n, 5];
                            dr["InnerResult"] = loopResults[n, 3];
                            dr["EucDist"] = loopResults[n, 1];
                            _diagTbl01.Rows.Add(dr);
                        }
                    }

                }
                catch (Exception e)
                {
                    MessageBox.Show(e.ToString(), "Error - array to table (program continues)", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                IntradayOptimizationFORM.mafo.dgvAny.DataSource = _diagTbl01;
            }

        }

        /* Sort of simulated trade results */
        public void GetResults()
        {
            /* Initialize variables */
            double EucDist, innerResult;
            double[] bucket = new double[h_rexCount];
            double[] tally = new double[h_rexCount];
            int outerRowNum;
            BuyWinCount = BuyLoseCount = SellWinCount = SellLoseCount = BuyCount = SellCount = 0;
            BuyTotal = SellTotal = 0;
            excpCount = 0;

            /* Iterate thru all loop results, develop basis for average inner result  */
            for (int n = 0; n < rexCount; n++)
            {
                index = (int)loopResults[n, 0];
                EucDist = loopResults[n, 1];
                innerResult = loopResults[n, 3];
                outerRowNum = (int)loopResults[n, 4];


                /* No-fail data has index > 0 */
                if (index > 0)
                {
                    /* Aggregate Inner-History result by Outer row across all loops */
                    if (EucDist <= PcentileVal)
                    {
                        tally[outerRowNum] += 1;
                        bucket[outerRowNum] += innerResult;
                    }
                }
                else
                {
                    excpCount += 1;
                }
            }

            /* Interate thru Outer NOW array */
            double outerRslt, BuyGainLoss, SellGainLoss;
            double avgInnerResult;
            for (int n = 0; n < n_rexCount; n++)
            {
                BuyGainLoss = SellGainLoss = 0;

                /* Develop Outer result */
                if (LookAhead + n < n_rexCount)
                { outerRslt = n_Clos[LookAhead + n] - n_Clos[n]; }
                else
                { outerRslt = 0; }

                /* If tally > 0, EucDist comparisons > Percentile */
                if (tally[n] > 0)
                {
                    avgInnerResult = bucket[n] / tally[n];

                    if (avgInnerResult > buyThreshold)
                    {
                        BuyGainLoss = outerRslt;
                        BuyTotal += BuyGainLoss;
                        BuyCount += 1;

                        if (outerRslt > 0) { BuyWinCount += 1; }
                        else { BuyLoseCount += 1; }
                    }
                    else { BuyGainLoss = 0; }

                    if (avgInnerResult < selThreshold)
                    {
                        SellGainLoss = -outerRslt;
                        SellTotal += SellGainLoss;
                        SellCount += 1;

                        if (outerRslt < 0) { SellWinCount += 1; }
                        else { SellLoseCount += 1; }
                    }
                    else { SellGainLoss = 0; }
                }

                if (CAPTUREdiagnostics)
                {
                    DataRow dr = _diagTbl02.NewRow();
                    dr["Index"] = n;
                    dr["Tally"] = tally[n];
                    dr["Price"] = n_Clos[n];
                    dr["Bucket"] = bucket[n];
                    dr["Avg"] = tally[n] > 0 ? bucket[n] / tally[n] : 0;
                    dr["OuterResult"] = outerRslt;
                    dr["BuyGainLoss"] = BuyGainLoss;
                    dr["SellGainLoss"] = SellGainLoss;
                    _diagTbl02.Rows.Add(dr);
                }
            }

            /* Grand total figures */
            DayTotalDollars = (BuyTotal * PointEquals) + (SellTotal * PointEquals);
            Slippage = PointEquals * 0.25 * 0.75 * 2;  
            DayNetDollars = DayTotalDollars
                - (BuyCount * Slippage)
                - (BuyCount * Commission)
                - (SellCount * Slippage)
                - (SellCount * Commission);

            foreach (DataRow dr in _FuturesValues.Rows)
            {
                string SymbolRoot = dr["SymbolRoot"].ToString();
                double Margin = Convert.ToDouble(dr["Margin"]);

                if (SymbolRoot == Symbol && Margin > 0)
                {
                    ReturnOnMarginMultiple = DayNetDollars / Margin;
                }
            }
        }

        public void SaveResultsSQL()
        {
            GUID = System.Guid.NewGuid().ToString();

            string now = DateTime.Now.ToString();
            string SQLinsert = $@"
INSERT INTO IntradayOptimizationLog 
(GUID, Timestamp, HistDate1, NowDate1, HistDayCount, NowDayCount, LookAhead, SliceSize, BuyThreshold, 
SellThreshold, Percentile, ExitTicks, BailTicks, Symbol, BarInterval, PointEquals, Slippage, Commission, 
MarginRequired, BuyTotal, SellTotal, BuyWinCount, BuyLoseCount, SellWinCount, SellLoseCount, DayTotalDollars, 
DayNetDollars, ReturnOnMarginMultiple)
VALUES 
('{GUID}', '{now}', '{HistDate1.ToString()}', '{NowDate1.ToString()}', {HistDayCount}, {NowDayCount}, {LookAhead}, {SliceSize}, {buyThreshold},
{selThreshold}, {Percentile}, {ExitTicks}, {BailTicks}, '{Symbol}', '{BarInterval}', {PointEquals}, {Slippage}, {Commission},
0, {BuyTotal}, {SellTotal}, {BuyWinCount}, {BuyLoseCount}, {SellWinCount}, {SellLoseCount}, {DayTotalDollars}, 
{DayNetDollars}, {ReturnOnMarginMultiple});
";
            MyUpdate(SQLinsert);
        }

        /* Develop standard deviation */
        public void ComputeStdDev()
        {
            var listOfPriceChanges = new List<double>();

            for (int i = 1; i < h_rexCount; i++)
            {
                listOfPriceChanges.Add(h_Clos[i] - h_Clos[i - 1]);
            }
            StdDev = MathHelpers.StdDev(listOfPriceChanges);

        }

        public  void GetMargins()
        {
            _FuturesValues = new DataTable();
            string cxn = Properties.Settings.Default.AzureConnString;
            string sqlString =
$@"SELECT * 
FROM FuturesValues
ORDER BY SymbolRoot";
            using (var sqlConn = new SqlConnection(cxn))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(_FuturesValues);
            }
        }



    }
}
