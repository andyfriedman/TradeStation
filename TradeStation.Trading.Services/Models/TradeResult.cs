namespace TradeStation.Trading.Services.Models
{
    public class TradeResult
    {
        public bool Success { get; set; }
        public double PositionCost { get; set; }
        public double PositionCredit { get; set; }
        public bool ErrorOccurred { get; set; }
    }
}
