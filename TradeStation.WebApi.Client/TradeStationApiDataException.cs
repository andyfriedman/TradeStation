using System.Net;

namespace TradeStation.WebApi.Client
{
    public class TradeStationApiDataException : TradeStationApiException
    {
        public TradeStationApiDataException(string message) 
            : base(HttpStatusCode.NotFound, message)
        { }
    }
}
