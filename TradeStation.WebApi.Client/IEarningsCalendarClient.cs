using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using TradeStation.WebApi.Common.Models;

namespace TradeStation.WebApi.Client
{
    public interface IEarningsCalendarClient
    {
        Task<IReadOnlyCollection<EarningsCalendar>> GetEarningsCalendarsAsync(DateTime earningsStartDate, DateTime earningsEndDate);
    }
}
