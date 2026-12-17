using Microsoft.Extensions.Logging;

namespace TradeStation.Logging
{
    public class SqlLoggerFactory : ILoggerFactory
    {        
        private readonly ILoggerFactory _loggerFactory;
        private readonly string _connectionString, _clientId, _accountType;

        public SqlLoggerFactory(string connectionString, ILoggerFactory loggerFactory, string clientId, string accountType)
        {            
            _loggerFactory = loggerFactory;
            _connectionString = connectionString;
            _clientId = clientId;
            _accountType = accountType;
        }

        public void AddProvider(ILoggerProvider provider)
        {
            _loggerFactory.AddProvider(provider);
        }

        public ILogger CreateLogger(string categoryName)
        {
            var logger = _loggerFactory.CreateLogger(categoryName);
            return new SqlLogger(_connectionString, logger, categoryName, _clientId, _accountType);
        }

        public void Dispose()
        {
            _loggerFactory.Dispose();
        }        
    }
}
