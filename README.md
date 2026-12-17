# TradeStation Automated Trading System

An automated trading system for equities, options and futures, built on the [TradeStation Web API](https://api.tradestation.com/docs/). It pulls market data, ranks trading opportunities, places entry orders and manages exits on a daily schedule. It runs without anyone watching it.

The system first ran as a Windows Service and later moved to Azure Functions. In that move, all the trading logic went into shared class libraries. The same code now runs either way: the Windows Service host and the Azure Functions app are both thin wrappers that schedule and call the shared services.

## How it works

Each trading day runs as a series of scheduled jobs. Equities and futures each have their own schedule.

| Job | What it does |
| --- | --- |
| **Token Service** | Keeps the TradeStation OAuth access token fresh and stores it in the token store. |
| **Bar Chart Import** | Downloads recent daily price bars for every tracked symbol into SQL Server. |
| **Order Matrix** | Computes the entry and exit levels for each symbol from the imported bars. |
| **Trade Coordinator** | Ranks symbols by opportunity value, skips equities with upcoming earnings, sizes positions within a buying-power budget and places orders. |
| **Timed Exit** | Closes or adjusts positions that have reached their holding period. |
| **Exit Limit Monitor** | Checks open positions and their exit orders before and after market hours, and cleans up orphaned orders. |
| **Order History Archive** | Copies recent orders and fills into a history table for later analysis. |

Every job can run against TradeStation's **simulated** (paper trading) environment or the **live** environment, selected by build configuration.

## Architecture

```
  TradeStation.Trading.Service.Host        TradeStation.Trading.Service.Functions
  (Windows Service, Topshelf,              (Azure Functions, timer triggers
   in-process scheduling)                   on CRON schedules)
                 \                                  /
                  \                                /
                   TradeStation.Trading.Services
                   (shared trading logic)
                              |
        TradeLogic · WebApi.Client · WebApi.Auth · WebApi.Data
        WebApi.Common · WebApi.Config · Logging
```

Both hosts use the same supporting libraries:

| Project | Purpose |
| --- | --- |
| `TradeStation.Trading.Services` | The trading jobs: coordinator, order matrix, timed exit, exit monitor, bar import and order history. |
| `TradeStation.TradeLogic` | Trading math: order matrix calculations, options math and settings. |
| `TradeStation.WebApi.Client` | Typed client for the TradeStation Web API (accounts, quotes, bar charts, orders) and an earnings-calendar client. |
| `TradeStation.WebApi.Auth` | OAuth token acquisition and refresh. |
| `TradeStation.WebApi.Data` | Data access: repositories and token stores (SQL Server or Azure Table Storage). |
| `TradeStation.WebApi.Common` | Shared models, options classes, enums, extensions and threading utilities. |
| `TradeStation.WebApi.Config` | Configuration loading and dependency-injection setup. |
| `TradeStation.Logging` | Logger providers for Application Insights and a SQL table. |

### Other projects

| Project | Purpose |
| --- | --- |
| `TradeStation.TradeManager.Service` | A separate Azure Functions app for discretionary trading around chart "zones". It sends alerts that link to an HTTP function to place a trade, and it monitors the VIX and the Fear & Greed index. |
| `TradeStation.WebApi.Site` | A small ASP.NET Core site that handles the OAuth redirect when authorizing the app with TradeStation. |
| `TradeStation.WebApi.Auth.Console` | Utility console app that authorizes with TradeStation and seeds the token store. |
| `TradeStation.WebApi.Console`, `TradeStation.OrderResolver.Console` | Utility and testing console apps for running API calls and service logic by hand during development. These are not part of the production system. |
| `TradeStation.Database.Export` | Azure Function that exports the database to an off-site backup. |
| `DLLmanager` (Optimization), `DataImporter`, `MetaTechIntraday` | Windows Forms desktop tools for data import, strategy optimization, intraday trading and trade analysis. |
| `SQL Scripts` | Database schema and maintenance scripts. |
| `Spikes` | Experimental prototypes. |

## Solutions

- **`TradeStation.WebApi.sln`**: the automated trading system, covering both hosts, the shared libraries, and the auth, utility and testing console apps.
- **`TradeStation.TradeManager.sln`**: the Trade Manager Functions app.
- **`TSdll.sln`**: the Windows desktop tools.

## Tech stack

- C# / .NET: .NET Standard 2.0 libraries, .NET Core 3.1 hosts, .NET Framework WinForms tools
- Azure Functions v3, Application Insights, Azure Table Storage
- SQL Server / Azure SQL
- Topshelf for the Windows Service host
- SendGrid for email alerts

## Running it

> **Note:** All credentials, connection strings and account details in this repository have been replaced with `REDACTED` placeholders. You will need your own TradeStation API key and secret, a SQL Server database and the other service credentials before anything will run.

1. **Database.** Create the schema with the scripts in `SQL Scripts/`.
2. **Configuration.** Fill in the placeholders:
   - Windows Service host and console tools: `TradeStation.WebApi.Config/appsettings.Debug.json` (sim) and `appsettings.Release.json` (live).
   - Azure Functions apps: `local.settings.json` for local runs, or app settings in Azure.

   Prefer user secrets or environment variables over committing values to these files.
3. **Authorize.** Run `TradeStation.WebApi.Auth.Console` (or the `WebApi.Site` auth page) once for sim and once for live. This puts an initial token in the token store. After that, the Token Service keeps it refreshed.
4. **Run one of the hosts:**
   - **Windows Service:** build and publish `TradeStation.Trading.Service.Host`, then run `TradeStation.Trading.Service.Host.exe install` and start the service.
   - **Azure Functions:** publish `TradeStation.Trading.Service.Functions`. The `Release Sim` configuration targets the simulated environment, and `Release` targets live. Job times are defined in `CronSchedules.cs`.

See `Documentation/Run system locally.txt` for running the system against a local SQL Server, with no Azure dependencies.

## Disclaimer

This is a personal project, shared for reference. It is not financial advice, and it is provided as-is with no warranty. Automated trading can lose money quickly. Test thoroughly in TradeStation's simulated environment before using real funds.
