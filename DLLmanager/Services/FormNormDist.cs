using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using System.Diagnostics;

namespace Optimization.Services
{
    public partial class FormNormDist : Form
    {
        public FormNormDist()
        {
            InitializeComponent();
            test();

        }
        public void test()
        {
            Debug.Print("-------------------");
            Debug.Print(NormDisChart(.1).ToString() + " " + NormDis(.1).ToString());
            Debug.Print(NormDisChart(.2).ToString() + " " + NormDis(.2).ToString());
            Debug.Print(NormDisChart(.3).ToString() + " " + NormDis(.3).ToString());
            Debug.Print(NormDisChart(.4).ToString() + " " + NormDis(.4).ToString());
            Debug.Print(NormDisChart(.5).ToString() + " " + NormDis(.5).ToString());
            Debug.Print(NormDisChart(.6).ToString() + " " + NormDis(.6).ToString());
            Debug.Print(NormDisChart(.7).ToString() + " " + NormDis(.7).ToString());
            Debug.Print(NormDisChart(1.0).ToString() + " " + NormDis(1.0).ToString());
            Debug.Print(NormDisChart(2.0).ToString() + " " + NormDis(2.0).ToString());
            Debug.Print("=================== v3");
        }

        public double NormDisChart(double d)
        {
            Chart myChart = new Chart();
            double rtn = myChart.DataManipulator.Statistics.NormalDistribution(d);
            return rtn;
        }

        static double NormDis(double x)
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
            int sign = 1;
            if (x < 0)
                sign = -1;
            x = Math.Abs(x) / Math.Sqrt(2.0);

            // A&S formula 7.1.26
            double t = 1.0 / (1.0 + p * x);
            double y = 1.0 - (((((a5 * t + a4) * t) + a3) * t + a2) * t + a1) * t * Math.Exp(-x * x);

            return 0.5 * (1.0 + sign * y);
        }
    }
}
