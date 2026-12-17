using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;
using TradeStation.TradeLogic;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Drawing;
using System.Media;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
#nullable enable


namespace DataImporter
{
    public partial class DataSummoner : Form
    {
        DataTable _Positions, _Orders;
   
        static string NullToString(object Value)
        {
            /* https://stackoverflow.com/questions/12300744/a-function-to-convert-null-to-string */
            return Value == null ? "" : Value.ToString();
            //return Value == null || Value == DBNull.Value ? "" : (string)Value;
        }

        public void NewSymRecords(string AssetType, String? MySymbol = null, DateTime? Expiration = null, DateTime? FirstNotice = null)
        {
            DataRow[] RowArray; 
            DataRow[] RowArrayFV;
            string[] Syms = new string[999];
            string DisplaySymbol = "";
            int idx = 0;
            int newNum = 0;
            int newOpp = 0;
            int newOppSim = 0;
            int intTkey;

            /* Get tables */
            DataTable dtSettings = DataHelpers.FetchTable("TrSettings");
            DataTable dtTradeCoordinator = DataHelpers.FetchTable("TradeCoordinator");
            DataTable dtTradeCoordinatorSim = DataHelpers.FetchTable("TradeCoordinator_Sim");
            DataTable dtSymbols = DataHelpers.FetchTable("Symbols");
            DataTable dtFuturesXref = DataHelpers.FetchTable("FuturesXref");
            DataTable dtFuturesValues = DataHelpers.FetchTable("FuturesValues");
            

            if (MySymbol is null)
            {
                /* Fetch and read-in text file with new symbols */
                OpenFileDialog dialog = new OpenFileDialog();
                dialog.Filter = "Text Files (*.txt)|*.txt";
                dialog.FilterIndex = 1;
                dialog.Multiselect = false;
                dialog.Title = "Select text file with new symbols";
                dialog.ShowDialog();
                string FilePath = dialog.FileName;
                if (FilePath == "") { return; }
                var lines = File.ReadLines(FilePath);
                foreach (var line in lines)
                {
                    Syms[idx] = line;
                    idx += 1;
                }
            }
            else
            {
                /* Default only single value in array */
                Syms[idx] = MySymbol;
                idx += 1;
            }

            /* Determine next Symbol serial number */
            RowArray = dtSymbols.Select();
            for (int k = 0; k <= RowArray.Length - 1; k++)
            {
                intTkey = Convert.ToInt32(RowArray[k].ItemArray[1].ToString().Trim());
                if (intTkey > newNum) { newNum = intTkey; }
            }

            /* Determine next Opportunity numbers */
            RowArray = dtTradeCoordinator.Select();
            for (int k = 0; k <= RowArray.Length - 1; k++)
            {
                intTkey = Convert.ToInt32(RowArray[k]["Opportunity"].ToString().Trim());
                if (intTkey > newOpp) { newOpp = intTkey; }
            }

            RowArray = dtTradeCoordinatorSim.Select();
            for (int k = 0; k <= RowArray.Length - 1; k++)
            {
                intTkey = Convert.ToInt32(RowArray[k]["Opportunity"].ToString().Trim());
                if (intTkey > newOpp) { newOppSim = intTkey; }
            }

            for (int n = 0; n <= idx - 1; n++)
            {
                DisplaySymbol = Syms[n].Trim();
                StatusLabel.Text = $@"Symbol...   {DisplaySymbol}";
                StatusLabel.Refresh();

                /* TradeCoordinator (Azure) ======================================================================== */
                newOpp += 1;
                RowArray = dtTradeCoordinator.Select("Symbol = '" + Syms[n].Trim() + "'");
                if (RowArray.Length == 0)
                {
                    string SQLtxt =
@$"insert into TradeCoordinator 
(Symbol, EntryUpper, EntryLower, AssetType, OrderType, Active, ROIPercent, Opportunity, TimedExitDays) 
values 
('{Syms[n].Trim()}', 0, 0, '{AssetType}', 'Hold', 0, 0, {newOpp.ToString().Trim()}, 5)";

                    using (SqlConnection con = new SqlConnection(Properties.Settings.Default.AzureConnString))
                    {
                        con.Open();
                        SqlCommand sqlCmd = new SqlCommand
                        {
                            CommandType = CommandType.Text,
                            CommandText = SQLtxt,
                            Connection = con,
                        };
                        sqlCmd.ExecuteNonQuery();
                    }
                }

                /* TradeCoordinatorSim (Azure) ======================================================================== */
                newOpp += 1;
                RowArray = dtTradeCoordinatorSim.Select("Symbol = '" + Syms[n].Trim() + "'");
                if (RowArray.Length == 0)
                {
                    string SQLtxt =
@$"insert into TradeCoordinator_Sim 
(Symbol, EntryUpper, EntryLower, AssetType, OrderType, Active, ROIPercent, Opportunity, TimedExitDays) 
values 
('{Syms[n].Trim()}', 0, 0, '{AssetType}', 'Hold', 0, 0, {newOpp.ToString().Trim()}, 5)";

                    using (SqlConnection con = new SqlConnection(Properties.Settings.Default.AzureConnString))
                    {
                        con.Open();
                        SqlCommand sqlCmd = new SqlCommand
                        {
                            CommandType = CommandType.Text,
                            CommandText = SQLtxt,
                            Connection = con,
                        };
                        sqlCmd.ExecuteNonQuery();
                    }
                }

                /* TrSettings (Azure) ============================================================================== */
                RowArray = dtSettings.Select("Symbol = '" + Syms[n].Trim() + "' AND BarInterval = '01 day'");
                if (RowArray.Length == 0)
                {
                    string SQLtxt =
                        "insert into TrSettings " +
                        "(Symbol, BarInterval, tKey, SliceSize, LookBack, LookAhead, Prcentile, " +
                        "DeltaThreshold, BailFactor, ExitFactor, MaxPositions, LossPause, BlockConsecutive, AfterLossPause, RatioBuySel) " +
                        "values " +
                        "('" + Syms[n].Trim() + "' , '01 day', 'Live', 20, 100, 5, 10, " +
                        "0.50, 3, 2.00, 5, 0, 0, 0, 0)";
                    using (SqlConnection con = new SqlConnection(Properties.Settings.Default.AzureConnString))
                    {
                        con.Open();
                        SqlCommand sqlCmd = new SqlCommand
                        {
                            CommandType = CommandType.Text,
                            CommandText = SQLtxt,
                            Connection = con,
                        };
                        sqlCmd.ExecuteNonQuery();
                    }
                }

                /* Symbols (local) ============================================================================== */
                newNum += 1;
                string Cat = "n/a";
                if (AssetType == "Future") Cat = "FUT";
                if (AssetType == "Equity") Cat = "EQT";
                if (AssetType == "EquityOTC") Cat = "OTC";
                RowArray = dtSymbols.Select("Sym = '" + Syms[n].Trim() + "'");

                if (RowArray.Length == 0)  /* New record */
                {
                    string ExpTxt = Expiration != null ? "'" + Expiration.Value.ToString("MM/dd/yyyy") + "'" : "NULL";
                    string FnTxt = FirstNotice != null ? "'" + FirstNotice.Value.ToString("MM/dd/yyyy") + "'" : "NULL";
                    string SQLtxt =
$@"insert into Symbols 
(tKey, Sym, Volatility, Pool, Category, Expiration, FirstNotice) 
values 
('{newNum.ToString()}', '{Syms[n].Trim()}', 0, 0, '{Cat}', {ExpTxt}, {FnTxt} )";

                    using (SqlConnection con = new SqlConnection(DataHelpers.LocalConnectionString))
                    {
                        con.Open();
                        SqlCommand sqlCmd = new SqlCommand
                        {
                            CommandType = CommandType.Text,
                            CommandText = SQLtxt,
                            Connection = con,
                        };
                        sqlCmd.ExecuteNonQuery();
                    }
                }

                if (RowArray.Length == 1)  /* Update existing record */
                {
                    string ExpTxt = Expiration != null ? "'" + Expiration.Value.ToString("MM/dd/yyyy") + "'" : "NULL";
                    string FnTxt = FirstNotice != null ? "'" + FirstNotice.Value.ToString("MM/dd/yyyy") + "'" : "NULL";
                    string SQLtxt =
$@"update Symbols set
Expiration = {ExpTxt}, FirstNotice = {FnTxt}
where Sym = '{Syms[n].Trim()}'";

                    using (SqlConnection con = new SqlConnection(DataHelpers.LocalConnectionString))
                    {
                        con.Open();
                        SqlCommand sqlCmd = new SqlCommand
                        {
                            CommandType = CommandType.Text,
                            CommandText = SQLtxt,
                            Connection = con,
                        };
                        sqlCmd.ExecuteNonQuery();
                    }
                }


                /* FuturesXref (local) ====================================================================== */
                 
                RowArray = dtFuturesXref.Select($@"Symbol = '{Syms[n].Trim()}'");
                if (AssetType == "Future")
                {
                    String SubSymbol = Syms[n].Trim().Substring(0, Syms[n].Trim().Length - 3);

                    RowArrayFV = dtFuturesValues.Select($@"SymbolRoot = '{SubSymbol}' ");
                    if (RowArray.Length == 0 & RowArrayFV.Length == 1 && AssetType == "Future")
                    {
                        /* substitute Alt for Root if Alt is not null */
                        string ContinuousSymbol = "@" + RowArrayFV[0]["SymbolRoot"].ToString().Trim();
                        string AltSymbol = NullToString(RowArrayFV[0]["AltSymbol"]).Trim();
                        if (AltSymbol.Length > 0) { ContinuousSymbol = "@" + AltSymbol.ToString().Trim(); }

                        string SQLtxt =
    $@"insert into FuturesXref
(Continuous, Symbol, Active) 
values ('{ContinuousSymbol}', '{Syms[n].Trim()}', 0 )";

                        using (SqlConnection con = new SqlConnection(DataHelpers.LocalConnectionString))
                        {
                            con.Open();
                            SqlCommand sqlCmd = new SqlCommand
                            {
                                CommandType = CommandType.Text,
                                CommandText = SQLtxt,
                                Connection = con,
                            };
                            sqlCmd.ExecuteNonQuery();
                        }
                    }
                }


                if (MySymbol is null)
                {
                    StatusLabel.Text = "Status: Done. ";
                    StatusLabel.Refresh();
                    _ = MessageBox.Show("New symbol records", "Done", MessageBoxButtons.OK);
                }
            }
        }

        private async void MarginOrdersAndPositions() 
        {
            CreateDataTables();

            /* get the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            /* get margin brokerage account */
            IReadOnlyCollection<AccountResponse> allAccounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
            AccountResponse marginAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Margin);

            /* get all current positions for the margin account */
            IReadOnlyCollection<AccountPositionResponse> allPositions = await _tradeStationApiClient.GetAccountPositionsAsync(marginAccount, authToken);

            int Id = 0;
            /* iterate thru positions */
            foreach (AccountPositionResponse Stock in allPositions)
            {
                Id += 1;
                DataRow dr = _Positions.NewRow();

                dr["Id"] = Id;
                dr["AccountId"] = Stock.AccountId;
                dr["AccountMarketValue"] = Stock.AccountMarketValue;
                dr["AccountOpenProfitLoss"] = Stock.AccountOpenProfitLoss;
                dr["AccountTotalCost"] = Stock.AccountTotalCost;
                dr["Alias"] = Stock.Alias;
                dr["AskPrice"] = Stock.AskPrice;
                dr["AskPriceDisplay"] = Stock.AskPriceDisplay;
                dr["AssetType"] = Stock.AssetType;
                dr["AveragePrice"] = Stock.AveragePrice;
                dr["AveragePriceDisplay"] = Stock.AveragePriceDisplay;
                dr["BidPrice"] = Stock.BidPrice;
                dr["BidPriceDisplay"] = Stock.BidPriceDisplay;
                dr["BigPointValue"] = Stock.BigPointValue;

                if (Stock.ContractExpireDate == Convert.ToDateTime("1/1/0001 5:00:00 AM")) 
                { /* skip this one; TS default empty value */ }
                else { dr["ContractExpireDate"] = Stock.ContractExpireDate; }

                dr["ConversionRate"] = Stock.ConversionRate;
                dr["CostBasisCalculation"] = Stock.CostBasisCalculation;
                dr["Country"] = Stock.Country;
                dr["Currency"] = Stock.Currency;
                dr["DayTradeMargin"] = Stock.DayTradeMargin;
                dr["Description"] = Stock.Description;
                dr["DisplayName"] = Stock.DisplayName;
                dr["InitialMargin"] = Stock.InitialMargin;
                dr["Key"] = Stock.Key;
                dr["LastPrice"] = Stock.LastPrice;
                dr["LastPriceDisplay"] = Stock.LastPriceDisplay;
                dr["LongShort"] = Stock.LongShort;
                dr["MaintenanceMargin"] = Stock.MaintenanceMargin;
                dr["MarkToMarketPrice"] = Stock.MarkToMarketPrice;
                dr["MarketValue"] = Stock.MarketValue;
                dr["OpenProfitLoss"] = Stock.OpenProfitLoss;
                dr["OpenProfitLossPercent"] = Stock.OpenProfitLossPercent;
                dr["OpenProfitLossQty"] = Stock.OpenProfitLossQty;
                dr["Quantity"] = Stock.Quantity;
                dr["RequiredMargin"] = Stock.RequiredMargin;
                dr["SettlePrice"] = Stock.SettlePrice;
                dr["StrikePrice"] = Stock.StrikePrice;
                dr["StrikePriceDisplay"] = Stock.StrikePriceDisplay;
                dr["Symbol"] = Stock.Symbol;
                dr["TimeStamp"] = Stock.TimeStamp;
                dr["TodaysProfitLoss"] = Stock.TodaysProfitLoss;
                dr["TotalCost"] = Stock.TotalCost;

                _Positions.Rows.Add(dr);
            }

            //ExcelExporter.ExportDataTableToExcel(_Positions, _PositionsXLpath);  /* Excel exporter deprecated due to interop errors */
            Table2Sql(_Positions, "Positions", true);

            Id = 0;
            DateTime ordersFromDate = DateTime.UtcNow.Date.SubtractBusinessDays(_daysBack);
            IReadOnlyCollection<AccountOrderResponse> allRecentOrders = await _tradeStationApiClient.GetAccountOrdersAsync(marginAccount, ordersFromDate, authToken);
            foreach (AccountOrderResponse resp in allRecentOrders)
            {
                Id += 1;
                DataRow oRow = _Orders.NewRow();
                oRow["Id"] = Id;
                oRow["AccountId"] = resp.AccountId;
                oRow["AdvancedOptions"] = resp.AdvancedOptions;
                oRow["Alias"] = resp.Alias;
                oRow["AssetType"] = resp.AssetType.ToString();
                oRow["CommissionFee"] = resp.CommissionFee;
                
                if (resp.ContractExpireDate == Convert.ToDateTime("1/1/0001 5:00:00 AM"))
                { /* skip this one; TS default empty value */ }
                else { oRow["ContractExpireDate"] = resp.ContractExpireDate; }

                oRow["ConversionRate"] = resp.ConversionRate;
                oRow["CostBasisCalculation"] = resp.CostBasisCalculation;
                oRow["Country"] = resp.Country;
                oRow["Denomination"] = resp.Denomination;
                oRow["DisplayName"] = resp.DisplayName;
                oRow["Duration"] = resp.Duration;
                oRow["ExecuteQuantity"] = resp.ExecuteQuantity;
                if (resp.FilledCanceled is null) oRow["FilledCanceled"] = DBNull.Value;
                else oRow["FilledCanceled"] = resp.FilledCanceled;
                oRow["FilledPrice"] = resp.FilledPrice;
                oRow["FilledPriceText"] = resp.FilledPriceText;
                oRow["GroupName"] = resp.GroupName;
                oRow["Legs"] = resp.Legs; 
                oRow["LimitPrice"] = resp.LimitPrice;
                oRow["LimitPriceText"] = resp.LimitPriceText;
                oRow["MarketActivationRules"] = resp.MarketActivationRules;
                oRow["MinMove"] = resp.MinMove;
                oRow["OrderId"] = resp.OrderId;
                oRow["Originator"] = resp.Originator;
                oRow["Quantity"] = resp.Quantity;
                oRow["QuantityLeft"] = resp.QuantityLeft;
                oRow["RejectReason"] = resp.RejectReason;
                oRow["Routing"] = resp.Routing;
                oRow["Spread"] = resp.Spread;
                oRow["Status"] = resp.Status;
                oRow["StatusDescription"] = resp.StatusDescription;
                oRow["StopPrice"] = resp.StopPrice;
                oRow["StopPriceText"] = resp.StopPriceText;
                oRow["Symbol"] = resp.Symbol;
                oRow["TimeActivationRules"] = resp.TimeActivationRules;
                oRow["TimeStamp"] = resp.TimeStamp;
                oRow["TrailingStop"] = resp.TrailingStop;
                oRow["TriggeredBy"] = resp.TriggeredBy;
                oRow["Type"] = resp.Type.ToString();
                oRow["UnbundledRouteFee"] = resp.UnbundledRouteFee;
                _Orders.Rows.Add(oRow);
            }

            //ExcelExporter.ExportDataTableToExcel(_Orders, _OrdersXLpath); /* Excel exporter deprecated due to interop errors */
            Table2Sql(_Orders, "Orders", true);

            MessageBox.Show("done...");
        }

        public static void Table2Sql(DataTable CStable, string SQLtable, bool purgePreviousRecords = false)
        {
            using (SqlConnection conn = new SqlConnection(Properties.Settings.Default.CnxStr))
            {
                conn.Open();

                /* purge all previous records */
                if (purgePreviousRecords)
                {
                    SqlCommand sqlCmd = new SqlCommand
                    {
                        CommandType = CommandType.Text,
                        CommandText = "DELETE FROM " + SQLtable,
                        Connection = conn,
                        CommandTimeout = 300  /* allow 5 minutes, takes a long time if tables are big */
                    };
                    sqlCmd.ExecuteNonQuery();
                }

                /* copy tabls to SQL server */
                using (var bulkCopy = new SqlBulkCopy(conn))
                {
                    bulkCopy.DestinationTableName = SQLtable;
                    bulkCopy.BatchSize = 100 + CStable.Rows.Count;
                    bulkCopy.WriteToServer(CStable, DataRowState.Added);
                }
            }
        }

        private async void Options() 
        {
            CreateDataTables();

            /* get the auth token */
            ITokenData tokenData = await _tokenService.GetAuthTokenAsync();
            string authToken = tokenData.AuthToken;

            /* get margin brokerage account */
            IReadOnlyCollection<AccountResponse> allAccounts = await _tradeStationApiClient.GetAccountsAsync(authToken);
            AccountResponse marginAccount = allAccounts.FirstOrDefault(acct => acct.Type == AccountType.Margin);

            string firstSymbol = "BA";
            double strikePriceLow = 190;
            double strikePriceHigh = 210;
            DateTime expirationDateLow = new DateTime(2021, 1, 16);
            DateTime expirationDateHigh = new DateTime(2021, 2, 28);

            var stockOptionResponse = await _tradeStationApiClient.GetOptionsContracts(firstSymbol, expirationDateLow, expirationDateHigh, strikePriceLow, strikePriceHigh, authToken);

            /* code not completed... 01/11/2021 */ 
        }

        void CreateDataTables()
        {
            _Positions = new DataTable();
            _Positions.Columns.Add("Id", typeof(long));
            _Positions.Columns.Add("AccountID", typeof(string));
            _Positions.Columns.Add("AccountMarketValue", typeof(double));
            _Positions.Columns.Add("AccountOpenProfitLoss", typeof(double));
            _Positions.Columns.Add("AccountTotalCost", typeof(double));
            _Positions.Columns.Add("Alias", typeof(string));
            _Positions.Columns.Add("AskPrice", typeof(double));
            _Positions.Columns.Add("AskPriceDisplay", typeof(double));
            _Positions.Columns.Add("AssetType", typeof(string));
            _Positions.Columns.Add("AveragePrice", typeof(double));
            _Positions.Columns.Add("AveragePriceDisplay", typeof(double));
            _Positions.Columns.Add("BidPrice", typeof(double));
            _Positions.Columns.Add("BidPriceDisplay", typeof(double));
            _Positions.Columns.Add("BigPointValue", typeof(double));
            _Positions.Columns.Add(new DataColumn { ColumnName = "ContractExpireDate", DataType = typeof(DateTime), AllowDBNull = true });
            _Positions.Columns.Add("ConversionRate", typeof(double));
            _Positions.Columns.Add("CostBasisCalculation", typeof(string));
            _Positions.Columns.Add("Country", typeof(string));
            _Positions.Columns.Add("Currency", typeof(string));
            _Positions.Columns.Add("DayTradeMargin", typeof(double));
            _Positions.Columns.Add("Description", typeof(string));
            _Positions.Columns.Add("DisplayName", typeof(string));
            _Positions.Columns.Add("InitialMargin", typeof(double));
            _Positions.Columns.Add("Key", typeof(string));
            _Positions.Columns.Add("LastPrice", typeof(double));
            _Positions.Columns.Add("LastPriceDisplay", typeof(double));
            _Positions.Columns.Add("LongShort", typeof(string));
            _Positions.Columns.Add("MaintenanceMargin", typeof(double));
            _Positions.Columns.Add("MarkToMarketPrice", typeof(double));
            _Positions.Columns.Add("MarketValue", typeof(double));
            _Positions.Columns.Add("OpenProfitLoss", typeof(double));
            _Positions.Columns.Add("OpenProfitLossPercent", typeof(double));
            _Positions.Columns.Add("OpenProfitLossQty", typeof(double));
            _Positions.Columns.Add("Quantity", typeof(double));
            _Positions.Columns.Add("RequiredMargin", typeof(double));
            _Positions.Columns.Add("SettlePrice", typeof(double));
            _Positions.Columns.Add("StrikePrice", typeof(double));
            _Positions.Columns.Add("StrikePriceDisplay", typeof(double));
            _Positions.Columns.Add("Symbol", typeof(string));
            _Positions.Columns.Add("TimeStamp", typeof(DateTime));
            _Positions.Columns.Add("TodaysProfitLoss", typeof(double));
            _Positions.Columns.Add("TotalCost", typeof(double));

            string PositionsScript = GetCreateTableSql(_Positions);

            _Orders = new DataTable();
            _Orders.Columns.Add("Id", typeof(long));
            _Orders.Columns.Add("AccountID", typeof(string));
            _Orders.Columns.Add("AdvancedOptions", typeof(string));
            _Orders.Columns.Add("Alias", typeof(string));
            _Orders.Columns.Add("AssetType", typeof(string));
            _Orders.Columns.Add("CommissionFee", typeof(double));
            _Orders.Columns.Add("ContractExpireDate", typeof(DateTime));
            _Orders.Columns.Add("ConversionRate", typeof(double));
            _Orders.Columns.Add("CostBasisCalculation", typeof(string));
            _Orders.Columns.Add("Country", typeof(string));
            _Orders.Columns.Add("Denomination", typeof(string));
            _Orders.Columns.Add("DisplayName", typeof(string));
            _Orders.Columns.Add("DisplayType", typeof(long));
            _Orders.Columns.Add("Duration", typeof(string));
            _Orders.Columns.Add("ExecuteQuantity", typeof(long));
            _Orders.Columns.Add(new DataColumn { ColumnName = "FilledCanceled", DataType = typeof(DateTime), AllowDBNull = true });
            _Orders.Columns.Add("FilledPrice", typeof(double));
            _Orders.Columns.Add("FilledPriceText", typeof(string));
            _Orders.Columns.Add("GroupName", typeof(string));
            _Orders.Columns.Add("Legs", typeof(string));
            _Orders.Columns.Add("LimitPrice", typeof(double));
            _Orders.Columns.Add("LimitPriceText", typeof(string));
            _Orders.Columns.Add("MarketActivationRules", typeof(string));
            _Orders.Columns.Add("MinMove", typeof(double));
            _Orders.Columns.Add("OrderID", typeof(long));
            _Orders.Columns.Add("Originator", typeof(long));
            _Orders.Columns.Add("Quantity", typeof(long));
            _Orders.Columns.Add("QuantityLeft", typeof(long));
            _Orders.Columns.Add("RejectReason", typeof(string));
            _Orders.Columns.Add(new DataColumn { ColumnName = "Routing", DataType = typeof(string), AllowDBNull = true });
            _Orders.Columns.Add("Spread", typeof(string));
            _Orders.Columns.Add("Status", typeof(string));
            _Orders.Columns.Add("StatusDescription", typeof(string));
            _Orders.Columns.Add("StopPrice", typeof(double));
            _Orders.Columns.Add("StopPriceText", typeof(string));
            _Orders.Columns.Add("Symbol", typeof(string));
            _Orders.Columns.Add("TimeActivationRules", typeof(string));
            _Orders.Columns.Add("TimeStamp", typeof(DateTime));
            _Orders.Columns.Add("TrailingStop", typeof(string));
            _Orders.Columns.Add("TriggeredBy", typeof(string));
            _Orders.Columns.Add("Type", typeof(string));
            _Orders.Columns.Add("UnbundledRouteFee", typeof(double));

            string OrdersScript = GetCreateTableSql(_Orders);

        }

        /* https://stackoverflow.com/questions/1348712/creating-a-sql-server-table-from-a-c-sharp-datatable */
        public static string GetCreateTableSql(DataTable table)
        {
            StringBuilder sql = new StringBuilder();
            StringBuilder alterSql = new StringBuilder();

            sql.AppendFormat("CREATE TABLE [{0}] (", table.TableName);

            for (int i = 0; i < table.Columns.Count; i++)
            {
                bool isNumeric = false;
                bool usesColumnDefault = true;

                sql.AppendFormat("\n\t[{0}]", table.Columns[i].ColumnName);

                switch (table.Columns[i].DataType.ToString().ToUpper())
                {
                    case "SYSTEM.INT16":
                        sql.Append(" smallint");
                        isNumeric = true;
                        break;
                    case "SYSTEM.INT32":
                        sql.Append(" int");
                        isNumeric = true;
                        break;
                    case "SYSTEM.INT64":
                        sql.Append(" bigint");
                        isNumeric = true;
                        break;
                    case "SYSTEM.DATETIME":
                        sql.Append(" datetime");
                        usesColumnDefault = false;
                        break;
                    case "SYSTEM.STRING":
                        sql.AppendFormat(" nvarchar({0})", table.Columns[i].MaxLength);
                        break;
                    case "SYSTEM.SINGLE":
                        sql.Append(" single");
                        isNumeric = true;
                        break;
                    case "SYSTEM.DOUBLE":
                        sql.Append(" double");
                        isNumeric = true;
                        break;
                    case "SYSTEM.DECIMAL":
                        sql.AppendFormat(" decimal(18, 6)");
                        isNumeric = true;
                        break;
                    default:
                        sql.AppendFormat(" nvarchar({0})", table.Columns[i].MaxLength);
                        break;
                }

                if (table.Columns[i].AutoIncrement)
                {
                    sql.AppendFormat(" IDENTITY({0},{1})",
                        table.Columns[i].AutoIncrementSeed,
                        table.Columns[i].AutoIncrementStep);
                }
                else
                {
                    // DataColumns will add a blank DefaultValue for any AutoIncrement column. 
                    // We only want to create an ALTER statement for those columns that are not set to AutoIncrement. 
                    if (table.Columns[i].DefaultValue != null)
                    {
                        if (usesColumnDefault)
                        {
                            if (isNumeric)
                            {
                                alterSql.AppendFormat("\nALTER TABLE {0} ADD CONSTRAINT [DF_{0}_{1}]  DEFAULT ({2}) FOR [{1}];",
                                    table.TableName,
                                    table.Columns[i].ColumnName,
                                    table.Columns[i].DefaultValue);
                            }
                            else
                            {
                                alterSql.AppendFormat("\nALTER TABLE {0} ADD CONSTRAINT [DF_{0}_{1}]  DEFAULT ('{2}') FOR [{1}];",
                                    table.TableName,
                                    table.Columns[i].ColumnName,
                                    table.Columns[i].DefaultValue);
                            }
                        }
                        else
                        {
                            // Default values on Date columns, e.g., "DateTime.Now" will not translate to SQL.
                            // This inspects the caption for a simple XML string to see if there is a SQL compliant default value, e.g., "GETDATE()".
                            try
                            {
                                System.Xml.XmlDocument xml = new System.Xml.XmlDocument();

                                xml.LoadXml(table.Columns[i].Caption);

                                alterSql.AppendFormat("\nALTER TABLE {0} ADD CONSTRAINT [DF_{0}_{1}]  DEFAULT ({2}) FOR [{1}];",
                                    table.TableName,
                                    table.Columns[i].ColumnName,
                                    xml.GetElementsByTagName("defaultValue")[0].InnerText);
                            }
                            catch
                            {
                                // Handle
                            }
                        }
                    }
                }

                if (!table.Columns[i].AllowDBNull)
                {
                    sql.Append(" NOT NULL");
                }

                sql.Append(",");
            }

            if (table.PrimaryKey.Length > 0)
            {
                StringBuilder primaryKeySql = new StringBuilder();

                primaryKeySql.AppendFormat("\n\tCONSTRAINT PK_{0} PRIMARY KEY (", table.TableName);

                for (int i = 0; i < table.PrimaryKey.Length; i++)
                {
                    primaryKeySql.AppendFormat("{0},", table.PrimaryKey[i].ColumnName);
                }

                primaryKeySql.Remove(primaryKeySql.Length - 1, 1);
                primaryKeySql.Append(")");

                sql.Append(primaryKeySql);
            }
            else
            {
                sql.Remove(sql.Length - 1, 1);
            }

            sql.AppendFormat("\n);\n{0}", alterSql.ToString());

            return sql.ToString();
        }


    }
}
