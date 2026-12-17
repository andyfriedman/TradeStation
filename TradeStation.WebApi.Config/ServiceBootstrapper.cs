using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Extensions;
using TradeStation.WebApi.Client.Handlers;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.WebApi.Config
{
    public static class ServiceBootstrapper
    {
        public static IServiceProvider RegisterServices(bool enableConsoleLogging = false)
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
#if DEBUG
                .AddJsonFile("appsettings.Debug.json", optional: false, reloadOnChange: false)
#else
                .AddJsonFile("appsettings.Release.json", optional: false, reloadOnChange: false)
#endif
                .Build();

            IServiceCollection services = new ServiceCollection();

            services.AddOptions();
            services.AddMemoryCache();
            services.AddSingleton(configuration);

            if (enableConsoleLogging)
            {
                services.AddLogging(configure => configure.AddConsole());
            }

            var appInsightsConfig = configuration.GetSection("ApplicationInsights");
            services.Configure<AppInsightsOptions>(appInsightsConfig);

            var connectionStrings = configuration.GetSection("ConnectionStrings");
            services.Configure<ConnectionStrings>(connectionStrings);

            var tokenStoreDbConfig = configuration.GetSection("TokenStoreDbOptions");
            services.Configure<TokenStoreDbOptions>(tokenStoreDbConfig);

            if (!string.IsNullOrEmpty(tokenStoreDbConfig.GetValue<string>("TableName")))
            {
                services.AddTransient<ITokenStore, TableTokenStore>();
            }
            else
            {
                services.AddTransient<ITokenStore, SqlTokenStore>();
            }

            var tradeStationApiConfig = configuration.GetSection("TradeStationApiSettings");
            services.Configure<TradeStationApiClientOptions>(tradeStationApiConfig);

            var earningsCalendarApiConfig = configuration.GetSection("EarningsCalendarSettings");
            services.Configure<EarningsCalendarOptions>(earningsCalendarApiConfig);

            var tradeCoordinatorConfig = configuration.GetSection("TradeCoordinatorSettings");
            services.Configure<TradeCoordinatorOptions>(tradeCoordinatorConfig);

            var timedExitConfig = configuration.GetSection("TimedExitSettings");
            services.Configure<TimedExitOptions>(timedExitConfig);

            var barChartImportConfig = configuration.GetSection("BarChartImportSettings");
            services.Configure<BarChartImportOptions>(barChartImportConfig);

            var orderMatrixConfig = configuration.GetSection("OrderMatrixSettings");
            services.Configure<OrderMatrixOptions>(orderMatrixConfig);

            var exitLimitMonitorConfig = configuration.GetSection("ExitLimitMonitorSettings");
            services.Configure<ExitLimitMonitorOptions>(exitLimitMonitorConfig);

            var orderHistoryArchiveConfig = configuration.GetSection("OrderHistoryArchiveSettings");
            services.Configure<OrderHistoryArchiveOptions>(orderHistoryArchiveConfig);

            var systemConfig = configuration.GetSection("SystemSettings");
            services.Configure<SystemOptions>(systemConfig);

            services.AddTransient(provider => new HttpClientTimeoutHandler(TimeSpan.FromSeconds(10)));

            services.AddHttpClient<ITradeStationApiClient, TradeStationApiClient>(options =>
            {
                options.BaseAddress = new Uri(tradeStationApiConfig.GetValue<string>("TradeStationApiBaseUrl"));
            }).ConfigureHttpMessageHandler(retryAttempts: 3, backoffDeltaMilliseconds: 500);

            services.AddHttpClient<IEarningsCalendarClient, EarningsCalendarClient>(options =>
            {
                options.BaseAddress = new Uri(earningsCalendarApiConfig.GetValue<string>("ApiBaseUrl"));
            }).ConfigureHttpMessageHandler(retryAttempts: 3, backoffDeltaMilliseconds: 500);

            return services.BuildServiceProvider();
        }
    }
}
