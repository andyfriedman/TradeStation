namespace Optimization.Data_Management
{
    partial class FuturesContractRollover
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
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            this.DgvRollover = new System.Windows.Forms.DataGridView();
            this.comboSymbolRoot = new System.Windows.Forms.ComboBox();
            this.rbLive = new System.Windows.Forms.RadioButton();
            this.rbSim = new System.Windows.Forms.RadioButton();
            this.groupLiveSim = new System.Windows.Forms.GroupBox();
            this.btnSave = new System.Windows.Forms.Button();
            this.DgvExpirTC = new System.Windows.Forms.DataGridView();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.btnRefresh = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.DgvRollover)).BeginInit();
            this.groupLiveSim.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.DgvExpirTC)).BeginInit();
            this.SuspendLayout();
            // 
            // DgvRollover
            // 
            this.DgvRollover.AllowUserToAddRows = false;
            this.DgvRollover.AllowUserToDeleteRows = false;
            this.DgvRollover.AllowUserToResizeRows = false;
            this.DgvRollover.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle5.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle5.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle5.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle5.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle5.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle5.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.DgvRollover.DefaultCellStyle = dataGridViewCellStyle5;
            this.DgvRollover.Location = new System.Drawing.Point(111, 277);
            this.DgvRollover.MultiSelect = false;
            this.DgvRollover.Name = "DgvRollover";
            this.DgvRollover.RowHeadersVisible = false;
            this.DgvRollover.RowHeadersWidth = 82;
            this.DgvRollover.RowTemplate.Height = 33;
            this.DgvRollover.Size = new System.Drawing.Size(1038, 702);
            this.DgvRollover.TabIndex = 0;
            this.DgvRollover.SelectionChanged += new System.EventHandler(this.DgvRollover_SelectionChanged);
            // 
            // comboSymbolRoot
            // 
            this.comboSymbolRoot.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboSymbolRoot.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.comboSymbolRoot.FormattingEnabled = true;
            this.comboSymbolRoot.Items.AddRange(new object[] {
            "AA",
            "BB",
            "CC"});
            this.comboSymbolRoot.Location = new System.Drawing.Point(111, 1054);
            this.comboSymbolRoot.Name = "comboSymbolRoot";
            this.comboSymbolRoot.Size = new System.Drawing.Size(149, 37);
            this.comboSymbolRoot.TabIndex = 1;
            this.comboSymbolRoot.SelectedValueChanged += new System.EventHandler(this.ComboSymbolRoot_SelectedValueChanged);
            // 
            // rbLive
            // 
            this.rbLive.AutoSize = true;
            this.rbLive.Checked = true;
            this.rbLive.Location = new System.Drawing.Point(36, 60);
            this.rbLive.Name = "rbLive";
            this.rbLive.Size = new System.Drawing.Size(95, 35);
            this.rbLive.TabIndex = 2;
            this.rbLive.TabStop = true;
            this.rbLive.Text = "Live";
            this.rbLive.UseVisualStyleBackColor = true;
            this.rbLive.CheckedChanged += new System.EventHandler(this.RbLive_CheckedChanged);
            // 
            // rbSim
            // 
            this.rbSim.AutoSize = true;
            this.rbSim.Location = new System.Drawing.Point(36, 115);
            this.rbSim.Name = "rbSim";
            this.rbSim.Size = new System.Drawing.Size(91, 35);
            this.rbSim.TabIndex = 3;
            this.rbSim.Text = "Sim";
            this.rbSim.UseVisualStyleBackColor = true;
            // 
            // groupLiveSim
            // 
            this.groupLiveSim.Controls.Add(this.rbLive);
            this.groupLiveSim.Controls.Add(this.rbSim);
            this.groupLiveSim.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupLiveSim.Location = new System.Drawing.Point(469, 53);
            this.groupLiveSim.Name = "groupLiveSim";
            this.groupLiveSim.Size = new System.Drawing.Size(220, 186);
            this.groupLiveSim.TabIndex = 4;
            this.groupLiveSim.TabStop = false;
            this.groupLiveSim.Text = "Live or Sim";
            // 
            // btnSave
            // 
            this.btnSave.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSave.Location = new System.Drawing.Point(341, 1054);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(494, 54);
            this.btnSave.TabIndex = 5;
            this.btnSave.Text = "Save Changes This Symbol";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.BtnSave_Click);
            // 
            // DgvExpirTC
            // 
            this.DgvExpirTC.AllowUserToAddRows = false;
            this.DgvExpirTC.AllowUserToDeleteRows = false;
            this.DgvExpirTC.AllowUserToResizeRows = false;
            this.DgvExpirTC.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle6.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle6.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle6.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle6.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle6.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle6.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.DgvExpirTC.DefaultCellStyle = dataGridViewCellStyle6;
            this.DgvExpirTC.Location = new System.Drawing.Point(1247, 153);
            this.DgvExpirTC.MultiSelect = false;
            this.DgvExpirTC.Name = "DgvExpirTC";
            this.DgvExpirTC.ReadOnly = true;
            this.DgvExpirTC.RowHeadersVisible = false;
            this.DgvExpirTC.RowHeadersWidth = 82;
            this.DgvExpirTC.RowTemplate.Height = 33;
            this.DgvExpirTC.Size = new System.Drawing.Size(864, 1152);
            this.DgvExpirTC.TabIndex = 6;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(116, 1014);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(134, 25);
            this.label1.TabIndex = 7;
            this.label1.Text = "Symbol Root";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(1561, 94);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(186, 25);
            this.label2.TabIndex = 8;
            this.label2.Text = "Trade Coordinator";
            // 
            // btnRefresh
            // 
            this.btnRefresh.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRefresh.Location = new System.Drawing.Point(1417, 1358);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(278, 54);
            this.btnRefresh.TabIndex = 9;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseVisualStyleBackColor = true;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // FuturesContractRollover
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2428, 1464);
            this.Controls.Add(this.btnRefresh);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.DgvExpirTC);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.groupLiveSim);
            this.Controls.Add(this.comboSymbolRoot);
            this.Controls.Add(this.DgvRollover);
            this.Name = "FuturesContractRollover";
            this.Text = "Futures Contract Rollover";
            ((System.ComponentModel.ISupportInitialize)(this.DgvRollover)).EndInit();
            this.groupLiveSim.ResumeLayout(false);
            this.groupLiveSim.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.DgvExpirTC)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView DgvRollover;
        private System.Windows.Forms.ComboBox comboSymbolRoot;
        private System.Windows.Forms.RadioButton rbLive;
        private System.Windows.Forms.RadioButton rbSim;
        private System.Windows.Forms.GroupBox groupLiveSim;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.DataGridView DgvExpirTC;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Button btnRefresh;
    }
}