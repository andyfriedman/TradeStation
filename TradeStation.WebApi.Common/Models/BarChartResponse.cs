using Newtonsoft.Json;
using System;

namespace TradeStation.WebApi.Client.Models
{
    public class BarChartResponse : BarResponse
    { 
        [JsonProperty("DownTicks")]
        public int DownTicks { get; set; }

        [JsonProperty("DownVolume")]
        public long DownVolume { get; set; }

        [JsonProperty("High")]
        public double High { get; set; }

        [JsonProperty("Low")]
        public double Low { get; set; }

        [JsonProperty("Open")]
        public double Open { get; set; }

        [JsonProperty("OpenInterest")]
        public int OpenInterest { get; set; }

        [JsonProperty("TotalTicks")]
        public int TotalTicks { get; set; }

        [JsonProperty("UnchangedTicks")]
        public int UnchangedTicks { get; set; }

        [JsonProperty("UnchangedVolume")]
        public int UnchangedVolume { get; set; }

        [JsonProperty("UpTicks")]
        public long UpTicks { get; set; }

        [JsonProperty("UpVolume")]
        public long UpVolume { get; set; }
    }    
}
