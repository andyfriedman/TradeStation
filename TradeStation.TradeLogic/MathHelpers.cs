using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace TradeStation.TradeLogic
{
    public class MathHelpers
    {
        public static double EucDist(double[] A, double[] B)
        {
            int arraySize;
            double cume = 0;
            arraySize = A.Length;

            for (int i = 1; i <= arraySize - 1; i++)
            {
                cume += Math.Pow((A[i] - B[i]), 2);
            }

            return Math.Sqrt(cume);
        }

        public static double EucDist2(double[,] A, double[,] B, double slizeSize)
        {
            double cume = 0;

            for (int i = 1; i <= slizeSize - 1; i++)
            {
                for (int j = 0; j <= 3; j++)
                {
                    cume += Math.Pow((A[i, j] - B[i, j]), 2);
                }
            }

            return Math.Sqrt(cume);
        }
        
        public static double StdDev(IEnumerable<double> values)
        /* https://stackoverflow.com/questions/3141692/standard-deviation-of-generic-list */
        {
            double ret = 0;
            if (values.Any())
            {
                /* Compute the Average */
                double avg = values.Average();
                /* Perform the Sum of (value-avg)_2_2  */
                double sum = values.Sum(d => Math.Pow(d - avg, 2));
                /* Put it all together */
                ret = Math.Sqrt((sum) / (values.Count() - 1));
            }

            /* Intercept error from divide by zero */
            if (double.IsNaN(ret))
            {
                ret = 0;
            }
            return ret;
        }

                
        public static double CalculateBuyingPower(
            double realTimeBuyingPowerDollars,
            double maxConfiguredBuyingPowerDollars,
            double percentOfMax,            
            double currentPositionValue,
            int maxPositionDepth)
        {
            double newVal = 0;
            double topVal;
            double capitalLimit = Math.Min(realTimeBuyingPowerDollars, maxConfiguredBuyingPowerDollars);

            newVal = capitalLimit * percentOfMax;
            topVal = (double)maxPositionDepth * newVal;

            if (newVal + currentPositionValue > topVal)
            { 
                newVal = topVal - currentPositionValue; 
            }

            if (newVal + currentPositionValue > capitalLimit)
            { 
                newVal = capitalLimit - currentPositionValue; 
            }

            if (newVal < 0)
            { 
                newVal = 0; 
            }

            return newVal;
        }

        public static double OldCalculateBuyingPower(
                            double realTimeBuyingPowerDollars,
                            double maxConfiguredBuyingPowerDollars,
                            double percentOfMax,
                            double currentPositionValue,
                            int maxPositionDepth)
        {
            int Step = 0;
            int nextStep = 1;
            double Invest;
            double newTarget;
            double newOrderDollarValue;
            double Cumulative = 0;
            double MaxCumulative = 0;
            double nextCumlativeIncrement = 0;
            double Capital = Math.Min(realTimeBuyingPowerDollars, maxConfiguredBuyingPowerDollars);
            DataRow dr;

            /* create table for investment cascade */
            DataTable DollarSteps = new DataTable();
            DollarSteps.Columns.Add("Step", typeof(int));
            DollarSteps.Columns.Add("Capital", typeof(double));
            DollarSteps.Columns.Add("Invest", typeof(double));
            DollarSteps.Columns.Add("Cumulative", typeof(double));

            /* add rows to table, catch key figures */
            for (int i = 1; i <= 50; i++)
            {
                Step += 1;
                Invest = Capital * percentOfMax;
                Cumulative += Invest;

                dr = DollarSteps.NewRow();
                dr["Step"] = i;
                dr["Capital"] = Capital;
                dr["Invest"] = Invest;
                dr["Cumulative"] = Cumulative;
                DollarSteps.Rows.Add(dr);

                if (i == maxPositionDepth)
                {
                    MaxCumulative = Cumulative;
                }

                if (currentPositionValue >= Cumulative)
                {
                    nextStep = i + 1;
                }

                Capital += -1 * Invest;
            }

            /* get value from next step */
            DataRow[] result = DollarSteps.Select("Step = " + nextStep);
            if (result.Length == 1)
            {
                nextCumlativeIncrement = Convert.ToDouble(result[0]["Cumulative"]);
            }

            /* figure new value */
            newTarget = Math.Min(MaxCumulative, nextCumlativeIncrement);
            newOrderDollarValue = Math.Max(0, newTarget - currentPositionValue);

            return newOrderDollarValue;
        }

    }
}
