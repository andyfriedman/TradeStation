namespace Optimization
{
    partial class EmailOrders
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
            this.dgvFutures = new System.Windows.Forms.DataGridView();
            this.txtBoxMailBody = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.txtBxRecipients = new System.Windows.Forms.TextBox();
            this.txtBxSender = new System.Windows.Forms.TextBox();
            this.txtBxCC = new System.Windows.Forms.TextBox();
            this.txtBxSubject = new System.Windows.Forms.TextBox();
            this.btnEmail = new System.Windows.Forms.Button();
            this.btnFillGrid = new System.Windows.Forms.Button();
            this.btnScheduledRun = new System.Windows.Forms.Button();
            this.txtBxScheduledTime = new System.Windows.Forms.TextBox();
            this.label6 = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.dgvMargin = new System.Windows.Forms.DataGridView();
            this.label9 = new System.Windows.Forms.Label();
            this.label8 = new System.Windows.Forms.Label();
            this.txtBxMaintMarginReq = new System.Windows.Forms.TextBox();
            this.btnOptimizeMargin = new System.Windows.Forms.Button();
            this.label10 = new System.Windows.Forms.Label();
            this.txtBxExtraMagin = new System.Windows.Forms.TextBox();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFutures)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMargin)).BeginInit();
            this.SuspendLayout();
            // 
            // dgvFutures
            // 
            this.dgvFutures.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvFutures.Location = new System.Drawing.Point(24, 35);
            this.dgvFutures.Name = "dgvFutures";
            this.dgvFutures.ReadOnly = true;
            this.dgvFutures.RowHeadersVisible = false;
            this.dgvFutures.RowHeadersWidth = 82;
            this.dgvFutures.RowTemplate.Height = 33;
            this.dgvFutures.Size = new System.Drawing.Size(2188, 545);
            this.dgvFutures.TabIndex = 5;
            // 
            // txtBoxMailBody
            // 
            this.txtBoxMailBody.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBoxMailBody.Location = new System.Drawing.Point(24, 652);
            this.txtBoxMailBody.Multiline = true;
            this.txtBoxMailBody.Name = "txtBoxMailBody";
            this.txtBoxMailBody.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.txtBoxMailBody.Size = new System.Drawing.Size(1036, 685);
            this.txtBoxMailBody.TabIndex = 6;
            this.txtBoxMailBody.Text = "Email body text";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(18, 598);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(201, 36);
            this.label1.TabIndex = 7;
            this.label1.Text = "Email Body Text";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(1118, 623);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(135, 36);
            this.label2.TabIndex = 8;
            this.label2.Text = "Recipients";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label3.Location = new System.Drawing.Point(1118, 676);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(96, 36);
            this.label3.TabIndex = 9;
            this.label3.Text = "Sender";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label4.Location = new System.Drawing.Point(1118, 729);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(45, 36);
            this.label4.TabIndex = 10;
            this.label4.Text = "CC";
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label5.Location = new System.Drawing.Point(1118, 791);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(101, 36);
            this.label5.TabIndex = 11;
            this.label5.Text = "Subject";
            // 
            // txtBxRecipients
            // 
            this.txtBxRecipients.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxRecipients.Location = new System.Drawing.Point(1272, 616);
            this.txtBxRecipients.Name = "txtBxRecipients";
            this.txtBxRecipients.Size = new System.Drawing.Size(778, 43);
            this.txtBxRecipients.TabIndex = 12;
            // 
            // txtBxSender
            // 
            this.txtBxSender.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxSender.Location = new System.Drawing.Point(1272, 669);
            this.txtBxSender.Name = "txtBxSender";
            this.txtBxSender.Size = new System.Drawing.Size(778, 43);
            this.txtBxSender.TabIndex = 13;
            // 
            // txtBxCC
            // 
            this.txtBxCC.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxCC.Location = new System.Drawing.Point(1272, 729);
            this.txtBxCC.Name = "txtBxCC";
            this.txtBxCC.Size = new System.Drawing.Size(778, 43);
            this.txtBxCC.TabIndex = 14;
            // 
            // txtBxSubject
            // 
            this.txtBxSubject.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxSubject.Location = new System.Drawing.Point(1272, 788);
            this.txtBxSubject.Name = "txtBxSubject";
            this.txtBxSubject.Size = new System.Drawing.Size(778, 43);
            this.txtBxSubject.TabIndex = 15;
            // 
            // btnEmail
            // 
            this.btnEmail.Enabled = false;
            this.btnEmail.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnEmail.Location = new System.Drawing.Point(1124, 1084);
            this.btnEmail.Name = "btnEmail";
            this.btnEmail.Size = new System.Drawing.Size(304, 91);
            this.btnEmail.TabIndex = 16;
            this.btnEmail.Text = "Email && FTP Web page";
            this.btnEmail.UseVisualStyleBackColor = true;
            this.btnEmail.Click += new System.EventHandler(this.btnEmail_Click);
            // 
            // btnFillGrid
            // 
            this.btnFillGrid.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnFillGrid.Location = new System.Drawing.Point(1124, 942);
            this.btnFillGrid.Name = "btnFillGrid";
            this.btnFillGrid.Size = new System.Drawing.Size(304, 110);
            this.btnFillGrid.TabIndex = 17;
            this.btnFillGrid.Text = "Fill Grid and Email Body";
            this.btnFillGrid.UseVisualStyleBackColor = true;
            this.btnFillGrid.Click += new System.EventHandler(this.btnFillGrid_Click);
            // 
            // btnScheduledRun
            // 
            this.btnScheduledRun.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnScheduledRun.Location = new System.Drawing.Point(2320, 340);
            this.btnScheduledRun.Name = "btnScheduledRun";
            this.btnScheduledRun.Size = new System.Drawing.Size(312, 86);
            this.btnScheduledRun.TabIndex = 18;
            this.btnScheduledRun.Text = "Wait Loop && Timed Execution";
            this.btnScheduledRun.UseVisualStyleBackColor = true;
            this.btnScheduledRun.Click += new System.EventHandler(this.btnScheduledRun_Click);
            // 
            // txtBxScheduledTime
            // 
            this.txtBxScheduledTime.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxScheduledTime.Location = new System.Drawing.Point(2320, 273);
            this.txtBxScheduledTime.Name = "txtBxScheduledTime";
            this.txtBxScheduledTime.Size = new System.Drawing.Size(312, 43);
            this.txtBxScheduledTime.TabIndex = 19;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label6.Location = new System.Drawing.Point(2314, 208);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(195, 36);
            this.label6.TabIndex = 20;
            this.label6.Text = "Scheduled time";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label7.Location = new System.Drawing.Point(2314, 463);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(221, 36);
            this.label7.TabIndex = 21;
            this.label7.Text = "Scheduled status:";
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.Location = new System.Drawing.Point(2541, 463);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(74, 36);
            this.lblStatus.TabIndex = 22;
            this.lblStatus.Text = "none";
            // 
            // dgvMargin
            // 
            this.dgvMargin.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvMargin.Location = new System.Drawing.Point(1458, 867);
            this.dgvMargin.Name = "dgvMargin";
            this.dgvMargin.ReadOnly = true;
            this.dgvMargin.RowHeadersVisible = false;
            this.dgvMargin.RowHeadersWidth = 82;
            this.dgvMargin.RowTemplate.Height = 33;
            this.dgvMargin.Size = new System.Drawing.Size(754, 377);
            this.dgvMargin.TabIndex = 23;
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label9.Location = new System.Drawing.Point(1699, 828);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(228, 36);
            this.label9.TabIndex = 25;
            this.label9.Text = "Additional Margin";
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label8.Location = new System.Drawing.Point(1675, 1265);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(222, 36);
            this.label8.TabIndex = 27;
            this.label8.Text = "Maint margin req";
            // 
            // txtBxMaintMarginReq
            // 
            this.txtBxMaintMarginReq.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxMaintMarginReq.Location = new System.Drawing.Point(1922, 1262);
            this.txtBxMaintMarginReq.Name = "txtBxMaintMarginReq";
            this.txtBxMaintMarginReq.Size = new System.Drawing.Size(312, 43);
            this.txtBxMaintMarginReq.TabIndex = 26;
            // 
            // btnOptimizeMargin
            // 
            this.btnOptimizeMargin.Enabled = false;
            this.btnOptimizeMargin.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.875F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnOptimizeMargin.Location = new System.Drawing.Point(1369, 1276);
            this.btnOptimizeMargin.Name = "btnOptimizeMargin";
            this.btnOptimizeMargin.Size = new System.Drawing.Size(270, 78);
            this.btnOptimizeMargin.TabIndex = 28;
            this.btnOptimizeMargin.Text = "Optimize Margin";
            this.btnOptimizeMargin.UseVisualStyleBackColor = true;
            this.btnOptimizeMargin.Click += new System.EventHandler(this.btnOptimizeMargin_Click);
            // 
            // label10
            // 
            this.label10.AutoSize = true;
            this.label10.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label10.Location = new System.Drawing.Point(1675, 1318);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(167, 36);
            this.label10.TabIndex = 30;
            this.label10.Text = "Extra Margin";
            // 
            // txtBxExtraMagin
            // 
            this.txtBxExtraMagin.Font = new System.Drawing.Font("Calibri", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxExtraMagin.Location = new System.Drawing.Point(1922, 1311);
            this.txtBxExtraMagin.Name = "txtBxExtraMagin";
            this.txtBxExtraMagin.Size = new System.Drawing.Size(312, 43);
            this.txtBxExtraMagin.TabIndex = 29;
            // 
            // EmailOrders
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2654, 1376);
            this.Controls.Add(this.label10);
            this.Controls.Add(this.txtBxExtraMagin);
            this.Controls.Add(this.btnOptimizeMargin);
            this.Controls.Add(this.label8);
            this.Controls.Add(this.txtBxMaintMarginReq);
            this.Controls.Add(this.label9);
            this.Controls.Add(this.dgvMargin);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.label7);
            this.Controls.Add(this.label6);
            this.Controls.Add(this.txtBxScheduledTime);
            this.Controls.Add(this.btnScheduledRun);
            this.Controls.Add(this.btnFillGrid);
            this.Controls.Add(this.btnEmail);
            this.Controls.Add(this.txtBxSubject);
            this.Controls.Add(this.txtBxCC);
            this.Controls.Add(this.txtBxSender);
            this.Controls.Add(this.txtBxRecipients);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.txtBoxMailBody);
            this.Controls.Add(this.dgvFutures);
            this.Name = "EmailOrders";
            this.Text = "Striker Email and Web Page";
            this.Load += new System.EventHandler(this.EmailOrders_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dgvFutures)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMargin)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView dgvFutures;
        private System.Windows.Forms.TextBox txtBoxMailBody;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox txtBxRecipients;
        private System.Windows.Forms.TextBox txtBxSender;
        private System.Windows.Forms.TextBox txtBxCC;
        private System.Windows.Forms.TextBox txtBxSubject;
        private System.Windows.Forms.Button btnEmail;
        private System.Windows.Forms.Button btnFillGrid;
        private System.Windows.Forms.Button btnScheduledRun;
        private System.Windows.Forms.TextBox txtBxScheduledTime;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.DataGridView dgvMargin;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.TextBox txtBxMaintMarginReq;
        private System.Windows.Forms.Button btnOptimizeMargin;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.TextBox txtBxExtraMagin;
    }
}