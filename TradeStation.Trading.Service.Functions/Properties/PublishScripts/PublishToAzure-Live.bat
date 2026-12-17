::Run from VS command prompt

msbuild -restore ..\..\TradeStation.Trading.Service.Functions.csproj /p:DeployOnBuild=true /p:PublishProfile=tradecoordinator-user1 /p:Configuration=Release /p:Username=$tradecoordinator-user1 /p:Password=REDACTED
msbuild -restore ..\..\TradeStation.Trading.Service.Functions.csproj /p:DeployOnBuild=true /p:PublishProfile=tradecoordinator-user2 /p:Configuration=Release /p:Username=$tradecoordinator-user2 /p:Password=REDACTED