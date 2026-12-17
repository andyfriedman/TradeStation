using MetaTechIntraday.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using System.Data.SqlClient;

namespace MetaTechIntraday
{
    public partial class IntradayOptimizationFORM : Form
    {
        # region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        public static IntradayOptimizationFORM mafo;
        private readonly ITradeStationService _tradeStationService;
        private readonly IServiceProvider _serviceProvider;
        private readonly IntradayOptimization intradayOptimization;
        private readonly NewIntradayOpt newIntradayOpt;

        IntradayAct ia = new IntradayAct();
        bool Run = false;
        bool confirmedYes = false;
        # endregion Declarations

        public IntradayOptimizationFORM(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _tradeStationService = new TradeStationService(serviceProvider);
            _serviceProvider = serviceProvider;

            InitializeComponent();
            DgvTrSettings2_GridSetup();
            mafo = this;
            WarningLabel.Text = "";
            CumulativeLabel.Text = "";
            intradayOptimization = new IntradayOptimization(serviceProvider);
            newIntradayOpt = new NewIntradayOpt(serviceProvider);
        }

        private async Task<string> GetAuthToken()
        {
            ITokenData tokenData =  await _tokenService.GetAuthTokenAsync();
            string Authority = tokenData.Authority;

            switch (Authority) 
            {
                case "sim-api.tradestation.com":
                    WarningLabel.Text = "Using SIM system";
                    WarningLabel.Refresh();
                    this.Refresh();
                    break;

                case "api.tradestation.com":
                    WarningLabel.Text = "** Using LIVE system **";
                    WarningLabel.ForeColor = Color.Red;
                    WarningLabel.Refresh();
                    this.Refresh();

                    if ( !confirmedYes )
                    {
                        DialogResult dialogResult = MessageBox.Show("Continue in LIVE TradeStation", "Confirm LIVE", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (dialogResult == DialogResult.Yes)
                        {
                            confirmedYes = true;
                        }
                        else if (dialogResult == DialogResult.No)
                        {
                            Application.ExitThread();
                            this.Close();
                        }
                    }

                    break;
            }

            return tokenData.AuthToken;
        }
        
        private void BtnSimTrade_Click(object sender, EventArgs e)
        {
            /* Get parameters from SQL table; convert table to row array */
            DataTable dt = new DataTable();
            string HistSymbol = "@ES";
            string SQL = $@"
select * from IntraDayParams where Symbol = '{HistSymbol}'
";
            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(SQL, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(dt);
            }

            DataRow[] dataRowArray = dt.Select("");

            //IntradayOptimization i = new IntradayOptimization(_serviceProvider);
            intradayOptimization.SimStart(dataRowArray);
        }

        private void BtnNewSimTrade_Click(object sender, EventArgs e)
        {
            /* Get parameters from SQL table; convert table to row array */
            DataTable dt = new DataTable();
            string HistSymbol = "@ES";
            string SQL = $@"
select * from IntraDayParams where Symbol = '{HistSymbol}'
";
            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(SQL, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(dt);
            }

            DataRow[] dataRowArray = dt.Select("");

            newIntradayOpt.SimStart(dataRowArray);
        }


        private async void btn_BuySellTest_Click(object sender, EventArgs e)
        {
            string[] symbols = new string[] { "MESM21" };
            string symbol = symbols[0];
            IReadOnlyCollection<QuoteResponse> quotes;
            DataTable BuySellTest = new DataTable(); 
            TimeSpan timeInterval;
            TimeSpan elapsed;
            TimeSpan lastTime = TimeSpan.Zero;
            Stopwatch stopWatch = new Stopwatch();
            stopWatch.Start();
            bool DidRun = false;
            bool weGotPosition = false;
            bool exitNow = false;
            double Cume = 0;
            string savedToken = await GetAuthToken();

            /*  Togle on/off  */
            if (!Run) Run = true;
            else if (Run) Run = false;

            if (Run)
            {
                BuySellTest = new DataTable();
                quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, savedToken);

                BuySellTest.Columns.Add("DateTime", typeof(DateTime));
                BuySellTest.Columns.Add("PriceQuote", typeof(double));
                BuySellTest.Columns.Add("orderID", typeof(double));
                BuySellTest.Columns.Add("orderStatus", typeof(string));
                BuySellTest.Columns.Add("message", typeof(string));


                BuySellTest.Columns.Add("AccountId", typeof(string));
                BuySellTest.Columns.Add("AssetType", typeof(string));
                BuySellTest.Columns.Add("CommissionFee", typeof(double));
                BuySellTest.Columns.Add("Duration", typeof(string));
                BuySellTest.Columns.Add("ExecuteQuantity", typeof(long));
                BuySellTest.Columns.Add("FilledCanceled", typeof(DateTime));
                BuySellTest.Columns.Add("FilledPrice", typeof(double));
                BuySellTest.Columns.Add("LimitPrice", typeof(double));
                BuySellTest.Columns.Add("OrderId", typeof(long));
                BuySellTest.Columns.Add("Quantity", typeof(long));
                BuySellTest.Columns.Add("RejectReason", typeof(string));
                BuySellTest.Columns.Add("StatusDescription", typeof(string));
                BuySellTest.Columns.Add("StopPrice", typeof(double));
                BuySellTest.Columns.Add("Symbol", typeof(string));
                BuySellTest.Columns.Add("TimeStamp", typeof(DateTime));
                BuySellTest.Columns.Add("Type", typeof(string));


                dgvAny.DataSource = BuySellTest;
                
                dgvAny.Columns["DateTime"].DefaultCellStyle.Format = "MM/dd/yyyy HH:mm:ss.fff";
                dgvAny.Columns["DateTime"].Width = 280;
                dgvAny.Columns["PriceQuote"].DefaultCellStyle.Format = "N2";
                dgvAny.Columns["PriceQuote"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvAny.Columns["PriceQuote"].Width = 150;
                dgvAny.Columns["orderID"].Width = 150;
                dgvAny.Columns["orderStatus"].Width = 100;
                dgvAny.Columns["message"].Width = 250;
            }

            while (Run)
            {
                string orderID, orderStatus, message;
                DidRun = true;
                elapsed = stopWatch.Elapsed;
                System.Threading.Thread.Sleep(01);
                Application.DoEvents();

                /* Fire at time interval */
                timeInterval = elapsed - lastTime;
                if (timeInterval.TotalSeconds >= 10 || lastTime == TimeSpan.Zero)
                {
                    lastTime = elapsed;
                    quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, savedToken);

                    if (!weGotPosition) 
                    {
                        var order = await _tradeStationService.BuyFutures(symbol);
                        orderID = order.ToArray()[0].OrderId;
                        orderStatus = order.ToArray()[0].OrderStatus.ToString();
                        message = order.ToArray()[0].Message.ToString();
                        weGotPosition = true;
                    }
                    else 
                    {
                        var order = await _tradeStationService.SellFutures(symbol);
                        orderID = order.ToArray()[0].OrderId;
                        orderStatus = order.ToArray()[0].OrderStatus.ToString();
                        message = order.ToArray()[0].Message.ToString();
                        weGotPosition = false;
                    }

                    DataRow dr = BuySellTest.NewRow();
                    dr["DateTime"] = DateTime.Now;
                    dr["PriceQuote"] = quotes.ToArray()[0].Last;
                    dr["orderID"] = orderID;
                    dr["orderStatus"] = orderStatus;
                    dr["message"] = message;

                    var orders = await _tradeStationService.GetAccountOrdersAsync(DateTimeOffset.Now);
                    foreach (AccountOrderResponse Fut in orders)
                    {
                        if (orderID == Fut.OrderId.ToString()) 
                        {
                            dr["AccountId"] = Fut.AccountId;
                            dr["AssetType"] = Fut.AssetType.ToString();
                            dr["CommissionFee"] = Fut.CommissionFee;
                            dr["Duration"] = Fut.Duration;
                            dr["ExecuteQuantity"] = Fut.ExecuteQuantity;
                            if (Fut.FilledCanceled is null) dr["FilledCanceled"] = DBNull.Value;
                            else dr["FilledCanceled"] = Fut.FilledCanceled;
                            dr["FilledPrice"] = Fut.FilledPrice;
                            dr["LimitPrice"] = Fut.LimitPrice;
                            dr["OrderId"] = Fut.OrderId;
                            dr["Quantity"] = Fut.Quantity;
                            dr["RejectReason"] = Fut.RejectReason;
                            dr["StatusDescription"] = Fut.StatusDescription;
                            dr["StopPrice"] = Fut.StopPrice;
                            dr["Symbol"] = Fut.Symbol;
                            dr["TimeStamp"] = Fut.TimeStamp;
                            dr["Type"] = Fut.Type.ToString();

                            /* end loop if any failure to fill order */
                            if (Fut.ExecuteQuantity == 0) { exitNow = true; }
                        }
                    }

                    BuySellTest.Rows.Add(dr);
                    if (dr["Type"].ToString() == "Buy")
                    {
                        Cume -= Convert.ToDouble(dr["FilledPrice"]);
                    }
                    else
                    {
                        Cume += Convert.ToDouble(dr["FilledPrice"]);
                        CumulativeLabel.Text = "Cume value = " + Cume.ToString("N2");
                    }

                    savedToken = await GetAuthToken();


                    if (this != null && !this.IsDisposed)
                    {
                        dgvAny.CurrentCell = dgvAny.Rows[dgvAny.Rows.Count - 1].Cells[1];
                        dgvAny.Refresh();
                    }
                }

                if (exitNow) { Run = false; }
            }

            if (DidRun) 
            {
                MetaTech.Common.ExcelExport exl = new MetaTech.Common.ExcelExport();
                exl.DataTable2Excel(BuySellTest, $@"c:\@temp\BuySellTest.xlsx");
            }

            
            
        }

        private void DgvTrSettings2_GridSetup()
        {
            string qry = $@"
SELECT *
FROM IntraDayParams
ORDER BY Id
";
            Table2Grid(qry, dgvTrSettings2, 130, Properties.Settings.Default.TradingConnectionString);
            dgvTrSettings2.Columns["BarInterval"].HeaderText = "Bar Interval";
            dgvTrSettings2.Columns["HistDate1"].HeaderText = "Hist Date 1";
            dgvTrSettings2.Columns["HistDateDays"].HeaderText = "Hist Date Days";
            dgvTrSettings2.Columns["NowDate1"].HeaderText = "Now Date 1";
            dgvTrSettings2.Columns["NowDateDays"].HeaderText = "Now Date Days";
            dgvTrSettings2.Columns["LookAhead"].HeaderText = "Look Ahead";
            dgvTrSettings2.Columns["Threshold"].HeaderText = "Threshold";
            dgvTrSettings2.Columns["BuyThreshold"].HeaderText = "Buy Threshold";
            dgvTrSettings2.Columns["SellThreshold"].HeaderText = "Sell Threshold";
            dgvTrSettings2.Columns["MaxPositions"].HeaderText = "Max Positions";

            Color outColor = Color.DarkGray;
            dgvTrSettings2.Columns["HistDate1"].HeaderCell.Style.BackColor = outColor; 
            dgvTrSettings2.Columns["HistDate1"].CellTemplate.Style.BackColor = outColor;
            dgvTrSettings2.Columns["HistDate1"].ReadOnly = true;
            dgvTrSettings2.Columns["HistDateDays"].HeaderCell.Style.BackColor = outColor;
            dgvTrSettings2.Columns["HistDateDays"].CellTemplate.Style.BackColor = outColor;
            dgvTrSettings2.Columns["HistDateDays"].ReadOnly = true;
            dgvTrSettings2.Columns["NowDateDays"].HeaderCell.Style.BackColor = outColor;
            dgvTrSettings2.Columns["NowDateDays"].CellTemplate.Style.BackColor = outColor;
            dgvTrSettings2.Columns["NowDateDays"].ReadOnly = true;

        }

        public void Table2Grid(string qry, DataGridView dgv, int KolWidth, string CnxString = "default")
        {
            if (CnxString == "default")
            {
                CnxString = Properties.Settings.Default.TradingConnectionString;
            }

            SqlDataAdapter da;
            SqlCommand cmd;
            DataTable dt = new DataTable();
            SqlConnection conn = new SqlConnection(CnxString);
            conn.Open();
            cmd = new SqlCommand(qry, conn);
            da = new SqlDataAdapter(cmd);
            da.SelectCommand = cmd;
            da.Fill(dt);
            conn.Close();
            da.Dispose();

            dgv.DataSource = dt;
            dgv.Refresh();
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersHeight = 120;

            foreach (DataGridViewColumn kol in dgv.Columns)
            {
                kol.Width = KolWidth;
                kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
            }

            return;
        }

        private void dgvTrSettings2_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                var dataRow = dgvTrSettings2.Rows[e.RowIndex];
                var Id = Convert.ToInt32(dataRow.Cells["Id"].Value);
                var tKey = dataRow.Cells["tKey"].Value.ToString();
                var Symbol = dataRow.Cells["Symbol"].Value.ToString();
                var BarInterval = dataRow.Cells["BarInterval"].Value.ToString();
                var HistDate1 = Convert.ToDateTime(dataRow.Cells["HistDate1"].Value);
                var HistDateDays = Convert.ToInt32(dataRow.Cells["HistDateDays"].Value);
                var NowDate1 = Convert.ToDateTime(dataRow.Cells["NowDate1"].Value);
                var NowDateDays = Convert.ToInt32(dataRow.Cells["NowDateDays"].Value);
                var Slice = Convert.ToInt32(dataRow.Cells["Slice"].Value);
                var LookAhead = Convert.ToInt32(dataRow.Cells["LookAhead"].Value);
                var Pcentile = Convert.ToDouble(dataRow.Cells["Pcentile"].Value);
                var Threshold = Convert.ToDouble(dataRow.Cells["Threshold"].Value);
                var BuyThreshold = Convert.ToDouble(dataRow.Cells["BuyThreshold"].Value);
                var SellThreshold = Convert.ToDouble(dataRow.Cells["SellThreshold"].Value);
                var MaxPositions = Convert.ToInt32(dataRow.Cells["MaxPositions"].Value);
                var ExitFactor = Convert.ToDouble(dataRow.Cells["ExitFactor"].Value);
                var BailFactor = Convert.ToDouble(dataRow.Cells["BailFactor"].Value);


                string qryUpdate = $@"
update IntraDayParams set 
tkey = '{tKey}',
Symbol = '{Symbol}',
BarInterval = '{BarInterval}',
HistDate1 = '{HistDate1}',
HistDateDays = {HistDateDays},
NowDate1 = '{NowDate1}',
NowDateDays = {NowDateDays},
Slice = {Slice},
LookAhead = {LookAhead},
Pcentile = {Pcentile},
Threshold = {Threshold},
BuyThreshold = {BuyThreshold},
SellThreshold = {SellThreshold},
MaxPositions = {MaxPositions},
ExitFactor = {ExitFactor},
BailFactor = {BailFactor}
where Id = {Id}";

                intradayOptimization.MyUpdate(qryUpdate, Properties.Settings.Default.TradingConnectionString);
            }

        }

        private void ATRandSlopeUpdateToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Services.ATRandSlope aT = new Services.ATRandSlope();
            aT.Go();
        }

        #region Devel
        private void Btn_Short_Click(object sender, EventArgs e) { }

        private void Btn_Cover_Click(object sender, EventArgs e) { }

        private async void Btn_GetQuote_Click(object sender, EventArgs e)
        {
            string[] symbols = new string[] { "MESM21" };
            IReadOnlyCollection<QuoteResponse> quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, await GetAuthToken()); 

            DataTable Quotes = new DataTable();
            Quotes.Columns.Add("DateTime", typeof(DateTime));
            Quotes.Columns.Add("Price", typeof(double));
            dgvAny.DataSource = Quotes;
            dgvAny.Columns["DateTime"].DefaultCellStyle.Format = "MM/dd/yyyy HH:mm:ss.fff";
            dgvAny.Columns["Price"].DefaultCellStyle.Format = "N2";
            dgvAny.Columns["Price"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvAny.Columns["DateTime"].Width = 280;
            dgvAny.Columns["Price"].Width = 150;

            Stopwatch stopWatch = new Stopwatch();
            TimeSpan timeInterval;
            TimeSpan elapsed;
            TimeSpan lastTime = TimeSpan.Zero;
            bool Go = true;
            stopWatch.Start();
            while (Go)
            {
                elapsed = stopWatch.Elapsed;
                System.Threading.Thread.Sleep(01);
                Application.DoEvents();

                /* Fire at time interval */
                timeInterval = elapsed - lastTime;
                if (timeInterval.TotalSeconds >= 01 || lastTime == TimeSpan.Zero)
                {
                    lastTime = elapsed;
                    quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, await GetAuthToken());
                    DataRow dr = Quotes.NewRow();
                    dr["DateTime"] = DateTime.Now;
                    dr["Price"] = quotes.ToArray()[0].Last;
                    Quotes.Rows.Add(dr);
                    if ( this != null && !this.IsDisposed)
                    {
                        dgvAny.CurrentCell = dgvAny.Rows[dgvAny.Rows.Count - 1].Cells[1];
                        dgvAny.Refresh();
                    }
                }
            }
        }

        private async void Btn_Buy_Click(object sender, EventArgs e)
        {
            const string symbol = "MESM21";
            //var order = await _tradeStationService.BuyFutures(symbol);
            var order = await _tradeStationService.FuturesGTCmarketOrder(symbol, 1, TradeActionType.BUY);

            string orderID = order.ToArray()[0].OrderId;
            string orderStatus = order.ToArray()[0].OrderStatus.ToString();
            string message = order.ToArray()[0].Message.ToString();
        }

        private async void Btn_GetPositions_Click(object sender, EventArgs e)
        {
            var positions = await _tradeStationService.GetAllPositions();

            /* iterate thru positions */
            foreach (AccountPositionResponse item in positions)
            {
                string AssetType = item.AssetType.ToString();
                string Description = item.Description;
                string DisplayName = item.DisplayName;
                string LongShort = item.LongShort.ToString();
                double Quantity = item.Quantity;
                double TotalCost = item.TotalCost;
            }
        }

        private void Btn_Sell_Click(object sender, EventArgs e)
        {

            //ia.Sell();
        }

        private async void Btn_ConfirmOrder_Click(object sender, EventArgs e)
        {
            const string symbol = "MESM21";
            var order = await _tradeStationService.ConfirmFuturesOrder(symbol);
        }
        
        private async void Btn_GetOrders_Click(object sender, EventArgs e)
        {
            var startDate = DateTimeOffset.Now;
            var orders = await _tradeStationService.GetAccountOrdersAsync(startDate);
        }

        public void BtnOptimize_Click(object sender, EventArgs e)
        {
            IntradayOptimization i = new IntradayOptimization(_serviceProvider);
            i.TopJob();
        }

        private void btn_SeqStrat_Click(object sender, EventArgs e)
        {
            SeqStrat s = new SeqStrat(_serviceProvider);
            s.Try();
        }

        private void Btn_BarChart_Click(object sender, EventArgs e)
        {
            ImportParameters2 _importParams = new ImportParameters2
            {
                Symbol = "@ES",
                Interval = 10,
                TimeUnit = TradeStation.WebApi.Common.Enums.TimeUnit.Daily,
                DaysBack = 1
            };

            var x = StreamBarChartDataAsync(_importParams);
        }
           

        public async Task<IEnumerable<BarChartResponse>> StreamBarChartDataAsync(ImportParameters2 importParams)
        {
            var barCharts = new List<BarChartResponse>();
            var barChartStreamResult = _tradeStationApiClient.StreamBarChartsFromDaysBackAsync(
                importParams.Symbol, DateTimeOffset.Now, importParams.DaysBack, importParams.TimeUnit, importParams.Interval, await GetAuthToken());

            // this code needs following inserted at line 4 of C:\Data\C#\TradeStation\MetaTechIntraday\MetaTechIntraday.csproj
            // <PropertyGroup>
            //   <LangVersion>8.0</LangVersion>
            // </PropertyGroup>

            //await foreach (var barChart in barChartStreamResult)
            //{
            //    barCharts.Add(barChart);
            //}

            //foreach (var barChart in barChartStreamResult)
            //{
            //    barCharts.Add(barChart);
            //}

            return barCharts;

        }

        #endregion Devel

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
    }
}
