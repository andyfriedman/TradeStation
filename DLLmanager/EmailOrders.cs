using System;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;
using System.IO;
using Optimization.Services;
using System.Net.Mail;
using System.Collections;
using System.Collections.Generic;

namespace Optimization
{
    public partial class EmailOrders : Form
    {
        List<String> ExcludedSymbols = new List<String>();

        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IServiceProvider _serviceProvider;
        private const int _daysBack = 1;
        private int _OrderCount;
        private double _MaintMarginReq = 0;
        private double _ExtraMarginReq = 11000; /* email from Laura 03/25/21  25k-14=11  */
        private double _AccountCap = 25000;  /* amount set by deal with Stiker */
        private string _EmailBody = "";
        private string _Trades;
        private string _Recipients, _Sender, _CC, _BCC, _Subject, _crlf, _EmailTemplate, _EmailFooter, _WebPage;
        private string _scheduledTimeTxt = "10:46:00";  /* in Pacific Time */
        private DataTable _TSorders, _Orders2send;
        private OrderService _orderService;
        private RjObrienService rjObrienService = new RjObrienService();
        #endregion


        public EmailOrders(IServiceProvider serviceProvider)
        {
            InitializeComponent();
            txtBxScheduledTime.Text = _scheduledTimeTxt;

            _orderService = new OrderService(serviceProvider);
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, tokenStore, new LoggerFactory());
            this._serviceProvider = serviceProvider;

            StringSettings();
            _EmailBody = "<PRE>" + _EmailTemplate;
            _EmailBody = _EmailBody.Replace("<Day>", DateTime.Now.ToString("dddd"));
            _EmailBody = _EmailBody.Replace("<Date>", DateTime.Now.ToString("MM/dd/yyyy"));
            _EmailBody = _EmailBody.Replace("<Time>", DateTime.Now.ToString("hh:mm tt"));
            _EmailBody += _crlf + _crlf;
            txtBoxMailBody.Text = _EmailBody;
        }

        private void StringSettings()
        {
            _crlf = "\r\n";
            _EmailTemplate =
$@"To: Striker Securities, Inc.   
From: MetaTech Trading Co. (REDACTED, cell: REDACTED) 
Date: <Day>  <Date>  Time: <Time> Pacific
Subject: Orders from MetaTech";
            _Recipients = $@"REDACTED < REDACTED@example.com >";
            //_Recipients = $@"test1 <REDACTED@example.com>, test2 <REDACTED@example.com>"; /* testing & debug */
            _Sender = $@"MetaTech Trading <REDACTED@example.com>";
            _CC = $@"REDACTED < REDACTED@example.com >";
            //_CC = $@"test3 <REDACTED@example.com>, test4 <REDACTED@example.com>"; /* testing & debug */
            _BCC = $@"REDACTED@example.com";
            _Subject = $@"Orders From MetaTech";
            _EmailFooter = $@"
If an order from the above list increases an existing position, 
then the old limit and stop orders must be canceled and rebooked 
for the cumulative position at the limit and stop values noted above.
";
            /* trades.html for testing & debug; orders.html for live */
            //_WebPage = "trades.html";
            _WebPage = "orders.html";
        }

        private async Task GetOrders()
        {
            DateTime toDay = DateTime.Today;
            // // // //
            ExcludedSymbols.Add("MESH21");
            ExcludedSymbols.Add("MESM21");
            // // // //

            // // // //
            // toDay = Convert.ToDateTime("03/20/2021 12:00:00 AM");   /* backdate for debug & test */
            // MessageBox.Show("Caution: Using back-dated orders.");
            // // // //


            try
            {
                DataTable SymbolTranslation = DataHelpers.FetchTable("SymbolTranslation");
                long ID = 0;

                DateTime fromDate = DateTime.UtcNow.Date.SubtractBusinessDays(_daysBack);

                var recentOrders = await _orderService.GetFutures(fromDate);

                /* Iterate thru all orders that came back from TradeStation */
                foreach (AccountOrderResponse Ord in recentOrders)
                {
                    ID += 1;
                    DataRow FTrow = _TSorders.NewRow();
                    FTrow["Id"] = ID;
                    FTrow["TimeStamp"] = Ord.TimeStamp;
                    FTrow["Symbol"] = Ord.Symbol;
                    FTrow["Type"] = Ord.Type.ToString();
                    FTrow["Quantity"] = Ord.Quantity;
                    FTrow["ExecuteQuantity"] = Ord.ExecuteQuantity;
                    FTrow["LimitPrice"] = Ord.LimitPrice;
                    FTrow["StopPrice"] = Ord.StopPrice;
                    FTrow["FilledPrice"] = Ord.FilledPrice;
                    FTrow["StatusDescription"] = Ord.StatusDescription;
                    if (Ord.FilledCanceled is null) FTrow["FilledCanceled"] = DBNull.Value;
                    else FTrow["FilledCanceled"] = Ord.FilledCanceled;
                    FTrow["Duration"] = Ord.Duration;
                    FTrow["AccountId"] = Ord.AccountId;
                    FTrow["AssetType"] = Ord.AssetType.ToString();
                    FTrow["CommissionFee"] = Ord.CommissionFee;
                    FTrow["OrderId"] = Ord.OrderId;
                    FTrow["RejectReason"] = Ord.RejectReason;

                    string SymbolRoot = (Ord.Symbol.ToString().Substring(0, (Ord.Symbol.ToString().Trim().Length - 3)));
                    FTrow["SymbolRoot"] = SymbolRoot;

                    /* Iterate thru translation table to get Striker values */
                    foreach (DataRow dr in SymbolTranslation.Rows)
                    {
                        if (dr["TradeStation"].ToString().Trim() == SymbolRoot)
                        {
                            FTrow["StrikerSymbol"] = dr["Striker"].ToString();
                            FTrow["StrikerDescrip"] = dr["GainFutDescrip"].ToString();
                            FTrow["StrikerQuantity"] = (int)dr["OrderSize"];

                            FTrow["StrikerMargin"] = 0;  /* FUTURE FEATURE: add Striker Margin to SymbolTranslation, set value here */
                            FTrow["StrikerExtMargin"] = 0;   /* FUTURE FEATURE: add Striker Margin to SymbolTranslation, set value here */
                        }
                    }

                    /* Take only Today timestamp and GTC orders from the system */
                    if ((Convert.ToDateTime(Ord.TimeStamp) >= toDay) & (Ord.Duration.ToString().Substring(0, 3) == "GTC"))
                    {
                        if (ExcludedSymbols.Contains(Ord.Symbol.Trim()))
                        { /* do nothing */ }
                        else 
                        { _TSorders.Rows.Add(FTrow); }
                    }
                }

                string selectFilter = "";
                DataRow[] FilteredRowArray = _TSorders.Select(selectFilter);
                DataTable FilteredTable = FilteredRowArray.CopyToDataTable();
                FilteredTable.DefaultView.Sort = "StrikerSymbol asc, FilledPrice desc, StopPrice asc";
                DataView dataView = FilteredTable.DefaultView;
                _Orders2send = dataView.ToTable();

                this.dgvFutures.DataSource = _Orders2send;
                this.WinFormOrderGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "ERROR");
                throw;
            }

            WinFormMarginGrid();
        }

        private DataTable MarginTable(bool firstTime = false)
        {
            DataTable Margin = new DataTable();
            DataTable FuturesValues = DataHelpers.FetchTable("FuturesValues");

            Margin.Columns.Add("Striker Symbol", typeof(string));
            Margin.Columns.Add("Striker Descrip", typeof(string));
            Margin.Columns.Add("Striker Quantity", typeof(int));
            Margin.Columns.Add("Ext Margin", typeof(double));

            /* Interate thru today's orders */
            _OrderCount = 0;
            double totalMargin = 0;
            foreach (DataRow drOrd in _Orders2send.Rows)
            {
                int ExecuteQuantity = Convert.ToInt32(drOrd["ExecuteQuantity"]);
                string StrikerDescrip = drOrd["StrikerDescrip"].ToString();
                string StrikerSymbol = drOrd["StrikerSymbol"].ToString();
                int StrikerQuantity = Convert.ToInt32(drOrd["StrikerQuantity"]);

                if (ExecuteQuantity > 0)
                {
                    double extMarginAmount = 0;
                    DataRow mRow = Margin.NewRow();
                    mRow["Striker Symbol"] = StrikerSymbol;
                    mRow["Striker Descrip"] = StrikerDescrip;
                    mRow["Striker Quantity"] = StrikerQuantity;
                    mRow["Ext Margin"] = 0;

                    /* Iterate thru FuturesVaues table to get margin amounts */
                    foreach (DataRow drFV in FuturesValues.Rows)
                    {
                        if (drOrd["SymbolRoot"].ToString().Trim() == drFV["SymbolRoot"].ToString().Trim())
                        {
                            extMarginAmount = (double)StrikerQuantity * Convert.ToDouble(drFV["Margin"]);
                            drOrd["StrikerMargin"] = Convert.ToDouble(drFV["Margin"]);

                            if (firstTime)
                            {
                                mRow["Ext Margin"] = extMarginAmount;
                                drOrd["StrikerExtMargin"] = extMarginAmount;
                            }
                            else
                            {
                                mRow["Ext Margin"] = drOrd["StrikerExtMargin"];
                            }
                        }
                    }

                    Margin.Rows.Add(mRow);
                    _OrderCount += 1;
                    totalMargin += extMarginAmount;
                }
            }
            DataRow mRow2 = Margin.NewRow();
            mRow2["Striker Symbol"] = "";
            mRow2["Striker Descrip"] = "TOTAL";
            mRow2["Ext Margin"] = totalMargin;
            Margin.Rows.Add(mRow2);
            return Margin;
        }

        private void OptimizeMargin() 
        {
            string StrikerSymbol;
            double availCash, StrikerQuantity, StrikerMargin, StrikerExtMargin;
            int ExecuteQuantity;

            /* Bail out if no orders */
            if (_OrderCount == 0) { return; }

            txtBoxMailBody.Text = "";
            txtBoxMailBody.Refresh();

            availCash = _AccountCap - _MaintMarginReq - _ExtraMarginReq;
            double usedCash = 0;

            // // // TO DO-----> sort _Orders2send lo to high on Opportunity
            bool keepGoing = true;
            int loopCount = 0;
            /* Looping until avail cash is used up */
            do
            {
                loopCount += 1;
                keepGoing = false;

                /* Iterate orders */
                foreach (DataRow drOrd in _Orders2send.Rows)
                {
                    StrikerSymbol = drOrd["StrikerSymbol"].ToString();
                    ExecuteQuantity = Convert.ToInt32(drOrd["ExecuteQuantity"]);
                    StrikerQuantity = Convert.ToInt32(drOrd["StrikerQuantity"]);
                    StrikerMargin = Convert.ToDouble(drOrd["StrikerMargin"]);
                    StrikerExtMargin = Convert.ToDouble(drOrd["StrikerExtMargin"]);

                    /* first pass, all set to 0 */
                    if (ExecuteQuantity > 0 & loopCount == 1) 
                    { 
                        drOrd["StrikerQuantity"] = 0;
                        keepGoing = true;
                        ConformOrderQuantity(StrikerSymbol, 0);
                    }

                    /* second pass; Symbols conditionally get one order */
                    if (ExecuteQuantity > 0 & loopCount == 2)
                    {
                        if (((availCash - usedCash) > StrikerMargin) & (usedCash <= availCash))
                        {
                            drOrd["StrikerQuantity"] = 1;
                            drOrd["StrikerExtMargin"] = 1 * StrikerMargin;
                            usedCash +=  StrikerMargin;
                            keepGoing = true;
                            ConformOrderQuantity(StrikerSymbol, 1);
                        }
                    }

                    /* third and later pass  */
                    if (ExecuteQuantity > 0 & loopCount > 2)
                    {
                        if (((availCash - usedCash) > StrikerMargin) & (usedCash <= availCash))
                        {
                            drOrd["StrikerQuantity"] = StrikerQuantity + 1;
                            drOrd["StrikerExtMargin"] = (double)(StrikerQuantity + 1) * StrikerMargin;
                            usedCash +=  StrikerMargin;
                            keepGoing = true;
                            ConformOrderQuantity(StrikerSymbol, Convert.ToInt16(drOrd["StrikerQuantity"]));
                        }
                    }
                }

            } while (keepGoing == true);

            dgvMargin.DataSource = MarginTable();
            Task mailTask = EmailBodyAssemble(false);
        }

        private void ConformOrderQuantity(string StrikerSymbol, int StrikerQuantity) 
        {
            foreach (DataRow drOrd in _Orders2send.Rows) 
            {
                if (StrikerSymbol == drOrd["StrikerSymbol"].ToString()) 
                {
                    drOrd["StrikerQuantity"] = StrikerQuantity;
                }
            }
        }

        private async Task EmailBodyAssemble(bool firstTime = false)
        {
            if (firstTime)
            {
                await GetOrders();
                StringSettings();
                WinFormFillTextBoxes();
            }

            _Trades = "";
            _EmailBody = "<PRE>" + _EmailTemplate;
            _EmailBody = _EmailBody.Replace("<Day>", DateTime.Now.ToString("dddd"));
            _EmailBody = _EmailBody.Replace("<Date>", DateTime.Now.ToString("MM/dd/yyyy"));
            _EmailBody = _EmailBody.Replace("<Time>", DateTime.Now.ToString("hh:mm tt"));
            _EmailBody += _crlf + _crlf;

            /* Iterate Orders table, make email text lines */
            foreach (DataRow dr in _Orders2send.Rows)
            {
                double LimitPrice = Convert.ToDouble(dr["LimitPrice"]);
                double StopPrice = Convert.ToDouble(dr["StopPrice"]);
                string StrikerDescrip = dr["StrikerDescrip"].ToString().Trim();
                string Symbol = dr["Symbol"].ToString().Trim();
                string SymbolRoot = dr["SymbolRoot"].ToString().Trim();
                string StrikerSymbol = dr["StrikerSymbol"].ToString().Trim();
                string ContractSpecs = Symbol.Replace(SymbolRoot, "");
                string StrikerContract = StrikerSymbol + ContractSpecs;

                /* Skip symbols not traded or zero quantity */
                if (StrikerDescrip == "[not traded]")
                { continue; }
                if ( Convert.ToInt16(dr["StrikerQuantity"]) == 0)
                { continue; }

                _EmailBody += StrikerDescrip + ": ";
                _EmailBody += dr["Type"].ToString() + ", ";

                _EmailBody += StrikerContract + ", ";

                _EmailBody += dr["StrikerQuantity"].ToString() + " contracts(s), ";

                if (LimitPrice == 0 & StopPrice == 0)
                {
                    _EmailBody += "Market ";
                }

                if (LimitPrice > 0)
                {
                    _EmailBody += "Limit at ";
                    _EmailBody += LimitPrice.ToString();
                    _EmailBody += " GTC ";
                }

                if (StopPrice > 0)
                {
                    _EmailBody += "Stop Market at ";
                    _EmailBody += StopPrice.ToString();
                    _EmailBody += " GTC ";
                }

                _EmailBody += _crlf;
            }

            _EmailBody += _crlf+ _EmailFooter;

            this.txtBoxMailBody.Text = _EmailBody;
            this.btnEmail.Enabled = true;
            this.btnOptimizeMargin.Enabled = true;
        }

        async Task DelayNSeconds(int Seconds)
        {
            await Task.Delay(Seconds * 1000);
        }

        private void SendTheEmail(bool useThunderbird = true)
        {
            _EmailBody = this.txtBoxMailBody.Text;
            _Trades += _EmailBody;
            string _EmailBodyHTML = _EmailBody.Replace(_crlf, "<BR>");  /* use HTML break instead of \r\n */

            if (useThunderbird)
            {
                string thunderbird = "";

                switch (Environment.MachineName) 
                {
                    case "MV5":
                        thunderbird = Properties.Settings.Default.TB_MV5;
                        break;

                    case "SURFACELAPTOP2":
                        thunderbird = Properties.Settings.Default.TB_SURFACELAPTOP2;
                        break;

                    default:
                        throw new Exception("Settings value not found for Thunderbird.exe ");
                }

                string tbparams = $@" -compose to='{_Recipients}',cc='{_CC}',bcc='{_BCC}',subject='{_Subject}',from='REDACTED@example.com',body='{_EmailBodyHTML}'";
                System.Diagnostics.Process.Start(thunderbird, tbparams);
            }
            else 
            {
                try
                {
                    MailMessage mail = new MailMessage();
                    mail.From = new MailAddress("REDACTED");
                    mail.To.Add(_Recipients);
                    mail.Subject = _Subject;
                    mail.Body = _EmailBody;

                    SmtpClient smtpServer = new SmtpClient("smtpout.secureserver.net");
                    smtpServer.Port = 587;
                    smtpServer.Credentials = new System.Net.NetworkCredential("REDACTED@example.com", "REDACTED");
                    smtpServer.EnableSsl = true;
                    smtpServer.Timeout = 10000; /* in milliseconds */

                    smtpServer.Send(mail);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }
        }

        private void FTPtoWebServer(bool showMessage = true)
        {
            string htmlLocalFileFullPath = $@"c:\@temp\" + _WebPage;
            File.WriteAllText(htmlLocalFileFullPath, _Trades);
            string ftpRepponse = FTPupload.UploadStrikerOrders(htmlLocalFileFullPath);
            if (showMessage) 
            {
                MessageBox.Show(ftpRepponse, "FTP upload", MessageBoxButtons.OK);
            }
        }

        private void MakeEmptyTable()
        {
            _TSorders = new DataTable();
            _TSorders.Columns.Add("Id", typeof(long));
            _TSorders.Columns.Add("TimeStamp", typeof(DateTime));
            _TSorders.Columns.Add("Symbol", typeof(string));
            _TSorders.Columns.Add("Type", typeof(string));
            _TSorders.Columns.Add("Quantity", typeof(long));
            _TSorders.Columns.Add("ExecuteQuantity", typeof(long));
            _TSorders.Columns.Add("LimitPrice", typeof(double));
            _TSorders.Columns.Add("StopPrice", typeof(double));
            _TSorders.Columns.Add("FilledPrice", typeof(double));
            _TSorders.Columns.Add("StatusDescription", typeof(string));
            _TSorders.Columns.Add("FilledCanceled", typeof(DateTime));
            _TSorders.Columns.Add("Duration", typeof(string));
            _TSorders.Columns.Add("AccountId", typeof(string));
            _TSorders.Columns.Add("CommissionFee", typeof(double));
            _TSorders.Columns.Add("OrderId", typeof(long));
            _TSorders.Columns.Add("RejectReason", typeof(string));
            _TSorders.Columns.Add("AssetType", typeof(string));
            _TSorders.Columns.Add("SymbolRoot", typeof(string));
            _TSorders.Columns.Add("StrikerSymbol", typeof(string));
            _TSorders.Columns.Add("StrikerDescrip", typeof(string));
            _TSorders.Columns.Add("StrikerQuantity", typeof(string));
            _TSorders.Columns.Add("StrikerMargin", typeof(double));
            _TSorders.Columns.Add("StrikerExtMargin", typeof(double));
        }

        #region ***WinFormSupport***
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            using (Pen selPen = new Pen(Color.Black))
            {

                //selPen.Width = 1;
                //g.DrawRectangle(selPen, 1750, 1280, 650, 450);
            }
        }

        private void btnOptimizeMargin_Click(object sender, EventArgs e)
        {
            try
            {
                string sanitzedMarginText = txtBxMaintMarginReq.Text.ToString();
                sanitzedMarginText = sanitzedMarginText.Replace(",", "");
                sanitzedMarginText = sanitzedMarginText.Replace("$", "");
                _MaintMarginReq = Convert.ToDouble(sanitzedMarginText);

                string sanitzedExtraText = txtBxExtraMagin.Text.ToString();
                sanitzedExtraText = sanitzedExtraText.Replace(",", "");
                sanitzedExtraText = sanitzedExtraText.Replace("$", "");
                _ExtraMarginReq = Convert.ToDouble(sanitzedExtraText);

            }
            catch (Exception excp)
            {
                string msgTxt = "Numeric value not found in input box. " + _crlf + excp.ToString();
                MessageBox.Show(msgTxt, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            OptimizeMargin();
        }

        private void EmailOrders_Load(object sender, EventArgs e)
        {

        }

        private void WinFormOrderGrid()
        {
            /* Column caption */
            dgvFutures.Columns["TimeStamp"].HeaderText = "Time Stamp";
            dgvFutures.Columns["ExecuteQuantity"].HeaderText = "Execute Quantity";
            dgvFutures.Columns["LimitPrice"].HeaderText = "Limit Price";
            dgvFutures.Columns["StopPrice"].HeaderText = "Stop Price";
            dgvFutures.Columns["FilledPrice"].HeaderText = "Filled Price";
            dgvFutures.Columns["StatusDescription"].HeaderText = "Status Description";
            dgvFutures.Columns["FilledCanceled"].HeaderText = "Filled Canceled";
            dgvFutures.Columns["CommissionFee"].HeaderText = "Commission Fee";
            dgvFutures.Columns["OrderId"].HeaderText = "Order Id";
            dgvFutures.Columns["RejectReason"].HeaderText = "Reject Reason";
            dgvFutures.Columns["AssetType"].HeaderText = "Asset Type";
            dgvFutures.Columns["SymbolRoot"].HeaderText = "Symbol Root";
            dgvFutures.Columns["StrikerSymbol"].HeaderText = "Striker Symbol Root";
            dgvFutures.Columns["StrikerDescrip"].HeaderText = "Striker Descrip";
            dgvFutures.Columns["StrikerQuantity"].HeaderText = "Striker Quantity";
            dgvFutures.Columns["StrikerMargin"].HeaderText = "Striker Margin";
            dgvFutures.Columns["StrikerExtMargin"].HeaderText = "Strk Ext Mrgin";

            /* Global settings all columns */
            const int KolWidth = 120;
            foreach (DataGridViewColumn kol in dgvFutures.Columns)
            {
                kol.Width = KolWidth;
                kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
            }

            /* Headers */
            dgvFutures.ColumnHeadersHeight = 75;
            dgvFutures.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvFutures.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvFutures.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            /* Alignment */
            dgvFutures.Columns["LimitPrice"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvFutures.Columns["StopPrice"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvFutures.Columns["FilledPrice"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvFutures.Columns["CommissionFee"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvFutures.Columns["StrikerMargin"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvFutures.Columns["StrikerExtMargin"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            /* Number format, date format */
            dgvFutures.Columns["LimitPrice"].DefaultCellStyle.Format = "N6";
            dgvFutures.Columns["StopPrice"].DefaultCellStyle.Format = "N6";
            dgvFutures.Columns["FilledPrice"].DefaultCellStyle.Format = "N6";
            dgvFutures.Columns["CommissionFee"].DefaultCellStyle.Format = "N2";
            dgvFutures.Columns["StrikerQuantity"].DefaultCellStyle.Format = "N0";
            dgvFutures.Columns["StrikerMargin"].DefaultCellStyle.Format = "N0";
            dgvFutures.Columns["StrikerExtMargin"].DefaultCellStyle.Format = "N0";
            dgvFutures.Columns["TimeStamp"].DefaultCellStyle.Format = "MM/dd/yyyy";
            dgvFutures.Columns["FilledCanceled"].DefaultCellStyle.Format = "MM/dd/yyyy";

            /* Width */
            dgvFutures.Columns["TimeStamp"].Width = 150;
            dgvFutures.Columns["StopPrice"].Width = 200;
            dgvFutures.Columns["LimitPrice"].Width = 200;
            dgvFutures.Columns["FilledPrice"].Width = 200;
            dgvFutures.Columns["StatusDescription"].Width = 150;
            dgvFutures.Columns["FilledCanceled"].Width = 150;
            dgvFutures.Columns["CommissionFee"].Width = 200;
            dgvFutures.Columns["Duration"].Width = 200;
            dgvFutures.Columns["AccountId"].Width = 175;
            dgvFutures.Columns["OrderId"].Width = 150;
            dgvFutures.Columns["StrikerDescrip"].Width = 200;
        }

        private void WinFormMarginGrid()
        {
            DataTable Margin = MarginTable(true);
            dgvMargin.DataSource = Margin;

            /* WinForm: Visual formatting of Margin Grid */
            const int KolWidth = 120;
            foreach (DataGridViewColumn kol in dgvMargin.Columns)
            {
                kol.Width = KolWidth;
                kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
            }
            dgvMargin.ColumnHeadersHeight = 75;
            dgvMargin.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvMargin.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvMargin.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            dgvMargin.Columns["Ext Margin"].DefaultCellStyle.Format = "N0";
            dgvMargin.Columns["Ext Margin"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvMargin.Columns["Striker Quantity"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvMargin.Columns["Striker Descrip"].Width = 250;
        }

        async void FullCycle() 
        {
            MakeEmptyTable();
            Task mailTask = EmailBodyAssemble(true);
            await DelayNSeconds(7);
            SendTheEmail(false);
            FTPtoWebServer(false);

            this.lblStatus.Text = "none";
            this.lblStatus.Font = new Font(lblStatus.Font, FontStyle.Regular);
            this.lblStatus.Refresh();

            /* continuous loop, trigger at same time; NEED TO MODIFY TriggerDateTime FOR NEXT DAY */
        }

        private void ScheduledRun()
        {
            var DailyTime = txtBxScheduledTime.Text;
            var timeParts = DailyTime.Split(new char[1] { ':' });
            var dateNow = DateTime.Now;
            var TriggerDateTime = dateNow;

            try
            {
                TriggerDateTime = new DateTime(dateNow.Year, dateNow.Month, dateNow.Day,
                           int.Parse(timeParts[0]), int.Parse(timeParts[1]), int.Parse(timeParts[2]));
            }
            catch (Exception)
            {
                MessageBox.Show("Invalid input for time value.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtBxScheduledTime.Text = _scheduledTimeTxt;
                return;
            }

            lblStatus.Text = "Running";
            lblStatus.Font = new Font(lblStatus.Font, FontStyle.Bold);
            lblStatus.Refresh();
            bool Waiting = true;

            while (Waiting)
            {
                System.Threading.Thread.Sleep(1000);
                if (DateTime.Now > TriggerDateTime)
                {
                    FullCycle();
                    return;
                }
            }
        }

        private void WinFormFillTextBoxes()
        //private async void WinFormFillTextBoxes()
        {
            txtBxRecipients.Text = _Recipients;
            txtBxSender.Text = _Sender;
            txtBxCC.Text = _CC;
            txtBxSubject.Text = _Subject;
            txtBxExtraMagin.Text = _ExtraMarginReq.ToString("N0");
            txtBxMaintMarginReq.Text = "<web scrape inop>";
            //txtBxMaintMarginReq.Text = "loading...";
            //txtBxMaintMarginReq.Text = (await rjObrienService.GetMaintenanceMarginRequirementAsync()).ToString("C");
        }

        private void btnScheduledRun_Click(object sender, EventArgs e)
        {
            ScheduledRun();
        }

        private void btnEmail_Click(object sender, EventArgs e)
        {
            SendTheEmail();
            FTPtoWebServer();
        }

        private void btnFillGrid_Click(object sender, EventArgs e)
        {
            MakeEmptyTable();
            Task mailTask = EmailBodyAssemble(true);
        }

        /* WinForm - override default command key events */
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
        #endregion ***WinFormSupport***
    }
}
