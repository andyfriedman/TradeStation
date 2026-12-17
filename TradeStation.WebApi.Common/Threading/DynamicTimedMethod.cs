using System;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace TradeStation.WebApi.Common.Threading
{
    public enum DynamicTimedMethodType
    {
        DedicatedThread,
        DedicatedThreadAsync,
        ThreadPool,
        ThreadPoolAsync
    }

    public enum TimedMethodReason
    {
        //[Description("Scheduled Run Time")]
        NormalSchedule = 0,
        //[Description("Immediate Run Signal")]
        Pulsed = 1
    }

    public abstract class DynamicTimedMethod : ITimedMethod, IDisposable, ITimedMethodRegistrarItem
    {
        private bool disposed;

        public event EventHandler Starting;
        public event EventHandler Stopping;
        public event EventHandler Stopped;
        public event EventHandler<WorkBeginEventArgs> WorkBegin;
        public event EventHandler WorkComplete;
        public event EventHandler WorkLoopIterationComplete;
        public event EventHandler<ExceptionEventArgs> Aborted;
        public event EventHandler<ExceptionEventArgs> ExceptionRaised;

        protected TimedMethodReason WorkBeginReason { get; private set; }

        private ITimedMethod _TimedMethod;
        private ITimedMethodRegistrarItem _TimedMethodRegistrarItem;
        private ITimedMethodMonitorTarget _TimedMethodMonitorTarget;

        private DynamicTimedMethodType _DynamicTimedMethodType;

        public DynamicTimedMethod(DynamicTimedMethodType dynamicTimedMethodType, CancellationToken cancellationToken = default)
        {
            switch (dynamicTimedMethodType)
            {
                case DynamicTimedMethodType.DedicatedThread:
                    _TimedMethod = new TimedMethod(DoWork);
                    break;
                case DynamicTimedMethodType.DedicatedThreadAsync:
                    _TimedMethod = new TimedMethod(DoWorkAsync, cancellationToken);
                    break;
                case DynamicTimedMethodType.ThreadPool:
                    _TimedMethod = new ThreadPoolTimedMethod(DoWork);
                    break;
                default:
                    throw new ArgumentException("Unsupported DynamicTimedMethodType", "dynamicTimedMethodType");
            }

            _TimedMethodRegistrarItem = _TimedMethod as ITimedMethodRegistrarItem;
            _TimedMethodMonitorTarget = _TimedMethod as ITimedMethodMonitorTarget;
            _TimedMethod.Starting += new EventHandler(_TimedMethod_Starting);
            _TimedMethod.Stopping += new EventHandler(_TimedMethod_Stopping);
            _TimedMethod.Stopped += new EventHandler(_TimedMethod_Stopped);
            _TimedMethod.WorkBegin += new EventHandler<WorkBeginEventArgs>(_TimedMethod_WorkBegin);
            _TimedMethod.WorkComplete += new EventHandler(_TimedMethod_WorkComplete);
            _TimedMethod.WorkLoopIterationComplete += new EventHandler(_TimedMethod_WorkLoopIterationComplete);
            _TimedMethod.Aborted += new EventHandler<ExceptionEventArgs>(_TimedMethod_Aborted);
            _TimedMethod.ExceptionRaised += new EventHandler<ExceptionEventArgs>(_TimedMethod_ExceptionRaised);
            _DynamicTimedMethodType = dynamicTimedMethodType;
        }

        void _TimedMethod_WorkBegin(object sender, WorkBeginEventArgs e)
        {
            this.WorkBeginReason = e.Reason;

            OnWorkBegin();
        }

        void _TimedMethod_WorkComplete(object sender, EventArgs e)
        {
            OnWorkComplete();

            CalculateRetryStatistics();
        }

        void _TimedMethod_WorkLoopIterationComplete(object sender, EventArgs e)
        {
            OnWorkLoopIterationComplete();
        }

        void _TimedMethod_Starting(object sender, EventArgs e)
        {
            OnStarting();
        }

        void _TimedMethod_Stopping(object sender, EventArgs e)
        {
            OnStopping();
        }

        void _TimedMethod_Stopped(object sender, EventArgs e)
        {
            OnStopped();
        }

        void _TimedMethod_Aborted(object sender, ExceptionEventArgs e)
        {
            OnAbort(e.Exception);
        }

        void _TimedMethod_ExceptionRaised(object sender, ExceptionEventArgs e)
        {
            OnException(e.Exception);

            CalculateRetryStatistics();
        }

        public virtual void DoWork()
        {
        }

        public virtual Task DoWorkAsync(CancellationToken cancellationToken)
        {
            return Task.Delay(0, cancellationToken);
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
            this.OnWorkBegin(this.WorkBeginReason);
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

        void CalculateRetryStatistics()
        {
            var retryData = this as ITimedMethodRetryData;
            if (retryData != null)
            {
                _TimedMethodRegistrarItem.TimedMethodStatistics.LastRetryDuration = retryData.RetryDuration;
                _TimedMethodRegistrarItem.TimedMethodStatistics.TotalRetryDuration = _TimedMethodRegistrarItem.TimedMethodStatistics.TotalRetryDuration.Add(retryData.RetryDuration);
            }
        }

        #region ITimedMethod Members

        public string Name
        {
            get
            {
                return _TimedMethod.Name;
            }
            set
            {
                _TimedMethod.Name = value;
            }
        }

        public string Method
        {
            get
            {
                return _TimedMethod.Method;
            }
            set
            {
                _TimedMethod.Method = value;
            }
        }

        public string OwnerID
        {
            get
            {
                return _TimedMethod.OwnerID;
            }
            set
            {
                _TimedMethod.OwnerID = value;
            }
        }

        [Obsolete("Please use Name instead")]
        public string ProcessName
        {
            get { return Name; }
            set { Name = value; }
        }

        public TimedMethodStatistics TimedMethodStatistics
        {
            get { return _TimedMethodRegistrarItem.TimedMethodStatistics; }
        }

        public void Start()
        {
            _TimedMethod.Start();
        }

        public void Stop()
        {
            _TimedMethod.Stop();
        }

        public void Pulse()
        {
            _TimedMethod.Pulse();
        }

        public bool IsShuttingDown
        {
            get { return _TimedMethod.IsShuttingDown; }
        }

        public TimeSpan WorkerThreadWaitTime
        {
            get
            {
                return _TimedMethod.WorkerThreadWaitTime;
            }
            set
            {
                _TimedMethod.WorkerThreadWaitTime = value;
            }
        }

        public TimeSpan ShutdownWaitTime
        {
            get
            {
                return _TimedMethod.ShutdownWaitTime;
            }
            set
            {
                _TimedMethod.ShutdownWaitTime = value;
            }
        }

        public TimeSpan ExceptionThrownWaitTime
        {
            get
            {
                return _TimedMethod.ExceptionThrownWaitTime;
            }
            set
            {
                _TimedMethod.ExceptionThrownWaitTime = value;
            }
        }

        public TimeSpan WorkerThreadWaitTimeMin
        {
            get
            {
                return _TimedMethod.WorkerThreadWaitTimeMin;
            }
            set
            {
                _TimedMethod.WorkerThreadWaitTimeMin = value;
            }
        }

        public TimeSpan ShutdownWaitTimeMin
        {
            get
            {
                return _TimedMethod.ShutdownWaitTimeMin;
            }
            set
            {
                _TimedMethod.ShutdownWaitTimeMin = value;
            }
        }

        public TimeSpan ExceptionThrownWaitTimeMin
        {
            get
            {
                return _TimedMethod.ExceptionThrownWaitTimeMin;
            }
            set
            {
                _TimedMethod.ExceptionThrownWaitTimeMin = value;
            }
        }

        public TimeSpan WorkerThreadWaitTimeMax
        {
            get
            {
                return _TimedMethod.WorkerThreadWaitTimeMax;
            }
            set
            {
                _TimedMethod.WorkerThreadWaitTimeMax = value;
            }
        }

        public TimeSpan ShutdownWaitTimeMax
        {
            get
            {
                return _TimedMethod.ShutdownWaitTimeMax;
            }
            set
            {
                _TimedMethod.ShutdownWaitTimeMax = value;
            }
        }

        public TimeSpan ExceptionThrownWaitTimeMax
        {
            get
            {
                return _TimedMethod.ExceptionThrownWaitTimeMax;
            }
            set
            {
                _TimedMethod.ExceptionThrownWaitTimeMax = value;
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
                    if (_TimedMethod != null)
                    {
                        _TimedMethod.Dispose();
                    }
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
