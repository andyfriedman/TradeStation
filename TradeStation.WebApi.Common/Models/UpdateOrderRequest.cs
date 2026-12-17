using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;

namespace TradeStation.WebApi.Client.Models
{
    public class UpdateOrderRequest
    {
        [JsonProperty("LimitPrice")]
        public string LimitPrice { get; set; }

        [JsonProperty("StopPrice")]
        public string StopPrice { get; set; }

        [JsonRequired]
        [JsonProperty("OrderType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OrderType OrderType { get; set; }

        [JsonRequired]
        [JsonProperty("Quantity")]
        public string Quantity { get; set; }

        [JsonRequired]
        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("AdvancedOptions")]
        public AdvancedOptionsEx AdvancedOptions { get; set; }
    }

    public class AdvancedOptionsEx
    {
        [JsonProperty("TrailingStop")]
        public TrailingStop TrailingStop { get; set; }

        [JsonProperty("MarketActivationRules")]
        public MarketActivationRules MarketActivationRules { get; set; }

        [JsonProperty("TimeActivationRules")]
        public TimeActivationRules TimeActivationRules { get; set; }

        [JsonProperty("ShowOnlyQuantity")]
        public long? ShowOnlyQuantity { get; set; }
    }

    public class MarketActivationRules
    {
        [JsonProperty("ClearAll")]
        public bool ClearAll { get; set; }

        [JsonProperty("Rules")]
        public List<MarketActivationRule> Rules { get; set; }
    }

    public class TimeActivationRules
    {
        [JsonProperty("ClearAll")]
        public bool ClearAll { get; set; }

        [JsonProperty("Rules")]
        public List<TimeActivationRule> Rules { get; set; }
    }
}
