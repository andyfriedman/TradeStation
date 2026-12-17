using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;

namespace TradeStation.WebApi.Common.Models
{
    public enum HourType
    { 
        Amc, 
        Bmo, 
        Dmh 
    };

    public class EarningsCalendarCollection
    {
        [JsonProperty("earningsCalendar")]
        public List<EarningsCalendar> EarningsCalendars { get; set; }
    }

    public class EarningsCalendar
    {
        [JsonProperty("date")]
        public DateTime Date { get; set; }

        [JsonProperty("epsActual")]
        public double? EpsActual { get; set; }

        [JsonProperty("epsEstimate")]
        public double? EpsEstimate { get; set; }

        [JsonProperty("hour")]
        [JsonConverter(typeof(StringEnumConverter))]
        public HourType Hour { get; set; }

        [JsonProperty("quarter")]
        public int Quarter { get; set; }

        [JsonProperty("revenueActual")]
        public double? RevenueActual { get; set; }

        [JsonProperty("revenueEstimate")]
        public double? RevenueEstimate { get; set; }

        [JsonProperty("symbol")]
        public string Symbol { get; set; }

        [JsonProperty("year")]
        public int Year { get; set; }
    }
}
