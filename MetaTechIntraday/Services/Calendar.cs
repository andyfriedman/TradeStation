using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MetaTechIntraday.Services
{
    static class Calendar
    {
        public static List<DateTime> BizDays() 
        {
            /* list of business days excluding weekends and holidays */

            List<DateTime> BizDayz = new List<DateTime> { };

            DateTime dtStart = new DateTime(2021, 01, 01);
            DateTime dtStop = new DateTime(2021, 12, 31);

            for (var dayOfYear = dtStart; dayOfYear <= dtStop; dayOfYear = dayOfYear.AddDays(1))
            {
                bool IsHoliday = false;

                foreach (DateTime Holiday in Holidays)
                {
                    if (dayOfYear == Holiday) 
                    { 
                        IsHoliday = true; 
                    }
                }

                if ((dayOfYear.DayOfWeek == DayOfWeek.Saturday) || (dayOfYear.DayOfWeek == DayOfWeek.Sunday))
                {
                    /* skip weekends */
                }
                else if (IsHoliday) 
                {
                    /* skip holidays */
                }
                else
                {
                    BizDayz.Add(dayOfYear);
                }
            }

            return BizDayz;
        }


        public static List<DateTime?> Holidays = new List<DateTime?>
        {
            /* stock market holiday schedule through 2022 */
            /* https://www.nyse.com/markets/hours-calendars */
            new DateTime(2020, 11, 26),
            new DateTime(2020, 11, 27),
            new DateTime(2020, 12, 24),
            new DateTime(2020, 12, 25),
            new DateTime(2021, 1, 1),
            new DateTime(2021, 1, 18),
            new DateTime(2021, 2, 15),
            new DateTime(2021, 4, 2),
            new DateTime(2021, 5, 31),
            new DateTime(2021, 7, 5),
            new DateTime(2021, 9, 6),
            new DateTime(2021, 11, 25),
            new DateTime(2021, 11, 26),
            new DateTime(2021, 12, 24),
            new DateTime(2022, 1, 17),
            new DateTime(2022, 2, 21),
            new DateTime(2022, 4, 15),
            new DateTime(2022, 5, 30),
            new DateTime(2022, 7, 4),
            new DateTime(2022, 9, 5),
            new DateTime(2022, 11, 24),
            new DateTime(2022, 11, 25),
            new DateTime(2022, 12, 26)
        };


    }
}
