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
using MetaTechIntraday.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Azure.Documents.SystemFunctions;

namespace MetaTechIntraday
{
    partial class IntradayOptimization
    {
        #region Declarations
        bool CAPTUREdiagnostics = false;
        public Stopwatch stopWatch = new Stopwatch();
        TimeSpan ts;
        string elapsedTime;
        public DataTable _hstOHLC, _nowOHLC, _Hist, _diagTbl01, _diagTbl02, _FuturesValues, _Trades1, _Trades2;
        float[,] EucArrayAll; /* double type caused out-of-memory error with approx 4000x4000 array */
        public int nowRecCount;
        double[] h_Ope = new double[2];
        double[] h_Hi = new double[2];
        double[] h_Lo = new double[2];
        public double[] h_Clos = new double[2];
        bool[] h_Boundary = new bool[2];
        public double[] n_Ope = new double[2];
        public double[] n_Hi = new double[2];
        public double[] n_Lo = new double[2];
        public double[] n_Clos = new double[2];
        public bool[] n_Boundary = new bool[2];
        public DateTime[] n_Time = new DateTime[2];
        double outerResult, innerResult;
        double PcentileVal = 0;
        double ReturnOnMarginMultiple = 0;
        double[,] loopResults;
        long outerLookaheadIx, innerLookaheadIx;
        public int h_rexCount;
        public int n_rexCount, rexCount, colCount, index, excpCount;
        double StdDev;
        double LastEntry = -1;
        double BuyTotal = 0; int BuyCount = 0;
        double SellTotal = 0; int SellCount = 0;
        string GUID;
        double DayTotalDollars, DayNetDollars;
        int BuyWinCount, BuyLoseCount, SellWinCount, SellLoseCount;
        double Slippage;
        int timeOut = 0;
        public int position = 0;
        int lastPosition = 0;
        int positionChange = 0;
        public double basis = 0;
        double cumulativeGainLoss = 0;
        public int Idx = 0;
        int Tally;
        public int LongWinCount, LongLoseCount, ShortWinCount, ShortLoseCount, PositionChanges;
        double LongGainLossPoints, ShortGainLossPoints;
        public double TotalGainLossPoints, TotalPerPositionChange;
        public string orderID, orderStatus, message;
        #endregion Declarations

        #region LoopingVaribles
        List<DateTime> BizDays;
        public bool gotFirstToken = false;
        public double Quote = 0;
        public string Symbol = "MESM21";
        public string HistSymbol = "@ES";
        public string HistBarInterval = "05 sec";
        string BarInterval;
        public int LookAhead = 5;
        public int SliceSize;
        public int MaxPositions = 5;
        public double buyThreshold;
        public double selThreshold;
        public double exitFactor, bailFactor;
        public double Percentile;
        double PointEquals = 50.00;
        public DateTime HistDate1;
        public DateTime NowDate1;
        public int histRecCount;
        int HistDayCount = 0;
        int NowDayCount = 0;
        public static string savedToken = "";
        public static double FilledPrice = 0;

        double Commission = 3.00;
        int ExitTicks = 0;
        int BailTicks = 0;
        bool tradeMade = false;

        string BSH;
        int itemsGot = 0;
        double avgHistResult = 0;
        double cumeHistResult = 0;
        public double GainLossOnTrade = 0;
        #endregion LoopingVaribles

        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        public readonly ITradeStationService _tradeStationService;


        public IntradayOptimization(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _tradeStationService = new TradeStationService(serviceProvider);
        }

        public void SimStart(DataRow[] dataRowArray)
        {
            ElapsedTimeUpdate();
            IntradayOptimizationFORM.mafo.BackColor = Color.LightCyan;
            IntradayOptimizationFORM.mafo.Refresh();

            BizDays = MetaTechIntraday.Services.Calendar.BizDays();
            HistDate1 = new DateTime(2021, 01, 27).Date;
            NowDate1 = new DateTime(2021, 01, 28).Date;
            Symbol = "MESM21";
            BarInterval = "10 sec";
            DataRow Start, Increment, Target;
            Start = Increment = Target = new DataTable().NewRow();

            /* Give names to rows in row array */
            for (int n = 0; n < dataRowArray.Length; n++)
            {
                switch (dataRowArray[n]["tKey"].ToString())
                {
                    case "Start":
                        Start = dataRowArray[n];
                        break;

                    case "Increment":
                        Increment = dataRowArray[n];
                        break;

                    case "Target":
                        Target = dataRowArray[n];
                        break;

                    default:
                        /* skip this record in optimization */
                        break;
                }
            }

            SimLoop(Start, Increment, Target, true);
            SimLoop(Start, Increment, Target, false);

            ElapsedTimeUpdate();
            IntradayOptimizationFORM.mafo.BackColor = Color.FromName("Control");
            IntradayOptimizationFORM.mafo.Refresh();
        }

        private void SimLoop(DataRow Start, DataRow Increment, DataRow Target, bool DryRun)
        {
            Tally = 0;

            /* Nested loops through all parameters */
            //for (DateTime HistDate = Convert.ToDateTime(Start["HistDate1"]); HistDate <= Convert.ToDateTime(Target["HistDate1"]); HistDate = HistDate.AddDays(1.0))
            //{

            for (DateTime NowDate = Convert.ToDateTime(Start["NowDate1"]); NowDate <= Convert.ToDateTime(Target["NowDate1"]); NowDate = NowDate.AddDays(1.0))
            {
                DateTime HistDate;

                int index = BizDays.IndexOf(NowDate);
                if (index == -1)
                {
                    continue;
                }
                else
                {
                    HistDate = BizDays[index - 1];
                    
                    // // // recursive same day optimization
                    HistDate = NowDate;
                    // // //
                }
                ///* not allowed to compare a day to itself */
                //if (HistDate == NowDate) { continue; }

                for (int Slice = Convert.ToInt32(Start["Slice"]); Slice <= Convert.ToInt32(Target["Slice"]); Slice += Convert.ToInt32(Increment["Slice"]))
                {
                    for (int Lookahead = Convert.ToInt32(Start["Lookahead"]); Lookahead <= Convert.ToInt32(Target["Lookahead"]); Lookahead += Convert.ToInt32(Increment["Lookahead"]))
                    {
                        /* Lookahead must be same or less than slice (disabled...) */
                        if (false /* Lookahead > Slice */ )
                        { /* continue; */  }
                        else
                        {
                            SliceSize = Slice;
                            LookAhead = Lookahead;
                            HistDate1 = HistDate;
                            NowDate1 = NowDate;

                            if (DryRun)
                            {
                                Debug.Print("{HistDate}, {NowDate}, {Slice}, {Lookahead}");
                                Debug.Print($@"{HistDate}, {NowDate}, {Slice}, {Lookahead}");
                            }
                            else
                            {
                                /* heavy lifting */
                                PrepData();
                                CreateHISTarrays(_hstOHLC);
                                CreateNOWarrays(_nowOHLC);
                                ComputeStdDev();
                                SimTradePart1();
                            }
                        }

                        for (double Pcentile = Convert.ToDouble(Start["Pcentile"]); Pcentile <= Convert.ToDouble(Target["Pcentile"]); Pcentile += Convert.ToDouble(Increment["Pcentile"]))
                        {
                            for (double BuyThreshold = Convert.ToDouble(Start["BuyThreshold"]); BuyThreshold <= Convert.ToDouble(Target["BuyThreshold"]); BuyThreshold += Convert.ToDouble(Increment["BuyThreshold"]))
                            {
                                for (double SellThreshold = Convert.ToDouble(Start["SellThreshold"]); SellThreshold >= Convert.ToDouble(Target["SellThreshold"]); SellThreshold += Convert.ToDouble(Increment["SellThreshold"]))
                                {
                                    for (int maxPositions = Convert.ToInt32(Start["MaxPositions"]); maxPositions <= Convert.ToInt32(Target["MaxPositions"]); maxPositions += Convert.ToInt32(Increment["MaxPositions"]))
                                    {
                                        for (double ExitFactor = Convert.ToDouble(Start["ExitFactor"]); ExitFactor <= Convert.ToDouble(Target["ExitFactor"]); ExitFactor += Convert.ToDouble(Increment["ExitFactor"]))
                                        {
                                            for (double BailFactor = Convert.ToDouble(Start["BailFactor"]); BailFactor >= Convert.ToDouble(Target["BailFactor"]); BailFactor += Convert.ToDouble(Increment["BailFactor"]))
                                            {
                                                exitFactor = ExitFactor;
                                                bailFactor = BailFactor;
                                                MaxPositions = maxPositions;
                                                buyThreshold = BuyThreshold;
                                                selThreshold = SellThreshold;
                                                Percentile = Pcentile;

                                                if (DryRun)
                                                {
                                                    Tally += 1;
                                                    //Debug.Print("{HistDate}, {NowDate}, {Slice}, {Lookahead}, {Pcentile}, {BuyThreshold}, {SellThreshold}, {maxPositions}, {ExitFactor}, {BailFactor}, {DryRun}");
                                                    //Debug.Print($@"{HistDate}, {NowDate}, {Slice}, {Lookahead}, {Pcentile}, {BuyThreshold}, {SellThreshold}, {maxPositions}, {ExitFactor}, {BailFactor}, {DryRun}");
                                                    //Debug.Print($@"Tally = {Tally.ToString()} -----------------------------------------------------------------------------------------------------------------------------");
                                                }
                                                else
                                                {
                                                    SimTradePart2();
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
            //}
        }

        public void SimTradePart1(string mode = "opti")
        {
            nowRecCount = n_rexCount;
            histRecCount = h_rexCount;

            /* initialize for optimization, not for live */
            if (mode == "opti")
            {
                lastPosition = 0;
                positionChange = 0;
                position = 0;
                basis = 0;
            }

            bool nowFail = false;
            bool histFail = false;
            double eucDist;
            int adj;
            double[,] nowSlice;
            double[,] histSlice;

            Array.Clear(EucArrayAll, (int)(n_rexCount), h_rexCount);
            EucArrayAll = new float[(int)(n_rexCount), h_rexCount];

            if (mode == "opti") { adj = 1; } else { adj = 0; }

            /* Now loop */
            for (int nowRow = 0; nowRow <= nowRecCount - SliceSize - adj; nowRow++)
            {
                nowSlice = MakeSlice(nowRow, SliceSize, ref nowFail, "now");
                BSH = "hold";

                /* Hist loop */
                for (int histRow = 0; histRow <= histRecCount - SliceSize - 1; histRow++)
                {
                    histSlice = MakeSlice(histRow, SliceSize, ref histFail, "hist");

                    if (histRow + LookAhead < h_rexCount)
                    {
                        /* Compute Euc dist */
                        eucDist = EucDist(nowSlice, histSlice);
                        EucArrayAll[nowRow, histRow] = (float)eucDist;
                    }
                } /* end of Hist Loop */

            } /* End of Now loop */
        }

        public void SimTradePart2(string mode = "opti")
        {

            double histResult;
            LongWinCount = LongLoseCount = ShortWinCount = ShortLoseCount = PositionChanges = 0;
            LongGainLossPoints = ShortGainLossPoints = TotalGainLossPoints = 0;

            /* Now loop */
            for (int nowRow = 0; nowRow <= nowRecCount - SliceSize - 1; nowRow++)
            {
                itemsGot = 0;
                cumeHistResult = 0;

                /* compute percentile value */
                double[] EucHistDay = new double[h_rexCount];
                for (int n = 0; n < h_rexCount; n++)
                {
                    EucHistDay[n] = EucArrayAll[nowRow, n];
                }
                Array.Sort(EucHistDay);
                int idx = (int)(h_rexCount * Percentile);
                if (idx > EucHistDay.Length - 1) { idx = EucHistDay.Length - 1; }
                if (idx < 0) { idx = 0; }
                PcentileVal = EucHistDay[idx];

                for (int n = 0; n < h_rexCount - LookAhead; n++)
                {
                    if (EucArrayAll[nowRow, n] < PcentileVal)
                    {
                        itemsGot += 1;
                        histResult = h_Clos[LookAhead + n] - h_Clos[n];
                        cumeHistResult += histResult;
                        avgHistResult = cumeHistResult / (double)(itemsGot);
                    }
                }

                if (avgHistResult > buyThreshold)
                {
                    BSH = "buy";
                }
                else if (avgHistResult < selThreshold)
                {
                    BSH = "sell";
                }
                else
                {
                    BSH = "hold";
                }

                if (CAPTUREdiagnostics)
                {
                    DataRow dr = _Trades1.NewRow();
                    dr["Index"] = Idx;

                    if (Idx + SliceSize < n_rexCount)
                    { dr["TimeStamp"] = n_Time[Idx + SliceSize]; }

                    dr["nowRow"] = nowRow;
                    dr["PcentileVal"] = PcentileVal;
                    dr["avgHistResult"] = avgHistResult;
                    dr["itemsGot"] = itemsGot;
                    dr["BuyThreshold"] = buyThreshold;
                    dr["SellThreshold"] = selThreshold;
                    dr["BSH"] = BSH;

                    _Trades1.Rows.Add(dr);
                }

                TradeManagement(nowRow + SliceSize, BSH, mode);
            } /* end of Now loop */

            if (PositionChanges > 0) { TotalPerPositionChange = TotalGainLossPoints / PositionChanges; }
            else TotalPerPositionChange = 0;

            if (mode == "opti")
            {
                string SQLinsert = $@"
insert into IntradaySimTradeLog
(Machine, Timestamp, 
Symbol, BarInterval, HistDate1, NowDate1, HistDayCount, NowDayCount,
LookAhead, SliceSize, BuyThreshold, SellThreshold, Percentile, MaxPositions, ExitFactor, BailFactor,
LongWinCount, LongLoseCount, ShortWinCount, ShortLoseCount, LongGainLossPoints, ShortGainLossPoints, PositionChanges,
TotalGainLossPoints, TotalPerPositionChange)
values
('{Environment.MachineName}',Current_Timestamp, 
'{Symbol}', '{BarInterval}', '{HistDate1}', '{NowDate1}', {HistDayCount}, {NowDayCount},
{LookAhead}, {SliceSize}, {buyThreshold}, {selThreshold}, {Percentile},{MaxPositions},{exitFactor}, {bailFactor},
{LongWinCount}, {LongLoseCount}, {ShortWinCount}, {ShortLoseCount}, {LongGainLossPoints}, {ShortGainLossPoints}, {PositionChanges},
{TotalGainLossPoints}, {TotalPerPositionChange})
";
                MyUpdate(SQLinsert);

                if (CAPTUREdiagnostics)
                {
                    MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
                    exl.DataTable2Excel(_Trades1, $@"c:\@temp\Trades1.xlsx");
                    exl.DataTable2Excel(_Trades2, $@"c:\@temp\Trades2.xlsx");
                }
            }
        } /* end of SimTradePart2 */

        public async void TradeManagement(int lastRowNum, string BSH, string mode)
        {
            double GainLoss;
            double Potential = 0;
            double price = n_Clos[lastRowNum];
            GainLoss = 0;
            tradeMade = false;

            if (mode == "live")
            {
                //if (!gotFirstToken)
                //{ 
                //    savedToken = await GetAuthToken();
                //    gotFirstToken = true;
                //}

                //savedToken = await GetAuthToken();
                //string[] symbols = new string[] { Symbol };
                //try
                //{
                //    quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, savedToken);
                //    Quote = quotes.ToArray()[0].Last;
                //}
                //catch 
                //{
                //    Quote = -9999;
                //}
                Quote = -1;
            }

            /* Figuure potential gain or loss */
            if (position > 0) { Potential = price - LastEntry; }
            if (position < 0) { Potential = LastEntry - price; }

            /* Bail or Exit it criteria met */
            if (Potential < bailFactor * StdDev && bailFactor != 0)
            {
                BSH = "bail";
            }
            if (Potential > exitFactor * StdDev && exitFactor != 0)
            {
                BSH = "exit";
            }
            
            /* Prevent getting deeper into losing position */
            if(BSH == "buy" && position > 0  && Potential < 0)
            {
                BSH = "nobuy";
            }
            if (BSH == "sell" && position < 0 && Potential < 0)
            {
                BSH = "nosell";
            }

            if (true) // // // if (Math.Abs(position) < MaxPositions)
            {
                if (BSH == "bail" || BSH == "exit")
                {
                    SaleTask(price, mode);
                    GainLoss = GainLossOnTrade;
                }

                /* Nine combinations of B,S,H and position */
                else if (BSH == "buy" && position > 0 && position < MaxPositions)
                {
                    position += 1;
                    basis += price;
                    timeOut = 0;
                    LastEntry = price;

                    if (mode == "live")
                    {
                        var order = await _tradeStationService.FuturesGTCmarketOrder(Symbol, 1, TradeActionType.BUY);
                        orderID = order.ToArray()[0].OrderId;
                        if (orderID != "fail")
                        {
                            orderStatus = order.ToArray()[0].OrderStatus.ToString();
                            message = order.ToArray()[0].Message.ToString();
                            OrderResponse o = order.ToArray()[0];
                            tradeMade = true;
                        }
                        else 
                        {
                            BSH = "failbuy";
                        }
                    }
                }

                else if (BSH == "buy" && position == 0)
                {
                    position += 1;
                    basis = price;
                    timeOut = 0;
                    LastEntry = price;

                    if (mode == "live")
                    {
                        var order = await _tradeStationService.FuturesGTCmarketOrder(Symbol, 1, TradeActionType.BUY);
                        orderID = order.ToArray()[0].OrderId;
                        if (orderID != "fail")
                        {
                            orderStatus = order.ToArray()[0].OrderStatus.ToString();
                            message = order.ToArray()[0].Message.ToString();
                            OrderResponse o = order.ToArray()[0];
                            tradeMade = true;
                        }
                        else
                        {
                            BSH = "failbuy";
                        }
                    }
                }

                else if (BSH == "buy" && position < 0)
                {
                    SaleTask(price, mode);
                    GainLoss = GainLossOnTrade;
                }

                else if (BSH == "hold" && position > 0)
                {
                    timeOut += 1;
                }

                else if (BSH == "hold" && position == 0)
                {
                    timeOut = 0;
                }

                else if (BSH == "hold" && position < 0)
                {
                    timeOut += 1;
                }

                else if (BSH == "sell" && position > 0)
                {
                    SaleTask(price, mode);
                    GainLoss = GainLossOnTrade;
                }

                else if (BSH == "sell" && position == 0)
                {
                    position += -1;
                    basis = -price;
                    timeOut = 0;
                    LastEntry = price;

                    if (mode == "live")
                    {
                        var order = await _tradeStationService.FuturesGTCmarketOrder(Symbol, 1, TradeActionType.SELL);
                        orderID = order.ToArray()[0].OrderId;
                        if (orderID != "fail")
                        {
                            orderStatus = order.ToArray()[0].OrderStatus.ToString();
                            message = order.ToArray()[0].Message.ToString();
                            OrderResponse o = order.ToArray()[0];
                            tradeMade = true;
                        }
                        else
                        {
                            BSH = "failsell";
                        }
                    }
                }

                else if (BSH == "sell" && position < 0 && position > -1 * MaxPositions)
                {
                    position += -1;
                    basis += -price;
                    timeOut = 0;
                    LastEntry = price;

                    if (mode == "live")
                    {
                        var order = await _tradeStationService.FuturesGTCmarketOrder(Symbol, 1, TradeActionType.SELL);
                        orderID = order.ToArray()[0].OrderId;
                        if (orderID != "fail")
                        {
                            orderStatus = order.ToArray()[0].OrderStatus.ToString();
                            message = order.ToArray()[0].Message.ToString();
                            OrderResponse o = order.ToArray()[0];
                            tradeMade = true;
                        }
                        else
                        {
                            BSH = "failsell";
                        }
                    }
                }

                else if (Math.Abs(position) == MaxPositions)
                {
                    /* nothing to do */
                }

                else
                {
                    throw new Exception("One or more parameter values are not valid.");
                }

            }
            // // // // //  cancel timed-out exit
            //else
            //{
            //    timeOut += 1;
            //}
            // // // // //  cancel timed-out exit

            if (timeOut > LookAhead)
            {
                // // // // //  cancel timed-out exit
                // SaleTask(price, mode);
                // GainLoss = GainLossOnTrade;
                // // // // //
            }

            cumulativeGainLoss += GainLoss;
            positionChange = Math.Abs(position - lastPosition);
            lastPosition = position;

            if (CAPTUREdiagnostics)
            {
                DataRow dr = _Trades2.NewRow();
                dr["Index"] = Idx;
                dr["Price"] = price;
                dr["BSH"] = BSH;
                dr["GainLoss"] = GainLoss;
                dr["Position"] = position;
                dr["Basis"] = basis;
                dr["TimeOut"] = timeOut;
                dr["PositionChange"] = positionChange;
                _Trades2.Rows.Add(dr);
                Idx += 1;
            }

            if (mode == "live")
            {
                if (tradeMade)
                {
                    string fc = "";
                    string sts = "";
                    string SQLinsertTSlog = "nothing...";
                    string Machine = Environment.MachineName;
                    var orders = await _tradeStationService.GetAccountOrdersAsync(DateTimeOffset.Now);
                    foreach (AccountOrderResponse Fut in orders)
                    {
                        if (orderID == Fut.OrderId.ToString())
                        {
                            FilledPrice = Convert.ToDouble(Fut.FilledPrice);

                            if (Fut.FilledCanceled is null)
                            { fc = "2001-01-01 01:00:00"; }
                            else
                            { fc = Fut.FilledCanceled.Value.ToString("yyyy-MM-dd HH:mm:ss"); }

                            SQLinsertTSlog = $@"
insert into IntradayTSlog
(Machine, Symbol, BarInterval, FilledCancelled, 
OrderID, OrderStatus, AcountID, 
Type, AssetType, CommisssionFee, 
Duration, FilledPrice, LimitPrice, StopPrice, 
ExecuteQuantity, Quantity, RejectReason, 
StatusDescription, Message, TimeStamp)
values
('{Machine}', '{Symbol}', '(na)', '{fc}', 
'{orderID}', '{sts}', '{Fut.AccountId.ToString()}',
'{Fut.Type.ToString()}', '{Fut.AssetType.ToString()}', {Fut.CommissionFee.ToString()}, 
'{Fut.Duration.ToString()}', {Fut.FilledPrice.ToString()}, {Fut.LimitPrice.ToString()}, {Fut.StopPrice.ToString()}, 
{Fut.ExecuteQuantity.ToString()}, {Fut.Quantity.ToString()}, '{Fut.RejectReason.ToString()}', 
'{Fut.StatusDescription.ToString()}', '{message}', '{Fut.TimeStamp.ToString("yyyy-MM-dd HH:mm:ss")}')
";
                        }
                    }

                    MyUpdate(SQLinsertTSlog);
                    tradeMade = false;
                }

                string SQLinsertLive =
$@"insert into IntradayLiveTradeLog
(Machine, 
n_Time, PcentileVal, avgHistResult, itemsGot, buyThreshold, selThreshold, Idx, price, 
BSH, GainLoss, position, basis, timeOut, positionChange, Quote, FilledPrice)
values
('{Environment.MachineName}',
'{n_Time[SliceSize].ToString("yyyy-MM-dd HH:mm:ss")}', {PcentileVal}, {avgHistResult}, {itemsGot}, {buyThreshold}, {selThreshold}, {Idx}, {price},
'{BSH}', {GainLoss}, {position}, {basis}, {timeOut}, {positionChange}, {Quote}, {FilledPrice})
";
                MyUpdate(SQLinsertLive);

                IntradayTradingFORM.mafo.lbl_Cume.Text =
$@"{n_Time[SliceSize].ToString("hh\\:mm\\:ss")};
BSH {BSH}; position {position}; timeOut {timeOut}; basis {basis}; PositionChanges {PositionChanges}; cumulativeGainLoss {cumulativeGainLoss}; ";
                IntradayTradingFORM.mafo.lbl_Cume.Refresh();
                IntradayTradingFORM.mafo.Refresh();

                savedToken = await GetAuthToken();
                FilledPrice = 0;
            }

        } /* end of TradeManagement */

        public async void SaleTask(double price, string mode)
        {
            GainLossOnTrade = (position * price) - basis;
            PositionChanges += 2 * Math.Abs(position);

            if (position >= 0) /* long */
            {
                LongGainLossPoints += GainLossOnTrade;
                if (GainLossOnTrade >= 0) { LongWinCount += 1; }
                else { LongLoseCount += 1; }

                if (mode == "live")
                {
                    var order = await _tradeStationService.FuturesGTCmarketOrder(Symbol, Math.Abs(position), TradeActionType.SELL);
                    orderID = order.ToArray()[0].OrderId;
                    if (orderID != "fail")
                    {
                        orderStatus = order.ToArray()[0].OrderStatus.ToString();
                        message = order.ToArray()[0].Message.ToString();
                        OrderResponse o = order.ToArray()[0];
                        tradeMade = true;
                    }
                    else
                    {
                        BSH = "failsell";
                    }
                }

            }
            else  /* short */
            {
                ShortGainLossPoints += GainLossOnTrade;
                if (GainLossOnTrade >= 0) { ShortWinCount += 1; }
                else { ShortLoseCount += 1; }

                if (mode == "live")
                {
                    var order = await _tradeStationService.FuturesGTCmarketOrder(Symbol, Math.Abs(position), TradeActionType.BUY);
                    orderID = order.ToArray()[0].OrderId;
                    if (orderID != "fail")
                    {
                        orderStatus = order.ToArray()[0].OrderStatus.ToString();
                        message = order.ToArray()[0].Message.ToString();
                        tradeMade = true;
                    }
                    else
                    {
                        BSH = "failbuy";
                    }
                }
            }

            TotalGainLossPoints = LongGainLossPoints + ShortGainLossPoints;
            position = 0;
            basis = 0;
            timeOut = 0;
            LastEntry = 0;

            return;
        } /* end of SaleTask */

        public void PrepData()
        {
            stopWatch.Start();
            TimeSpan ts = stopWatch.Elapsed;

            GUID = System.Guid.NewGuid().ToString();
            DateTime HistDate2 = HistDate1.AddDays(HistDayCount);
            DateTime NowDate2 = NowDate1.AddDays(HistDayCount);
            GetHistFromSQL(HistSymbol, HistBarInterval);
            GetMargins();
            HistSubset("midday", HistDate1, HistDate2, ref _hstOHLC);
            HistSubset("midday", NowDate1, NowDate2, ref _nowOHLC);
            CreateTables();
        }

        /* create array for inner or outer slice; invoke fail if boundary detected */
        public double[,] MakeSlice(int rowNum, int rowCount, ref bool BoundaryFail, string whichTable)
        {
            BoundaryFail = false;
            double[,] rtn = new double[rowCount, 4];

            switch (whichTable)
            {
                case "hist":

                    if (h_Boundary[rowNum]) { BoundaryFail = true; }

                    for (int n = 0; n < rowCount; n++)
                    {
                        rtn[n, 0] = h_Ope[rowNum + n + 1] - h_Ope[rowNum + n];
                        rtn[n, 1] = h_Hi[rowNum + n + 1] - h_Hi[rowNum + n];
                        rtn[n, 2] = h_Lo[rowNum + n + 1] - h_Lo[rowNum + n];
                        rtn[n, 3] = h_Clos[rowNum + n + 1] - h_Clos[rowNum + n];

                        if (h_Boundary[rowNum + n]) { BoundaryFail = true; }
                    }

                    break;

                case "now":
                    if (n_Boundary[rowNum]) { BoundaryFail = true; }

                    for (int n = 0; n < rowCount; n++)
                    {
                        rtn[n, 0] = n_Ope[rowNum + n + 1] - n_Ope[rowNum + n];
                        rtn[n, 1] = n_Hi[rowNum + n + 1] - n_Hi[rowNum + n];
                        rtn[n, 2] = n_Lo[rowNum + n + 1] - n_Lo[rowNum + n];
                        rtn[n, 3] = n_Clos[rowNum + n + 1] - n_Clos[rowNum + n];

                        if (n_Boundary[rowNum + n]) { BoundaryFail = true; }
                    }

                    break;

                default:
                    throw new Exception("Not valid value for table reference.");
            }


            return rtn;
        }

        public double EucDist(double[,] A, double[,] B)
        {
            double rtn;
            int sliceSize = 0;
            double cume = 0;

            if (A.GetLength(0) == B.GetLength(0)) { sliceSize = A.GetLength(0); }
            else { throw new Exception("Arrays are not the same size in calculation."); }

            for (int i = 0; i < sliceSize; i++)
            {
                for (int j = 0; j <= 3; j++) /* 4 columns ope,hi,lo,clos  */
                {
                    cume += Math.Pow((A[i, j] - B[i, j]), 2);
                }
            }

            rtn = Math.Sqrt(cume); ;

            return rtn;
        }

        public void CreateHISTarrays(DataTable dt)
        {
            h_rexCount = dt.Rows.Count;
            Array.Resize(ref h_Ope, h_rexCount);
            Array.Resize(ref h_Hi, h_rexCount);
            Array.Resize(ref h_Lo, h_rexCount);
            Array.Resize(ref h_Clos, h_rexCount);
            Array.Resize(ref h_Boundary, h_rexCount);

            int i = 0;
            DateTime previousDate = DateTime.MinValue;
            DateTime thisDate;
            foreach (DataRow dr in dt.Rows)
            {
                thisDate = Convert.ToDateTime(dr["Date"]);
                h_Ope[i] = Convert.ToDouble(dr["Ope"]);
                h_Hi[i] = Convert.ToDouble(dr["Hi"]);
                h_Lo[i] = Convert.ToDouble(dr["Lo"]);
                h_Clos[i] = Convert.ToDouble(dr["Clos"]);

                /* flag Boundary at begining and end of day */
                if (i > 0 && previousDate != thisDate)
                {
                    h_Boundary[i - 1] = true;
                    h_Boundary[i] = true;
                }

                i += 1;
                previousDate = thisDate;
            }
        }

        private void CreateNOWarrays(DataTable dt)
        {
            n_rexCount = dt.Rows.Count;
            Array.Resize(ref n_Ope, n_rexCount);
            Array.Resize(ref n_Hi, n_rexCount);
            Array.Resize(ref n_Lo, n_rexCount);
            Array.Resize(ref n_Clos, n_rexCount);
            Array.Resize(ref n_Boundary, n_rexCount);
            Array.Resize(ref n_Time, n_rexCount);

            int i = 0;
            DateTime previousDate = DateTime.MinValue;
            DateTime thisDate;
            foreach (DataRow dr in dt.Rows)
            {
                thisDate = Convert.ToDateTime(dr["Date"]);
                n_Ope[i] = Convert.ToDouble(dr["Ope"]);
                n_Hi[i] = Convert.ToDouble(dr["Hi"]);
                n_Lo[i] = Convert.ToDouble(dr["Lo"]);
                n_Clos[i] = Convert.ToDouble(dr["Clos"]);
                n_Time[i] = Convert.ToDateTime(dr["Time"].ToString());

                /* flag Boundary at begining and end of day */
                if (i > 0 && previousDate != thisDate)
                {
                    n_Boundary[i - 1] = true;
                    n_Boundary[i] = true;
                }

                i += 1;
                previousDate = thisDate;
            }
        }

        /* Develop Percentile of EucDist */
        public void CalculatePcentileVal(double Percentile, double[,] arrayResults)
        {
            rexCount = arrayResults.GetLength(0);
            colCount = arrayResults.GetLength(1);
            double[] euc = new double[rexCount];

            for (int n = 0; n < rexCount; n++)
            {
                euc[n] = arrayResults[n, 1];
            }

            Array.Sort(euc);

            PcentileVal = euc[(int)(rexCount * Percentile)];
        }

        /* Download history from SQL and add columns */
        public DataTable GetHistFromSQL(string Symbol, string BarInterval)
        {
            DateTime date;
            TimeSpan time;
            _Hist = new DataTable();

            string cxn = Properties.Settings.Default.TradingConnectionString;
            string sqlString =
$@"SELECT * 
FROM TSchartIntraday
WHERE Symbol='{Symbol}' AND BarInterval='{BarInterval}'
ORDER BY Date, Time";
            using (var sqlConn = new SqlConnection(cxn))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(_Hist);
            }

            _Hist.Columns.Add("DayPart", typeof(string));

            foreach (DataRow dr in _Hist.Rows)
            {
                date = Convert.ToDateTime(dr["Date"]);
                time = TimeSpan.Parse(dr["Time"].ToString());

                dr["DayPart"] = DayPart(date, time);
            }

            return _Hist;
        }

        /* Parse history into dayparts */
        public string DayPart(DateTime date, TimeSpan time)
        {
            TimeSpan early30Start = new TimeSpan(6, 30, 0); /* 06:30 AM Pacific */
            TimeSpan middayStart = new TimeSpan(7, 00, 0);
            TimeSpan last30Start = new TimeSpan(12, 30, 1);
            TimeSpan nightStart = new TimeSpan(13, 00, 1);
            string rtn = "----";

            if (time < early30Start)
            { rtn = "off-hours"; }  /*overnight */

            if (time >= early30Start && time < middayStart)
            { rtn = "early30"; }

            if (time >= middayStart && time < last30Start)
            { rtn = "midday"; }

            if (time >= last30Start && time <= nightStart)
            { rtn = "last30"; }

            if (time > nightStart)
            { rtn = "off-hours"; }  /*overnight */

            if (date.DayOfWeek == DayOfWeek.Saturday | date.DayOfWeek == DayOfWeek.Sunday)
            { rtn = "off-hours"; }  /* weekend */

            foreach (DateTime d in MetaTechIntraday.Services.Calendar.Holidays)
            {
                if (d.Date == date)
                {
                    rtn = "off-hours";  /* holiday */
                }
            }

            return rtn;
        }

        /* Select bar history subset by date range or daypart */
        public void HistSubset(string dayPart, DateTime firstDay, DateTime lastDay, ref DataTable dt)
        {
            var subset = from h in _Hist.AsEnumerable()
                .Where(i => i.Field<string>("DayPart") == dayPart)
                .Where(i => i.Field<DateTime>("Date") >= firstDay)
                .Where(i => i.Field<DateTime>("Date") <= lastDay)
                .OrderBy(i => i.Field<DateTime>("Date"))
                .ThenBy(i => i.Field<TimeSpan>("Time"))
                         select new
                         {
                             Date = h["Date"],
                             Time = h["Time"],
                             Ope = h["Ope"],
                             Hi = h["Hi"],
                             Lo = h["Lo"],
                             Clos = h["Clos"]
                         };

            dt = subset.ToDataTable();
        }

        public void CreateTables()
        {
            /* Create Diagnostic table 1 - results array */
            _diagTbl01 = new DataTable();
            _diagTbl01.Columns.Add("Index", typeof(long));
            _diagTbl01.Columns.Add("OuterRow", typeof(long));
            _diagTbl01.Columns.Add("OuterResult", typeof(double));
            _diagTbl01.Columns.Add("InnerRow", typeof(long));
            _diagTbl01.Columns.Add("InnerResult", typeof(double));
            _diagTbl01.Columns.Add("EucDist", typeof(double));

            /* Create Diagnostic Table 2  */
            _diagTbl02 = new DataTable();
            _diagTbl02.Columns.Add("Index", typeof(long));
            _diagTbl02.Columns.Add("Tally", typeof(long));
            _diagTbl02.Columns.Add("Price", typeof(double));
            _diagTbl02.Columns.Add("Bucket", typeof(double));
            _diagTbl02.Columns.Add("Avg", typeof(double));
            _diagTbl02.Columns.Add("OuterResult", typeof(double));
            _diagTbl02.Columns.Add("BuyGainLoss", typeof(double));
            _diagTbl02.Columns.Add("SellGainLoss", typeof(double));

            /* Create Trades1 table  */
            _Trades1 = new DataTable();
            _Trades1.Columns.Add("Index", typeof(int));
            _Trades1.Columns.Add("TimeStamp", typeof(DateTime));
            _Trades1.Columns.Add("nowRow", typeof(int));
            _Trades1.Columns.Add("PcentileVal", typeof(double));
            _Trades1.Columns.Add("avgHistResult", typeof(double));
            _Trades1.Columns.Add("itemsGot", typeof(int));
            _Trades1.Columns.Add("BuyThreshold", typeof(double));
            _Trades1.Columns.Add("SellThreshold", typeof(double));
            _Trades1.Columns.Add("BSH", typeof(string));
            _Trades1.Columns.Add("SliceText", typeof(string));

            /* Create Trades2 table  */
            _Trades2 = new DataTable();
            _Trades2.Columns.Add("Index", typeof(int));
            _Trades2.Columns.Add("BSH", typeof(string));
            _Trades2.Columns.Add("Price", typeof(double));
            _Trades2.Columns.Add("GainLoss", typeof(double));
            _Trades2.Columns.Add("Position", typeof(int));
            _Trades2.Columns.Add("Basis", typeof(double));
            _Trades2.Columns.Add("Timeout", typeof(int));
            _Trades2.Columns.Add("PositionChange", typeof(int));


        }

        public void ElapsedTimeUpdate()
        {
            IntradayOptimizationFORM.mafo.Invoke(new Action(() =>
            {
                ts = stopWatch.Elapsed;
                elapsedTime =
                    "Elapsed time = " +
                    string.Format("{0:00}:{1:00}:{2:00}",
                    ts.Hours, ts.Minutes, ts.Seconds);
                System.Threading.Thread.Sleep(05);
                IntradayOptimizationFORM.mafo.lblTimeNow.Text = "Time now = " + DateTime.Now.ToString();
                IntradayOptimizationFORM.mafo.lblTimeNow.Refresh();
                IntradayOptimizationFORM.mafo.lblElapsedTime.Text = elapsedTime;
                IntradayOptimizationFORM.mafo.lblElapsedTime.Refresh();
                IntradayOptimizationFORM.mafo.Refresh();
                System.Threading.Thread.Sleep(05);
                Application.DoEvents();
            }));
        }

        public void TablesToExcel()
        {
            if (CAPTUREdiagnostics)
            {
                try
                {
                    MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
                    exl.DataTable2Excel(_diagTbl01, $@"c:\@temp\diagTbl01.xlsx");
                    exl.DataTable2Excel(_diagTbl02, $@"c:\@temp\diagTbl02.xlsx");
                }
                catch (Exception e)
                {
                    MessageBox.Show(e.ToString(), "Error - failure to create Excel file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        public void MyUpdate(string qryUpdate, string CnxString = "default")
        {
            if (CnxString == "default")
            {
                CnxString = Properties.Settings.Default.TradingConnectionString;
            }

            SqlDataAdapter da;
            SqlConnection conn = new SqlConnection(CnxString);
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            conn.Open();
            da = new SqlDataAdapter(cmdUpdate);
            da.UpdateCommand = cmdUpdate;
            da.UpdateCommand.ExecuteNonQuery();

            /* cleanup */
            da?.Dispose();
            conn?.Close();
        }

        //private readonly List<DateTime?> Holidays = new List<DateTime?>
        //{
        //    /* stock market holiday schedule through 2022 */
        //    /* https://www.nyse.com/markets/hours-calendars */
        //    new DateTime(2020, 11, 26),
        //    new DateTime(2020, 11, 27, 13, 0, 0),
        //    new DateTime(2020, 12, 24, 13, 0, 0),
        //    new DateTime(2020, 12, 25),
        //    new DateTime(2021, 1, 1),
        //    new DateTime(2021, 1, 18),
        //    new DateTime(2021, 2, 15),
        //    new DateTime(2021, 4, 2),
        //    new DateTime(2021, 5, 31),
        //    new DateTime(2021, 7, 5),
        //    new DateTime(2021, 9, 6),
        //    new DateTime(2021, 11, 25),
        //    new DateTime(2021, 11, 26, 13, 0, 0),
        //    new DateTime(2021, 12, 24),
        //    new DateTime(2022, 1, 17),
        //    new DateTime(2022, 2, 21),
        //    new DateTime(2022, 4, 15),
        //    new DateTime(2022, 5, 30),
        //    new DateTime(2022, 7, 4),
        //    new DateTime(2022, 9, 5),
        //    new DateTime(2022, 11, 24),
        //    new DateTime(2022, 11, 25, 13, 0, 0),
        //    new DateTime(2022, 12, 26)
        //};

        public async Task<string> GetAuthToken()
        {
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string Authority = tokenData.Authority;
            return tokenData.AuthToken;
        }

    }
}
