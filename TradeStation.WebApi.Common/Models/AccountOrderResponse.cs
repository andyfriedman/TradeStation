using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace TradeStation.WebApi.Client.Models
{
    public enum OrderStatusType
    {
        OPN, // Open Orders - New order request pending, cancel request pending.
        ACK, // ^
        UCN, // ^
        FLL, // Filled Orders - Partially-filled and remaining canceled.
        FLP, // ^
        FPR, // Partially Filled Orders
        OUT, // Canceled Orders
        REJ, // Rejected Orders -- It is an internal server(s) unsolicited cancel, not final status.
        TSC, // ^
        EXP, // Expired Orders
        BRO, // Broken Orders - not necessarily the order’s final status since later it may be reinstated to open.
        CAN, // Exchange Canceled Orders
        LAT, // Too Late Orders - Not the order’s final status.
        DON, // Queued Orders
        STP  // Undocumented
    }

    public enum OrderTypeEx
    {
        Limit,
        Market,
        [EnumMember(Value = "Stop Limit")]
        StopLimit,
        [EnumMember(Value = "Stop Market")]
        StopMarket
    }

    public enum TradeActionTypeEx
    {
        Sell,
        Buy,
        [EnumMember(Value = "Sell Short")]
        SellShort,
        [EnumMember(Value = "Buy to Cover")]
        BuyToCover,
        [EnumMember(Value = "Sell to Open")]
        SellToOpen,
        [EnumMember(Value = "Sell to Close")]
        SellToClose,
        [EnumMember(Value = "Buy to Open")]
        BuyToOpen,
        [EnumMember(Value = "Buy to Close")]
        BuyToClose
    }

    public enum OpenCloseType
    {
        [EnumMember(Value = "O")]
        Open,
        [EnumMember(Value = "C")]
        Close
    }

    public enum PutCallType
    {
        [EnumMember(Value = "P")]
        Put,
        [EnumMember(Value = "C")]
        Call
    }

    public enum SideType
    {
        [EnumMember(Value = "S")]
        Sell,
        [EnumMember(Value = "B")]
        Buy,
        [EnumMember(Value = "T")]
        SellShort,
        [EnumMember(Value = "C")]
        BuyToCover
    }

    public class AccountOrderResponse
    {
        [JsonProperty("AccountID")]
        public string AccountId { get; set; }

        [JsonProperty("AdvancedOptions")]
        public string AdvancedOptions { get; set; }

        [JsonProperty("Alias")]
        public string Alias { get; set; }

        [JsonProperty("AssetType")]
        public AssetType AssetType { get; set; }

        [JsonProperty("CommissionFee")]
        public double CommissionFee { get; set; }

        [JsonProperty("ContractExpireDate")]
        public DateTime ContractExpireDate { get; set; }

        [JsonProperty("ConversionRate")]
        public double ConversionRate { get; set; }

        [JsonProperty("CostBasisCalculation", NullValueHandling = NullValueHandling.Ignore)]
        public string CostBasisCalculation { get; set; }

        [JsonProperty("Country")]
        public string Country { get; set; }

        [JsonProperty("Denomination")]
        public string Denomination { get; set; }

        [JsonProperty("DisplayName")]
        public string DisplayName { get; set; }

        [JsonProperty("DisplayType")]
        public int DisplayType { get; set; }

        [JsonProperty("Duration")]
        public string Duration { get; set; }

        [JsonProperty("ExecuteQuantity")]
        public long ExecuteQuantity { get; set; }

        [JsonProperty("FilledCanceled")]
        public DateTime? FilledCanceled { get; set; }

        [JsonProperty("FilledPrice")]
        public double FilledPrice { get; set; }

        [JsonProperty("FilledPriceText")]
        public string FilledPriceText { get; set; }

        [JsonProperty("GroupName")]
        public string GroupName { get; set; }

        [JsonProperty("Legs")]
        public IEnumerable<LegEx> Legs { get; set; }

        [JsonProperty("LimitPrice")]
        public double LimitPrice { get; set; }

        [JsonProperty("LimitPriceText")]
        public string LimitPriceText { get; set; }

        [JsonProperty("MarketActivationRules", NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<MarketActivationRule> MarketActivationRules { get; set; }

        [JsonProperty("MinMove")]
        public double MinMove { get; set; }

        [JsonProperty("OrderID")]
        public long OrderId { get; set; }

        [JsonProperty("Originator")]
        public long Originator { get; set; }

        [JsonProperty("Quantity")]
        public long Quantity { get; set; }

        [JsonProperty("QuantityLeft")]
        public long QuantityLeft { get; set; }

        [JsonProperty("RejectReason")]
        public string RejectReason { get; set; }

        [JsonProperty("Routing")]
        [JsonConverter(typeof(StringEnumConverter))]
        public RouteType? Routing { get; set; }

        [JsonProperty("Spread")]
        public string Spread { get; set; }

        [JsonProperty("Status")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OrderStatusType Status { get; set; }

        [JsonProperty("StatusDescription")]
        public string StatusDescription { get; set; }

        [JsonProperty("StopPrice")]
        public double StopPrice { get; set; }

        [JsonProperty("StopPriceText")]
        public string StopPriceText { get; set; }

        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("TimeActivationRules", NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<TimeActivationRule> TimeActivationRules { get; set; }

        [JsonProperty("TimeStamp")]
        public DateTime TimeStamp { get; set; }

        [JsonProperty("TrailingStop", NullValueHandling = NullValueHandling.Ignore)]
        public TrailingStop TrailingStop { get; set; }

        [JsonProperty("TriggeredBy")]
        public string TriggeredBy { get; set; }

        [JsonProperty("Type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TradeActionTypeEx Type { get; set; }

        [JsonProperty("UnbundledRouteFee")]
        public double UnbundledRouteFee { get; set; }
    }

    public class LegEx
    {
        [JsonProperty("Ask")]
        public double Ask { get; set; }

        [JsonProperty("BaseSymbol")]
        public string BaseSymbol { get; set; }

        [JsonProperty("Bid")]
        public double Bid { get; set; }

        [JsonProperty("ExecPrice")]
        public double ExecPrice { get; set; }

        [JsonProperty("ExecQuantity")]
        public long ExecQuantity { get; set; }

        [JsonProperty("ExpireDate")]
        public DateTime? ExpireDate { get; set; }

        [JsonProperty("Leaves")]
        public long Leaves { get; set; }

        [JsonProperty("LegNumber")]
        public int LegNumber { get; set; }

        [JsonProperty("LimitPrice")]
        public double LimitPrice { get; set; }

        [JsonProperty("LimitPriceDisplay")]
        public string LimitPriceDisplay { get; set; }

        [JsonProperty("Month")]
        public int Month { get; set; }

        [JsonProperty("OpenOrClose")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OpenCloseType? OpenOrClose { get; set; }

        [JsonProperty("OrderID")]
        public long OrderId { get; set; }

        [JsonProperty("OrderType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OrderTypeEx OrderType { get; set; }

        [JsonProperty("PointValue")]
        public long PointValue { get; set; }

        [JsonProperty("PriceUsedForBuyingPower")]
        public double PriceUsedForBuyingPower { get; set; }

        [JsonProperty("PutOrCall")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PutCallType? PutOrCall { get; set; }

        [JsonProperty("Quantity")]
        public long Quantity { get; set; }

        [JsonProperty("Side")]
        [JsonConverter(typeof(StringEnumConverter))]
        public SideType Side { get; set; }

        [JsonProperty("StopPrice")]
        public double StopPrice { get; set; }

        [JsonProperty("StopPriceDisplay")]
        public string StopPriceDisplay { get; set; }

        [JsonProperty("StrikePrice")]
        public double StrikePrice { get; set; }

        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("TimeExecuted")]
        public DateTime TimeExecuted { get; set; }

        [JsonProperty("Type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TradeActionTypeEx Type { get; set; }

        [JsonProperty("Year")]
        public int Year { get; set; }
    }
}
