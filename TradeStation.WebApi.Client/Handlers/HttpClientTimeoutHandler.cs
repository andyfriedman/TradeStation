using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Client.Extensions;
using TradeStation.WebApi.Common.Extensions;

namespace TradeStation.WebApi.Client.Handlers
{
    public class HttpClientTimeoutHandler : DelegatingHandler
    {
        public TimeSpan DefaultTimeout { get; set; }

        public HttpClientTimeoutHandler()
        {
            DefaultTimeout = Timeout.InfiniteTimeSpan;
        }

        public HttpClientTimeoutHandler(TimeSpan defaultTimeout)
        {
            DefaultTimeout = defaultTimeout;
        }

        protected async override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // override HttpClient.Timeout by creating our own expiring cancellation token,
            // then we can handle timeout exceptions explicitely instead of the standard TaskCanceledException
            using (var cts = GetCancellationTokenSource(request, cancellationToken))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    throw new TaskCanceledException($"Task canceled from {nameof(HttpClientTimeoutHandler)}");
                }

                try
                {
                    return await base.SendAsync(request, cts?.Token ?? cancellationToken);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new TimeoutException($"Request timed out: {request.RequestUri.AbsoluteUri.RedactAccessToken()}");
                }
                catch (TaskCanceledException tce)
                {
                    throw new TaskCanceledException($"Rethrown from {nameof(HttpClientTimeoutHandler)}: {tce.Message}", tce);
                }
            }
        }

        private CancellationTokenSource GetCancellationTokenSource(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var timeout = request.GetTimeout() ?? DefaultTimeout;
            if (timeout == Timeout.InfiniteTimeSpan)
            {
                // no need to create a CTS if there's no timeout
                return null;
            }
            else
            {
                var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(timeout);
                return cts;
            }
        }
    }
}
