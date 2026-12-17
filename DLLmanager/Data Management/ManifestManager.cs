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
using Optimization.Properties;
using System.Diagnostics;
using TradeStation.TradeLogic;
using System.Runtime.InteropServices;
using System.IO;
using System.Runtime.CompilerServices;
using Optimization;
using Optimization.Data_Management;
using Microsoft.Azure.Documents.SystemFunctions;
using System.Dynamic;

namespace Optimization.Data_Management
{
    public partial class ManifestManager : Form
    {
        const int MaxOptimJobs = 5;  /* this value should be in a config setting or table */

        static bool Go = false;
        string qryManifest;
        readonly static HomeForm homeForm = new HomeForm();

        public ManifestManager()
        {
            InitializeComponent();
            DgvManifest_Paint();
            label1.Text = "Elapsed time dd hh:mm:ss =  (not started)";
        }

        void LoopStartStop(object sender, EventArgs e)
        {
            /* Start or Stop looping */
            if (!Go) Go = true;
            else Go = false;
            SubLoop();
        }

        void SubLoop()
        {
            /* Keep looping, checking status, start new jobs  */
            string elapsedTimeString;
            TimeSpan Elapsed;
            TimeSpan TimeInterval;
            TimeSpan LastTime = TimeSpan.Zero;
            Stopwatch stopWatch = new Stopwatch();

            stopWatch.Start();
            while (Go) 
            {
                System.Threading.Thread.Sleep(100);

                Elapsed = stopWatch.Elapsed;
                elapsedTimeString = string.Format("{0:00}d {1:00}:{2:00}:{3:00}.{4:000}",
                    Elapsed.Days, Elapsed.Hours, Elapsed.Minutes, Elapsed.Seconds, Elapsed.Milliseconds);
                label1.Text = "Elapsed time dd hh:mm:ss =  ";
                label1.Text += elapsedTimeString;
                label1.Refresh();
                Application.DoEvents();

                /* At 30 second interval */
                TimeInterval = Elapsed - LastTime;
                if (TimeInterval.TotalSeconds > 30 || LastTime == TimeSpan.Zero) 
                {
                    LastTime = Elapsed;
                    bool DidOne = JobStarter();
                    if (DidOne)
                    {
                        // // System.Media.SystemSounds.Beep.Play();
                        System.Media.SoundPlayer audio = new System.Media.SoundPlayer(Properties.Resources.Ding); 
                        audio.Play();
                        label1.Text = "Optimization.exe instance is starting...";
                        label1.Refresh();
                        System.Threading.Thread.Sleep(5000); /* Wait for sql to be updated by HomeForm  */
                        DgvManifest_Paint();
                    }
                }
            }
        }

        static int OptimJobCount()
        {
            DataTable Procs = new DataTable();
            Process[] ProcList = Process.GetProcesses();
            Procs.Columns.Add("ID", typeof(long));
            Procs.Columns.Add("Name", typeof(string));
            int OptimizationJobCount = 0;

            /* Get names of all processes running on this PC */
            foreach (Process proc in ProcList)
            {
                DataRow pdr = Procs.NewRow();
                pdr["ID"] = proc.Id;
                pdr["Name"] = proc.ProcessName;
                Procs.Rows.Add(pdr);
                if (proc.ProcessName == "Optimization") { OptimizationJobCount += 1; }
            }

            return OptimizationJobCount;
        }

        static bool JobStarter() 
        {
            DataTable Manifest = new DataTable();
            string ThisMachine = Environment.MachineName.Trim();
            bool DidOne = false;

            /* Bail out if maximum jobs are running */
            if (OptimJobCount() >= MaxOptimJobs) { return false; }

            /* Get manifest table from SQL */
            Manifest = DataHelpers.FetchTable("Manifest");
            
            /* Iterate thru Manifest and find the next Symbol which is ready and not yet started */
            foreach (DataRow dr in Manifest.Rows)
            {
                string Machine = dr["Machine"].ToString();
                string tkey = dr["tkey"].ToString();
                string Sym = dr["Sym"].ToString();
                byte ReadyStatus = Convert.ToByte(dr["ReadyStatus"]);
                byte StartFlag = Convert.ToByte(dr["StartFlag"]);
                byte FinishFlag = Convert.ToByte(dr["FinishFlag"]);
                Nullable<DateTime> Started = dr["Started"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(dr["Started"]);
                Nullable<DateTime> Finished = dr["Finished"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(dr["Started"]);

                if (Machine.Trim() == ThisMachine.Trim())
                {
                    if (ReadyStatus == 1)
                    {
                        if (StartFlag == 0)
                        {
                            System.Diagnostics.Process.Start("Optimization.exe", tkey);
                            DidOne = true;
                            break;  
                        }
                    }
                }
            }

            return DidOne;
        }

        void DgvManifest_Paint() 
        {
            qryManifest = $@"
SELECT *
FROM Manifest
ORDER BY tKey
";
            homeForm.Table2Grid(qryManifest, dgvManifest, 150);

            dgvManifest.Columns[0].Visible = false;
            dgvManifest.Columns["Started"].Width = 260;
            dgvManifest.Columns["Finished"].Width = 260;
            dgvManifest.Columns["Started"].DefaultCellStyle.Format = "MM/dd/yyyy hh:mm:ss tt";
            dgvManifest.Columns["Finished"].DefaultCellStyle.Format = "MM/dd/yyyy hh:mm:ss tt";
        }

        void DgvManifest_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {

            var gridRow = dgvManifest.Rows[e.RowIndex];
            var Id = Convert.ToInt32(gridRow.Cells["Id"].Value);
            var Machine = gridRow.Cells["Machine"].Value.ToString();
            var tKey = gridRow.Cells["tKey"].Value.ToString();
            var Sym = gridRow.Cells["Sym"].Value.ToString();
            var ReadyStatus = Convert.ToInt32(gridRow.Cells["ReadyStatus"].Value);
            var StartFlag = Convert.ToInt32(gridRow.Cells["StartFlag"].Value);
            var FinishFlag = Convert.ToInt32(gridRow.Cells["FinishFlag"].Value);

            String Started;
            if (gridRow.Cells["Started"].Value == DBNull.Value || gridRow.Cells["Started"].Value.ToString().Length == 0) Started = "null"; 
            else  Started = "'" + Convert.ToDateTime(gridRow.Cells["Started"].Value).ToString("MM/dd/yyyy hh:mm:ss tt") + "'";

            String Finished;
            if (gridRow.Cells["Finished"].Value == DBNull.Value || gridRow.Cells["Finished"].Value.ToString().Length == 0) Finished = "null";
            else Finished = "'" + Convert.ToDateTime(gridRow.Cells["Finished"].Value).ToString("MM/dd/yyyy hh:mm:ss tt") + "'";

            string qryUpdate = $@"
update Manifest set 
Machine = '{Machine}',
tKey = '{tKey}',
Sym = '{Sym}',
ReadyStatus = '{ReadyStatus}',
StartFlag = '{StartFlag}',
FinishFlag = '{FinishFlag}',
Started = {Started},
Finished = {Finished}
where Id = {Id}
";
            HomeForm.MyUpdate(qryUpdate);
        }
      
        void BtnPopulate_Click(object sender, EventArgs e)
        {
            string LocalConnectionString = Optimization.Properties.Settings.Default.TradingConnectionString;
            DataTable tblManifest = new DataTable();

            DialogResult dialogResult = MessageBox.Show("Replace Manifest grid with all new blank data?", "ARE YOU SURE...", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dialogResult == DialogResult.No) { return; }

            /* Get list of symbols from TradeCoordinators, substitute out continuous symbols, make fresh new manifest table */

            string Machine = Machine = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
            string sqlString = $@"
delete from Manifest;

drop table if exists ##temp01;
drop table if exists ##temp02;

select  x.Continuous as Symbol
into ##temp01
from MetatechServer.[metatech-db].dbo.TradeCoordinator as s
join FuturesXref x
	on trim(s.Symbol) = trim(x.Symbol)
where s.Active = 1
union
select  x.Continuous as Symbol
from MetatechServer.[metatech-db].dbo.TradeCoordinator_Sim as t
join FuturesXref x
	on trim(t.Symbol) = trim(x.Symbol)
where t.Active = 1
union
select  t.Symbol 
from MetatechServer.[metatech-db].dbo.TradeCoordinator as t
where t.Active = 1 and (AssetType = 'Equity' or AssetType = 'EquityOTC' or AssetType = 'Option')
union 
select s.Symbol 
from MetatechServer.[metatech-db].dbo.TradeCoordinator_Sim as s
where s.Active = 1 and (AssetType = 'Equity' or AssetType = 'EquityOTC' or AssetType = 'Option')
order by Symbol;

select 
	'{Machine}' as [Machine]
	, s.tKey
	, t.Symbol as Sym
	, 1 as [ReadyStatus]
    , 0 as[StartFlag]
    , 0 as [FinishFlag]
 into ##temp02 
 from ##temp01 t
 left join Symbols s
	on t.Symbol = s.Sym
order by Symbol	;

insert into Manifest 
	(Machine, tKey, Sym, ReadyStatus, StartFlag, FinishFlag)
    select Machine, tKey, Sym, ReadyStatus, StartFlag, FinishFlag
    from dbo.##temp02
	order by Sym	;
	";

            using (var sqlConn = new SqlConnection(LocalConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(tblManifest);
            }

            homeForm.Table2Grid(qryManifest, dgvManifest, 150);
            dgvManifest.Refresh();
        }

        private void BtnCopyChartData_Click(object sender, EventArgs e)
        {
            if (OptimJobCount() > 1) 
            {
                MessageBox.Show("Cannot copy table which being used.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string qryReCopy = $@"
drop table if exists _Copy_of_TsChart
select * 
into _Copy_of_TsChart
from TsChart";
            HomeForm.MyUpdate(qryReCopy);
            MessageBox.Show("Done.", "Re-Copy Chart Data", MessageBoxButtons.OK);
        }

        private void ManifestManager_FormClosing(object sender, FormClosingEventArgs e)
        {
            /* Stop looping if still running */
            if (Go) { Go = false; }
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
