# Builds the game into dist\CosmicMiner\  (Game.exe, Game-update.exe, game\)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$out = Join-Path $PSScriptRoot "dist\CosmicMiner"

# Keep version.txt so a rebuild doesn't look like a fresh install
$ver = Join-Path $out "version.txt"
$keepVer = if (Test-Path $ver) { Get-Content $ver -Raw } else { $null }
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$common = @("-c", "Release", "-r", "win-x64", "--self-contained",
            "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true",
            "-p:EnableCompressionInSingleFile=true", "-p:DebugType=None", "-p:DebugSymbols=false")

dotnet publish launcher\Launcher.csproj @common -o "$PSScriptRoot\dist\_launcher"
if ($LASTEXITCODE) { throw "Launcher build failed" }
dotnet publish updater\Updater.csproj @common -o "$PSScriptRoot\dist\_updater"
if ($LASTEXITCODE) { throw "Updater build failed" }

Copy-Item dist\_launcher\Game.exe $out
Copy-Item dist\_updater\Game-update.exe $out
Copy-Item game (Join-Path $out "game") -Recurse
if ($keepVer) { Set-Content $ver $keepVer -NoNewline }
Remove-Item dist\_launcher, dist\_updater -Recurse -Force

Write-Host "`nBuilt: $out" -ForegroundColor Green
Get-ChildItem $out | Format-Table Name, Length -AutoSize
