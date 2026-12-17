using System;
using System.Collections.Generic;
using System.Linq;

namespace TradeStation.WebApi.Common.Extensions
{
    public static class DateTimeExtensions
    {
        private static readonly DateTime _Epoch = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);

        public static DateTime ToEasternStandardTime(this DateTime dateTime)
        {
            var timeZoneEST = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
            return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, 
                    dateTime.Second, dateTime.Millisecond, DateTimeKind.Local), timeZoneEST.Id);
        }

        public static DateTime ToPacificStandardTime(this DateTime dateTime)
        {
            var timeZoneEST = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
            return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute,
                    dateTime.Second, dateTime.Millisecond, DateTimeKind.Local), timeZoneEST.Id);
        }

        public static DateTime ToDateTimeFromEpoch(this long intDate)
        {
            if (intDate <= Int32.MaxValue) // lower precision 32 bit unix epoch (warning: ambiguity exists if epoch time in ms is prior to 1/26/1970)
            {
                return _Epoch.Add(TimeSpan.FromSeconds(intDate));
            }
            return _Epoch.AddTicks(intDate * TimeSpan.TicksPerMillisecond);
        }

        public static long ToUnixEpochTime(this DateTime dateTime)
        {
            dateTime = dateTime > _Epoch ? dateTime : _Epoch;
            return (dateTime.ToUniversalTime().Ticks - _Epoch.Ticks) / TimeSpan.TicksPerSecond;
        }

        public static DateTime SubtractBusinessDays(this DateTime dateTime, int days)
        {
            // calculates a new date taking into account weekends not counting as business days
            var totalDays = days;
            for (var i = 1; i <= days; i++)
            {
                var pastDateTime = dateTime.Subtract(TimeSpan.FromDays(i));
                var holiday = pastDateTime.HolidayInfo();
                var isFullHoliday = holiday.Date.HasValue && !holiday.Time.HasValue;

                if (pastDateTime.DayOfWeek == DayOfWeek.Saturday || pastDateTime.DayOfWeek == DayOfWeek.Sunday || holiday.Date.HasValue)
                {
                    ++totalDays;
                }
            }
            return dateTime.Subtract(TimeSpan.FromDays(totalDays));
        }        

        public static DateTime AddBusinessDays(this DateTime dateTime, int days)
        {
            // calculates a new date taking into account weekends not counting as business days
            var totalDays = days;
            for (var i = 1; i <= days; i++)
            {
                var pastDateTime = dateTime.AddDays(i);
                var holiday = pastDateTime.HolidayInfo();
                var isFullHoliday = holiday.Date.HasValue && !holiday.Time.HasValue;

                if (pastDateTime.DayOfWeek == DayOfWeek.Saturday || pastDateTime.DayOfWeek == DayOfWeek.Sunday || holiday.Date.HasValue)
                {
                    ++totalDays;
                }
            }
            return dateTime.AddDays(totalDays);
        }

        public static DateTimeOffset ToDateTimeOffset(this DateTime dateTime)
        {
            var dateTimeUtc = new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour,
                dateTime.Minute, dateTime.Second, dateTime.Millisecond, DateTimeKind.Utc);
            return new DateTimeOffset(dateTimeUtc);
        }

        public static bool EqualWithinRange(this DateTime dateTime, DateTime compareDateTime, TimeSpan rangeValue)
        {
            var startRange = dateTime.Subtract(rangeValue);
            var endRange = dateTime.Add(rangeValue);
            return (compareDateTime >= startRange && compareDateTime <= endRange);
        }

        public static bool WithinTradingHours(this DateTime dateTime, bool includePrePostMarket = false)
        {
            var dateTimeEST = dateTime.ToEasternStandardTime();
            var marketHours = GetMarketHours(dateTime, includePrePostMarket);

            if (marketHours.MarketOpenEST.HasValue && marketHours.MarketCloseEST.HasValue)
            {
                return dateTimeEST >= marketHours.MarketOpenEST.Value && dateTimeEST < marketHours.MarketCloseEST.Value;
            }
            return false;         
        }

        public static bool BeforeTradingHours(this DateTime dateTime, bool includePrePostMarket = false)
        {
            var dateTimeEST = dateTime.ToEasternStandardTime();
            var marketHours = GetMarketHours(dateTime, includePrePostMarket);

            if (marketHours.MarketOpenEST.HasValue)
            {
                return dateTimeEST < marketHours.MarketOpenEST.Value;
            }
            return false;
        }

        public static bool AfterTradingHours(this DateTime dateTime, bool includePrePostMarket = false)
        {
            var dateTimeEST = dateTime.ToEasternStandardTime();
            var marketHours = GetMarketHours(dateTime, includePrePostMarket);

            if (marketHours.MarketCloseEST.HasValue)
            {
                return dateTimeEST >= marketHours.MarketCloseEST.Value;
            }
            return false;
        }

        private static (DateTime? MarketOpenEST, DateTime? MarketCloseEST) GetMarketHours(DateTime dateTime, bool includePrePostMarket = false)
        {
            DateTime? marketOpenEST = null, marketCloseEST = null;
            var dateTimeEST = dateTime.ToEasternStandardTime();

            // non-weekends only
            if (dateTimeEST.DayOfWeek >= DayOfWeek.Monday && dateTimeEST.DayOfWeek <= DayOfWeek.Friday) 
            {
                // check for limited holiday hours
                var holiday = dateTimeEST.HolidayInfo();
                if (holiday.Date.HasValue)
                {
                    if (holiday.Time.HasValue) // partial holiday
                    {
                        // use the holiday hours instead of normal market hours
                        marketOpenEST = includePrePostMarket ? new DateTime(holiday.Date.Value.Year, holiday.Date.Value.Month, holiday.Date.Value.Day, 8, 15, 0) :
                            new DateTime(holiday.Date.Value.Year, holiday.Date.Value.Month, holiday.Date.Value.Day, 9, 30, 0);

                        marketCloseEST = new DateTime(holiday.Date.Value.Year, holiday.Date.Value.Month,
                            holiday.Date.Value.Day, holiday.Time.Value.Hours, holiday.Time.Value.Minutes, holiday.Time.Value.Seconds);
                    }
                    else
                    {
                        // if no time value provided then it's a full holdiday
                        return (null, null);
                    }
                }
                else // not a holiday - normal and pre/post market hours apply
                {
                    marketOpenEST = includePrePostMarket ? new DateTime(dateTimeEST.Year, dateTimeEST.Month, dateTimeEST.Day, 8, 15, 0) :
                        new DateTime(dateTimeEST.Year, dateTimeEST.Month, dateTimeEST.Day, 9, 30, 0);

                    marketCloseEST = includePrePostMarket ? new DateTime(dateTimeEST.Year, dateTimeEST.Month, dateTimeEST.Day, 20, 0, 0) :
                         new DateTime(dateTimeEST.Year, dateTimeEST.Month, dateTimeEST.Day, 16, 0, 0);
                }
            }

            return (marketOpenEST, marketCloseEST);
        }
        
        // returns a date and optional time value if the input date falls on a holiday or partial holiday
        public static (DateTime? Date, TimeSpan? Time) HolidayInfo(this DateTime date)
        {
            DateTime? holiday = _Holidays.SingleOrDefault(dt => dt.Value.Date == date.Date);
            TimeSpan? time = holiday.HasValue && holiday.Value.TimeOfDay != _TimeSpanMinValue ? holiday.Value.TimeOfDay : (TimeSpan?)null;
            return (holiday, time);
        }

        private static readonly TimeSpan _TimeSpanMinValue = new TimeSpan(0, 0, 0);
        private static readonly List<DateTime?> _Holidays = new List<DateTime?>
        {
            // stock market holiday schedule through 2022
            // https://www.nyse.com/markets/hours-calendars
            new DateTime(2021, 1, 1),
            new DateTime(2021, 1, 18),
            new DateTime(2021, 2, 15),
            new DateTime(2021, 4, 2),
            new DateTime(2021, 5, 31),
            new DateTime(2021, 7, 5),
            new DateTime(2021, 9, 6),
            new DateTime(2021, 11, 25),
            new DateTime(2021, 11, 26, 13, 0, 0),
            new DateTime(2021, 12, 24),
            new DateTime(2022, 1, 17),
            new DateTime(2022, 2, 21),
            new DateTime(2022, 4, 15),
            new DateTime(2022, 5, 30),
            new DateTime(2022, 7, 4),
            new DateTime(2022, 9, 5),
            new DateTime(2022, 11, 24),
            new DateTime(2022, 11, 25, 13, 0, 0),
            new DateTime(2022, 12, 26),
            new DateTime(2023, 1, 2),
            new DateTime(2023, 1, 16),
            new DateTime(2023, 2, 20),
            new DateTime(2023, 4, 7),
            new DateTime(2023, 5, 29),
            new DateTime(2023, 7, 4, 13, 0, 0),
            new DateTime(2023, 9, 4),
            new DateTime(2023, 11, 23),
            new DateTime(2023, 11, 24, 13, 0, 0),
            new DateTime(2023, 12, 25)
        };
    }
}
