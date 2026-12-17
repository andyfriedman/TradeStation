using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Threading;
using TradeStation.Trading.Service.Data.Repositories;
using TradeStation.Trading.Services;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Common.Threading;

namespace TradeStation.Trading.Service.Host
{
    public class TradingServiceHostBase : DynamicTimedMethod
    {
        public const int OrderFillDelayMs = 1000;

        protected readonly ITradeStationApiClient _tradeStationApiClient;   
        protected readonly SystemOptions _systemOptions;
        protected readonly TradeStationApiClientOptions _tradeStationApiOptions;
        protected readonly TradeCoordinatorOptions _tradeCoordinatorOptions;        
        protected readonly TradeCoordinatorRepository _tradeCoordinatorRepository;
        protected readonly ITokenService _tokenService;

        private readonly ILogger<TradingServiceBase> _logger;  

        public TradingServiceHostBase(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(DynamicTimedMethodType.DedicatedThreadAsync, cancellationToken)
        {
            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _tokenService = tokenService;
            _systemOptions = systemOptions?.Value ?? throw new ArgumentNullException(nameof(systemOptions));
            _tradeStationApiOptions = tradeStationApiOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tradeCoordinatorOptions = tradeCoordinatorOptions?.Value ?? throw new ArgumentNullException(nameof(_tradeCoordinatorOptions));
            _logger = loggerFactory?.CreateLogger<TradingServiceBase>() ?? throw new ArgumentNullException(nameof(loggerFactory));

            _tradeCoordinatorRepository = new TradeCoordinatorRepository(
                connectionStrings?.Value?.TradeStationDatabase ?? throw new ArgumentNullException(nameof(connectionStrings)),
                _tradeStationApiOptions,
                loggerFactory.CreateLogger<TradeCoordinatorRepository>());

            (_tokenService as TokenServiceHost).ExceptionRaised += (sender, args) => base.OnException(args.Exception);
        }

        protected override void OnStarting()
        {
            _logger.LogInformation($"[{this.Name.RemoveSpaces()}] Service starting...");
            base.OnStarting();
        }

        protected override void OnStopping()
        {
            _logger.LogInformation($"[{this.Name.RemoveSpaces()}] Service stopping...");
            base.OnStopping();
        }

        protected override void OnAbort(Exception ex)
        {
            _logger.LogError(ex, $"[{this.Name.RemoveSpaces()}] Aborted: {ex.Message}");
        }

        protected override void OnException(Exception ex)
        {
            _logger.LogError(ex, $"[{this.Name.RemoveSpaces()}] Error: {ex.Message}");
        }

        internal static bool IsWithinAnyStartWindow(List<TimeSpan> startTimes)
        {
            foreach (var startTime in startTimes)
            {
                if (IsWithinStartWindow(startTime))
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool IsWithinStartWindow(TimeSpan startTime)
        {
            var nowEST = DateTime.Now.ToEasternStandardTime();
            var holiday = nowEST.HolidayInfo();

            if (holiday.Date.HasValue)
            {
                if (holiday.Time.HasValue)
                {
                    const int MarketClosingHour = 16;
                    var hourDiff = MarketClosingHour - holiday.Time.Value.Hours;
                    startTime = new TimeSpan(startTime.Hours - hourDiff, startTime.Minutes, startTime.Seconds);
                }
                else
                {
                    return false;
                }
            }

            return (nowEST.DayOfWeek > DayOfWeek.Sunday && nowEST.DayOfWeek < DayOfWeek.Saturday) &&
                (nowEST.TimeOfDay.Hours == startTime.Hours && nowEST.TimeOfDay.Minutes == startTime.Minutes &&
                 nowEST.TimeOfDay.Seconds >= startTime.Seconds);
        }        
    }
}
