using System;


namespace TradeStation.WebApi.Common.Threading
{
    public class TimedMethodStatistics : ICloneable
    {
        /// <summary>
        /// Gets the time the thread was initialized.
        /// </summary>
        public DateTime InitializationDateTimeUtc { get; set; }

        /// <summary>
        /// Gets the last time the thread started the DoWork() method.
        /// </summary>
        public DateTime WorkStartedDateTimeUtc { get; set; }

        /// <summary>
        /// Gets the last time the thread completed the DoWork() method.
        /// </summary>
        public DateTime WorkCompletedDateTimeUtc { get; set; }

        /// <summary>
        /// Gets the last work duration.
        /// </summary>
        public TimeSpan LastWorkDuration { get; set; }

        /// <summary>
        /// Gets the last wait duration.
        /// </summary>
        public TimeSpan LastWaitDuration { get; set; }

        /// <summary>
        /// Gets the total number of work executions.
        /// </summary>
        public long TotalWorkExecutions { get; set; }

        /// <summary>
        /// Gets the average work duration.
        /// </summary>
        public TimeSpan AverageWorkDuration { get; set; }

        /// <summary>
        /// Gets the average wait duration.
        /// </summary>
        public TimeSpan AverageWaitDuration { get; set; }

        /// <summary>
        /// Gets the total work duration.
        /// </summary>
        public TimeSpan TotalWorkDuration { get; set; }

        /// <summary>
        /// Gets the total wait duration.
        /// </summary>
        public TimeSpan TotalWaitDuration { get; set; }

        /// <summary>
        /// Gets the amount of time the worker has been running.
        /// </summary>
        public TimeSpan WorkDuration
        {
            get
            {
                DateTime workStartedDateTime;
                // If the work has completed, then it's not running, so the current work duration is zero.
                if (this.WorkCompletedDateTimeUtc >= this.WorkStartedDateTimeUtc)
                {
                    return TimeSpan.Zero;
                }

                workStartedDateTime = this.WorkStartedDateTimeUtc;

                return DateTime.UtcNow.Subtract(workStartedDateTime);
            }
        }

        public TimeSpan LastRetryDuration { get; set; }
        public TimeSpan TotalRetryDuration { get; set; }

        #region ICloneable Members

        public object Clone()
        {
            return this.MemberwiseClone();
        }

        #endregion
    }
}
