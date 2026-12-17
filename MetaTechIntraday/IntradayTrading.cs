using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using System.Windows.Forms;
using System.Data;
using TradeStation.WebApi.Common;
using System.Diagnostics;
using System.Drawing;

namespace MetaTechIntraday
{
    class IntradayTrading2
    {
        bool CAPTUREdiagnostics = true;
        bool CAPTUREstream = false;
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        public readonly ExpiringCollection<TickBarResponse> _expiringCollection;
        private bool _stopStreaming;
        private Task _streamTickBarsTask;
        DataTable _Stream, _OHLC, _TradeLog;

        public IntradayTrading2(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _expiringCollection = new ExpiringCollection<TickBarResponse>(TimeSpan.FromMinutes(1));
        }

        public void TimedLoop()
        {
            bool RealTimeData, Newe, HistoricalData, StandardClose;
            double Ope, Hi, Lo, Clos, lastVal;
            long Volume;
            int StatusCode;

            bool GotFirstBar = false;
            Ope = Hi = Lo = Clos = lastVal = 0;
            int sId = 0;
            int eId = 0;

            // fixed values for streaming
            int intervalQuantity = 10;
            int barsBack = 5;

            // optimization values and variables
            string symbol = "ESM21";
            // // //int LookAhead = 5;
            int SliceSize = 5;
            double BuyThreshold = 0.40;
            double SellThreshold = -0.40;
            double Percentile = .08;
            // // // int MaxPositions = 5;

            var IntradayOptimization = new IntradayOptimization(null);

            IntradayOptimization.HistDate1 = new DateTime(2021, 01, 20).Date;
            IntradayOptimization.NowDate1 = new DateTime(2021, 01, 25).Date;

            string BSH;
            int itemsGot = 0;
            double histResult;
            double cumeHistResult = 0;
            double avgHistResult = 0;
            double PcentileVal = 0;
            bool histFail = false;
            double eucDist;
            double[,] EucArrayAll;
            double[,] histSlice = new double[SliceSize, 4];
            double[,] nowSlice = new double[SliceSize, 4];
            IntradayOptimization._hstOHLC = new DataTable();

            double[] n_Ope = new double[20000];
            double[] n_Hi = new double[20000];
            double[] n_Lo = new double[20000];
            IntradayOptimization.n_Clos = new double[20000];
            bool[] n_Boundary = new bool[20000];
            System.Media.SoundPlayer audio = new System.Media.SoundPlayer(Properties.Resources.Ding);

            IntradayTradingFORM.mafo.lbl_Status.Text = "Data prep underway...";
            IntradayTradingFORM.mafo.lbl_Status.Refresh();
            IntradayTradingFORM.mafo.Refresh();

            IntradayOptimization.PrepData();
            IntradayOptimization.CreateHISTarrays(IntradayOptimization._hstOHLC);
            IntradayOptimization.h_rexCount = IntradayOptimization._hstOHLC.Rows.Count;
            IntradayOptimization.histRecCount = IntradayOptimization.h_rexCount;
            EucArrayAll = new double[(int)(1), IntradayOptimization.h_rexCount];


            if (IntradayTradingFORM.mafo.Run)
            {
                _stopStreaming = false;
                _streamTickBarsTask = Task.Run(() => StreamTickBars(symbol, intervalQuantity, barsBack));

                if (CAPTUREdiagnostics)
                {
                    _Stream = new DataTable();
                    _Stream.Columns.Add("Id", typeof(long));
                    _Stream.Columns.Add("LoopDateTime", typeof(DateTime));
                    _Stream.Columns.Add("TimeStamp", typeof(DateTime));
                    _Stream.Columns.Add("Symbol", typeof(string));
                    _Stream.Columns.Add("Close", typeof(double));
                    _Stream.Columns.Add("TotalVolume", typeof(double));
                    _Stream.Columns.Add("StatusCode", typeof(int));
                    _Stream.Columns.Add("Status_RealTimeData", typeof(bool));
                    _Stream.Columns.Add("Status_New", typeof(bool));
                    _Stream.Columns.Add("Status_HistoricalData", typeof(bool));
                    _Stream.Columns.Add("Status_StandardClose", typeof(bool));

                    _OHLC = new DataTable();
                    _OHLC.Columns.Add("Id", typeof(long));
                    _OHLC.Columns.Add("Symbol", typeof(string));
                    _OHLC.Columns.Add("TimeStamp", typeof(DateTime));
                    _OHLC.Columns.Add("Ope", typeof(double));
                    _OHLC.Columns.Add("Hi", typeof(double));
                    _OHLC.Columns.Add("Lo", typeof(double));
                    _OHLC.Columns.Add("Clos", typeof(double));
                    _OHLC.Columns.Add("Volume", typeof(double));

                    _TradeLog = new DataTable();
                    _TradeLog.Columns.Add("Id", typeof(long));
                    _TradeLog.Columns.Add("LoopDateTime", typeof(DateTime));
                    _TradeLog.Columns.Add("TimeStamp", typeof(DateTime));
                    _TradeLog.Columns.Add("Symbol", typeof(string));
                    _TradeLog.Columns.Add("BSH", typeof(string));
                    _TradeLog.Columns.Add("Price", typeof(double));
                    _TradeLog.Columns.Add("GainLoss", typeof(double));
                    _TradeLog.Columns.Add("Position", typeof(int));
                    _TradeLog.Columns.Add("Basis", typeof(double));
                    _TradeLog.Columns.Add("Timeout", typeof(int));
                    _TradeLog.Columns.Add("PositionChange", typeof(int));
                }
            }

            /* Timed loop begin */
            while (IntradayTradingFORM.mafo.Run)
            {
                System.Threading.Thread.Sleep(01);
                IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {DateTime.Now.ToString()}";
                IntradayTradingFORM.mafo.lbl_Status.Refresh();
                IntradayTradingFORM.mafo.Refresh();
                Application.DoEvents();

                /* Fire at hh:mm:10, hh:mm:20, etc */
                if (DateTime.Now.Second % 10 == 0)
                {
                    DateTime loopTimeStamp = DateTime.Now;
                    GotFirstBar = false;
                    Ope = Hi = Lo = Clos = lastVal = 0;
                    Volume = 0;

                    var items = _expiringCollection.RemoveAll().ToList();
                    items.Sort((x, y) => DateTime.Compare(x.TimeStamp ??= DateTime.MinValue, y.TimeStamp ??= DateTime.MinValue));
                    foreach (TickBarResponse tbr in items)
                    {
                        StatusCode = Convert.ToInt32(tbr.StatusCode);
                        RealTimeData = Convert.ToBoolean(tbr.Status.RealTimeData);
                        Newe = Convert.ToBoolean(tbr.Status.New);
                        HistoricalData = Convert.ToBoolean(tbr.Status.HistoricalData);
                        StandardClose = Convert.ToBoolean(tbr.Status.StandardClose);

                        sId += 1;
                        if (CAPTUREdiagnostics)
                        {
                            DataRow sdr = _Stream.NewRow();
                            sdr["Id"] = sId;
                            sdr["LoopDateTime"] = loopTimeStamp;
                            sdr["TimeStamp"] = tbr.TimeStamp;
                            sdr["Symbol"] = tbr.Symbol;
                            sdr["Close"] = tbr.Close;
                            sdr["TotalVolume"] = tbr.TotalVolume;
                            sdr["StatusCode"] = StatusCode;
                            sdr["Status_RealTimeData"] = RealTimeData;
                            sdr["Status_New"] = Newe;
                            sdr["Status_HistoricalData"] = HistoricalData;
                            sdr["Status_StandardClose"] = StandardClose;
                            _Stream.Rows.Add(sdr);
                        }

                        /* develop ope-hi-lo-clos */
                        if (StatusCode == 10) /* status new(2) & historic(8) */
                        {
                            if (!GotFirstBar)
                            {
                                Ope = tbr.Close;
                                Hi = tbr.Close;
                                Lo = tbr.Close;
                                GotFirstBar = true;
                            }
                            if (tbr.Close > Hi) { Hi = tbr.Close; }
                            if (tbr.Close < Lo) { Lo = tbr.Close; }
                            lastVal = tbr.Close;
                            Volume += tbr.TotalVolume;
                        }
                    }
                    Clos = lastVal;

                    /* Strategy start
                     * ============== */
                    eId += 1;

                    n_Ope[eId] = Ope;
                    n_Hi[eId] = Hi;
                    n_Lo[eId] = Lo;
                    IntradayOptimization.n_Clos[eId] = Clos;

                    if (eId > SliceSize + 1 && Clos > 0 && Ope > 0 && Hi > 0  && Lo > 0)
                    {
                        string SliceTxt = "";
                        for (int n = 0; n < SliceSize; n++)
                        {
                            nowSlice[n, 0] = n_Ope[eId - SliceSize + n + 1] - n_Ope[eId - SliceSize + n];
                            nowSlice[n, 1] = n_Hi[eId - SliceSize + n + 1] - n_Hi[eId - SliceSize + n];
                            nowSlice[n, 2] = n_Lo[eId - SliceSize + n + 1] - n_Lo[eId - SliceSize + n];
                            nowSlice[n, 3] = IntradayOptimization.n_Clos[eId - SliceSize + n + 1] - IntradayOptimization.n_Clos[eId - SliceSize + n];
                            SliceTxt +=
                               $@"{n}: {nowSlice[n, 0]} {nowSlice[n, 1]} {nowSlice[n, 2]} {nowSlice[n, 3]} ; ";
                        }

                        /* Hist loop */
                        for (int histRow = 0; histRow <= IntradayOptimization.histRecCount - SliceSize - 1; histRow++)
                        {
                            histSlice = IntradayOptimization.MakeSlice(histRow, SliceSize, ref histFail, "hist");

                            if (histRow + IntradayOptimization.LookAhead < IntradayOptimization.h_rexCount)
                            {
                                /* Compute Euc dist */
                                eucDist = IntradayOptimization.EucDist(nowSlice, histSlice);
                                EucArrayAll[0, histRow] = eucDist;
                            }
                        } /* end of Hist Loop */


                        itemsGot = 0;
                        cumeHistResult = 0;

                        /* compute percentile value */
                        double[] EucHistDay = new double[IntradayOptimization.h_rexCount];
                        for (int n = 0; n < IntradayOptimization.h_rexCount; n++)
                        {
                            EucHistDay[n] = EucArrayAll[0, n];
                        }
                        Array.Sort(EucHistDay);
                        PcentileVal = EucHistDay[(int)(IntradayOptimization.h_rexCount * Percentile)];


                        for (int n = 0; n < IntradayOptimization.h_rexCount - IntradayOptimization.LookAhead; n++)
                        {
                            if (EucArrayAll[0, n] < PcentileVal)
                            {
                                itemsGot += 1;
                                histResult = IntradayOptimization.h_Clos[IntradayOptimization.LookAhead + n] - IntradayOptimization.h_Clos[n];
                                cumeHistResult += histResult;
                                avgHistResult = cumeHistResult / (double)(itemsGot);
                            }
                        }

                        if (avgHistResult > BuyThreshold)
                        {
                            BSH = "buy";
                        }
                        else if (avgHistResult < SellThreshold)
                        {
                            BSH = "sell";
                        }
                        else
                        {
                            BSH = "hold";
                        }

                        if (CAPTUREdiagnostics)
                        {
                            DataRow dr = IntradayOptimization._Trades1.NewRow();
                            dr["Index"] = IntradayOptimization.Idx;
                            dr["TimeStamp"] = loopTimeStamp;
                            dr["nowRow"] = eId;
                            dr["PcentileVal"] = PcentileVal;
                            dr["avgHistResult"] = avgHistResult;
                            dr["itemsGot"] = itemsGot;
                            dr["BuyThreshold"] = BuyThreshold;
                            dr["SellThreshold"] = SellThreshold;
                            dr["BSH"] = BSH;
                            dr["SliceText"] = SliceTxt;
                            IntradayOptimization._Trades1.Rows.Add(dr);
                        }

                        IntradayOptimization.TradeManagement(eId, BSH, "Live");
                    }

                    /* Strategy end
                     * ============== */

                    if (CAPTUREdiagnostics)
                    {
                        DataRow odr = _OHLC.NewRow();
                        odr["Id"] = eId;
                        odr["Symbol"] = symbol;
                        odr["TimeStamp"] = loopTimeStamp;
                        odr["Ope"] = Ope;
                        odr["Hi"] = Hi;
                        odr["Lo"] = Lo;
                        odr["Clos"] = Clos;
                        odr["Volume"] = Volume;
                        _OHLC.Rows.Add(odr);
                    }

                    // // // audio.Play();
                    IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {loopTimeStamp.ToString()}  10-sec interval";
                    IntradayTradingFORM.mafo.lbl_Status.Refresh();

                    IntradayTradingFORM.mafo.lbl_Cume.Text = 
$@"GainLoss Points  {IntradayOptimization.TotalGainLossPoints.ToString("N2")}   PositionChanges {IntradayOptimization.PositionChanges.ToString("N0")} ";
                    IntradayTradingFORM.mafo.lbl_Cume.Refresh();

                    IntradayTradingFORM.mafo.Refresh();
                    System.Threading.Thread.Sleep(1000);
                    Application.DoEvents();
                }
                /* Timed loop end */
            }

            if (CAPTUREdiagnostics)
            {
                IntradayTradingFORM.mafo.lbl_Status.Text = "Exporting diagnostic data to Excel...";
                IntradayTradingFORM.mafo.lbl_Status.Refresh();
                IntradayTradingFORM.mafo.Refresh();

                MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
                exl.DataTable2Excel(_OHLC, $@"c:\@temp\OHLC.xlsx");
                exl.DataTable2Excel(IntradayOptimization._Trades1, $@"c:\@temp\Trades1.xlsx");
                exl.DataTable2Excel(IntradayOptimization._Trades2, $@"c:\@temp\Trades2.xlsx");

                IntradayTradingFORM.mafo.lbl_Status.Text = "Done.";
                IntradayTradingFORM.mafo.lbl_Status.Refresh();
                IntradayTradingFORM.mafo.Refresh();
            }

            if (CAPTUREstream)
            {
                MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
                exl.DataTable2Excel(_Stream, $@"c:\@temp\Stream.xlsx"); 
            }
        }

        public static void ArrayRoll (ref double[] oldArray)
        {
            var newArray = new double[oldArray.Length];
            Array.Copy(oldArray, 1, newArray, 0, oldArray.Length - 1);
            oldArray = newArray;
        }

        public async Task StreamTickBars(string symbol, int intervalQuantity, int barsBack)
        {
            string authToken = await IntradayTradingFORM.mafo.GetAuthToken();
            IAsyncEnumerable<TickBarResponse> tickBarCollection = _tradeStationApiClient.StreamTickBarsAsync(symbol, intervalQuantity, barsBack, authToken);

            await foreach (TickBarResponse tickBar in tickBarCollection)
            {
                // add tick bars to the expiring collection as they stream in
                _expiringCollection.Add(tickBar);
                if (_stopStreaming)
                {
                    break;
                }
            }
        }

    }
}
