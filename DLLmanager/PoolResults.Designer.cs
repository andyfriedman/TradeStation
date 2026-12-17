namespace Optimization
{
    partial class PoolResults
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
            this.btnPooledSummary = new System.Windows.Forms.Button();
            this.dgvPool = new System.Windows.Forms.DataGridView();
            this.dgvSummary = new System.Windows.Forms.DataGridView();
            this.comboWinLoss = new System.Windows.Forms.ComboBox();
            this.btnSetFilter = new System.Windows.Forms.Button();
            this.btnClearFilter = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPool)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSummary)).BeginInit();
            this.SuspendLayout();
            // 
            // btnPooledSummary
            // 
            this.btnPooledSummary.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPooledSummary.Location = new System.Drawing.Point(55, 58);
            this.btnPooledSummary.Name = "btnPooledSummary";
            this.btnPooledSummary.Size = new System.Drawing.Size(287, 73);
            this.btnPooledSummary.TabIndex = 0;
            this.btnPooledSummary.Text = "Make Pooled Summary";
            this.btnPooledSummary.UseVisualStyleBackColor = true;
            this.btnPooledSummary.Click += new System.EventHandler(this.btnPooledSummary_Click);
            // 
            // dgvPool
            // 
            this.dgvPool.AllowUserToAddRows = false;
            this.dgvPool.AllowUserToDeleteRows = false;
            this.dgvPool.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPool.Location = new System.Drawing.Point(55, 191);
            this.dgvPool.MultiSelect = false;
            this.dgvPool.Name = "dgvPool";
            this.dgvPool.ReadOnly = true;
            this.dgvPool.RowHeadersVisible = false;
            this.dgvPool.RowHeadersWidth = 82;
            this.dgvPool.RowTemplate.Height = 33;
            this.dgvPool.Size = new System.Drawing.Size(235, 244);
            this.dgvPool.TabIndex = 1;
            this.dgvPool.SelectionChanged += new System.EventHandler(this.dgvPool_SelectionChanged);
            // 
            // dgvSummary
            // 
            this.dgvSummary.AllowUserToAddRows = false;
            this.dgvSummary.AllowUserToDeleteRows = false;
            this.dgvSummary.AllowUserToResizeRows = false;
            this.dgvSummary.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSummary.Location = new System.Drawing.Point(524, 191);
            this.dgvSummary.MultiSelect = false;
            this.dgvSummary.Name = "dgvSummary";
            this.dgvSummary.RowHeadersVisible = false;
            this.dgvSummary.RowHeadersWidth = 82;
            this.dgvSummary.Size = new System.Drawing.Size(1252, 1190);
            this.dgvSummary.TabIndex = 2;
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
            this.comboWinLoss.Location = new System.Drawing.Point(1495, 113);
            this.comboWinLoss.Name = "comboWinLoss";
            this.comboWinLoss.Size = new System.Drawing.Size(169, 33);
            this.comboWinLoss.TabIndex = 15;
            // 
            // btnSetFilter
            // 
            this.btnSetFilter.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSetFilter.Location = new System.Drawing.Point(1942, 113);
            this.btnSetFilter.Name = "btnSetFilter";
            this.btnSetFilter.Size = new System.Drawing.Size(160, 42);
            this.btnSetFilter.TabIndex = 14;
            this.btnSetFilter.Text = "Set filter";
            this.btnSetFilter.UseVisualStyleBackColor = true;
            this.btnSetFilter.Click += new System.EventHandler(this.btnSetFilter_Click);
            // 
            // btnClearFilter
            // 
            this.btnClearFilter.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnClearFilter.Location = new System.Drawing.Point(1942, 181);
            this.btnClearFilter.Name = "btnClearFilter";
            this.btnClearFilter.Size = new System.Drawing.Size(160, 42);
            this.btnClearFilter.TabIndex = 13;
            this.btnClearFilter.Text = "Clear filter";
            this.btnClearFilter.UseVisualStyleBackColor = true;
            this.btnClearFilter.Click += new System.EventHandler(this.btnClearFilter_Click);
            // 
            // PoolResults
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2544, 1888);
            this.Controls.Add(this.comboWinLoss);
            this.Controls.Add(this.btnSetFilter);
            this.Controls.Add(this.btnClearFilter);
            this.Controls.Add(this.dgvSummary);
            this.Controls.Add(this.dgvPool);
            this.Controls.Add(this.btnPooledSummary);
            this.Name = "PoolResults";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Pool Results";
            ((System.ComponentModel.ISupportInitialize)(this.dgvPool)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSummary)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Button btnPooledSummary;
        private System.Windows.Forms.DataGridView dgvPool;
        private System.Windows.Forms.DataGridView dgvSummary;
        private System.Windows.Forms.ComboBox comboWinLoss;
        private System.Windows.Forms.Button btnSetFilter;
        private System.Windows.Forms.Button btnClearFilter;
    }
}