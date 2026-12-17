using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.WebApi.Common;
using System.Diagnostics;
using System.IO;
using System.Data.SqlClient;
using MetaTechIntraday.Services;
using TradeStation.TradeLogic;

namespace MetaTechIntraday
{
    class SeqStrat
    {

        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        public readonly ExpiringCollection<TickBarResponse> _expiringCollection;
        private readonly IServiceProvider serviceProvider;
        #endregion

        public SeqStrat(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);
            _expiringCollection = new ExpiringCollection<TickBarResponse>(TimeSpan.FromMinutes(1));
            this.serviceProvider = serviceProvider;
        }


        public void Try()
        {
            const int x = 5;
            DateTime HistDate1 = new DateTime(2021, 01, 03);
            DateTime HistDate2 = new DateTime(2021, 04, 05);
            double Trade = 0;
            double CumeLong = 0;
            double CumeShort = 0;
            double Basis = 0;
            string Condition = "--";
            int Rex = 0;
            int Position = 0;

            double[] price = new double[x];
            double[] delta = new double[x - 1];
            Array.Clear(price, 0, price.Length);
            Array.Clear(delta, 0, delta.Length);

            IntradayOptimization iop = new IntradayOptimization(serviceProvider);
            string HistSymbol = "@ES";
            string HistBarInterval = "10 sec";
            DataTable Hist = iop.GetHistFromSQL(HistSymbol, HistBarInterval);
            iop.HistSubset("midday", HistDate1, HistDate2, ref Hist);
            Hist.Columns.Add("Delta", typeof(float));
            Hist.Columns.Add("Condition", typeof(string));
            Hist.Columns.Add("Position", typeof(int));
            Hist.Columns.Add("Basis", typeof(float));
            Hist.Columns.Add("CumeLong", typeof(float));
            Hist.Columns.Add("CumeShort", typeof(float));

            foreach (DataRow dr in Hist.Rows)
            {
                for (int n = x - 1; n > 0; n--)
                {
                    price[n] = price[n - 1];
                }

                for (int n = x - 2; n > 0; n--)
                {
                    delta[n] = delta[n - 1];
                }

                price[0] = Convert.ToDouble(dr["Clos"]);
                delta[0] = price[0] - price[1];

                if (Condition == "L1" || Condition == "L") 
                { // CumeLong += Position * delta[0];
                }
                
                if (Condition == "S1" || Condition == "S2")
                { // CumeShort += Position * delta[0];
                }
                
                dr["Delta"] = delta[0];

                Rex += 1;
                Condition = "--";

                if (delta[0] > 0 && delta[1] > 0 && delta[2] > 0) 
                {
                    Trade = +1;
                    Condition = "L1";
                    Position += 1;
                    Basis += price[0];
                }

                if (delta[0] < 0 && delta[1] < 0 && Trade == 1)
                {
                    CumeLong += Basis - Position * price[0];
                    Trade = 0;
                    Condition = "L2";
                    Position = 0;
                    Basis = 0;
                }

                if (delta[0] < 0 && delta[1] < 0 && delta[2] < 0)
                {
                    Trade = -1;
                    Condition = "S1";
                    Position += -1;
                    Basis += -price[0];
                }

                if (delta[0] > 0 && delta[1] > 0 && Trade == -1)
                {
                    CumeShort += - Basis + Position * price[0];
                    Trade = 0;
                    Condition = "S2";
                    Position = 0;
                    Basis = 0;
                }

                dr["CumeLong"] = CumeLong;
                dr["CumeShort"] = CumeShort;
                dr["Condition"] = Condition;
                dr["Position"] = Position;
                dr["Basis"] = Basis;
            }

            /* Purge previous records */
            SqlConnection conn2 = new SqlConnection(Properties.Settings.Default.TradingConnectionString);
            conn2.Open(); string sqlPurge = $@"delete from _temp_SeqStrat";
            SqlCommand cmdPurge = new SqlCommand(sqlPurge, conn2);
            cmdPurge.ExecuteNonQuery();

            /* Add new records */
            DataHelpers.Table2sql("_temp_SeqStrat", Hist, false);

            MessageBox.Show("Done"); 
        }


    }
}
