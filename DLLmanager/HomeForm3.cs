using System;
using System.Windows.Forms;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using Optimization.Properties;
using System.Diagnostics;
using TradeStation.TradeLogic;

namespace Optimization
{

    partial class HomeForm
    {
        public string _SQLtempTableName;

        #region DataGridViews
        void InitGrids()
        {
            DgvSymbols2_GridSetup();
            DgvBarInterval2_GridSetup();
            DgvTrSettings2_GridSetup();


            foreach (DataGridViewColumn kol in dgvTrSettings2.Columns)
            {
                if (true)
                {
                    kol.Width = 150;
                    kol.SortMode = DataGridViewColumnSortMode.NotSortable;
                    kol.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    kol.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                    kol.HeaderCell.Style.Font = new Font("Calibri", 10.00F, FontStyle.Bold);
                    kol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
            }
        }

        private void DgvSymbols2_GridSetup()
        {
            string qry = $@"
SELECT [Idx], [tKey], [Sym]
FROM [Symbols]
ORDER BY cast([tKey] as int)
";
            Table2Grid(qry, dgvSymbols2, 150);
            dgvSymbols2.Columns[0].Visible = false;
            DataGridViewCheckBoxColumn ckCol = new DataGridViewCheckBoxColumn();
            ckCol.Width = 100;
            ckCol.HeaderText = "Chkd";
            dgvSymbols2.Columns.AddRange(ckCol);
        }

        private void DgvBarInterval2_GridSetup()
        {
            string qry = $@"
SELECT [Idx], [tKey], [BarInterval], [SkipBoundaries]
FROM [BarIntervals]
ORDER BY cast([tKey] as int)
";
            Table2Grid(qry, dgvBarInterval2, 150);
            dgvBarInterval2.Columns[0].Visible = false;
            dgvBarInterval2.Columns[3].Visible = false;
            DataGridViewCheckBoxColumn ckCol = new DataGridViewCheckBoxColumn();
            ckCol.Width = 100;
            ckCol.HeaderText = "Chkd";
            dgvBarInterval2.Columns.Add(ckCol);
        }

        private void DgvTrSettings2_GridSetup()
        {
            string qry = $@"
SELECT 
[Idx]
 ,[Symbol]
 ,[BarInterval]
 ,[tKey]
 ,[SliceSize]
 ,[LookBack]
 ,[LookAhead]
 ,[Prcentile]
 ,[DeltaThreshold]
 ,[BailFactor]
 ,[ExitFactor]
 ,[MaxPositions]
 ,[LossPause]
 ,[BlockConsecutive]
 ,[AfterLossPause]
 ,[RatioBuySel]
FROM [TrSettings]
ORDER BY
CASE WHEN ISNUMERIC(Symbol) = 0 THEN trim(Symbol) + trim(BarInterval) + trim(tkey) END ASC,
CASE WHEN ISNUMERIC(Symbol) = 1 THEN Idx END ASC
";
            Table2Grid(qry, dgvTrSettings2, 150, Properties.Settings.Default.AzureConnString);
            dgvTrSettings2.Columns[0].Visible = false;
            dgvTrSettings2.Columns[2].HeaderText = "Bar Interval";
            dgvTrSettings2.Columns[8].HeaderText = "Delta Threshold";
            dgvTrSettings2.Columns[11].HeaderText = "Max Positions";
            dgvTrSettings2.Columns[12].Visible = false;
            dgvTrSettings2.Columns[13].Visible = false;
            dgvTrSettings2.Columns[14].Visible = false;
            dgvTrSettings2.Columns[15].Visible = false;
        }

        private void DgvSymbols2_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            var dataRow = dgvSymbols2.Rows[e.RowIndex];
            var Idx = Convert.ToInt32(dataRow.Cells["Idx"].Value);
            var tKey = dataRow.Cells["tKey"].Value.ToString();
            var Sym = dataRow.Cells["Sym"].Value.ToString();
            string qryUpdate = $@"
update Symbols set 
tkey = '{tKey}',
Sym = '{Sym}'
where Idx = {Idx}";
            MyUpdate(qryUpdate);
        }

        private void DgvBarInterval2_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            var dataRow = dgvBarInterval2.Rows[e.RowIndex];
            var Idx = Convert.ToInt32(dataRow.Cells["Idx"].Value);
            var tKey = dataRow.Cells["tKey"].Value.ToString();
            var BarInterval = dataRow.Cells["BarInterval"].Value.ToString();
            string qryUpdate = $@"
update BarIntervals set 
tkey = '{tKey}',
BarInterval = '{BarInterval}'
where Idx = {Idx}";
            MyUpdate(qryUpdate);
        }

        private void DgvTrSettings2_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) 
            {
                var dataRow = dgvTrSettings2.Rows[e.RowIndex];
                var Idx = Convert.ToInt32(dataRow.Cells["Idx"].Value);
                var Symbol = dataRow.Cells["Symbol"].Value.ToString();
                var BarInterval = dataRow.Cells["BarInterval"].Value.ToString();
                var tKey = dataRow.Cells["tKey"].Value.ToString();
                var SliceSize = Convert.ToInt32(dataRow.Cells["SliceSize"].Value);
                var LookBack = Convert.ToInt32(dataRow.Cells["LookBack"].Value);
                var LookAhead = Convert.ToInt32(dataRow.Cells["LookAhead"].Value);
                var Prcentile = Convert.ToInt32(dataRow.Cells["Prcentile"].Value);
                var DeltaThreshold = Convert.ToDouble(dataRow.Cells["DeltaThreshold"].Value);
                var BailFactor = Convert.ToDouble(dataRow.Cells["BailFactor"].Value);
                var ExitFactor = Convert.ToDouble(dataRow.Cells["ExitFactor"].Value);
                var MaxPositions = Convert.ToDouble(dataRow.Cells["MaxPositions"].Value);

                string qryUpdate = $@"
update TrSettings set 
Symbol = '{Symbol}',
BarInterval = '{BarInterval}',
tkey = '{tKey}',
SliceSize = {SliceSize},
LookBack = {LookBack},
LookAhead = {LookAhead},
Prcentile = {Prcentile},
DeltaThreshold = {DeltaThreshold},
BailFactor = {BailFactor},
ExitFactor = {ExitFactor},
MaxPositions = {MaxPositions}
where Idx = {Idx}";
                MyUpdate(qryUpdate, Properties.Settings.Default.AzureConnString);
            }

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

            dgv.DataSource = dt;
            dgv.Refresh();
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.EnableHeadersVisualStyles = false;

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

        public static void MyUpdate(string qryUpdate, string CnxString = "default")
        {
            if (CnxString == "default") 
            {
                CnxString = Properties.Settings.Default.TradingConnectionString;
            }

            SqlDataAdapter da;
            SqlConnection conn = new SqlConnection(CnxString);
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            conn.Open();
            da = new SqlDataAdapter(cmdUpdate);
            da.UpdateCommand = cmdUpdate;
            da.UpdateCommand.ExecuteNonQuery();

            /* cleanup */
            da?.Dispose();
            conn?.Close();
        }
        #endregion DataGridViews

        #region OtherHomeForm
        public void ManifestManagerForm() 
        {
            Optimization.Data_Management.ManifestManager MM = new Optimization.Data_Management.ManifestManager();
            MM.Show();
        }

        void RunBatchMode(string tKey) 
        {
            string qryUpdate, qryDelete, Symbol;
            Random rnd = new Random();


            /* Create temp table, copy of TrSettings   */
            _SQLtempTableName = "_Temp_" + DateTime.Now.Ticks.ToString() + rnd.Next().ToString();
            string qryCopy = $@"
select * 
into {_SQLtempTableName}  
from MetatechServer.[metatech-db].dbo.TrSettings
";
            HomeForm.MyUpdate(qryCopy);


            /* update Manifest start */
            qryUpdate = $@"
update Manifest
set StartFlag = 1, Started =  GETDATE()
where tKey = '{tKey}'
";
            HomeForm.MyUpdate(qryUpdate);


            /* Update tKey value in TrSettings */
            qryUpdate = $@"
 update dbo.{_SQLtempTableName}
 set Symbol = '{tKey}'
 where tKey = 'Start'

 update dbo.{_SQLtempTableName}
 set Symbol = '{tKey}'
 where tKey = 'Target'";
            HomeForm.MyUpdate(qryUpdate);


            /* Purge previous records */
            Symbol = GetSym(tKey);
            qryDelete = $@"
delete from OptimLoop
where Symbol = '{Symbol}'";
            HomeForm.MyUpdate(qryDelete);

            String ThisSym = GetSym(tKey);
            PurgePreviousRex(ThisSym);


            /* Optimization */
            btnSerialLoop.PerformClick();


            /* update Manifest finish */
            qryUpdate = $@"
update Manifest
set FinishFlag = 1, Finished =  GETDATE()
where tKey = '{tKey}'
";
            HomeForm.MyUpdate(qryUpdate);


            /* Drop temp table */
            string qryDrop = $@"
drop table {_SQLtempTableName}  
";
            HomeForm.MyUpdate(qryDrop);

            this.Close();
        }

        #endregion 

    }
}