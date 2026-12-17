using System;
using System.Collections.Generic;
using System.Text;

namespace TradeStation.WebApi.Common.Threading
{
    public enum TimedMethodState
    {
        Starting,
        Stopping,
        Stopped,
        Working,
        Sleeping,
    }
}
