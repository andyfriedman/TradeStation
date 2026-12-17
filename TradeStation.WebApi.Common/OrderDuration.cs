using System;
using TradeStation.WebApi.Client.Models;

namespace TradeStation.WebApi.Common
{
    public class OrderDuration
    {
        public DurationType Duration { get; set; }
        public string GoodTillDate { get; set; }

        public OrderDuration(DurationType duration, DateTime? goodTillDate = null)
        {
            Duration = duration;
            if (goodTillDate.HasValue)
            {
                GoodTillDate = string.Format("{0:00}/{1:00}/{2:00}", goodTillDate.Value.Month, goodTillDate.Value.Day, goodTillDate.Value.Year);
            }
        }

        public OrderDuration(DateTime goodTillDate) 
            : this(DurationType.GTD, goodTillDate)
        { }
    }
}
