::Run from VS command prompt

msbuild -restore ..\..\TradeStation.Trading.Service.Functions.csproj /p:DeployOnBuild=true /p:PublishProfile=tradecoordinator-user1-sim /p:Configuration="Release Sim" /p:Username=$tradecoordinator-user1-sim /p:Password=REDACTED
msbuild -restore ..\..\TradeStation.Trading.Service.Functions.csproj /p:DeployOnBuild=true /p:PublishProfile=tradecoordinator-user2-sim /p:Configuration="Release Sim" /p:Username=$tradecoordinator-user2-sim /p:Password=REDACTED