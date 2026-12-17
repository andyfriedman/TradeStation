using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TradeStation.WebApi.Common.Threading
{
    public class TimedMethod : ITimedMethod, ITimedMethodRegistrarItem, IDisposable
    {
        private bool disposed;
        private static readonly TimeSpan minimumWaitTime = new TimeSpan(0, 0, 0, 0, 10);
        private volatile TimedMethodState _State = TimedMethodState.Stopped;
        private readonly object _StateLock = new object();
        private readonly object _PropertyLock = new object();

        public event EventHandler Starting;
        public event EventHandler Stopping;
        public event EventHandler Stopped;
        public event EventHandler<WorkBeginEventArgs> WorkBegin;
        public event EventHandler WorkComplete;
        public event EventHandler WorkLoopIterationComplete;
        public event EventHandler<ExceptionEventArgs> Aborted;
        public event EventHandler<ExceptionEventArgs> ExceptionRaised;

        private Thread _WorkerThread;
        private TimeSpan _WorkerThreadWaitTime;
        private TimeSpan _ShutdownWaitTime;
        private TimeSpan _ExceptionThrownWaitTime;
        private ThreadPriority _Priority = ThreadPriority.Normal;

        private TimeSpan _WorkerThreadWaitTimeMin = TimeSpan.Zero;
        private TimeSpan _ShutdownWaitTimeMin = TimeSpan.Zero;
        private TimeSpan _ExceptionThrownWaitTimeMin = TimeSpan.Zero;

        private TimeSpan _WorkerThreadWaitTimeMax = TimeSpan.MaxValue;
        private TimeSpan _ShutdownWaitTimeMax = TimeSpan.MaxValue;
        private TimeSpan _ExceptionThrownWaitTimeMax = TimeSpan.MaxValue;

        private ManualResetEvent _WaitEvent = new ManualResetEvent(false);
        private ManualResetEvent _PulseEvent = new ManualResetEvent(false);

        private readonly object _TimedMethodWorkItemsLock = new object();
        private TimedMethodWorkItems _TimedMethodWorkItems = new TimedMethodWorkItems();

        private TimedMethodStatistics _TimedMethodStatistics = new TimedMethodStatistics();
        private Action _Action;
        private Func<CancellationToken, Task> _Func;
        private CancellationToken _CancellationToken = CancellationToken.None;

        #region Public Properties
        public TimedMethodState State
        {
            get
            {
                lock (_StateLock)
                {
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

        public TimeSpan ShutdownWaitTime
        {
            get
            {
                lock (_PropertyLock)
                {
                    return _ShutdownWaitTime;
                }
            }
            set
            {
                lock (_PropertyLock)
                {
                    if (value < _ShutdownWaitTimeMin)
                    {
                        _ShutdownWaitTime = _ShutdownWaitTimeMin;
                    }
                    else if (value > _ShutdownWaitTimeMax)
                    {
                        _ShutdownWaitTime = _ShutdownWaitTimeMax;
                    }
                    else
                    {
                        _ShutdownWaitTime = value;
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

        public TimeSpan ShutdownWaitTimeMin
        {
            get { return _ShutdownWaitTimeMin; }
            set
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be greater than or equal to TimeSpan.Zero");

                if (value >= _ShutdownWaitTimeMax)
                    throw new ArgumentException("Value must be less than ShutdownWaitTimeMax", "value");

                _ShutdownWaitTimeMin = value;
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

        public TimeSpan ShutdownWaitTimeMax
        {
            get { return _ShutdownWaitTimeMax; }
            set
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be greater than or equal to TimeSpan.Zero");

                if (value <= _ShutdownWaitTimeMin)
                    throw new ArgumentException("Value must be greater than ShutdownWaitTimeMin", "value");

                _ShutdownWaitTimeMax = value;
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

        /// <summary>
        /// Gets/sets the thread priority.
        /// </summary>
        public ThreadPriority Priority
        {
            get { return _Priority; }
            set { _Priority = value; }
        }

        /// <summary>
        /// Gets/sets whether the internal thread runs in the background.
        /// </summary>
        public bool IsBackground
        {
            get;
            set;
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

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204:Literals should be spelled correctly", MessageId = "TimedMethodState")]
        public Func<CancellationToken, Task> Func
        {
            get { return _Func; }
            set
            {
                lock (_StateLock)
                {
                    if (_State != TimedMethodState.Stopped)
                    {
                        throw new InvalidOperationException("State must be TimedMethodState.Stopped prior to calling this method.");
                    }

                    _Func = value;
                }
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204:Literals should be spelled correctly", MessageId = "TimedMethodState")]
        public CancellationToken CancellationToken
        { 
            get { return _CancellationToken; }
            set
            {
                lock (_StateLock)
                {
                    if (_State != TimedMethodState.Stopped)
                    {
                        throw new InvalidOperationException("State must be TimedMethodState.Stopped prior to calling this method.");
                    }

                    _CancellationToken = value;
                }
            }
        }

        #endregion

        public TimedMethod()
        {
        }

        public TimedMethod(Action action)
        {
            if (action == null)
            {
                throw new ArgumentNullException("action");
            }

            _Action = action;
        }

        public TimedMethod(Func<CancellationToken, Task> func, CancellationToken cancellationToken)
        {
            if (func == null)
            {
                throw new ArgumentNullException("func");
            }

            _Func = func;
            _CancellationToken = cancellationToken;
        }

        /// <summary>
        /// Starts the work loop
        /// </summary>
        public void Start()
        {
            // Create the worker thread
            if (_WorkerThread == null || !_WorkerThread.IsAlive)
            {
                InitializeThread();

                OnStarting();

                _WaitEvent.Reset();
                _WorkerThread.Start();

                TimedMethodRegistrar.RegisterTimedMethod(this);
            }
        }

        private void InitializeThread()
        {
            lock (_StateLock)
            {
                _State = TimedMethodState.Starting;
                _TimedMethodStatistics.InitializationDateTimeUtc = DateTime.UtcNow;
            }

            _WorkerThread = new Thread(new ThreadStart(this.DoWorkLoop));
            _WorkerThread.IsBackground = this.IsBackground;

            if (!string.IsNullOrEmpty(this.Name))
            {
                _WorkerThread.Name = this.Name;
            }

            _WorkerThread.Priority = _Priority;
        }

        public void DoWork()
        {
            _Action?.Invoke();
        }

        public Task DoWorkAsync(CancellationToken cancellationToken)
        {
            return _Func?.Invoke(cancellationToken) ?? Task.CompletedTask;
        }

        /// <summary>
        /// Processes the work loop and listens for shutdown requests
        /// </summary>
        private async void DoWorkLoop()
        {
            string threadName = null;
            if (!string.IsNullOrEmpty(_WorkerThread.Name))
            {
                threadName = _WorkerThread.Name;
            }
            else
            {
                threadName = "<No Name>";
            }

            int threadID = Thread.CurrentThread.ManagedThreadId;
            string message = string.Format("Started thread {0} with id {1}", threadName, threadID.ToString(System.Globalization.CultureInfo.InvariantCulture));
            System.Diagnostics.Trace.WriteLine(message);

            // This processes the work loop and listens for shutdown requests
            TimeSpan waitTime = TimeSpan.Zero;
            try
            {
                TimedMethodReason reason = TimedMethodReason.NormalSchedule;

                while (true)
                {
                    // This means that the wait thread has been signalled
                    // so we should exit
                    if (_WaitEvent.WaitOne(0, false))
                    {
                        break;
                    }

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

                        OnWorkBegin(reason);
                        DoWork();
                        await DoWorkAsync(_CancellationToken);
                        OnWorkComplete();
                    }
                    catch (Exception ex)
                    {
                        OnException(ex);
                        useWorkerThreadWaitTime = false;
                    }

                    reason = TimedMethodReason.NormalSchedule;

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

                    WaitHandle[] waitHandleArray = new WaitHandle[] { _PulseEvent, _WaitEvent };

                    if (waitTime.Ticks <= 0)
                    {
                        waitTime = minimumWaitTime;
                    }

                    DateTime startWaitTime = DateTime.UtcNow;
                    int handleIndex = WaitHandle.WaitAny(waitHandleArray, waitTime, false);
                    DateTime endWaitTime = DateTime.UtcNow;
                    if (handleIndex >= 0 && handleIndex < waitHandleArray.Length)
                    {
                        if (waitHandleArray[handleIndex] == _PulseEvent)
                        {
                            _PulseEvent.Reset();
                            reason = TimedMethodReason.Pulsed;
                            continue;
                        }
                        else
                        {
                            _WaitEvent.Reset();
                            break;
                        }
                    }

                    lock (_StateLock)
                    {
                        timedMethodStatistics.LastWaitDuration = endWaitTime.Subtract(startWaitTime);
                        timedMethodStatistics.TotalWaitDuration = timedMethodStatistics.TotalWaitDuration.Add(timedMethodStatistics.LastWaitDuration);
                        timedMethodStatistics.AverageWaitDuration = TimeSpan.FromTicks(timedMethodStatistics.TotalWaitDuration.Ticks / timedMethodStatistics.TotalWorkExecutions);

                        _TimedMethodStatistics = timedMethodStatistics;
                    }

                    OnWorkLoopIterationComplete();
                }
            }
            catch (System.Threading.ThreadAbortException ex)
            {
                OnAbort(ex);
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
                    else if (_WorkerThread != null && _WorkerThread.IsAlive)
                    {
                        _State = TimedMethodState.Stopping;
                    }
                }

                if (_WorkerThread != null && _WorkerThread.IsAlive)
                {
                    // Set the wait event so we effectively dont wait anymore.
                    _WaitEvent.Set();

                    try
                    {
                        OnStopping();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.WriteLine(ex.ToString());
                    }

                    TimeSpan shutdownWaitTime;
                    lock (_PropertyLock)
                    {
                        shutdownWaitTime = _ShutdownWaitTime;
                    }

                    if (shutdownWaitTime > TimeSpan.Zero)
                    {
                        if (!_WorkerThread.Join(shutdownWaitTime))
                        {
                            _WorkerThread.Abort();
                        }
                    }
                    else
                    {
                        _WorkerThread.Join();
                    }

                    _WaitEvent.Reset();

                    try
                    {
                        OnStopped();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.WriteLine(ex.ToString());
                    }
                }

                // Set the state to stopped.
                lock (_StateLock)
                {
                    _State = TimedMethodState.Stopped;
                }
            }
            finally
            {
                TimedMethodRegistrar.UnregisterTimedMethod(this);
            }
        }

        public bool IsShuttingDown
        {
            get
            {
                bool isShuttingDown = false;
                // Set the state to stopped.
                lock (_StateLock)
                {
                    if (_State == TimedMethodState.Stopped ||
                        _State == TimedMethodState.Stopping)
                    {
                        isShuttingDown = true;
                    }
                }

                return isShuttingDown;
            }
        }

        /// <summary>
        /// Interrupts the thread if it is in a wait/sleep/join state to cause an immediate rerun of the work loop.
        /// </summary>
        public void Pulse()
        {
            _PulseEvent.Set();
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

        protected virtual void OnWorkComplete()
        {
            EventHandler eventHandler = this.WorkComplete;
            if (eventHandler != null)
            {
                eventHandler(this, EventArgs.Empty);
            }
        }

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
                    _WaitEvent.Close();
                    _PulseEvent.Close();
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
