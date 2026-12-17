using System;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Data.Entities
{
    public class TradeDetailItem
    {        
        public int Id { get; set; }
        public string Symbol { get; set; }
        public double Price { get; set; }
        public double StopLimit { get; set; }
        public double TargetLimit { get; set; }
        public DateTimeOffset? LastUpdated { get; set; }        
    }
}
