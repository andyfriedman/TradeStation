
namespace TradeStation.WebApi.Common.Threading
{
    public interface ITimedMethodRegistrarItem
    {
        string Name { get; }
        TimedMethodStatistics TimedMethodStatistics { get; }
        string Method { get; }
        string OwnerID { get; set; }
    }
}
