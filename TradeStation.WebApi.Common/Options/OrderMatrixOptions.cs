using System;
using System.Collections.Generic;

namespace TradeStation.WebApi.Common.Options
{
    public class OrderMatrixOptions : ServiceOptionsBase
    {
        public List<TimeSpan> StartTimes { get; set; }
    }
}
