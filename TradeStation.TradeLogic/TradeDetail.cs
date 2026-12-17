namespace TradeStation.TradeLogic
{
    public class TradeDetail
    {
        public int Id { get => 0; }
        public string Symbol { get; set; }
        public double Price { get; set; }
        public double StopLimit { get; set; }
        public double TargetLimit { get; set; }

        public TradeDetail(string symbol, double price, double stopLimit, double targetLimit)
        {
            Symbol = symbol;
            Price = price;
            StopLimit = stopLimit;
            TargetLimit = targetLimit;
        }
    }
}
