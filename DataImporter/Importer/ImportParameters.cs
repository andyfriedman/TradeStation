using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Enums;

namespace DataImporter.Importer
{
    public class ImportParameters
    {
        public string Symbol { get; set; }
        public int Interval { get; set; }
        public TimeUnit TimeUnit { get; set; }
        public int DaysBack { get; set; }
    }
}
