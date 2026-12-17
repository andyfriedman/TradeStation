using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace TradeStation.Logging
{
    public class SqlLogger : ILogger
    {
        private readonly ILogger _logger;
        private readonly string _connectionString, _categoryName, _clientId, _accountType;

        public SqlLogger(string connectionString, ILogger logger, string categoryName, string clientId, string accountType)
        {
            _connectionString = connectionString;
            _logger = logger;
            _clientId = clientId;
            _accountType = accountType;                       

            // parse service name out of full namespace
            var position = categoryName.LastIndexOf('.');
            _categoryName = position > 0 ? categoryName.Substring(position + 1) : categoryName;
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

                    AddApplicationLog(message, logLevel, exception);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(SqlLogger)} error: {ex.Message}");
            }            
        }
                
        public void AddApplicationLog(string message, LogLevel logLevel, Exception exception = null)
        {
            string sqlInsert;
            if (exception != null)
            {
                sqlInsert =
@$"INSERT INTO [ApplicationLogs] ([Message], [Severity], [Category], [ClientId], [Account], [ExceptionDetails])
VALUES ('{message}', {(int)LogLevelToSeverityLevel(logLevel)}, '{_categoryName}', '{_clientId}', '{_accountType}', '{exception}')";
            }
            else
            {
                sqlInsert =
@$"INSERT INTO [ApplicationLogs] ([Message], [Severity], [Category], [ClientId], [Account])
VALUES ('{message}', {(int)LogLevelToSeverityLevel(logLevel)}, '{_categoryName}', '{_clientId}', '{_accountType}')";
            }

            using (var sqlConn = new SqlConnection(_connectionString))
            {
                sqlConn.Open();
                using (var sqlCmd = new SqlCommand(sqlInsert, sqlConn))
                {
                    sqlCmd.ExecuteNonQuery();
                }
            }
        }

        private static SeverityLevel LogLevelToSeverityLevel(LogLevel logLevel)
        {
            switch (logLevel)
            {
                case LogLevel.Trace:
                case LogLevel.Debug:
                    return SeverityLevel.Verbose;
                case LogLevel.Information:
                    return SeverityLevel.Information;
                case LogLevel.Warning:
                    return SeverityLevel.Warning;
                case LogLevel.Error:
                    return SeverityLevel.Error;
                case LogLevel.Critical:
                    return SeverityLevel.Critical;
                default:
                    return SeverityLevel.Information;
            }
        }
    }
}
