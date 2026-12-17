namespace Optimization
{
    partial class Options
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
            this.btnSelectOptions = new System.Windows.Forms.Button();
            this.btnImportCharts = new System.Windows.Forms.Button();
            this.btnAllVolatility = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.dgvSelected = new System.Windows.Forms.DataGridView();
            this.btnSQL = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSelected)).BeginInit();
            this.SuspendLayout();
            // 
            // btnSelectOptions
            // 
            this.btnSelectOptions.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSelectOptions.Location = new System.Drawing.Point(945, 103);
            this.btnSelectOptions.Name = "btnSelectOptions";
            this.btnSelectOptions.Size = new System.Drawing.Size(378, 98);
            this.btnSelectOptions.TabIndex = 0;
            this.btnSelectOptions.Text = "Select Options";
            this.btnSelectOptions.UseVisualStyleBackColor = true;
            this.btnSelectOptions.Click += new System.EventHandler(this.BtnSelectOptions_Click);
            // 
            // btnImportCharts
            // 
            this.btnImportCharts.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnImportCharts.Location = new System.Drawing.Point(78, 103);
            this.btnImportCharts.Name = "btnImportCharts";
            this.btnImportCharts.Size = new System.Drawing.Size(378, 98);
            this.btnImportCharts.TabIndex = 2;
            this.btnImportCharts.Text = "Import all charts";
            this.btnImportCharts.UseVisualStyleBackColor = true;
            this.btnImportCharts.Click += new System.EventHandler(this.BtnImportCharts_Click);
            // 
            // btnAllVolatility
            // 
            this.btnAllVolatility.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAllVolatility.Location = new System.Drawing.Point(511, 103);
            this.btnAllVolatility.Name = "btnAllVolatility";
            this.btnAllVolatility.Size = new System.Drawing.Size(378, 98);
            this.btnAllVolatility.TabIndex = 3;
            this.btnAllVolatility.Text = "Compute Volatility - All Symbols";
            this.btnAllVolatility.UseVisualStyleBackColor = true;
            this.btnAllVolatility.Click += new System.EventHandler(this.BtnAllVolatility_Click);
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.Location = new System.Drawing.Point(1033, 260);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(171, 33);
            this.lblStatus.TabIndex = 1;
            this.lblStatus.Text = "Status: idle";
            // 
            // dgvSelected
            // 
            this.dgvSelected.AllowUserToAddRows = false;
            this.dgvSelected.AllowUserToDeleteRows = false;
            this.dgvSelected.AllowUserToResizeRows = false;
            this.dgvSelected.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSelected.Location = new System.Drawing.Point(62, 371);
            this.dgvSelected.MultiSelect = false;
            this.dgvSelected.Name = "dgvSelected";
            this.dgvSelected.ReadOnly = true;
            this.dgvSelected.RowHeadersVisible = false;
            this.dgvSelected.RowHeadersWidth = 82;
            this.dgvSelected.RowTemplate.Height = 33;
            this.dgvSelected.Size = new System.Drawing.Size(2774, 722);
            this.dgvSelected.TabIndex = 4;
            // 
            // btnSQL
            // 
            this.btnSQL.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSQL.Location = new System.Drawing.Point(1374, 103);
            this.btnSQL.Name = "btnSQL";
            this.btnSQL.Size = new System.Drawing.Size(378, 98);
            this.btnSQL.TabIndex = 5;
            this.btnSQL.Text = "Results to Database Table";
            this.btnSQL.UseVisualStyleBackColor = true;
            this.btnSQL.Click += new System.EventHandler(this.btnSQL_Click);
            // 
            // Options
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2920, 1218);
            this.Controls.Add(this.btnSQL);
            this.Controls.Add(this.dgvSelected);
            this.Controls.Add(this.btnAllVolatility);
            this.Controls.Add(this.btnImportCharts);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.btnSelectOptions);
            this.Name = "Options";
            this.Text = "Options";
            ((System.ComponentModel.ISupportInitialize)(this.dgvSelected)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnSelectOptions;
        private System.Windows.Forms.Button btnImportCharts;
        private System.Windows.Forms.Button btnAllVolatility;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.DataGridView dgvSelected;
        private System.Windows.Forms.Button btnSQL;
    }
}