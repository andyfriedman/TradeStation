using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MetaTechIntraday.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using System.Data.SqlClient;
using System.Diagnostics;

namespace MetaTechIntraday
{
    public partial class IntradayTradingFORM : Form
    {
        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        private readonly ITradeStationService _tradeStationService;
        IServiceProvider _serviceProvider;
        public static IntradayTradingFORM mafo;

        private Task _streamTickBarsTask;
        public readonly ExpiringCollection<TickBarResponse> _expiringCollection;           
        private bool _stopStreaming;
        public bool Run = false;
        public int timeMod = 0;

        DataTable _Stream;
        # endregion Declarations

        public IntradayTradingFORM(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _tradeStationService = new TradeStationService(serviceProvider);
            _serviceProvider = serviceProvider;

            _expiringCollection = new ExpiringCollection<TickBarResponse>(TimeSpan.FromMinutes(1));
            InitializeComponent();
            MakeStreamTable();
            mafo = this;
            radioButtonNo.Checked = true;
            txtBxTKEYvalue.Text = "Live";
            UpDownTimeMod.SelectedIndex = 4;
        }

        public async Task<string> GetAuthToken()
        {
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            return tokenData.AuthToken;
        }

        private void TenSecLoop() 
        {
            /*  Togle on/off  */
            if (!Run) Run = true;
            else if (Run) Run = false;

            if (Run)
            {
                //IntradayTrading i = new IntradayTrading(_serviceProvider);
                //i.TimedLoop();
            }
        }

        public void StartStreamingTickBars(string symbol, int intervalQuantity, int barsBack)
        {
            _stopStreaming = false;
            _streamTickBarsTask = Task.Run(() => StreamTickBars(symbol, intervalQuantity, barsBack));
        }

        public void MakeStreamTable()
        {
            _Stream = new DataTable();
            _Stream.Columns.Add("Id", typeof(long));
            _Stream.Columns.Add("TimeStamp", typeof(DateTime));
            _Stream.Columns.Add("Symbol", typeof(string));
            _Stream.Columns.Add("Close", typeof(double));
            _Stream.Columns.Add("TotalVolume", typeof(double));
            _Stream.Columns.Add("StatusCode", typeof(int));
            _Stream.Columns.Add("Status_RealTimeData", typeof(bool));
            _Stream.Columns.Add("Status_New", typeof(bool));
            _Stream.Columns.Add("Status_HistoricalData", typeof(bool));
            _Stream.Columns.Add("Status_StandardClose", typeof(bool));
        }

        public async Task StreamTickBars(string symbol, int intervalQuantity, int barsBack)
        {
            string authToken = await GetAuthToken();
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

        private void StopStreamingTickBars()
        {
            _stopStreaming = true;
            _streamTickBarsTask?.Wait();
        }

        private void IntradayTradingFORM_FormClosing(object sender, FormClosingEventArgs e)
        {
            Run = false;
            _stopStreaming = true;
            _expiringCollection.Dispose();
        }

        private void IntradayTradingFORM_FormClosed(object sender, System.Windows.Forms.FormClosedEventArgs e)
        {
            Run = false;
            _stopStreaming = true;
            _expiringCollection.Dispose();
        }

        #region FormButtons
        private void Button_StartStreamTickBars_Click(object sender, EventArgs e)
        {
            // start streaming in a separate thread to keep app from hanging.
            // but first stop any currently running thread to prevent multiple threads.
            StopStreamingTickBars();
            StartStreamingTickBars("ESM21", 10, 5);
        }

        private void Button_StopStreaming_Click(object sender, EventArgs e)
        {
            _stopStreaming = true;
        }

        private void Button_GetTickBars_Click(object sender, EventArgs e)
        {
            long Id = 0;
            double Ope, Hi, Lo, Clos, lastVal;
            Ope = Hi = Lo = Clos = lastVal = 0;
            bool RealTimeData, Newe, HistoricalData, StandardClose;
            bool GotFirstBar = false;

            // calling RemoveAll() will grab everything that hasn't expired and then purge the queue.
            // there's another function called GetAll() which is the read-only version - it will get all the items without purging them.
            var items = _expiringCollection.RemoveAll().ToList();

            items.Sort((x, y) => DateTime.Compare(x.TimeStamp ??= DateTime.MinValue, y.TimeStamp ??= DateTime.MinValue));
            _Stream.Clear();
            foreach (TickBarResponse tbr in items)
            {
                RealTimeData = Convert.ToBoolean(tbr.Status.RealTimeData);
                Newe = Convert.ToBoolean(tbr.Status.New);
                HistoricalData = Convert.ToBoolean(tbr.Status.HistoricalData);
                StandardClose = Convert.ToBoolean(tbr.Status.StandardClose);

                DataRow dr = _Stream.NewRow();
                Id += 1;
                dr["Id"] = Id;
                dr["TimeStamp"] = tbr.TimeStamp;
                dr["Symbol"] = tbr.Symbol;
                dr["Close"] = tbr.Close;
                dr["TotalVolume"] = tbr.TotalVolume;
                dr["StatusCode"] = Convert.ToInt32(tbr.StatusCode);
                dr["Status_RealTimeData"] = RealTimeData;
                dr["Status_New"] = Newe;
                dr["Status_HistoricalData"] = HistoricalData;
                dr["Status_StandardClose"] = StandardClose;
                _Stream.Rows.Add(dr);

                if (RealTimeData && Newe)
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
                }
            }
            Clos = lastVal;

            MessageBox.Show($"Retrieved {items.Count()} new tick bars");
        }

        private void Button_TenSecLoop_Click(object sender, EventArgs e)
        {
            TenSecLoop();
        }

        private void Btn_ItdTrd_Click(object sender, EventArgs e)
        {
            /*  Togle on/off  */
            if (!Run) Run = true;
            else if (Run) Run = false;

            if (Run)
            {
                ItdTrd i = new ItdTrd(_serviceProvider);
                i.StreamData(txtBxTKEYvalue.Text, timeMod);
            }
        }

        private void Btn_New_ItdTrd_Click(object sender, EventArgs e)
        {
            /*  Togle on/off  */
            if (!Run) Run = true;
            else if (Run) Run = false;

            if (Run)
            {
                ItdTrd i = new ItdTrd(_serviceProvider);
                i.NewStreamData(txtBxTKEYvalue.Text, timeMod);
            }
        }


        private void Button_TimedStart_Click(object sender, EventArgs e)
        {
            bool Waiting = true;
            while (Waiting) 
            {
                lbl_Status.Text = $@"Time now: {DateTime.Now.ToString()},  Sched start: 6:30 AM ";
                lbl_Status.Refresh();
                this.Refresh();
                System.Threading.Thread.Sleep(1000);
                Application.DoEvents();

                if (DateTime.Now.Hour == 6 && DateTime.Now.Minute == 30 ) 
                {
                    Waiting = false;
                    Run = true;
                    ItdTrd i = new ItdTrd(_serviceProvider);
                    i.StreamData(txtBxTKEYvalue.Text, timeMod);
                    return;
                }
            }
        }

        private void btn_QCloop_Click(object sender, EventArgs e)
        {

            /*  Togle on/off  */
            if (!Run) Run = true;
            else if (Run) Run = false;

            if (Run)
            {
                QuoteCycle QC = new QuoteCycle(_serviceProvider);
                QC.StartLoops();
            }
        }
        #endregion FormButtons

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            /* F1 key for help */
            if (keyData == Keys.F1)
            {
                MessageBox.Show("F1 button was pressed", "Keyboard feedback...", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            /* close form on escape key */
            try
            {
                if (msg.WParam.ToInt32() == (int)Keys.Escape) this.Close();
                /*    else return base.ProcessCmdKey(ref msg, keyData); is this line needed???? */
            }
            catch (Exception Ex)
            {
                MessageBox.Show("Key Overrided Events Error:" + Ex.Message);
            }

            /* Call the base class for normal key processing */
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void UpDownTimeMod_SelectedItemChanged(object sender, EventArgs e)
        {
            timeMod = Convert.ToInt32(UpDownTimeMod.Text);
        }

        private async void TestButton_Click(object sender, EventArgs e)
        {
            this.TestButton.Text = $@"  --  ";
            var accountBalance = await _tradeStationService.GetAccountBalance();
            double realTimeBuyingPower = accountBalance.RealTimeBuyingPower;
            //MessageBox.Show($@"RealTimeBuyingPower = {realTimeBuyingPower:N2}");
            this.TestButton.Text = $@"${realTimeBuyingPower:N2}";
        }

    }
}
