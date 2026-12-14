run:
	dotnet run --project src/ChessEngine.App

publish:
	rm -rf publish/linux-x64
	rm -rf publish/win-x64

	dotnet publish src/ChessEngine.App/ChessEngine.App.csproj -p:DebugType=None -p:DebugSymbols=false -c Release -r linux-x64 --self-contained true -o publish/linux-x64
	dotnet publish src/ChessEngine.App/ChessEngine.App.csproj -p:DebugType=None -p:DebugSymbols=false -c Release -r win-x64 --self-contained true -o publish/win-x64

	zip -r publish/linux-x64.zip publish/linux-x64/
	zip -r publish/win-x64.zip publish/win-x64/
	
library:
	rm -rf publish/core
	mkdir -p publish/core
	dotnet build src/ChessEngine.Core/ChessEngine.Core.csproj -c Release -p:DebugType=None -p:DebugSymbols=false
	cp src/ChessEngine.Core/bin/Release/netstandard2.1/ChessEngine.Core.dll publish/core/
	cp src/ChessEngine.Core/bin/Release/netstandard2.1/ChessEngine.Core.xml publish/core/
	
	cd publish/core && rm -f ../ChessEngine.Core.zip && zip -r ../ChessEngine.Core.zip .