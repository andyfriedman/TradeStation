using System;
using System.Net;

namespace TradeStation.WebApi.Client
{
    public class TradeStationApiException : Exception
    {
        public HttpStatusCode StatusCode { get; private set; }

        public TradeStationApiException(HttpStatusCode statusCode, string message) 
            : base(message)
        {
            StatusCode = statusCode;
        }

        public TradeStationApiException(string message)
            : base(message)
        {
            StatusCode = HttpStatusCode.InternalServerError;
        }

        public TradeStationApiException(string message, Exception innerException) 
            : base(message, innerException)
        {
            StatusCode = HttpStatusCode.InternalServerError;
        }
    }
}
