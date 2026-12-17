using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using TradeStation.Logging;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Functions.Functions
{
    public class TradeCoordinatorFunctionBase
    {
        protected readonly ITradeStationApiClient _tradeStationApiClient;
        protected readonly ITokenService _tokenService;
        protected readonly SystemOptions _systemOptions;
        protected readonly TradeStationApiClientOptions _tradeStationApiOptions;
        protected readonly TradeCoordinatorOptions _tradeCoordinatorOptions;
        protected readonly ILoggerFactory _loggerFactory;
        protected readonly ILogger _logger;

        private readonly string _functionAppName;

        public TradeCoordinatorFunctionBase(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<ConnectionStrings> connectionStrings,
            IOptions<AppInsightsOptions> appInsightsOptions,
            ILoggerFactory loggerFactory,
            Type functionAppType)
        {            
            if (string.IsNullOrEmpty(tradeStationApiOptions?.Value?.AccountId))
            {
                throw new ArgumentNullException(nameof(TradeStationApiClientOptions.AccountId));
            }
            if (string.IsNullOrEmpty(tradeStationApiOptions?.Value?.ClientId))
            {
                throw new ArgumentNullException(nameof(TradeStationApiClientOptions.ClientId));
            }
            if (string.IsNullOrEmpty(tradeStationApiOptions?.Value?.ClientSecret))
            {
                throw new ArgumentNullException(nameof(TradeStationApiClientOptions.ClientSecret));
            }
            if (string.IsNullOrEmpty(connectionStrings?.Value?.TradeStationDatabase))
            {
                throw new ArgumentNullException(nameof(ConnectionStrings.TradeStationDatabase));
            }
            if (string.IsNullOrEmpty(connectionStrings?.Value?.LocalTradingDatabase))
            {
                throw new ArgumentNullException(nameof(ConnectionStrings.LocalTradingDatabase));
            }

            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _tradeStationApiOptions = tradeStationApiOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tradeCoordinatorOptions = tradeCoordinatorOptions?.Value ?? throw new ArgumentNullException(nameof(tradeCoordinatorOptions));
            _systemOptions = systemOptions?.Value ?? throw new ArgumentNullException(nameof(systemOptions));
            _functionAppName = functionAppType.Name;

            // configure logger factory
            var accountType = _tradeStationApiOptions.IsSimAccount ? "Sim" : "Live";
            switch (_systemOptions.LogProvider)
            {
                case LogProviderType.AppInsights:                  
                    var properties = new Dictionary<string, string>()
                    {
                        { "ClientId", _tradeStationApiOptions.AccountId },
                        { "FunctionApp", _tradeStationApiOptions.IsSimAccount ? $"{_functionAppName}-Sim" : _functionAppName },
                        { "Account", accountType }
                    };
                    _loggerFactory = new AppInsightsLoggerFactory(appInsightsOptions.Value.InstrumentationKey, loggerFactory, properties);
                    break;

                case LogProviderType.SqlDb:
                    _loggerFactory = new SqlLoggerFactory(connectionStrings.Value.TradeStationDatabase,
                        loggerFactory, _tradeStationApiOptions.AccountId, accountType);
                    break;

                default:
                    _loggerFactory = loggerFactory;
                    break;
            }

            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, tokenStore, _loggerFactory);            
            _logger = _loggerFactory.CreateLogger(functionAppType);
        }

        protected void SendFailureAlert(string message)
        {
            var sim = _tradeStationApiOptions.IsSimAccount ? " Sim" : string.Empty;
            var subject = $"{_functionAppName} ({_tradeStationApiOptions.AccountId}{sim}) Failed";
            _logger.LogCritical($"[{_functionAppName}] {subject}: {message}");

            SendAlert(_systemOptions.AlertEmailAddress, subject, message);
            if (!_tradeStationApiOptions.IsSimAccount && IsWithinTradingHours(true))
            {
                // only text for live account and only during market hours
               // SendAlert("REDACTED@example.com", subject, message);
            }
        }

        protected void SendAlert(string to, string subject, string message)
        {
            try
            {
                var smtpClient = new SmtpClient()
                {
                    Host = "smtp.sendgrid.net",
                    Port = 587,
                    EnableSsl = true,
                    Credentials = new NetworkCredential("apikey", _systemOptions.SendGridApiKey)
                };

                smtpClient.Send("REDACTED@example.com", to, subject, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[{_functionAppName}] Failed to send alert message: {ex.Message}");
            }
        }

        internal static bool IsWeekendOrAnyHoliday()
        {
            return IsWeekend() || IsWeekendOrFullHoliday() || IsWeekendOrPartialHoliday();
        }

        internal static bool IsWeekendOrPartialHoliday()
        {
            if (Debugger.IsAttached)
            {
                return false;
            }

            var nowEST = DateTime.Now.ToEasternStandardTime();
            var holiday = nowEST.HolidayInfo();

            return (holiday.Date.HasValue && holiday.Time.HasValue) || IsWeekend();
        }

        internal static bool IsWeekendOrFullHoliday()
        {
            if (Debugger.IsAttached)
            {
                return false;
            }

            var nowEST = DateTime.Now.ToEasternStandardTime();
            var holiday = nowEST.HolidayInfo();

            return (holiday.Date.HasValue && !holiday.Time.HasValue) || IsWeekend();
        }

        internal static bool IsWeekend()
        {
            if (Debugger.IsAttached)
            {
                return false;
            }

            var nowEST = DateTime.Now.ToEasternStandardTime();
            return nowEST.DayOfWeek == DayOfWeek.Saturday || nowEST.DayOfWeek == DayOfWeek.Sunday;
        }

        internal static bool IsWithinTradingHours(bool includePrePostMarket = false)
        {
            return DateTime.Now.WithinTradingHours(includePrePostMarket) || Debugger.IsAttached;
        }
    }
}
