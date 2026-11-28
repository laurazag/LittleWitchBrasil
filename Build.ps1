param([Parameter(Mandatory=$true)][string]$GameFolder, [string]$LoaderFolder)
$ErrorActionPreference='Stop'
$managed=Join-Path $GameFolder 'LWIW_Data/Managed'
if (!$LoaderFolder) { $LoaderFolder=Join-Path $GameFolder 'BepInEx/core' }
$names=@('mscorlib.dll','netstandard.dll','System.dll','System.Core.dll','UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.AssetBundleModule.dll','UnityEngine.TextRenderingModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.ImageConversionModule.dll','Unity.InputSystem.dll','UnityEngine.TextCoreFontEngineModule.dll','Unity.Localization.dll','Unity.ResourceManager.dll','Unity.Addressables.dll','Unity.TextMeshPro.dll','DialogueSystem.dll','PixelCrushers.dll')
$refs=@($names | ForEach-Object {'/reference:'+(Join-Path $managed $_)})
$refs+='/reference:'+(Join-Path $LoaderFolder 'BepInEx.dll')
$refs+='/reference:'+(Join-Path $LoaderFolder '0Harmony.dll')
$resources=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'assets') -File | Where-Object {$_.Name -match '\.bin\.gz$|\.png$'} | ForEach-Object {'/resource:'+$_.FullName+',LittleWitchBrasil.'+$_.Name})
$out=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$sources=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
& (Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe') /noconfig /nologo /target:library /optimize+ /nostdlib+ ('/out:'+(Join-Path $out 'LittleWitchBrasil.Translation.dll')) $refs $resources $sources
if($LASTEXITCODE -ne 0){throw 'Translation plugin build failed'}
Get-FileHash -LiteralPath (Join-Path $out 'LittleWitchBrasil.Translation.dll') -Algorithm SHA256
