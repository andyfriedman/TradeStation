using HtmlAgilityPack;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Threading.Tasks;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Repositories;

namespace TradeStation.TradeManager.Service.Functions
{
    public class FearGreedIndexMonitorFunction
    {
#if DEBUG
        private const string CronSchedule = "0 */1 * * * *";
#else
        private const string CronSchedule = "0 30 13 * * *"; // 8:30AM EST
#endif

        private readonly ChartZoneRepository _chartZoneRepository;

        public FearGreedIndexMonitorFunction(
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory)
        {
            _chartZoneRepository = new ChartZoneRepository(connectionStrings?.Value.TradeStationDatabase,
                tradeStationApiOptions?.Value, loggerFactory.CreateLogger<ChartZoneRepository>());
        }

        [FunctionName(nameof(FearGreedIndexMonitorFunction))]
        public async Task RunAsync([TimerTrigger(CronSchedule)]TimerInfo myTimer, ILogger log)
        {
            if (IsWeekendOrFullHoliday())
            {
                return;
            }

            log.LogInformation($"{nameof(FearGreedIndexMonitorFunction)} executed at: {DateTime.Now}");

            var fearGreedIndex = await GetFearGreedIndexAsync();

            var fearAndGreedClimate = string.Empty;
            if (fearGreedIndex >= 80)
            {
                fearAndGreedClimate = "Extreme greed";
            }
            else if (fearGreedIndex >= 70)
            {
                fearAndGreedClimate = "Greed";
            }
            else if (fearGreedIndex <= 20)
            {
                fearAndGreedClimate = "Extreme fear";
            }
            else if (fearGreedIndex <= 30)
            {
                fearAndGreedClimate = "Fear";
            }

            const int maxRetries = 3;
            for (var attempts = 1; attempts <= maxRetries; attempts++)
            {
                try
                {
                    await _chartZoneRepository.AddFearGreedIndexAsync(fearGreedIndex);
                    break;
                }
                catch (Exception ex)
                {
                    var retrying = attempts < maxRetries ? ". Retrying..." : string.Empty;
                    log.LogError(ex, $"{ex.Message}{retrying}");
                    await Task.Delay(1000);
                }
            }

            var logMessage = $"Fear & greed index: {fearGreedIndex}";
            if (!string.IsNullOrEmpty(fearAndGreedClimate))
            {
                SendAlert("Fear & Greed Alert", $"{fearAndGreedClimate} ({fearGreedIndex})");
                logMessage += $" ({fearAndGreedClimate})";
            }

            log.LogInformation(logMessage);
        }

        private async Task<int> GetFearGreedIndexAsync()
        {
            int fearAndGreedIndex = 0;
            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync("https://money.cnn.com/data/fear-and-greed/");
                if (response.IsSuccessStatusCode)
                {
                    var html = await response.Content.ReadAsStringAsync();
                    var htmlDoc = new HtmlDocument();
                    htmlDoc.LoadHtml(html);

                    var needleChartDiv = htmlDoc.DocumentNode.SelectNodes("//div[@id='needleChart']").FirstOrDefault();
                    if (needleChartDiv is null)
                    {
                        throw new Exception("<div> element with id \"needleChart\" not found");
                    }

                    // get the div's child <ul> and its child <li>
                    var fearAndGreedElem = needleChartDiv.FirstChild?.FirstChild;
                    if (fearAndGreedElem is null)
                    {
                        throw new Exception("Fear & Greed <li> element not found in \"needleChart\" <div> element");
                    }

                    // parse the index from the display text                    
                    var fearAndGreedContent = fearAndGreedElem.InnerText;
                    var fearAndGreedIndexText = fearAndGreedContent.ExtractBetween("Now: ", " (");
                    
                    if (string.IsNullOrEmpty(fearAndGreedIndexText))
                    {
                        throw new Exception($"Unable to parse Fear & Greed index from inner text: {fearAndGreedContent}");
                    }
                    
                    fearAndGreedIndex = int.Parse(fearAndGreedIndexText);
                }
            }

            return fearAndGreedIndex;
        }

        private void SendAlert(string subject, string message)
        {
            var smtpClient = new SmtpClient()
            {
                Host = "smtp.sendgrid.net",
                Port = 587,
                EnableSsl = true,
                Credentials = new NetworkCredential("REDACTED", "REDACTED")
            };

            smtpClient.Send("REDACTED@example.com", "REDACTED@example.com", subject, message);
        }

        private static bool IsWeekendOrFullHoliday()
        {
            if (Debugger.IsAttached)
            {
                return false;
            }

            var nowEST = DateTime.Now.ToEasternStandardTime();
            var holiday = nowEST.HolidayInfo();
            var fullHoliday = holiday.Date.HasValue && !holiday.Time.HasValue;

            return fullHoliday ||
                nowEST.DayOfWeek == DayOfWeek.Saturday || nowEST.DayOfWeek == DayOfWeek.Sunday;
        }
    }
}
