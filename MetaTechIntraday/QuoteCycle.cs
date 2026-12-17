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
    class QuoteCycle
    {
        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        public readonly ExpiringCollection<TickBarResponse> _expiringCollection;
        private readonly IServiceProvider serviceProvider;

        MetaTechIntraday.Services.AlertEmail ae = new MetaTechIntraday.Services.AlertEmail();
        MetaTechIntraday.Services.AppLog ap = new MetaTechIntraday.Services.AppLog();
        public DataTable CSV;
        #endregion

        public QuoteCycle(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _expiringCollection = new ExpiringCollection<TickBarResponse>(TimeSpan.FromMinutes(1));
            this.serviceProvider = serviceProvider;
        }

        public async void StartLoops() 
        {
            IReadOnlyCollection<QuoteResponse> quotes;
            string savedToken = await GetAuthToken();

            /* UX */
            IntradayTradingFORM.mafo.lbl_Status.Text = $@"Preparing tables and arrays...";
            IntradayTradingFORM.mafo.lbl_Status.Refresh();
            IntradayTradingFORM.mafo.Refresh();

            /* local constants or variables */
            DateTime arbitraryDate = new DateTime();
            arbitraryDate = DateTime.Now.AddDays(180);
            DateTime loopTimeStamp = DateTime.Now;
            string symbol = "MESM21";
            string[] symbols = new string[] { symbol };
            int eId = 0;
            int failDiff;
            bool firstBar = false;
            double Ope, Hi, Lo, Clos, lastVal, Volume;
            int failTally = 0;
            double[] stream_Ope = new double[20000];
            double[] stream_Hi = new double[20000];
            double[] stream_Lo = new double[20000];
            double[] stream_Clos = new double[20000];
            long streamIndex = 0;
            int newCycleSec = -1;
            int oldCycle10 = -1;
            int oldCycle2 = -1;
            Ope = Hi = Lo = Clos = lastVal = Volume = 0;

            /* Get SQL ready */
            SqlDataAdapter da;
            SqlConnection conn = new SqlConnection(Properties.Settings.Default.TradingConnectionString);
            conn.Open();

            /* Sim trade preparation */
            var intradayOptimization = new IntradayOptimization(serviceProvider);
            string HistSymbol = "@ES";
            string HistBarInterval = "10 sec";
            intradayOptimization.HistDate1 = new DateTime(2021, 03, 30);
            intradayOptimization.GetHistFromSQL(HistSymbol, HistBarInterval);
            intradayOptimization.GetMargins();
            intradayOptimization.HistSubset("midday", intradayOptimization.HistDate1, intradayOptimization.HistDate1, ref intradayOptimization._hstOHLC);
            intradayOptimization.CreateTables();
            intradayOptimization.CreateHISTarrays(intradayOptimization._hstOHLC);
            // // //
            intradayOptimization.Percentile = .08;
            intradayOptimization.buyThreshold = 0.4;
            intradayOptimization.selThreshold = -0.4;
            //intradayOptimization.Percentile = .28;
            //intradayOptimization.buyThreshold = 0.1;
            //intradayOptimization.selThreshold = -0.1;
            // // //
            intradayOptimization.SliceSize = 5;
            intradayOptimization.n_rexCount = intradayOptimization.SliceSize + 1;
            Array.Resize(ref intradayOptimization.n_Ope, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Hi, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Lo, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Clos, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Boundary, intradayOptimization.n_rexCount);
            Array.Resize(ref intradayOptimization.n_Time, intradayOptimization.n_rexCount);

            if (IntradayTradingFORM.mafo.Run)
            {
                MakeCsvTable();
            }

            while (IntradayTradingFORM.mafo.Run)
            {
                IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {DateTime.Now.ToString()}";
                IntradayTradingFORM.mafo.lbl_Status.Refresh();
                IntradayTradingFORM.mafo.Refresh();
                System.Threading.Thread.Sleep(1);
                Application.DoEvents();
                newCycleSec = DateTime.Now.Second;

                /* cycle every 2 seconds; TradeStation quota is 250 quotes in five minutes */
                if (newCycleSec != oldCycle2 && newCycleSec % 2 == 0)
                {
                    Debug.Print($@"cycle 2   {DateTime.Now.ToLongTimeString()}");
                    oldCycle2 = newCycleSec;
                    try
                    {
                        quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, savedToken);
                        double price = quotes.ToArray()[0].Last;

                        if (!firstBar)
                        {
                            Ope = price;
                            Hi = price;
                            Lo = price;
                            firstBar = true;
                        }
                        if (price > Hi) { Hi = price; }
                        if (price < Lo) { Lo = price; }
                        Clos = price;
                    }
                    catch
                    {
                        failTally += 1;
                        failDiff = eId - failTally;
                        string Msg = $@"Quote fail tally = {failTally}; Last fail at {DateTime.Now.ToString("hh\\:mm\\:ss")}";
                        IntradayTradingFORM.mafo.lbl_error.Text = Msg;
                        IntradayTradingFORM.mafo.lbl_error.Refresh();
                        IntradayTradingFORM.mafo.Refresh();
                    }

                } /* end of 2 sec cycle */


                /* cycle every 10 seconds */
                if (newCycleSec != oldCycle10 && newCycleSec % 10 == 0)
                {
                    Debug.Print($@"cycle 1   {DateTime.Now.ToLongTimeString()}");
                    oldCycle10 = newCycleSec;
                    loopTimeStamp = DateTime.Now;
                    firstBar = false;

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

                        long nZero = streamIndex - intradayOptimization.SliceSize;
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

                    IntradayTradingFORM.mafo.lbl_Status.Text = $@"({eId})  {loopTimeStamp.ToString()}  10-sec interval";
                    IntradayTradingFORM.mafo.lbl_Status.Refresh();
                    IntradayTradingFORM.mafo.Refresh();
                    System.Threading.Thread.Sleep(500);
                    Application.DoEvents();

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
('{Environment.MachineName}', '{DateTime.Now.Date.ToString("MM/dd/yyyy")}', '{symbol}', '{arbitraryDate.Date.ToString("MM/dd/yyyy")}',
'{loopTimeStamp.TimeOfDay.ToString("hh\\:mm\\:ss")}', {Ope}, {Hi}, {Lo}, {Clos}, {0}, {0}, {Volume});
";
                    SqlCommand cmdUpdate = new SqlCommand(SQLinsertQuery, conn);
                    da = new SqlDataAdapter(cmdUpdate);
                    da.UpdateCommand = cmdUpdate;
                    da.UpdateCommand.ExecuteNonQuery();

                    savedToken = await GetAuthToken();
                    Ope = Hi = Lo = Clos = lastVal = Volume = 0;
                } /* end of 10 sec cycle */

            }/* end of Milisecond Loop */

        } /* end of StartLoops */

        public async Task<string> GetAuthToken()
        {
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string Authority = tokenData.Authority;
            return tokenData.AuthToken;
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

    }
}
