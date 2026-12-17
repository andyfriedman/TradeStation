using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace TradeStation.Logging
{
    public class AppInsightsLoggerFactory : ILoggerFactory
    {        
        private readonly ILoggerFactory _loggerFactory;
        private readonly string _instrumentationKey;
        private readonly Dictionary<string, string> _properties;

        public AppInsightsLoggerFactory(string instrumentationKey, ILoggerFactory loggerFactory, Dictionary<string, string> properties = null)
        {            
            _loggerFactory = loggerFactory;
            _instrumentationKey = instrumentationKey;
            _properties = properties;
        }

        public void AddProvider(ILoggerProvider provider)
        {
            _loggerFactory.AddProvider(provider);
        }

        public ILogger CreateLogger(string categoryName)
        {
            var logger = _loggerFactory.CreateLogger(categoryName);
            return new AppInsightsLogger(_instrumentationKey, logger, categoryName, _properties);
        }

        public void Dispose()
        {
            _loggerFactory.Dispose();
        }        
    }
}
