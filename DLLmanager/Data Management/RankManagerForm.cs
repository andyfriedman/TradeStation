using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Optimization.Data_Management
{
    public partial class RankManagerForm : Form
    {
        public static RankManagerForm rankManagerForm;
        
        public RankManagerForm()
        {
            InitializeComponent();
            rankManagerForm = this;
            WeightsGridSetup();
            Label1text = "";
        }

        public string Label1text
        {
            get
            {
                return this.label1.Text;
            }
            set
            {
                this.label1.Text = value;
                this.label1.Refresh();
                this.Refresh();
            }
        }

        private void WeightsGridSetup()
        {
            string qry = $@"
SELECT 
[ID],
[Description],
[Value]
FROM [Trading].[dbo].[RankingValues]
order by ID
";
            Optimization.OptimizationResults.Table2Grid(qry, dgvWeights, 100);
            dgvWeights.Columns[0].Visible = false;
            dgvWeights.Columns[1].Width = 325;
            dgvWeights.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgvWeights.Columns[1].ReadOnly = true;
            dgvWeights.Columns[2].Width = 100;
            dgvWeights.Columns[2].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void GoButton_Click(object sender, EventArgs e)
        {
            OptimRanking.OptimRank o = new OptimRanking.OptimRank();
            o.RankMangerForm_GoButton();
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        public void ButtonCloseShow(bool viz)
        {
            if (viz) { btnClose.Visible = true; }
            else { btnClose.Visible = false; }
        }

        private void dgvWeights_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            var dataRow = dgvWeights.Rows[e.RowIndex];
            var ID = Convert.ToInt32(dataRow.Cells["ID"].Value);
            var Value = Convert.ToDouble(dataRow.Cells["Value"].Value);
            string qryUpdate = $@"
update RankingValues set 
Value = '{Value}'
where ID = {ID}";
            Optimization.HomeForm.MyUpdate(qryUpdate);
        }

        private void SuperRank_Click(object sender, EventArgs e)
        {
            var sup = new OptimRanking.SuperOptimRanking();
            sup.SuperRank();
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
