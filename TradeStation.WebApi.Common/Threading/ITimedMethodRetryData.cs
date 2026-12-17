using System;

namespace TradeStation.WebApi.Common.Threading
{
    public interface ITimedMethodRetryData
    {
        TimeSpan RetryDuration { get; set; }
    }
}
