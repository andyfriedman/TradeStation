
using System;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Common.Options
{
    public class TradeCoordinatorOptions : ServiceOptionsBase
    {
        public double MaxBuyingPowerDollars { get; set; }
        public double PercentOfMaxBuyingPower { get; set; }
        public double FuturesPositionBudgetDollars { get; set; }            
        public int MaxOpportunityNumber { get; set; }        
        public TimeSpan? StartTimeEquities { get; set; }
        public TimeSpan? StartTimeFutures { get; set; }
        public TradeType AllowedTradeType { get; set; }
        public bool OptionsUseAbsoluteClosestStrikePrice { get; set; }
    }
}
