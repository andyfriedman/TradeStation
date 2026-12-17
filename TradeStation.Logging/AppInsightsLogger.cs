using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.DependencyCollector;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.ApplicationInsights.WindowsServer;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TradeStation.Logging
{
    public class AppInsightsLogger : ILogger
    {
        private readonly TelemetryClient _telemetryClient;
        private readonly ILogger _logger;
        private readonly Dictionary<string, string> _properties;

        public AppInsightsLogger(string instrumentationKey, ILogger logger, string categoryName, Dictionary<string, string> properties = null)
        {            
            _telemetryClient = ConfigureTelemetry(instrumentationKey);
            _logger = logger;            

            // parse service name out of full namespace
            var position = categoryName.LastIndexOf('.');
            categoryName = position > 0 ? categoryName.Substring(position + 1) : categoryName;

            _properties = new Dictionary<string, string>() { { "Category", categoryName } };
            if (properties != null)
            {
                _properties = _properties.Union(properties).ToDictionary(props => props.Key, props => props.Value);
            }
        }

        public IDisposable BeginScope<TState>(TState state)
        {
            return _logger.BeginScope(state);
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return _logger.IsEnabled(logLevel);
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            _logger.Log(logLevel, eventId, state, exception, formatter);

            try
            {
                if (IsEnabled(logLevel))
                {
                    var logValues = state as IEnumerable<KeyValuePair<string, object>>;
                    var logValue = logValues?.FirstOrDefault();
                    var message = logValue?.Value.ToString();

                    LogTelemetryTrace(message, logLevel);
                }

                if (exception != null)
                {
                    LogTelemetryException(exception);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(AppInsightsLogger)} error: {ex.Message}");
            }            
        }

        private void LogTelemetryTrace(string message, LogLevel logLevel)
        {
            SeverityLevel severityLevel = SeverityLevel.Information;
            switch (logLevel)
            {
                case LogLevel.Trace:
                case LogLevel.Debug:
                    severityLevel = SeverityLevel.Verbose;
                    break;
                case LogLevel.Information:
                    severityLevel = SeverityLevel.Information;
                    break;
                case LogLevel.Warning:
                    severityLevel = SeverityLevel.Warning;
                    break;
                case LogLevel.Error:
                    severityLevel = SeverityLevel.Error;
                    break;
                case LogLevel.Critical:
                    severityLevel = SeverityLevel.Critical;
                    break;
            }

            _telemetryClient.TrackTrace(message, severityLevel, _properties);
        }

        private void LogTelemetryException(Exception ex)
        {
            _telemetryClient.TrackException(ex, _properties);
        }

        private TelemetryClient ConfigureTelemetry(string instrumentationKey)
        {
            var telemetryConfiguration = TelemetryConfiguration.CreateDefault();
            telemetryConfiguration.InstrumentationKey = instrumentationKey;

            var debugModeModule = new DeveloperModeWithDebuggerAttachedTelemetryModule();
            debugModeModule.Initialize(telemetryConfiguration);

            var dependencyTrackingModule = new DependencyTrackingTelemetryModule();
            dependencyTrackingModule.Initialize(telemetryConfiguration);

            return new TelemetryClient(telemetryConfiguration);
        }
    }
}
