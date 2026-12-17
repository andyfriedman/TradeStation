
namespace MetaTechIntraday
{
    partial class IntradayOptimizationFORM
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(IntradayOptimizationFORM));
            this.dgvAny = new System.Windows.Forms.DataGridView();
            this.lblElapsedTime = new System.Windows.Forms.Label();
            this.BtnOptimize = new System.Windows.Forms.Button();
            this.Btn_GetQuote = new System.Windows.Forms.Button();
            this.Btn_Buy = new System.Windows.Forms.Button();
            this.Btn_GetPositions = new System.Windows.Forms.Button();
            this.Btn_Sell = new System.Windows.Forms.Button();
            this.BtnSimTrade = new System.Windows.Forms.Button();
            this.Btn_ConfirmOrder = new System.Windows.Forms.Button();
            this.Btn_GetOrders = new System.Windows.Forms.Button();
            this.btn_BuySellTest = new System.Windows.Forms.Button();
            this.WarningLabel = new System.Windows.Forms.Label();
            this.CumulativeLabel = new System.Windows.Forms.Label();
            this.dgvTrSettings2 = new System.Windows.Forms.DataGridView();
            this.Btn_BarChart = new System.Windows.Forms.Button();
            this.lblTimeNow = new System.Windows.Forms.Label();
            this.Btn_Short = new System.Windows.Forms.Button();
            this.Btn_Cover = new System.Windows.Forms.Button();
            this.btn_SeqStrat = new System.Windows.Forms.Button();
            this.BtnNewSimTrade = new System.Windows.Forms.Button();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aTRAndSlopeUpdateToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAny)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTrSettings2)).BeginInit();
            this.menuStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // dgvAny
            // 
            this.dgvAny.AllowUserToAddRows = false;
            this.dgvAny.AllowUserToDeleteRows = false;
            this.dgvAny.AllowUserToResizeRows = false;
            this.dgvAny.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvAny.Location = new System.Drawing.Point(32, 857);
            this.dgvAny.Name = "dgvAny";
            this.dgvAny.ReadOnly = true;
            this.dgvAny.RowHeadersVisible = false;
            this.dgvAny.RowHeadersWidth = 82;
            this.dgvAny.RowTemplate.Height = 33;
            this.dgvAny.Size = new System.Drawing.Size(2082, 392);
            this.dgvAny.TabIndex = 0;
            // 
            // lblElapsedTime
            // 
            this.lblElapsedTime.AutoSize = true;
            this.lblElapsedTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblElapsedTime.Location = new System.Drawing.Point(1432, 223);
            this.lblElapsedTime.Name = "lblElapsedTime";
            this.lblElapsedTime.Size = new System.Drawing.Size(179, 31);
            this.lblElapsedTime.TabIndex = 1;
            this.lblElapsedTime.Text = "Elapsed Time";
            // 
            // BtnOptimize
            // 
            this.BtnOptimize.Enabled = false;
            this.BtnOptimize.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnOptimize.Location = new System.Drawing.Point(1743, 1412);
            this.BtnOptimize.Name = "BtnOptimize";
            this.BtnOptimize.Size = new System.Drawing.Size(185, 91);
            this.BtnOptimize.TabIndex = 2;
            this.BtnOptimize.Text = "Optimize";
            this.BtnOptimize.UseVisualStyleBackColor = true;
            this.BtnOptimize.Click += new System.EventHandler(this.BtnOptimize_Click);
            // 
            // Btn_GetQuote
            // 
            this.Btn_GetQuote.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_GetQuote.Location = new System.Drawing.Point(99, 1295);
            this.Btn_GetQuote.Name = "Btn_GetQuote";
            this.Btn_GetQuote.Size = new System.Drawing.Size(185, 91);
            this.Btn_GetQuote.TabIndex = 3;
            this.Btn_GetQuote.Text = "Get Quote";
            this.Btn_GetQuote.UseVisualStyleBackColor = true;
            this.Btn_GetQuote.Click += new System.EventHandler(this.Btn_GetQuote_Click);
            // 
            // Btn_Buy
            // 
            this.Btn_Buy.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_Buy.Location = new System.Drawing.Point(367, 1295);
            this.Btn_Buy.Name = "Btn_Buy";
            this.Btn_Buy.Size = new System.Drawing.Size(185, 91);
            this.Btn_Buy.TabIndex = 4;
            this.Btn_Buy.Text = "Buy";
            this.Btn_Buy.UseVisualStyleBackColor = true;
            this.Btn_Buy.Click += new System.EventHandler(this.Btn_Buy_Click);
            // 
            // Btn_GetPositions
            // 
            this.Btn_GetPositions.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_GetPositions.Location = new System.Drawing.Point(1045, 1295);
            this.Btn_GetPositions.Name = "Btn_GetPositions";
            this.Btn_GetPositions.Size = new System.Drawing.Size(185, 91);
            this.Btn_GetPositions.TabIndex = 5;
            this.Btn_GetPositions.Text = "Get Positions";
            this.Btn_GetPositions.UseVisualStyleBackColor = true;
            this.Btn_GetPositions.Click += new System.EventHandler(this.Btn_GetPositions_Click);
            // 
            // Btn_Sell
            // 
            this.Btn_Sell.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_Sell.Location = new System.Drawing.Point(367, 1412);
            this.Btn_Sell.Name = "Btn_Sell";
            this.Btn_Sell.Size = new System.Drawing.Size(185, 91);
            this.Btn_Sell.TabIndex = 6;
            this.Btn_Sell.Text = "Sell";
            this.Btn_Sell.UseVisualStyleBackColor = true;
            this.Btn_Sell.Click += new System.EventHandler(this.Btn_Sell_Click);
            // 
            // BtnSimTrade
            // 
            this.BtnSimTrade.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnSimTrade.Location = new System.Drawing.Point(385, 96);
            this.BtnSimTrade.Name = "BtnSimTrade";
            this.BtnSimTrade.Size = new System.Drawing.Size(185, 91);
            this.BtnSimTrade.TabIndex = 7;
            this.BtnSimTrade.Text = "Sim Trade";
            this.BtnSimTrade.UseVisualStyleBackColor = true;
            this.BtnSimTrade.Click += new System.EventHandler(this.BtnSimTrade_Click);
            // 
            // Btn_ConfirmOrder
            // 
            this.Btn_ConfirmOrder.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_ConfirmOrder.Location = new System.Drawing.Point(1288, 1295);
            this.Btn_ConfirmOrder.Name = "Btn_ConfirmOrder";
            this.Btn_ConfirmOrder.Size = new System.Drawing.Size(185, 91);
            this.Btn_ConfirmOrder.TabIndex = 8;
            this.Btn_ConfirmOrder.Text = "Confirm Order";
            this.Btn_ConfirmOrder.UseVisualStyleBackColor = true;
            this.Btn_ConfirmOrder.Click += new System.EventHandler(this.Btn_ConfirmOrder_Click);
            // 
            // Btn_GetOrders
            // 
            this.Btn_GetOrders.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_GetOrders.Location = new System.Drawing.Point(1288, 1421);
            this.Btn_GetOrders.Name = "Btn_GetOrders";
            this.Btn_GetOrders.Size = new System.Drawing.Size(185, 91);
            this.Btn_GetOrders.TabIndex = 9;
            this.Btn_GetOrders.Text = "Get Orders";
            this.Btn_GetOrders.UseVisualStyleBackColor = true;
            this.Btn_GetOrders.Click += new System.EventHandler(this.Btn_GetOrders_Click);
            // 
            // btn_BuySellTest
            // 
            this.btn_BuySellTest.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_BuySellTest.Location = new System.Drawing.Point(117, 96);
            this.btn_BuySellTest.Name = "btn_BuySellTest";
            this.btn_BuySellTest.Size = new System.Drawing.Size(185, 91);
            this.btn_BuySellTest.TabIndex = 10;
            this.btn_BuySellTest.Text = "Buy-Sell Test Toggle";
            this.btn_BuySellTest.UseVisualStyleBackColor = true;
            this.btn_BuySellTest.Click += new System.EventHandler(this.btn_BuySellTest_Click);
            // 
            // WarningLabel
            // 
            this.WarningLabel.AutoSize = true;
            this.WarningLabel.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.WarningLabel.Location = new System.Drawing.Point(112, 223);
            this.WarningLabel.Name = "WarningLabel";
            this.WarningLabel.Size = new System.Drawing.Size(192, 31);
            this.WarningLabel.TabIndex = 11;
            this.WarningLabel.Text = "WarningLabel";
            // 
            // CumulativeLabel
            // 
            this.CumulativeLabel.AutoSize = true;
            this.CumulativeLabel.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CumulativeLabel.Location = new System.Drawing.Point(718, 223);
            this.CumulativeLabel.Name = "CumulativeLabel";
            this.CumulativeLabel.Size = new System.Drawing.Size(231, 31);
            this.CumulativeLabel.TabIndex = 12;
            this.CumulativeLabel.Text = "CumulativeLabel";
            // 
            // dgvTrSettings2
            // 
            this.dgvTrSettings2.AllowUserToDeleteRows = false;
            this.dgvTrSettings2.ColumnHeadersHeight = 80;
            this.dgvTrSettings2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvTrSettings2.EnableHeadersVisualStyles = false;
            this.dgvTrSettings2.Location = new System.Drawing.Point(32, 347);
            this.dgvTrSettings2.Name = "dgvTrSettings2";
            this.dgvTrSettings2.RowHeadersVisible = false;
            this.dgvTrSettings2.RowHeadersWidth = 82;
            this.dgvTrSettings2.RowTemplate.Height = 33;
            this.dgvTrSettings2.Size = new System.Drawing.Size(2082, 460);
            this.dgvTrSettings2.TabIndex = 48;
            this.dgvTrSettings2.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvTrSettings2_CellValueChanged);
            // 
            // Btn_BarChart
            // 
            this.Btn_BarChart.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_BarChart.Location = new System.Drawing.Point(1498, 1295);
            this.Btn_BarChart.Name = "Btn_BarChart";
            this.Btn_BarChart.Size = new System.Drawing.Size(185, 91);
            this.Btn_BarChart.TabIndex = 49;
            this.Btn_BarChart.Text = "BarChart";
            this.Btn_BarChart.UseVisualStyleBackColor = true;
            this.Btn_BarChart.Click += new System.EventHandler(this.Btn_BarChart_Click);
            // 
            // lblTimeNow
            // 
            this.lblTimeNow.AutoSize = true;
            this.lblTimeNow.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeNow.Location = new System.Drawing.Point(1432, 279);
            this.lblTimeNow.Name = "lblTimeNow";
            this.lblTimeNow.Size = new System.Drawing.Size(136, 31);
            this.lblTimeNow.TabIndex = 50;
            this.lblTimeNow.Text = "Time Now";
            // 
            // Btn_Short
            // 
            this.Btn_Short.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_Short.Location = new System.Drawing.Point(612, 1295);
            this.Btn_Short.Name = "Btn_Short";
            this.Btn_Short.Size = new System.Drawing.Size(185, 91);
            this.Btn_Short.TabIndex = 51;
            this.Btn_Short.Text = "Short";
            this.Btn_Short.UseVisualStyleBackColor = true;
            this.Btn_Short.Click += new System.EventHandler(this.Btn_Short_Click);
            // 
            // Btn_Cover
            // 
            this.Btn_Cover.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_Cover.Location = new System.Drawing.Point(612, 1412);
            this.Btn_Cover.Name = "Btn_Cover";
            this.Btn_Cover.Size = new System.Drawing.Size(185, 91);
            this.Btn_Cover.TabIndex = 52;
            this.Btn_Cover.Text = "Cover";
            this.Btn_Cover.UseVisualStyleBackColor = true;
            this.Btn_Cover.Click += new System.EventHandler(this.Btn_Cover_Click);
            // 
            // btn_SeqStrat
            // 
            this.btn_SeqStrat.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_SeqStrat.Location = new System.Drawing.Point(1288, 1555);
            this.btn_SeqStrat.Name = "btn_SeqStrat";
            this.btn_SeqStrat.Size = new System.Drawing.Size(185, 91);
            this.btn_SeqStrat.TabIndex = 53;
            this.btn_SeqStrat.Text = "Seq Strat";
            this.btn_SeqStrat.UseVisualStyleBackColor = true;
            this.btn_SeqStrat.Click += new System.EventHandler(this.btn_SeqStrat_Click);
            // 
            // BtnNewSimTrade
            // 
            this.BtnNewSimTrade.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnNewSimTrade.Location = new System.Drawing.Point(621, 96);
            this.BtnNewSimTrade.Name = "BtnNewSimTrade";
            this.BtnNewSimTrade.Size = new System.Drawing.Size(185, 91);
            this.BtnNewSimTrade.TabIndex = 54;
            this.BtnNewSimTrade.Text = "New Sim Trade";
            this.BtnNewSimTrade.UseVisualStyleBackColor = true;
            this.BtnNewSimTrade.Click += new System.EventHandler(this.BtnNewSimTrade_Click);
            // 
            // menuStrip1
            // 
            this.menuStrip1.GripMargin = new System.Windows.Forms.Padding(2, 2, 0, 2);
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(32, 32);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(2174, 42);
            this.menuStrip1.TabIndex = 55;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            this.fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.aTRAndSlopeUpdateToolStripMenuItem1});
            this.fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            this.fileToolStripMenuItem.Size = new System.Drawing.Size(72, 38);
            this.fileToolStripMenuItem.Text = "File";
            // 
            // aTRAndSlopeUpdateToolStripMenuItem1
            // 
            this.aTRAndSlopeUpdateToolStripMenuItem1.Name = "aTRAndSlopeUpdateToolStripMenuItem1";
            this.aTRAndSlopeUpdateToolStripMenuItem1.Size = new System.Drawing.Size(385, 44);
            this.aTRAndSlopeUpdateToolStripMenuItem1.Text = "ATR and Slope update";
            this.aTRAndSlopeUpdateToolStripMenuItem1.Click += new System.EventHandler(this.ATRandSlopeUpdateToolStripMenuItem1_Click);
            // 
            // IntradayOptimizationFORM
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2174, 1682);
            this.Controls.Add(this.BtnNewSimTrade);
            this.Controls.Add(this.btn_SeqStrat);
            this.Controls.Add(this.Btn_Cover);
            this.Controls.Add(this.Btn_Short);
            this.Controls.Add(this.lblTimeNow);
            this.Controls.Add(this.Btn_BarChart);
            this.Controls.Add(this.dgvTrSettings2);
            this.Controls.Add(this.CumulativeLabel);
            this.Controls.Add(this.WarningLabel);
            this.Controls.Add(this.btn_BuySellTest);
            this.Controls.Add(this.Btn_GetOrders);
            this.Controls.Add(this.Btn_ConfirmOrder);
            this.Controls.Add(this.BtnSimTrade);
            this.Controls.Add(this.Btn_Sell);
            this.Controls.Add(this.Btn_GetPositions);
            this.Controls.Add(this.Btn_Buy);
            this.Controls.Add(this.Btn_GetQuote);
            this.Controls.Add(this.BtnOptimize);
            this.Controls.Add(this.lblElapsedTime);
            this.Controls.Add(this.dgvAny);
            this.Controls.Add(this.menuStrip1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "IntradayOptimizationFORM";
            this.Text = "Intraday Optimization";
            ((System.ComponentModel.ISupportInitialize)(this.dgvAny)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTrSettings2)).EndInit();
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Button BtnOptimize;
        public System.Windows.Forms.Label lblElapsedTime;
        public System.Windows.Forms.DataGridView dgvAny;
        private System.Windows.Forms.Button Btn_GetQuote;
        private System.Windows.Forms.Button Btn_Buy;
        private System.Windows.Forms.Button Btn_GetPositions;
        private System.Windows.Forms.Button Btn_Sell;
        private System.Windows.Forms.Button BtnSimTrade;
        private System.Windows.Forms.Button Btn_ConfirmOrder;
        private System.Windows.Forms.Button Btn_GetOrders;
        private System.Windows.Forms.Button btn_BuySellTest;
        private System.Windows.Forms.Label WarningLabel;
        private System.Windows.Forms.Label CumulativeLabel;
        private System.Windows.Forms.DataGridView dgvTrSettings2;
        private System.Windows.Forms.Button Btn_BarChart;
        public System.Windows.Forms.Label lblTimeNow;
        private System.Windows.Forms.Button Btn_Short;
        private System.Windows.Forms.Button Btn_Cover;
        private System.Windows.Forms.Button btn_SeqStrat;
        private System.Windows.Forms.Button BtnNewSimTrade;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aTRAndSlopeUpdateToolStripMenuItem1;
    }
}

