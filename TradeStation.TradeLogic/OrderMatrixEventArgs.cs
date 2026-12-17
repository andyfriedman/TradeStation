using System;

namespace TradeStation.TradeLogic
{
    public class ProgressEventArgs : EventArgs
    {
        public string Symbol { get; private set; }
        public long CurrentRecord { get; private set; }
        public long TotalRecords { get; private set; }

        public ProgressEventArgs(string symbol, long currentRecord, long totalRecords)
        {
            this.Symbol = symbol;
            this.CurrentRecord = currentRecord;
            this.TotalRecords = totalRecords;
        }
    }

    public class ProcessingCompleteEventArgs : EventArgs
    {
        public string Message { get; private set; }
        public long TotalRecords { get; private set; }
        public int Failures { get; private set; }

        public ProcessingCompleteEventArgs(string message, long totalRecords, int failures = 0)
        {
            this.Message = message;
            this.TotalRecords = totalRecords;
            this.Failures = failures;
        }
    }

    public class ProcessingErrorEventArgs : EventArgs
    {
        public string Message { get; private set; }
        public Exception Exception { get; private set; }

        public ProcessingErrorEventArgs(string message, Exception exception = null)
        {
            this.Message = message;
            this.Exception = exception;
        }
    }

}
