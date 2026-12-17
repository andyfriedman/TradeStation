using System;
using System.Collections.Generic;
using System.Linq;

namespace TradeStation.WebApi.Common.Studies
{
    public enum TrendingType
    {
        NoTrendChange,
        TrendingUp,
        TrendingDown
    }

    public class ExponentialMovingAverage
    {
        private readonly int _length;
        private readonly double _smoothingFactor;

        public List<double> Averages { get; } = new List<double>();

        public TrendingType GetTrendChange(double price)
        {             
            var count = Averages.Count();
            if (count >= 3)
            {
                if (price > Averages[count - 1] && Averages[count - 1] > Averages[count - 2] && Averages[count - 2] <= Averages[count - 3])
                {
                    return TrendingType.TrendingUp;
                }
                else if (price < Averages[count - 1] && Averages[count - 1] < Averages[count - 2] && Averages[count - 2] >= Averages[count - 3])
                {
                    return TrendingType.TrendingDown;
                }
            }
            else if (count == 2)
            {
                if (price > Averages[count - 1] && Averages[count - 1] <= Averages[count - 2])
                {
                    return TrendingType.TrendingUp;
                }
                else if (price < Averages[count - 1] && Averages[count - 1] >= Averages[count - 2])
                {
                    return TrendingType.TrendingDown;
                }
            }

            return TrendingType.NoTrendChange;
        }

        public ExponentialMovingAverage(int length)
        {
            _length = length;
            _smoothingFactor = (double)2 / (double)(length + 1);
        }

        public void AddValue(double price)
        {
            if (!Averages.Any())
            {
                Averages.Add(Math.Round(price, 4, MidpointRounding.AwayFromZero));
            }
            else
            {
                if (Averages.Count() == _length)
                {
                    Averages.Remove(Averages.First());
                }

                var lastAvg = Averages.Last();
                var newAvg = price * _smoothingFactor + lastAvg * (1 - _smoothingFactor);
                
                Averages.Add(Math.Round(newAvg, 4, MidpointRounding.AwayFromZero));
            }
        }
    }
}
