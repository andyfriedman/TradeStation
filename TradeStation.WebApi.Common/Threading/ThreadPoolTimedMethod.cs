using System;
using System.Threading;

namespace TradeStation.WebApi.Common.Threading
{
    public class ThreadPoolTimedMethod : ITimedMethod, ITimedMethodRegistrarItem, IDisposable
    {
        private bool disposed;
        private static readonly TimeSpan minimumWaitTime = new TimeSpan(0, 0, 0, 0, 10);
        private volatile TimedMethodState _State = TimedMethodState.Stopped;
        private volatile bool _ShutdownRequested = false;
        private readonly object _StateLock = new object();
        private readonly object _PropertyLock = new object();
        private readonly object _TimerLock = new object();
        public event EventHandler Starting;
        public event EventHandler Stopping;
        public event EventHandler Stopped;
        public event EventHandler<WorkBeginEventArgs> WorkBegin;
        public event EventHandler WorkComplete;
        public event EventHandler WorkLoopIterationComplete;
        public event EventHandler<ExceptionEventArgs> Aborted;
        public event EventHandler<ExceptionEventArgs> ExceptionRaised;

        private Timer _Timer;
        private TimeSpan _WorkerThreadWaitTime;
        private TimeSpan _ExceptionThrownWaitTime;
        private DateTime _StartWaitTimeUtc = DateTime.MinValue;

        private TimeSpan _WorkerThreadWaitTimeMin = TimeSpan.Zero;
        private TimeSpan _ExceptionThrownWaitTimeMin = TimeSpan.Zero;

        private TimeSpan _WorkerThreadWaitTimeMax = TimeSpan.MaxValue;
        private TimeSpan _ExceptionThrownWaitTimeMax = TimeSpan.MaxValue;

        //private ManualResetEvent _TimerShutdownEvent = new ManualResetEvent(true);

        private readonly object _TimedMethodWorkItemsLock = new object();
        private TimedMethodWorkItems _TimedMethodWorkItems = new TimedMethodWorkItems();

        private TimedMethodStatistics _TimedMethodStatistics = new TimedMethodStatistics();
        private Action _Action;
        private TimedMethodReason _Reason = TimedMethodReason.NormalSchedule;

        private int _InDoWorkLoop = 0;

        #region Public Properties
        /// <summary>
        /// Gets/sets the name of the method.
        /// </summary>
        public string Name
        {
            get;
            set;
        }

        public string OwnerID { get; set; }
        public string Method { get; set; }

        [Obsolete("Please use Name instead")]
        public string ProcessName
        {
            get { return Name; }
            set { Name = value; }
        }

        public TimedMethodState State
        {
            get
            {
                lock (_StateLock)
                {
                    if (_ShutdownRequested)
                    {
                        return TimedMethodState.Stopping;
                    }

                    return _State;
                }
            }
        }

        public TimeSpan WorkerThreadWaitTime
        {
            get
            {
                lock (_PropertyLock)
                {
                    return _WorkerThreadWaitTime;
                }
            }
            set
            {
                lock (_PropertyLock)
                {
                    if (value < _WorkerThreadWaitTimeMin)
                    {
                        _WorkerThreadWaitTime = _WorkerThreadWaitTimeMin;
                    }
                    else if (value > WorkerThreadWaitTimeMax)
                    {
                        _WorkerThreadWaitTime = _WorkerThreadWaitTimeMax;
                    }
                    else
                    {
                        _WorkerThreadWaitTime = value;
                    }
                }
            }
        }

        public TimeSpan ExceptionThrownWaitTime
        {
            get
            {
                lock (_PropertyLock)
                {
                    return _ExceptionThrownWaitTime;
                }
            }
            set
            {
                lock (_PropertyLock)
                {
                    if (value < _ExceptionThrownWaitTimeMin)
                    {
                        _ExceptionThrownWaitTime = _ExceptionThrownWaitTimeMin;
                    }
                    else if (value > _ExceptionThrownWaitTimeMax)
                    {
                        _ExceptionThrownWaitTime = _ExceptionThrownWaitTimeMax;
                    }
                    else
                    {
                        _ExceptionThrownWaitTime = value;
                    }
                }
            }
        }

        public TimeSpan WorkerThreadWaitTimeMin
        {
            get { return _WorkerThreadWaitTimeMin; }
            set
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be greater than or equal to TimeSpan.Zero");

                if (value >= _WorkerThreadWaitTimeMax)
                    throw new ArgumentException("Value must be less than WorkerThreadWaitTimeMax", "value");

                _WorkerThreadWaitTimeMin = value;
            }
        }

        public TimeSpan ExceptionThrownWaitTimeMin
        {
            get { return _ExceptionThrownWaitTimeMin; }
            set
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be greater than or equal to TimeSpan.Zero");

                if (value >= _ExceptionThrownWaitTimeMax)
                    throw new ArgumentException("Value must be less than ExceptionThrownWaitTimeMax", "value");

                _ExceptionThrownWaitTimeMin = value;
            }
        }


        public TimeSpan WorkerThreadWaitTimeMax
        {
            get { return _WorkerThreadWaitTimeMax; }
            set
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be greater than or equal to TimeSpan.Zero");

                if (value <= _WorkerThreadWaitTimeMin)
                    throw new ArgumentException("Value must be greater than WorkerThreadWaitTimeMin", "value");

                _WorkerThreadWaitTimeMax = value;
            }
        }

        public TimeSpan ExceptionThrownWaitTimeMax
        {
            get { return _ExceptionThrownWaitTimeMax; }
            set
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be greater than or equal to TimeSpan.Zero");

                if (value <= _ExceptionThrownWaitTimeMin)
                    throw new ArgumentException("Value must be greater than ExceptionThrownWaitTimeMin", "value");

                _ExceptionThrownWaitTimeMax = value;
            }
        }

        public TimedMethodStatistics TimedMethodStatistics
        {
            get
            {
                TimedMethodStatistics timedMethodStatistics;
                lock (_StateLock)
                {
                    timedMethodStatistics = _TimedMethodStatistics;
                }
                return timedMethodStatistics;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204:Literals should be spelled correctly", MessageId = "TimedMethodState")]
        public Action Action
        {
            get { return _Action; }
            set
            {
                lock (_StateLock)
                {
                    if (_State != TimedMethodState.Stopped)
                    {
                        throw new InvalidOperationException("State must be TimedMethodState.Stopped prior to calling this method.");
                    }

                    _Action = value;
                }
            }
        }

        #endregion

        public ThreadPoolTimedMethod()
        {
        }

        public ThreadPoolTimedMethod(Action action)
        {
            if (action == null)
            {
                throw new ArgumentNullException("action");
            }

            _Action = action;
        }

        /// <summary>
        /// Starts the work loop
        /// </summary>
        public void Start()
        {
            lock (_StateLock)
            {
                if (_State != TimedMethodState.Stopped)
                {
                    return;
                }

                _State = TimedMethodState.Starting;
            }

            // If there is a pending shutdown, wait for it.
            //_TimerShutdownEvent.WaitOne();

            _TimedMethodStatistics.InitializationDateTimeUtc = DateTime.UtcNow;

            // Call the on begin handler
            OnStarting();

            //_TimerShutdownEvent.Reset();

            lock (_TimerLock)
            {
                _Timer = new Timer(DoWorkLoop, null, TimeSpan.Zero, this.WorkerThreadWaitTime);
            }

            TimedMethodRegistrar.RegisterTimedMethod(this);
        }

        public void DoWork()
        {
            if (_Action != null)
            {
                _Action();
            }
        }

        /// <summary>
        /// Processes the work loop and listens for shutdown requests
        /// </summary>
        private void DoWorkLoop(object state)
        {
            if (Interlocked.Exchange(ref _InDoWorkLoop, 1) != 0)
            {
                return;
            }

            try
            {
                // First stop the timer;
                lock (_TimerLock)
                {
                    if (_Timer != null)
                    {
                        _Timer.Change(Timeout.Infinite, Timeout.Infinite);
                    }
                    else
                    {
                        return;
                    }
                }

                // This processes the work loop and listens for shutdown requests
                TimeSpan waitTime = TimeSpan.Zero;
                try
                {
                    if (_ShutdownRequested)
                    {
                        return;
                    }

                    DateTime endWaitTime = DateTime.UtcNow;

                    TimedMethodStatistics timedMethodStatistics;
                    lock (_StateLock)
                    {
                        timedMethodStatistics = (TimedMethodStatistics)_TimedMethodStatistics.Clone();
                    }

                    bool useWorkerThreadWaitTime = true;
                    try
                    {
                        lock (_StateLock)
                        {
                            _State = TimedMethodState.Working;
                            timedMethodStatistics.WorkStartedDateTimeUtc = DateTime.UtcNow;
                            _TimedMethodStatistics = timedMethodStatistics;
                        }

                        OnWorkBegin(this._Reason);
                        DoWork();
                        OnWorkComplete();
                    }
                    catch (System.Exception ex)
                    {
                        OnException(ex);
                        useWorkerThreadWaitTime = false;
                    }

                    this._Reason = TimedMethodReason.NormalSchedule;

                    lock (_StateLock)
                    {
                        timedMethodStatistics.WorkCompletedDateTimeUtc = DateTime.UtcNow;
                        timedMethodStatistics.LastWorkDuration = timedMethodStatistics.WorkCompletedDateTimeUtc.Subtract(timedMethodStatistics.WorkStartedDateTimeUtc);
                        timedMethodStatistics.TotalWorkDuration = timedMethodStatistics.TotalWorkDuration.Add(timedMethodStatistics.LastWorkDuration);
                        timedMethodStatistics.TotalWorkExecutions++;
                        timedMethodStatistics.AverageWorkDuration = TimeSpan.FromTicks(timedMethodStatistics.TotalWorkDuration.Ticks / timedMethodStatistics.TotalWorkExecutions);

                        //This code doesn't seem to do anything as this interface is only implemented on derived classes. Need to look into a different way to accomplish this.
                        var retryData = this as ITimedMethodRetryData;
                        if (retryData != null)
                        {
                            timedMethodStatistics.LastRetryDuration = retryData.RetryDuration;
                            timedMethodStatistics.TotalRetryDuration = timedMethodStatistics.TotalRetryDuration.Add(retryData.RetryDuration);
                        }

                        _TimedMethodStatistics = timedMethodStatistics;
                        _State = TimedMethodState.Sleeping;
                    }

                    lock (_PropertyLock)
                    {
                        if (useWorkerThreadWaitTime || _ExceptionThrownWaitTime == TimeSpan.MinValue)
                        {
                            waitTime = _WorkerThreadWaitTime;
                        }
                        else
                        {
                            waitTime = _ExceptionThrownWaitTime;
                        }
                    }

                    if (waitTime.Ticks <= 0)
                    {
                        waitTime = minimumWaitTime;
                    }

                    lock (_StateLock)
                    {
                        if (_StartWaitTimeUtc > DateTime.MinValue)
                        {
                            timedMethodStatistics.LastWaitDuration = endWaitTime.Subtract(_StartWaitTimeUtc);
                        }
                        else
                        {
                            timedMethodStatistics.LastWaitDuration = TimeSpan.Zero;
                        }

                        timedMethodStatistics.TotalWaitDuration = timedMethodStatistics.TotalWaitDuration.Add(timedMethodStatistics.LastWaitDuration);
                        timedMethodStatistics.AverageWaitDuration = TimeSpan.FromTicks(timedMethodStatistics.TotalWaitDuration.Ticks / timedMethodStatistics.TotalWorkExecutions);

                        _TimedMethodStatistics = timedMethodStatistics;
                    }

                    OnWorkLoopIterationComplete();
                }
                finally
                {
                    if (!_ShutdownRequested)
                    {
                        // First stop the timer;
                        lock (_TimerLock)
                        {
                            if (_Timer != null)
                            {
                                _StartWaitTimeUtc = DateTime.UtcNow;
                                _Timer.Change(waitTime, waitTime);
                            }
                        }
                    }
                }
            }
            finally
            {
                Interlocked.Exchange(ref _InDoWorkLoop, 0);
            }
        }

        /// <summary>
        /// Shuts down the work loop
        /// </summary>
        public void Stop()
        {
            try
            {
                lock (_StateLock)
                {
                    if (_State == TimedMethodState.Stopped || _State == TimedMethodState.Stopping)
                    {
                        return;
                    }

                    _ShutdownRequested = true;
                }

                try
                {
                    // Set the state to stopping.
                    OnStopping();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.WriteLine(ex.ToString());
                }

                DisposeTimer();

                //_TimerShutdownEvent.WaitOne();

                try
                {
                    OnStopped();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.WriteLine(ex.ToString());
                }

                _State = TimedMethodState.Stopped;
                _ShutdownRequested = false;
            }
            finally
            {
                TimedMethodRegistrar.UnregisterTimedMethod(this);
            }
        }

        private void DisposeTimer()
        {
            lock (_TimerLock)
            {
                // Can be null if start was never called
                if (_Timer != null)
                {
                    _Timer.Change(Timeout.Infinite, Timeout.Infinite);
                    //_Timer.Dispose(_TimerShutdownEvent);
                    _Timer.Dispose();
                    _Timer = null;
                }
            }
        }

        public bool IsShuttingDown
        {
            get { return _ShutdownRequested; }
        }

        /// <summary>
        /// Interrupts the thread if it is in a wait/sleep/join state to cause an immediate rerun of the work loop.
        /// </summary>
        public void Pulse()
        {
            lock (_TimerLock)
            {
                if (_Timer != null)
                {
                    this._Reason = TimedMethodReason.Pulsed;
                    _Timer.Change(TimeSpan.Zero, this.WorkerThreadWaitTime);
                }
            }
        }

        /// <summary>
        /// Virtual method for handling abort requests
        /// </summary>
        /// <param name="ex">The abort exception thrown</param>
        protected virtual void OnAbort(Exception ex)
        {
            EventHandler<ExceptionEventArgs> eventHandler = this.Aborted;
            if (eventHandler != null)
            {
                eventHandler(this, new ExceptionEventArgs(ex));
            }
        }

        /// <summary>
        /// Virtual method for handling general exceptions
        /// </summary>
        /// <param name="ex">The exception thrown</param>
        protected virtual void OnException(Exception ex)
        {
            EventHandler<ExceptionEventArgs> eventHandler = this.ExceptionRaised;
            if (eventHandler != null)
            {
                eventHandler(this, new ExceptionEventArgs(ex));
            }
        }

        /// <summary>
        /// Virtual method for handling work begin notifications
        /// </summary>
        protected virtual void OnWorkBegin()
        {
            this.OnWorkBegin(TimedMethodReason.NormalSchedule);
        }

        private void OnWorkBegin(TimedMethodReason reason)
        {
            EventHandler<WorkBeginEventArgs> eventHandler = this.WorkBegin;
            if (eventHandler != null)
            {
                eventHandler(this, new WorkBeginEventArgs(reason));
            }
        }

        /// <summary>
        /// Virtual method for handling work completed notifications
        /// </summary>
        protected virtual void OnWorkComplete()
        {
            EventHandler eventHandler = this.WorkComplete;
            if (eventHandler != null)
            {
                eventHandler(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Virtual method for signaling the end of a work loop iteration.
        /// </summary>
        protected virtual void OnWorkLoopIterationComplete()
        {
            EventHandler eventHandler = this.WorkLoopIterationComplete;
            if (eventHandler != null)
            {
                eventHandler(this, EventArgs.Empty);
            }
        }

        protected virtual void OnStarting()
        {
            EventHandler eventHandler = this.Starting;
            if (eventHandler != null)
            {
                eventHandler(this, EventArgs.Empty);
            }
        }

        protected virtual void OnStopping()
        {
            EventHandler eventHandler = this.Stopping;
            if (eventHandler != null)
            {
                eventHandler(this, EventArgs.Empty);
            }
        }

        protected virtual void OnStopped()
        {
            EventHandler eventHandler = this.Stopped;
            if (eventHandler != null)
            {
                eventHandler(this, EventArgs.Empty);
            }
        }

        #region ITimedMethod Members


        public TimeSpan ShutdownWaitTime
        {
            get
            {
                return TimeSpan.Zero;
            }
            set
            {
            }
        }

        public TimeSpan ShutdownWaitTimeMin
        {
            get
            {
                return TimeSpan.Zero;
            }
            set
            {
            }
        }

        public TimeSpan ShutdownWaitTimeMax
        {
            get
            {
                return TimeSpan.Zero;
            }
            set
            {
            }
        }

        #endregion

        #region IDisposable Members

        // Implement IDisposable.
        // Do not make this method virtual.
        // A derived class should not be able to override this method.
        public void Dispose()
        {
            Dispose(true);

            // This object will be cleaned up by the Dispose method.
            // Therefore, you should call GC.SupressFinalize to
            // take this object off the finalization queue
            // and prevent finalization code for this object
            // from executing a second time.
            GC.SuppressFinalize(this);
        }

        // Dispose(bool disposing) executes in two distinct scenarios.
        // If disposing equals true, the method has been called directly
        // or indirectly by a user's code. Managed and unmanaged resources
        // can be disposed.
        // If disposing equals false, the method has been called by the
        // runtime from inside the finalizer and you should not reference
        // other objects. Only unmanaged resources can be disposed.
        private void Dispose(bool disposing)
        {
            // Check to see if Dispose has already been called.
            if (!this.disposed)
            {
                // If disposing equals true, dispose all managed
                // and unmanaged resources.
                if (disposing)
                {
                    this.DisposeTimer();
                }

                // Call the appropriate methods to clean up
                // unmanaged resources here.
                // If disposing is false,
                // only the following code is executed.

                // Note disposing has been done.
                disposed = true;

            }
        }

        #endregion
    }
}
