namespace TradeStation.Trading.Service.Functions
{
    public static class CronSchedules
    {
        private const string CronDebug = "0 */1 * * * *";
        private const string CronDisable = "0 0 0 1 1 0"; // function won't run without a valid cron value so this is as close as it gets to disabling. only triggers once every 7 years at midnight sunday 1/1
        private const string CronAnyDayWeek = " * * *";

#if DAYLIGHT_SAVINGS_TIME
        private const string EquitiesMarketOpenHourUtc = "13";   // 9:00:00 AM DST        
        private const string FuturesTradingHourUtc = "17";       // 1:00:00 PM DST
        private const string EquitiesTradingHourUtc = "19";      // 3:00:00 PM DST
        private const string EquitiesMarketCloseHourUtc = "20";  // 4:00:00 PM DST
#else
        private const string EquitiesMarketOpenHourUtc = "14";   // 9:00:00 AM EST        
        private const string FuturesTradingHourUtc = "18";       // 1:00:00 PM EST
        private const string EquitiesTradingHourUtc = "20";      // 3:00:00 PM EST
        private const string EquitiesMarketCloseHourUtc = "21";  // 4:00:00 PM EST
#endif

#if DEBUG
        public const string TokenService = CronDisable;
        public const string ExitLimitMonitorEquitiesPreMarket = CronDisable;
        public const string BarchartImportFutures = CronDisable;
        public const string OrderMatrixFutures = CronDisable;
        public const string TimedExitFutures = CronDisable;
        public const string TradeCoordinatorFutures = CronDisable;
        public const string ExitLimitMonitorFutures = CronDisable;
        public const string BarchartImportEquities = CronDisable;        
        public const string OrderMatrixEquities = CronDisable;         
        public const string TimedExitEquities = CronDisable;        
        public const string TradeCoordinatorEquities = CronDisable;
        public const string ExitLimitMonitorEquitiesPostMarket = CronDisable;
        public const string OrderHistoryArchive = CronDisable;

#elif RELEASE_SIM // Sim trigger times
        public const string TokenService = "0 */6 * * * *";                                                            // Every 6 min
        public const string ExitLimitMonitorEquitiesPreMarket = "0 16 " + EquitiesMarketOpenHourUtc + CronAnyDayWeek;  // 9:16:00 AM EST
        public const string BarchartImportFutures = "0 11 " + FuturesTradingHourUtc + CronAnyDayWeek;                  // 1:11:00 PM EST
        public const string OrderMatrixFutures = "0 18 " + FuturesTradingHourUtc + CronAnyDayWeek;                     // 1:18:00 PM EST
        public const string TimedExitFutures = "0 23 " + FuturesTradingHourUtc + CronAnyDayWeek;                       // 1:23:00 PM EST
        public const string TradeCoordinatorFutures = "0 25 " + FuturesTradingHourUtc + CronAnyDayWeek;                // 1:25:00 PM EST
        public const string ExitLimitMonitorFutures = "0 28 " + FuturesTradingHourUtc + CronAnyDayWeek;                // 1:28:00 PM EST
        public const string BarchartImportEquities = "0 30 " + EquitiesTradingHourUtc + CronAnyDayWeek;                // 3:30:00 PM EST        
        public const string OrderMatrixEquities = "0 35 " + EquitiesTradingHourUtc + CronAnyDayWeek;                   // 3:35:00 PM EST        
        public const string TimedExitEquities = "0 40 " + EquitiesTradingHourUtc + CronAnyDayWeek;                     // 3:40:00 PM EST        
        public const string TradeCoordinatorEquities = "0 41 " + EquitiesTradingHourUtc + CronAnyDayWeek;              // 3:41:00 PM EST
        public const string ExitLimitMonitorEquitiesPostMarket = "0 6 " + EquitiesMarketCloseHourUtc + CronAnyDayWeek; // 4:06:00 PM EST
        public const string OrderHistoryArchive = "0 20 " + EquitiesMarketCloseHourUtc + CronAnyDayWeek;               // 4:20:00 PM EST

#else // Live trigger times
        public const string TokenService = "0 */5 * * * *";                                                            // Every 5 min
        public const string ExitLimitMonitorEquitiesPreMarket = "0 15 "+ EquitiesMarketOpenHourUtc + CronAnyDayWeek;   // 9:15:00 AM EST
        public const string BarchartImportFutures = "0 30 " + FuturesTradingHourUtc + CronAnyDayWeek;                  // 1:30:00 PM EST
        public const string OrderMatrixFutures = "0 38 " + FuturesTradingHourUtc + CronAnyDayWeek;                     // 1:38:00 PM EST
        public const string TimedExitFutures = "0 43 " + FuturesTradingHourUtc + CronAnyDayWeek;                       // 1:43:00 PM EST
        public const string TradeCoordinatorFutures = "0 45 " + FuturesTradingHourUtc + CronAnyDayWeek;                // 1:45:00 PM EST
        public const string ExitLimitMonitorFutures = "0 50 " + FuturesTradingHourUtc + CronAnyDayWeek;                // 1:50:00 PM EST
        public const string BarchartImportEquities = "0 45 " + EquitiesTradingHourUtc + CronAnyDayWeek;                // 3:45:00 PM EST        
        public const string OrderMatrixEquities = "0 52 " + EquitiesTradingHourUtc + CronAnyDayWeek;                   // 3:52:00 PM EST        
        public const string TimedExitEquities = "0 56 " + EquitiesTradingHourUtc + CronAnyDayWeek;                     // 3:56:00 PM EST        
        public const string TradeCoordinatorEquities = "30 57 " + EquitiesTradingHourUtc + CronAnyDayWeek;             // 3:57:30 PM EST
        public const string ExitLimitMonitorEquitiesPostMarket = "0 5 " + EquitiesMarketCloseHourUtc + CronAnyDayWeek; // 4:05:00 PM EST
        public const string OrderHistoryArchive = "0 30 " + EquitiesMarketCloseHourUtc + CronAnyDayWeek;               // 4:30:00 PM EST
#endif
    }
}
