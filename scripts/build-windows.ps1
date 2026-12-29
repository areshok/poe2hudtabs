$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'windows/PoE2HUD.csproj'
$out = Join-Path $root 'dist/Windows'
dotnet publish $project -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
if (-not (Test-Path (Join-Path $out 'PoE2HUD.exe'))) { throw 'Missing executable' }
Copy-Item (Join-Path $root 'windows/README.txt') $out -Force
Write-Host "Ready: $out"
