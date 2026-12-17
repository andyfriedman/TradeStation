using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using TradeStation.TradeLogic;
using DataManagement;
using Optimization.DataManagement;
using OptimRanking;
using Optimization.Data_Management;

namespace Optimization
{
    public partial class HomeForm : Form 
    {
        public static MyModes.RunMode globalMode;
        public static HomeForm homeForm;
        public static DataTable Symbols;
        public static DataTable BarIntervals;
        public static Boolean skipBoundaries;

        private readonly IServiceProvider _serviceProvider;

        #region HomeFormSetup /* ============================================================== */
        public HomeForm() 
        { }

        public HomeForm(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;

            InitializeComponent();
            InitGrids();
            homeForm = this;

            if (Debugger.IsAttached)
            {
                this.label1.Text = "Debugger ON";
                this.label1.ForeColor = Color.Red;
            }
            else
            { 
                this.label1.Text = "Debugger OFF"; 
            }
        }

        private void HomeForm_Load(object sender, EventArgs e)
        {
            DataHelpers.LocalConnectionString = Properties.Settings.Default.TradingConnectionString;
            DataHelpers.AzureConnectionString = Properties.Settings.Default.AzureConnString;

            var commandLineArgs = Environment.GetCommandLineArgs();
            if (commandLineArgs.Length > 1)
            {
                string tKey = commandLineArgs[1].ToString();
                RunBatchMode(tKey);
            }
        }

        private void HomeForm_Paint(object sender, PaintEventArgs e)
        {
            /* bar interval grid, 01 day - check on,  */
            dgvBarInterval2.Rows[3].Cells[0].Value = true;
        }
        #endregion HomeFormSetup


        #region Buttons /* ============================================================== */
        private void BtnSerialLoops_Click(object sender, EventArgs e)  /* active */
        {
            Symbols = DataHelpers.FetchTable("Symbols");
            BarIntervals = DataHelpers.FetchTable("BarIntervals");

            AppLogEntry("start", "SerialOptimizer");
            this.BackColor = Color.LightCyan;

            if (btnDelPrevAll.Checked) { PurgePreviousRex(); }
            SaveSettings();
            SerialOptimizer();

            //if (DataHelpers.PoolBarCap == null)
            //{ /* nothing to do */  }
            //else
            //{
            //    DataHelpers.PoolBarCap2SQL();
            //}

            this.BackColor = Color.FromName("Control");
            AppLogEntry("ended", "SerialOptimizer");
        }
                
        private void BtnSingleLoop_Click(object sender, EventArgs e) /* active */
        {
            AppLogEntry("start", "SingleLoop");
            if (btnDelPrevAll.Checked) { PurgePreviousRex(); }
            CommonStart("SingleLoop");
            AppLogEntry("ended", "SingleLoop");
            _ = MessageBox.Show("Single loop DONE", "DONE", MessageBoxButtons.OK, MessageBoxIcon.Exclamation); 
        }

        private void BtnOrderMatrix_Click(object sender, EventArgs e)
        {
            AppLogEntry("start", "OrderMatrix");
            CommonStart("OrderMatrix");
            AppLogEntry("ended", "OrderMatrix");
        }
        #endregion Buttons

        
        #region OrderMatrix /* ============================================================== */
        private void OrderMatrix_ProcessingError(object sender, ProcessingErrorEventArgs e)
        {
            _ = MessageBox.Show(e.Exception?.Message ?? e.Message);
        }

        private void OrderMatrix_ProcessingComplete(object sender, ProcessingCompleteEventArgs e)
        {
            this.lblStatus.Text = "Done with PriceLoop";
            this.Refresh();
            HomeForm.homeForm.Refresh();

            string msg = "Symbols:\n\n" + e.Message;
            _ = MessageBox.Show(msg, "Matrix Loop DONE", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OrderMatrix_Progress(object sender, ProgressEventArgs e)
        {
            this.lblStatus.Text = @$"Working on => {e.Symbol}";
            this.lblStatus.Text += @$" ( { e.CurrentRecord} of {e.TotalRecords} )";
            this.lblStatus.Refresh();
            this.Refresh();
            HomeForm.homeForm.Refresh();
            System.Threading.Thread.Sleep(20);
            try
            {
                Application.DoEvents();
            }
            catch
            {
                MessageBox.Show("Caught DoEvents exception.", "???");
            }
            System.Threading.Thread.Sleep(20);
        }
        #endregion OrderMatrix


        #region ToolStrip /* ============================================================== */
        private void OrderMatrixLoopToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AppLogEntry("start", "OrderMatrix");
            this.BackColor = Color.LightCyan;
            this.Refresh();

            var orderMatrix = new OrderMatrix(Properties.Settings.Default.TradingConnectionString, Properties.Settings.Default.AzureConnString);
            orderMatrix.Progress += OrderMatrix_Progress;
            orderMatrix.ProcessingComplete += OrderMatrix_ProcessingComplete;
            orderMatrix.ProcessingError += OrderMatrix_ProcessingError;
            orderMatrix.SymbolLoop();

            AppLogEntry("ended", "OrderMatrix");
            this.BackColor = Color.FromName("Control");
            this.Refresh();
        }

        private void ImportTextFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataImporter.DataImporterForm f1 = new DataImporter.DataImporterForm(_serviceProvider);
            f1.Show();
        }

        private void NewSymRecordsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataImporter.DataSummoner DS = new DataImporter.DataSummoner(_serviceProvider);
            DS.NewSymRecords("Equity");
        }

        private void OptimizationFormToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OptimizationResults oform = new OptimizationResults();
            oform.Show();
        }

        private void VolatilityToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataMgmt dataMgmt = new DataMgmt();
            dataMgmt.VolatilityBySymbol();
        }

        private void Demo01ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataMgmt dataMgmt = new DataMgmt();
            dataMgmt.SQLstoredProcedure();
        }

        private void PoolResultsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            PoolResults pform = new PoolResults();
            pform.Show();
        }

        private void FuturesContinouosRolldown_Click(object sender, EventArgs e)
        {
            DataMgmt dataMgmt = new DataMgmt();
            dataMgmt.FuturesContinuousRolldown();
        }

        private void SymbolDataToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataMgmt dataMgmt = new DataMgmt();
            dataMgmt.Symbol_Data_Purge();
        }

        private void SummaryRankingToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RankManagerForm r = new RankManagerForm();
            r.Show();
        }

        private void CorrelationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataMgmt dataMgmt = new DataMgmt();
            dataMgmt.CorrelationStudy();
        }

        private void ManifestManager_Click(object sender, EventArgs e)
        {
            ManifestManagerForm();
        }

        private void DataSummonerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DataImporter.DataSummoner f1 = new DataImporter.DataSummoner(_serviceProvider);
            f1.Show();
        }

        private void EmailDevelFormToolStripMenuItem_Click(object sender, EventArgs e)
        {
            EmailOrders em = new EmailOrders(_serviceProvider);
            em.Show();
        }

        private void FuturesContractRolloverToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FuturesContractRollover f = new FuturesContractRollover(_serviceProvider);
            f.Show();
        }

        private void optionsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Options o = new Options(_serviceProvider);
            o.Show();
        }

        private void TradeAnalysisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            TradeAnalysisForm o = new TradeAnalysisForm(_serviceProvider);
            o.Show();
        }

        private void intradayToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MetaTechIntraday.IntradayOptimizationFORM form = new MetaTechIntraday.IntradayOptimizationFORM(_serviceProvider);
            form.Show();
        }

        private void intradayTradingToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MetaTechIntraday.IntradayTradingFORM form = new MetaTechIntraday.IntradayTradingFORM(_serviceProvider);
            form.Show();
        }
        #endregion ToolStrip
    }
}
