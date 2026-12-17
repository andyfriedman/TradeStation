using System;
using TradeStation.WebApi.Common.Extensions;

namespace TradeStation.Trading.Services
{
    public class InvalidTickValueException : Exception
    {
        public double? RequiredTickValue { get; private set; }

        public InvalidTickValueException(string message)
            : base(message)
        {
            if (!string.IsNullOrEmpty(message) && 
                double.TryParse(message.ExtractBetween("[", "]").Trim(), out double tickValue))
            {
                RequiredTickValue = tickValue;
            }
        }
    }
}
