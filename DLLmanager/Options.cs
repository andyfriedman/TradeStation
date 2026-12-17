using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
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
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.WebApi.Common.Config;
using DataManagement;

namespace Optimization
{
    public partial class Options : Form
    {
        #region Declarations
        IServiceProvider _serviceProvider;
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        private readonly TradeCoordinatorRepository _tradeCoordinatorRepository;

        public DataTable _OptionsData, _OptionsSelected, _OptionsAll;
        string _xlPath = Properties.Settings.Default.LocalTempFolder + "Options.xlsx";

        /* Note: following values are hard-coded, but should probably be in a db table or config file */
        public double _Wt_PowerIndex = 3.0;
        public double _Wt_Last = 0.0;
        public double _Wt_Delta = 0.0;
        public double _Wt_Theta = 1.0;
        public double _Wt_DailyOpenInterest = 2.0;
        public double _Wt_Bid_Ask_Pct = 2.0;
        const int _DTEminimum = 10;  /* DTE = Days To Expiration */
        const int _DTEmaximum = 100;  /* Amount determined subjectively */
        const int _Volcutoff = 0;
        const int _OpIntMinimum = 500;  /* Amount determined subjectively */
        #endregion

        public Options(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();

            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);

            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>().Value;
            _tradeCoordinatorRepository = new TradeCoordinatorRepository(connectionStrings.TradeStationDatabase,
                _tradeStationApiOptions.Value, loggerFactory.CreateLogger<TradeCoordinatorRepository>());

            InitializeComponent();
        }

        public void PopulateGrid()
        {
            DataTable SelectedOptions;

            var SelectedOptionsList = _OptionsSelected.AsEnumerable().Select
            (r => new
            {
                OptionType = r.Field<string>("OptionType"),
                Underlying = r.Field<string>("Underlying"),
                Name = r.Field<string>("Name"),
                Enabled = r.Field<int>("Enabled"),
                ExpirationDate = r.Field<DateTime>("ExpirationDate"),
                DaysToExpir = r.Field<double>("DaysToExpir"),
                StrikePrice = r.Field<double>("StrikePrice"),
                UnderlySharePrice = r.Field<double>("UnderlySharePrice"),
                DailyOpenInterest = r.Field<double>("DailyOpenInterest"),
                Volume = r.Field<double>("Volume"),
                Last = r.Field<double>("Last"),
                Bid = r.Field<double>("Bid"),
                Ask = r.Field<double>("Ask"),
                Bid_Ask_Pct = r.Field<double>("Bid_Ask_Pct"),
                Volatility = r.Field<double>("Volatility"),
                Delta = r.Field<double>("Delta"),
                Theta = r.Field<double>("Theta")
            }).ToList();

            SelectedOptions = SelectedOptionsList.ToDataTable();
            dgvSelected.DataSource = SelectedOptions;

            /* Global settings all columns */
            const int KolWidth = 160;
            foreach (DataGridViewColumn kol in dgvSelected.Columns)
            {
                kol.Width = KolWidth;
                kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
            }

            /* Headers */
            dgvSelected.ColumnHeadersHeight = 75;
            dgvSelected.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvSelected.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvSelected.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            /* Columns */
            dgvSelected.Columns["OptionType"].HeaderText = "Option Type";
            dgvSelected.Columns["ExpirationDate"].DefaultCellStyle.Format = "MM/dd/yyyy";
            dgvSelected.Columns["ExpirationDate"].HeaderText = "Expiration Date";
            dgvSelected.Columns["Name"].Width = 200;
            dgvSelected.Columns["DaysToExpir"].HeaderText = "Days To Expire";
            dgvSelected.Columns["StrikePrice"].DefaultCellStyle.Format = "N2";
            dgvSelected.Columns["UnderlySharePrice"].HeaderText = "Underly Share Price";
            dgvSelected.Columns["UnderlySharePrice"].DefaultCellStyle.Format = "N2";
            dgvSelected.Columns["DailyOpenInterest"].HeaderText = "Daily Open Interest";
            dgvSelected.Columns["DailyOpenInterest"].DefaultCellStyle.Format = "N0";
            dgvSelected.Columns["Volume"].DefaultCellStyle.Format = "N0";
            dgvSelected.Columns["Last"].DefaultCellStyle.Format = "N2";
            dgvSelected.Columns["Bid"].DefaultCellStyle.Format = "N2";
            dgvSelected.Columns["Ask"].DefaultCellStyle.Format = "N2";
            dgvSelected.Columns["Bid_Ask_Pct"].DefaultCellStyle.Format = "N2";
            dgvSelected.Columns["Volatility"].DefaultCellStyle.Format = "N3";
            dgvSelected.Columns["Delta"].DefaultCellStyle.Format = "N3";
            dgvSelected.Columns["Theta"].DefaultCellStyle.Format = "N3";
        }

        public async Task GetOptionData(OptionType optionType)
        {
            string Symbol = "none";
            string Sym;
            string[] symbolsArray = new string[5000];  /* arbitrary big number */
            int optionCount = 0;

            DataTable Symbols = DataHelpers.FetchTable("Symbols");
            DataTable OptionsContracts = DataHelpers.FetchTable("OptionsContracts");
            OptionsContracts.Columns.Add("Last", typeof(double));

            /* make array of symbols; also get pre-calculated volatility from Symbols table  */
            foreach (DataRow roOptContracts in OptionsContracts.Rows)
            {
                if (roOptContracts["OptionType"].ToString() == optionType.ToString())
                {
                    Symbol = roOptContracts["SymbolRoot"].ToString();
                    symbolsArray[optionCount] = Symbol;
                    optionCount += 1;

                    foreach (DataRow roSymbols in Symbols.Rows)
                    {
                        Sym = roSymbols["Sym"].ToString().Trim();
                        if (Sym == Symbol)
                        {
                            roOptContracts["Volatility"] = roSymbols["Volatility"];
                        }
                    }
                }
            }

            if (optionCount == 0) 
            {
                string msg = "Missing values for symbolsArray." + Environment.NewLine +  "Probably no records in OptionsContracts table.";
                MessageBox.Show(msg, "ERROR - PROGRAM ENDS");
                Application.ExitThread();
                this.Close();
                //throw new InvalidOperationException(msg);
            }

            /* get the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            /* get margin brokerage account */
            IReadOnlyCollection<AccountResponse> allAccounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
            AccountResponse marginAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Margin);

            /* Get stock quotes */
            System.Array.Resize(ref symbolsArray, optionCount);
            IReadOnlyCollection<QuoteResponse> quotes = await _tradeStationApiClient.GetQuotesAsync(symbolsArray, authToken);
            QuoteResponse quote = quotes.First(q => q.Symbol == Symbol);

            /* Iterate thru API response and get last price */
            foreach (QuoteResponse myQuote in quotes)
            {
                string Symbol2 = myQuote.Symbol;

                DataRow[] OneRow = OptionsContracts.Select($@"SymbolRoot = '{Symbol2}' AND OptionType = '{optionType.ToString()}'");
                if (OneRow.Length == 1)
                {
                    OneRow[0]["Last"] = Convert.ToDouble(myQuote.Last);
                }
                else
                {
                    throw new InvalidOperationException("Missing quote value for stock symbol.");
                }
            }

            /* Iterate thru all symbols  */
            foreach (DataRow roOptContracts in OptionsContracts.Rows)
            {
                if ( roOptContracts["OptionType"].ToString() == optionType.ToString() )
                {
                    Symbol = roOptContracts["SymbolRoot"].ToString();
                    double underlySharePrice = Convert.ToDouble(roOptContracts["Last"]);
                    double volatility = Convert.ToDouble(roOptContracts["Volatility"]);

                    /* user feedback to form */
                    lblStatus.Text = "Working on: " + Symbol;
                    lblStatus.Refresh();

                    string firstSymbol = Symbol;
                    double strikePriceLow = 0;
                    double strikePriceHigh = 9999;
                    DateTime expirationDateLow = new DateTime();
                    expirationDateLow = DateTime.Today;
                    DateTime expirationDateHigh = expirationDateLow.AddDays(_DTEmaximum);

                    var stockOptionResponse = await _tradeStationApiClient.GetOptionsContracts
                        (firstSymbol, expirationDateLow, expirationDateHigh, strikePriceLow, strikePriceHigh, authToken);
                    var allContracts = stockOptionResponse
                        .Where(opt => opt.OptionType == optionType && opt.ExpirationDate > DateTime.UtcNow && opt.Root == opt.Underlying)
                        .OrderBy(opt => opt.ExpirationDate)
                        .ThenByDescending(opt => opt.StrikePrice);

                    int Id = 0;
                    if (allContracts.Any())
                    {
                        /* user feedback to form */
                        lblStatus.Text = "Working on: " + Symbol + " - " + optionType.ToString() + " - " + allContracts.Count().ToString() + " options";
                        lblStatus.Refresh();

                        /* initialize data table */
                        _OptionsData.Clear();

                        var optionsSymbolsList = allContracts.Select(opt => opt.Name).ToArray();
                        var optionsQuotes = await _tradeStationApiClient.GetQuotesAsync(optionsSymbolsList, authToken);

                        /* table row for each option */
                        foreach (var callContract in allContracts)
                        {
                            var optionQuote = optionsQuotes.SingleOrDefault(opt => opt.Symbol == callContract.Name);
                            DataRow dr = _OptionsData.NewRow();

                            Id += 1;
                            dr["Id"] = Id;
                            dr["Category"] = callContract.Category.ToString();
                            dr["Description"] = callContract.Description.ToString();
                            dr["DisplayType"] = callContract.DisplayType.ToString();

                            if (callContract.Error is null) { dr["Error"] = "none"; }
                            else { dr["Error"] = callContract.Error.ToString(); }

                            dr["ExpirationDate"] = callContract.ExpirationDate;
                            dr["ExpirationType"] = callContract.ExpirationType.ToString();
                            dr["Name"] = callContract.Name.ToString();
                            dr["OptionType"] = callContract.OptionType.ToString();
                            dr["Root"] = callContract.Root.ToString();
                            dr["StrikePrice"] = callContract.StrikePrice;
                            dr["Underlying"] = callContract.Underlying.ToString();
                            dr["UnderlySharePrice"] = underlySharePrice;
                            dr["Volatility"] = volatility;

                            dr["Last"] = optionQuote.Last;
                            dr["Bid"] = optionQuote.Bid;
                            dr["Ask"] = optionQuote.Ask;
                            dr["Bid_Ask_Pct"] = Math.Round(optionQuote.Last > 0 ? 100 * (optionQuote.Ask - optionQuote.Bid) / optionQuote.Last : 999.0, 2);
                            dr["Last"] = optionQuote.Last;
                            dr["DailyOpenInterest"] = optionQuote.DailyOpenInterest;

                            if (optionQuote.Description is null) { dr["Description2"] = "--"; }
                            else { dr["Description2"] = optionQuote.Description.ToString(); }

                            if (optionQuote.ExpirationDate is null) { /* do nothing */ }
                            else { dr["ExpirationDate2"] = optionQuote.ExpirationDate; }

                            dr["PreviousClose"] = optionQuote.PreviousClose;
                            dr["Symbol"] = optionQuote.Symbol.ToString();

                            if (optionQuote.SymbolRoot is null) { /* do nothing */ }
                            else { dr["SymbolRoot"] = optionQuote.SymbolRoot.ToString(); }

                            dr["Underlying2"] = optionQuote.Underlying.ToString();
                            dr["Volume"] = optionQuote.Volume;

                            _OptionsData.Rows.Add(dr);
                        }
                    }

                    ComputeRanking();
                }
            }
        }

        public void ComputeRanking()
        {
            DateTime expirDate;
            DateTime todayDate = DateTime.Today;
            double sharePrice, strikePrice, dtExp, yearFractionToExpir, volatility, powerIndex, last, mid_bid_ask;
            double delta, theta;
            double riskFreeIntRate = 0;
            double dividendYield = 0;
            OptionType opType;

            /* Develop values for Greeks and other columns */
            foreach (DataRow roOptData in _OptionsData.Rows)
            {
                expirDate = Convert.ToDateTime(roOptData["ExpirationDate"]);
                dtExp = (double)expirDate.Subtract(todayDate).Days;
                roOptData["DaysToExpir"] = dtExp;
                opType = EnumEx.Parse<OptionType>(roOptData["OptionType"].ToString());

                sharePrice = Convert.ToDouble(roOptData["UnderlySharePrice"]);
                strikePrice = Convert.ToDouble(roOptData["StrikePrice"]);
                volatility = (0.01) * Convert.ToDouble(roOptData["Volatility"]);  /* convert percentage in Symbols table to decimal for OptionsMath calculation */
                yearFractionToExpir = dtExp / 365.25;
                delta = Math.Abs(OptionsMath.CalculateDelta(opType, sharePrice, strikePrice, yearFractionToExpir, volatility, riskFreeIntRate, dividendYield)); /* use absolute value for ranking purposes */
                roOptData["Delta"] = delta;
                theta = OptionsMath.CalculateTheta(opType, sharePrice, strikePrice, yearFractionToExpir, volatility, riskFreeIntRate, dividendYield);
                roOptData["Theta"] = theta;
                last = Convert.ToDouble(roOptData["Last"]);
                mid_bid_ask = 0.5 * (Convert.ToDouble(roOptData["Bid"]) + Convert.ToDouble(roOptData["Ask"]));

                if (last > 0) { powerIndex = delta / mid_bid_ask; }
                else { powerIndex = 0; }  /* zero indicates unusable data */

                roOptData["PowerIndex"] = powerIndex;
            }

            /* Compute rankings */
            RankOneColumn(ref _OptionsData, "PowerIndex", "asc");
            RankOneColumn(ref _OptionsData, "Last", "desc");
            RankOneColumn(ref _OptionsData, "Delta", "asc");
            RankOneColumn(ref _OptionsData, "Theta", "asc");
            RankOneColumn(ref _OptionsData, "DailyOpenInterest", "asc");
            RankOneColumn(ref _OptionsData, "Bid_Ask_Pct", "desc");

            /* Compute SummaryRank */
            foreach (DataRow roOptData in _OptionsData.Rows)
            {
                double Rank_PowerIndex = Convert.ToInt32(roOptData["Rank_PowerIndex"]);
                double Rank_Last = Convert.ToInt32(roOptData["Rank_Last"]);
                double Rank_Delta = Convert.ToInt32(roOptData["Rank_Delta"]);
                double Rank_Theta = Convert.ToInt32(roOptData["Rank_Theta"]);
                double Rank_DailyOpenInterest = Convert.ToInt32(roOptData["Rank_DailyOpenInterest"]);
                double Rank_Bid_Ask_Pct = Convert.ToInt32(roOptData["Rank_Bid_Ask_Pct"]);

                double Rank_WeightedSum = 0;
                Rank_WeightedSum =
                    _Wt_DailyOpenInterest * Rank_DailyOpenInterest +
                    _Wt_Delta * Rank_Delta +
                    _Wt_Last * Rank_Last +
                    _Wt_PowerIndex * Rank_PowerIndex +
                    _Wt_Theta * Rank_Theta +
                    _Wt_Bid_Ask_Pct * Rank_Bid_Ask_Pct;

                roOptData["Rank_WeightedSum"] = Rank_WeightedSum;
            }

            /* Save top-ranked row */
            DataRow[] roArray = (from r in _OptionsData.AsEnumerable()
                                 orderby Convert.ToDouble(r["Rank_WeightedSum"]) descending
                                 select r).ToArray();
            
            /* enabled set to false if all rankings fail */
            if ( Convert.ToInt16(roArray[0]["Rank_WeightedSum"]) > 0 ) 
            {
                roArray[0]["Enabled"] = 1;
                _OptionsSelected.ImportRow(roArray[0]); 
            }
            else 
            {
                roArray[0]["Enabled"] = 0;
                _OptionsSelected.ImportRow(roArray[0]);
            }

            /* Save all rows */
            foreach (DataRow dr in _OptionsData.Rows)
            {
                _OptionsAll.Rows.Add(dr.ItemArray);
            }
        }

        void RankOneColumn(ref DataTable dt, string ColName, string Direction)
        {
            DataRow[] roArray = null;

            /* user feedback to form */
            lblStatus.Text = "Now ranking : " + ColName;
            lblStatus.Refresh();

            /* create row array ascending or descending based on designate column Kol */
            switch (Direction)
            {
                case "asc":
                    roArray = (from r in dt.AsEnumerable()
                               orderby Convert.ToDouble(r[ColName]) ascending
                               select r).ToArray();
                    break;

                case "desc":
                    roArray = (from r in dt.AsEnumerable()
                               orderby Convert.ToDouble(r[ColName]) descending
                               select r).ToArray();
                    break;
            }

            /* iterate thru row array and write rank from 1 to end; force excluded values to rank = 0 */
            string KolRank = "Rank_" + ColName;
            for (int i = 1; i <= roArray.Length; i++)
            {
                if (Convert.ToDouble(roArray[i - 1]["DaysToExpir"]) <= (double)_DTEminimum)   { roArray[i - 1][KolRank] = 0; }
                else if (Convert.ToDouble(roArray[i - 1]["Volume"]) <= (double)_Volcutoff) { roArray[i - 1][KolRank] = 0; }
                else if (Convert.ToDouble(roArray[i - 1]["DailyOpenInterest"]) <= (double)_OpIntMinimum)   { roArray[i - 1][KolRank] = 0; }
                else if (Convert.ToDouble(roArray[i - 1][ColName]) == 0.0)   { roArray[i - 1][KolRank] = 0; }
                else { roArray[i - 1][KolRank] = i; }
            }
        }

        void ResultsToDatabase()
        {
            string SQLupdate, SymbolRoot, OptionSymbol, opType;
            double Delta, Theta, Volatility;
            bool firstLine = true;
            int enabled;
            string Line_1 = $@"delete from OptionsContracts" + Environment.NewLine;
            string Line_2 = $@"insert into OptionsContracts (SymbolRoot, OptionType, ContractSymbol, Enabled, Delta, Theta, Volatility) values " + Environment.NewLine;

            this.BackColor = Color.LightCyan;
            lblStatus.Text = "Updating database...";
            lblStatus.Refresh();

            SQLupdate = Line_1 + Line_2;

            foreach (DataRow dr in _OptionsSelected.Rows)
            {
                opType = dr["OptionType"].ToString();
                SymbolRoot = dr["SymbolRoot"].ToString();
                OptionSymbol = dr["Name"].ToString();

                Delta = (double)100 * Convert.ToDouble(dr["Delta"]);  /* convert to percent to be consistent with BarChart download */
                Theta = Convert.ToDouble(dr["Theta"]);
                Volatility = Convert.ToDouble(dr["Volatility"]);
                enabled = Convert.ToInt16(dr["Enabled"]);
                if (firstLine) { /* nothing */ }
                else SQLupdate += ",";

                SQLupdate += $@" ('{SymbolRoot}', '{opType}' ,'{OptionSymbol}', {enabled} , {Delta}, {Theta}, {Volatility}) " + Environment.NewLine;
                firstLine = false;
            }

            string CnxString = Properties.Settings.Default.AzureConnString;
            HomeForm.MyUpdate(SQLupdate, CnxString);

            lblStatus.Text = "Status: idle";
            lblStatus.Refresh();
            this.BackColor = Color.FromName("Control");


        }

        private void ConstructTables()
        {

            _OptionsData = new DataTable();
            _OptionsData.Columns.Add("Id", typeof(long));

            _OptionsData.Columns.Add("Category", typeof(string));
            _OptionsData.Columns.Add("Description", typeof(string));
            _OptionsData.Columns.Add("DisplayType", typeof(string));
            _OptionsData.Columns.Add("Error", typeof(object));
            _OptionsData.Columns.Add("ExpirationDate", typeof(System.DateTime));
            _OptionsData.Columns.Add("ExpirationType", typeof(string));
            _OptionsData.Columns.Add("Name", typeof(string));
            _OptionsData.Columns.Add("Enabled", typeof(int));

            _OptionsData.Columns.Add("OptionType", typeof(string));
            _OptionsData.Columns.Add("Root", typeof(string));
            _OptionsData.Columns.Add("StrikePrice", typeof(double));
            _OptionsData.Columns.Add("Underlying", typeof(string));
            _OptionsData.Columns.Add("UnderlySharePrice", typeof(double));

            _OptionsData.Columns.Add("DailyOpenInterest", typeof(double));
            _OptionsData.Columns.Add("Description2", typeof(string));
            _OptionsData.Columns.Add("ExpirationDate2", typeof(DateTime));
            _OptionsData.Columns.Add("Last", typeof(double));
            _OptionsData.Columns.Add("Bid", typeof(double));
            _OptionsData.Columns.Add("Ask", typeof(double));
            _OptionsData.Columns.Add("Bid_Ask_Pct", typeof(double));
            _OptionsData.Columns.Add("PreviousClose", typeof(double));
            _OptionsData.Columns.Add("Symbol", typeof(string));
            _OptionsData.Columns.Add("SymbolRoot", typeof(string));
            _OptionsData.Columns.Add("Underlying2", typeof(string));
            _OptionsData.Columns.Add("Volume", typeof(double));

            _OptionsData.Columns.Add("Delta", typeof(double));
            _OptionsData.Columns.Add("Theta", typeof(double));
            _OptionsData.Columns.Add("DaysToExpir", typeof(double));

            _OptionsData.Columns.Add("Volatility", typeof(double));
            _OptionsData.Columns.Add("PowerIndex", typeof(double));
            _OptionsData.Columns.Add("Rank_PowerIndex", typeof(int));
            _OptionsData.Columns.Add("Rank_Last", typeof(int));
            _OptionsData.Columns.Add("Rank_Delta", typeof(int));
            _OptionsData.Columns.Add("Rank_Theta", typeof(int));
            _OptionsData.Columns.Add("Rank_DailyOpenInterest", typeof(int));
            _OptionsData.Columns.Add("Rank_Bid_Ask_Pct", typeof(int));
            _OptionsData.Columns.Add("Rank_WeightedSum", typeof(int));

            _OptionsSelected = _OptionsData.Clone();
            _OptionsAll = _OptionsData.Clone();
        }

        #region Buttons
        private void BtnImportCharts_Click(object sender, EventArgs e)
        {
            DataImporter.DataImporterForm df = new DataImporter.DataImporterForm(_serviceProvider);
            df.Show();
        }

        private void BtnAllVolatility_Click(object sender, EventArgs e)
        {
            DataMgmt dataMgmt = new DataMgmt();
            this.BackColor = Color.LightCyan;
            lblStatus.Text = "Computing volatility...";
            lblStatus.Refresh();
            dataMgmt.VolatilityBySymbol();
            lblStatus.Text = "Status: idle";
            lblStatus.Refresh();
            this.BackColor = Color.FromName("Control");
        }

        private void btnSQL_Click(object sender, EventArgs e)
        {
            ResultsToDatabase();
        }

        private async void BtnSelectOptions_Click(object sender, EventArgs e)
        {
            this.BackColor = Color.LightCyan;

            ConstructTables();
            await GetOptionData(OptionType.Call);
            await GetOptionData(OptionType.Put);
            PopulateGrid();

            lblStatus.Text = "Now copying all option data to Excel file.";
            lblStatus.Refresh();

            Optimization.Services.ExcelExport exl = new Optimization.Services.ExcelExport();
            exl.DataTable2Excel(_OptionsAll, _xlPath);

            /* user feedback to form */
            lblStatus.Text = "Status: idle";
            lblStatus.Refresh();
            this.BackColor = Color.FromName("Control");
        }
        #endregion Buttons

        #region Other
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
        #endregion Other

    }
}
