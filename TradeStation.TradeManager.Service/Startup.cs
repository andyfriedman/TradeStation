using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using System;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Extensions;
using TradeStation.WebApi.Client.Handlers;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.TokenStore;

[assembly: FunctionsStartup(typeof(TradeStation.TradeManager.Service.Startup))]

namespace TradeStation.TradeManager.Service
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
            });

            builder.Services.Configure<AppInsightsOptions>(options =>
            {
                options.InstrumentationKey = Environment.GetEnvironmentVariable("ApplicationInsights:InstrumentationKey", EnvironmentVariableTarget.Process);
            });

            builder.Services.Configure<TradeManagerOptions>(options =>
            {
                options.MinRewardRiskRatio = double.Parse(Environment.GetEnvironmentVariable("TradeManager:MinRewardRiskRatio", EnvironmentVariableTarget.Process));
                options.RiskToleranceDollars = double.Parse(Environment.GetEnvironmentVariable("TradeManager:RiskToleranceDollars", EnvironmentVariableTarget.Process));
                options.MaxBuyingPowerDollars = double.Parse(Environment.GetEnvironmentVariable("TradeManager:MaxBuyingPowerDollars", EnvironmentVariableTarget.Process));
                options.PercentOfMaxBuyingPower = double.Parse(Environment.GetEnvironmentVariable("TradeManager:PercentOfMaxBuyingPower", EnvironmentVariableTarget.Process));
                options.StopMarketPercentATR = double.Parse(Environment.GetEnvironmentVariable("TradeManager:StopMarketPercentATR", EnvironmentVariableTarget.Process));
                options.EarningsLookAheadDays = int.Parse(Environment.GetEnvironmentVariable("TradeManager:EarningsLookAheadDays", EnvironmentVariableTarget.Process));
                options.AlertsToAddress = Environment.GetEnvironmentVariable("TradeManager:AlertsToAddress", EnvironmentVariableTarget.Process);
                options.AlertsFromAddress = Environment.GetEnvironmentVariable("TradeManager:AlertsFromAddress", EnvironmentVariableTarget.Process);
                options.SendGridApiKey = Environment.GetEnvironmentVariable("TradeManager:SendGridApiKey", EnvironmentVariableTarget.Process);
                options.SendOrderAlerts = bool.Parse(Environment.GetEnvironmentVariable("TradeManager:SendOrderAlerts", EnvironmentVariableTarget.Process));
                options.SendZoneAlerts = bool.Parse(Environment.GetEnvironmentVariable("TradeManager:SendZoneAlerts", EnvironmentVariableTarget.Process));
                options.ClosePositionAtMinimumProfit = bool.Parse(Environment.GetEnvironmentVariable("TradeManager:ClosePositionAtMinimumProfit", EnvironmentVariableTarget.Process));
                options.TradeOrdersEnabled = bool.Parse(Environment.GetEnvironmentVariable("TradeManager:TradeOrdersEnabled", EnvironmentVariableTarget.Process));

                if (double.TryParse(Environment.GetEnvironmentVariable("TradeManager:TrailingStopPercentATR", EnvironmentVariableTarget.Process), out double trailingStopPercentATR))
                {
                    if (trailingStopPercentATR > 0)
                    {
                        options.TrailingStopPercentATR = trailingStopPercentATR;
                    }
                }

                if (int.TryParse(Environment.GetEnvironmentVariable("TradeManager:GTDExpirationDays", EnvironmentVariableTarget.Process), out int gtdExpirationDays))
                {
                    if (gtdExpirationDays > 0)
                    {
                        options.GTDExpirationDays = gtdExpirationDays;
                    }
                }

                if (int.TryParse(Environment.GetEnvironmentVariable("TradeManager:ShowOnlyQuantity", EnvironmentVariableTarget.Process), out int showOnlyQuantity))
                {
                    if (showOnlyQuantity > 0)
                    {
                        options.ShowOnlyQuantity = showOnlyQuantity;
                    }
                }

                if (double.TryParse(Environment.GetEnvironmentVariable("TradeManager:MinimumLongProfitDollars", EnvironmentVariableTarget.Process), out double minimumLongProfitDollars))
                {
                    if (minimumLongProfitDollars > 0)
                    {
                        options.MinimumLongProfitDollars = minimumLongProfitDollars;
                    }
                }

                if (double.TryParse(Environment.GetEnvironmentVariable("TradeManager:MinimumShortProfitDollars", EnvironmentVariableTarget.Process), out double minimumShortProfitDollars))
                {
                    if (minimumShortProfitDollars > 0)
                    {
                        options.MinimumShortProfitDollars = minimumShortProfitDollars;
                    }
                }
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
