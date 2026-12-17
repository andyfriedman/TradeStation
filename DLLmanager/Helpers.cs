using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Media;
using System.Diagnostics;
using TradeStation.TradeLogic;


namespace Optimization
{
    public partial class HomeForm : Form
    {
        readonly Stopwatch stopWatch = new Stopwatch();

        void Timer(string Param)
        {
            switch (Param.ToLower())
            {
                case "start":
                    stopWatch.Restart();
                    stopWatch.Start();
                    this.label_Stopwatch.Text = "Working...";
                    this.label_Stopwatch.ForeColor = Color.Blue;
                    this.label_Stopwatch.Font = new Font(this.label_Stopwatch.Font, FontStyle.Bold);
                    this.label_Stopwatch.Refresh();

                    this.label_ETA.ForeColor = Color.Blue;
                    this.label_ETA.Font = new Font(this.label_Stopwatch.Font, FontStyle.Bold);
                    this.label_ETA.Refresh();

                    this.Refresh();
                    break;

                case "stop":
                    stopWatch.Stop();
                    TimeSpan ts = stopWatch.Elapsed;
                    string elapsedTime =
                        string.Format("{0:00}:{1:00}:{2:00}",
                        ts.Hours, ts.Minutes, ts.Seconds);
                    this.label_Stopwatch.ForeColor = Color.Black;
                    this.label_Stopwatch.Text = "Elapsed time hh:mm:ss = ";
                    this.label_Stopwatch.Text += elapsedTime;
                    break;
            }
        }

        public void AppLogEntry(string Category, string Description) 
        {
            string Machine = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
            var TimeStamp = DateTime.Now;
            string qryUpdate =
$@"INSERT INTO [AppLog] 
(Machine, TimeStamp, Category, Description) 
VALUES
('{Machine}', '{TimeStamp}', '{Category}', '{Description}')";
            SqlConnection conn = new SqlConnection(DataHelpers.LocalConnectionString);
            conn.Open();
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            cmdUpdate.ExecuteNonQuery();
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