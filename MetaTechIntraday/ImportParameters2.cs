namespace MetaTechIntraday
{
    public class ImportParameters2
    {
        public string Symbol { get; set; }
        public int Interval { get; set; }
        public TradeStation.WebApi.Common.Enums.TimeUnit TimeUnit { get; set; }
        public int DaysBack { get; set; }
    }
}
