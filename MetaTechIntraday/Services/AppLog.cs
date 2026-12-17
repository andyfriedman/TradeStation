using System;
using System.Data.SqlClient;
using TradeStation.TradeLogic;

namespace MetaTechIntraday.Services
{
    class AppLog
    {
        public void AppLogEntry(string Category, string Description)
        {
            string Machine = Environment.MachineName;
            var TimeStamp = DateTime.Now;
            string qryUpdate =
$@"INSERT INTO [AppLog] 
(Machine, TimeStamp, Category, Description) 
VALUES
('{Machine}', '{TimeStamp}', '{Category}', '{Description}')";
            SqlConnection conn = new SqlConnection(Properties.Settings.Default.TradingConnectionString);
            conn.Open();
            SqlCommand cmdUpdate = new SqlCommand(qryUpdate, conn);
            cmdUpdate.ExecuteNonQuery();
        }


    }
}
