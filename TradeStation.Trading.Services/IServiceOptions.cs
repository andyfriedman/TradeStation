using TradeStation.WebApi.Common.Options;

namespace TradeStation.Trading.Services
{
    public interface IServiceOptions<TOpt> where TOpt : ServiceOptionsBase
    {
        TOpt Options { get; }
    }
}
