namespace DataImporter
{
    partial class DataSummoner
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
            this.BigMsg = new System.Windows.Forms.TextBox();
            this.BtnDemo = new System.Windows.Forms.Button();
            this.btnFutures = new System.Windows.Forms.Button();
            this.StatusLabel = new System.Windows.Forms.Label();
            this.dgvFutures = new System.Windows.Forms.DataGridView();
            this.btnAddRex = new System.Windows.Forms.Button();
            this.btnMarginOrdersAndPositions = new System.Windows.Forms.Button();
            this.btnOptions = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFutures)).BeginInit();
            this.SuspendLayout();
            // 
            // BigMsg
            // 
            this.BigMsg.Location = new System.Drawing.Point(219, 28);
            this.BigMsg.Multiline = true;
            this.BigMsg.Name = "BigMsg";
            this.BigMsg.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.BigMsg.Size = new System.Drawing.Size(840, 310);
            this.BigMsg.TabIndex = 0;
            // 
            // BtnDemo
            // 
            this.BtnDemo.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnDemo.Location = new System.Drawing.Point(33, 41);
            this.BtnDemo.Name = "BtnDemo";
            this.BtnDemo.Size = new System.Drawing.Size(155, 89);
            this.BtnDemo.TabIndex = 1;
            this.BtnDemo.Text = "Demo (Orders)";
            this.BtnDemo.UseVisualStyleBackColor = true;
            this.BtnDemo.Click += new System.EventHandler(this.BtnDemo_Click);
            // 
            // btnFutures
            // 
            this.btnFutures.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnFutures.Location = new System.Drawing.Point(33, 405);
            this.btnFutures.Name = "btnFutures";
            this.btnFutures.Size = new System.Drawing.Size(315, 53);
            this.btnFutures.TabIndex = 2;
            this.btnFutures.Text = "New Futures Contracts";
            this.btnFutures.UseVisualStyleBackColor = true;
            this.btnFutures.Click += new System.EventHandler(this.BtnFutures_Click);
            // 
            // StatusLabel
            // 
            this.StatusLabel.AutoSize = true;
            this.StatusLabel.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.StatusLabel.Location = new System.Drawing.Point(380, 429);
            this.StatusLabel.Name = "StatusLabel";
            this.StatusLabel.Size = new System.Drawing.Size(172, 29);
            this.StatusLabel.TabIndex = 3;
            this.StatusLabel.Text = "Status = none";
            // 
            // dgvFutures
            // 
            this.dgvFutures.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvFutures.Location = new System.Drawing.Point(33, 489);
            this.dgvFutures.Name = "dgvFutures";
            this.dgvFutures.RowHeadersWidth = 82;
            this.dgvFutures.RowTemplate.Height = 33;
            this.dgvFutures.Size = new System.Drawing.Size(3248, 1467);
            this.dgvFutures.TabIndex = 4;
            // 
            // btnAddRex
            // 
            this.btnAddRex.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddRex.Location = new System.Drawing.Point(888, 405);
            this.btnAddRex.Name = "btnAddRex";
            this.btnAddRex.Size = new System.Drawing.Size(411, 53);
            this.btnAddRex.TabIndex = 5;
            this.btnAddRex.Text = "Add FUTURES records to SQL tables";
            this.btnAddRex.UseVisualStyleBackColor = true;
            this.btnAddRex.Click += new System.EventHandler(this.BtnAddRex_Click);
            // 
            // btnMarginOrdersAndPositions
            // 
            this.btnMarginOrdersAndPositions.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMarginOrdersAndPositions.Location = new System.Drawing.Point(1572, 59);
            this.btnMarginOrdersAndPositions.Name = "btnMarginOrdersAndPositions";
            this.btnMarginOrdersAndPositions.Size = new System.Drawing.Size(411, 53);
            this.btnMarginOrdersAndPositions.TabIndex = 6;
            this.btnMarginOrdersAndPositions.Text = "Margin Orders and Positions";
            this.btnMarginOrdersAndPositions.UseVisualStyleBackColor = true;
            this.btnMarginOrdersAndPositions.Click += new System.EventHandler(this.btnMarginOrdersAndPositions_Click);
            // 
            // btnOptions
            // 
            this.btnOptions.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnOptions.Location = new System.Drawing.Point(1572, 173);
            this.btnOptions.Name = "btnOptions";
            this.btnOptions.Size = new System.Drawing.Size(411, 53);
            this.btnOptions.TabIndex = 7;
            this.btnOptions.Text = "Options";
            this.btnOptions.UseVisualStyleBackColor = true;
            this.btnOptions.Click += new System.EventHandler(this.btnOptions_Click);
            // 
            // DataSummoner
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(3318, 1998);
            this.Controls.Add(this.btnOptions);
            this.Controls.Add(this.btnMarginOrdersAndPositions);
            this.Controls.Add(this.btnAddRex);
            this.Controls.Add(this.dgvFutures);
            this.Controls.Add(this.StatusLabel);
            this.Controls.Add(this.btnFutures);
            this.Controls.Add(this.BtnDemo);
            this.Controls.Add(this.BigMsg);
            this.Name = "DataSummoner";
            this.Text = "Data Summoner";
            ((System.ComponentModel.ISupportInitialize)(this.dgvFutures)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox BigMsg;
        private System.Windows.Forms.Button BtnDemo;
        private System.Windows.Forms.Button btnFutures;
        private System.Windows.Forms.Label StatusLabel;
        private System.Windows.Forms.DataGridView dgvFutures;
        private System.Windows.Forms.Button btnAddRex;
        private System.Windows.Forms.Button btnMarginOrdersAndPositions;
        private System.Windows.Forms.Button btnOptions;
    }
}