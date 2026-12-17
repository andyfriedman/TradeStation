using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;

namespace TradeStation.WebApi.Client.Models
{
    public enum SpreadType
    {
        Single,
        Vertical
    }

    public class ConfirmOrderResponse
    {
        [JsonProperty("Account")]
        public string Account { get; set; }

        [JsonProperty("AssetType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AssetType AssetType { get; set; }

        [JsonProperty("Denomination")]
        public string Denomination { get; set; }

        [JsonProperty("DisplayName")]
        public string DisplayName { get; set; }

        [JsonProperty("DisplayType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public DisplayType DisplayType { get; set; }

        [JsonProperty("Duration")]
        [JsonConverter(typeof(StringEnumConverter))]
        public DurationType Duration { get; set; }

        [JsonProperty("MarketActivationRules")]
        public List<MarketActivationRule> MarketActivationRules { get; set; }

        [JsonProperty("OrderConfirmId")]
        public string OrderConfirmId { get; set; }

        [JsonProperty("RelationIdentifier")]
        public string RelationIdentifier { get; set; }

        [JsonProperty("Route")]
        [JsonConverter(typeof(StringEnumConverter))]
        public RouteType Route { get; set; }

        [JsonProperty("ShowOnlyQuantity")]
        public long? ShowOnlyQuantity { get; set; }

        [JsonProperty("SummaryMessage")]
        public string SummaryMessage { get; set; }

        [JsonProperty("TimeActivationRules")]
        public List<TimeActivationRule> TimeActivationRules { get; set; }

        [JsonProperty("TrailingStop")]
        public TrailingStop TrailingStop { get; set; }

        [JsonProperty("BaseSymbol")]
        public string BaseSymbol { get; set; }

        [JsonProperty("DebitCreditEstimatedCost")]
        public double DebitCreditEstimatedCost { get; set; }

        [JsonProperty("DebitCreditEstimatedCostDisplay")]
        public string DebitCreditEstimatedCostDisplay { get; set; }

        [JsonProperty("EstimatedCommission")]
        public double EstimatedCommission { get; set; }

        [JsonProperty("EstimatedCommissionDisplay")]
        public string EstimatedCommissionDisplay { get; set; }

        [JsonProperty("EstimatedCost")]
        public double EstimatedCost { get; set; }

        [JsonProperty("EstimatedCostDisplay")]
        public string EstimatedCostDisplay { get; set; }

        [JsonProperty("EstimatedPrice")]
        public double EstimatedPrice { get; set; }

        [JsonProperty("EstimatedPriceDisplay")]
        public string EstimatedPriceDisplay { get; set; }

        [JsonProperty("AccountCurrency")]
        public string AccountCurrency { get; set; }

        [JsonProperty("ProductCurrency")]
        public string ProductCurrency { get; set; }

        [JsonProperty("InitialMarginDisplay")]
        public string InitialMarginDisplay { get; set; }

        [JsonProperty("Legs")]
        public List<OptionLeg> Legs { get; set; }

        [JsonProperty("LimitPrice")]
        public double? LimitPrice { get; set; }

        [JsonProperty("StopPrice")]
        public double? StopPrice { get; set; }

        [JsonProperty("OrderType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OrderType? OrderType { get; set; }

        [JsonProperty("Quantity")]
        public long? Quantity { get; set; }

        [JsonProperty("Spread")]
        [JsonConverter(typeof(StringEnumConverter))]
        public SpreadType? Spread { get; set; }

        [JsonProperty("SpreadSide")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PositionType? SpreadSide { get; set; }        
    }

    public class OptionLeg
    {
        [JsonProperty("ExpirationDate")]
        public DateTime ExpirationDate { get; set; }

        [JsonProperty("OptionType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OptionType OptionType { get; set; }

        [JsonProperty("Quantity")]
        public long Quantity { get; set; }

        [JsonProperty("StrikePrice")]
        public double StrikePrice { get; set; }

        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("TradeAction")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TradeActionType TradeAction { get; set; }
    }
}
