namespace DataImporter
{
    partial class DataImporterForm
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
            this.btnImport = new System.Windows.Forms.Button();
            this.pnlProgress = new System.Windows.Forms.Panel();
            this.lblProgress = new System.Windows.Forms.Label();
            this.pgbImport = new System.Windows.Forms.ProgressBar();
            this.groupRunMode = new System.Windows.Forms.GroupBox();
            this.btnDelPrevYes = new System.Windows.Forms.RadioButton();
            this.btnDelPrevNo = new System.Windows.Forms.RadioButton();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.txtDaysBack = new System.Windows.Forms.TextBox();
            this.label5 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.cmbTimeUnit = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.txtInterval = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.txtSymbol = new System.Windows.Forms.TextBox();
            this.btnBatch = new System.Windows.Forms.Button();
            this.pnlProgress.SuspendLayout();
            this.groupRunMode.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnImport
            // 
            this.btnImport.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnImport.Location = new System.Drawing.Point(566, 206);
            this.btnImport.Margin = new System.Windows.Forms.Padding(6);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(244, 90);
            this.btnImport.TabIndex = 6;
            this.btnImport.Text = "Import (one)";
            this.btnImport.UseVisualStyleBackColor = true;
            this.btnImport.Click += new System.EventHandler(this.btnImport_Click);
            // 
            // pnlProgress
            // 
            this.pnlProgress.Controls.Add(this.lblProgress);
            this.pnlProgress.Controls.Add(this.pgbImport);
            this.pnlProgress.Location = new System.Drawing.Point(30, 342);
            this.pnlProgress.Margin = new System.Windows.Forms.Padding(6);
            this.pnlProgress.Name = "pnlProgress";
            this.pnlProgress.Size = new System.Drawing.Size(1552, 137);
            this.pnlProgress.TabIndex = 3;
            this.pnlProgress.Visible = false;
            // 
            // lblProgress
            // 
            this.lblProgress.AutoSize = true;
            this.lblProgress.Location = new System.Drawing.Point(0, 27);
            this.lblProgress.Margin = new System.Windows.Forms.Padding(0);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Size = new System.Drawing.Size(205, 25);
            this.lblProgress.TabIndex = 1;
            this.lblProgress.Text = "Download Progress:";
            // 
            // pgbImport
            // 
            this.pgbImport.Location = new System.Drawing.Point(0, 58);
            this.pgbImport.Margin = new System.Windows.Forms.Padding(6);
            this.pgbImport.Name = "pgbImport";
            this.pgbImport.Size = new System.Drawing.Size(1552, 44);
            this.pgbImport.Step = 1;
            this.pgbImport.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.pgbImport.TabIndex = 0;
            // 
            // groupRunMode
            // 
            this.groupRunMode.Controls.Add(this.btnDelPrevYes);
            this.groupRunMode.Controls.Add(this.btnDelPrevNo);
            this.groupRunMode.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupRunMode.Location = new System.Drawing.Point(36, 21);
            this.groupRunMode.Margin = new System.Windows.Forms.Padding(4);
            this.groupRunMode.Name = "groupRunMode";
            this.groupRunMode.Padding = new System.Windows.Forms.Padding(4);
            this.groupRunMode.Size = new System.Drawing.Size(436, 108);
            this.groupRunMode.TabIndex = 7;
            this.groupRunMode.TabStop = false;
            this.groupRunMode.Text = "Delete all prev records?";
            // 
            // btnDelPrevYes
            // 
            this.btnDelPrevYes.AutoSize = true;
            this.btnDelPrevYes.Checked = true;
            this.btnDelPrevYes.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDelPrevYes.Location = new System.Drawing.Point(32, 54);
            this.btnDelPrevYes.Margin = new System.Windows.Forms.Padding(4);
            this.btnDelPrevYes.Name = "btnDelPrevYes";
            this.btnDelPrevYes.Size = new System.Drawing.Size(87, 34);
            this.btnDelPrevYes.TabIndex = 6;
            this.btnDelPrevYes.TabStop = true;
            this.btnDelPrevYes.Text = "Yes";
            this.btnDelPrevYes.UseVisualStyleBackColor = true;
            // 
            // btnDelPrevNo
            // 
            this.btnDelPrevNo.AutoSize = true;
            this.btnDelPrevNo.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDelPrevNo.Location = new System.Drawing.Point(190, 54);
            this.btnDelPrevNo.Margin = new System.Windows.Forms.Padding(4);
            this.btnDelPrevNo.Name = "btnDelPrevNo";
            this.btnDelPrevNo.Size = new System.Drawing.Size(77, 34);
            this.btnDelPrevNo.TabIndex = 7;
            this.btnDelPrevNo.Text = "No";
            this.btnDelPrevNo.UseVisualStyleBackColor = true;
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.txtDaysBack);
            this.groupBox1.Controls.Add(this.label5);
            this.groupBox1.Controls.Add(this.label4);
            this.groupBox1.Controls.Add(this.cmbTimeUnit);
            this.groupBox1.Controls.Add(this.label3);
            this.groupBox1.Controls.Add(this.txtInterval);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.txtSymbol);
            this.groupBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBox1.Location = new System.Drawing.Point(512, 23);
            this.groupBox1.Margin = new System.Windows.Forms.Padding(6);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Padding = new System.Windows.Forms.Padding(6);
            this.groupBox1.Size = new System.Drawing.Size(774, 171);
            this.groupBox1.TabIndex = 52;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Import Parameters";
            // 
            // txtDaysBack
            // 
            this.txtDaysBack.Location = new System.Drawing.Point(604, 88);
            this.txtDaysBack.Margin = new System.Windows.Forms.Padding(6);
            this.txtDaysBack.Name = "txtDaysBack";
            this.txtDaysBack.Size = new System.Drawing.Size(80, 37);
            this.txtDaysBack.TabIndex = 5;
            this.txtDaysBack.Text = "4";
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(598, 58);
            this.label5.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(143, 30);
            this.label5.TabIndex = 58;
            this.label5.Text = "Days Back:";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(380, 56);
            this.label4.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(131, 30);
            this.label4.TabIndex = 57;
            this.label4.Text = "Time Unit:";
            // 
            // cmbTimeUnit
            // 
            this.cmbTimeUnit.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTimeUnit.FormattingEnabled = true;
            this.cmbTimeUnit.Items.AddRange(new object[] {
            "Minute",
            "Daily",
            "Weekly",
            "Monthly"});
            this.cmbTimeUnit.Location = new System.Drawing.Point(388, 87);
            this.cmbTimeUnit.Margin = new System.Windows.Forms.Padding(6);
            this.cmbTimeUnit.Name = "cmbTimeUnit";
            this.cmbTimeUnit.Size = new System.Drawing.Size(154, 38);
            this.cmbTimeUnit.TabIndex = 4;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(240, 58);
            this.label3.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(103, 30);
            this.label3.TabIndex = 55;
            this.label3.Text = "Interval:";
            // 
            // txtInterval
            // 
            this.txtInterval.Location = new System.Drawing.Point(246, 88);
            this.txtInterval.Margin = new System.Windows.Forms.Padding(6);
            this.txtInterval.Name = "txtInterval";
            this.txtInterval.Size = new System.Drawing.Size(80, 37);
            this.txtInterval.TabIndex = 3;
            this.txtInterval.Text = "1";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(48, 54);
            this.label2.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(106, 30);
            this.label2.TabIndex = 53;
            this.label2.Text = "Symbol:";
            // 
            // txtSymbol
            // 
            this.txtSymbol.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtSymbol.Location = new System.Drawing.Point(54, 88);
            this.txtSymbol.Margin = new System.Windows.Forms.Padding(6);
            this.txtSymbol.Name = "txtSymbol";
            this.txtSymbol.Size = new System.Drawing.Size(140, 37);
            this.txtSymbol.TabIndex = 2;
            // 
            // btnBatch
            // 
            this.btnBatch.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBatch.Location = new System.Drawing.Point(35, 206);
            this.btnBatch.Margin = new System.Windows.Forms.Padding(6);
            this.btnBatch.Name = "btnBatch";
            this.btnBatch.Size = new System.Drawing.Size(244, 90);
            this.btnBatch.TabIndex = 1;
            this.btnBatch.Text = "Batch Import";
            this.btnBatch.UseVisualStyleBackColor = true;
            this.btnBatch.Click += new System.EventHandler(this.btnBatch_Click);
            // 
            // DataImporterForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1612, 508);
            this.Controls.Add(this.btnBatch);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.groupRunMode);
            this.Controls.Add(this.pnlProgress);
            this.Controls.Add(this.btnImport);
            this.Margin = new System.Windows.Forms.Padding(6);
            this.Name = "DataImporterForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Data Importer";
            this.Load += new System.EventHandler(this.DataImporterForm_Load);
            this.pnlProgress.ResumeLayout(false);
            this.pnlProgress.PerformLayout();
            this.groupRunMode.ResumeLayout(false);
            this.groupRunMode.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Panel pnlProgress;
        private System.Windows.Forms.ProgressBar pgbImport;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.GroupBox groupRunMode;
        private System.Windows.Forms.RadioButton btnDelPrevYes;
        private System.Windows.Forms.RadioButton btnDelPrevNo;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.TextBox txtDaysBack;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cmbTimeUnit;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox txtInterval;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox txtSymbol;
        private System.Windows.Forms.Button btnBatch;
    }
}

