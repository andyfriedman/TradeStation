using System;

namespace TradeStation.WebApi.Common.Threading
{
    public interface ITimedMethod : IDisposable
    {
        string Name { get; set; }
        string Method { get; set; }
        string OwnerID { get; set; }
        void Start();
        void Stop();
        void Pulse();
        bool IsShuttingDown { get; }

        event EventHandler Starting;
        event EventHandler Stopping;
        event EventHandler Stopped;
        event EventHandler<WorkBeginEventArgs> WorkBegin;
        event EventHandler WorkComplete;
        event EventHandler WorkLoopIterationComplete;
        event EventHandler<ExceptionEventArgs> Aborted;
        event EventHandler<ExceptionEventArgs> ExceptionRaised;

        TimeSpan WorkerThreadWaitTime { get; set; }
        TimeSpan ShutdownWaitTime { get; set; }
        TimeSpan ExceptionThrownWaitTime { get; set; }

        TimeSpan WorkerThreadWaitTimeMin { get; set; }
        TimeSpan ShutdownWaitTimeMin { get; set; }
        TimeSpan ExceptionThrownWaitTimeMin { get; set; }

        TimeSpan WorkerThreadWaitTimeMax { get; set; }
        TimeSpan ShutdownWaitTimeMax { get; set; }
        TimeSpan ExceptionThrownWaitTimeMax { get; set; }
    }
}
