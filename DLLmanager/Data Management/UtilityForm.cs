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
    public partial class UtilityForm : Form
    {
        public UtilityForm()
        {
            InitializeComponent();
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

        public void ButtonCloseShow(bool viz)
        {
            if (viz) { btnClose.Visible = true; }
            else { btnClose.Visible = false; }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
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
