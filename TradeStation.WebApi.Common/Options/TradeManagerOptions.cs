
namespace TradeStation.WebApi.Common.Options
{
    public class TradeManagerOptions
    {
        public double MinRewardRiskRatio { get; set; }
        public double RiskToleranceDollars { get; set; }
        public double MaxBuyingPowerDollars { get; set; }
        public double PercentOfMaxBuyingPower { get; set; }
        public double StopMarketPercentATR { get; set; }
        public double? TrailingStopPercentATR { get; set; }
        public int? GTDExpirationDays { get; set; }
        public int EarningsLookAheadDays { get; set; }
        public int? ShowOnlyQuantity { get; set; }
        public string AlertsToAddress { get; set; }
        public string AlertsFromAddress { get; set; }
        public string SendGridApiKey { get; set; }
        public bool SendOrderAlerts { get; set; }
        public bool SendZoneAlerts { get; set; }
        public double? MinimumLongProfitDollars { get; set; }
        public double? MinimumShortProfitDollars { get; set; }
        public bool ClosePositionAtMinimumProfit { get; set; }
        public bool TradeOrdersEnabled { get; set; }
    }
}
