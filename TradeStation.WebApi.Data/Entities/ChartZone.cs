using System;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Data.Entities
{
    public class ChartZone
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string Symbol { get; set; }
        public bool Active { get; set; }
        public double BuyZoneProximal { get; set; }
        public double BuyZoneDistal { get; set; }
        public double SellZoneProximal { get; set; }
        public double SellZoneDistal { get; set; }
        public TradeType ConfirmationEntry { get; set; }        
        public TradeType OverrideRewardRisk { get; set; }
        public TradeType OrderSent { get; set; }
        public TradeType ConfirmationEntrySent { get; set; }
        public DateTimeOffset? LastZoneAlert { get; set; }
        public DateTimeOffset? LastFilledDate { get; set; }
        public DateTimeOffset? LastUpdated { get; set; }
    }
}
