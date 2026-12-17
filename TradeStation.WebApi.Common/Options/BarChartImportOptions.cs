using System;
using System.Collections.Generic;
using TradeStation.WebApi.Common.Enums;

namespace TradeStation.WebApi.Common.Options
{
    public class BarChartImportOptions : ServiceOptionsBase
    {
        public int Interval { get; set; }
        public TimeUnit TimeUnit { get; set; }
        public int DaysBack { get; set; }
        public List<TimeSpan> ImportTimes { get; set; }
        public bool PurgePreviousData { get; set; }
    }
}
