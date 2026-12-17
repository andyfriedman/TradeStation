using System;

namespace TradeStation.WebApi.Data.Entities
{
    public class FuturesValues
    {
        public int Id { get; set; }
        public string SymbolRoot { get; set; }
        public string AltSymbol { get; set; }
        public short Decimals { get; set; }
        public double Margin { get; set; }        
        public double Tick { get; set; }
        public double Multiplier { get; set; }
        public DateTimeOffset? LastUpdated { get; set; }
    }
}
