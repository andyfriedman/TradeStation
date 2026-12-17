

namespace Optimization
{
    partial class HomeForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(HomeForm));
            this.lblStatus = new System.Windows.Forms.Label();
            this.label_ETA = new System.Windows.Forms.Label();
            this.label_Stopwatch = new System.Windows.Forms.Label();
            this.label_iterations = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.btnSingleLoop = new System.Windows.Forms.Button();
            this.btnSerialLoop = new System.Windows.Forms.Button();
            this.btnDelPrevAll = new System.Windows.Forms.RadioButton();
            this.btnDelPrevNone = new System.Windows.Forms.RadioButton();
            this.groupRunMode = new System.Windows.Forms.GroupBox();
            this.btnDelThisSym = new System.Windows.Forms.RadioButton();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.dataManagementToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.importTextFileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.orderMatrixLoopToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.newSymRecordsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.optimizationFormToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.poolResultsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.diagnosticsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.symbolDataToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.volatilityToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.futuresSettingsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.demo01ToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.corToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.callAnotherHomeFormToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.summaryRankingToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.futuresContractRolloverToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.orderAnalysisToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.dataSummonerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.emailDevelFormToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.optionsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.intradayTradingToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.IntradayOptimizationToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.btnOrderMatrix = new System.Windows.Forms.Button();
            this.dgvBarInterval2 = new System.Windows.Forms.DataGridView();
            this.dgvTrSettings2 = new System.Windows.Forms.DataGridView();
            this.dgvSymbols2 = new System.Windows.Forms.DataGridView();
            this.groupRunMode.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBarInterval2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTrSettings2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSymbols2)).BeginInit();
            this.SuspendLayout();
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.Location = new System.Drawing.Point(38, 339);
            this.lblStatus.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(103, 33);
            this.lblStatus.TabIndex = 7;
            this.lblStatus.Text = "Status";
            // 
            // label_ETA
            // 
            this.label_ETA.AutoSize = true;
            this.label_ETA.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_ETA.Location = new System.Drawing.Point(38, 562);
            this.label_ETA.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label_ETA.Name = "label_ETA";
            this.label_ETA.Size = new System.Drawing.Size(376, 33);
            this.label_ETA.TabIndex = 33;
            this.label_ETA.Text = "Est. completion hh:mm:ss =";
            // 
            // label_Stopwatch
            // 
            this.label_Stopwatch.AutoSize = true;
            this.label_Stopwatch.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_Stopwatch.Location = new System.Drawing.Point(38, 504);
            this.label_Stopwatch.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label_Stopwatch.Name = "label_Stopwatch";
            this.label_Stopwatch.Size = new System.Drawing.Size(345, 33);
            this.label_Stopwatch.TabIndex = 32;
            this.label_Stopwatch.Text = "Elapsed time hh:mm:ss =";
            // 
            // label_iterations
            // 
            this.label_iterations.AutoSize = true;
            this.label_iterations.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_iterations.Location = new System.Drawing.Point(38, 615);
            this.label_iterations.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label_iterations.Name = "label_iterations";
            this.label_iterations.Size = new System.Drawing.Size(232, 33);
            this.label_iterations.TabIndex = 34;
            this.label_iterations.Text = "Iterations done =";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(38, 71);
            this.label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(92, 31);
            this.label1.TabIndex = 38;
            this.label1.Text = "label1";
            // 
            // btnSingleLoop
            // 
            this.btnSingleLoop.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSingleLoop.Location = new System.Drawing.Point(822, 221);
            this.btnSingleLoop.Margin = new System.Windows.Forms.Padding(4);
            this.btnSingleLoop.Name = "btnSingleLoop";
            this.btnSingleLoop.Size = new System.Drawing.Size(292, 131);
            this.btnSingleLoop.TabIndex = 39;
            this.btnSingleLoop.Text = "Single loop";
            this.btnSingleLoop.UseVisualStyleBackColor = true;
            this.btnSingleLoop.Click += new System.EventHandler(this.BtnSingleLoop_Click);
            // 
            // btnSerialLoop
            // 
            this.btnSerialLoop.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSerialLoop.Location = new System.Drawing.Point(822, 58);
            this.btnSerialLoop.Margin = new System.Windows.Forms.Padding(4);
            this.btnSerialLoop.Name = "btnSerialLoop";
            this.btnSerialLoop.Size = new System.Drawing.Size(292, 131);
            this.btnSerialLoop.TabIndex = 41;
            this.btnSerialLoop.Text = "Serial Loops";
            this.btnSerialLoop.UseVisualStyleBackColor = true;
            this.btnSerialLoop.Click += new System.EventHandler(this.BtnSerialLoops_Click);
            // 
            // btnDelPrevAll
            // 
            this.btnDelPrevAll.AutoSize = true;
            this.btnDelPrevAll.Enabled = false;
            this.btnDelPrevAll.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDelPrevAll.Location = new System.Drawing.Point(38, 63);
            this.btnDelPrevAll.Margin = new System.Windows.Forms.Padding(4);
            this.btnDelPrevAll.Name = "btnDelPrevAll";
            this.btnDelPrevAll.Size = new System.Drawing.Size(97, 37);
            this.btnDelPrevAll.TabIndex = 22;
            this.btnDelPrevAll.Text = "ALL";
            this.btnDelPrevAll.UseVisualStyleBackColor = true;
            // 
            // btnDelPrevNone
            // 
            this.btnDelPrevNone.AutoSize = true;
            this.btnDelPrevNone.Checked = true;
            this.btnDelPrevNone.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDelPrevNone.Location = new System.Drawing.Point(38, 169);
            this.btnDelPrevNone.Margin = new System.Windows.Forms.Padding(4);
            this.btnDelPrevNone.Name = "btnDelPrevNone";
            this.btnDelPrevNone.Size = new System.Drawing.Size(130, 37);
            this.btnDelPrevNone.TabIndex = 23;
            this.btnDelPrevNone.TabStop = true;
            this.btnDelPrevNone.Text = "NONE";
            this.btnDelPrevNone.UseVisualStyleBackColor = true;
            // 
            // groupRunMode
            // 
            this.groupRunMode.Controls.Add(this.btnDelThisSym);
            this.groupRunMode.Controls.Add(this.btnDelPrevAll);
            this.groupRunMode.Controls.Add(this.btnDelPrevNone);
            this.groupRunMode.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupRunMode.Location = new System.Drawing.Point(480, 52);
            this.groupRunMode.Margin = new System.Windows.Forms.Padding(4);
            this.groupRunMode.Name = "groupRunMode";
            this.groupRunMode.Padding = new System.Windows.Forms.Padding(4);
            this.groupRunMode.Size = new System.Drawing.Size(252, 254);
            this.groupRunMode.TabIndex = 42;
            this.groupRunMode.TabStop = false;
            this.groupRunMode.Text = "Delete previous rex?";
            // 
            // btnDelThisSym
            // 
            this.btnDelThisSym.AutoSize = true;
            this.btnDelThisSym.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDelThisSym.Location = new System.Drawing.Point(38, 113);
            this.btnDelThisSym.Margin = new System.Windows.Forms.Padding(4);
            this.btnDelThisSym.Name = "btnDelThisSym";
            this.btnDelThisSym.Size = new System.Drawing.Size(169, 37);
            this.btnDelThisSym.TabIndex = 24;
            this.btnDelThisSym.Text = "This Sym";
            this.btnDelThisSym.UseVisualStyleBackColor = true;
            // 
            // menuStrip1
            // 
            this.menuStrip1.GripMargin = new System.Windows.Forms.Padding(2, 2, 0, 2);
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(32, 32);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.dataManagementToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(2585, 42);
            this.menuStrip1.TabIndex = 43;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // dataManagementToolStripMenuItem
            // 
            this.dataManagementToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.importTextFileToolStripMenuItem,
            this.orderMatrixLoopToolStripMenuItem,
            this.newSymRecordsToolStripMenuItem,
            this.optimizationFormToolStripMenuItem,
            this.poolResultsToolStripMenuItem,
            this.diagnosticsToolStripMenuItem,
            this.dataSummonerToolStripMenuItem,
            this.emailDevelFormToolStripMenuItem,
            this.optionsToolStripMenuItem,
            this.IntradayOptimizationToolStripMenuItem,
            this.intradayTradingToolStripMenuItem});
            this.dataManagementToolStripMenuItem.Name = "dataManagementToolStripMenuItem";
            this.dataManagementToolStripMenuItem.ShortcutKeyDisplayString = "";
            this.dataManagementToolStripMenuItem.Size = new System.Drawing.Size(160, 38);
            this.dataManagementToolStripMenuItem.Text = "File - other ";
            // 
            // importTextFileToolStripMenuItem
            // 
            this.importTextFileToolStripMenuItem.Name = "importTextFileToolStripMenuItem";
            this.importTextFileToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.importTextFileToolStripMenuItem.Text = "Price import using API";
            this.importTextFileToolStripMenuItem.Click += new System.EventHandler(this.ImportTextFileToolStripMenuItem_Click);
            // 
            // orderMatrixLoopToolStripMenuItem
            // 
            this.orderMatrixLoopToolStripMenuItem.Name = "orderMatrixLoopToolStripMenuItem";
            this.orderMatrixLoopToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.orderMatrixLoopToolStripMenuItem.Text = "Order Matrix Loop";
            this.orderMatrixLoopToolStripMenuItem.Click += new System.EventHandler(this.OrderMatrixLoopToolStripMenuItem_Click);
            // 
            // newSymRecordsToolStripMenuItem
            // 
            this.newSymRecordsToolStripMenuItem.Name = "newSymRecordsToolStripMenuItem";
            this.newSymRecordsToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.newSymRecordsToolStripMenuItem.Text = "New symbol records";
            this.newSymRecordsToolStripMenuItem.Click += new System.EventHandler(this.NewSymRecordsToolStripMenuItem_Click);
            // 
            // optimizationFormToolStripMenuItem
            // 
            this.optimizationFormToolStripMenuItem.Name = "optimizationFormToolStripMenuItem";
            this.optimizationFormToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.optimizationFormToolStripMenuItem.Text = "Optimization Form";
            this.optimizationFormToolStripMenuItem.Click += new System.EventHandler(this.OptimizationFormToolStripMenuItem_Click);
            // 
            // poolResultsToolStripMenuItem
            // 
            this.poolResultsToolStripMenuItem.Name = "poolResultsToolStripMenuItem";
            this.poolResultsToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.poolResultsToolStripMenuItem.Text = "Pooled Optimization";
            this.poolResultsToolStripMenuItem.Click += new System.EventHandler(this.PoolResultsToolStripMenuItem_Click);
            // 
            // diagnosticsToolStripMenuItem
            // 
            this.diagnosticsToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.symbolDataToolStripMenuItem,
            this.volatilityToolStripMenuItem,
            this.futuresSettingsToolStripMenuItem,
            this.demo01ToolStripMenuItem,
            this.corToolStripMenuItem,
            this.callAnotherHomeFormToolStripMenuItem,
            this.summaryRankingToolStripMenuItem,
            this.futuresContractRolloverToolStripMenuItem,
            this.orderAnalysisToolStripMenuItem});
            this.diagnosticsToolStripMenuItem.Name = "diagnosticsToolStripMenuItem";
            this.diagnosticsToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.diagnosticsToolStripMenuItem.Text = "Data Management";
            // 
            // symbolDataToolStripMenuItem
            // 
            this.symbolDataToolStripMenuItem.Name = "symbolDataToolStripMenuItem";
            this.symbolDataToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.symbolDataToolStripMenuItem.Text = "Symbol Data Purge Form";
            this.symbolDataToolStripMenuItem.Click += new System.EventHandler(this.SymbolDataToolStripMenuItem_Click);
            // 
            // volatilityToolStripMenuItem
            // 
            this.volatilityToolStripMenuItem.Name = "volatilityToolStripMenuItem";
            this.volatilityToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.volatilityToolStripMenuItem.Text = "Volatility by Symbol";
            this.volatilityToolStripMenuItem.Click += new System.EventHandler(this.VolatilityToolStripMenuItem_Click);
            // 
            // futuresSettingsToolStripMenuItem
            // 
            this.futuresSettingsToolStripMenuItem.Name = "futuresSettingsToolStripMenuItem";
            this.futuresSettingsToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.futuresSettingsToolStripMenuItem.Text = "Futures Continuous Rolldown";
            this.futuresSettingsToolStripMenuItem.Click += new System.EventHandler(this.FuturesContinouosRolldown_Click);
            // 
            // demo01ToolStripMenuItem
            // 
            this.demo01ToolStripMenuItem.Name = "demo01ToolStripMenuItem";
            this.demo01ToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.demo01ToolStripMenuItem.Text = "Demo 01";
            this.demo01ToolStripMenuItem.Click += new System.EventHandler(this.Demo01ToolStripMenuItem_Click);
            // 
            // corToolStripMenuItem
            // 
            this.corToolStripMenuItem.Name = "corToolStripMenuItem";
            this.corToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.corToolStripMenuItem.Text = "Correlation Study";
            this.corToolStripMenuItem.Click += new System.EventHandler(this.CorrelationToolStripMenuItem_Click);
            // 
            // callAnotherHomeFormToolStripMenuItem
            // 
            this.callAnotherHomeFormToolStripMenuItem.Name = "callAnotherHomeFormToolStripMenuItem";
            this.callAnotherHomeFormToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.callAnotherHomeFormToolStripMenuItem.Text = "Manifest Manager";
            this.callAnotherHomeFormToolStripMenuItem.Click += new System.EventHandler(this.ManifestManager_Click);
            // 
            // summaryRankingToolStripMenuItem
            // 
            this.summaryRankingToolStripMenuItem.Name = "summaryRankingToolStripMenuItem";
            this.summaryRankingToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.summaryRankingToolStripMenuItem.Text = "Summary Ranking";
            this.summaryRankingToolStripMenuItem.Click += new System.EventHandler(this.SummaryRankingToolStripMenuItem_Click);
            // 
            // futuresContractRolloverToolStripMenuItem
            // 
            this.futuresContractRolloverToolStripMenuItem.Name = "futuresContractRolloverToolStripMenuItem";
            this.futuresContractRolloverToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.futuresContractRolloverToolStripMenuItem.Text = "Futures Contract Rollover";
            this.futuresContractRolloverToolStripMenuItem.Click += new System.EventHandler(this.FuturesContractRolloverToolStripMenuItem_Click);
            // 
            // orderAnalysisToolStripMenuItem
            // 
            this.orderAnalysisToolStripMenuItem.Name = "orderAnalysisToolStripMenuItem";
            this.orderAnalysisToolStripMenuItem.Size = new System.Drawing.Size(463, 44);
            this.orderAnalysisToolStripMenuItem.Text = "Trade Analysis";
            this.orderAnalysisToolStripMenuItem.Click += new System.EventHandler(this.TradeAnalysisToolStripMenuItem_Click);
            // 
            // dataSummonerToolStripMenuItem
            // 
            this.dataSummonerToolStripMenuItem.Name = "dataSummonerToolStripMenuItem";
            this.dataSummonerToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.dataSummonerToolStripMenuItem.Text = "Data Summoner";
            this.dataSummonerToolStripMenuItem.Click += new System.EventHandler(this.DataSummonerToolStripMenuItem_Click);
            // 
            // emailDevelFormToolStripMenuItem
            // 
            this.emailDevelFormToolStripMenuItem.Name = "emailDevelFormToolStripMenuItem";
            this.emailDevelFormToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.emailDevelFormToolStripMenuItem.Text = "Striker Email && Web Page";
            this.emailDevelFormToolStripMenuItem.Click += new System.EventHandler(this.EmailDevelFormToolStripMenuItem_Click);
            // 
            // optionsToolStripMenuItem
            // 
            this.optionsToolStripMenuItem.Name = "optionsToolStripMenuItem";
            this.optionsToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.optionsToolStripMenuItem.Text = "Options";
            this.optionsToolStripMenuItem.Click += new System.EventHandler(this.optionsToolStripMenuItem_Click);
            // 
            // intradayTradingToolStripMenuItem
            // 
            this.intradayTradingToolStripMenuItem.Name = "intradayTradingToolStripMenuItem";
            this.intradayTradingToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.intradayTradingToolStripMenuItem.Text = "Intraday Trading";
            this.intradayTradingToolStripMenuItem.Click += new System.EventHandler(this.intradayTradingToolStripMenuItem_Click);
            // 
            // IntradayOptimizationToolStripMenuItem
            // 
            this.IntradayOptimizationToolStripMenuItem.Name = "IntradayOptimizationToolStripMenuItem";
            this.IntradayOptimizationToolStripMenuItem.Size = new System.Drawing.Size(419, 44);
            this.IntradayOptimizationToolStripMenuItem.Text = "Intraday Optimization";
            this.IntradayOptimizationToolStripMenuItem.Click += new System.EventHandler(this.intradayToolStripMenuItem_Click);
            // 
            // btnOrderMatrix
            // 
            this.btnOrderMatrix.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnOrderMatrix.Location = new System.Drawing.Point(854, 385);
            this.btnOrderMatrix.Margin = new System.Windows.Forms.Padding(4);
            this.btnOrderMatrix.Name = "btnOrderMatrix";
            this.btnOrderMatrix.Size = new System.Drawing.Size(204, 103);
            this.btnOrderMatrix.TabIndex = 44;
            this.btnOrderMatrix.Text = "Order Matrix (one symbol)";
            this.btnOrderMatrix.UseVisualStyleBackColor = true;
            this.btnOrderMatrix.Click += new System.EventHandler(this.BtnOrderMatrix_Click);
            // 
            // dgvBarInterval2
            // 
            this.dgvBarInterval2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvBarInterval2.Location = new System.Drawing.Point(1866, 61);
            this.dgvBarInterval2.Name = "dgvBarInterval2";
            this.dgvBarInterval2.RowHeadersVisible = false;
            this.dgvBarInterval2.RowHeadersWidth = 82;
            this.dgvBarInterval2.RowTemplate.Height = 33;
            this.dgvBarInterval2.Size = new System.Drawing.Size(670, 534);
            this.dgvBarInterval2.TabIndex = 46;
            this.dgvBarInterval2.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvBarInterval2_CellValueChanged);
            // 
            // dgvTrSettings2
            // 
            this.dgvTrSettings2.AllowUserToDeleteRows = false;
            this.dgvTrSettings2.ColumnHeadersHeight = 80;
            this.dgvTrSettings2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvTrSettings2.EnableHeadersVisualStyles = false;
            this.dgvTrSettings2.Location = new System.Drawing.Point(29, 716);
            this.dgvTrSettings2.Name = "dgvTrSettings2";
            this.dgvTrSettings2.RowHeadersVisible = false;
            this.dgvTrSettings2.RowHeadersWidth = 82;
            this.dgvTrSettings2.RowTemplate.Height = 33;
            this.dgvTrSettings2.Size = new System.Drawing.Size(2507, 995);
            this.dgvTrSettings2.TabIndex = 47;
            this.dgvTrSettings2.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvTrSettings2_CellValueChanged);
            // 
            // dgvSymbols2
            // 
            this.dgvSymbols2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSymbols2.Location = new System.Drawing.Point(1182, 61);
            this.dgvSymbols2.Name = "dgvSymbols2";
            this.dgvSymbols2.RowHeadersVisible = false;
            this.dgvSymbols2.RowHeadersWidth = 82;
            this.dgvSymbols2.RowTemplate.Height = 33;
            this.dgvSymbols2.Size = new System.Drawing.Size(596, 534);
            this.dgvSymbols2.TabIndex = 45;
            this.dgvSymbols2.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvSymbols2_CellValueChanged);
            // 
            // HomeForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2585, 1754);
            this.Controls.Add(this.dgvTrSettings2);
            this.Controls.Add(this.dgvBarInterval2);
            this.Controls.Add(this.dgvSymbols2);
            this.Controls.Add(this.btnOrderMatrix);
            this.Controls.Add(this.groupRunMode);
            this.Controls.Add(this.btnSerialLoop);
            this.Controls.Add(this.btnSingleLoop);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.label_iterations);
            this.Controls.Add(this.label_ETA);
            this.Controls.Add(this.label_Stopwatch);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.menuStrip1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.menuStrip1;
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "HomeForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Optimization";
            this.Load += new System.EventHandler(this.HomeForm_Load);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.HomeForm_Paint);
            this.groupRunMode.ResumeLayout(false);
            this.groupRunMode.PerformLayout();
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBarInterval2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTrSettings2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSymbols2)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Label label_ETA;
        private System.Windows.Forms.Label label_Stopwatch;
        private System.Windows.Forms.Label label_iterations;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnSingleLoop;
        private System.Windows.Forms.Button btnSerialLoop;
        private System.Windows.Forms.RadioButton btnDelPrevAll;
        private System.Windows.Forms.RadioButton btnDelPrevNone;
        private System.Windows.Forms.GroupBox groupRunMode;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem dataManagementToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem importTextFileToolStripMenuItem;
        private System.Windows.Forms.RadioButton btnDelThisSym;
        private System.Windows.Forms.Button btnOrderMatrix;
        private System.Windows.Forms.ToolStripMenuItem orderMatrixLoopToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newSymRecordsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem optimizationFormToolStripMenuItem;
        private System.Windows.Forms.DataGridView dgvBarInterval2;
        private System.Windows.Forms.DataGridView dgvTrSettings2;
        private System.Windows.Forms.DataGridView dgvSymbols2;
        private System.Windows.Forms.ToolStripMenuItem diagnosticsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem volatilityToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem demo01ToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem poolResultsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem futuresSettingsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem symbolDataToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem corToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem summaryRankingToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem callAnotherHomeFormToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem dataSummonerToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem emailDevelFormToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem futuresContractRolloverToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem optionsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem orderAnalysisToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem IntradayOptimizationToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem intradayTradingToolStripMenuItem;
    }
}

