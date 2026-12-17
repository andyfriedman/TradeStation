using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using System;
using System.Net;
using System.Net.Http;
using TradeStation.WebApi.Client.Handlers;

namespace TradeStation.WebApi.Client.Extensions
{
    public static class HttpClientBuilderExtensions
    {
        public static IHttpClientBuilder ConfigureHttpMessageHandler(this IHttpClientBuilder httpClientBuilder, 
            int retryAttempts, int backoffDeltaMilliseconds)
        {
            return httpClientBuilder.AddHttpMessageHandler<HttpClientTimeoutHandler>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler(GetRetryPolicy(retryAttempts, backoffDeltaMilliseconds));
        }

        private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int maxRetryAttempts, int backoffDeltaMilliseconds)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(resp => resp.StatusCode == HttpStatusCode.NotFound)
                .WaitAndRetryAsync(maxRetryAttempts, retryAttempt =>
                    TimeSpan.FromMilliseconds(backoffDeltaMilliseconds * retryAttempt));
        }
    }
}
