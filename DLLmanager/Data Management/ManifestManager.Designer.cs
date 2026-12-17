namespace Optimization.Data_Management
{
    partial class ManifestManager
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
            this.dgvManifest = new System.Windows.Forms.DataGridView();
            this.BtnPopulate = new System.Windows.Forms.Button();
            this.btnMainLoop = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.BtnCopyChartData = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvManifest)).BeginInit();
            this.SuspendLayout();
            // 
            // dgvManifest
            // 
            this.dgvManifest.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvManifest.Location = new System.Drawing.Point(56, 28);
            this.dgvManifest.Name = "dgvManifest";
            this.dgvManifest.RowHeadersVisible = false;
            this.dgvManifest.RowHeadersWidth = 82;
            this.dgvManifest.RowTemplate.Height = 33;
            this.dgvManifest.Size = new System.Drawing.Size(1440, 948);
            this.dgvManifest.TabIndex = 46;
            this.dgvManifest.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvManifest_CellValueChanged);
            // 
            // BtnPopulate
            // 
            this.BtnPopulate.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnPopulate.Location = new System.Drawing.Point(56, 1007);
            this.BtnPopulate.Name = "BtnPopulate";
            this.BtnPopulate.Size = new System.Drawing.Size(334, 64);
            this.BtnPopulate.TabIndex = 47;
            this.BtnPopulate.Text = "Re-Populate Grid as New";
            this.BtnPopulate.UseVisualStyleBackColor = true;
            this.BtnPopulate.Click += new System.EventHandler(this.BtnPopulate_Click);
            // 
            // btnMainLoop
            // 
            this.btnMainLoop.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMainLoop.Location = new System.Drawing.Point(56, 1183);
            this.btnMainLoop.Name = "btnMainLoop";
            this.btnMainLoop.Size = new System.Drawing.Size(334, 64);
            this.btnMainLoop.TabIndex = 48;
            this.btnMainLoop.Text = "Loop Start Stop";
            this.btnMainLoop.UseVisualStyleBackColor = true;
            this.btnMainLoop.Click += new System.EventHandler(this.LoopStartStop);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(516, 1040);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(92, 31);
            this.label1.TabIndex = 49;
            this.label1.Text = "label1";
            // 
            // BtnCopyChartData
            // 
            this.BtnCopyChartData.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnCopyChartData.Location = new System.Drawing.Point(56, 1095);
            this.BtnCopyChartData.Name = "BtnCopyChartData";
            this.BtnCopyChartData.Size = new System.Drawing.Size(334, 64);
            this.BtnCopyChartData.TabIndex = 50;
            this.BtnCopyChartData.Text = "Re-Copy Chart Data";
            this.BtnCopyChartData.UseVisualStyleBackColor = true;
            this.BtnCopyChartData.Click += new System.EventHandler(this.BtnCopyChartData_Click);
            // 
            // ManifestManager
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1606, 1286);
            this.Controls.Add(this.BtnCopyChartData);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.btnMainLoop);
            this.Controls.Add(this.BtnPopulate);
            this.Controls.Add(this.dgvManifest);
            this.Name = "ManifestManager";
            this.Text = "Manifest Manager";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.ManifestManager_FormClosing);
            ((System.ComponentModel.ISupportInitialize)(this.dgvManifest)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView dgvManifest;
        private System.Windows.Forms.Button BtnPopulate;
        private System.Windows.Forms.Button btnMainLoop;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button BtnCopyChartData;
    }
}