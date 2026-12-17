using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using DataManagement;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Optimization;
using Optimization.Data_Management;
using Microsoft.Azure.Documents.SystemFunctions;
using Newtonsoft.Json;
using System.Text;
using System.Threading;

namespace Optimization
{
    public class TradeAnalysis
    {
        #region Declarations
        private readonly ITokenService _tokenService;
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly IOptions<TradeStationApiClientOptions> _tradeStationApiOptions;
        private readonly TradeCoordinatorRepository _tradeCoordinatorRepository;
        DataTable _OrderHist, _UniAzr, _UniCsv;
        string[] _SymbolRoot = new string[0];
        double[] _Multiplier = new double[0];
        #endregion Declarations

        public TradeAnalysis(IServiceProvider serviceProvider)
        {
            var loggerFactory = new LoggerFactory();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            _tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();

            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenService = new TokenService(_tradeStationApiClient, _tradeStationApiOptions, tokenStore, loggerFactory);

            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>().Value;
            _tradeCoordinatorRepository = new TradeCoordinatorRepository(connectionStrings.TradeStationDatabase,
                _tradeStationApiOptions.Value, loggerFactory.CreateLogger<TradeCoordinatorRepository>());
        }

        public void BtnLive_Click()
        {
            PopulateMultiplier();
            CSVhistory("Live");
            AzureHistory("Live");
            CombinedHistory("Live");
        }

        public void BtnSim_Click()
        {
            PopulateMultiplier();
            CSVhistory("Sim");
            //AzureHistory("Sim");
            CombinedHistory("Sim");
        }

        public void CombinedHistory(string LiveOrSim)
        {
            string previousSymbol = "none";
            string BuySellType = "none";
            int CumulativeQty = 0;
            int TradeCount = 0;
            double gain = 0;

            TradeAnalysisForm.tradeAnalysisForm.label1.Text = "Now combining the Azr and Csv tables";
            TradeAnalysisForm.tradeAnalysisForm.label1.Refresh();

            /* Combine Azr and CSV tables into table sorted by unique identifier OrderID */
            DataTable CombinedHist1 = _UniCsv.Clone();
            _UniCsv.AsEnumerable().ToList().ForEach(row => CombinedHist1.ImportRow(row));
            
            if ( LiveOrSim == "Live" ) 
            { _UniAzr.AsEnumerable().ToList().ForEach(row => CombinedHist1.ImportRow(row)); }

            DataTable CombinedHist2 = CombinedHist1.AsEnumerable()
           .OrderBy(r => r.Field<String>("Symbol"))
           .ThenBy(r => r.Field<long>("OrderID"))
           .ThenBy(r => r.Field<String>("Source"))
           .CopyToDataTable();
            CombinedHist2.Columns.Add("BuySellSeq", typeof(int));
            CombinedHist2.Columns.Add("Keep", typeof(bool));

            long OrderID_this = -1;
            long OrderID_prev = -1;
            string Symbol_this;
            string Symbol_prev;

            /* Iterate combined table - if duplicate rows, keep only the azr record */
            bool FirstRow = true;
            DataRow DR_prev = CombinedHist2.Rows[0];
            foreach (DataRow DR_this in CombinedHist2.Rows)
            {
                Symbol_this = DR_this["Symbol"].ToString().Trim();
                Symbol_prev = DR_prev["Symbol"].ToString().Trim();
                OrderID_this = Convert.ToInt64(DR_this["OrderID"]);
                OrderID_prev = Convert.ToInt64(DR_prev["OrderID"]);

                if (FirstRow)
                {
                    DR_this["Keep"] = true;
                }
                else if (OrderID_this == OrderID_prev & Symbol_this == Symbol_prev)
                {
                    DR_this["Keep"] = false;
                }
                else
                {
                    DR_this["Keep"] = true;
                }


                BuySellType = DR_this["BuySellType"].ToString().Trim();
                BuySellType = BuySellText(BuySellType);

                /* Add a sort key where the exit of an old position precedes the start of a new position */
                switch (BuySellType)
                {
                    case "Sell to Close":
                        DR_this["BuySellSeq"] = 1;
                        break;

                    case "Buy to Cover":
                        DR_this["BuySellSeq"] = 2;
                        break;

                    case "Sell":
                        DR_this["BuySellSeq"] = 3;
                        break;

                    case "Buy":
                        DR_this["BuySellSeq"] = 4;
                        break;

                    case "Sell Short":
                        DR_this["BuySellSeq"] = 5;
                        break;

                    case "Buy to Open":
                        DR_this["BuySellSeq"] = 6;
                        break;

                    default:
                        DR_this["BuySellSeq"] = 0;
                        break;
                }

                DR_this["BuySellType"] = BuySellType;
                DR_prev = DR_this;
                FirstRow = false;
            }

            /* Keep non-duplicates, sort order for trade analysis */
            DataTable CombinedHist3;
            CombinedHist3 = CombinedHist2.AsEnumerable()
                .Where(i => i.Field<bool>("Keep") == true)
                .OrderBy(i => i.Field<string>("Symbol"))
                .ThenBy(i => i.Field<DateTime>("FilledDateTime"))
                .ThenBy(i => i.Field<int>("BuySellSeq"))
                .CopyToDataTable();

            /* Add columns  */
            CombinedHist3.Columns.Add("Underlying", typeof(string));
            CombinedHist3.Columns.Add("CumulativeQty", typeof(int));
            CombinedHist3.Columns.Add("Multiplier", typeof(double));
            CombinedHist3.Columns.Add("Debit_Credit", typeof(double));
            CombinedHist3.Columns.Add("GainOrLoss", typeof(double));
            CombinedHist3.Columns.Add("TradeSerial", typeof(int));
            CombinedHist3.Columns.Add("TradeStatus", typeof(string));
            CombinedHist3.Columns.Add("Trades", typeof(long));

            /* Itereate table, populate new columns, modify others */
            foreach (DataRow dr in CombinedHist3.Rows)
            {
                string cleanSym = dr["Symbol"].ToString().Trim().Replace("(HB)", "").Replace("(D)", "");
                string bysel = dr["BuySellType"].ToString().Trim().Substring(0, 3);
                double FilledPrice = Convert.ToDouble(dr["FilledPrice"]);
                int Qty_Filled = Convert.ToInt32(dr["QuantityFilled"]);
                string AssetType;
                double multiplier;

                switch (bysel)
                {
                    case "Buy":
                        FilledPrice = -1 * Math.Abs(FilledPrice);
                        break;

                    case "Sel":
                        FilledPrice = +1 * Math.Abs(FilledPrice);
                        Qty_Filled = -1 * Math.Abs(Qty_Filled);
                        break;
                }

                string Underlying = "";
                string optionPart = "";
                string PutCallFlag = "";
                int spaceLoc = cleanSym.IndexOf(" ", 0);
                int twoLoc = cleanSym.IndexOf("2", 0);
                int putCallFlagLoc = 0;
                if (spaceLoc > 0) /* this is an option */
                {
                    Underlying = cleanSym.Substring(0, 1 + spaceLoc).Trim();
                    AssetType = "Option - ";
                    multiplier = 100.0;

                    optionPart = cleanSym.Substring(spaceLoc).Trim();
                    putCallFlagLoc = 1 + optionPart.IndexOf("P", 0) + optionPart.IndexOf("C", 0);
                    PutCallFlag = optionPart.Substring(putCallFlagLoc, 1);

                    switch (PutCallFlag)
                    {
                        case "P":
                            AssetType += "Put";
                            break;

                        case "C":
                            AssetType += "Call";
                            break;
                    }

                }
                else if (twoLoc > 0) /* this is a future; this logic fails in year 2030 */
                {
                    Underlying = cleanSym.Substring(0, -1 + twoLoc).Trim();
                    AssetType = "Future";
                    multiplier = Multiplier(cleanSym);
                }
                else /* otherwise this symbol is an equity */
                {
                    Underlying = cleanSym;
                    AssetType = "Equity";
                    multiplier = 1.0;
                }

                dr["Symbol"] = cleanSym;
                dr["FilledPrice"] = FilledPrice;
                dr["QuantityFilled"] = Qty_Filled;
                dr["Underlying"] = Underlying;
                dr["AssetType"] = AssetType;
                dr["Debit_Credit"] = multiplier * FilledPrice * Math.Abs(Qty_Filled);
                dr["Multiplier"] = multiplier;
            }

            /* take only filled orders and sort again */
            DataRow[] CombinedHist4 = CombinedHist3.Select("QuantityFilled <> 0 ", "Symbol, FilledDateTime, BuySellSeq");

            /* inititalize previousSymbol value */
            previousSymbol = CombinedHist4[0]["Symbol"].ToString().Trim();


            /* compute cumulative quantity; iterate FORWARD */
            for (int i = 0; i < CombinedHist4.Length; i++)
            {
                string Symbol = CombinedHist4[i]["Symbol"].ToString().Trim();
                int QuantityFilled = Convert.ToInt16(CombinedHist4[i]["QuantityFilled"]);

                if (Symbol == previousSymbol) { CumulativeQty += QuantityFilled; }
                else { CumulativeQty = QuantityFilled; }

                CombinedHist4[i]["CumulativeQty"] = CumulativeQty;
                previousSymbol = Symbol;
            }

            /* Serial number random start */
            Random rnd = new Random();
            int TradeSerial = rnd.Next(3000, 4000);

            previousSymbol = "none";
            string TradeStatus = "none";

            /* compute trade results; iterate BACKWARD */
            for (int i = CombinedHist4.Length - 1; i >= 0; i--)
            {
                string Symbol = CombinedHist4[i]["Symbol"].ToString().Trim();
                string thatSymbol = "";
                CumulativeQty = Convert.ToInt32(CombinedHist4[i]["CumulativeQty"]);
                gain = 0;

                if (Symbol == previousSymbol)
                { }
                else
                { TradeStatus = "Open"; }

                if (CumulativeQty == 0)
                {
                    TradeSerial += 1;
                    TradeStatus = "Closed - ";
                    TradeCount = 1;
                    int PrevIndex = Math.Max(0, i - 1);
                    int PrevCumeQty = Convert.ToInt32(CombinedHist4[PrevIndex]["CumulativeQty"]);
                    if (PrevCumeQty > 0) { TradeStatus += "long"; }
                    else { TradeStatus += "short"; }

                    /* Compute gain; Iterate backwards until another trade encountered or end of data */
                    int j = i;
                    int cume = Convert.ToInt32(CombinedHist4[i]["CumulativeQty"]);
                    do
                    {
                        gain += Convert.ToDouble(CombinedHist4[j]["Debit_Credit"]);

                        /* Detect end of data for this trade */
                        j = j - 1;
                        if (j >= 0)
                        {
                            thatSymbol = CombinedHist4[j]["Symbol"].ToString().Trim();
                            cume = Convert.ToInt32(CombinedHist4[j]["CumulativeQty"]);
                        }
                        else 
                        {
                            cume = 0;
                        }
                    }
                    while (cume != 0 & j >= 0 & thatSymbol == Symbol);
                }
                else 
                {
                    TradeCount = 0;
                }

                CombinedHist4[i]["TradeSerial"] = TradeSerial;
                CombinedHist4[i]["TradeStatus"] = TradeStatus;
                CombinedHist4[i]["Trades"] = TradeCount;
                CombinedHist4[i]["GainOrLoss"] = gain;
                previousSymbol = Symbol;
            }

            /* array back to table */
            DataTable CombinedHist5 = CombinedHist4.CopyToDataTable();


            /* export to Excel */
            TradeAnalysisForm.tradeAnalysisForm.label1.Text = $@"Now creating Excel file; record count = {CombinedHist5.Rows.Count}";
            TradeAnalysisForm.tradeAnalysisForm.label1.Refresh();
            Optimization.Services.ExcelExport e = new Optimization.Services.ExcelExport();
            string xlFolderPath = Properties.Settings.Default.LocalTempFolder;
            e.DataTable2Excel(CombinedHist5, xlFolderPath + "CombinedHist5.xlsx");

        }

        public void CSVhistory(string LiveOrSim)
        {
            TradeAnalysisForm.tradeAnalysisForm.label1.Text = "Now processing TS CSV import table";
            TradeAnalysisForm.tradeAnalysisForm.label1.Refresh();

            string sqlString = "none";
            DataTable Orders1tbl = new DataTable();

            /* get TS CSV data from SQL and add some columns */
            if (LiveOrSim == "Live") { sqlString = $@"select * from Orders_TS_csv order by trim(Symbol), FilledCanceled"; }
            if (LiveOrSim == "Sim") { sqlString = $@"select * from Orders_Sim_TS_csv order by trim(Symbol), FilledCanceled"; }

            using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(Orders1tbl);
            }
            Orders1tbl.Columns.Add("FilledPrice", typeof(double));
            Orders1tbl.Columns.Add("AssetType", typeof(string));
            Orders1tbl.Columns.Add("Multiplier", typeof(double));
            Orders1tbl.Columns.Add("GainOrLoss", typeof(double));
            Orders1tbl.Columns.Add("TradeSerial", typeof(int));
            Orders1tbl.Columns.Add("TradeStatus", typeof(string));
            Orders1tbl.Columns.Add("Commission_Amount", typeof(double));
            Orders1tbl.Columns.Add("OrderNum", typeof(long));

            /* change space in column name to underscore */
            foreach (DataColumn c in Orders1tbl.Columns)
                c.ColumnName = String.Join("_", c.ColumnName.Split());

            /* delete poundal in column name  */
            foreach (DataColumn c in Orders1tbl.Columns)
                c.ColumnName = c.ColumnName.Replace("#", "");

            /* column subset */
            string[] selectedColumns = new[]
            {
                "Entered", "FilledCanceled", "Symbol", "AssetType", "Type", "Quantity", "Qty_Filled", "FilledPrice",
                "Filled_Price", "Order", "OrderNum", "Commission", "Commission_Amount"
            };
            DataTable Orders2tbl = new DataView(Orders1tbl).ToTable(false, selectedColumns);

            /* select filled orders only */
            DataRow[] Orders3ary = Orders2tbl.Select("Qty_Filled > 0 "); //, "Symbol ASC, FilledCanceled ASC");  /* actually, sort is not relevant at this point */

            /* Various calculated and modified column values */
            foreach (DataRow dr in Orders3ary)
            {
                string cleanSym = dr["Symbol"].ToString().Trim().Replace("(HB)", "").Replace("(D)", "");
                string Order = dr["Order"].ToString().Trim();
                string TrigBy = dr["OrderNum"].ToString().Trim();
                double FilledPrice = ConvertTSprice(dr["Filled_Price"].ToString());
                int Qty_Filled = Convert.ToInt32(dr["Qty_Filled"]);
                string bysel = dr["Type"].ToString().Trim().Substring(0, 3);
                string orderType = dr["Type"].ToString().Trim();
                string AssetType = "";

                switch (bysel)
                {
                    case "Buy":
                        FilledPrice = -1 * FilledPrice;
                        break;

                    case "Sel":
                        FilledPrice = +1 * FilledPrice;
                        Qty_Filled = -1 * Qty_Filled;
                        break;
                }


                string commClean = dr["Commission"].ToString().Replace("$", "");
                double commAmt = Convert.ToDouble(commClean);

                dr["Symbol"] = cleanSym;
                dr["AssetType"] = AssetType;
                dr["FilledPrice"] = FilledPrice;
                dr["Qty_Filled"] = Qty_Filled;
                dr["Commission_Amount"] = commAmt;
                dr["OrderNum"] = Convert.ToDouble(Order.Replace("-", "").Trim());
            }

            /* sort */
            DataTable Orders4tbl = Orders3ary.CopyToDataTable();
            var Orders5tbl = Orders4tbl.AsEnumerable()
                   .OrderBy(r => r.Field<string>("Symbol"))
                   .ThenBy(r => r.Field<DateTime?>("FilledCanceled"))
                   .CopyToDataTable();

            /* take only filled orders and sort again */
            DataRow[] Orders6ary = Orders5tbl.Select("Qty_Filled <> 0 ");


            /* array back to table */
            DataTable Orders7tbl = Orders6ary.CopyToDataTable();


            var UnifiedEnum =
                          from o in Orders7tbl.AsEnumerable()
                          select new
                          {
                              Source = "csv",
                              User = "user2",
                              FilledDateTime = o["FilledCanceled"],
                              Symbol = o["Symbol"],
                              AssetType = o["AssetType"],
                              BuySellType = o["Type"],
                              QuantityFilled = o["Qty_Filled"],
                              FilledPrice = o["FilledPrice"],
                              OrderID = o["OrderNum"],
                              Commission = o["Commission_Amount"]
                          };

            _UniCsv = UnifiedEnum.ToDataTable();
        }

        public void AzureHistory(string LiveOrSim)
        {
            TradeAnalysisForm.tradeAnalysisForm.label1.Text = "Now downloading Azure DB history table";
            TradeAnalysisForm.tradeAnalysisForm.label1.Refresh();

            long Id = 1;
            MakeOrderHistTable();
            // // //
            // var x = _tradeCoordinatorRepository.GetOrderHistoryAsync("user2", TradeAssetType.Future, DateTime.Now.AddDays(-90)).Result;
            // // //

            string _connectionString = Properties.Settings.Default.AzureConnString;
            var sqlQuery =
$@"SELECT  [Id]
,[UserId]
,[AssetType]
,[OriginatorId]
,[OrderId]
,[FilledDate]
,[OrderData]
FROM [dbo].[OrderHistory]
";
            var orderHistoryItems = new List<OrderHistoryItem>();
            using (var sqlConn = new SqlConnection(_connectionString))
            {
                sqlConn.Open();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = sqlCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            orderHistoryItems.Add(new OrderHistoryItem
                            {
                                Id = reader.GetInt32(0) ,
                                UserId = reader.GetString(1),
                                OriginatorId = reader.GetInt64(3),
                                OrderId = reader.GetInt64(4),
                                FilledDate = reader.IsDBNull(5) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(5),
                                Order = JsonConvert.DeserializeObject<AccountOrderResponse>(Encoding.UTF8.GetString(Convert.FromBase64String(reader.GetString(6))))//,
                                // // //LastUpdated = reader.IsDBNull(7) ? null : (DateTimeOffset?)reader.GetDateTimeOffset(7)
                            });
                        }
                    }
                }
            }

            TradeAnalysisForm.tradeAnalysisForm.label1.Text = "Now creating field values for Azure DB history table";
            TradeAnalysisForm.tradeAnalysisForm.label1.Refresh();

            foreach (OrderHistoryItem item in orderHistoryItems)
            {
                DataRow dr = _OrderHist.NewRow();
                dr["Id"] = Id;
                if (item.FilledDate is null) { }
                else { dr["FilledDate"] = Convert.ToDateTime(item.FilledDate.Value.ToString()); }
                dr["TSid"] = Convert.ToInt64(item.Id);
                dr["AccountId"] = item.Order.AccountId.ToString();
                dr["AssetType"] = item.Order.AssetType.ToString();
                dr["CommissionFee"] = Convert.ToDouble(item.Order.CommissionFee);
                dr["ContractExpireDate"] = Convert.ToDateTime(item.Order.ContractExpireDate);
                dr["DisplayName"] = item.Order.DisplayName.ToString();
                dr["Duration"] = item.Order.Duration.ToString();
                dr["ExecuteQuantity"] = Convert.ToInt64(item.Order.ExecuteQuantity);
                if (item.Order.FilledCanceled is null) { }
                else { dr["FilledCanceled"] = Convert.ToDateTime(item.Order.FilledCanceled); }
                dr["FilledPrice"] = Convert.ToDouble(item.Order.FilledPrice);
                dr["LimitPrice"] = Convert.ToDouble(item.Order.LimitPrice);
                dr["OrderId"] = Convert.ToInt64(item.Order.OrderId);
                dr["Originator"] = Convert.ToInt64(item.Order.Originator);
                dr["Quantity"] = Convert.ToInt64(item.Order.Quantity);
                dr["QuantityLeft"] = Convert.ToInt64(item.Order.QuantityLeft);
                if (item.Order.RejectReason is null) { }
                else { dr["RejectReason"] = item.Order.RejectReason.ToString(); }
                dr["Routing"] = item.Order.Routing.ToString();
                dr["Status"] = item.Order.Status.ToString();
                dr["StopPrice"] = Convert.ToDouble(item.Order.StopPrice);
                dr["Symbol"] = item.Order.Symbol.ToString();
                dr["TimeStamp"] = Convert.ToDateTime(item.Order.TimeStamp);
                dr["Type"] = item.Order.Type.ToString();
                dr["UnbundledRouteFee"] = Convert.ToDouble(item.Order.UnbundledRouteFee);
                // // //dr["TimeStamp2"] = Convert.ToDateTime(item.LastUpdated.ToString());
                dr["UserId"] = item.UserId.ToString();
                _OrderHist.Rows.Add(dr);
                Id += 1;
            }

            var UnifiedEnum =
                from o in _OrderHist.AsEnumerable()
                where (Convert.ToDouble(o["ExecuteQuantity"]) > 0 && o["UserID"].ToString() == "user2")
                select new
                {
                    Source = "azu",
                    User = o["UserID"],
                    FilledDateTime = o["FilledDate"],
                    Symbol = o["Symbol"],
                    AssetType = o["AssetType"],
                    BuySellType = o["Type"],
                    QuantityFilled = o["ExecuteQuantity"],
                    FilledPrice = o["FilledPrice"],
                    OrderID = o["OrderId"],
                    Commission = o["CommissionFee"]
                };

            _UniAzr = UnifiedEnum.ToDataTable();
        }

        public string BuySellText(string txt)
        {
            /* Conform buy-sell text between csv download and APR return  */
            string rtn = "none";

            switch(txt)
            {
                case "Buy":
                    rtn = "Buy";
                    break;

                case "Buy to Cover":
                    rtn = "Buy to Cover";
                    break;

                case "BuyToCover":
                    rtn = "Buy to Cover";
                    break;

                case "Buy to Open":
                    rtn = "Buy to Open";
                    break;

                case "BuyToOpen":
                    rtn = "Buy to Open";
                    break;

                case "Sell":
                    rtn = "Sell";
                    break;

                case "Sell Short":
                    rtn = "Sell Short";
                    break;

                case "SellShort":
                    rtn = "Sell Short";
                    break;

                case "Sell to Close":
                    rtn = "Sell to Close";
                    break;

                case "SellToClose":
                    rtn = "Sell to Close";
                    break;

                case "Sell to Open":
                    rtn = "Sell Short";
                    break;

                case "Buy to Close":
                    rtn = "Buy to Cover";
                    break;

                default:
                    throw new InvalidOperationException("Buy-Sell text is not valid: " + txt);
            }


            return rtn;
        }

        public void  PopulateMultiplier()
        {
            /* Multiplier values from FuturesValues table to arrays  */
            int j = 0;
            DataTable FuturesValues = DataHelpers.FetchTable("FuturesValues");
            foreach (DataRow dr in FuturesValues.Rows)
            {
                Array.Resize(ref _SymbolRoot, j + 1);
                Array.Resize(ref _Multiplier, j + 1);
                _SymbolRoot[j] = dr["SymbolRoot"].ToString();
                _Multiplier[j] = Convert.ToDouble(dr["Multiplier"]);
                j += 1;
            }
        }

        public double Multiplier(string Symbol)
        {
            double rtn = -1.0;  /* default value represents error if symbol not valid */
            string symRoot = (Symbol.ToString().Substring(0, (Symbol.ToString().Trim().Length - 3)));

            /* probably should replace this code with Array.BinarySearch(_SymbolRoot, SymRoot) */
            for (int i = 0; i < _Multiplier.Length; i++)
            {
                if (_SymbolRoot[i] == symRoot)
                {
                    rtn = _Multiplier[i];
                    break;
                }
            }

            return rtn;
        }

        public static double ConvertTSprice(string numString)
        {
            double rtn = -1; /* default error value */
            string sanitzed = numString.Trim();
            sanitzed = sanitzed.Replace(",", "");
            sanitzed = sanitzed.Replace("$", "");

            /* try simple parse */
            if (Double.TryParse(sanitzed, out rtn))
            { }
            else
            {
                /* apostrophe in Treasury futures */
                int gotApostrophe = sanitzed.IndexOf("'", 1);
                if (gotApostrophe > 0)
                {
                    rtn = ParseApostropheNumber(sanitzed, gotApostrophe);
                    return rtn;
                }

                /* fractions in some grain futures */
                int gotSlash = sanitzed.IndexOf("/", 1);
                if (gotSlash > 0)
                {
                    rtn = ParseFractionNumber(sanitzed);
                    return rtn;
                }
            }

            return rtn;
        }

        public static Double ParseApostropheNumber(string input, int apostropheLoc)
        {
            string decimalTxt, fracTxt;
            double decimalValue, fracValue;
            double rtn = -1;

            try
            {
                decimalTxt = input.Substring(0, apostropheLoc);
                fracTxt = input.Substring(1 + apostropheLoc, input.Length - decimalTxt.Length - 1);

                decimalValue = Convert.ToDouble(decimalTxt);
                fracValue = Convert.ToDouble(fracTxt) / ((double)32.0);  /* financial industry standard; values incremented in half of 1/32nds */
                rtn = decimalValue + fracValue;
            }
            catch (Exception e)
            {
                MessageBox.Show(e.ToString(), "ERROR - conversion of number with apostropohe.", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return rtn;
        }

        public static Double ParseFractionNumber(String input)
        {
            /* https://stackoverflow.com/questions/13903621/convert-a-text-fraction-to-a-decimal */
            input = (input ?? String.Empty).Trim();
            if (String.IsNullOrEmpty(input))
            {
                throw new ArgumentNullException("input");
            }

            /* standard decimal number (e.g. 1.125) */
            if (input.IndexOf('.') != -1 || (input.IndexOf(' ') == -1 && input.IndexOf('/') == -1 && input.IndexOf('\\') == -1))
            {
                Double result;
                if (Double.TryParse(input, out result))
                {
                    return result;
                }
            }

            String[] parts = input.Split(new[] { ' ', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);

            /* stand-off fractional (e.g. 7/8) */
            if (input.IndexOf(' ') == -1 && parts.Length == 2)
            {
                Double num, den;
                if (Double.TryParse(parts[0], out num) && Double.TryParse(parts[1], out den))
                {
                    return num / den;
                }
            }

            /* Number and fraction (e.g. 2 1/2) */
            if (parts.Length == 3)
            {
                Double whole, num, den;
                if (Double.TryParse(parts[0], out whole) && Double.TryParse(parts[1], out num) && Double.TryParse(parts[2], out den))
                {
                    return whole + (num / den);
                }
            }

            /* Bogus, unable to parse */
            return -1;
        }

        public void MakeOrderHistTable()
        {
            _OrderHist = new DataTable();
            _OrderHist.Columns.Add("Id", typeof(long));
            _OrderHist.Columns.Add(new DataColumn { ColumnName = "FilledDate", DataType = typeof(DateTime), AllowDBNull = true });
            _OrderHist.Columns.Add("TSid", typeof(long));
            _OrderHist.Columns.Add("AccountId", typeof(string));
            _OrderHist.Columns.Add("AssetType", typeof(string));
            _OrderHist.Columns.Add("CommissionFee", typeof(double));
            _OrderHist.Columns.Add("ContractExpireDate", typeof(DateTime));
            _OrderHist.Columns.Add("DisplayName", typeof(string));
            _OrderHist.Columns.Add("Duration", typeof(string));
            _OrderHist.Columns.Add("ExecuteQuantity", typeof(long));
            _OrderHist.Columns.Add(new DataColumn { ColumnName = "FilledCanceled", DataType = typeof(DateTime), AllowDBNull = true });
            _OrderHist.Columns.Add("FilledPrice", typeof(double));
            _OrderHist.Columns.Add("LimitPrice", typeof(double));
            _OrderHist.Columns.Add("OrderId", typeof(long));
            _OrderHist.Columns.Add("Originator", typeof(long));
            _OrderHist.Columns.Add("Quantity", typeof(long));
            _OrderHist.Columns.Add("QuantityLeft", typeof(long));
            _OrderHist.Columns.Add("RejectReason", typeof(string));
            _OrderHist.Columns.Add("Routing", typeof(string));
            _OrderHist.Columns.Add("Status", typeof(string));
            _OrderHist.Columns.Add("StopPrice", typeof(double));
            _OrderHist.Columns.Add("Symbol", typeof(string));
            _OrderHist.Columns.Add("TimeStamp", typeof(DateTime));
            _OrderHist.Columns.Add("TriggeredBy", typeof(string));
            _OrderHist.Columns.Add("Type", typeof(string));
            _OrderHist.Columns.Add("UnbundledRouteFee", typeof(double));
            _OrderHist.Columns.Add("Timestamp2", typeof(DateTime));
            _OrderHist.Columns.Add("UserId", typeof(string));
        }

        
        /* ----------- superseded code below  -------------------------------------------------------------------------------------------------------------- */

        public void CSVtableFullTreatment()
        {
            DataTable Orders1tbl = new DataTable();
            int CumulativeQty = 0;
            string previousSymbol = "none";

            int j = 0;

            /* Multiplier values from FuturesValues table to arrays  */
            DataTable FuturesValues = DataHelpers.FetchTable("FuturesValues");
            foreach (DataRow dr in FuturesValues.Rows)
            {
                Array.Resize(ref _SymbolRoot, j + 1);
                Array.Resize(ref _Multiplier, j + 1);
                _SymbolRoot[j] = dr["SymbolRoot"].ToString();
                _Multiplier[j] = Convert.ToDouble(dr["Multiplier"]);
                j += 1;
            }

            /* get TS CSV data from SQL and add some columns */
            string sqlString = $@"select * from Orders_TS_csv order by trim(Symbol), FilledCanceled";
            using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
            using (var cmd = new SqlCommand(sqlString, sqlConn))
            {
                var myAdapter = new SqlDataAdapter(cmd);
                myAdapter.Fill(Orders1tbl);
            }
            Orders1tbl.Columns.Add("FilledPrice", typeof(double));
            Orders1tbl.Columns.Add("UnifiedOrder", typeof(string));
            Orders1tbl.Columns.Add("Underlying", typeof(string));
            Orders1tbl.Columns.Add("AssetType", typeof(string));
            Orders1tbl.Columns.Add("SpecialSort", typeof(int));
            Orders1tbl.Columns.Add("CumulativeQty", typeof(int));
            Orders1tbl.Columns.Add("Multiplier", typeof(double));
            Orders1tbl.Columns.Add("Debit_Credit", typeof(double));
            Orders1tbl.Columns.Add("GainOrLoss", typeof(double));
            Orders1tbl.Columns.Add("TradeSerial", typeof(int));
            Orders1tbl.Columns.Add("TradeStatus", typeof(string));
            Orders1tbl.Columns.Add("Commission_Amount", typeof(double));

            /* change space in column name to underscore */
            foreach (DataColumn c in Orders1tbl.Columns)
                c.ColumnName = String.Join("_", c.ColumnName.Split());

            /* delete poundal in column name  */
            foreach (DataColumn c in Orders1tbl.Columns)
                c.ColumnName = c.ColumnName.Replace("#", "");

            /* column subset */
            string[] selectedColumns = new[]
            {
                "Entered", "FilledCanceled", "Symbol", "Underlying", "AssetType", "UnifiedOrder", "Type", "Quantity", "Qty_Filled", "FilledPrice",
                "Filled_Price", "Order", "OrderNum", "SpecialSort", "CumulativeQty", "Multiplier", "Debit_Credit", "Commission", "Commission_Amount",
                "GainOrLoss", "TradeSerial", "TradeStatus"
            };
            DataTable Orders2tbl = new DataView(Orders1tbl).ToTable(false, selectedColumns);

            /* select filled orders only */
            DataRow[] Orders3ary = Orders2tbl.Select("Qty_Filled > 0 "); //, "Symbol ASC, FilledCanceled ASC");  /* actually, sort is not relevant at this point */

            /* Various calculated and modified column values */
            foreach (DataRow dr in Orders3ary)
            {
                string cleanSym = dr["Symbol"].ToString().Trim().Replace("(HB)", "").Replace("(D)", "");
                string OrderNum = dr["Order"].ToString().Trim();
                double FilledPrice = ConvertTSprice(dr["Filled_Price"].ToString());
                int Qty_Filled = Convert.ToInt32(dr["Qty_Filled"]);
                string bysel = dr["Type"].ToString().Trim().Substring(0, 3);
                string orderType = dr["Type"].ToString().Trim();
                string AssetType = "";
                double multiplier;

                switch (bysel)
                {
                    case "Buy":
                        FilledPrice = -1 * FilledPrice;
                        break;

                    case "Sel":
                        FilledPrice = +1 * FilledPrice;
                        Qty_Filled = -1 * Qty_Filled;
                        break;
                }

                string Underlying = "";
                int spaceLoc = cleanSym.IndexOf(" ", 0);
                int twoLoc = cleanSym.IndexOf("2", 0);
                if (spaceLoc > 0) /* this is an option */
                {
                    Underlying = cleanSym.Substring(0, 1 + spaceLoc).Trim();
                    AssetType = "Option";
                    multiplier = 100.0;
                }
                else if (twoLoc > 0) /* this is a future; this logic fails in year 2030 */
                {
                    Underlying = cleanSym.Substring(0, -1 + twoLoc).Trim();
                    AssetType = "Future";
                    multiplier = Multiplier(cleanSym);
                }
                else /* otherwise this symbol is an equity */
                {
                    Underlying = cleanSym;
                    AssetType = "Equity";
                    multiplier = 1.0;
                }

                switch (orderType)
                {
                    case "Buy":
                        dr["SpecialSort"] = 3;
                        break;
                    case "Sell":
                        dr["SpecialSort"] = 2;
                        break;
                    case "Buy to Cover":
                        dr["SpecialSort"] = 1;
                        break;
                    case "Sell Short":
                        dr["SpecialSort"] = 4;
                        break;
                    default:
                        dr["SpecialSort"] = 0;
                        break;
                }

                string commClean = dr["Commission"].ToString().Replace("$", "");
                double commAmt = Convert.ToDouble(commClean);

                dr["Symbol"] = cleanSym;
                dr["Underlying"] = Underlying;
                dr["AssetType"] = AssetType;
                dr["FilledPrice"] = FilledPrice;
                dr["Debit_Credit"] = multiplier * FilledPrice * Math.Abs(Qty_Filled);
                dr["Qty_Filled"] = Qty_Filled;
                dr["Commission_Amount"] = commAmt;
                dr["Multiplier"] = multiplier;
            }

            /* sort */
            DataTable Orders4tbl = Orders3ary.CopyToDataTable();
            var Orders5tbl = Orders4tbl.AsEnumerable()
                   .OrderBy(r => r.Field<string>("Symbol"))
                   .ThenBy(r => r.Field<DateTime?>("FilledCanceled"))
                   .ThenBy(r => r.Field<int>("SpecialSort"))
                   .CopyToDataTable();

            /* take only filled orders and sort again */
            DataRow[] Orders6ary = Orders5tbl.Select("Qty_Filled <> 0 ", "Symbol, FilledCanceled, SpecialSort");

            /* inititalize previousSymbol value */
            previousSymbol = Orders6ary[0]["Symbol"].ToString().Trim();

            /* compute cumulative quantity; iterate FORWARD */
            for (int i = 0; i < Orders6ary.Length; i++)
            {
                string Symbol = Orders6ary[i]["Symbol"].ToString().Trim();
                int Qty_Filled = Convert.ToInt16(Orders6ary[i]["Qty_Filled"]);

                if (Symbol == previousSymbol) { CumulativeQty += Qty_Filled; }
                else { CumulativeQty = Qty_Filled; }

                Orders6ary[i]["CumulativeQty"] = CumulativeQty;
                previousSymbol = Symbol;
            }

            /* Serial number random start */
            Random rnd = new Random();
            int TradeSerial = rnd.Next(3000, 4000);

            previousSymbol = "none";
            string TradeStatus = "none";

            /* compute trade results; iterate BACKWARD */
            for (int i = Orders6ary.Length - 1; i >= 0; i--)
            {
                string Symbol = Orders6ary[i]["Symbol"].ToString().Trim();
                CumulativeQty = Convert.ToInt32(Orders6ary[i]["CumulativeQty"]);

                if (Symbol == previousSymbol)
                { }
                else
                { TradeStatus = "Open"; }

                if (CumulativeQty == 0)
                {
                    TradeSerial += 1;
                    TradeStatus = "Closed - ";
                    int PrevIndex = Math.Max(0, i - 1);
                    int PrevCumeQty = Convert.ToInt32(Orders6ary[PrevIndex]["CumulativeQty"]);
                    if (PrevCumeQty > 0) { TradeStatus += "long"; }
                    else { TradeStatus += "short"; }
                }

                Orders6ary[i]["TradeSerial"] = TradeSerial;
                Orders6ary[i]["TradeStatus"] = TradeStatus;
                Orders6ary[i]["GainOrLoss"] = 0.00;
                previousSymbol = Symbol;
            }

            /* array back to table */
            DataTable Orders7tbl = Orders6ary.CopyToDataTable();

            /* export to Excel */
            Optimization.Services.ExcelExport e = new Optimization.Services.ExcelExport();
            string xlFolderPath = Properties.Settings.Default.LocalTempFolder;
            e.DataTable2Excel(Orders1tbl, xlFolderPath + "Orders1.xlsx");
            e.DataTable2Excel(Orders7tbl, xlFolderPath + "Orders7.xlsx");
        }

        public async void AzureOrderHistoryToExcel()
        {
            await AzureOrderHistoryDownload();

            /* export to Excel */
            Optimization.Services.ExcelExport e = new Optimization.Services.ExcelExport();
            string xlFolderPath = Properties.Settings.Default.LocalTempFolder;
            e.DataTable2Excel(_OrderHist, xlFolderPath + "OrderHist.xlsx");

            System.Media.SystemSounds.Beep.Play();
            MessageBox.Show("DONE - button 1");
        }

        private async Task AzureOrderHistoryDownload()
        {
            long Id = 1;
            DateTime testDate = DateTime.Now.AddBusinessDays(10);
            DateTime filledDateStart = new DateTime(2020, 10, 18);
            IEnumerable<OrderHistoryItem> orderHistoryItems;

            orderHistoryItems = await _tradeCoordinatorRepository.GetOrderHistoryAsync(
                _tradeStationApiOptions.Value.AccountId, TradeAssetType.Equity, filledDateStart);
            Id = AzureHistory2Table(orderHistoryItems, Id);

            orderHistoryItems = await _tradeCoordinatorRepository.GetOrderHistoryAsync(
                _tradeStationApiOptions.Value.AccountId, TradeAssetType.Future, filledDateStart);
            Id = AzureHistory2Table(orderHistoryItems, Id);

            orderHistoryItems = await _tradeCoordinatorRepository.GetOrderHistoryAsync(
                _tradeStationApiOptions.Value.AccountId, TradeAssetType.Option, filledDateStart);
            Id = AzureHistory2Table(orderHistoryItems, Id);
        }

        private long AzureHistory2Table(IEnumerable<OrderHistoryItem> orderHistoryItems, long Id)
        {
            foreach (OrderHistoryItem item in orderHistoryItems)
            {
                DataRow dr = _OrderHist.NewRow();
                dr["Id"] = Id;
                if (item.FilledDate is null) { }
                else { dr["FilledDate"] = Convert.ToDateTime(item.FilledDate.Value.ToString()); }
                dr["TSid"] = Convert.ToInt64(item.Id);
                dr["AccountId"] = item.Order.AccountId.ToString();
                dr["AssetType"] = item.Order.AssetType.ToString();
                dr["CommissionFee"] = Convert.ToDouble(item.Order.CommissionFee);
                dr["ContractExpireDate"] = Convert.ToDateTime(item.Order.ContractExpireDate);
                dr["DisplayName"] = item.Order.DisplayName.ToString();
                dr["Duration"] = item.Order.Duration.ToString();
                dr["ExecuteQuantity"] = Convert.ToInt64(item.Order.ExecuteQuantity);
                if (item.Order.FilledCanceled is null) { }
                else { dr["FilledCanceled"] = Convert.ToDateTime(item.Order.FilledCanceled); }
                dr["FilledPrice"] = Convert.ToDouble(item.Order.FilledPrice);
                dr["LimitPrice"] = Convert.ToDouble(item.Order.LimitPrice);
                dr["OrderId"] = Convert.ToInt64(item.Order.OrderId);
                dr["Originator"] = Convert.ToInt64(item.Order.Originator);
                dr["Quantity"] = Convert.ToInt64(item.Order.Quantity);
                dr["QuantityLeft"] = Convert.ToInt64(item.Order.QuantityLeft);
                if (item.Order.RejectReason is null) { }
                else { dr["RejectReason"] = item.Order.RejectReason.ToString(); }
                dr["Routing"] = item.Order.Routing.ToString();
                dr["Status"] = item.Order.Status.ToString();
                dr["StopPrice"] = Convert.ToDouble(item.Order.StopPrice);
                dr["Symbol"] = item.Order.Symbol.ToString();
                dr["TimeStamp"] = Convert.ToDateTime(item.Order.TimeStamp);
                dr["Type"] = item.Order.Type.ToString();
                dr["UnbundledRouteFee"] = Convert.ToDouble(item.Order.UnbundledRouteFee);
                dr["TimeStamp2"] = Convert.ToDateTime(item.LastUpdated.ToString());
                dr["UserId"] = item.UserId.ToString();
                _OrderHist.Rows.Add(dr);
                Id += 1;
            }

            return Id;
        }
    }
}
