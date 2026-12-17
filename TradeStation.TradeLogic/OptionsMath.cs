using System;
using System.Collections.Generic;
using System.Linq;
using TradeStation.WebApi.Client.Models;

namespace TradeStation.TradeLogic
{
    public class OptionsMath
    {     
        public static double CalculateVolatility(IEnumerable<double> prices)
        {
            double SumOfRatios, SumOfSquares;
            double AverageOfRatios, AverageOfSquares;
            double CountOfRatios, CountOfSquares;
            double ratioNormed, squareVal, SingleBarVolatility, AnnualVolatilityPct;
            const double PeriodsPerYear = 252;  /* Monday thru Friday; weekends ignored; typical financial theory practice */

            List<double> ratioList = new List<double>();
            List<double> squareList = new List<double>();

            for (int i = 1; i < prices.Count(); i++)
            {
                ratioList.Add(-1 + (prices.ElementAt(i) / prices.ElementAt(i - 1)));
            }

            SumOfRatios = ratioList.Sum();
            CountOfRatios = (double)ratioList.Count();
            AverageOfRatios = SumOfRatios / CountOfRatios;

            for (int i = 0; i < ratioList.Count(); i++)
            {
                ratioNormed = ratioList.ElementAt(i) - AverageOfRatios;
                squareVal = Math.Pow(ratioNormed, 2);
                squareList.Add(squareVal);
            }

            SumOfSquares = squareList.Sum();
            CountOfSquares = (double)squareList.Count();
            AverageOfSquares = SumOfSquares / (CountOfSquares - 1);  /* reference standard deviation of sample */
            SingleBarVolatility = 100 * Math.Sqrt(AverageOfSquares);  /* convert decimal to percent */
            AnnualVolatilityPct = SingleBarVolatility * Math.Sqrt(PeriodsPerYear);

            return AnnualVolatilityPct;
        }              

        public static double CalculateDelta(OptionType opType, double sharePrice, double strikePrice, double yearFractionToExpire, double volatility, double riskFreeInterest = 0, double dividendYield = 0)
        {
            double rtn = -1;

            switch (opType)
            {
                case OptionType.Call:
                    rtn = NormDis(dOne(sharePrice, strikePrice, yearFractionToExpire, riskFreeInterest, volatility, dividendYield));
                    break;

                case OptionType.Put:
                    rtn = -1 + NormDis(dOne(sharePrice, strikePrice, yearFractionToExpire, riskFreeInterest, volatility, dividendYield));
                    break;

                default:
                    throw new InvalidOperationException("Option type is not valid.");
            }

            return rtn;
        }

        // In following code, variable names represent 
        //  S  share price, must be > 0
        //  X  strike price, must be > 0
        //  T  expir days as fraction of a year, must be > 0
        //  R  Risk free interest rate, zero here, but retained per Black-Scholes model
        //  v  volatility, must be > 0, expressed as decimal
        //  d  dividends rate as percent, zero here, but retained per Black-Scholes model
        // Variable names do not follow the recommeded C# style.  
        // That is because origin of this code was a github python example written by a Chinese coder.
        // The formulas return the correct results. 
        // The variable names were retained for testing and debugging purposes.

        public static double CalculateDelta(double S, double X, double T, double R, double v, double d)
        {
            double rtn = NormDis(dOne(S, X, T, R, v, d));
            return rtn;
        }

        public static double CalculateTheta(OptionType opType, double sharePrice, double strikePrice, double yearFractionToExpire, double volatility, double riskFreeInterest = 0, double dividendYield = 0)
        {
            double rtn = -1;

            switch (opType)
            {
                case OptionType.Call:
                    rtn = -(sharePrice * volatility * NdOne(sharePrice, strikePrice, yearFractionToExpire, riskFreeInterest, volatility, dividendYield)) 
                        / (2 * Math.Sqrt(yearFractionToExpire)) - riskFreeInterest * strikePrice * Math.Pow(Math.E, (-riskFreeInterest * (yearFractionToExpire))) 
                        * NormDis(dTwo(sharePrice, strikePrice, yearFractionToExpire, riskFreeInterest, volatility, dividendYield));
                    rtn = rtn / (double)(365.25);
                    break;

                case OptionType.Put:
                    rtn = -(sharePrice * volatility * NdOne(sharePrice, strikePrice, yearFractionToExpire, riskFreeInterest, volatility, dividendYield))
                        / (2 * Math.Sqrt(yearFractionToExpire)) + riskFreeInterest * strikePrice * Math.Pow(Math.E, (-riskFreeInterest * (yearFractionToExpire)))
                        * (1 - NormDis(dTwo(sharePrice, strikePrice, yearFractionToExpire, riskFreeInterest, volatility, dividendYield)));
                    rtn = rtn / (double)(365.25);
                    break;

                default:
                    throw new InvalidOperationException("Option type is not valid.");
            }


            return rtn;
        }

        public static double CalculateTheta(double S, double X, double T, double R, double v, double d)
        {
            double rtn;
            rtn = -(S * v * NdOne(S, X, T, R, v, d)) / (2 * Math.Sqrt(T)) - R * X * Math.Pow(Math.E, (-R * (T))) * NormDis(dTwo(S, X, T, R, v, d));
            rtn = rtn / (double)(365.25);
            return rtn;
        }

        private static double NormDis(double x)
        {
            /* ref https://www.johndcook.com/blog/csharp_phi/  */
            // constants
            double a1 = 0.254829592;
            double a2 = -0.284496736;
            double a3 = 1.421413741;
            double a4 = -1.453152027;
            double a5 = 1.061405429;
            double p = 0.3275911;

            // Save the sign of x
            int sign = x < 0 ? -1 : 1;
            x = Math.Abs(x) / Math.Sqrt(2.0);

            // A&S formula 7.1.26
            double t = 1.0 / (1.0 + p * x);
            double y = 1.0 - (((((a5 * t + a4) * t) + a3) * t + a2) * t + a1) * t * Math.Exp(-x * x);

            return 0.5 * (1.0 + sign * y);
        }

        private static double dOne(double S, double X, double T, double R, double v, double d)
        {
            double rtn;
            if (v * (Math.Sqrt(T)) > 0)
            {
                rtn = (Math.Log(S / X) + (R - d + 0.5 * Math.Pow(v, 2)) * T) / (v * (Math.Sqrt(T))); 
            }
            else
            { 
                rtn = 0; 
            }

            return rtn;
        }

        private static double NdOne(double S, double X, double T, double R, double v, double d)
        {
            double rtn;
            rtn = Math.Pow(Math.E, (-(Math.Pow(dOne(S, X, T, R, v, d), 2)) / 2)) / (Math.Sqrt(2 * Math.PI));
            return rtn;
        }

        private static double dTwo(double S, double X, double T, double R, double v, double d)
        {
            double rtn;
            rtn = dOne(S, X, T, R, v, d) - v * Math.Sqrt(T);
            return rtn;
        }

        private static double NdTwo(double S, double X, double T, double R, double v, double d)
        {
            double rtn;
            rtn = NormDis(dTwo(S, X, T, R, v, d));
            return rtn;
        }

        /*
        public static void TestVolatility()
        {
            double v;
            List<double> closingPriceList = new List<double>();
            closingPriceList.Add(1);
            closingPriceList.Add(2);
            closingPriceList = new List<double> { 42.358340, 40.703716, 42.202611, 42.338873, 41.472630, 42.718463, 41.920351, 42.134480, 42.319407, 41.891153, 42.806060, 43.117518, 43.068854, 42.319407, 42.932591, 42.728198, 42.698996, 42.737929, 42.767127, 42.134480, 42.280473, 43.078585 };

            v = CalculateVolatility("test", closingPriceList);
        }

        public static void TestGreeks()
        {
            //var myChart = new Chart();
            //double result = myChart.DataManipulator.Statistics.NormalDistribution(1.96);
            //double resul2 = myChart.DataManipulator.Statistics.NormalDistribution(2.10);
            double resul3 = NormDis(2.1);

            double n1 = NormDis(1); // 0.841344746069
            double n2 = NormDis(2); // 0.977249868052
            double n3 = NormDis(3); // 0.998650101968

            double m1 = Math.Log(256); // 4 ** 4 = 256, same as np.log in numpy

            double S = 521;
            double X = 520;
            double T = 17.0 / 365.25;
            double R = 0;
            double v = .3676;
            double d = 0;

            double delta = CalculateDelta(S, X, T, R, v, d, true);
            double theta = CalculateTheta(S, X, T, R, v, d, true);

            delta = CalculateDelta("Put", S, X, T, R, v, d);
            theta = CalculateTheta("Put", S, X, T, R, v, d);
        }
        */
    }
}
