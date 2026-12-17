
using System;

namespace TradeStation.WebApi.Common.Options
{
    public class TradeStationApiClientOptions
    {
        public string AccountId { get; set; }
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
        public string TradeStationApiBaseUrl { get; set; }
        public string AuthRedirectUrl { get; set; }
        public bool IsSimAccount
        {
            get
            {
                if (string.IsNullOrEmpty(TradeStationApiBaseUrl))
                {
                    throw new ArgumentNullException(nameof(TradeStationApiBaseUrl));   
                }
                return new Uri(TradeStationApiBaseUrl).Host.ToLower().StartsWith("sim-");
            }
        }
    }
}
