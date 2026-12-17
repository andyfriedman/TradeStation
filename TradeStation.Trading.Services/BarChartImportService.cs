using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using TradeStation.WebApi.Auth;
using TradeStation.WebApi.Client;
using TradeStation.WebApi.Client.Models;
using TradeStation.WebApi.Common.Config;
using TradeStation.WebApi.Common.Enums;
using TradeStation.WebApi.Common.Extensions;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.Trading.Services
{
    public class BarChartImportService : TradingServiceBase, IServiceOptions<BarChartImportOptions>
    {        
        private BarChartImportOptions _barChartImportOptions;        
        private readonly ILogger<BarChartImportService> _logger;
        
        public BarChartImportService(
            ITradeStationApiClient tradeStationApiClient,
            ITokenService tokenService,
            IOptions<SystemOptions> systemOptions,
            IOptions<TradeStationApiClientOptions> tradeStationApiOptions,
            IOptions<TradeCoordinatorOptions> tradeCoordinatorOptions,
            IOptions<BarChartImportOptions> barChartImportOptions,
            IOptions<ConnectionStrings> connectionStrings,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
            : base(nameof(BarChartImportService), tradeStationApiClient, tokenService, systemOptions,
                  tradeStationApiOptions, tradeCoordinatorOptions, connectionStrings, loggerFactory, cancellationToken)
        {
            _barChartImportOptions = barChartImportOptions?.Value ?? throw new ArgumentNullException(nameof(barChartImportOptions));            
            _logger = loggerFactory?.CreateLogger<BarChartImportService>() ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        public BarChartImportOptions Options => _barChartImportOptions;

        public async Task RunAsync(TradeAssetType assetTypeFilter, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning($"[{nameof(BarChartImportService)}] Task cancellation requested, exiting...");
                return;
            }

            var success = false;
            try
            {
                var authToken = await GetAuthTokenAsync();
                _logger.LogInformation($"[{nameof(BarChartImportService)}] Importing {assetTypeFilter} bar chart data...");

                var stopWatch = new Stopwatch();
                stopWatch.Start();

                var tradeCoordinatorItems = await GetAllTradeCoordinatorItemsAsync(assetTypeFilter, cancellationToken);

                // check to see if any of the futures contracts have expired and remove them from the TradeCoordinator table
                IEnumerable<FuturesValues> futuresValues = null;
                if (assetTypeFilter == TradeAssetType.Future || assetTypeFilter == TradeAssetType.None /* TradeAssetType.None can come from the Windows host */)
                {
                    var futuresTradeCoordinatorItems = tradeCoordinatorItems.Where(tci => 
                        tci.AssetType == TradeAssetType.Future && !tci.Symbol.StartsWith("@")); // filter out continuous contracts

                    if (futuresTradeCoordinatorItems.Any())
                    {
                        await PurgeExpiredFuturesContractSymbolsAsync(futuresTradeCoordinatorItems, authToken, cancellationToken);
                    }

                    futuresValues = await _tradeCoordinatorRepository.GetFuturesValuesAsync();
                }

                var symbols = tradeCoordinatorItems.Select(tci => tci.Symbol).ToArray();
                var quotes = await _tradeStationApiClient.GetQuotesAsync(symbols, authToken);

                var importParameters = tradeCoordinatorItems.Select(tci => 
                    new ImportParameters
                    {
                        Symbol = tci.Symbol,
                        Interval = _barChartImportOptions.Interval,
                        TimeUnit = _barChartImportOptions.TimeUnit,
                        DaysBack = _barChartImportOptions.DaysBack
                    });

                int successCount = 0, failureCount = 0, unprocessedCount = 0;
                foreach (var importParams in importParameters)
                {
                    const int maxAttempts = 3;
                    for (var attempt = 1; attempt <= maxAttempts; attempt++)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            _logger.LogWarning($"[{nameof(BarChartImportService)}] Task cancellation requested, exiting...");
                            return;
                        }

                        try
                        {
                            if (_barChartImportOptions.PurgePreviousData)
                            {
                                await _localTradingRepository.PurgePreviousBarChartDataAsync(importParams, cancellationToken);
                            }

                            var barCharts = await GetBarChartDataAsync(importParams, authToken);
                            if (barCharts.Any())
                            {
                                await _localTradingRepository.BarChartDataBulkInsertAsync(barCharts, importParams, cancellationToken);
                                _logger.LogInformation($"[{nameof(BarChartImportService)}] Imported {barCharts.Count()} bar charts for {importParams.Symbol}.");
                                success = true;
                                ++successCount;
                            }
                            else
                            {
                                _logger.LogWarning($"[{nameof(BarChartImportService)}] No bar chart data found for {importParams.Symbol}.");
                                ++unprocessedCount;
                            }

                            // populate decimals for futures symbols
                            if (assetTypeFilter == TradeAssetType.Future || assetTypeFilter == TradeAssetType.None /* TradeAssetType.None can come from the Windows host */)
                            {
                                if (futuresValues != null)
                                {
                                    var quote = quotes.Single(quote => quote.Symbol.Equals(importParams.Symbol, StringComparison.InvariantCultureIgnoreCase));
                                    var decimals = DisplayTypeToInteger(quote.DisplayType);

                                    var futuresValue = futuresValues.SingleOrDefault(futuresValue => futuresValue.SymbolRoot == quote.SymbolRoot);
                                    if (futuresValue != null)
                                    {
                                        if (futuresValue.Decimals != decimals)
                                        {
                                            await _tradeCoordinatorRepository.UpdateFuturesDecimalsAsync(quote.SymbolRoot, decimals, cancellationToken);
                                            _logger.LogInformation($"[{nameof(BarChartImportService)}] Updated [FuturesValues] decimal value ({decimals}) for {quote.SymbolRoot}.");
                                        }
                                    }
                                    else
                                    {
                                        _logger.LogWarning($"[{nameof(BarChartImportService)}] No futures values found for {importParams.Symbol}.");
                                    }
                                }
                                else
                                {
                                    _logger.LogError($"[{nameof(BarChartImportService)}] No futures values found.");
                                }
                            }
                            break;
                        }
                        catch (AuthenticationException aex)
                        {
                            _lastException = aex;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            _logger.LogError(aex, $"[{nameof(BarChartImportService)}] Authentication error while processing {importParams.Symbol}: {aex.Message}{retrying}");
                        }
                        catch (TimeoutException tex)
                        {
                            _lastException = tex;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                            _logger.LogError(tex, $"[{nameof(BarChartImportService)}] {message} while processing {importParams.Symbol}{retrying}");
                        }
                        catch (TaskCanceledException tce)
                        {
                            _lastException = tce;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                            _logger.LogError(tce, $"[{nameof(BarChartImportService)}] {message} while processing {importParams.Symbol}{retrying}");
                        }
                        catch (TradeStationApiDataException tde)
                        {
                            // invalid symbol or no data found for symbol, don't bother retrying
                            _lastException = tde;                            
                            _logger.LogError(tde, $"[{nameof(BarChartImportService)}] {tde.Message}. Skipping.");
                            ++unprocessedCount;
                            break;
                        }
                        catch (TradeStationApiException tae)
                        {
                            _lastException = tae;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            var errorMsg = $"[{nameof(BarChartImportService)}] TradeStation API error while processing {importParams.Symbol}: {tae.Message}{retrying}";
                            if (tae.InnerException != null)
                            {
                                errorMsg += $"\r\nInner exception: {tae.InnerException.Message}";
                            }
                            _logger.LogError(tae, errorMsg);
                        }
                        catch (ArgumentException ae)
                        {
                            _logger.LogError(ae, $"[{nameof(BarChartImportService)}] Error updating futures decimals for {importParams.Symbol}: {ae.Message}");
                            ++failureCount;
                            break;
                        }
                        catch (Exception ex)
                        {
                            _lastException = ex;
                            var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                            _logger.LogError(ex, $"[{nameof(BarChartImportService)}] Error importing data for {importParams.Symbol}: {ex.Message}{retrying}");
                        }

                        if (attempt == maxAttempts)
                        {
                            ++failureCount;
                        }
                        else
                        {
                            Thread.Sleep(500);
                        }
                    }
                }

                stopWatch.Stop();
                var elapsed = stopWatch.Elapsed;

                var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}", elapsed.Hours, elapsed.Minutes, elapsed.Seconds);
                _logger.LogInformation($"[{nameof(BarChartImportService)}] Imported bar chart data for {successCount} {assetTypeFilter} symbols, " +
                    $"{unprocessedCount} unprocessed, {failureCount} failures, elapsed time: {elapsedTime}");
            }
            catch (AuthenticationException aex)
            {
                _lastException = aex;
                _logger.LogError(aex, $"[{nameof(BarChartImportService)}] Authentication error: {aex.Message}");
            }
            catch (TimeoutException tex)
            {
                _lastException = tex;
                _logger.LogError(tex, $"[{nameof(BarChartImportService)}] {tex.Message}");
            }
            catch (TaskCanceledException tce)
            {
                _lastException = tce;
                _logger.LogError(tce, $"[{nameof(BarChartImportService)}] {tce.Message}");
            }
            catch (Exception ex)
            {
                _lastException = ex;
                _logger.LogError(ex, $"[{nameof(BarChartImportService)}] Error: {ex.Message}");
            }

            if (!success)
            {
                // should only reach here if everything failed
                SendFailureAlert($"Critical failure, no {assetTypeFilter} bar charts imported.");
            }
        }

        private async Task<IEnumerable<BarChartResponse>> GetBarChartDataAsync(ImportParameters importParams, string authToken)
        {
            const int maxAttempts = 3;
            int attempt;
            var barCharts = new List<BarChartResponse>();

            for (attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var barChartStreamResult = _tradeStationApiClient.StreamBarChartsFromDaysBackAsync(
                        importParams.Symbol, DateTimeOffset.Now, importParams.DaysBack, importParams.TimeUnit, importParams.Interval, authToken);

                    await foreach (var barChart in barChartStreamResult)
                    {
                        if (barChart.Open > 0 && barChart.Close > 0)
                        {
                            barCharts.Add(barChart);
                        }
                    }                    
                    break;                    
                }
                catch (TradeStationApiException tae) when (tae.StatusCode == HttpStatusCode.ResetContent)
                {
                    _lastException = tae;
                    _logger.LogWarning($"[{nameof(BarChartImportService)}] {tae.Message}.");
                    if (attempt < maxAttempts)
                    {
                        barCharts.Clear();
                    }
                }
            }           
            return barCharts;
        }

        private async Task PurgeExpiredFuturesContractSymbolsAsync(IEnumerable<TradeCoordinatorItem> tradeCoordinatorItems, string authToken, CancellationToken cancellationToken)
        {
            if (tradeCoordinatorItems is null)
            {
                throw new ArgumentNullException(nameof(tradeCoordinatorItems));
            }

            const int maxAttempts = 3;
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var futuresSymbols = tradeCoordinatorItems.Select(tci => tci.Symbol).ToArray();
                    var futuresQuotes = await _tradeStationApiClient.GetQuotesAsync(futuresSymbols, authToken);

                    foreach (var tradeCoordinatorItem in tradeCoordinatorItems)
                    {
                        try
                        {                            
                            DateTime? lastTradeDate;
                            var futuresQuote = futuresQuotes.Single(quote => quote.Symbol.Equals(tradeCoordinatorItem.Symbol, StringComparison.InvariantCultureIgnoreCase));

                            // get the contract notice date if there is one, otherwise use the contract expiration date. take whichever one comes earlier.
                            if (futuresQuote.FirstNoticeDate.HasValue && futuresQuote.ExpirationDate.HasValue)
                            {
                                lastTradeDate = futuresQuote.FirstNoticeDate <= futuresQuote.ExpirationDate ? futuresQuote.FirstNoticeDate : futuresQuote.ExpirationDate;
                            }
                            else
                            {
                                lastTradeDate = futuresQuote.FirstNoticeDate ?? futuresQuote.ExpirationDate;
                            }

                            // is the contract expiration date less than # of timed exit days from now? we don't want to purchase this contract if it could expire before we close it.
                            const int tradeStationRuleTwoDays = 2;
                            if (lastTradeDate.HasValue && lastTradeDate.Value.Date.SubtractBusinessDays(tradeCoordinatorItem.TimedExitDays + tradeStationRuleTwoDays) <= DateTime.Today)
                            {
                                await _tradeCoordinatorRepository.DeleteSymbolAsync(tradeCoordinatorItem.Symbol, cancellationToken);
                                _logger.LogInformation($"[{nameof(BarChartImportService)}] Removed expired futures contract {tradeCoordinatorItem.Symbol}, expiration date: {lastTradeDate.Value}");
                            }
                        }
                        catch (Exception ex)
                        {
                            _lastException = ex;
                            _logger.LogError(ex, $"[{nameof(BarChartImportService)}] Error trying to delete expired futures symbol {tradeCoordinatorItem.Symbol}: {ex.Message}");
                        }
                    }
                    break;
                }
                catch (TimeoutException tex)
                {
                    _lastException = tex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tex.Message.EndsWith(".") ? tex.Message.Substring(0, tex.Message.Length - 1) : tex.Message;
                    _logger.LogError($"[{nameof(BarChartImportService)}] {message} while trying to get quotes to purge expired futures contracts{retrying}");
                }
                catch (TaskCanceledException tce)
                {
                    _lastException = tce;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    var message = tce.Message.EndsWith(".") ? tce.Message.Substring(0, tce.Message.Length - 1) : tce.Message;
                    _logger.LogError($"[{nameof(BarChartImportService)}] {message} while trying to get quotes to purge expired futures contracts{retrying}");
                }
                catch (Exception ex)
                {
                    _lastException = ex;
                    var retrying = attempt < maxAttempts ? ". Retrying..." : string.Empty;
                    _logger.LogError(ex, $"[{nameof(BarChartImportService)}] Error trying to purge expired futures contracts: {ex.Message}{retrying}");                   
                }

                if (attempt < maxAttempts)
                {
                    Thread.Sleep(500);
                }
            }
        }

        private async Task<IEnumerable<TradeCoordinatorItem>> GetAllTradeCoordinatorItemsAsync(TradeAssetType assetType, CancellationToken cancellationToken)
        {
            var tradeCoordinatorItems = new List<TradeCoordinatorItem>();
            var tradeCoordinatorItemAsyncList =
                _tradeCoordinatorRepository.GetAllTradeCoordinatorItemsAsync(assetType, cancellationToken);

            await foreach (var tradeCoordinatorItem in tradeCoordinatorItemAsyncList)
            {
                tradeCoordinatorItems.Add(tradeCoordinatorItem);
            }

            return tradeCoordinatorItems;
        }

        private static short DisplayTypeToInteger(DisplayType displayType)
        {
            switch (displayType)
            {
                case DisplayType.DecimalsOne:
                    return 1;
                case DisplayType.DecimalsTwo:
                    return 2;
                case DisplayType.DecimalsThree:
                    return 3;
                case DisplayType.DecimalsFour:
                case DisplayType.Eighths:
                    return 4;
                case DisplayType.DecimalsFive:
                    return 5;
                case DisplayType.DecimalsSix:
                case DisplayType.ThirtySecondsAndHalves:
                    return 6;
                default:
                    throw new ArgumentException($"Unexpected DisplayType: {displayType}");
            }
        }
    }
}
