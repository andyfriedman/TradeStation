
namespace TradeStation.TradeManager.Service
{
    public class ChartParameters
    {
        public string Symbol { get; set; }
        public double AverageTrueRange { get; set; }
        public double LongRewardRiskRatio { get; set; }
        public double ShortRewardRiskRatio { get; set; }
        public double LongExitLimit { get; set; }
        public double ShortExitLimit { get; set; }
        public double LongStopLimit { get; set; }
        public double ShortStopLimit { get; set; }
        public long LongMaxRiskQuantity { get; set; }
        public long ShortMaxRiskQuantity { get; set; }
    }
}
