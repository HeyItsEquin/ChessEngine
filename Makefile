CORE_PROJECT := src/ChessEngine.Core/ChessEngine.Core.csproj
BOT_PROJECT := src/ChessEngine.Bot/ChessEngine.Bot.csproj
CORE_OUTPUT := src/ChessEngine.Core/bin/Release/netstandard2.1
BOT_OUTPUT := src/ChessEngine.Bot/bin/Release/netstandard2.1
UNITY_PACKAGE_PLUGINS := src/ChessEngine.Core/unity/Runtime/Plugins

run:
	dotnet run --project src/ChessEngine.App

publish:
	rm -rf publish/linux-x64
	rm -rf publish/win-x64

	dotnet publish src/ChessEngine.App/ChessEngine.App.csproj -p:DebugType=None -p:DebugSymbols=false -c Release -r linux-x64 --self-contained true -o publish/linux-x64
	dotnet publish src/ChessEngine.App/ChessEngine.App.csproj -p:DebugType=None -p:DebugSymbols=false -c Release -r win-x64 --self-contained true -o publish/win-x64

	zip -r publish/linux-x64.zip publish/linux-x64/
	zip -r publish/win-x64.zip publish/win-x64/
	
package:
	dotnet build $(CORE_PROJECT) -c Release -p:DebugType=None -p:DebugSymbols=false
	mkdir -p $(UNITY_PACKAGE_PLUGINS)
	cp $(CORE_OUTPUT)/ChessEngine.Core.dll $(UNITY_PACKAGE_PLUGINS)/
	cp $(CORE_OUTPUT)/ChessEngine.Core.xml $(UNITY_PACKAGE_PLUGINS)/

packagebot:
	dotnet build $(BOT_PROJECT) -c Release -p:DebugType=None -p:DebugSymbols=false
	mkdir -p $(UNITY_PACKAGE_PLUGINS)
	cp $(BOT_OUTPUT)/ChessEngine.Bot.dll $(UNITY_PACKAGE_PLUGINS)/
#   cp $(BOT_OUTPUT)/ChessEngine.Bot.xml $(UNITY_PACKAGE_PLUGINS)/

library: package
	rm -rf publish/core
	mkdir -p publish/core
	cp $(CORE_OUTPUT)/ChessEngine.Core.dll publish/core/
	cp $(CORE_OUTPUT)/ChessEngine.Core.xml publish/core/
	
	cd publish/core && rm -f ../ChessEngine.Core.zip && zip -r ../ChessEngine.Core.zip .
	
npm: package packagebot
	cd src/ChessEngine.Core/unity && npm publish
	
test:
	dotnet test tests/ChessEngine.Tests/ChessEngine.Tests.csproj