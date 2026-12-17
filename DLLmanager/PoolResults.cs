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
using TradeStation.TradeLogic;
using System.Reflection;

namespace Optimization
{
    public partial class PoolResults : Form
    {
        public PoolResults()
        {
            InitializeComponent();
            FormSetup();
        }

        private void FormSetup() 
        {
            DataTable dt = DataHelpers.FetchTable("Symbols");
            DataView dv = new DataView(dt);
            dv.RowFilter = ("Pool > 0");
            DataTable poolValues = dv.ToTable(true, "Pool");
            dgvPool.DataSource = poolValues;
        }

        #region PooledSummary
        private void btnPooledSummary_Click(object sender, EventArgs e)
        {
            this.BackColor = Color.LightCyan;
            this.Refresh();
            Optimization.HomeForm.homeForm.AppLogEntry("start", "PooledSummary");

            MakePooledSummaryTable();
            
            this.BackColor = Color.FromName("Control");
            this.Refresh();
            Optimization.HomeForm.homeForm.AppLogEntry("ended", "PooledSummary");
            
            MessageBox.Show("Pooled Summary", "Done");
        }

        private static void MakePooledSummaryTable()
        {
            SqlCommand cmdPurge, cmdUpdate, cmdqry;
            SqlDataAdapter myAdapter;
            DateTime now = DateTime.Now;
            long myPoolnum = 0;

            TradeStation.TradeLogic.DLLops dLLops =
                new TradeStation.TradeLogic.DLLops(
                    Optimization.Properties.Settings.Default.TradingConnectionString,
                    Optimization.Properties.Settings.Default.AzureConnString);

            /* purge previous rex */
            SqlConnection conn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString);
            conn.Open();
            string qryPurge = $@"delete from PooledSummary";
            cmdPurge = new SqlCommand(qryPurge, conn);
            cmdPurge.ExecuteNonQuery();

            /* write value to Normalized gainloss column */
            string qryUpdate =
$@"
Update PoolBarCapture set 
Machine = '',
BarInterval = '',
GainOrLoss = round(GainOrLoss, 2),
NormGainLoss = 
CASE 
  WHEN Clos = 0 THEN  0
  WHEN Clos > 0 THEN  round(GainOrLoss * (100.000/Clos), 2)
end";
            cmdUpdate = new SqlCommand(qryUpdate, conn);
            cmdUpdate.CommandTimeout = 300; /* allow 5 minutes for very big table */
            cmdUpdate.ExecuteNonQuery();
            Optimization.HomeForm.homeForm.AppLogEntry("Normalized gain", "PooledSummary");



            /* Get full PoolBarCapture table from SQL */
            //DataTable PoolBarCapture = DataHelpers.FetchTable("PoolBarCapture");

            /* Get Pool number */
            string qryPool =
$@"select distinct Pool from PoolBarCapture";
            cmdqry = new SqlCommand(qryPool, conn);
            myAdapter = new SqlDataAdapter(cmdqry);
            DataTable tblPoolBarCapture = new DataTable();
            _ = myAdapter.Fill(tblPoolBarCapture);
            if (tblPoolBarCapture.Rows.Count > 0)
            {
                myPoolnum = Convert.ToInt32(tblPoolBarCapture.Rows[0]["Pool"]);
            }
            else
            {
                MessageBox.Show("No records found in PoolBarCapture", "ERROR - ending procedure", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            /* Get DataSetIndex numbers */
            string qryDSI = $@"
select distinct 
DataSetIndex 
from PoolBarCapture
order by DataSetIndex";
            cmdqry = new SqlCommand(qryDSI, conn);
            DataTable DSInums = new DataTable();
            myAdapter = new SqlDataAdapter(cmdqry);
            _ = myAdapter.Fill(DSInums);
            Optimization.HomeForm.homeForm.AppLogEntry("DSI records " + DSInums.Rows.Count.ToString() , "PooledSummary");


            /* Iterate thru DataSetIndex numbers */
            long myIndex;
            foreach (DataRow dr1 in DSInums.Rows)
            {
                myIndex = Convert.ToInt32(dr1["DataSetIndex"]);
                string qrySubset = $@"
select  
[Idx]
,[Machine]
,[Pool]
,'' as [Sym]
,[BarInterval]
,[DataSetIndex]
,[DLLCallCount]
,[myPositionQuant]
,[Clos]
,[GainOrLoss]
,[NormGainLoss]
from PoolBarCapture p
where DataSetIndex = {myIndex}
order by p.Sym, DLLCallCount";
                cmdqry = new SqlCommand(qrySubset, conn);
                DataTable PoolSubset = new DataTable();
                myAdapter = new SqlDataAdapter(cmdqry);
                _ = myAdapter.Fill(PoolSubset);

                /* Add pool column, get table ready for addition to sql */
                DataTable PartialSummary1 = dLLops.MakeSummaryFromBarCapture(PoolSubset, "NormGainLoss");
                PartialSummary1.Columns.Add("Id", typeof(long));
                PartialSummary1.Columns.Add("Pool", typeof(long));
                PartialSummary1.Columns.Add("LastUpdated", typeof(DateTime));
                foreach (DataRow drow in PartialSummary1.Rows)
                {
                    drow["Id"] = 0;
                    drow["Pool"] = myPoolnum;
                    drow["LastUpdated"] = now;
                }
                DataTable PartialSummary2 =
                    PartialSummary1.DefaultView.ToTable(false,
                    "Id", "Pool", "DataSetIndex", "RecCount", "TotalGainLoss", "ROIpct", "WinLossRatio", "StdDev", "WinCount", "LossCount", "LastUpdated");
                DataHelpers.Table2sql("PooledSummary", PartialSummary2, false);
            }


        }
        #endregion PooledSummary

        #region SummaryGrid
        private void SummaryGridSetup(long myPool)
        {
            string qry =
$@"SELECT 
left(DataSetIndex, 12) as [Data Set Index],
left(format(TradeCount, 'N0'), 12) as [Trade Count],
[GainOrLoss] as [Ttl Gain Loss],
round(GainOrLoss/TradeCount, 2) as [GnLs Per Trade],
round(StdDev, 4) as [Std Dev],
round(ROI, 1) as [ROI pct],
round(WinLossRatio, 3) as [Win Loss Ratio]
FROM PooledSummary
where
Pool = '{myPool.ToString()}'";

            Table2Grid(qry, dgvSummary, 160);
            dgvSummary.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvSummary.ColumnHeadersHeight = 75;
            dgvSummary.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;

            dgvSummary.Columns[2].DefaultCellStyle.Format = "N2";
            dgvSummary.Columns[2].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[3].DefaultCellStyle.Format = "N2";
            dgvSummary.Columns[3].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[4].DefaultCellStyle.Format = "N3";
            dgvSummary.Columns[4].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[5].DefaultCellStyle.Format = "N3";
            dgvSummary.Columns[5].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvSummary.Columns[6].DefaultCellStyle.Format = "N3";
            dgvSummary.Columns[6].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            /* initial display - Gain-Loss sort hi to low */
            dgvSummary.Columns[2].HeaderCell.SortGlyphDirection = System.Windows.Forms.SortOrder.Descending;
            dgvSummary.Sort(dgvSummary.Columns[2], ListSortDirection.Descending);
        }

        private static void Table2Grid(string qry, DataGridView dgv, int KolWidth)
        {
            SqlDataAdapter da;
            SqlCommand cmd;
            string connString = Optimization.Properties.Settings.Default.TradingConnectionString;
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

        private void dgvPool_SelectionChanged(object sender, EventArgs e)
        {
            FormCollection fc = Application.OpenForms;
            foreach (Form frm in fc)
            {
                if (frm.Name == "PoolResults")
                {
                    Pool2Grid();
                }
            }

        }

        private void Pool2Grid()
        {
            if (dgvPool.SelectedCells.Count > 0)
            {
                if (dgvPool.SelectedCells[0].ColumnIndex == 0)
                {
                    var z = dgvPool.SelectedCells[0].Value.ToString().Trim();
                    int myPool = Convert.ToInt32(z);

                    SummaryGridSetup(myPool);

                }
            }
        }
        #endregion SummaryGrid

        #region FilterButtons
        private void btnSetFilter_Click(object sender, EventArgs e)
        {
            Filtering("Set");
        }

        private void btnClearFilter_Click(object sender, EventArgs e)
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
                if (!Double.TryParse(comboWinLoss.Text, out Val))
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
        #endregion FilterButtons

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
