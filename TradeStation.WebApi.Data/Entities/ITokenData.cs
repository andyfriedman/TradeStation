using System;

namespace TradeStation.WebApi.Data.Entities
{
    public interface ITokenData
    {
        string Authority { get; }
        string UserId { get; }
        string AuthToken { get; set; }
        string RefreshToken { get; set; }
        DateTimeOffset TokenExpiration { get; set; }
    }
}
