namespace Optimization
{
    partial class TradeAnalysisForm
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
            this.button2 = new System.Windows.Forms.Button();
            this.button1 = new System.Windows.Forms.Button();
            this.btnLive = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.btnSim = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // button2
            // 
            this.button2.Enabled = false;
            this.button2.Location = new System.Drawing.Point(416, 129);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(201, 101);
            this.button2.TabIndex = 0;
            this.button2.Text = "CSVfullTreatment";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // button1
            // 
            this.button1.Enabled = false;
            this.button1.Location = new System.Drawing.Point(186, 129);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(201, 101);
            this.button1.TabIndex = 1;
            this.button1.Text = "AzureOrderHistoryToExcel";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // btnLive
            // 
            this.btnLive.Location = new System.Drawing.Point(186, 334);
            this.btnLive.Name = "btnLive";
            this.btnLive.Size = new System.Drawing.Size(201, 101);
            this.btnLive.TabIndex = 2;
            this.btnLive.Text = "Live";
            this.btnLive.UseVisualStyleBackColor = true;
            this.btnLive.Click += new System.EventHandler(this.BtnLive_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(180, 626);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(92, 31);
            this.label1.TabIndex = 3;
            this.label1.Text = "label1";
            // 
            // btnSim
            // 
            this.btnSim.Location = new System.Drawing.Point(430, 334);
            this.btnSim.Name = "btnSim";
            this.btnSim.Size = new System.Drawing.Size(201, 101);
            this.btnSim.TabIndex = 4;
            this.btnSim.Text = "Sim";
            this.btnSim.UseVisualStyleBackColor = true;
            this.btnSim.Click += new System.EventHandler(this.BtnSim_Click);
            // 
            // TradeAnalysisForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1749, 897);
            this.Controls.Add(this.btnSim);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.btnLive);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.button2);
            this.Name = "TradeAnalysisForm";
            this.Text = "Trade Analysis ";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.Button btnLive;
        public System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnSim;
    }
}