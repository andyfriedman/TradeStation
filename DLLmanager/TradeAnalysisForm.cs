using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;


namespace Optimization
{
    public partial class TradeAnalysisForm : Form
    {
        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        private readonly TradeCoordinatorRepository _tradeCoordinatorRepository;
        private readonly IServiceProvider _serviceProvider;
        public static TradeAnalysisForm tradeAnalysisForm;
        #endregion

        public TradeAnalysisForm() { }

        public TradeAnalysisForm(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();

            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);

            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>().Value;
            _tradeCoordinatorRepository = new TradeCoordinatorRepository(connectionStrings.TradeStationDatabase,
                _tradeStationApiOptions.Value, loggerFactory.CreateLogger<TradeCoordinatorRepository>());

            _serviceProvider = serviceProvider;

            InitializeComponent();
            tradeAnalysisForm = this;
            label1.Text = "Status: Idle";
        }

        private void button1_Click(object sender, EventArgs e)
        {
            TradeAnalysis o = new TradeAnalysis(_serviceProvider);
            o.MakeOrderHistTable();
            o.AzureOrderHistoryToExcel();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            TradeAnalysis o = new TradeAnalysis(_serviceProvider);
            o.CSVtableFullTreatment();

            System.Media.SystemSounds.Beep.Play();
            MessageBox.Show("DONE - button 2");
        }

        private void BtnLive_Click(object sender, EventArgs e)
        {
            this.BackColor = Color.LightCyan;
            this.Refresh();

            TradeAnalysis o = new TradeAnalysis(_serviceProvider);
            o.BtnLive_Click();

            this.BackColor = Color.FromName("Control");
            this.Refresh();

            label1.Text = "Status: Idle";
            System.Media.SystemSounds.Beep.Play();
            MessageBox.Show("DONE - Live");
        }

        private void BtnSim_Click(object sender, EventArgs e)
        {
            this.BackColor = Color.LightCyan;
            this.Refresh();

            TradeAnalysis o = new TradeAnalysis(_serviceProvider);
            o.BtnSim_Click();

            this.BackColor = Color.FromName("Control");
            this.Refresh();

            label1.Text = "Status: Idle";
            System.Media.SystemSounds.Beep.Play();
            MessageBox.Show("DONE - Sim");
        }

        /* WinForm - override default command key events */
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
