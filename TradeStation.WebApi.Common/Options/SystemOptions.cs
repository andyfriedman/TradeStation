using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Common.Options
{
    public enum LogProviderType
    {
        Default,
        AppInsights,
        SqlDb
    }

    public class SystemOptions : ServiceOptionsBase
    {
        public bool SendOrdersEnabled { get; set; }
        public TradeAssetType DefaultAssetType { get; set; }
        public LogProviderType LogProvider { get; set; }
        public bool EnforceLastFilledDate { get; set; }
        public string SendGridApiKey { get; set; }
        public string AlertEmailAddress { get; set; }
    }
}
