using Microsoft.Azure.Cosmos.Table;
using System;

namespace TradeStation.WebApi.Data.Entities
{
    public class TokenDataTable : TableEntity, ITokenData
    {
        public string Authority { get => PartitionKey; }
        public string UserId { get => RowKey; }
        public string AuthToken { get; set; }
        public string RefreshToken { get; set; }        
        public DateTimeOffset TokenExpiration { get; set; }        

        public TokenDataTable()
        { }

        public TokenDataTable(string authority, string userId, string authToken, string refreshToken, DateTimeOffset tokenExpiration)
        {
            PartitionKey = authority;
            RowKey = userId;
            AuthToken = authToken;
            RefreshToken = refreshToken;
            TokenExpiration = tokenExpiration;
        }
    }
}
