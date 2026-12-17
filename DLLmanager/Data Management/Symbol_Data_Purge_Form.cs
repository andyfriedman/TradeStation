using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Data.Common;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Optimization.DataManagement
{
    public partial class Symbol_Data : Form
    {
        public Symbol_Data()
        {
            InitializeComponent();
            DgvSymbols2_GridSetup();
            DgvTables_GridSetup();
        }

        #region Grids
        void DgvTables_GridSetup() 
        {
            DataTable SQLtables = new DataTable();
            SQLtables.Columns.Add("TableName", typeof(string));
            SQLtables.Columns.Add("FieldName", typeof(string));
            SQLtables.Rows.Add("PoolBarCapture", "Sym");
            SQLtables.Rows.Add("OptimLoop", "Symbol");
            SQLtables.Rows.Add("Summary", "Sym");
            SQLtables.Rows.Add("Barcapture", "Sym");
            //SQLtables.Rows.Add("PooledSummary"); no symbol field, should be based on pool number
            dgvTables.DataSource = SQLtables;

            DataGridViewCheckBoxColumn ckCol = new DataGridViewCheckBoxColumn();
            ckCol.Width = 100;
            ckCol.HeaderText = "Chkd";
            dgvTables.Columns.AddRange(ckCol);

            dgvTables.Columns[0].Width = 300;
            dgvTables.Columns[0].ReadOnly = true;
            dgvTables.Columns[1].Visible = false;
            dgvTables.DefaultCellStyle.Font =
                    new Font(dgvTables.DefaultCellStyle.Font.ToString(), 9.75F, FontStyle.Regular);

            foreach (DataGridViewColumn kol in dgvTables.Columns) 
            {
                kol.HeaderCell.Style.Font =
                    new Font(dgvTables.DefaultCellStyle.Font.ToString(), 9.75F, FontStyle.Bold);
            }
        }

        void DgvSymbols2_GridSetup()
        {
            string qry = $@"
SELECT [Idx], [tKey], [Sym]
FROM [Symbols]
ORDER BY cast([tKey] as int)
";
            HomeForm.homeForm.Table2Grid(qry, dgvSymbols2, 150);
            dgvSymbols2.Columns[0].Visible = false;
            DataGridViewCheckBoxColumn ckCol = new DataGridViewCheckBoxColumn();
            ckCol.Width = 100;
            ckCol.HeaderText = "Chkd";
            ckCol.HeaderCell.Style.Font = 
                new Font(dgvSymbols2.DefaultCellStyle.Font.ToString(), 9.75F, FontStyle.Bold);
            dgvSymbols2.Columns.AddRange(ckCol);
        }

        void DgvSymbols2_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            var dataRow = dgvSymbols2.Rows[e.RowIndex];
            var Idx = Convert.ToInt32(dataRow.Cells["Idx"].Value);
            var tKey = dataRow.Cells["tKey"].Value.ToString().PadLeft(3, '0');
            var Sym = dataRow.Cells["Sym"].Value.ToString();
            string qryUpdate = $@"
update Symbols set 
tkey = '{tKey.PadLeft(3, '0')}',
Sym = '{Sym}'
where Idx = {Idx}";
            HomeForm.MyUpdate(qryUpdate);

        }
        #endregion Grids

        #region Buttons
        private void Check_All_On_Click(object sender, EventArgs e)
        {
            foreach (DataGridViewRow dr in dgvSymbols2.Rows)
            {
                dr.Cells[0].Value = true;
             
            }
        }

        private void Check_All_Off_Click(object sender, EventArgs e)
        {
            foreach (DataGridViewRow dr in dgvSymbols2.Rows)
            {
                dr.Cells[0].Value = false;

            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            DeleteRex();
        }
        #endregion Buttons

        #region DataMgmt
        void DeleteRex()
        {
            int SymbolCount = 0;
            long rowCount = 0;
            string SymbolCollection = "";
            string[] SQLcmd = new string[64];
            var tableNames = new List<string>();
            var colNames = new List<string>();
            SqlCommand cmdPurge;

            /* get bunch of symbols */
            foreach (DataGridViewRow dr in dgvSymbols2.Rows)
            {
                if ((dr.Cells[0].Value ?? false).ToString().ToLower().Trim() == "true")
                {
                    SymbolCount += 1;
                    SymbolCollection += $@"'" + (dr.Cells[3].Value.ToString().Trim()) + $@"',";
                }
            }

            if (SymbolCount == 0)
            {
                _ = MessageBox.Show("No symbol selected.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            else 
            {
                SymbolCollection = SymbolCollection.Substring(0, -1 + SymbolCollection.Length);
            }


            /* get collection of tablenames, column names */
            foreach (DataGridViewRow dr in  dgvTables.Rows)
            {
                if ((dr.Cells[0].Value ?? false).ToString().ToLower().Trim() == "true")
                {
                    tableNames.Add((dr.Cells[1].Value.ToString().Trim()));
                    colNames.Add((dr.Cells[2].Value.ToString().Trim()));
                }
            }

            if (tableNames.Count == 0)
            {
                _ = MessageBox.Show("No table names selected.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }


            /* construct SQL command strings  */
            this.BackColor = Color.LightCyan;
            this.Refresh();
            
            for (int i = 1; i <= tableNames.Count; i++)   /* 1-based array */
            {
                SQLcmd[i] = $@"DELETE FROM {tableNames[i-1]} WHERE {colNames[i - 1]} IN ({SymbolCollection})";

                SqlConnection conn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString);
                conn.Open();
                cmdPurge = new SqlCommand(SQLcmd[i], conn);
                cmdPurge.CommandTimeout = 300; /* allow 5 minutes for very big table */
                rowCount += cmdPurge.ExecuteNonQuery();
            }

            this.BackColor = Color.FromName("Control");
            this.Refresh();
            MessageBox.Show("Total number of rows deleted = " + rowCount.ToString("N0") , "Done", MessageBoxButtons.OK);
        }
        #endregion DataMgmt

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
