using System;
using System.Windows.Forms;
using TradeStation.WebApi.Config;

namespace DataImporter
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {            
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var serviceProvider = ServiceBootstrapper.RegisterServices();
            Application.Run(new DataImporterForm(serviceProvider));
        }
    }
}
