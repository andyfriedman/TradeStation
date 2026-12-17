using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;

namespace TradeStation.WebApi.Client.Models
{
    public enum AssetType
    {
        EQ,
        FU,
        OP
    }

    public enum DurationType
    {
        DAY,
        DYP,
        GTC,
        GCP,
        GTD,
        GDP,
        OPG,
        CLO,
        IOC,
        FOK,
        [JsonProperty("1 MIN")]
        ONE_MIN,
        [JsonProperty("3 MIN")]
        THREE_MIN,
        [JsonProperty("5 MIN")]
        FIVE_MIN
    }

    public enum OrderType
    {
        Limit,
        Market,
        StopLimit,
        StopMarket
    }

    public enum RouteType
    {
        Intelligent, 
        AMEX, 
        ARCA, 
        AUTO, 
        BATS, 
        BEAR, 
        BOX, 
        BYX, 
        CFE, 
        CME, 
        CNX, 
        CSFB, 
        CSRS, 
        CSRX, 
        CTDL, 
        EDGA, 
        EDGX, 
        EURX, 
        IBFX, 
        ICE, 
        ICEB, 
        ICEE, 
        IEXG, 
        KCG, 
        NQBX, 
        NSDQ, 
        NYSE, 
        SIG, 
        SOHO, 
        WEX, 
        WEX2
    }

    public enum TradeActionType
    {
        BUY,
        SELL,
        BUYTOCOVER,
        SELLSHORT,
        BUYTOOPEN,
        BUYTOCLOSE,
        SELLTOOPEN,
        SELLTOCLOSE
    }

    public enum RuleType
    {
        PRICE
    }

    public enum PredicateType
    {
        Lt,
        Lte,
        Gt,
        Gte
    }

    public enum TriggerKeyType
    { 
        STT,
        STTN,
        SBA,
        SAB,
        DTT,
        DTTN,
        DBA,
        DAB,
        TTT,
        TTTN,
        TBA,
        TAB
    }

    public enum LogicOperatorType
    {
        And,
        Or
    }

    public enum OSOType
    {
        NORMAL,
        BRK,
        OCO
    }

    public class OrderRequest
    {
        [JsonRequired]
        [JsonProperty("AccountKey")]
        public string AccountKey { get; set; }

        [JsonProperty("AdvancedOptions")]
        public AdvancedOptions AdvancedOptions { get; set; }

        [JsonRequired]
        [JsonProperty("AssetType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AssetType AssetType { get; set; }

        [JsonRequired]
        [JsonProperty("Duration")]
        [JsonConverter(typeof(StringEnumConverter))]
        public DurationType Duration { get; set; }

        [JsonProperty("GTDDate")]
        public string GtdDate { get; set; } // format "MM/DD/YYY"

        [JsonProperty("LimitPrice")]
        public string LimitPrice { get; set; }

        [JsonProperty("StopPrice")]
        public string StopPrice { get; set; }

        [JsonProperty("OrderConfirmId")]
        public string OrderConfirmId { get; set; }

        [JsonRequired]
        [JsonProperty("OrderType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OrderType OrderType { get; set; }

        [JsonRequired]
        [JsonProperty("Quantity")]
        public string Quantity { get; set; }

        [JsonProperty("Route")]
        [JsonConverter(typeof(StringEnumConverter))]
        public RouteType Route { get; set; }

        [JsonRequired]
        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("TradeAction")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TradeActionType TradeAction { get; set; }

        [JsonProperty("OSOs")]
        public List<OSO> OSOs { get; set; }

        [JsonProperty("Legs")]
        public List<Leg> Legs { get; set; }
    }

    public class AdvancedOptions
    {
        [JsonProperty("TrailingStop")]
        public TrailingStop TrailingStop { get; set; }

        [JsonProperty("MarketActivationRules")]
        public List<MarketActivationRule> MarketActivationRules { get; set; }

        [JsonProperty("TimeActivationRules")]
        public List<TimeActivationRule> TimeActivationRules { get; set; }

        [JsonProperty("ShowOnlyQuantity")]
        public long? ShowOnlyQuantity { get; set; }
    }

    public class MarketActivationRule
    {
        [JsonProperty("RuleType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public RuleType RuleType { get; set; }

        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("Predicate")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PredicateType Predicate { get; set; }

        [JsonProperty("TriggerKey")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TriggerKeyType TriggerKey { get; set; }

        [JsonProperty("Price")]
        public string Price { get; set; }

        [JsonProperty("LogicOperator")]
        [JsonConverter(typeof(StringEnumConverter))]
        public LogicOperatorType? LogicOperator { get; set; }
    }

    public class TimeActivationRule
    {
        [JsonProperty("TimeUtc")]
        public string TimeUtc { get; set; } // format: "hh:mm:ss"
    }

    public class TrailingStop // OrderType must be StopMarket
    {
        [JsonProperty("Amount")]
        public double? Amount { get; set; }

        [JsonProperty("Percent")]
        public double? Percent { get; set; }
    }

    public class Leg
    {
        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("Quantity")]
        public string Quantity { get; set; }

        [JsonProperty("TradeAction")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TradeActionType TradeAction { get; set; }
    }

    public class OSO
    {
        [JsonRequired]
        [JsonProperty("Type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OSOType Type { get; set; }

        [JsonProperty("Orders")]
        public List<OrderRequest> Orders { get; set; }
    }
}
