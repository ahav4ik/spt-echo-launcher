param(
    [Parameter(Mandatory=$true)]
    [string]$SptRuntime
)
$ErrorActionPreference='Stop'
$runtime=(Resolve-Path -LiteralPath $SptRuntime).Path
$destination=Join-Path $PSScriptRoot 'dist'
dotnet publish (Join-Path $PSScriptRoot 'SptLiveLauncher.csproj') -c Release -o $destination
if($LASTEXITCODE){throw 'Launcher publish failed'}
Move-Item -LiteralPath (Join-Path $destination 'SPT.LiveLauncher.exe') -Destination (Join-Path $destination 'SPT.Echo.Launcher.exe') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'assets/logo.png') -Destination $destination
$module=Join-Path $destination 'user/mods/SptEcho.SaveConfirmation'
dotnet build (Join-Path $PSScriptRoot 'server-mod/EchoSave.csproj') -c Release "-p:SptRuntime=$runtime" -o $module
if($LASTEXITCODE){throw 'Save confirmation module build failed'}
Write-Output "Built SPT ECHO in $destination"
