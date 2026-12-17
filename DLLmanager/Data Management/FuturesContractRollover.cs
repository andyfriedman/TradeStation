using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Drawing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using System.Data.SqlClient;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;


namespace Optimization.Data_Management
{

    public partial class FuturesContractRollover : Form
    {
        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        DataTable _TradeCoordinator, _TradeCoordinator_Sim, _TC, _Symbols, _FuturesValues, 
            _FuturesContractsTable, _FuturesContractsSorted;
        #endregion

        public FuturesContractRollover(IServiceProvider serviceProvider)
        {
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, tokenStore, new LoggerFactory());

            InitializeComponent();
            GetSQLtables();
            SetupControls();
            PopulateRolloverGrid();
            PopulateExpirationGrid();
            btnSave.Enabled = false;
            /* Assume start with TC live table; default radio button setting is Live */
            btnSave.Text = "Save Changes for this Symbol - " + "Live";  
        }

        protected override void OnShown(EventArgs e)
        {
            Focus();
        }

        private void DgvRollover_SelectionChanged(object sender, EventArgs e)
        {
            /* Keep selection in column 0 only */
            if (DgvRollover.SelectedCells.Count > 0)
            {
                if (DgvRollover.SelectedCells[0].ColumnIndex == 0)
                {
                    /* nothing to do */
                }
                else
                {
                    int Ro = DgvRollover.SelectedCells[0].RowIndex;
                    DgvRollover.Rows[Ro].Cells[0].Selected = true;
                }
            }
        }

        private void RbLive_CheckedChanged(object sender, EventArgs e)
        {
            string caption;
            if (rbLive.Checked) { caption = "Live"; }
            else { caption = "Sim"; }

            comboSymbolRoot.SelectedItem = null;
            PopulateRolloverGrid();
            DgvRollover.Refresh();
            btnSave.Text = "Save Changes for this Symbol - " + caption ;
            btnSave.Enabled = false;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            SaveChanges();
        }

        private void ComboSymbolRoot_SelectedValueChanged(object sender, EventArgs e)
        {
            ComboBox cmb = (ComboBox)sender;
            string SymRoot = "";
            if (cmb.SelectedItem is null) { /* do nothing */ }
            else { SymRoot = cmb.SelectedItem.ToString(); }
            GridRefresh(SymRoot);
            btnSave.Enabled = true;
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            PopulateExpirationGrid();
        }

        void SaveChanges()
        {
            int SymbolCount = 0;
            string tableName;
            string TrueSymbolBunch = "";
            string FalseSymbolBunch = "";
            string[] SQLqry = new string[3];
            string SQLupdate;

            this.BackColor = Color.LightCyan;
            this.Refresh();

            /* Iterate thru grid, make list of symbols for active and another list for not active */
            foreach (DataGridViewRow dr in DgvRollover.Rows)
            {
                if ((dr.Cells[0].Value ?? false).ToString().ToLower().Trim() == "true")
                {
                    SymbolCount += 1;
                    TrueSymbolBunch += $@"'" + (dr.Cells[1].Value.ToString().Trim()) + $@"',";
                }
                else
                {
                    FalseSymbolBunch += $@"'" + (dr.Cells[1].Value.ToString().Trim()) + $@"',";
                }
            }

            /* Clean up last comma in string list */
            if (TrueSymbolBunch.Length > 0) TrueSymbolBunch = TrueSymbolBunch.Substring(0, -1 + TrueSymbolBunch.Length);
            if (FalseSymbolBunch.Length > 0) FalseSymbolBunch = FalseSymbolBunch.Substring(0, -1 + FalseSymbolBunch.Length);

            /* Pick table to update */
            if (rbLive.Checked)
            {
                tableName = "TradeCoordinator";
            }
            else
            {
                tableName = "TradeCoordinator_Sim";
            }

            /* Construct SQL query */
            SQLqry[1] = $@"Update {tableName} set Active=1 WHERE Symbol IN ({TrueSymbolBunch} )";
            SQLqry[2] = $@"Update {tableName} set Active=0 WHERE Symbol IN ({FalseSymbolBunch} )";

            /* Iterate for True and False settings */
            for (int i = 1; i <= 2; i++)
            {
                using (var sqlConn = new SqlConnection(Properties.Settings.Default.AzureConnString))
                {
                    sqlConn.Open();
                    using (var sqlCmd = new SqlCommand(SQLqry[i], sqlConn))
                    {
                        /* Skip query if empty list of symbols */
                        int OpenParenLoc = SQLqry[i].IndexOf("(");
                        int ClosParenLoc = SQLqry[i].IndexOf(")");
                        int ListSize = ClosParenLoc - OpenParenLoc;

                        if (ListSize > 2)
                        {
                            sqlCmd.ExecuteNonQuery();
                        }
                    }
                }
            }

            /* Update FuturesXref table based on TC, TCsim */
            SQLupdate = $@"
UPDATE FuturesXref SET Active = 0

UPDATE FuturesXref SET Active = 1
FROM FuturesXref f
INNER JOIN MetatechServer.[metatech-db].dbo.TradeCoordinator  t
ON f.Symbol = t.Symbol
WHERE t.Active = 1

UPDATE FuturesXref SET Active = 1
FROM FuturesXref f
INNER JOIN MetatechServer.[metatech-db].dbo.TradeCoordinator_Sim  t
ON f.Symbol = t.Symbol
WHERE t.Active = 1";
            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            {
                sqlConn.Open();
                using (var sqlCmd = new SqlCommand(SQLupdate, sqlConn))
                {
                    sqlCmd.ExecuteNonQuery();
                }
            }

            /* Form colors revert to default */
            this.BackColor = Color.FromName("Control");
            this.Refresh();
        }

        void SetupControls() 
        {
            int index = 0;
            comboSymbolRoot.Items.Clear();
            System.Object[] ItemObject = new System.Object[100];

            /* Populate symbol root drop-down */
            foreach (DataRow dr in _FuturesValues.Rows) 
            {
                index = _FuturesValues.Rows.IndexOf(dr);
                string SymbolRoot = dr["SymbolRoot"].ToString();
                ItemObject[index] = SymbolRoot;
            }
            Array.Resize(ref ItemObject, 1 + index);
            comboSymbolRoot.Items.AddRange(ItemObject);
        }

        void GetSQLtables()
        { 
            /* Fetch SQL tables */
            _TradeCoordinator = DataHelpers.FetchTable("TradeCoordinator");
            _TradeCoordinator_Sim = DataHelpers.FetchTable("TradeCoordinator_Sim");
            _Symbols = DataHelpers.FetchTable("Symbols");
            _FuturesValues = DataHelpers.FetchTable("FuturesValues");
        }

        void GridRefresh(string SymRootLimiter = "")
        {            
            /* Data table for grid */
            _FuturesContractsTable.DefaultView.Sort = "SymRoot asc, Expiration asc";
            if (SymRootLimiter.Length > 0)
            {
                _FuturesContractsTable.DefaultView.RowFilter = $@"SymRoot = '{SymRootLimiter}'";
            }
            DataView dv = _FuturesContractsTable.DefaultView;
            _FuturesContractsSorted = dv.ToTable();
            DgvRollover.DataSource = _FuturesContractsSorted;
            DgvRollover.Refresh();
        }

        void PopulateExpirationGrid()
        {
            string SQLqry; 
            DataTable ExpLive = new DataTable();

            /* Dark background while working */
            Color SavedColor = DgvExpirTC.DefaultCellStyle.BackColor;
            DgvExpirTC.DefaultCellStyle.BackColor = Color.DarkGray;
            DgvExpirTC.Refresh();


            SQLqry = $@"
Select 
	'Live' as Caption,
 case 
	when FirstNotice IS NULL
		then DATEDIFF(day, GETDATE(), Symbols.Expiration) 
	when Expiration < FirstNotice 
		then DATEDIFF(day, GETDATE(), Symbols.Expiration) 
	else DATEDIFF(day, GETDATE(), Symbols.FirstNotice) 
		end
		as DTE,
	left(Sym, 8) as Symbol,
	left(REPLACE ( Sym, right(Sym,3), ''), 5) as [Sym Root],
	right(right(Sym,3),2) as Yr,
	left(MonthCode.MonthNum, 5) as [Mo Num],
	case	
		when FirstNotice IS NULL
			then Expiration
		when Expiration < FirstNotice 
			then Expiration
		else FirstNotice
		end as [Exit Date]
From Symbols
	left join MonthCode 
		on left(right(Sym,3),1) = MonthCode.Letter
	left join MetatechServer.[metatech-db].dbo.TradeCoordinator as t
		on Symbols.Sym = t.Symbol
where 
	Category = 'FUT' 
	and left(Sym,1)<>'@'
	and (t.Active > 0)

union all select
	'Sim' as Caption,
 case 
	when FirstNotice IS NULL
		then DATEDIFF(day, GETDATE(), Symbols.Expiration) 
	when Expiration < FirstNotice 
		then DATEDIFF(day, GETDATE(), Symbols.Expiration) 
	else DATEDIFF(day, GETDATE(), Symbols.FirstNotice) 
		end
		as DTE,
	left(Sym, 8) as Symbol,
	left(REPLACE ( Sym, right(Sym,3), ''), 5) as [Sym Root],
	right(right(Sym,3),2) as Yr,
	left(MonthCode.MonthNum, 5) as [Mo Num],
	case	
		when FirstNotice IS NULL
			then Expiration
		when Expiration < FirstNotice 
			then Expiration
		else FirstNotice
		end as [Exit Date]
From Symbols
	left join MonthCode 
		on left(right(Sym,3),1) = MonthCode.Letter
	left join MetatechServer.[metatech-db].dbo.TradeCoordinator_Sim as s
		on Symbols.Sym = s.Symbol
where 
	Category = 'FUT' 
	and left(Sym,1)<>'@'
	and (s.Active > 0)

order by Caption, [Exit Date]";

            using (var sqlConn = new SqlConnection(Properties.Settings.Default.TradingConnectionString))
            {
                sqlConn.Open();
                using (var sqlCmd = new SqlCommand(SQLqry, sqlConn))
                {
                    var myAdapter = new SqlDataAdapter(sqlCmd);
                    myAdapter.Fill(ExpLive);
                }
            }

            DgvExpirTC.DataSource = ExpLive;
            DgvExpirTC.DefaultCellStyle.BackColor = SavedColor;
            DgvExpirTC.Refresh();


            /* Grid setup */
            const int KolWidth = 90;
            foreach (DataGridViewColumn kol in DgvExpirTC.Columns)
            {
                kol.Width = KolWidth;
                kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
            }
            DgvExpirTC.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            DgvExpirTC.ColumnHeadersHeight = 75;
            DgvExpirTC.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            DgvExpirTC.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            DgvExpirTC.Columns[0].Width = 100;
            DgvExpirTC.Columns[2].Width = 135;
            DgvExpirTC.Columns[6].Width = 135;
        }

        async void PopulateRolloverGrid(string SymRootLimiter = "")
        {
            int ID = 0;
            string[] symbolsArray = new string[5000]; /* arbitrary large number */
            string symbol;
            DataTable QuoteData;

            /* Dark background while working */
            Color SavedColor = DgvRollover.DefaultCellStyle.BackColor;
            DgvRollover.DefaultCellStyle.BackColor = Color.DarkGray;
            DgvRollover.Refresh();


            /* Build Quote Table */
            QuoteData = new DataTable();
            QuoteData.Columns.Add("Id", typeof(long));
            QuoteData.Columns.Add("Symbol", typeof(string));
            QuoteData.Columns.Add("Volume", typeof(double));
            QuoteData.Columns.Add("OpenInterest", typeof(double));

            if (rbLive.Checked) 
            {
                _TC = _TradeCoordinator;
            }
            else
            {
                _TC = _TradeCoordinator_Sim;
            }

            /* Iterate thru futures symbols */
            foreach (DataRow TCrow in _TC.Rows)
            {
                symbol = TCrow["Symbol"].ToString().Trim();

                if (TCrow["AssetType"].ToString() == "Future" & !(symbol.Substring(0, 1) == "@"))
                {
                    symbolsArray[ID] = symbol;
                    ID += 1;
                }
            }
            Array.Resize(ref symbolsArray, ID);

            /* Fetch the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            IReadOnlyCollection<QuoteResponse> quotes = await _tradeStationApiClient.GetQuotesAsync(symbolsArray, authToken);

            /* Iterate thru quotes, add rex to table */
            foreach (QuoteResponse myQuote in quotes)
            {
                DataRow QRrow = QuoteData.NewRow();
                QRrow["Symbol"] = myQuote.Symbol.ToString();
                QRrow["Volume"] = Convert.ToDouble(myQuote.Volume);
                QRrow["OpenInterest"] = Convert.ToDouble(myQuote.DailyOpenInterest);
                QuoteData.Rows.Add(QRrow);
            }

            /* Combine data from tables Symbols, Quotes and TradeCoordinator */
            var FuturesContractsEnum = 
                from S in _Symbols.AsEnumerable()
                join Q in QuoteData.AsEnumerable() on (string)S["Sym"] equals (string)Q["Symbol"]
                join T in _TC.AsEnumerable() on (string)S["Sym"] equals (string)T["Symbol"]
                orderby S["Sym"], S["Expiration"]
                select new
                    {
                    Active = (bool)T["Active"],
                    Symbol = (string)S["Sym"],
                    DaysToExit = 0,
                    Expiration = S["Expiration"],
                    FirstNotice = S["FirstNotice"],
                    OpenInterest = (double)Q["OpenInterest"],
                    Volume = (double)Q["Volume"],
                    SymRoot = ((string)S["Sym"]).Substring(0, ((string)S["Sym"]).Length - 3)
                    };

            _FuturesContractsTable = FuturesContractsEnum.ToDataTable();

            /* Iterate table, calculate DaysToExit */
            foreach (DataRow dr in _FuturesContractsTable.Rows)
            {
                if ((dr["Expiration"] == DBNull.Value))
                {
                    dr["DaysToExit"] = 0;
                }
                else if ((dr["FirstNotice"] == DBNull.Value) & !(dr["Expiration"] == DBNull.Value))
                {
                    DateTime E = Convert.ToDateTime(dr["Expiration"]);
                    DateTime T = DateTime.Now;
                    dr["DaysToExit"] = (E - T).TotalDays;
                }
                else
                {
                    DateTime E = Convert.ToDateTime(dr["Expiration"]);
                    DateTime F = Convert.ToDateTime(dr["FirstNotice"]);
                    DateTime T = DateTime.Now;
                    dr["DaysToExit"] = Math.Min((E - T).TotalDays, (F - T).TotalDays);
                }
            }

            /* Grid setup */
            GridRefresh();
            DgvRollover.DataSource = _FuturesContractsSorted;

            const int KolWidth = 120;
            foreach (DataGridViewColumn kol in DgvRollover.Columns)
            {
                kol.Width = KolWidth;
                kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
            }
            DgvRollover.Columns[7].Visible = false;

            DgvRollover.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            DgvRollover.ColumnHeadersHeight = 75;
            DgvRollover.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            DgvRollover.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;

            DgvRollover.Columns[1].HeaderText = "Symbol";
            DgvRollover.Columns[2].HeaderText = "Days to Exit";
            DgvRollover.Columns[4].HeaderText = "First Notice";
            DgvRollover.Columns[5].HeaderText = "Open Interest";

            DgvRollover.Columns[3].Width = 160;
            DgvRollover.Columns[3].DefaultCellStyle.Format = "MM/dd/yyyy";
            DgvRollover.Columns[4].Width = 160;
            DgvRollover.Columns[4].DefaultCellStyle.Format = "MM/dd/yyyy";

            DgvRollover.Columns[5].DefaultCellStyle.Format = "N0";
            DgvRollover.Columns[5].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            DgvRollover.Columns[6].DefaultCellStyle.Format = "N0";
            DgvRollover.Columns[6].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            /* Revert to default color */
            DgvRollover.DefaultCellStyle.BackColor = SavedColor;
            DgvRollover.Refresh();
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
