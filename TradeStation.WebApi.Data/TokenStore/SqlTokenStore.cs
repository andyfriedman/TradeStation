using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.WebApi.Data.TokenStore
{
    public class SqlTokenStore : ITokenStore
    {
        private readonly TokenStoreDbOptions _tokenStoreDbOptions;
        private readonly ILogger<TableTokenStore> _logger;

        public SqlTokenStore(
            IOptions<TokenStoreDbOptions> tokenStoreDbOptions,
            ILogger<TableTokenStore> logger)
        {
            _tokenStoreDbOptions = tokenStoreDbOptions?.Value ?? throw new ArgumentNullException(nameof(tokenStoreDbOptions));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger)); ;
        }

        public async Task<ITokenData> GetTokenAsync(string authority, string userId)
        {
            if (string.IsNullOrEmpty(authority))
            {
                throw new ArgumentNullException(nameof(authority));
            }
            if (string.IsNullOrEmpty(userId))
            {
                throw new ArgumentNullException(nameof(userId));
            }

            var sqlQuery =
$@"SELECT [UserId]
    ,[Authority] 
    ,[AuthToken]
    ,[RefreshToken]
    ,[TokenExpiration]
FROM [dbo].[TokenData]
WHERE [UserId] = '{userId}'
AND [Authority] = '{authority}'";
                        
            using (var sqlConn = new SqlConnection(_tokenStoreDbOptions.ConnectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlQuery, sqlConn))
                {
                    using (var reader = await sqlCmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new TokenDataEntity(
                                reader.GetString(1),
                                reader.GetString(0),
                                reader.GetString(2),
                                reader.GetString(3),
                                reader.GetDateTimeOffset(4)
                            );
                        }
                    }
                }
            }

            return null;
        }

        public async Task AddOrUpdateTokenAsync(ITokenData tokenData)
        {
            if (tokenData is null)
            {
                throw new ArgumentNullException(nameof(tokenData));
            }

            var tokenExpiration = $"TODATETIMEOFFSET('{tokenData.TokenExpiration.UtcDateTime}', 0)";

            var sqlAddOrUpdate =
@$"IF EXISTS (SELECT [Id] FROM [TokenData] WHERE [UserId] = '{tokenData.UserId}' AND [Authority] = '{tokenData.Authority}')
BEGIN
    UPDATE [TokenData]
    SET [AuthToken] = '{tokenData.AuthToken}', [RefreshToken] = '{tokenData.RefreshToken}', [TokenExpiration] = {tokenExpiration}
    WHERE [UserId] = '{tokenData.UserId}' AND [Authority] = '{tokenData.Authority}'  
END
ELSE
BEGIN
    INSERT INTO [TokenData] ([UserId], [Authority], [AuthToken], [RefreshToken], [TokenExpiration])
    VALUES ('{tokenData.UserId}', '{tokenData.Authority}', '{tokenData.AuthToken}', '{tokenData.RefreshToken}', {tokenExpiration})
END";

            using (var sqlConn = new SqlConnection(_tokenStoreDbOptions.ConnectionString))
            {
                await sqlConn.OpenAsync();
                using (var sqlCmd = new SqlCommand(sqlAddOrUpdate, sqlConn))
                {
                    await sqlCmd.ExecuteNonQueryAsync();
                }
            }
        }

        public ITokenData CreateTokenData(string authority, string userId, string authToken, string refreshToken, DateTimeOffset tokenExpiration)
        {
            return new TokenDataEntity(authority, userId, authToken, refreshToken, tokenExpiration);
        }
    }
}
