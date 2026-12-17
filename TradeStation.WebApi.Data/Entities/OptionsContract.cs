using System;
using TradeStation.WebApi.Client.Models;

namespace TradeStation.WebApi.Data.Entities
{
    public class OptionsContract
    {
        public int Id { get; set; }
        public string SymbolRoot { get; set; }
        public OptionType OptionType { get; set; }
        public string ContractSymbol { get; set; }
        public bool Enabled { get; set; }
        public double Delta { get; set; }
        public double Theta { get; set; }
        public double Volatility { get; set; }
        public DateTimeOffset? LastUpdated { get; set; }
    }
}
