using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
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

namespace DataImporter
{
    public partial class DataSummoner : Form
    {
        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        private readonly TradeCoordinatorRepository _tradeCoordinatorRepository;
        private const string _crlf = "\r\n";
        private const int _daysBack = 30;
        public static DataSummoner dataSummoner;
        DataTable _AllDates, _FutOrder, _NewContracts;
        #endregion


        public DataSummoner(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();

            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);

            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>().Value;
            _tradeCoordinatorRepository = new TradeCoordinatorRepository(connectionStrings.TradeStationDatabase, 
                _tradeStationApiOptions.Value, loggerFactory.CreateLogger<TradeCoordinatorRepository>());

            InitializeComponent();

            dataSummoner = this;
        }

        void NewFuturesAddUpdate() 
        {
            DateTime? FirstNotice;
            DateTime? Expiration;

            if (_NewContracts is null)
            {
                MessageBox.Show("No records in table.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (DataRow dr in _NewContracts.Rows)
            {
                string Symbol = dr["Symbol"].ToString();

                if (dr["FirstNotice"] is null || dr["FirstNotice"] == DBNull.Value) { FirstNotice = null; }
                else { FirstNotice = Convert.ToDateTime(dr["FirstNotice"]); }

                if (dr["Expiration"] is null || dr["Expiration"] == DBNull.Value) { Expiration = null; }
                else { Expiration = Convert.ToDateTime(dr["Expiration"]); }

                NewSymRecords("Future", Symbol, Expiration, FirstNotice);
            }

            MessageBox.Show("New symbol records", "Done", MessageBoxButtons.OK);
        }

        private async void NewFutures()
        {
            const long YearBegin = 2021;
            const long YearFinish = 2022;
            string Symbol = "none";
            string[] symbolsArray = new string[5000];  /* arbitrary big number */
            int j = 0;
            long ID = 0;

            DataTable MonthCode = DataHelpers.FetchTable("MonthCode");
            DataTable FuturesValues = DataHelpers.FetchTable("FuturesValues");
            StatusLabel.Text = "Working on NewContracts table ";
            StatusLabel.Refresh();

            /* loop thru dates, symbolroots, contruct new Symbols table */
            foreach (DataRow FVrow in FuturesValues.Rows)
            {
                for (long i = YearBegin; i <= YearFinish; i++)
                {
                    foreach (DataRow MonthRow in MonthCode.Rows)
                    {
                        ID += 1;
                        DataRow CProw = _AllDates.NewRow();
                        CProw["Id"] = ID;
                        CProw["Yr"] = i;
                        CProw["Mo"] = MonthRow["MonthNum"];
                        CProw["MoTxt"] = MonthRow["Letter"].ToString();
                        CProw["YrTxt"] = i.ToString().Substring(i.ToString().Length - 2, 2);
                        CProw["SymbolRoot"] = FVrow["SymbolRoot"].ToString();
                        CProw["Symbol"] =
                            FVrow["SymbolRoot"].ToString()
                            + MonthRow["Letter"].ToString()
                            + i.ToString().Substring(i.ToString().Length - 2, 2);
                        _AllDates.Rows.Add(CProw);
                    }
                }
            }
            /* end of loops */

            /* get the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            /* make array of symbols  */
            foreach (DataRow ro in _AllDates.Rows)
            {
                Symbol = ro["Symbol"].ToString();
                symbolsArray[j] = Symbol;
                j += 1;
            }

            /* Send request to TradeStation API */
            System.Array.Resize(ref symbolsArray, j);
            IReadOnlyCollection<QuoteResponse> quotes = await _tradeStationApiClient.GetQuotesAsync(symbolsArray, authToken);
            QuoteResponse quote = quotes.First(q => q.Symbol == Symbol);

            /* Iterate thru API response and get Expir date and First notice date, save to table row */
            foreach (QuoteResponse myQuote in quotes)
            {
                string Symbol2 = myQuote.Symbol;
                DateTime? expirationDate = myQuote.ExpirationDate;
                DateTime? firstNoticeDate = myQuote.FirstNoticeDate;

                DataRow[] OneRow = _AllDates.Select($@"Symbol = '{Symbol2}'" );
                if (OneRow.Length == 1)
                {
                    if (expirationDate is null) OneRow[0]["Expiration"] = DBNull.Value;
                    else OneRow[0]["Expiration"] = expirationDate;

                    if (firstNoticeDate is null) OneRow[0]["FirstNotice"] = DBNull.Value;
                    else OneRow[0]["FirstNotice"] = firstNoticeDate;

                    if (!(myQuote.Error is null)) OneRow[0]["OK"] = false ;
                    else OneRow[0]["OK"] = true;

                    OneRow[0]["Volume"] = Convert.ToDouble(myQuote.Volume);

                    OneRow[0]["OpenInterest"] = Convert.ToDouble(myQuote.DailyOpenInterest);

                    /* Dates before today are excluded */
                    if (! (expirationDate is null) ) 
                    {
                        if (expirationDate <= DateTime.Now) 
                        { OneRow[0]["OK"] = false; }
                    }

                    if (!(firstNoticeDate is null))
                    {
                        if (firstNoticeDate <= DateTime.Now)
                        { OneRow[0]["OK"] = false; }
                    }

                }
                else
                { 
                    throw new DataException($@"Not exactly one record found in table for symbol {Symbol}"); 
                }
            }

            /* copy just OK rows */
            _NewContracts = _AllDates.Clone();
            foreach (DataRow dr in _AllDates.Rows)
            {
                if ((bool)dr["OK"] == true)
                {
                    _NewContracts.ImportRow(dr);
                }
            }

            /* see the results */
            dgvFutures.DataSource = _NewContracts;

            StatusLabel.Text = "Done.";

        }

        private async void Demo()
        {
            DateTime testDate = DateTime.Now.AddBusinessDays(10);

            DateTime filledDateStart = new DateTime(2021, 1, 15);
            IEnumerable<OrderHistoryItem> orderHistoryItems = await _tradeCoordinatorRepository.GetOrderHistoryAsync(
                _tradeStationApiOptions.Value.AccountId, TradeAssetType.Equity, filledDateStart);

            string StockSymbol;

            /* get the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            /* get futures contracts for CL */
            IReadOnlyCollection<SymbolSearchResponse> futuresContracts = await _tradeStationApiClient.GetFuturesContractsAsync("CL", authToken);
            foreach (SymbolSearchResponse futuresContract in futuresContracts)
            {
                /* loop through all available contracts for this symbol */
                string contractName = futuresContract.Name;
                DateTime contractExpiration = futuresContract.ExpirationDate;
            }

            /* get list of all non-continuous contract symbols that expire after today */ 
            string[] futuresSymbols = futuresContracts
                .Where(contract => !contract.Name.StartsWith("@") && contract.ExpirationDate > DateTime.Now)
                .Select(contract => contract.Name)
                .ToArray();

            /* get futures quotes */
            string FutureSymbol = "CLF21";
            string[] symbols = new string[] { FutureSymbol, "SILF21", "GCG21", "AAPL", "SPR 210416C50" };
            IReadOnlyCollection<QuoteResponse> quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, authToken); // <== can also replace "symbols" with "futuresSymbols" from above         

            /* get last price, expiration and first notice dates for Future */
            QuoteResponse quote = quotes.First(q => q.Symbol == FutureSymbol);
            DateTime? expirationDate = quote.ExpirationDate;
            DateTime? firstNoticeDate = quote.FirstNoticeDate;
            double lastPrice = quote.Last;
            BigMsg.Text += "Symbol.. " + FutureSymbol + _crlf;
            BigMsg.Text += "Close..  " + quote.Close.ToString() + _crlf;
            BigMsg.Text += "Exp date..  " + expirationDate.ToString() + _crlf;

            /* iterate thru quotes */
            BigMsg.Text += "=====================" + _crlf; ;
            foreach (QuoteResponse myQuote in quotes)
            {
                BigMsg.Text += "Symbol.. " + myQuote.Symbol.ToString() + _crlf;
                BigMsg.Text += "Close..  " + myQuote.Close.ToString() + _crlf;
                BigMsg.Text += "Exp date..  " + myQuote.ExpirationDate.ToString() + _crlf;
                BigMsg.Text += "Open Int Daily..  " + myQuote.DailyOpenInterest.ToString() + _crlf;
                BigMsg.Text += _crlf;
            }
            BigMsg.Text += "=====================" + _crlf; ;

            /* get margin brokerage account */
            IReadOnlyCollection<AccountResponse> allAccounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
            AccountResponse marginAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Margin);


            /* get all current positions for the margin account */
            IReadOnlyCollection<AccountPositionResponse> allPositions = await _tradeStationApiClient.GetAccountPositionsAsync(marginAccount, authToken);

            /* iterate thru positions */
            StockSymbol = "none.";
            foreach (AccountPositionResponse Stock in allPositions)
            {
                StockSymbol = Stock.Symbol.ToString() + " ";
                string MsgText = StockSymbol;
                MsgText += Stock.Description.ToString() + " ";
                MsgText += Stock.MarketValue.ToString() + " ";
                MsgText += "  last.. " +Stock.LastPrice.ToString() + " ";
                BigMsg.Text += MsgText + ",  ";
                BigMsg.Text += _crlf;

            }

            StockSymbol = "WDC";  /* Have to specify symbol; cannot use allPositions variable; maybe because of async */
            
            /* find the position for stock - if it comes back null it means no stock position currently exists */
            AccountPositionResponse position = allPositions.FirstOrDefault(pos => pos.Symbol == StockSymbol);

            /* get all recent Futures orders */
            BigMsg.Text += "=====================" + _crlf; ;
            long ID = 0;
            AccountResponse futuresAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Futures);
            DateTime ordersFromDate2 = DateTime.UtcNow.Date.SubtractBusinessDays(_daysBack);
            IReadOnlyCollection<AccountOrderResponse> allRecentOrders2 = await _tradeStationApiClient.GetAccountOrdersAsync(futuresAccount, ordersFromDate2, authToken);
            foreach (AccountOrderResponse Fut in allRecentOrders2) 
            {
                ID += 1;
                DataRow FTrow = _FutOrder.NewRow();
                FTrow["Id"] = ID;
                FTrow["AccountId"] = Fut.AccountId;
                FTrow["AssetType"] = Fut.AssetType.ToString();
                FTrow["CommissionFee"] = Fut.CommissionFee;
                FTrow["Duration"] = Fut.Duration;
                FTrow["ExecuteQuantity"] = Fut.ExecuteQuantity;
                if(Fut.FilledCanceled is null) FTrow["FilledCanceled"] = DBNull.Value;
                    else FTrow["FilledCanceled"] = Fut.FilledCanceled;
                FTrow["FilledPrice"] = Fut.FilledPrice;
                FTrow["LimitPrice"] = Fut.LimitPrice;
                FTrow["OrderId"] = Fut.OrderId;
                FTrow["Quantity"] = Fut.Quantity;
                FTrow["RejectReason"] = Fut.RejectReason;
                FTrow["StatusDescription"] = Fut.StatusDescription;
                FTrow["StopPrice"] = Fut.StopPrice;
                FTrow["Symbol"] = Fut.Symbol;
                FTrow["TimeStamp"] = Fut.TimeStamp;
                FTrow["Type"] = Fut.Type.ToString();
                _FutOrder.Rows.Add(FTrow);
            }
            
            /* show the results */
            dgvFutures.DataSource = _FutOrder;

            /* get all recent Stock orders from the past 10 days */
            DateTime ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(10);
            IReadOnlyCollection<AccountOrderResponse> allRecentOrders = await _tradeStationApiClient.GetAccountOrdersAsync(marginAccount, ordersFromDate, authToken);


            /* find the most recent filled order for the stock position to get the filled price */
            TradeActionTypeEx orderType = position.LongShort == PositionType.Long ? TradeActionTypeEx.Buy : TradeActionTypeEx.SellShort;
            AccountOrderResponse mostRecentFilledOrder = allRecentOrders
                .Where(order => order.Symbol == position.Symbol && order.Status == OrderStatusType.FLL && order.Type == orderType)
                .OrderByDescending(order => order.FilledCanceled.Value)
                .FirstOrDefault();

            double filledPrice = mostRecentFilledOrder.FilledPrice;


            /* find the stop limit price for the stock position */
            TradeActionTypeEx stopLimitOrderType = position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover;
            AccountOrderResponse stopLimitOrder = allRecentOrders.Where(order => order.Symbol == position.Symbol &&
                (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                 order.Type == stopLimitOrderType && order.Legs.First().OrderType == OrderTypeEx.StopMarket)
                .FirstOrDefault();

            double stopLimitPrice = stopLimitOrder.StopPrice;


            /* find the target limit price for the stock position */
            TradeActionTypeEx targetLimitOrderType = position.LongShort == PositionType.Long ? TradeActionTypeEx.Sell : TradeActionTypeEx.BuyToCover;
            AccountOrderResponse targetLimitOrder = allRecentOrders.Where(order => order.Symbol == position.Symbol &&
                (order.Status == OrderStatusType.ACK || order.Status == OrderStatusType.OPN || order.Status == OrderStatusType.DON) &&
                 order.Type == targetLimitOrderType && order.Legs.First().OrderType == OrderTypeEx.Limit)
                .FirstOrDefault();

            double targetLimitPrice = targetLimitOrder.LimitPrice;
        }

        void MakeDataTables()
        {
            _AllDates = new DataTable();
            _AllDates.Columns.Add("Id", typeof(long));
            _AllDates.Columns.Add("Symbol", typeof(string));
            _AllDates.Columns.Add("Yr", typeof(long));
            _AllDates.Columns.Add("Mo", typeof(long));
            _AllDates.Columns.Add("MoTxt", typeof(string));
            _AllDates.Columns.Add("YrTxt", typeof(string));
            _AllDates.Columns.Add("SymbolRoot", typeof(string));
            _AllDates.Columns.Add("Volume", typeof(double));
            _AllDates.Columns.Add("OpenInterest", typeof(double));
            _AllDates.Columns.Add("OK", typeof(bool));
            _AllDates.Columns.Add(new DataColumn { ColumnName = "Expiration", DataType = typeof(DateTime), AllowDBNull = true });
            _AllDates.Columns.Add(new DataColumn { ColumnName = "FirstNotice", DataType = typeof(DateTime), AllowDBNull = true });


            _FutOrder = new DataTable();
            _FutOrder.Columns.Add("Id", typeof(long));
            _FutOrder.Columns.Add("AccountId", typeof(string));
            _FutOrder.Columns.Add("AssetType", typeof(string));
            _FutOrder.Columns.Add("CommissionFee", typeof(double));
            _FutOrder.Columns.Add("Duration", typeof(string));
            _FutOrder.Columns.Add("ExecuteQuantity", typeof(long));
            _FutOrder.Columns.Add("FilledCanceled", typeof(DateTime));
            _FutOrder.Columns.Add("FilledPrice", typeof(double));
            _FutOrder.Columns.Add("LimitPrice", typeof(double));
            _FutOrder.Columns.Add("OrderId", typeof(long));
            _FutOrder.Columns.Add("Quantity", typeof(long));
            _FutOrder.Columns.Add("RejectReason", typeof(string));
            _FutOrder.Columns.Add("StatusDescription", typeof(string));
            _FutOrder.Columns.Add("StopPrice", typeof(double));
            _FutOrder.Columns.Add("Symbol", typeof(string));
            _FutOrder.Columns.Add("TimeStamp", typeof(DateTime));
            _FutOrder.Columns.Add("Type", typeof(string));

        }

        private void BtnFutures_Click(object sender, EventArgs e)
        {
            MakeDataTables();
            NewFutures();
        }

        private void BtnDemo_Click(object sender, EventArgs e)
        {
            MakeDataTables();
            Demo();
        }

        private void btnMarginOrdersAndPositions_Click(object sender, EventArgs e)
        {
            MarginOrdersAndPositions();
        }

        private void btnOptions_Click(object sender, EventArgs e)
        {
            Options();
        }

        private void BtnAddRex_Click(object sender, EventArgs e)
        {
            NewFuturesAddUpdate();
        }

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
