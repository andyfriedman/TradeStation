using System.Threading.Tasks;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.WebApi.Auth
{
    public interface ITokenService
    {
        Task<ITokenData> GetAuthTokenAsync();
        Task<ITokenData> RefreshTokenAsync(string refreshToken);        
    }
}
