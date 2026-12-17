param([Parameter(Mandatory=$true)][string]$SptRuntime)
$ErrorActionPreference='Stop'
$runtime=(Resolve-Path -LiteralPath $SptRuntime).Path
$game=Split-Path $runtime
$destination=Join-Path $PSScriptRoot 'dist'
$launcher=Join-Path $destination 'SPT_Runtime'
$client=Join-Path $destination 'BepInEx/plugins/Echo.ExitGuard'
$version=dotnet --version
$sdkLine=dotnet --list-sdks | Where-Object { $_.StartsWith("$version [") } | Select-Object -First 1
if(!$sdkLine){throw 'Install .NET SDK 10 x64.'}
$base=$sdkLine.Split('[')[1].TrimEnd(']')
$compiler=Join-Path $base "$version/Roslyn/bincore/csc.dll"
dotnet publish (Join-Path $PSScriptRoot 'SptLiveLauncher.csproj') -c Release -o $launcher
if($LASTEXITCODE){throw 'Launcher publish failed'}
Move-Item -LiteralPath (Join-Path $launcher 'SPT.LiveLauncher.exe') -Destination (Join-Path $launcher 'SPT.Echo.Launcher.exe') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'assets/logo.png') -Destination $launcher
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'defaults.json') -Destination (Join-Path $launcher 'SptLiveLauncher.Plus.json')
$module=Join-Path $launcher 'user/mods/SptEcho.SaveConfirmation'
New-Item -ItemType Directory -Path $module -Force | Out-Null
dotnet build (Join-Path $PSScriptRoot 'server-mod/EchoSave.csproj') -c Release "-p:SptRuntime=$runtime"
if($LASTEXITCODE){throw 'Save confirmation module build failed'}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'server-mod/bin/Release/net10.0/SptEcho.SaveConfirmation.dll') -Destination $module
& (Join-Path $PSScriptRoot 'client-mod/build.ps1') -Game $game -Compiler $compiler -Dest $client
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination $destination
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README-release.txt') -Destination (Join-Path $destination 'README.txt')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'NAUDIO-LICENSE.txt') -Destination $destination
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'AUDIO-NOTICES.txt') -Destination $destination
Write-Output "Built SPT ECHO in $destination"
