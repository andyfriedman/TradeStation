using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace Tradestation.WebApi.Site.Pages
{
    public class AuthModel : PageModel
    {
        private const string _TradeStationAuthUriTemplate = "{0}authorize/?redirect_uri={1}&client_id={2}&response_type=code";
        
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly ITokenStore _tokenStore;
        private readonly TradeStationApiClientOptions _tradeStationApiClientOptions;
        private readonly ILogger<AuthModel> _logger;
        
        public AuthModel(
            ITradeStationApiClient tradeStationApiClient,
            ITokenStore tokenStore,
            IOptions<TradeStationApiClientOptions> options,
            ILogger<AuthModel> logger)
        {
            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
            _tradeStationApiClientOptions = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IActionResult> OnGet()
        {
            var authCode = Request.Query["code"];
            var authToken = Request.Query["token"];

            if (!string.IsNullOrEmpty(authCode)) 
            {
                // user authenticated at TradeStation and returned, now use the authorization code to request an auth & refresh token
                var authResponse = await _tradeStationApiClient.AcquireTokenAsync(authCode);

                var authority = new Uri(_tradeStationApiClientOptions.TradeStationApiBaseUrl).Host;
                var tokenData = _tokenStore.CreateTokenData(
                    authority,
                    authResponse.UserId,
                    authResponse.AccessToken,
                    authResponse.RefreshToken,                    
                    DateTimeOffset.Now.AddSeconds(authResponse.ExpiresIn)
                );

                // save token data
                await _tokenStore.AddOrUpdateTokenAsync(tokenData);

                // redirect back to self with tokens
                return RedirectToPage(new { 
                    token = authResponse.AccessToken, 
                    refresh = authResponse.RefreshToken, 
                    userId = authResponse.UserId
                });               
            }
            else if (!string.IsNullOrEmpty(authToken))
            {
                // redirected back to self after acquiring tokens, auth workflow complete.
                ViewData["AuthToken"] = authToken;
                ViewData["RefreshToken"] = Request.Query["refresh"];
                ViewData["UserId"] = Request.Query["userId"];
                return Page();
            }
            else
            {
                // first time here, redirect to TradeStation login page to get back an authorization code
                return Redirect(
                    string.Format(_TradeStationAuthUriTemplate, 
                        _tradeStationApiClientOptions.TradeStationApiBaseUrl,
                        _tradeStationApiClientOptions.AuthRedirectUrl, 
                        _tradeStationApiClientOptions.ClientId));
            }            
        }
    }
}