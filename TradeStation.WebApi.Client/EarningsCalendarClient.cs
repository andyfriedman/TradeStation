using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using TradeStation.WebApi.Common.Models;
using TradeStation.WebApi.Common.Options;

namespace TradeStation.WebApi.Client
{
    public class EarningsCalendarClient : IEarningsCalendarClient
    {
        private readonly HttpClient _httpClient;
        private readonly EarningsCalendarOptions _earningsCalendarOptions;
        private readonly ILogger<EarningsCalendarClient> _logger;

        public EarningsCalendarClient(
            HttpClient httpClient,
            IOptions<EarningsCalendarOptions> earningsCalendarOptions,
            ILogger<EarningsCalendarClient> logger)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _earningsCalendarOptions = earningsCalendarOptions?.Value ?? throw new ArgumentNullException(nameof(earningsCalendarOptions));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IReadOnlyCollection<EarningsCalendar>> GetEarningsCalendarsAsync(DateTime earningsStartDate, DateTime earningsEndDate)
        {
            var startDateFormat = string.Format("{0:00}-{1:00}-{2:00}", earningsStartDate.Year, earningsStartDate.Month, earningsStartDate.Day);
            var endDateFormat = string.Format("{0:00}-{1:00}-{2:00}", earningsEndDate.Year, earningsEndDate.Month, earningsEndDate.Day);
            var requestUri = $"calendar/earnings?from={startDateFormat}&to={endDateFormat}&token={_earningsCalendarOptions.ApiKey}";
         
            var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                _logger.LogError($"GetEarningsCalendarsAsync: Error trying to get earnings calendars from {earningsStartDate.ToShortDateString()} to {earningsEndDate.ToShortDateString()}: {errorJson}");
                return null;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            _logger.LogDebug(responseJson);

            var earningsCalendarCollection = JsonConvert.DeserializeObject<EarningsCalendarCollection>(responseJson);
            return earningsCalendarCollection.EarningsCalendars.AsReadOnly();
        }
    }
}
