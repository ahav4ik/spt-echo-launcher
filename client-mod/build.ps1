param([string]$Game,[string]$Compiler,[string]$Dotnet="dotnet",[string]$Dest)
$ErrorActionPreference='Stop'
$managed=Join-Path $Game "EscapeFromTarkov_Data\Managed"
$refs=@("mscorlib","System","System.Core","netstandard","UnityEngine","UnityEngine.CoreModule","Assembly-CSharp","Comfort","Comfort.Unity","Sirenix.Serialization","UnityEngine.UI")|ForEach-Object {"/r:$managed\$_.dll"}
$refs+="/r:$Game\BepInEx\core\BepInEx.dll"
New-Item -ItemType Directory -Path $Dest -Force|Out-Null
& $Dotnet $Compiler /nologo /nostdlib /target:library /optimize+ /deterministic "/out:$Dest\Echo.ExitGuard.dll" @refs "$PSScriptRoot\ExitGuard.cs"
if($LASTEXITCODE){throw "ExitGuard build failed"}
