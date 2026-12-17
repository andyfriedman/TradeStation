namespace Optimization
{
    partial class OptimizationResults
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
            this.dgvSummary = new System.Windows.Forms.DataGridView();
            this.dgvSymbol = new System.Windows.Forms.DataGridView();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.dgvMachine = new System.Windows.Forms.DataGridView();
            this.dgvOptimLoop = new System.Windows.Forms.DataGridView();
            this.label4 = new System.Windows.Forms.Label();
            this.btnUpdateSettings = new System.Windows.Forms.Button();
            this.btnClearFilter = new System.Windows.Forms.Button();
            this.btnSetFilter = new System.Windows.Forms.Button();
            this.comboWinLoss = new System.Windows.Forms.ComboBox();
            this.dgvSetSaved = new System.Windows.Forms.DataGridView();
            this.label5 = new System.Windows.Forms.Label();
            this.btnSaveRow = new System.Windows.Forms.Button();
            this.dgvSaved = new System.Windows.Forms.DataGridView();
            this.label6 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSummary)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSymbol)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMachine)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvOptimLoop)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSetSaved)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSaved)).BeginInit();
            this.SuspendLayout();
            // 
            // dgvSummary
            // 
            this.dgvSummary.AllowUserToAddRows = false;
            this.dgvSummary.AllowUserToDeleteRows = false;
            this.dgvSummary.AllowUserToResizeRows = false;
            this.dgvSummary.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSummary.Location = new System.Drawing.Point(546, 444);
            this.dgvSummary.MultiSelect = false;
            this.dgvSummary.Name = "dgvSummary";
            this.dgvSummary.ReadOnly = true;
            this.dgvSummary.RowHeadersVisible = false;
            this.dgvSummary.RowHeadersWidth = 82;
            this.dgvSummary.Size = new System.Drawing.Size(1300, 1190);
            this.dgvSummary.TabIndex = 0;
            this.dgvSummary.SelectionChanged += new System.EventHandler(this.DgvSummary_SelectionChanged);
            // 
            // dgvSymbol
            // 
            this.dgvSymbol.AllowUserToAddRows = false;
            this.dgvSymbol.AllowUserToDeleteRows = false;
            this.dgvSymbol.AllowUserToResizeRows = false;
            this.dgvSymbol.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSymbol.Location = new System.Drawing.Point(44, 550);
            this.dgvSymbol.MultiSelect = false;
            this.dgvSymbol.Name = "dgvSymbol";
            this.dgvSymbol.ReadOnly = true;
            this.dgvSymbol.RowHeadersVisible = false;
            this.dgvSymbol.RowHeadersWidth = 82;
            this.dgvSymbol.Size = new System.Drawing.Size(318, 830);
            this.dgvSymbol.TabIndex = 1;
            this.dgvSymbol.SelectionChanged += new System.EventHandler(this.Symbol_SelectionChanged);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(52, 484);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(281, 31);
            this.label1.TabIndex = 2;
            this.label1.Text = "Symbol (select Sym)";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(540, 387);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(825, 31);
            this.label2.TabIndex = 3;
            this.label2.Text = "Summaries of Serial Loop Optimization (select Data Set Index)";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label3.Location = new System.Drawing.Point(52, 147);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(346, 31);
            this.label3.TabIndex = 4;
            this.label3.Text = "Machine (select Machine)";
            // 
            // dgvMachine
            // 
            this.dgvMachine.AllowUserToAddRows = false;
            this.dgvMachine.AllowUserToDeleteRows = false;
            this.dgvMachine.AllowUserToResizeRows = false;
            this.dgvMachine.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvMachine.Location = new System.Drawing.Point(44, 204);
            this.dgvMachine.MultiSelect = false;
            this.dgvMachine.Name = "dgvMachine";
            this.dgvMachine.ReadOnly = true;
            this.dgvMachine.RowHeadersVisible = false;
            this.dgvMachine.RowHeadersWidth = 82;
            this.dgvMachine.Size = new System.Drawing.Size(318, 248);
            this.dgvMachine.TabIndex = 5;
            this.dgvMachine.SelectionChanged += new System.EventHandler(this.Machine_SelectionChanged);
            // 
            // dgvOptimLoop
            // 
            this.dgvOptimLoop.AllowUserToAddRows = false;
            this.dgvOptimLoop.AllowUserToDeleteRows = false;
            this.dgvOptimLoop.AllowUserToResizeRows = false;
            this.dgvOptimLoop.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvOptimLoop.Location = new System.Drawing.Point(210, 1744);
            this.dgvOptimLoop.MultiSelect = false;
            this.dgvOptimLoop.Name = "dgvOptimLoop";
            this.dgvOptimLoop.ReadOnly = true;
            this.dgvOptimLoop.RowHeadersWidth = 82;
            this.dgvOptimLoop.Size = new System.Drawing.Size(2136, 208);
            this.dgvOptimLoop.TabIndex = 6;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label4.Location = new System.Drawing.Point(204, 1681);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(460, 31);
            this.label4.TabIndex = 7;
            this.label4.Text = "Settings - OptimLoop (select Row)";
            // 
            // btnUpdateSettings
            // 
            this.btnUpdateSettings.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnUpdateSettings.Location = new System.Drawing.Point(22, 1744);
            this.btnUpdateSettings.Name = "btnUpdateSettings";
            this.btnUpdateSettings.Size = new System.Drawing.Size(172, 208);
            this.btnUpdateSettings.TabIndex = 8;
            this.btnUpdateSettings.Text = "Copy to TrSettings Table";
            this.btnUpdateSettings.UseVisualStyleBackColor = true;
            this.btnUpdateSettings.Click += new System.EventHandler(this.BtnUpdateSettings_Click);
            // 
            // btnClearFilter
            // 
            this.btnClearFilter.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnClearFilter.Location = new System.Drawing.Point(1888, 513);
            this.btnClearFilter.Name = "btnClearFilter";
            this.btnClearFilter.Size = new System.Drawing.Size(160, 42);
            this.btnClearFilter.TabIndex = 10;
            this.btnClearFilter.Text = "Clear filter";
            this.btnClearFilter.UseVisualStyleBackColor = true;
            this.btnClearFilter.Click += new System.EventHandler(this.BtnClearFilter_Click);
            // 
            // btnSetFilter
            // 
            this.btnSetFilter.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSetFilter.Location = new System.Drawing.Point(1888, 445);
            this.btnSetFilter.Name = "btnSetFilter";
            this.btnSetFilter.Size = new System.Drawing.Size(160, 42);
            this.btnSetFilter.TabIndex = 11;
            this.btnSetFilter.Text = "Set filter";
            this.btnSetFilter.UseVisualStyleBackColor = true;
            this.btnSetFilter.Click += new System.EventHandler(this.BtnSetFilter_Click);
            // 
            // comboWinLoss
            // 
            this.comboWinLoss.FormattingEnabled = true;
            this.comboWinLoss.Items.AddRange(new object[] {
            "0.45",
            "0.5",
            "0.55",
            "0.6",
            "0.65",
            "0.7",
            "0.75"});
            this.comboWinLoss.Location = new System.Drawing.Point(1539, 385);
            this.comboWinLoss.Name = "comboWinLoss";
            this.comboWinLoss.Size = new System.Drawing.Size(169, 33);
            this.comboWinLoss.TabIndex = 12;
            // 
            // dgvSetSaved
            // 
            this.dgvSetSaved.AllowUserToAddRows = false;
            this.dgvSetSaved.AllowUserToDeleteRows = false;
            this.dgvSetSaved.AllowUserToResizeRows = false;
            this.dgvSetSaved.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSetSaved.Location = new System.Drawing.Point(210, 2049);
            this.dgvSetSaved.MultiSelect = false;
            this.dgvSetSaved.Name = "dgvSetSaved";
            this.dgvSetSaved.ReadOnly = true;
            this.dgvSetSaved.RowHeadersWidth = 82;
            this.dgvSetSaved.Size = new System.Drawing.Size(2136, 208);
            this.dgvSetSaved.TabIndex = 13;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label5.Location = new System.Drawing.Point(204, 1982);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(343, 31);
            this.label5.TabIndex = 14;
            this.label5.Text = "Saved Interation Settings";
            // 
            // btnSaveRow
            // 
            this.btnSaveRow.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSaveRow.Location = new System.Drawing.Point(1888, 163);
            this.btnSaveRow.Name = "btnSaveRow";
            this.btnSaveRow.Size = new System.Drawing.Size(160, 66);
            this.btnSaveRow.TabIndex = 15;
            this.btnSaveRow.Text = "Save row";
            this.btnSaveRow.UseVisualStyleBackColor = true;
            this.btnSaveRow.Click += new System.EventHandler(this.BtnSaveRow_Click);
            // 
            // dgvSaved
            // 
            this.dgvSaved.AllowUserToAddRows = false;
            this.dgvSaved.AllowUserToDeleteRows = false;
            this.dgvSaved.AllowUserToResizeRows = false;
            this.dgvSaved.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSaved.Location = new System.Drawing.Point(546, 72);
            this.dgvSaved.MultiSelect = false;
            this.dgvSaved.Name = "dgvSaved";
            this.dgvSaved.ReadOnly = true;
            this.dgvSaved.RowHeadersVisible = false;
            this.dgvSaved.RowHeadersWidth = 82;
            this.dgvSaved.Size = new System.Drawing.Size(1300, 278);
            this.dgvSaved.TabIndex = 16;
            this.dgvSaved.SelectionChanged += new System.EventHandler(this.DgvSaved_SelectionChanged);
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label6.Location = new System.Drawing.Point(540, 29);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(166, 31);
            this.label6.TabIndex = 17;
            this.label6.Text = "Saved rows";
            // 
            // OptimizationResults
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2558, 2316);
            this.Controls.Add(this.label6);
            this.Controls.Add(this.dgvSaved);
            this.Controls.Add(this.btnSaveRow);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.dgvSetSaved);
            this.Controls.Add(this.comboWinLoss);
            this.Controls.Add(this.btnSetFilter);
            this.Controls.Add(this.btnClearFilter);
            this.Controls.Add(this.btnUpdateSettings);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.dgvOptimLoop);
            this.Controls.Add(this.dgvMachine);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.dgvSymbol);
            this.Controls.Add(this.dgvSummary);
            this.Name = "OptimizationResults";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Optimization Results";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.OptimizationResults_FormClosing);
            ((System.ComponentModel.ISupportInitialize)(this.dgvSummary)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSymbol)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMachine)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvOptimLoop)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSetSaved)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSaved)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView dgvSummary;
        private System.Windows.Forms.DataGridView dgvSymbol;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.DataGridView dgvMachine;
        private System.Windows.Forms.DataGridView dgvOptimLoop;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Button btnUpdateSettings;
        private System.Windows.Forms.Button btnClearFilter;
        private System.Windows.Forms.Button btnSetFilter;
        private System.Windows.Forms.ComboBox comboWinLoss;
        private System.Windows.Forms.DataGridView dgvSetSaved;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Button btnSaveRow;
        private System.Windows.Forms.DataGridView dgvSaved;
        private System.Windows.Forms.Label label6;
    }
}