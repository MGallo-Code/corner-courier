# Builds the single-file Windows app that users download.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
dotnet publish "$root/src/CornerCourier" -c Release -r win-x64 --self-contained -o "$root/artifacts" `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Get-Item "$root/artifacts/CornerCourier.exe" | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB) } }
