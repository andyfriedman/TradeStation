using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Security.Authentication;
using System.Threading;
using Topshelf;
using Topshelf.Runtime;
using TradeStation.Logging;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Config;
using TradeStation.WebApi.Data.TokenStore;

namespace TradeStation.Trading.Service.Host
{
    class Program
    {
        private static ILogger<Program> _logger;

        static void Main(string[] args)
        {
            var serviceProvider = ServiceBootstrapper.RegisterServices(enableConsoleLogging: true);

            var tradeStationApiClient = serviceProvider.GetRequiredService<ITradeStationApiClient>();
            var earningsCalendarClient = serviceProvider.GetRequiredService<IEarningsCalendarClient>();
            var tokenStore = serviceProvider.GetRequiredService<ITokenStore>();
            var tradeStationApiOptions = serviceProvider.GetRequiredService<IOptions<TradeStationApiClientOptions>>();
            var tradeCoordinatorOptions = serviceProvider.GetRequiredService<IOptions<TradeCoordinatorOptions>>();
            var barChartImportOptions = serviceProvider.GetRequiredService<IOptions<BarChartImportOptions>>();
            var timedExitOptions = serviceProvider.GetRequiredService<IOptions<TimedExitOptions>>();
            var orderMatrixOptions = serviceProvider.GetRequiredService<IOptions<OrderMatrixOptions>>();
            var exitLimitMonitorOptions = serviceProvider.GetRequiredService<IOptions<ExitLimitMonitorOptions>>();
            var orderHistoryArchiveOptions = serviceProvider.GetRequiredService<IOptions<OrderHistoryArchiveOptions>>();
            var appInsightsOptions = serviceProvider.GetRequiredService<IOptions<AppInsightsOptions>>();            
            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStrings>>();
            var systemOptions = serviceProvider.GetRequiredService<IOptions<SystemOptions>>();
            var cancellationTokenSource = new CancellationTokenSource();

            // run the entire system at staggered times
            if (systemOptions.Value.DebugRunOnce)
            {
                var nowEST = DateTime.Now.ToEasternStandardTime();

                barChartImportOptions.Value.ImportTimes.Clear();
                barChartImportOptions.Value.ImportTimes.Add(nowEST.AddSeconds(15).TimeOfDay);

                orderMatrixOptions.Value.StartTimes.Clear();
                orderMatrixOptions.Value.StartTimes.Add(barChartImportOptions.Value.ImportTimes.First().Add(TimeSpan.FromMinutes(2)));

                switch (systemOptions.Value.DefaultAssetType)
                {
                    case TradeAssetType.None:
                    case TradeAssetType.Equity:                    
                        timedExitOptions.Value.StartTimeEquities = orderMatrixOptions.Value.StartTimes.First().Add(TimeSpan.FromMinutes(3));
                        tradeCoordinatorOptions.Value.StartTimeEquities = timedExitOptions.Value.StartTimeEquities.Value.Add(TimeSpan.FromMinutes(1));
                        break;

                    case TradeAssetType.Future:               
                        timedExitOptions.Value.StartTimeFutures = orderMatrixOptions.Value.StartTimes.First().Add(TimeSpan.FromMinutes(3));
                        tradeCoordinatorOptions.Value.StartTimeFutures = timedExitOptions.Value.StartTimeFutures.Value.Add(TimeSpan.FromMinutes(1));
                        break;
                }                
            }

            TestSqlConnections(connectionStrings.Value);          

            // configure logger
            ILoggerFactory loggerFactory;
            var accountType = tradeStationApiOptions.Value.IsSimAccount ? "Sim" : "Live";

            switch (systemOptions.Value.LogProvider)
            {
                case LogProviderType.AppInsights:
                    var properties = new Dictionary<string, string>()
                    {
                        { "ClientId", tradeStationApiOptions.Value.AccountId },
                        { "Account", accountType }
                    };
                    loggerFactory = new AppInsightsLoggerFactory(appInsightsOptions.Value.InstrumentationKey,
                        serviceProvider.GetRequiredService<ILoggerFactory>(), properties);
                    break;

                case LogProviderType.SqlDb:
                    loggerFactory = new SqlLoggerFactory(connectionStrings.Value.TradeStationDatabase, 
                        serviceProvider.GetRequiredService<ILoggerFactory>(), tradeStationApiOptions.Value.AccountId, accountType);
                    break;

                default:
                    loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
                    break;
            }

            _logger = loggerFactory.CreateLogger<Program>();

            // Configure Windows Service settings. To actually install as a Windows Service, run from the command line with the "install" flag.
            // Likewise, "uninstall" will remove the service from the Windows Services console.
            var exitCode = HostFactory.Run(svcHost =>
            {
                //bool runOutsideOfTradingHours = false, sendTradeOrdersDisabled = false;
                //svcHost.AddCommandLineDefinition("config", arg => runOutsideOfTradingHours = arg.Equals("runOutsideOfTradingHours")); // -config:runOutsideOfTradingHours command line switch
                //svcHost.AddCommandLineDefinition("debug", arg => sendTradeOrdersDisabled = arg.Equals("sendTradeOrdersDisabled")); // -debug:sendTradeOrdersDisabled command line switch
                //svcHost.ApplyCommandLine();

                svcHost.Service<TradeCoordinatorServiceHost>(svcCfg =>
                {
                    svcCfg.ConstructUsing(factory =>
                    {
                        var tokenService = new TokenServiceHost(tradeStationApiClient, 
                            tradeStationApiOptions, tokenStore, loggerFactory, cancellationTokenSource.Token);

                        return new TradeCoordinatorServiceHost(tradeStationApiClient, earningsCalendarClient, tokenService,
                            systemOptions, tradeStationApiOptions, tradeCoordinatorOptions, timedExitOptions, barChartImportOptions, 
                            orderMatrixOptions, exitLimitMonitorOptions, orderHistoryArchiveOptions, connectionStrings, loggerFactory, 
                            cancellationTokenSource.Token);
                    });

                    svcCfg.WhenStarted(tcs =>
                    {
                        tcs.ExceptionRaised += (sender, args) =>
                        {
                            if (args.Exception is AuthenticationException)
                            {
                                LaunchTradeStationLoginPage(tradeStationApiOptions.Value.AccountId, tradeStationApiOptions.Value.AuthRedirectUrl);
                            }
                        };
                        tcs.Start();
                    });

                    svcCfg.WhenStopped(tcs =>
                    {
                        cancellationTokenSource.Cancel();
                        tcs.Stop();
                    });
                });

#if DEBUG
                svcHost.SetServiceName("MetaTechnicalTradingService(Sim)");
                svcHost.SetDisplayName("MetaTechnical Trading Service (Sim)");                
                svcHost.SetDescription("Coordinates TradeStation trades");

                svcHost
                    .StartManually()
                    .RunAsLocalService()
                    .EnableShutdown();
#else
                svcHost.SetServiceName("MetaTechnicalTradingService");
                svcHost.SetDisplayName("MetaTechnical Trading Service");
                svcHost.SetDescription("Coordinates TradeStation trades");

                svcHost
                    .StartAutomatically()
                    .RunAsLocalService()
                    .EnableShutdown();
#endif

                svcHost.UnhandledExceptionPolicy = UnhandledExceptionPolicyCode.LogErrorAndStopService;
                svcHost.OnException(ex =>
                {
                    _logger.LogCritical("Unhandled exception occurred while starting TradeCoordinatorService", ex);
                });
            });            
 
            Environment.ExitCode = Convert.ToInt32(exitCode);
        }

        private static void LaunchTradeStationLoginPage(string username, string loginUrl)
        {
            _logger.LogWarning($"Auth token expired or doesn't exist for {username}. Login at {loginUrl}");
            try
            {
                if (Debugger.IsAttached)
                {
                    Process.Start(new ProcessStartInfo(loginUrl) { UseShellExecute = true });
                }
            }
            catch { }
        }

        private static void TestSqlConnections(ConnectionStrings connectionStrings)
        {
            if (connectionStrings is null)
            {
                throw new ArgumentNullException(nameof(connectionStrings));
            }

            var connStrings = new List<string>
            {
                connectionStrings.LocalTradingDatabase,
                connectionStrings.TradeStationDatabase
            };

            foreach (var connString in connStrings)
            {
                using (var sqlConn = new SqlConnection(connString))
                {
                    sqlConn.Open();
                    using (var sqlCmd = new SqlCommand("SELECT 1", sqlConn))
                    {
                        var num = (int)sqlCmd.ExecuteScalar();
                    }
                }
            }
        }
    }
}
