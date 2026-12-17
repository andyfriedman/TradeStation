using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Models;

namespace TradeStation.Trading.Services
{
    public class EarningsCalendarService
    {
        private static IEarningsCalendarClient _earningsCalendarClient;
        private readonly ILogger<EarningsCalendarService> _logger;

        public EarningsCalendarService(
            IEarningsCalendarClient earningsCalendarClient,
            ILoggerFactory loggerFactory)
        {
            _earningsCalendarClient = earningsCalendarClient ?? throw new ArgumentNullException(nameof(earningsCalendarClient));
            _logger = loggerFactory?.CreateLogger<EarningsCalendarService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public async Task<IEnumerable<EarningsCalendar>> GetEarningsCalendarsAsync(DateTime startDate, DateTime endDate)
        {
            const int maxAttempts = 3;
            int attempt;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    return await _earningsCalendarClient.GetEarningsCalendarsAsync(startDate, endDate);
                }
                catch (NullReferenceException nre)
                {
                    _logger.LogError(nre, $"[{nameof(EarningsCalendarService)}] Unexpected response trying to get earnings calendars from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}");
                    continue;
                }
                catch (TimeoutException tex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                    _logger.LogError(tex, $"[{nameof(EarningsCalendarService)}] {message} while trying to get earnings calendars from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                    _logger.LogError(tce, $"[{nameof(EarningsCalendarService)}] {message} while trying to get earnings calendars from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}{retrying}");
                }
                catch (JsonSerializationException jse)
                {
                    _logger.LogError(jse, $"[{nameof(EarningsCalendarService)}] Error trying to parse earnings calendars response: {jse.Message}");
                    break;
                }
                catch (Exception ex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(EarningsCalendarService)}] Error trying to get earnings calendars from {startDate.ToShortDateString()} to {endDate.ToShortDateString()}: {ex.Message}{retrying}");
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(500);
                }
            }

            return null;
        }
    }
}
