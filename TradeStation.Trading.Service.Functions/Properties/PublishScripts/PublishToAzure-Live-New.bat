::Run from VS command prompt

msbuild -restore ..\..\TradeStation.Trading.Service.Functions.csproj /p:DeployOnBuild=true /p:PublishProfile=tradecoordinator-user1-fa /p:Configuration=Release /p:Username=$tradecoordinator-user1-fa /p:Password=REDACTED
msbuild -restore ..\..\TradeStation.Trading.Service.Functions.csproj /p:DeployOnBuild=true /p:PublishProfile=tradecoordinator-user2-fa /p:Configuration=Release /p:Username=$tradecoordinator-user2-fa /p:Password=REDACTED