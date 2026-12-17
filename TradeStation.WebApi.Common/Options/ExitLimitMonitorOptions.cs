
using System;

namespace TradeStation.WebApi.Common.Options
{
    public class ExitLimitMonitorOptions : ServiceOptionsBase
    {
        public double? StopLimitMoveOffsetPercent { get; set; }
        public TimeSpan? StartTimeEquities { get; set; }
        public TimeSpan? StartTimeFutures { get; set; }
    }
}
