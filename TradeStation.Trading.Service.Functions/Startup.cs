using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using System;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Extensions;
using TradeStation.WebApi.Client.Handlers;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

[assembly: FunctionsStartup(typeof(TradeStation.Trading.Service.Functions.Startup))]

namespace TradeStation.Trading.Service.Functions
{
    public class Startup : FunctionsStartup
    {
        public override void Configure(IFunctionsHostBuilder builder)
        {
            builder.Services.AddLogging();

            builder.Services.Configure<TradeStationApiClientOptions>(options =>
            {
                options.AccountId = Environment.GetEnvironmentVariable("TradeStationApi:AccountId", EnvironmentVariableTarget.Process);
                options.ClientId = Environment.GetEnvironmentVariable("TradeStationApi:ClientId", EnvironmentVariableTarget.Process);
                options.ClientSecret = Environment.GetEnvironmentVariable("TradeStationApi:ClientSecret", EnvironmentVariableTarget.Process);
                options.TradeStationApiBaseUrl = Environment.GetEnvironmentVariable("TradeStationApi:BaseUrl", EnvironmentVariableTarget.Process);
                options.AuthRedirectUrl = Environment.GetEnvironmentVariable("TradeStationApi:AuthRedirectUrl", EnvironmentVariableTarget.Process);
            });

            var earningsCalendarApiBaseUrl = Environment.GetEnvironmentVariable("EarningsCalendarApi:BaseUrl", EnvironmentVariableTarget.Process);
            builder.Services.Configure<EarningsCalendarOptions>(options =>
            {
                options.ApiKey = Environment.GetEnvironmentVariable("EarningsCalendarApi:ApiKey", EnvironmentVariableTarget.Process);
                options.ApiBaseUrl = earningsCalendarApiBaseUrl;
            });

            var tokenStoreTableName = Environment.GetEnvironmentVariable("TokenStoreDb:TableName", EnvironmentVariableTarget.Process);
            builder.Services.Configure<TokenStoreDbOptions>(options =>
            {
                options.TableName = tokenStoreTableName;
                options.ConnectionString = Environment.GetEnvironmentVariable("TokenStoreDb:ConnectionString", EnvironmentVariableTarget.Process);
            });

            builder.Services.Configure<ConnectionStrings>(options =>
            {
                options.TradeStationDatabase = Environment.GetEnvironmentVariable("TradeStationDb:ConnectionString", EnvironmentVariableTarget.Process);
                options.LocalTradingDatabase = options.TradeStationDatabase;
            });

            builder.Services.Configure<AppInsightsOptions>(options =>
            {
                options.InstrumentationKey = Environment.GetEnvironmentVariable("ApplicationInsights:InstrumentationKey", EnvironmentVariableTarget.Process);
            });

            builder.Services.Configure<SystemOptions>(options =>
            {
                options.SendOrdersEnabled = bool.Parse(Environment.GetEnvironmentVariable("System:SendOrdersEnabled", EnvironmentVariableTarget.Process));
                options.EnforceLastFilledDate = bool.Parse(Environment.GetEnvironmentVariable("System:EnforceLastFilledDate", EnvironmentVariableTarget.Process));
                options.LogProvider = EnumEx.Parse<LogProviderType>(Environment.GetEnvironmentVariable("System:LogProvider", EnvironmentVariableTarget.Process), true);
                options.SendGridApiKey = Environment.GetEnvironmentVariable("System:SendGridApiKey", EnvironmentVariableTarget.Process);
                options.AlertEmailAddress = Environment.GetEnvironmentVariable("System:AlertEmailAddress", EnvironmentVariableTarget.Process);
            });

            builder.Services.Configure<TradeCoordinatorOptions>(options =>
            {
                options.Enabled = true;
                options.AllowedTradeType = EnumEx.Parse<TradeType>(Environment.GetEnvironmentVariable("TradeCoordinator:AllowedTradeType", EnvironmentVariableTarget.Process), true);
                options.FuturesPositionBudgetDollars = double.Parse(Environment.GetEnvironmentVariable("TradeCoordinator:FuturesPositionBudgetDollars", EnvironmentVariableTarget.Process));
                options.MaxBuyingPowerDollars = double.Parse(Environment.GetEnvironmentVariable("TradeCoordinator:MaxBuyingPowerDollars", EnvironmentVariableTarget.Process));
                options.OptionsUseAbsoluteClosestStrikePrice = bool.Parse(Environment.GetEnvironmentVariable("TradeCoordinator:OptionsUseAbsoluteClosestStrikePrice", EnvironmentVariableTarget.Process));
                options.PercentOfMaxBuyingPower = double.Parse(Environment.GetEnvironmentVariable("TradeCoordinator:PercentOfMaxBuyingPower", EnvironmentVariableTarget.Process));
                options.MaxOpportunityNumber = int.Parse(Environment.GetEnvironmentVariable("TradeCoordinator:MaxOpportunityNumber", EnvironmentVariableTarget.Process));
            });

            builder.Services.Configure<TimedExitOptions>(options =>
            {
                options.Enabled = true;

                if (double.TryParse(Environment.GetEnvironmentVariable("TimedExit:StopLimitMoveOffsetPercent", EnvironmentVariableTarget.Process), out double stopLimitMoveOffsetPercent))
                {
                    if (stopLimitMoveOffsetPercent > 0)
                    {
                        options.StopLimitMoveOffsetPercent = stopLimitMoveOffsetPercent;
                    }
                }
            });

            builder.Services.Configure<ExitLimitMonitorOptions>(options =>
            {
                options.Enabled = true;

                if (double.TryParse(Environment.GetEnvironmentVariable("ExitLimitMonitor:StopLimitMoveOffsetPercent", EnvironmentVariableTarget.Process), out double stopLimitMoveOffsetPercent))
                {
                    if (stopLimitMoveOffsetPercent > 0)
                    {
                        options.StopLimitMoveOffsetPercent = stopLimitMoveOffsetPercent;
                    }
                }
            });

            builder.Services.Configure<OrderHistoryArchiveOptions>(options =>
            {
                options.Enabled = true;

                if (int.TryParse(Environment.GetEnvironmentVariable("OrderHistoryArchive:BusinessDaysInPast", EnvironmentVariableTarget.Process), out int businessDaysInPast))
                {
                    options.BusinessDaysInPast = businessDaysInPast;
                }
                else
                {
                    options.BusinessDaysInPast = 1;
                }
            });

            builder.Services.Configure<BarChartImportOptions>(options =>
            {
                options.Enabled = true;
                options.Interval = int.Parse(Environment.GetEnvironmentVariable("BarChartImport:Interval", EnvironmentVariableTarget.Process));
                options.TimeUnit = EnumEx.Parse<TimeUnit>(Environment.GetEnvironmentVariable("BarChartImport:TimeUnit", EnvironmentVariableTarget.Process), true);
                options.DaysBack = int.Parse(Environment.GetEnvironmentVariable("BarChartImport:DaysBack", EnvironmentVariableTarget.Process));
                options.PurgePreviousData = bool.Parse(Environment.GetEnvironmentVariable("BarChartImport:PurgePreviousData", EnvironmentVariableTarget.Process));
            });

            if (!string.IsNullOrEmpty(tokenStoreTableName))
            {
                builder.Services.AddTransient<ITokenStore, TableTokenStore>();
            }
            else
            {
                builder.Services.AddTransient<ITokenStore, SqlTokenStore>();
            }

            builder.Services.AddTransient(provider => new HttpClientTimeoutHandler(TimeSpan.FromSeconds(10)));

            builder.Services.AddHttpClient<ITradeStationApiClient, TradeStationApiClient>(options =>
            {
                options.BaseAddress = new Uri(Environment.GetEnvironmentVariable("TradeStationApi:BaseUrl", EnvironmentVariableTarget.Process));
            }).ConfigureHttpMessageHandler(retryAttempts: 3, backoffDeltaMilliseconds: 500);

            builder.Services.AddHttpClient<IEarningsCalendarClient, EarningsCalendarClient>(options =>
            {
                options.BaseAddress = new Uri(earningsCalendarApiBaseUrl);
            }).ConfigureHttpMessageHandler(retryAttempts: 3, backoffDeltaMilliseconds: 500);
        }
    }
}
