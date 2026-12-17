namespace Optimization.DataManagement
{
    partial class Symbol_Data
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
            this.dgvSymbols2 = new System.Windows.Forms.DataGridView();
            this.Check_All_On = new System.Windows.Forms.Button();
            this.Check_All_Off = new System.Windows.Forms.Button();
            this.dgvTables = new System.Windows.Forms.DataGridView();
            this.btnDelete = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSymbols2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTables)).BeginInit();
            this.SuspendLayout();
            // 
            // dgvSymbols2
            // 
            this.dgvSymbols2.AllowUserToAddRows = false;
            this.dgvSymbols2.AllowUserToDeleteRows = false;
            this.dgvSymbols2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSymbols2.Location = new System.Drawing.Point(686, 334);
            this.dgvSymbols2.Name = "dgvSymbols2";
            this.dgvSymbols2.RowHeadersVisible = false;
            this.dgvSymbols2.RowHeadersWidth = 82;
            this.dgvSymbols2.RowTemplate.Height = 33;
            this.dgvSymbols2.Size = new System.Drawing.Size(596, 1052);
            this.dgvSymbols2.TabIndex = 46;
            this.dgvSymbols2.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvSymbols2_CellValueChanged);
            // 
            // Check_All_On
            // 
            this.Check_All_On.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Check_All_On.Location = new System.Drawing.Point(686, 67);
            this.Check_All_On.Name = "Check_All_On";
            this.Check_All_On.Size = new System.Drawing.Size(418, 78);
            this.Check_All_On.TabIndex = 47;
            this.Check_All_On.Text = "Check All:  On";
            this.Check_All_On.UseVisualStyleBackColor = true;
            this.Check_All_On.Click += new System.EventHandler(this.Check_All_On_Click);
            // 
            // Check_All_Off
            // 
            this.Check_All_Off.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Check_All_Off.Location = new System.Drawing.Point(686, 182);
            this.Check_All_Off.Name = "Check_All_Off";
            this.Check_All_Off.Size = new System.Drawing.Size(418, 78);
            this.Check_All_Off.TabIndex = 48;
            this.Check_All_Off.Text = "Check All:  Off";
            this.Check_All_Off.UseVisualStyleBackColor = true;
            this.Check_All_Off.Click += new System.EventHandler(this.Check_All_Off_Click);
            // 
            // dgvTables
            // 
            this.dgvTables.AllowUserToAddRows = false;
            this.dgvTables.AllowUserToDeleteRows = false;
            this.dgvTables.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvTables.Location = new System.Drawing.Point(170, 334);
            this.dgvTables.Name = "dgvTables";
            this.dgvTables.RowHeadersVisible = false;
            this.dgvTables.RowHeadersWidth = 82;
            this.dgvTables.RowTemplate.Height = 33;
            this.dgvTables.Size = new System.Drawing.Size(420, 384);
            this.dgvTables.TabIndex = 49;
            // 
            // btnDelete
            // 
            this.btnDelete.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.125F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDelete.Location = new System.Drawing.Point(686, 1456);
            this.btnDelete.Name = "btnDelete";
            this.btnDelete.Size = new System.Drawing.Size(418, 78);
            this.btnDelete.TabIndex = 50;
            this.btnDelete.Text = "Delete";
            this.btnDelete.UseVisualStyleBackColor = true;
            this.btnDelete.Click += new System.EventHandler(this.BtnDelete_Click);
            // 
            // Symbol_Data
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1794, 1662);
            this.Controls.Add(this.btnDelete);
            this.Controls.Add(this.dgvTables);
            this.Controls.Add(this.Check_All_Off);
            this.Controls.Add(this.Check_All_On);
            this.Controls.Add(this.dgvSymbols2);
            this.Name = "Symbol_Data";
            this.Text = "Symbol Data Purge";
            ((System.ComponentModel.ISupportInitialize)(this.dgvSymbols2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTables)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.DataGridView dgvSymbols2;
        private System.Windows.Forms.Button Check_All_On;
        private System.Windows.Forms.Button Check_All_Off;
        private System.Windows.Forms.DataGridView dgvTables;
        private System.Windows.Forms.Button btnDelete;
    }
}