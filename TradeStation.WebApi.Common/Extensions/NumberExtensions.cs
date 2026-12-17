using System;

namespace TradeStation.WebApi.Common.Extensions
{
    public enum TickRounding
    {
        RoundUp,
        RoundDown,
        RoundClosest
    }

    public static class NumberExtensions
    {
        public static bool Between(this double value, double first, double second)
        {
            return value >= first && value <= second;
        }

        public static string ToMoneyFormat(this double value)
        {
            var negative = value < 0 ? "-" : string.Empty;
            return Math.Abs(value).ToString($"{negative}$#,###.00");
        }

        public static double RoundTicks(this double value, double tickValue, int decimals, TickRounding tickRounding = TickRounding.RoundUp)
        {
            var valueInTicks = tickValue > 0 ? value / tickValue : 0;
            var valueInTicksIntHigher = Math.Round(valueInTicks, 0, MidpointRounding.AwayFromZero);
            var valueInTicksIntLower = Math.Floor(valueInTicks);

            double totalTicksInt, roundedValue = 0;
            switch (tickRounding)
            {
                case TickRounding.RoundUp:
                    totalTicksInt = valueInTicksIntHigher * tickValue;
                    roundedValue = Math.Round(totalTicksInt, decimals);
                    break;

                case TickRounding.RoundDown:
                    totalTicksInt = valueInTicksIntLower * tickValue;
                    roundedValue = Math.Round(totalTicksInt, decimals);
                    break;

                case TickRounding.RoundClosest:
                    totalTicksInt = valueInTicksIntHigher * tickValue;
                    var roundedUpValue = Math.Round(totalTicksInt, decimals);

                    totalTicksInt = valueInTicksIntLower * tickValue;
                    var roundedDownValue = Math.Round(totalTicksInt, decimals);

                    var roundedDownDiff = Math.Abs(value - roundedDownValue);
                    var roundedUpDiff = Math.Abs(value - roundedUpValue);
                    roundedValue = roundedDownDiff < roundedUpDiff ? roundedDownValue : roundedUpValue;
                    break;
            }

            return roundedValue;
        }
    }
}
