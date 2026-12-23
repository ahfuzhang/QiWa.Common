
COVERAGE_RAW    = build/coverage-raw
COVERAGE_REPORT = build/coverage-report

new:
	dotnet new sln -n "QiWa.Common"

test:
	dotnet test Tests/QiWa.Common.Tests/QiWa.Common.Tests.csproj --verbosity minimal

coverage:
	rm -rf $(COVERAGE_RAW) $(COVERAGE_REPORT)
	dotnet test Tests/QiWa.Common.Tests/QiWa.Common.Tests.csproj \
		--verbosity minimal \
		--collect:"XPlat Code Coverage" \
		--results-directory $(COVERAGE_RAW)
	which reportgenerator > /dev/null 2>&1 || \
		dotnet tool install --global dotnet-reportgenerator-globaltool
	reportgenerator \
		"-reports:$(COVERAGE_RAW)/**/coverage.cobertura.xml" \
		"-targetdir:$(COVERAGE_REPORT)" \
		"-reporttypes:Html"
	@echo ""
	@echo "Coverage report: $(COVERAGE_REPORT)/index.html"

VER=0.2.6

# not use opt: -p:SymbolPackageFormat=snupkg
# .pdb 打进主包由 csproj 中的 AllowedOutputExtensionsInPackageBuildOutputFolder 控制，
# 不要在这里用 -p: 传：命令行值会覆盖 SDK 默认的 .dll/.xml，且 %3b 不会被当成分隔符，
# 导致 lib/ 为空（0.2.5 就是这样坏掉的）。
pack:
	dotnet pack -c Release -p:PackageVersion=$(VER) \
	--no-restore \
	-p:DebugType=portable \
	-p:DebugSymbols=true \
	-p:IncludeSymbols=false \
	-p:EmbedAllSources=true
	@unzip -l bin/Release/QiWa.Common.$(VER).nupkg | grep -q 'lib/.*QiWa.Common.dll' || \
		(echo "ERROR: QiWa.Common.$(VER).nupkg has no lib/*.dll" && exit 1)

# make push KEY=$(cat app_key.txt)
push:
	dotnet nuget push bin/Release/QiWa.Common.$(VER).nupkg --skip-duplicate \
		--api-key $(KEY) \
		--source https://api.nuget.org/v3/index.json

# 	dotnet nuget push bin/Release/QiWa.Common.$(VER).snupkg --skip-duplicate \
# 		--api-key $(KEY) \
# 		--source https://api.nuget.org/v3/index.json

fmt:
	dotnet format QiWa.Common.csproj

lint:
	dotnet format whitespace QiWa.Common.csproj --verify-no-changes --verbosity diagnostic  && \
	dotnet format style QiWa.Common.csproj --severity warn --verify-no-changes --verbosity diagnostic  && \
	dotnet format analyzers QiWa.Common.csproj --verify-no-changes --severity info --verbosity diagnostic 
	# dotnet format analyzers QiWa.Common.csproj --verify-no-changes --severity warn --verbosity diagnostic 

install_analyzer:
	dotnet add QiWa.Common.csproj package Microsoft.VisualStudio.Threading.Analyzers
	dotnet add QiWa.Common.csproj package AsyncFixer
	dotnet add QiWa.Common.csproj package Meziantou.Analyzer
