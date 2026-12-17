using Microsoft.Azure.Cosmos.Table;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;
using TradeStation.WebApi.Common.Options;
using TradeStation.WebApi.Data.Entities;

namespace TradeStation.WebApi.Data.TokenStore
{
    public class TableTokenStore : ITokenStore
    {
        private readonly TokenStoreDbOptions _tokenStoreDbOptions;
        private readonly ILogger<TableTokenStore> _logger;

        public TableTokenStore(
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

            var table = await CreateTableAsync();
            var retrieveOperation = TableOperation.Retrieve<TokenDataTable>(authority, userId);
            var result = await table.ExecuteAsync(retrieveOperation);
            return result.Result as ITokenData;
        }

        public async Task AddOrUpdateTokenAsync(ITokenData tokenData)
        {
            if (tokenData is null)
            {
                throw new ArgumentNullException(nameof(tokenData));
            }

            var table = await CreateTableAsync();
            var insertOrMergeOperation = TableOperation.InsertOrReplace(tokenData as TokenDataTable);
            await table.ExecuteAsync(insertOrMergeOperation);
        }

        public ITokenData CreateTokenData(string authority, string userId, string authToken, string refreshToken, DateTimeOffset tokenExpiration)
        {
            return new TokenDataTable(authority, userId, authToken, refreshToken, tokenExpiration);
        }

        private async Task<CloudTable> CreateTableAsync()
        {
            var storageAccount = CloudStorageAccount.Parse(_tokenStoreDbOptions.ConnectionString);     
            
            var tableClient = storageAccount.CreateCloudTableClient(new TableClientConfiguration());
            tableClient.TableClientConfiguration.UseRestExecutorForCosmosEndpoint = true;

            var table = tableClient.GetTableReference(_tokenStoreDbOptions.TableName);
            await table.CreateIfNotExistsAsync();

            return table;
        }
    }
}
