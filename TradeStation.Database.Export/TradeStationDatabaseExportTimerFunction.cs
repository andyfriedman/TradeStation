using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.SqlServer.Dac;
using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;

namespace TradeStation.Database.Export
{
    public class TradeStationDatabaseExportTimerFunction
    {
#if DEBUG
        public const string FunctionTimerCronSchedule = "0 */1 * * * *";
#else
        public const string FunctionTimerCronSchedule = "0 0 7 * * *"; // 2:00AM EST
#endif

        [FunctionName(nameof(TradeStationDatabaseExportTimerFunction))]
        public async Task RunAsync([TimerTrigger(FunctionTimerCronSchedule)]TimerInfo myTimer, ILogger log)
        {
            var connectionString = Environment.GetEnvironmentVariable("TradeStationDb:ConnectionString", EnvironmentVariableTarget.Process);
            var databaseName = Environment.GetEnvironmentVariable("TradeStationDb:Name", EnvironmentVariableTarget.Process);
            var bacpacFileName = $"{databaseName}.{DateTime.Now.Day}.bacpac";

            log.LogInformation($"Starting export of {databaseName}...");

            using (var bacpacStream = new MemoryStream())
            {
                try
                {                                      
                    var dacService = new DacServices(connectionString);
                    dacService.ExportBacpac(bacpacStream, databaseName);
                }
                catch (Exception ex)
                {
                    log.LogError($"Error trying to export bacpac file: {ex.Message}");
                    throw;
                }

                try
                {                    
                    await UploadBacpacAsync(bacpacStream, bacpacFileName);
                }
                catch (Exception ex)
                {
                    log.LogError($"Error trying to upload bacpac file: {ex.Message}");
                    throw;
                }
            }

            log.LogInformation($"Successfully exported {bacpacFileName}");
        }

        private async Task UploadBacpacAsync(Stream bacpacStream, string bacpacFileName)
        {
            var baseUrl = Environment.GetEnvironmentVariable("MetaTechnical:FtpBaseUrl", EnvironmentVariableTarget.Process);
            var request = (FtpWebRequest)WebRequest.Create($"{baseUrl}/{bacpacFileName}");
            request.Method = WebRequestMethods.Ftp.UploadFile;

            var username = Environment.GetEnvironmentVariable("MetaTechnical:FtpUserName", EnvironmentVariableTarget.Process);
            var password = Environment.GetEnvironmentVariable("MetaTechnical:FtpPassword", EnvironmentVariableTarget.Process);
            request.Credentials = new NetworkCredential(username, password);
                        
            bacpacStream.Position = 0;
            request.ContentLength = bacpacStream.Length;

            // copy the contents to the ftp request stream
            using (var requestStream = request.GetRequestStream())
            {
                await bacpacStream.CopyToAsync(requestStream);
            }
        }
    }
}
