using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TradeStation.TradeLogic;

namespace Optimization
{
    public partial class CalcDevel : Form
    {
        public static double maxBuyingPowerDollars = 0;
        public static double currentBuyingPower = 0;
        public static double perCentOfMax = 0;
        public static int maxPosnDepth = 0;
        public static double currentPosnValue = 0;
        public static double newOrderDollarValue = 0;

        public CalcDevel()
        {
            InitializeComponent();
            MaxBuyingPower.Text = maxBuyingPowerDollars.ToString();
            CurentBuyingPower.Text = currentBuyingPower.ToString();
            PercentOfMaxBuyingPower.Text = perCentOfMax.ToString();
            MaxPositionDepth.Text = maxPosnDepth.ToString();
            CurrentPositionValue.Text = currentPosnValue.ToString();
        }

        private void DoCalc_Click(object sender, EventArgs e)
        {
            maxBuyingPowerDollars = Convert.ToDouble(MaxBuyingPower.Text);
            currentBuyingPower = Convert.ToDouble(CurentBuyingPower.Text);
            perCentOfMax = (.01) * Convert.ToDouble(PercentOfMaxBuyingPower.Text);
            maxPosnDepth = Convert.ToInt32(MaxPositionDepth.Text);
            currentPosnValue = Convert.ToDouble(CurrentPositionValue.Text);

            newOrderDollarValue = 
                MathHelpers.CalculateBuyingPower(
                maxBuyingPowerDollars
                , currentBuyingPower
                , perCentOfMax
                , currentPosnValue
                , maxPosnDepth                
                );

            NewOrderDollarVal.Text = newOrderDollarValue.ToString();
         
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
