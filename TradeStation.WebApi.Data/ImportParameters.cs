using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Data
{
    public class ImportParameters
    {
        public string Symbol { get; set; }
        public int Interval { get; set; }
        public TimeUnit TimeUnit { get; set; }
        public int DaysBack { get; set; }
    }
}
