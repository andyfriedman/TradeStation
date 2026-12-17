using System;
using System.Collections.Generic;

namespace TradeStation.WebApi.Common.Threading
{
    public interface ITimedMethodMonitorTarget
    {
        TimeSpan MaximumAllowedWorkDuration { get; set; }
        IEnumerable<TimedMethodWorkItem> EnumerateTimedMethodWorkItems();
        void ProcessWorkTimeout(DateTime workStartDateTimeUtc, TimeSpan workDuration, IEnumerable<TimedMethodWorkItem> timedMethodWorkItems);
    }
}
