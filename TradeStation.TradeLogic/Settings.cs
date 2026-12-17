
namespace TradeStation.TradeLogic
{
    public sealed class Settings
    {
        public static Settings Default { get; } = new Settings();

        public bool DiagMode => true;
        public bool IterMode => false;
    }
}
