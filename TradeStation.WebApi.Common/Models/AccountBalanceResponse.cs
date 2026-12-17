using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;

namespace TradeStation.WebApi.Client.Models
{
    public enum OptionApprovalLevelType
    {
        Level0, // No options trading allowed
        Level1, // Writing of Covered Calls, Buying Protective Puts
        Level2, // Level 1 + Buying Calls, Buying Puts, Writing Covered Puts
        Level3, // Level 2 + Stock Option Spreads, Index Option Spreads, Butterfly Spreads, Condor Spreads, Iron Butterfly Spreads, Iron Condor Spreads
        Level4, // Level 3 + Writing of Naked Puts (Stock Options)
        Level5  // Level 4 + Writing of Naked Puts (Index Options), Writing of Naked Calls (Stock Options), Writing of Naked Calls (Index Options)
    }

    public class AccountBalanceResponse
    {
        [JsonProperty("Alias")]
        public string Alias { get; set; }

        [JsonProperty("BODEquity")]
        public double BODEquity { get; set; }
        
        [JsonProperty("BODNetCash")]
        public double BODNetCash { get; set; }
        
        [JsonProperty("ClosedPositions")]
        public List<ClosedPosition> ClosedPositions { get; set; }

        [JsonProperty("DayTradeExcess")]
        public double DayTradeExcess { get; set; }
        
        [JsonProperty("DisplayName")]
        public string DisplayName { get; set; }
        
        [JsonProperty("Key")]
        public long Key { get; set; }
        
        [JsonProperty("MarketValue")]
        public double MarketValue { get; set; }
        
        [JsonProperty("Name")]
        public string Name { get; set; }
        
        [JsonProperty("RealTimeAccountBalance")]
        public double RealTimeAccountBalance { get; set; }
        
        [JsonProperty("RealTimeBuyingPower")]
        public double RealTimeBuyingPower { get; set; }
        
        [JsonProperty("RealTimeEquity")]
        public double RealTimeEquity { get; set; }
        
        [JsonProperty("RealTimeRealizedProfitLoss")]
        public double RealTimeRealizedProfitLoss { get; set; }
        
        [JsonProperty("RealTimeUnrealizedGains")]
        public double RealTimeUnrealizedGains { get; set; }
        
        [JsonProperty("RealTimeUnrealizedProfitLoss")]
        public double RealTimeUnrealizedProfitLoss { get; set; }
        
        [JsonProperty("Status")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AccountStatusType Status { get; set; }
        
        [JsonProperty("StatusDescription")]
        public string StatusDescription { get; set; }
        
        [JsonProperty("Type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AccountType Type { get; set; }
        
        [JsonProperty("TypeDescription")]
        public string TypeDescription { get; set; }
        
        [JsonProperty("UnclearedDeposit")]
        public double UnclearedDeposit { get; set; }
        
        [JsonProperty("BODMarginRequirement", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODMarginRequirement { get; set; }
        
        [JsonProperty("Currency", NullValueHandling = NullValueHandling.Ignore)]
        public string Currency { get; set; }
        
        [JsonProperty("CurrencyDetails", NullValueHandling = NullValueHandling.Ignore)]
        public List<CurrencyDetail> CurrencyDetails { get; set; }

        [JsonProperty("RealTimeMarginRequirement", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeMarginRequirement { get; set; }
        
        [JsonProperty("BODOpenTradeEquity", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODOpenTradeEquity { get; set; }
        
        [JsonProperty("Commission", NullValueHandling = NullValueHandling.Ignore)]
        public double? Commission { get; set; }

        [JsonProperty("DayTradeOpenOrderMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? DayTradeOpenOrderMargin { get; set; }

        [JsonProperty("OpenOrderMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? OpenOrderMargin { get; set; }

        [JsonProperty("RealTimeDayTradeMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeDayTradeMargin { get; set; }

        [JsonProperty("RealTimeInitialMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeInitialMargin { get; set; }

        [JsonProperty("RealTimeMaintenanceMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeMaintenanceMargin { get; set; }

        [JsonProperty("RealTimeTradeEquity", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeTradeEquity { get; set; }

        [JsonProperty("SecurityOnDeposit", NullValueHandling = NullValueHandling.Ignore)]
        public double? SecurityOnDeposit { get; set; }

        [JsonProperty("TodayRealTimeTradeEquity", NullValueHandling = NullValueHandling.Ignore)]
        public double? TodayRealTimeTradeEquity { get; set; }

        [JsonProperty("BODAccountBalance", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODAccountBalance { get; set; }

        [JsonProperty("BODDayTradingMarginableEquitiesBuyingPower", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODDayTradingMarginableEquitiesBuyingPower { get; set; }

        [JsonProperty("BODOptionBuyingPower", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODOptionBuyingPower { get; set; }

        [JsonProperty("BODOptionValue", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODOptionValue { get; set; }

        [JsonProperty("BODOvernightBuyingPower", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODOvernightBuyingPower { get; set; }

        [JsonProperty("CanDayTrade", NullValueHandling = NullValueHandling.Ignore)]
        public bool? CanDayTrade { get; set; }

        [JsonProperty("DayTrades", NullValueHandling = NullValueHandling.Ignore)]
        public double? DayTrades { get; set; }

        [JsonProperty("DayTradingQualified", NullValueHandling = NullValueHandling.Ignore)]
        public bool? DayTradingQualified { get; set; }

        [JsonProperty("OptionApprovalLevel", NullValueHandling = NullValueHandling.Ignore)]
        public OptionApprovalLevelType? OptionApprovalLevel { get; set; }

        [JsonProperty("PatternDayTrader", NullValueHandling = NullValueHandling.Ignore)]
        public bool? PatternDayTrader { get; set; }

        [JsonProperty("RealTimeCostOfPositions", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeCostOfPositions { get; set; }

        [JsonProperty("RealTimeDayTradingMarginableEquitiesBuyingPower", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeDayTradingMarginableEquitiesBuyingPower { get; set; }

        [JsonProperty("RealTimeMaintenanceRate", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeMaintenanceRate { get; set; }

        [JsonProperty("RealTimeOptionBuyingPower, NullValueHandling = NullValueHandling.Ignore")]
        public double? RealTimeOptionBuyingPower { get; set; }

        [JsonProperty("RealTimeOptionValue", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeOptionValue { get; set; }

        [JsonProperty("RealTimeOvernightBuyingPower", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeOvernightBuyingPower { get; set; }

        [JsonProperty("RealTimeRequiredMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeRequiredMargin { get; set; }

        [JsonProperty("UnsettledFund", NullValueHandling = NullValueHandling.Ignore)]
        public double? UnsettledFund { get; set; }
    }

    public class ClosedPosition
    {
        
        [JsonProperty("Currency")]
        public string Currency { get; set; }
        
        [JsonProperty("Profit")]
        public double Profit { get; set; }
        
        [JsonProperty("Symbol")]
        public string Symbol { get; set; }
    }

    public class CurrencyDetail
    {
        [JsonProperty("BODAccountCashBalance")]
        public double BODAccountCashBalance { get; set; }

        [JsonProperty("BODCashBalance")]
        public double BODCashBalance { get; set; }

        [JsonProperty("Commission")]
        public double Commission { get; set; }

        [JsonProperty("Currency")]
        public string Currency { get; set; }

        [JsonProperty("RealTimeAccountCashBalance")]
        public double RealTimeAccountCashBalance { get; set; }

        [JsonProperty("RealTimeAccountMarginRequirement")]
        public double RealTimeAccountMarginRequirement { get; set; }

        [JsonProperty("RealTimeAccountRealizedProfitLoss")]
        public double RealTimeAccountRealizedProfitLoss { get; set; }

        [JsonProperty("RealTimeAccountUnrealizedProfitLoss")]
        public double RealTimeAccountUnrealizedProfitLoss { get; set; }

        [JsonProperty("RealTimeCashBalance")]
        public double RealTimeCashBalance { get; set; }

        [JsonProperty("RealTimeRealizedProfitLoss")]
        public double RealTimeRealizedProfitLoss { get; set; }

        [JsonProperty("RealTimeUnrealizedProfitLoss")]
        public double RealTimeUnrealizedProfitLoss { get; set; }

        [JsonProperty("ToAccountConversionRate")]
        public double ToAccountConversionRate { get; set; }

        [JsonProperty("BODAccountMarginRequirement", NullValueHandling = NullValueHandling.Ignore)]
        public double? BodAccountMarginRequirement { get; set; }

        [JsonProperty("BODMarginRequirement", NullValueHandling = NullValueHandling.Ignore)]
        public double? BodMarginRequirement { get; set; }

        [JsonProperty("AccountOpenOrderInitMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? AccountOpenOrderInitMargin { get; set; }

        [JsonProperty("BODAccountOpenTradeEquity", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODAccountOpenTradeEquity { get; set; }

        [JsonProperty("BODAccountSecurities", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODAccountSecurities { get; set; }

        [JsonProperty("BODOpenTradeEquity", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODOpenTradeEquity { get; set; }

        [JsonProperty("BODSecurities", NullValueHandling = NullValueHandling.Ignore)]
        public double? BODSecurities { get; set; }

        [JsonProperty("OpenOrderInitMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? OpenOrderInitMargin { get; set; }

        [JsonProperty("RealTimeAccountInitMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeAccountInitMargin { get; set; }

        [JsonProperty("RealTimeAccountMaintenanceMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeAccountMaintenanceMargin { get; set; }

        [JsonProperty("RealTimeInitMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeInitMargin { get; set; }

        [JsonProperty("RealTimeMaintenanceMargin", NullValueHandling = NullValueHandling.Ignore)]
        public double? RealTimeMaintenanceMargin { get; set; }

        [JsonProperty("TodayRealTimeUnrealizedProfitLoss", NullValueHandling = NullValueHandling.Ignore)]
        public double? TodayRealTimeUnrealizedProfitLoss { get; set; }
    }
}
