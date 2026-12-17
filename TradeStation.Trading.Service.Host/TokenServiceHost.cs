using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Common.Threading;
using TradeStation.WebApi.Data.Entities;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Host
{
    public class TokenServiceHost : DynamicTimedMethod, ITokenService
    {
        private readonly ITradeStationApiClient _tradeStationApiClient;
        private readonly TradeStationApiClientOptions _tradeStationApiOptions;
        private readonly ITokenStore _tokenStore;
        private readonly ILogger<TokenServiceHost> _logger;
        private readonly CancellationToken _cancellationToken;

        private ITokenData _tokenData;

        private static readonly object _SyncLock = new object();
        private ManualResetEventSlim _mre;

        public TokenServiceHost(
            ITradeStationApiClient tradeStationApiClient,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            ITokenStore tokenStore,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(DynamicTimedMethodType.DedicatedThreadAsync, cancellationToken)
        {
            _tradeStationApiClient = tradeStationApiClient ?? throw new ArgumentNullException(nameof(tradeStationApiClient));
            _tradeStationApiOptions = tradeStationApiOptions?.Value ?? throw new ArgumentNullException(nameof(tradeStationApiOptions));
            _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
            _logger = loggerFactory?.CreateLogger<TokenServiceHost>() ?? throw new ArgumentNullException(nameof(loggerFactory));
            _cancellationToken = cancellationToken;

            this.Name = "Token Service";
            this.ExceptionThrownWaitTime = TimeSpan.FromMinutes(1);
            this.WorkerThreadWaitTime = TimeSpan.FromMinutes(5);
            this.ShutdownWaitTime = TimeSpan.FromMinutes(1);
        }

        protected override void OnStarting()
        {
            _logger.LogInformation($"[{nameof(TokenServiceHost)}] Service starting...");
            _mre = new ManualResetEventSlim();
            base.OnStarting();
        }

        protected override void OnStopping()
        {
            try
            {
                _logger.LogInformation($"[{nameof(TokenServiceHost)}] Service stopping...");                
            }
            finally
            {
                _mre.Dispose();
                base.OnStopping();
            }
        }

        protected override void OnAbort(Exception ex)
        {
            _logger.LogError(ex, $"[{nameof(TokenServiceHost)}] Abort: {ex.Message}");
        }

        protected override void OnException(Exception ex)
        {
            _logger.LogError(ex, $"[{nameof(TokenServiceHost)}] Error: {ex.Message}");
        }

        public async Task<ITokenData> GetAuthTokenAsync()
        {            
            _mre.Wait(TimeSpan.FromMinutes(1), _cancellationToken);
            await Task.Delay(0);
            return _tokenData;
        }

        public async Task<ITokenData> RefreshTokenAsync(string refreshToken)
        {
            var authority = new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host;
            var authResponse = await _tradeStationApiClient.RefreshTokenAsync(refreshToken);

            var tokenData = _tokenStore.CreateTokenData(
                authority,
                authResponse.UserId,
                authResponse.AccessToken,
                authResponse.RefreshToken,
                DateTimeOffset.Now.AddSeconds(authResponse.ExpiresIn));

            await _tokenStore.AddOrUpdateTokenAsync(tokenData);
            return tokenData;
        }

        public override async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            const int maxAttempts = 3;
            int attempt;

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogInformation($"[{nameof(TokenServiceHost)}] Task cancellation requested...");
                    return;
                }

                try
                {
                    ITokenData tokenData = null;
                    var authority = new Uri(_tradeStationApiOptions.TradeStationApiBaseUrl).Host;

                    if (_tokenData is null) // will always be null on startup
                    {
                        _logger.LogInformation($"[{nameof(TokenServiceHost)}] Refreshing auth token for {_tradeStationApiOptions.AccountId}...");
                        tokenData = await _tokenStore.GetTokenAsync(authority, _tradeStationApiOptions.AccountId);
                        if (tokenData is null)
                        {
                            throw new AuthenticationException($"[{nameof(TokenServiceHost)}] No token exists for {_tradeStationApiOptions.AccountId} in the token store");
                        }
                        tokenData = await RefreshTokenAsync(tokenData.RefreshToken);
                    }
                    else
                    {
                        tokenData = await RefreshTokenAsync(_tokenData.RefreshToken);
                    }

                    _logger.LogInformation($"[{nameof(TokenServiceHost)}] Auth token refreshed for {_tradeStationApiOptions.AccountId} {DateTime.Now}");       
                    
                    lock (_SyncLock)
                    {
                        _tokenData = tokenData;
                    }
                    _mre.Set();
                    break;
                }
                catch (AuthenticationException aex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogWarning($"[{nameof(TokenServiceHost)}] Authentication error: {aex.Message}{retrying}", aex);
                    lock (_SyncLock)
                    {
                        _tokenData = null;
                    }
                    base.OnException(aex);
                }
                catch (TimeoutException tex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tex, $"[{nameof(TokenServiceHost)}] {tex.Message}{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(tce, $"[{nameof(TokenServiceHost)}] {tce.Message}{retrying}");
                }
                catch (Exception ex)
                {
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(TokenServiceHost)}] Error: {ex.Message}{retrying}");
                    base.OnException(ex);
                }

                if (attempt < maxAttempts)
                {
                    await Task.Delay(500);
                }
            }
        }        
    }
}