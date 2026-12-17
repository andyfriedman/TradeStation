using DataImporter.Importer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Security.Authentication;
using System.Windows.Forms;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Options;

namespace DataImporter
{
    public partial class DataImporterForm : Form
    {
        #region Declarations
        private ImportParameters _importParams;
        private List<ImportParameters> _importParamsList = new List<ImportParameters>();
        private ImportStateType _currentImportState = ImportStateType.Download;

        private readonly string _connectionString = Properties.Settings.Default.CnxStr;
        private BackgroundWorker _backgroundWorker;

        private readonly IServiceProvider _serviceProvider;
        private readonly TradeStationApiClientOptions _tradeStationApiOptions;

        private List<string> SymbolsList;
        #endregion Declarations

        public DataImporterForm(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>().Value;

            InitializeComponent();            
            InitializeBackgroundWorker();
        }

        private void DataImporterForm_Load(object sender, EventArgs e)
        {
            this.cmbTimeUnit.SelectedIndex = 1; /* 1 = Daily, set as default */
            this.btnBatch.Focus();
        }

        private void InitializeBackgroundWorker()
        {
            _backgroundWorker = new BackgroundWorker {WorkerReportsProgress = true};
            _backgroundWorker.DoWork += BackgroundWorker_DoWork;
            _backgroundWorker.ProgressChanged += BackgroundWorker_ProgressChanged;
            _backgroundWorker.RunWorkerCompleted += BackgroundWorker_RunWorkerCompleted;
        }

        private void BackgroundWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            var result = (BarChartImportResult)e.Result;
            if (result != null)
            {
                this.BackColor = Color.FromName("Control");
                this.Refresh();
                MessageBox.Show(BarChartImporter.FormatResult(result), "Import Results");
            }
        }

        private void BackgroundWorker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            if (e.ProgressPercentage <= 100)  /* code modified by REDACTED to intercept error.  Problem with symbol=ESU20, 10 days, 1 min */
            {
                if (e.ProgressPercentage > pgbImport.Value)
                {
                    pgbImport.Value = e.ProgressPercentage;
                }
            }
        }

        private void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            try
            {
                e.Result = Import();
            }
            catch (AuthenticationException)
            {
                LaunchTradeStationLoginPage();
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            pnlProgress.Visible = true;
            lblProgress.Text = "Download Progress:";
            pgbImport.Value = 0;

            _importParams = new ImportParameters
            {
                Symbol = txtSymbol.Text.Trim().ToUpper(),
                Interval = int.Parse(txtInterval.Text),
                TimeUnit = (TimeUnit)cmbTimeUnit.SelectedIndex,
                DaysBack = int.Parse(txtDaysBack.Text)
            };
            _importParamsList.Add(_importParams);

            _backgroundWorker.RunWorkerAsync();
        }

        void btnBatch_Click(object sender, EventArgs e)
        {
            this.BackColor = Color.LightCyan;
            this.Refresh();

            BatchImport();
        }

        public void BatchImport()
        {
            ImportParameters importParams;

            btnDelPrevYes.Checked = false;
            pnlProgress.Visible = true;
            lblProgress.Text = "Download Progress:";
            pgbImport.Value = 0;

            SymbolsList = GetSymbols();
            foreach (var Sym in SymbolsList)
            {
                importParams = new ImportParameters
                {
                    Symbol = Sym,
                    Interval = 1,
                    TimeUnit = TimeUnit.Daily,
                    DaysBack = 255
                };
                _importParamsList.Add(importParams);

            }
            _backgroundWorker.RunWorkerAsync();
        }

        private List<string> GetSymbols() 
        {
            string strSymbol;
            List<string> SymList;
            SymList = new List<string>();

            DataTable dtTradeCoordinator = new DataTable();
            string connStringAzure = Properties.Settings.Default.AzureConnString;
            string qryGetTrCord =
$@"SELECT Symbol FROM TradeCoordinator
UNION SELECT Symbol FROM TradeCoordinator_Sim
ORDER BY Symbol";
            SqlConnection connAzure = new SqlConnection(connStringAzure);
            SqlCommand cmdGetTrCord = new SqlCommand(qryGetTrCord, connAzure);
            connAzure.Open();
            SqlDataAdapter daTrCord = new SqlDataAdapter(cmdGetTrCord);
            daTrCord.Fill(dtTradeCoordinator);

            foreach (DataRow roe in dtTradeCoordinator.Rows) 
            {
                strSymbol = roe["Symbol"].ToString();
                SymList.Add(strSymbol);
            }

            return SymList;
        }

        private BarChartImportResult Import() 
        {           
            if (btnDelPrevYes.Checked) 
            { 
                PurgePreviousRex(); 
            }

            var importer = new BarChartImporter(_serviceProvider, _connectionString, "BarChartImport");
            importer.Progress += Importer_Progress;

            foreach (var importParams in _importParamsList)
            {
                try
                {
                    importer.ImportAsync(importParams).GetAwaiter().GetResult();
                }
                catch(Exception ex) 
                {
                    Debug.WriteLine("Error: " + ex.Message);
                    MessageBox.Show(ex.Message, "ERROR - click OK to continue", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            return new BarChartImportResult();
        }

        private void PurgePreviousRex()
        {
            using (SqlConnection con = new SqlConnection(_connectionString)) 
            {
                con.Open();

                /* purge out all previous records */
                SqlCommand sqlCmd = new SqlCommand
                {
                    CommandType = CommandType.Text,
                    CommandText = $"DELETE FROM [TSchart] WHERE Sym = '{_importParams.Symbol}' AND BarInterval = '{BarChartImporter.FormatInterval(_importParams.Interval, _importParams.TimeUnit)}'",
                    Connection = con,
                    CommandTimeout = 300  /* allow 5 minutes, takes a long time if tables are big */
                };
                sqlCmd.ExecuteNonQuery();
                con.Close();
            }
        }

        private void Importer_Progress(object sender, ImportProgressEventArgs e)
        {
            if (e.ImportState == ImportStateType.DbBulkCopy && e.ImportState != _currentImportState)
            {
                if (InvokeRequired)
                {
                    Invoke(new MethodInvoker(delegate
                    {
                        lblProgress.Text = "Database Import Progress:";
                        pgbImport.Value = 0;
                    }));
                }               
            }
            _currentImportState = e.ImportState;
            _backgroundWorker.ReportProgress(Convert.ToInt32(e.ProgressPercent));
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
            catch (Exception ex)
            {
                MessageBox.Show("Key Overrided Events Error:" + ex.Message);
            }

            /* Call the base class for normal key processing */
            return base.ProcessCmdKey(ref msg, keyData);
        }        

        private void LaunchTradeStationLoginPage() 
        {
            MessageBox.Show("Your authentication token has expired. You will now be redirected to the TradeStation website to login.\r\n\r\nAfter logging in click the Import button again.", "Login Expired", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            Process.Start(_tradeStationApiOptions.AuthRedirectUrl);
        }
    }
}