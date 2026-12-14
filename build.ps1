param(
    [Parameter(Mandatory=$true)]
    [string]$SptRuntime
)

$ErrorActionPreference = 'Stop'

$runtime = (Resolve-Path -LiteralPath $SptRuntime).Path
$dist = Join-Path $PSScriptRoot 'dist'
$destination = Join-Path $dist 'SPT_Runtime'
$project = Join-Path $PSScriptRoot 'SptLiveLauncher.csproj'

[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [string]$projectXml.Project.PropertyGroup.Version

if (Test-Path -LiteralPath $destination) {
    Remove-Item -LiteralPath $destination -Recurse -Force
}

New-Item -ItemType Directory -Path $destination -Force | Out-Null

dotnet publish $project -c Release -o $destination

if ($LASTEXITCODE) {
    throw 'Launcher publish failed'
}

Move-Item -LiteralPath (Join-Path $destination 'SPT.LiveLauncher.exe') -Destination (Join-Path $destination 'SPT.Echo.Launcher.exe') -Force

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'assets/logo.png') -Destination $destination

$module = Join-Path $destination 'user/mods/SptEcho.SaveConfirmation'

dotnet build (Join-Path $PSScriptRoot 'server-mod/EchoSave.csproj') -c Release "-p:SptRuntime=$runtime" -o $module

if ($LASTEXITCODE) {
    throw 'Save confirmation module build failed'
}

$readme = Join-Path $dist 'README.txt'

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README-release.txt') -Destination $readme -Force

$archive = Join-Path $dist "SPT.Echo.Launcher-$version.zip"

Compress-Archive -LiteralPath @($destination, $readme) -DestinationPath $archive -Force

Write-Output "Built SPT ECHO in $destination"
Write-Output "Release archive: $archive"
