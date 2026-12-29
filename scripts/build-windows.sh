#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ -x .tools/dotnet/dotnet ]]; then
  export DOTNET_ROOT="$PWD/.tools/dotnet"
  export PATH="$DOTNET_ROOT:$PATH"
fi
command -v dotnet >/dev/null || { echo "Install .NET SDK 10 (see README.md)" >&2; exit 1; }
dotnet publish windows/PoE2HUD.csproj -c Release -r win-x64 --self-contained true -p:UseSharedCompilation=false -o "$PWD/dist/Windows" "$@"
test -s dist/Windows/PoE2HUD.exe
cp windows/README.txt dist/Windows/
