using System;
using System.Threading.Tasks;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.WebApi.Data.TokenStore
{
    public interface ITokenStore
    {
        Task<ITokenData> GetTokenAsync(string authority, string userId);
        Task AddOrUpdateTokenAsync(ITokenData tokenData);
        ITokenData CreateTokenData(string authority, string userId, string authToken, string refreshToken, DateTimeOffset tokenExpiration);
    }
}
