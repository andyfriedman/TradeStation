
using TradeStation.WebApi.Client.Models;

namespace TradeStation.TradeManager.Service
{
    public class TradeCommand
    {
        public OrderType OrderType { get; set; }
        public TradeActionType TradeAction { get; set; }
    }
}
