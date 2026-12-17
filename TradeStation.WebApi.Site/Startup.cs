using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Polly;
using Polly.Extensions.Http;
using System;
using System.Net;
using System.Net.Http;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace Tradestation.WebApi.Site
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddRazorPages();
            services.AddMemoryCache();

            var tokenStoreDbConfig = Configuration.GetSection("TradeStationTokenDbSettings");
            services.Configure<TokenStoreDbOptions>(tokenStoreDbConfig);

            if (!string.IsNullOrEmpty(tokenStoreDbConfig.GetValue<string>("TableName")))
            {
                services.AddTransient<ITokenStore, TableTokenStore>();
            }
            else
            {
                services.AddTransient<ITokenStore, SqlTokenStore>();
            }

            var tradeStationApiConfig = Configuration.GetSection("TradeStationApiSettings");
            services.Configure<TradeStationApiClientOptions>(tradeStationApiConfig);           

            services.AddHttpClient<ITradeStationApiClient, TradeStationApiClient>(options =>
            {
                options.BaseAddress = new Uri(tradeStationApiConfig.GetValue<string>("TradeStationApiBaseUrl"));
            }).SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler(
                    GetRetryPolicy(3, 500));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRazorPages();
            });
        }

        private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int maxRetryAttempts, int exponentialBackoffDeltaMilliseconds)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(resp => resp.StatusCode == HttpStatusCode.NotFound)
                .WaitAndRetryAsync(maxRetryAttempts, retryAttempt =>
                    TimeSpan.FromMilliseconds(Math.Pow(exponentialBackoffDeltaMilliseconds, retryAttempt)));
        }
    }
}
