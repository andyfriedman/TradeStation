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
using System.IO;
using System.Text;
using System.Data.SqlClient;
using MetaTechIntraday.Services;

namespace MetaTechIntraday
{
    class ItdTrd
    {
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        public readonly ExpiringCollection<TickBarResponse> _expiringCollection;
        //public readonly ITradeStationService _tradeStationService;
        private readonly IServiceProvider serviceProvider;
        private bool _stopStreaming;
        private Task _streamTickBarsTask;

        MetaTechIntraday.Services.AlertEmail ae = new MetaTechIntraday.Services.AlertEmail();
        MetaTechIntraday.Services.AppLog ap = new MetaTechIntraday.Services.AppLog();
        public DataTable CSV;

        public ItdTrd(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _expiringCollection = new ExpiringCollection<TickBarResponse>(TimeSpan.FromMinutes(1));
            this.serviceProvider = serviceProvider;
        }

        public void NewStreamData(string tKey, int timeModulus = 0)
        {
            /* UX */
            IntradayTradingFORM.mafo.lbl_Status.Text = $@"Preparing tables and arrays...";
            IntradayTradingFORM.mafo.lbl_Status.Refresh();
            IntradayTradingFORM.mafo.Refresh();

            /* fixed values for streaming */
            int intervalQuantity = 10;
            int barsBack = 5;

            /* local constants or variables */
            DateTime arbitraryDate = new DateTime();
            arbitraryDate = DateTime.Now.AddDays(360);
            string tradeSymbol = "MESM21";

            int eId = 0;
            int failDiff;
            int failDiffOld = 0;
            int StatusCode;
            bool GotFirstBar;
            bool RealTimeData, Newe, StandardClose, HistoricalData;
            double Ope, Hi, Lo, Clos, lastVal, Volume;
            int zeroTally = 0;
            double[] stream_Ope = new double[20000];
            double[] stream_Hi = new double[20000];
            double[] stream_Lo = new double[20000];
            double[] stream_Clos = new double[20000];
            long streamIndex = 0;

            /* Get SQL ready */
            SqlDataAdapter da;
            SqlConnection conn = new SqlConnection(Properties.Settings.Default.TradingConnectionString);
            conn.Open();

            /* Get values from Parameter SQL table  */
            DataTable dt = new DataTable();
            string HistSymbol = "@ES";
            string SQL = $@"
select * from IntraDayParams where Symbol = '{HistSymbol}' and tKey='{tKey}'
";
            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(SQL, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(dt);
            }
            DataRow[] dataRowArray = dt.Select("");

            if (dataRowArray.Length == 0)
            {
                throw new Exception($@"No parameter records found for tKey = {tKey}");
            }

            /* Begin optimization variables for live  */
            var newIntraDayOpt = new NewIntradayOpt(serviceProvider);

            // // //string HistSymbol = "@ES";
            string HistBarInterval = "05 sec";
            int yr = 2021;
            int mo = 04;
            int dae = 27;
            MessageBox.Show($@"yr={yr} mo={mo} day={dae}", "Hist day...", MessageBoxButtons.OK, MessageBoxIcon.Information);
            newIntraDayOpt.HistDate1 = new DateTime(yr, mo, dae);
            newIntraDayOpt.GetHistFromSQL(HistSymbol, HistBarInterval);
            newIntraDayOpt.HistSubset("midday", newIntraDayOpt.HistDate1, newIntraDayOpt.HistDate1, ref newIntraDayOpt._hstOHLC);
            if (newIntraDayOpt._hstOHLC.Rows.Count == 0)
            {
                throw new Exception("No data for selected history day.");
            }

            newIntraDayOpt.CreateTables();
            newIntraDayOpt.CreateHISTarrays(newIntraDayOpt._hstOHLC);

            newIntraDayOpt.LookAhead = Convert.ToInt32(dataRowArray[0]["LookAhead"]);
            newIntraDayOpt.SliceSize = Convert.ToInt32(dataRowArray[0]["Slice"]);
            newIntraDayOpt.threshold = Convert.ToDouble(dataRowArray[0]["Threshold"]);
            newIntraDayOpt.Percentile = Convert.ToDouble(dataRowArray[0]["Pcentile"]);
            newIntraDayOpt.MaxPositions = Convert.ToInt32(dataRowArray[0]["MaxPositions"]);
            newIntraDayOpt.exitFactor = Convert.ToDouble(dataRowArray[0]["ExitFactor"]);
            newIntraDayOpt.bailFactor = Convert.ToDouble(dataRowArray[0]["BailFactor"]);
            /* End optimization variables for live  */

            newIntraDayOpt.n_rexCount = newIntraDayOpt.SliceSize + 1;
            Array.Resize(ref newIntraDayOpt.n_Ope, newIntraDayOpt.n_rexCount);
            Array.Resize(ref newIntraDayOpt.n_Hi, newIntraDayOpt.n_rexCount);
            Array.Resize(ref newIntraDayOpt.n_Lo, newIntraDayOpt.n_rexCount);
            Array.Resize(ref newIntraDayOpt.n_Clos, newIntraDayOpt.n_rexCount);
            Array.Resize(ref newIntraDayOpt.n_Boundary, newIntraDayOpt.n_rexCount);
            Array.Resize(ref newIntraDayOpt.n_Time, newIntraDayOpt.n_rexCount);

            if (IntradayTradingFORM.mafo.Run)
            {
                _stopStreaming = false;
                _streamTickBarsTask = Task.Run(() => StreamTickBars(tradeSymbol, intervalQuantity, barsBack));
                MakeCsvTable();
            }

            /* Main loop */
            while (IntradayTradingFORM.mafo.Run)
            {
                System.Threading.Thread.Sleep(01);
                IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {DateTime.Now.ToString()}";
                IntradayTradingFORM.mafo.lbl_Status.Refresh();
                IntradayTradingFORM.mafo.Refresh();
                Application.DoEvents();

                /* Fire at hh:mm:10, hh:mm:20, etc */
                if (DateTime.Now.Second % 5 == timeModulus)
                {
                    DateTime loopTimeStamp = DateTime.Now;
                    GotFirstBar = false;
                    Ope = Hi = Lo = Clos = lastVal = Volume = 0;

                    var streamItems = _expiringCollection.RemoveAll().ToList();
                    streamItems.Sort((x, y) => DateTime.Compare(x.TimeStamp ??= DateTime.MinValue, y.TimeStamp ??= DateTime.MinValue));
                    int tbrTally = 0;
                    foreach (TickBarResponse tbr in streamItems)
                    {
                        tbrTally += 1;
                        StatusCode = Convert.ToInt32(tbr.StatusCode);
                        RealTimeData = Convert.ToBoolean(tbr.Status.RealTimeData);
                        Newe = Convert.ToBoolean(tbr.Status.New);
                        HistoricalData = Convert.ToBoolean(tbr.Status.HistoricalData);
                        StandardClose = Convert.ToBoolean(tbr.Status.StandardClose);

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
                        Clos = lastVal;
                    }

                    /* Begin trading, Sim or Live */
                    if (Clos > 0)
                    {
                        streamIndex += 1;
                        stream_Ope[streamIndex] = Ope;
                        stream_Hi[streamIndex] = Hi;
                        stream_Lo[streamIndex] = Lo;
                        stream_Clos[streamIndex] = Clos;
                    }

                    if (streamIndex > newIntraDayOpt.SliceSize + 1 && Clos > 0)
                    {
                        newIntraDayOpt.n_rexCount = newIntraDayOpt.SliceSize;

                        long nZero = streamIndex - newIntraDayOpt.SliceSize;
                        for (long n = nZero; n <= streamIndex; n++)
                        {
                            newIntraDayOpt.n_Ope[n - nZero] = stream_Ope[n];
                            newIntraDayOpt.n_Hi[n - nZero] = stream_Hi[n];
                            newIntraDayOpt.n_Lo[n - nZero] = stream_Lo[n];
                            newIntraDayOpt.n_Clos[n - nZero] = stream_Clos[n];
                            newIntraDayOpt.n_Time[n - nZero] = loopTimeStamp;
                        }

                        newIntraDayOpt.SimTradePart1("live");
                        newIntraDayOpt.nowRecCount = newIntraDayOpt.SliceSize + 1;
                        newIntraDayOpt.SimTradePart2(Side.buy, "live");
                        newIntraDayOpt.SimTradePart2(Side.sel, "live");
                    }
                    /* End of trading */

                    /* Add stream row to local table */
                    eId += 1;
                    DataRow dr = CSV.NewRow();
                    dr["Date"] = arbitraryDate.Date.ToString("MM/dd/yyyy");
                    dr["Time"] = loopTimeStamp.TimeOfDay.ToString("hh\\:mm\\:ss");
                    dr["Ope"] = Ope;
                    dr["Hi"] = Hi;
                    dr["Lo"] = Lo;
                    dr["Clos"] = Clos;
                    dr["Up"] = 0;
                    dr["Down"] = 0;
                    dr["Volume"] = Volume;
                    CSV.Rows.Add(dr);

                    /* Add stream row to SQL Stream table */
                    string SQLinsertQuery = $@"
INSERT INTO TSchartStream 
(Machine, CaptureDate, Symbol, Date, 
Time, Ope, Hi, Lo, Clos, Up, Down, Volume )
VALUES 
('{Environment.MachineName}', '{DateTime.Now.Date.ToString("MM/dd/yyyy")}', '{tradeSymbol}', '{arbitraryDate.Date.ToString("MM/dd/yyyy")}',
'{loopTimeStamp.TimeOfDay.ToString("hh\\:mm\\:ss")}', {Ope}, {Hi}, {Lo}, {Clos}, {0}, {0}, {Volume});
";
                    SqlCommand cmdUpdate = new SqlCommand(SQLinsertQuery, conn);
                    da = new SqlDataAdapter(cmdUpdate);
                    da.UpdateCommand = cmdUpdate;
                    da.UpdateCommand.ExecuteNonQuery();

                    if (tbrTally == 0)
                    {
                        zeroTally += 1;
                        failDiff = eId - zeroTally;

                        /* Restart streaming if no data received */
                        IntradayTradingFORM.mafo.StartStreamingTickBars(tradeSymbol, intervalQuantity, barsBack);

                        /* Error - display in form, send text to phone via email, add to SQL log */
                        string Msg = $@"Zero-tally count = {zeroTally}; Last at {DateTime.Now.ToString()}";
                        IntradayTradingFORM.mafo.lbl_error.Text = Msg;
                        IntradayTradingFORM.mafo.lbl_error.Refresh();
                        IntradayTradingFORM.mafo.Refresh();

                        if (zeroTally > 1 && failDiff > failDiffOld)
                        {
                            ap.AppLogEntry("Zero-tally", Msg);
                            if (IntradayTradingFORM.mafo.radioButtonYes.Checked)
                            {
                                ae.SendEmail(Msg);
                            }
                        }

                        failDiffOld = failDiff;
                    }

                    /* End of cycle */
                    IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {loopTimeStamp.ToString()}  05-sec interval";
                    IntradayTradingFORM.mafo.lbl_Status.Refresh();
                    IntradayTradingFORM.mafo.Refresh();
                    System.Threading.Thread.Sleep(1000);
                    Application.DoEvents();

                }
            }

            /* Shut down */
            _stopStreaming = true;
            conn.Close();

            /* export to Excel */
            MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
            exl.DataTable2Excel(CSV, $@"c:\@temp\OHLC.xlsx");

            /* make row array for export to CSV text */
            string RankColumn = "Time";
            DataRow[] roArray = null;
            roArray = (from r in CSV.AsEnumerable()
                       orderby r[RankColumn] ascending
                       select r).ToArray();
            RowArrayToText(roArray, "OHLC");

            IntradayTradingFORM.mafo.lbl_Status.Text = $@"Done.";
            IntradayTradingFORM.mafo.lbl_Status.Refresh();
            IntradayTradingFORM.mafo.Refresh();
        }

        public void StreamData(string tKey, int timeModulus = 0)
        {
            /* UX */
            IntradayTradingFORM.mafo.lbl_Status.Text = $@"Preparing tables and arrays...";
            IntradayTradingFORM.mafo.lbl_Status.Refresh();
            IntradayTradingFORM.mafo.Refresh();

            /* fixed values for streaming */
            int intervalQuantity = 10;
            int barsBack = 5;

            /* local constants or variables */
            DateTime arbitraryDate = new DateTime();
            arbitraryDate = DateTime.Now.AddDays(360);
            string tradeSymbol = "MESM21";
            
            int eId = 0;
            int failDiff;
            int failDiffOld = 0;
            int StatusCode;
            bool GotFirstBar;
            bool RealTimeData, Newe, StandardClose, HistoricalData;
            double Ope, Hi, Lo, Clos, lastVal, Volume;
            int zeroTally = 0;
            double[] stream_Ope = new double[20000];
            double[] stream_Hi = new double[20000];
            double[] stream_Lo = new double[20000];
            double[] stream_Clos = new double[20000];
            long streamIndex = 0;

            /* Get SQL ready */
            SqlDataAdapter da;
            SqlConnection conn = new SqlConnection(Properties.Settings.Default.TradingConnectionString);
            conn.Open();

            /* Get values from Parameter SQL table  */
            DataTable dt = new DataTable();
            string HistSymbol = "@ES";
            string SQL = $@"
select * from IntraDayParams where Symbol = '{HistSymbol}' and tKey='{tKey}'
";
            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(SQL, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(dt);
            }
            DataRow[] dataRowArray = dt.Select("");

            if (dataRowArray.Length == 0) 
            { 
                throw new Exception($@"No parameter records found for tKey = {tKey}"); 
            }

            /* Begin optimization variables for live  */
            var intradayOptimization = new IntradayOptimization(serviceProvider);

            // // //string HistSymbol = "@ES";
            string HistBarInterval = "05 sec";
            int yr = 2021;
            int mo = 04;
            int dae = 27;
            MessageBox.Show($@"yr={yr} mo={mo} day={dae}", "Hist day...", MessageBoxButtons.OK, MessageBoxIcon.Information);
            intradayOptimization.HistDate1 = new DateTime(yr, mo, dae);
            intradayOptimization.GetHistFromSQL(HistSymbol, HistBarInterval);
            intradayOptimization.GetMargins();
            intradayOptimization.HistSubset("midday", intradayOptimization.HistDate1, intradayOptimization.HistDate1, ref intradayOptimization._hstOHLC);
            if (intradayOptimization._hstOHLC.Rows.Count == 0) 
            {
                throw new Exception("No data for selected history day.");
            }
            
            intradayOptimization.CreateTables();
            intradayOptimization.CreateHISTarrays(intradayOptimization._hstOHLC);
            intradayOptimization.ComputeStdDev();

            intradayOptimization.LookAhead = Convert.ToInt32(dataRowArray[0]["LookAhead"]);
            intradayOptimization.SliceSize = Convert.ToInt32(dataRowArray[0]["Slice"]);
            intradayOptimization.buyThreshold = Convert.ToDouble(dataRowArray[0]["BuyThreshold"]); 
            intradayOptimization.selThreshold = Convert.ToDouble(dataRowArray[0]["SellThreshold"]); 
            intradayOptimization.Percentile = Convert.ToDouble(dataRowArray[0]["Pcentile"]); 
            intradayOptimization.MaxPositions = Convert.ToInt32(dataRowArray[0]["MaxPositions"]); 
            intradayOptimization.exitFactor = Convert.ToDouble(dataRowArray[0]["ExitFactor"]);
            intradayOptimization.bailFactor = Convert.ToDouble(dataRowArray[0]["BailFactor"]);
            /* End optimization variables for live  */

            intradayOptimization.n_rexCount = intradayOptimization.SliceSize + 1;
            Array.Resize(ref intradayOptimization.n_Ope, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Hi, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Lo, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Clos, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Boundary, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Time, intradayOptimization.n_rexCount);

            if (IntradayTradingFORM.mafo.Run)
            {
                _stopStreaming = false;
                _streamTickBarsTask = Task.Run(() => StreamTickBars(tradeSymbol, intervalQuantity, barsBack));
                MakeCsvTable();
            }

            /* Main loop */
            while (IntradayTradingFORM.mafo.Run)
            {
                System.Threading.Thread.Sleep(01);
                IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {DateTime.Now.ToString()}";
                IntradayTradingFORM.mafo.lbl_Status.Refresh();
                IntradayTradingFORM.mafo.Refresh();
                Application.DoEvents();

                /* Fire at hh:mm:10, hh:mm:20, etc */
                if (DateTime.Now.Second % 5 == timeModulus)
                {
                    DateTime loopTimeStamp = DateTime.Now;
                    GotFirstBar = false;
                    Ope = Hi = Lo = Clos = lastVal = Volume = 0;

                    var streamItems = _expiringCollection.RemoveAll().ToList();
                    streamItems.Sort((x, y) => DateTime.Compare(x.TimeStamp ??= DateTime.MinValue, y.TimeStamp ??= DateTime.MinValue));
                    int tbrTally = 0;
                    foreach (TickBarResponse tbr in streamItems)
                    {
                        tbrTally += 1;
                        StatusCode = Convert.ToInt32(tbr.StatusCode);
                        RealTimeData = Convert.ToBoolean(tbr.Status.RealTimeData);
                        Newe = Convert.ToBoolean(tbr.Status.New);
                        HistoricalData = Convert.ToBoolean(tbr.Status.HistoricalData);
                        StandardClose = Convert.ToBoolean(tbr.Status.StandardClose);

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
                        Clos = lastVal;
                    }

                    /* Begin trading, Sim or Live */
                    if (Clos > 0)
                    {
                        streamIndex += 1;
                        stream_Ope[streamIndex] = Ope;
                        stream_Hi[streamIndex] = Hi;
                        stream_Lo[streamIndex] = Lo;
                        stream_Clos[streamIndex] = Clos;
                    }

                    if (streamIndex > intradayOptimization.SliceSize + 1 && Clos > 0)
                    {
                        intradayOptimization.n_rexCount = intradayOptimization.SliceSize;

                        long nZero = streamIndex - intradayOptimization.SliceSize ;
                        for (long n = nZero; n <= streamIndex; n++)
                        {
                            intradayOptimization.n_Ope[n - nZero] = stream_Ope[n];
                            intradayOptimization.n_Hi[n - nZero] = stream_Hi[n];
                            intradayOptimization.n_Lo[n - nZero] = stream_Lo[n];
                            intradayOptimization.n_Clos[n - nZero] = stream_Clos[n];
                            intradayOptimization.n_Time[n - nZero] = loopTimeStamp;
                        }

                        intradayOptimization.SimTradePart1("live");
                        intradayOptimization.nowRecCount = intradayOptimization.SliceSize + 1;
                        intradayOptimization.SimTradePart2("live");
                    }
                    /* End of trading */

                    /* Add stream row to local table */
                    eId += 1;
                    DataRow dr = CSV.NewRow();
                    dr["Date"] = arbitraryDate.Date.ToString("MM/dd/yyyy");
                    dr["Time"] = loopTimeStamp.TimeOfDay.ToString("hh\\:mm\\:ss");
                    dr["Ope"] = Ope;
                    dr["Hi"] = Hi;
                    dr["Lo"] = Lo;
                    dr["Clos"] = Clos;
                    dr["Up"] = 0;
                    dr["Down"] = 0;
                    dr["Volume"] = Volume;
                    CSV.Rows.Add(dr);

                    /* Add stream row to SQL Stream table */
                    string SQLinsertQuery = $@"
INSERT INTO TSchartStream 
(Machine, CaptureDate, Symbol, Date, 
Time, Ope, Hi, Lo, Clos, Up, Down, Volume )
VALUES 
('{Environment.MachineName}', '{DateTime.Now.Date.ToString("MM/dd/yyyy")}', '{tradeSymbol}', '{arbitraryDate.Date.ToString("MM/dd/yyyy")}',
'{loopTimeStamp.TimeOfDay.ToString("hh\\:mm\\:ss")}', {Ope}, {Hi}, {Lo}, {Clos}, {0}, {0}, {Volume});
";
                    SqlCommand cmdUpdate = new SqlCommand(SQLinsertQuery, conn);
                    da = new SqlDataAdapter(cmdUpdate);
                    da.UpdateCommand = cmdUpdate;
                    da.UpdateCommand.ExecuteNonQuery();

                    if (tbrTally == 0)
                    {
                        zeroTally += 1;
                        failDiff = eId - zeroTally;

                        /* Restart streaming if no data received */
                        IntradayTradingFORM.mafo.StartStreamingTickBars(tradeSymbol, intervalQuantity, barsBack);

                        /* Error - display in form, send text to phone via email, add to SQL log */
                        string Msg = $@"Zero-tally count = {zeroTally}; Last at {DateTime.Now.ToString()}";
                        IntradayTradingFORM.mafo.lbl_error.Text = Msg;
                        IntradayTradingFORM.mafo.lbl_error.Refresh();
                        IntradayTradingFORM.mafo.Refresh();

                        if (zeroTally > 1 && failDiff > failDiffOld)
                        {
                            ap.AppLogEntry("Zero-tally", Msg);
                            if (IntradayTradingFORM.mafo.radioButtonYes.Checked)
                            {
                                ae.SendEmail(Msg);
                            }
                        }
                        
                        failDiffOld = failDiff;
                    }

                    /* End of cycle */
                    IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {loopTimeStamp.ToString()}  05-sec interval";
                    IntradayTradingFORM.mafo.lbl_Status.Refresh();
                    IntradayTradingFORM.mafo.Refresh();
                    System.Threading.Thread.Sleep(1000);
                    Application.DoEvents();

                }
            }

            /* Shut down */
            _stopStreaming = true;
            conn.Close();

            /* export to Excel */
            MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
            exl.DataTable2Excel(CSV, $@"c:\@temp\OHLC.xlsx");

            /* make row array for export to CSV text */
            string RankColumn = "Time";
            DataRow[] roArray = null;
            roArray = (from r in CSV.AsEnumerable()
                        orderby r[RankColumn] ascending
                        select r).ToArray();
            RowArrayToText(roArray, "OHLC");

            IntradayTradingFORM.mafo.lbl_Status.Text = $@"Done.";
            IntradayTradingFORM.mafo.lbl_Status.Refresh();
            IntradayTradingFORM.mafo.Refresh();
        }

        public async Task StreamTickBars(string symbol, int intervalQuantity, int barsBack)
        {
            string authToken = await IntradayTradingFORM.mafo.GetAuthToken();

            try
            {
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
            catch (Exception ex)
            {
                ap.AppLogEntry("Stream error", ex.ToString());
                IntradayTradingFORM.mafo.lbl_error.Text = $@"Stream Error at {DateTime.Now.ToString()} ....  see applog for details";
                IntradayTradingFORM.mafo.lbl_error.Refresh();
                IntradayTradingFORM.mafo.Refresh();
                System.Media.SoundPlayer audio = new System.Media.SoundPlayer(Properties.Resources.Ding);
                audio.Play();
                if (IntradayTradingFORM.mafo.radioButtonYes.Checked)
                {
                    ae.SendEmail("Stream error:  " + ex.ToString());
                }

                IntradayTradingFORM.mafo.StartStreamingTickBars(symbol, intervalQuantity, barsBack);
            }

        }

        void MakeCsvTable()
        {
            CSV = new DataTable();
            CSV.Columns.Add("Date", typeof(string));
            CSV.Columns.Add("Time", typeof(string));
            CSV.Columns.Add("Ope", typeof(double));
            CSV.Columns.Add("Hi", typeof(double));
            CSV.Columns.Add("Lo", typeof(double));
            CSV.Columns.Add("Clos", typeof(double));
            CSV.Columns.Add("Up", typeof(int));
            CSV.Columns.Add("Down", typeof(int));
            CSV.Columns.Add("Volume", typeof(int));
        }

        void RowArrayToText(DataRow[] roArray, string fileName)
        {
            int Len = -1 + roArray.GetLength(0);
            int Wid = -1 + roArray[0].ItemArray.GetLength(0);
            string csvPath = @"c:\@temp\" + fileName + ".csv";
            string bigString = "";
            string txt = "";

            bigString += "\"Date\",\"Time\",\"Open\",\"High\",\"Low\",\"Close\",\"Up\",\"Down\",\"Volume\"" + Environment.NewLine;

            for (int i = 0; i <= Len; i++)
            {
                for (int j = 0; j <= Wid; j++)
                {
                    txt = roArray[i].ItemArray[j].ToString().Trim();
                    bigString += txt + ",";
                }

                bigString = bigString.Substring(0, bigString.Length - 1);
                bigString += Environment.NewLine;
            }

            File.WriteAllText(csvPath, bigString, Encoding.UTF8);
        }
    }
} 
