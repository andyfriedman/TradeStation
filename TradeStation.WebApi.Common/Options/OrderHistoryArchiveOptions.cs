using System;

namespace TradeStation.WebApi.Common.Options
{
    public class OrderHistoryArchiveOptions : ServiceOptionsBase
    {
        public TimeSpan? StartTime { get; set; }
        public int BusinessDaysInPast { get; set; }
    }
}
