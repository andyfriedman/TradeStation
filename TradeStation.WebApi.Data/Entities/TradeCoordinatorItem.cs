using System;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Data.Entities
{
    public class TradeCoordinatorItem
    {
        public int Id { get; set; }
        public string Symbol { get; set; }
        public double EntryUpper { get; set; }
        public double EntryLower { get; set; }
        public TradeOrderType OrderType { get; set; }
        public TradeAssetType AssetType { get; set; }
        public bool Active { get; set; }
        public bool OrderExecuted { get; set; }
        public DateTimeOffset? LastFilledDate { get; set; }
        public int? Opportunity { get; set; }
        public string UserId { get; set; }
        public int FailedAttempts { get; set; }
        public string LastErrorMessage { get; set; }
        public int TimedExitDays { get; set; }
        public int MaxPositionDepth { get; set; }
        public DateTimeOffset? LastUpdated { get; set; }
    }
}
