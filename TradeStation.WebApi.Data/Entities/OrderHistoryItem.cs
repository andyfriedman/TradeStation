using System;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Data.Entities
{
    public class OrderHistoryItem
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public TradeAssetType AssetType { get; set; }
        public long OriginatorId { get; set; }
        public long OrderId { get; set; }        
        public DateTimeOffset? FilledDate { get; set; }        
        public AccountOrderResponse Order { get; set; }
        public DateTimeOffset? LastUpdated { get; set; }
    }
}
