using System;
using System.Windows.Forms;

namespace MetaTech.WebscraperExample
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadMaintenanceMarginRequirement();
        }

        private async void LoadMaintenanceMarginRequirement()
        {
            try
            {
                var service = new RjObrienService();
                
                lblMaintenanceMarginRequirement.Text = "Maintenance Margin Requirement: Loading...";

                var maintenanceMarginRequirement = await service.GetMaintenanceMarginRequirementAsync();
                
                lblMaintenanceMarginRequirement.Text = $"Maintenance Margin Requirement: {maintenanceMarginRequirement:C}";
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "An error has occurred");
            }
        }
    }
}