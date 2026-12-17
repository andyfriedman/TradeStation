using System;

namespace TradeStation.WebApi.Common.Threading
{
    public class WorkBeginEventArgs : EventArgs
    {
        public TimedMethodReason Reason { get; private set; }

        public WorkBeginEventArgs(TimedMethodReason reason)
        {
            this.Reason = reason;
        }
    }
}
