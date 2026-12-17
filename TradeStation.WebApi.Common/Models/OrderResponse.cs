using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace TradeStation.WebApi.Client.Models
{
    public enum OrderSuccessStatusType
    {
        Ok,
        Failed
    }

    public class OrderResponse
    {
        [JsonProperty("OrderStatus")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OrderSuccessStatusType OrderStatus { get; set; }

        [JsonProperty("OrderID")]
        public string OrderId { get; set; }

        [JsonProperty("Message")]
        public string Message { get; set; }
    }
}
