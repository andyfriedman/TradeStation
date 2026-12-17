::Run from VS command prompt

::Sim
msbuild -restore ..\TradeStation.TradeManager.Service.csproj /p:DeployOnBuild=true /p:PublishProfile=trademanagerservice-sim /p:Configuration=Release /p:Username=$trademanagerservice-sim /p:Password=REDACTED

::Live
msbuild -restore ..\TradeStation.TradeManager.Service.csproj /p:DeployOnBuild=true /p:PublishProfile=trademanagerservice /p:Configuration=Release /p:Username=$trademanagerservice /p:Password=REDACTED