using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Config;
using TradeStation.WebApi.Data.TokenStore;
using Cmd = System.Console;

namespace TradeStation.WebApi.Auth.Console
{
    class Program
    {
        private const string _TradeStationAuthUriTemplate = "{0}authorize/?redirect_uri={1}&client_id={2}&response_type=code";

        private static ITradeStationApiClient _tradeStationApiClient;
        private static ITokenStore _tokenStore;
        private static ITokenService _tokenService;
        private static TradeStationApiClientOptions _tradeStationApiOptions;

        static async Task Main(string[] args)
        {
            InitializeServices();

            var tradeStationAuthUrl = string.Format(_TradeStationAuthUriTemplate,
                _tradeStationApiOptions.TradeStationApiBaseUrl,
                _tradeStationApiOptions.AuthRedirectUrl,
                _tradeStationApiOptions.ClientId);

            var liveOrSim = _tradeStationApiOptions.IsSimAccount ? "Sim" : "Live";
            Cmd.WriteLine($"TradeStation Authenticator ({liveOrSim})");
            Cmd.WriteLine("=================================");
            Cmd.Write("Press Enter to launch the TradeStation login page. ");
            Cmd.ReadLine();
            Process.Start(new ProcessStartInfo(tradeStationAuthUrl) { UseShellExecute = true });

            Cmd.WriteLine("\r\nWaiting for authorization code...");
            var authCode = await GetAuthorizationCodeAsync();

            if (!string.IsNullOrEmpty(authCode))
            {
                Cmd.WriteLine("\r\nAuthorization code received. Requesting auth token...");
                var authResponse = await _tradeStationApiClient.AcquireTokenAsync(authCode);

                var tokenData = _tokenStore.CreateTokenData(
                    new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host,
                    authResponse.UserId,
                    authResponse.AccessToken,
                    authResponse.RefreshToken,
                    DateTimeOffset.Now.AddSeconds(authResponse.ExpiresIn));

                await _tokenStore.AddOrUpdateTokenAsync(tokenData);

                Cmd.WriteLine($"\r\n{_tradeStationApiOptions.AccountId} successfully authenticated.");
                Cmd.WriteLine($"\r\nAuth token:\r\n{authResponse.AccessToken}");
                Cmd.WriteLine($"\r\nRefresh token:\r\n{authResponse.AccessToken}");
            }
            else
            {
                Cmd.WriteLine($"Could not retrieve auth code. {_tradeStationApiOptions.AccountId} not authenticated.");
            }          
        }

        private static async Task<string> GetAuthorizationCodeAsync()
        {
            using (var httpListener = new HttpListener())
            {
                // listen on this endpoint
                httpListener.Prefixes.Add(_tradeStationApiOptions.AuthRedirectUrl);
                httpListener.Start();                

                // wait for redirect from TradeStation with auth code
                var context = await httpListener.GetContextAsync();
                var authCode = context.Request.QueryString.Get("code");

                // create response
                var responseHtml = !string.IsNullOrEmpty(authCode) ?
                    $"<html><head><script>window.open('','_self').close();</script></head><body><h2>{_tradeStationApiOptions.AccountId} authenticated. You may close this window.</h2></body></html>" :
                    $"<html><head></head><body><h2>Error authenticating {_tradeStationApiOptions.AccountId}.</h2></body></html>";

                // send response
                var responseBytes = Encoding.UTF8.GetBytes(responseHtml);                
                context.Response.ContentLength64 = responseBytes.Length;             
                await context.Response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length);
                context.Response.OutputStream.Close();

                httpListener.Stop();
                return authCode;
            }
        }

        private static void InitializeServices()
        {
            var serviceProvider = ServiceBootstrapper.RegisterServices();

            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            _tradeStationApiOptions = tradeStationApiOptions.Value;

            _tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            _tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();            

            _tokenService = new TokenService(_tradeStationApiClient, tradeStationApiOptions, _tokenStore, loggerFactory);
        }
    }
}
