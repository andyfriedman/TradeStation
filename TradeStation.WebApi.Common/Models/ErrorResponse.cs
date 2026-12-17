using Newtonsoft.Json;
using System;

namespace TradeStation.WebApi.Client.Models
{
    public class ErrorResponse
    {
        [JsonProperty("TraceId")]
        public Guid? TraceId { get; set; }

        [JsonProperty("StatusCode")]
        public int StatusCode { get; set; }

        [JsonProperty("Message")]
        public string Message { get; set; }
    }
}
