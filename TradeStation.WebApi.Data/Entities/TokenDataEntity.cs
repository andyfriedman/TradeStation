using System;

namespace TradeStation.WebApi.Data.Entities
{
    public class TokenDataEntity : ITokenData
    {
        public string Authority { get; private set; }
        public string UserId { get; private set; }
        public string AuthToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTimeOffset TokenExpiration { get; set; }

        public TokenDataEntity()
        { }

        public TokenDataEntity(string authority, string userId, string authToken, string refreshToken, DateTimeOffset tokenExpiration)
        {
            Authority = authority;
            UserId = userId;
            AuthToken = authToken;
            RefreshToken = refreshToken;
            TokenExpiration = tokenExpiration;
        }
    }
}
