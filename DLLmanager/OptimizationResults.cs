using Optimization.Properties; 
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Optimization
{
    public partial class OptimizationResults : Form
    {
        public OptimizationResults optimizationResults;
        string Symbol = "none";
        string Machine = "none";
        string DateSetIndexList = "-1";
        const string BarInterval = "01 day";
        int intSym = 0;

        public OptimizationResults()
        {
            optimizationResults = this;
            InitializeComponent();
            SymbolGridSetup();
            MachineGridSetup();
            SummaryGridSetup("none","none");
            OptimLoopGridSetup(0);
            SavedRowsGridSetup();
            SettingsSavedGridSetup();
        }

        #region DataGridViews /* ======================================================= */
        private void OptimLoopGridSetup(long Idx)
        {
            string qry = $@"
SELECT Pkey, Machine, Idx, TimeStamp as [Time Stamp], Symbol, 
barInterval, sliceSize, lookBack, lookAhead, 
Prcentile, deltaThreshold as [delta Threshold], 
BailFactor as [Bail Factor], ExitFactor as [Exit Factor], 
MaxPositions as [Max Positions]
FROM Trading.dbo.OptimLoop
where Machine = '{Machine}' and Symbol = '{Symbol}' and BarInterval = '{BarInterval}' and Idx = {Idx}
order by Idx
";
            Table2Grid(qry, dgvOptimLoop, 140);
            dgvOptimLoop.Columns[0].Visible = false;
            dgvOptimLoop.Columns[3].Width = 250;
            dgvOptimLoop.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvOptimLoop.ColumnHeadersHeight = 75;
            dgvOptimLoop.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;

            /* newest record to top */
            dgvOptimLoop.Columns[3].HeaderCell.SortGlyphDirection = System.Windows.Forms.SortOrder.Descending;
            dgvOptimLoop.Sort(dgvOptimLoop.Columns[3], ListSortDirection.Descending);

        }

        private void SavedRowsGridSetup() 
        {
            string qry =
           $@"SELECT 
Machine,
trim(Sym) as Sym,
trim(BarInterval) as [Bar Interval],
left(DataSetIndex, 12) as [Data Set Index],
left(format(RecCount, 'N0'), 12) as [Trade Count],
[TotalGainLoss] as [Ttl Gain Loss],
round(TotalGainLoss/RecCount, 2) as [GnLs Per Trade],
round(StdDev, 4) as [Std Dev],
round(ROIpct, 1) as [ROI pct],
round(WinLossRatio, 3) as [Win Loss Ratio]
FROM Summary
where
DataSetIndex in ( {DateSetIndexList} )
and Machine = '{Machine.Trim()}'
and Sym = '{Symbol.Trim()}'
and BarInterval = '{BarInterval.Trim()}'";

            Table2Grid(qry, dgvSaved, 160);
            dgvSaved.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvSaved.ColumnHeadersHeight = 75;
            dgvSaved.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;

            dgvSaved.Columns[0].Visible = false;
            dgvSaved.Columns[1].Visible = false;
            dgvSaved.Columns[2].Visible = false;

            dgvSaved.Columns[5].DefaultCellStyle.Format = "N2";
            dgvSaved.Columns[5].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSaved.Columns[6].DefaultCellStyle.Format = "N2";
            dgvSaved.Columns[6].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSaved.Columns[7].DefaultCellStyle.Format = "N3";
            dgvSaved.Columns[7].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSaved.Columns[8].DefaultCellStyle.Format = "N1";
            dgvSaved.Columns[8].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSaved.Columns[9].DefaultCellStyle.Format = "N3";
            dgvSaved.Columns[9].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void SettingsSavedGridSetup() 
        {
            string qry = $@"
SELECT 
[Idx]
,[Machine]
,[TimeStamp] as [Time Stamp]
,[Symbol]
,[BarInterval] as [Bar Interval]
,[tKey]
,[SliceSize] as [Slice Size]
,[LookBack] as [Look Back]
,[LookAhead] as [Look Ahead]
,[Prcentile]
,[DeltaThreshold] as [Delta Threshold]
,[BailFactor] as [Bail Factor]
,[ExitFactor] as [Exit Factor]
,[MaxPositions] as [Max Positions]
FROM TrSetSaved
where TimeStamp = 
(select top 1 [TimeStamp]
from [TrSetSaved]
where (cast (Symbol as int)) = {intSym.ToString()}
order by [TimeStamp] desc, Idx asc);
";

            //where Machine = '{Machine}' and Symbol = '{Symbol}' and BarInterval = '{BarInterval}' 
            //order by TimeStamp Desc
            Table2Grid(qry, dgvSetSaved, 140, Settings.Default.AzureConnString);
            dgvSetSaved.Columns[2].Width = 200;
            dgvSetSaved.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvSetSaved.ColumnHeadersHeight = 75;
            dgvSetSaved.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        }

        private void SymbolGridSetup()
        {
            string qry = $@"
SELECT 
cast(tKey as int) as Idx, trim([Sym]) as Sym
FROM [Trading].[dbo].[Symbols]
order by Sym, cast(tKey as int)
";
            Table2Grid(qry, dgvSymbol, 130);
        }

        private void MachineGridSetup()
        {
            string qry = $@"
SELECT 
cast(Id as int) as Id, trim([Machine]) as Machine
FROM [Trading].[dbo].[Machine]
order by Machine
";
            Table2Grid(qry, dgvMachine, 100);
            dgvMachine.Columns[0].Width = 100;
            dgvMachine.Columns[1].Width = 200;
        }

        private void SummaryGridSetup(string Symbol, string Machine) 
        {
            string qry =
$@"SELECT 
Machine,
trim(Sym) as Sym,
trim(BarInterval) as [Bar Interval],
left(DataSetIndex, 12) as [Data Set Index],
RecCount as [Trade Count],
[TotalGainLoss] as [Ttl Gain Loss],
round(TotalGainLoss/RecCount, 2) as [GnLs Per Trade],
round(StdDev, 4) as [Std Dev],
round(ROIpct, 1) as [ROI pct],
round(WinLossRatio, 3) as [Win Loss Ratio]
FROM Summary
where
Machine = '{Machine.Trim()}'
and Sym = '{Symbol.Trim()}'
and BarInterval = '{BarInterval.Trim()}'";

            //left(format(RecCount, 'N0'), 12) as [Trade Count],

            Table2Grid(qry, dgvSummary, 160);
            dgvSummary.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvSummary.ColumnHeadersHeight = 75;
            dgvSummary.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
          
            dgvSummary.Columns[0].Visible = false;
            dgvSummary.Columns[1].Visible = false;
            dgvSummary.Columns[2].Visible = false;

            dgvSummary.Columns[4].DefaultCellStyle.Format = "N0";
            dgvSummary.Columns[4].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgvSummary.Columns[5].DefaultCellStyle.Format = "N2";
            dgvSummary.Columns[5].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[6].DefaultCellStyle.Format = "N2";
            dgvSummary.Columns[6].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[7].DefaultCellStyle.Format = "N3";
            dgvSummary.Columns[7].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[8].DefaultCellStyle.Format = "N1";
            dgvSummary.Columns[8].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[9].DefaultCellStyle.Format = "N3";
            dgvSummary.Columns[9].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            /* initial display - Gain-Loss sort hi to low */
            dgvSummary.Columns[5].HeaderCell.SortGlyphDirection = System.Windows.Forms.SortOrder.Descending;
            dgvSummary.Sort(dgvSummary.Columns[5], ListSortDirection.Descending);
        }

        private void RefreshSummary()
        {
            bool GotSymbol = false;
            bool GotMachine = false;
            comboWinLoss.SelectedIndex = -1;
            comboWinLoss.Text = "";

            if (dgvSymbol.SelectedCells.Count > 0)
            {
                if (dgvSymbol.SelectedCells[0].ColumnIndex == 1)
                {
                    var sym = dgvSymbol.SelectedCells[0].Value.ToString().Trim();
                    Symbol = sym.ToString();
                    GotSymbol = true;
                    int RowIndex = Convert.ToInt32(dgvSymbol.SelectedCells[0].RowIndex);
                    DataGridViewRow ro = dgvSymbol.Rows[RowIndex];
                    intSym = Convert.ToInt32(ro.Cells[0].Value);
                    SettingsSavedGridSetup();
                }
            }

            if (dgvMachine.SelectedCells.Count > 0)
            {
                if (dgvMachine.SelectedCells[0].ColumnIndex == 1)
                {
                    var m = dgvMachine.SelectedCells[0].Value.ToString().Trim();
                    Machine = m.ToString();
                    GotMachine = true;
                }
            }

            if (GotSymbol && GotMachine)
            {
                SummaryGridSetup(Symbol, Machine);
                DateSetIndexList = "-1";
                SavedRowsGridSetup();
            }
        }

        public static void Table2Grid(string qry, DataGridView dgv, int KolWidth, string connString = "local")
        {
            if (connString == "local") 
            {
                connString = Settings.Default.TradingConnectionString;
            }

            SqlDataAdapter da;
            SqlCommand cmd;
            DataTable dt = new DataTable();
            SqlConnection conn = new SqlConnection(connString);
            conn.Open();
            cmd = new SqlCommand(qry, conn);
            da = new SqlDataAdapter(cmd);
            da.SelectCommand = cmd;
            da.Fill(dt);
            dgv.DataSource = dt;
            dgv.Refresh();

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

        private void Symbol_SelectionChanged(object sender, EventArgs e)
        {
            RefreshSummary();
        }

        private void Machine_SelectionChanged(object sender, EventArgs e)
        {
            RefreshSummary();
        }

        private void DgvSaved_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvSaved.SelectedCells.Count > 0)
            {
                if (dgvSaved.SelectedCells[0].ColumnIndex != 3)
                {
                    int Ro = dgvSaved.SelectedCells[0].RowIndex;
                    dgvSaved.Rows[Ro].Cells[3].Selected = true;
                }
            }

            if (dgvSaved.SelectedCells.Count == 1)
            {
                var v = dgvSaved.SelectedCells[0].Value;
                var i = Convert.ToInt32(v);
                OptimLoopGridSetup(i);
            }
        }

        private void DgvSummary_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvSummary.SelectedCells.Count > 0)
            {
                if (dgvSummary.SelectedCells[0].ColumnIndex == 3)
                {
                    /* nothing to do */
                }
                else
                {
                    int Ro = dgvSummary.SelectedCells[0].RowIndex;
                    dgvSummary.Rows[Ro].Cells[3].Selected = true;
                }
            }

            if (dgvSummary.SelectedCells.Count == 1)
            {
                var v = dgvSummary.SelectedCells[0].Value;
                var i = Convert.ToInt32(v);
                OptimLoopGridSetup(i);
            }

        }
        #endregion

        #region Save Results /* ======================================================= */
        private void BtnUpdateSettings_Click(object sender, EventArgs e)
        {
            if (dgvOptimLoop.SelectedRows.Count == 1)
            {
                this.BackColor = Color.LightCyan;
                this.Refresh();

                /* values from OptimLoop */
                var OptimLoopRow = dgvOptimLoop.SelectedRows[0];
                long intPkey = Convert.ToInt64(OptimLoopRow.Cells[0].Value);  //pKey
                long TimedExitDays = Convert.ToInt64(OptimLoopRow.Cells[8].Value);  // lookahead
                long MaxPositionDepth = Convert.ToInt64(OptimLoopRow.Cells[13].Value);  // MaxPos

                /* values from Summary */
                var summaryCell = dgvSummary.SelectedCells[0];
                int rowNum = summaryCell.RowIndex;
                DataGridViewRow dgvRow = dgvSummary.Rows[rowNum];
                double ROIpct = Convert.ToDouble(dgvRow.Cells[8].Value);

                TrSettings_Update(intPkey);
                TradeCoordinator_Update("TradeCoordinator", Symbol, ROIpct, MaxPositionDepth, TimedExitDays);
                TradeCoordinator_Update("TradeCoordinator_Sim", Symbol, ROIpct, MaxPositionDepth, TimedExitDays);

                this.BackColor = Color.FromName("Control");
                this.Refresh();
            }
            else 
            {
                MessageBox.Show("One record selection required.  Try again."  , "ERROR");
            }
        }

        public void TrSettings_Update(long Pkey) 
        {
            DataRow dr;
            string Sym = "";
            long sliceSize = 0;
            long lookBack = 0;
            long lookAhead = 0;
            long Prcentile = 0;
            double deltaThreshold = 0;
            double BailFactor = 0;
            double ExitFactor = 0;
            long MaxPositions = 0;

            /* Get values from OptimLoop */
            string qry = $@"
Select * from OptimLoop where Pkey = {Pkey.ToString()}
";
            SqlDataAdapter da;
            SqlCommand cmd;
            string connString = Settings.Default.TradingConnectionString;
            DataTable dt = new DataTable();
            SqlConnection conn = new SqlConnection(connString);
            conn.Open();

            cmd = new SqlCommand(qry, conn);
            da = new SqlDataAdapter(cmd);
            da.SelectCommand = cmd;
            da.Fill(dt);

            if (dt.Rows.Count == 1)
            {
                dr = dt.Rows[0];
                Sym = dr["Symbol"].ToString().Trim();
                sliceSize = Convert.ToInt64(dr["sliceSize"]);
                lookBack = Convert.ToInt64(dr["lookBack"]);
                lookAhead = Convert.ToInt64(dr["lookAhead"]);
                Prcentile = Convert.ToInt64(dr["Prcentile"]);
                deltaThreshold = Convert.ToDouble(dr["deltaThreshold"]);
                BailFactor = Convert.ToDouble(dr["BailFactor"]);
                ExitFactor = Convert.ToDouble(dr["ExitFactor"]);
                MaxPositions = Convert.ToInt64(dr["MaxPositions"]);
            }
            else 
            {
                MessageBox.Show("Failure to retrieve one record from OptimLoop", "ERROR",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            /* Write values to Azure table  TrSettings */
            string qryUpdate = $@"
update TrSettings set 
sliceSize = {sliceSize}, 
lookBack = {lookBack}, 
lookAhead = {lookAhead}, 
Prcentile = {Prcentile}, 
deltaThreshold = {deltaThreshold}, 
BailFactor = {BailFactor}, 
ExitFactor = {ExitFactor}, 
MaxPositions = {MaxPositions} 
where Symbol = '{Sym}' 
and BarInterval = '{BarInterval}' 
and tKey = 'Live'
";
            connString = Settings.Default.AzureConnString;
            conn = new SqlConnection(connString);
            conn.Open();
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            da.UpdateCommand = cmdUpdate;
            da.UpdateCommand.ExecuteNonQuery();
        }
        
        public void TradeCoordinator_Update(string tableName, string Sym, double ROIpct, long MaxPositionDepth, long TimedExitDays)
        {
 
            string qryUpdate = $@"
update {tableName} set
MaxPositionDepth = {MaxPositionDepth},
TimedExitDays = {TimedExitDays}
where Symbol = '{Sym.Trim()}'
";
//ROIpercent = {ROIpct},  // this feature disabled 10/27/2020
            string connString = Settings.Default.AzureConnString;
            SqlConnection conn = new SqlConnection(connString);
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            SqlDataAdapter da = new SqlDataAdapter(cmdUpdate);
            conn.Open();
            da.UpdateCommand = cmdUpdate;
            da.UpdateCommand.ExecuteNonQuery();
        }

        #endregion

        #region FilterAndSaveButtons
        private void BtnSetFilter_Click(object sender, EventArgs e)
        {
            Filtering("Set");
        }

        private void BtnClearFilter_Click(object sender, EventArgs e)
        {
            Filtering("Clear");
        }

        private void Filtering(string WhatToDo)
        {
            DataView dv;
            double Val;

            if (dgvSummary.DataSource.GetType().ToString() == "System.Data.DataTable")
            {
                DataTable dt = (DataTable)dgvSummary.DataSource;
                dv = dt.DefaultView;
            }
            else
            {
                dv = (DataView)dgvSummary.DataSource;
            }

            if (WhatToDo == "Set")
            {
                if (! Double.TryParse(comboWinLoss.Text, out Val))
                { Val = 0; }
                
                dv.RowFilter = $@" [Win Loss Ratio] >= {Val.ToString()} ";
            }

            if (WhatToDo == "Clear")
            {
                dv.RowFilter = "";
            }

            dgvSummary.DataSource = dv;
            dgvSummary.Refresh();
        }

        private void BtnSaveRow_Click(object sender, EventArgs e)
        {
            string a = dgvSummary.SelectedCells[0].Value.ToString();
            DateSetIndexList += ", " + a ;
            SavedRowsGridSetup();
        }

        #endregion FilterAndSaveButtons

        #region Close_and_Sort
        private void OptimizationResults_FormClosing(object sender, FormClosingEventArgs e)
        {

            //DialogResult dialogResult = MessageBox.Show("Re-sort TradeCoordinator symbol records?", "FORM CLOSING", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            //if (dialogResult == DialogResult.Yes)
            //{
            //    this.BackColor = Color.LightCyan;
            //    this.Refresh();
            //    TradeCoordinator_Opportunity_Sort("TradeCoordinator");
            //    TradeCoordinator_Opportunity_Sort("TradeCoordinator_Sim");
            //    this.BackColor = Color.FromName("Control");
            //    this.Refresh();
            //}
            //else if (dialogResult == DialogResult.No)
            //{
            //    /* do nothing */
            //}
        }

        public void TradeCoordinator_Opportunity_Sort(string tableName)
        {
            int OppNum = 0;
            string Sym;
            string qryUpdate;
            SqlCommand cmdUpdate;

            /* get current TradeCoordinator values, sorted */
            string qry = $@"
Select 
Symbol, ROIPercent 
from {tableName}  
order by ROIPercent desc, Symbol asc
";
            SqlDataAdapter da;
            SqlCommand cmd;
            string connString = Settings.Default.AzureConnString;
            DataTable dt = new DataTable();
            SqlConnection conn = new SqlConnection(connString);
            conn.Open();
            cmd = new SqlCommand(qry, conn);
            da = new SqlDataAdapter(cmd);
            da.SelectCommand = cmd;
            da.Fill(dt);

            /* clear out previous Opportunity values */
            qryUpdate = $@"
update {tableName} set Opportunity = null";
            cmdUpdate = new SqlCommand(qryUpdate, conn);
            da = new SqlDataAdapter(cmdUpdate);
            da.UpdateCommand = cmdUpdate;
            da.UpdateCommand.ExecuteNonQuery();

            /* update all records in TradeCoordinator with concatenated query */
            qryUpdate = "";

            foreach (DataRow dr in dt.Rows)
            {
                OppNum += 1;
                Sym = dr["Symbol"].ToString().Trim();
                qryUpdate += $@"
update {tableName} set 
Opportunity = {OppNum} 
where Symbol = '{Sym}'; 
";
            }
            cmdUpdate = new SqlCommand(qryUpdate, conn);
            da = new SqlDataAdapter(cmdUpdate);
            da.UpdateCommand = cmdUpdate;
            da.UpdateCommand.ExecuteNonQuery();

        }
        #endregion Close_and_Sort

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
