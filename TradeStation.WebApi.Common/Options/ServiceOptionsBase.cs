
namespace TradeStation.WebApi.Common.Options
{
    public class ServiceOptionsBase
    {
        private bool _ranOnce;

        public bool Enabled { get; set; }
        public bool DebugRunAnytime { get; set; } // this will allow the work loop to run on every cycle
        public bool DebugRunOnce { get; set; } // this will allow the work loop to run one time (assuming the DebugCanRunOnce() accessor method is used)
        
        public bool DebugCanRunOnce()
        {
            return DebugRunOnce && !_ranOnce ? _ranOnce = true : false;
        }
    }
}
