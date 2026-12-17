
namespace MetaTechIntraday
{
    partial class IntradayTradingFORM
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(IntradayTradingFORM));
            this.Button_StartStream = new System.Windows.Forms.Button();
            this.Button_StopStreaming = new System.Windows.Forms.Button();
            this.Button_GetTickBars = new System.Windows.Forms.Button();
            this.Button_TenSecLoop = new System.Windows.Forms.Button();
            this.lbl_Status = new System.Windows.Forms.Label();
            this.lbl_Cume = new System.Windows.Forms.Label();
            this.Btn_ItdTrd = new System.Windows.Forms.Button();
            this.Button_TimedStart = new System.Windows.Forms.Button();
            this.radioButtonYes = new System.Windows.Forms.RadioButton();
            this.radioButtonNo = new System.Windows.Forms.RadioButton();
            this.lbl_error = new System.Windows.Forms.Label();
            this.btn_QCloop = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.txtBxTKEYvalue = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.UpDownTimeMod = new System.Windows.Forms.DomainUpDown();
            this.TestButton = new System.Windows.Forms.Button();
            this.Btn_New_ItdTrd = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // Button_StartStream
            // 
            this.Button_StartStream.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Button_StartStream.Location = new System.Drawing.Point(89, 830);
            this.Button_StartStream.Margin = new System.Windows.Forms.Padding(4);
            this.Button_StartStream.Name = "Button_StartStream";
            this.Button_StartStream.Size = new System.Drawing.Size(216, 92);
            this.Button_StartStream.TabIndex = 0;
            this.Button_StartStream.Text = "Start Stream Tick Bars";
            this.Button_StartStream.UseVisualStyleBackColor = true;
            this.Button_StartStream.Click += new System.EventHandler(this.Button_StartStreamTickBars_Click);
            // 
            // Button_StopStreaming
            // 
            this.Button_StopStreaming.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Button_StopStreaming.Location = new System.Drawing.Point(618, 830);
            this.Button_StopStreaming.Margin = new System.Windows.Forms.Padding(6);
            this.Button_StopStreaming.Name = "Button_StopStreaming";
            this.Button_StopStreaming.Size = new System.Drawing.Size(216, 92);
            this.Button_StopStreaming.TabIndex = 1;
            this.Button_StopStreaming.Text = "Stop Streaming";
            this.Button_StopStreaming.UseVisualStyleBackColor = true;
            this.Button_StopStreaming.Click += new System.EventHandler(this.Button_StopStreaming_Click);
            // 
            // Button_GetTickBars
            // 
            this.Button_GetTickBars.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Button_GetTickBars.Location = new System.Drawing.Point(345, 830);
            this.Button_GetTickBars.Margin = new System.Windows.Forms.Padding(6);
            this.Button_GetTickBars.Name = "Button_GetTickBars";
            this.Button_GetTickBars.Size = new System.Drawing.Size(216, 92);
            this.Button_GetTickBars.TabIndex = 2;
            this.Button_GetTickBars.Text = "Get Current Tick Bars";
            this.Button_GetTickBars.UseVisualStyleBackColor = true;
            this.Button_GetTickBars.Click += new System.EventHandler(this.Button_GetTickBars_Click);
            // 
            // Button_TenSecLoop
            // 
            this.Button_TenSecLoop.Enabled = false;
            this.Button_TenSecLoop.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Button_TenSecLoop.Location = new System.Drawing.Point(1297, 818);
            this.Button_TenSecLoop.Margin = new System.Windows.Forms.Padding(6);
            this.Button_TenSecLoop.Name = "Button_TenSecLoop";
            this.Button_TenSecLoop.Size = new System.Drawing.Size(216, 92);
            this.Button_TenSecLoop.TabIndex = 3;
            this.Button_TenSecLoop.Text = "Ten Second Loop";
            this.Button_TenSecLoop.UseVisualStyleBackColor = true;
            this.Button_TenSecLoop.Click += new System.EventHandler(this.Button_TenSecLoop_Click);
            // 
            // lbl_Status
            // 
            this.lbl_Status.AutoSize = true;
            this.lbl_Status.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_Status.Location = new System.Drawing.Point(83, 202);
            this.lbl_Status.Name = "lbl_Status";
            this.lbl_Status.Size = new System.Drawing.Size(163, 31);
            this.lbl_Status.TabIndex = 4;
            this.lbl_Status.Text = "Status: Idle";
            // 
            // lbl_Cume
            // 
            this.lbl_Cume.AutoSize = true;
            this.lbl_Cume.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_Cume.Location = new System.Drawing.Point(83, 266);
            this.lbl_Cume.Name = "lbl_Cume";
            this.lbl_Cume.Size = new System.Drawing.Size(267, 31);
            this.lbl_Cume.TabIndex = 5;
            this.lbl_Cume.Text = "(cumulative values)";
            // 
            // Btn_ItdTrd
            // 
            this.Btn_ItdTrd.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_ItdTrd.Location = new System.Drawing.Point(1297, 407);
            this.Btn_ItdTrd.Margin = new System.Windows.Forms.Padding(6);
            this.Btn_ItdTrd.Name = "Btn_ItdTrd";
            this.Btn_ItdTrd.Size = new System.Drawing.Size(216, 92);
            this.Btn_ItdTrd.TabIndex = 6;
            this.Btn_ItdTrd.Text = "ItdTrd";
            this.Btn_ItdTrd.UseVisualStyleBackColor = true;
            this.Btn_ItdTrd.Click += new System.EventHandler(this.Btn_ItdTrd_Click);
            // 
            // Button_TimedStart
            // 
            this.Button_TimedStart.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Button_TimedStart.Location = new System.Drawing.Point(1297, 103);
            this.Button_TimedStart.Margin = new System.Windows.Forms.Padding(6);
            this.Button_TimedStart.Name = "Button_TimedStart";
            this.Button_TimedStart.Size = new System.Drawing.Size(216, 92);
            this.Button_TimedStart.TabIndex = 7;
            this.Button_TimedStart.Text = "Scheduled Start 6:30am";
            this.Button_TimedStart.UseVisualStyleBackColor = true;
            this.Button_TimedStart.Click += new System.EventHandler(this.Button_TimedStart_Click);
            // 
            // radioButtonYes
            // 
            this.radioButtonYes.AutoSize = true;
            this.radioButtonYes.Location = new System.Drawing.Point(1297, 669);
            this.radioButtonYes.Name = "radioButtonYes";
            this.radioButtonYes.Size = new System.Drawing.Size(152, 29);
            this.radioButtonYes.TabIndex = 8;
            this.radioButtonYes.TabStop = true;
            this.radioButtonYes.Text = "Send alerts";
            this.radioButtonYes.UseVisualStyleBackColor = true;
            // 
            // radioButtonNo
            // 
            this.radioButtonNo.AutoSize = true;
            this.radioButtonNo.Location = new System.Drawing.Point(1297, 704);
            this.radioButtonNo.Name = "radioButtonNo";
            this.radioButtonNo.Size = new System.Drawing.Size(129, 29);
            this.radioButtonNo.TabIndex = 9;
            this.radioButtonNo.TabStop = true;
            this.radioButtonNo.Text = "No alerts";
            this.radioButtonNo.UseVisualStyleBackColor = true;
            // 
            // lbl_error
            // 
            this.lbl_error.AutoSize = true;
            this.lbl_error.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_error.Location = new System.Drawing.Point(83, 384);
            this.lbl_error.Name = "lbl_error";
            this.lbl_error.Size = new System.Drawing.Size(236, 31);
            this.lbl_error.TabIndex = 10;
            this.lbl_error.Text = "(error messages)";
            // 
            // btn_QCloop
            // 
            this.btn_QCloop.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_QCloop.Location = new System.Drawing.Point(1297, 541);
            this.btn_QCloop.Margin = new System.Windows.Forms.Padding(6);
            this.btn_QCloop.Name = "btn_QCloop";
            this.btn_QCloop.Size = new System.Drawing.Size(216, 92);
            this.btn_QCloop.TabIndex = 11;
            this.btn_QCloop.Text = "QuoteCycle Loop";
            this.btn_QCloop.UseVisualStyleBackColor = true;
            this.btn_QCloop.Click += new System.EventHandler(this.btn_QCloop_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(83, 134);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(163, 31);
            this.label1.TabIndex = 12;
            this.label1.Text = "Status: Idle";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label3.Location = new System.Drawing.Point(83, 134);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(167, 31);
            this.label3.TabIndex = 12;
            this.label3.Text = "tKey value  ";
            // 
            // txtBxTKEYvalue
            // 
            this.txtBxTKEYvalue.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtBxTKEYvalue.Location = new System.Drawing.Point(296, 134);
            this.txtBxTKEYvalue.Name = "txtBxTKEYvalue";
            this.txtBxTKEYvalue.Size = new System.Drawing.Size(126, 38);
            this.txtBxTKEYvalue.TabIndex = 13;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(502, 134);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(140, 31);
            this.label2.TabIndex = 14;
            this.label2.Text = "time mod ";
            // 
            // UpDownTimeMod
            // 
            this.UpDownTimeMod.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.UpDownTimeMod.Items.Add("4");
            this.UpDownTimeMod.Items.Add("3");
            this.UpDownTimeMod.Items.Add("2");
            this.UpDownTimeMod.Items.Add("1");
            this.UpDownTimeMod.Items.Add("0");
            this.UpDownTimeMod.Location = new System.Drawing.Point(729, 134);
            this.UpDownTimeMod.Name = "UpDownTimeMod";
            this.UpDownTimeMod.Size = new System.Drawing.Size(105, 38);
            this.UpDownTimeMod.TabIndex = 15;
            this.UpDownTimeMod.Text = "UpDownTimeMod";
            this.UpDownTimeMod.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            this.UpDownTimeMod.SelectedItemChanged += new System.EventHandler(this.UpDownTimeMod_SelectedItemChanged);
            // 
            // TestButton
            // 
            this.TestButton.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.TestButton.Location = new System.Drawing.Point(89, 581);
            this.TestButton.Margin = new System.Windows.Forms.Padding(4);
            this.TestButton.Name = "TestButton";
            this.TestButton.Size = new System.Drawing.Size(216, 92);
            this.TestButton.TabIndex = 16;
            this.TestButton.Text = "Test Acct Bal Resp";
            this.TestButton.UseVisualStyleBackColor = true;
            this.TestButton.Click += new System.EventHandler(this.TestButton_Click);
            // 
            // Btn_New_ItdTrd
            // 
            this.Btn_New_ItdTrd.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_New_ItdTrd.Location = new System.Drawing.Point(1558, 407);
            this.Btn_New_ItdTrd.Margin = new System.Windows.Forms.Padding(6);
            this.Btn_New_ItdTrd.Name = "Btn_New_ItdTrd";
            this.Btn_New_ItdTrd.Size = new System.Drawing.Size(216, 92);
            this.Btn_New_ItdTrd.TabIndex = 17;
            this.Btn_New_ItdTrd.Text = "New ItdTrd";
            this.Btn_New_ItdTrd.UseVisualStyleBackColor = true;
            this.Btn_New_ItdTrd.Click += new System.EventHandler(this.Btn_New_ItdTrd_Click);
            // 
            // IntradayTradingFORM
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1876, 1016);
            this.Controls.Add(this.Btn_New_ItdTrd);
            this.Controls.Add(this.TestButton);
            this.Controls.Add(this.UpDownTimeMod);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.txtBxTKEYvalue);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.btn_QCloop);
            this.Controls.Add(this.lbl_error);
            this.Controls.Add(this.radioButtonNo);
            this.Controls.Add(this.radioButtonYes);
            this.Controls.Add(this.Button_TimedStart);
            this.Controls.Add(this.Btn_ItdTrd);
            this.Controls.Add(this.lbl_Cume);
            this.Controls.Add(this.lbl_Status);
            this.Controls.Add(this.Button_TenSecLoop);
            this.Controls.Add(this.Button_GetTickBars);
            this.Controls.Add(this.Button_StopStreaming);
            this.Controls.Add(this.Button_StartStream);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "IntradayTradingFORM";
            this.Text = "Intraday Trading ";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.IntradayTradingFORM_FormClosing);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.IntradayTradingFORM_FormClosed);
            this.ResumeLayout(false);
            this.PerformLayout();

        }        

        #endregion

        private System.Windows.Forms.Button Button_StartStream;
        private System.Windows.Forms.Button Button_StopStreaming;
        private System.Windows.Forms.Button Button_GetTickBars;
        private System.Windows.Forms.Button Button_TenSecLoop;
        public System.Windows.Forms.Label lbl_Status;
        public System.Windows.Forms.Label lbl_Cume;
        private System.Windows.Forms.Button Btn_ItdTrd;
        private System.Windows.Forms.Button Button_TimedStart;
        public System.Windows.Forms.RadioButton radioButtonYes;
        public System.Windows.Forms.RadioButton radioButtonNo;
        public System.Windows.Forms.Label lbl_error;
        private System.Windows.Forms.Button btn_QCloop;
        public System.Windows.Forms.Label label1;
        public System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox txtBxTKEYvalue;
        public System.Windows.Forms.Label label2;
        private System.Windows.Forms.DomainUpDown UpDownTimeMod;
        private System.Windows.Forms.Button TestButton;
        private System.Windows.Forms.Button Btn_New_ItdTrd;
    }
}