using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using TradeStation.WebApi.Config;

namespace MetaTechIntraday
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
            //Application.Run(new MetaTechIntradayFORM());
            var serviceProvider = ServiceBootstrapper.RegisterServices();
            Application.Run(new IntradayOptimizationFORM(serviceProvider));
        }
    }
}
