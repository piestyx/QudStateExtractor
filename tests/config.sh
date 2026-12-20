#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "$0")/.."
work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT

# Keep test C# out of the directories Qud scans and never read the user's .env.
cp core/{EnvHelper,Log,QudStateExtractorInit,ExportWriter,MiniJSON}.cs "$work/"
cp tests/Config.cs.txt "$work/Program.cs"
cp .env.template "$work/"
cd "$work"
cat > Config.csproj <<'PROJECT'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
</Project>
PROJECT
export DOTNET_CLI_HOME="$PWD" DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet build -c Release -o "$PWD/save/ModAssemblies"

mkdir -p "other cwd" "save/Mods/QudStateExtractor" "prebuilt/QudStateExtractor"
cp .env.template save/Mods/QudStateExtractor/.env
cp .env.template prebuilt/QudStateExtractor/.env
cp -r save/ModAssemblies prebuilt/QudStateExtractor/
cp -r save/ModAssemblies direct
cp .env.template direct/.env
cd "other cwd"
echo 'AGENT_FILE_PATH=wrong.json' > .env
dotnet ../save/ModAssemblies/Config.dll runtime
dotnet ../prebuilt/QudStateExtractor/ModAssemblies/Config.dll prebuilt
dotnet ../direct/Config.dll direct
for fixture in registered joined legacy invalid missing no-home; do
  dotnet ../save/ModAssemblies/Config.dll "$fixture"
done
