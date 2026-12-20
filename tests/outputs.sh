#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "$0")/.."
work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT

# Only the disposable copy has compilable test sources. Qud can compile the mod tree.
cp core/{ExportWriter,MiniJSON,ReflectionHelpers}.cs \
   exporters/{MergeHelpers,UIStateExporter}.cs \
   scrapers/{QuickKeyScraper,BottomBarScraper,MenuItemHelpers,StringHelpers}.cs \
   patches/{DialogueAndPopupPatches,StatusScreensHubPatch}.cs "$work/"
cp tests/OutputFixtures.cs.txt "$work/Fixtures.cs"
cp tests/Outputs.cs.txt "$work/Program.cs"
cd "$work"
cat > Outputs.csproj <<'PROJECT'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
</Project>
PROJECT
export DOTNET_CLI_HOME="$PWD" DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet run -c Release -- "$@"
