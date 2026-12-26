param([string]$Destination)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
if(!$Destination){ $Destination=Join-Path $projectRoot 'Builds\Desktop\Sakura Slice.exe' }
$buildFolder=Split-Path -Parent ([IO.Path]::GetFullPath($Destination))
[IO.Directory]::CreateDirectory($buildFolder) | Out-Null
$assetsRoot=Join-Path $projectRoot 'Assets\Resources\SakuraSlice'
$scriptRoot=Join-Path $projectRoot 'Assets\SakuraSlice\Scripts'
$stage=Join-Path $buildFolder 'DesktopIntermediate'
[IO.Directory]::CreateDirectory($stage) | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$flags=@('/nologo','/target:winexe','/optimize+','/unsafe','/platform:x64','/codepage:65001','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll',"/out:$Destination")
$icon=Join-Path $PSScriptRoot 'Sakura.ico'
if(Test-Path -LiteralPath $icon){$flags+="/win32icon:$icon"}
$domain=Get-ChildItem -LiteralPath (Join-Path $scriptRoot 'Domain') -Filter '*.cs' -File | ForEach-Object FullName
$native=Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | ForEach-Object FullName
# Reuse the scene authoring routines and rig directly with our desktop transform tree.
$art=Join-Path $scriptRoot 'Visuals'
$adapted=@()
foreach($visualFile in @('RestaurantView.cs','Props.cs','CharacterArt.cs')){
    $source=[IO.File]::ReadAllText((Join-Path $art $visualFile)).Replace('using UnityEngine;','using System;')
    $source=[regex]::Replace($source,'(?s)public static void ColliderAt\([^{]+\{.*?\r?\n        \}', 'public static void ColliderAt(Transform parent, Vector3 position, Vector3 size) { }')
    $source=$source.Replace('.gameObject.SetActive(','.SetActive(').Replace('.gameObject.activeSelf','.activeSelf')
    $target=Join-Path $stage $visualFile
    [IO.File]::WriteAllText($target,$source)
    $adapted+=$target
}
$paletteText=[IO.File]::ReadAllText((Join-Path $art 'ArtPalette.cs'))
$matchesPalette=[regex]::Matches($paletteText,'\{\s*"([A-Za-z0-9]+)"\s*,\s*"#([A-Fa-f0-9]{6})"\s*\}')
$paletteSource='namespace SakuraSlice { public sealed partial class ArtPalette { static readonly System.Collections.Generic.Dictionary<string,int> Colors=new System.Collections.Generic.Dictionary<string,int>{'
foreach($entry in $matchesPalette){ $paletteSource += '{"'+$entry.Groups[1].Value+'",0x'+$entry.Groups[2].Value+'},' }
$paletteSource+='}; } }'
$paletteFile=Join-Path $stage 'PaletteDefaults.cs'
[IO.File]::WriteAllText($paletteFile,$paletteSource)
$adapted+=$paletteFile
$include=@('Meshes\*.obj','Audio\*.wav','UI\*.png','Fonts\OFL.txt','Characters\*.bytes')
foreach($pattern in $include){
    foreach($item in (Get-ChildItem -Path (Join-Path $assetsRoot $pattern) -File)){
        $flags+='/resource:'+$item.FullName+',Cafe.'+$item.Name
    }
}
& $compiler $flags $domain $native $adapted
if($LASTEXITCODE -ne 0){throw "Desktop build failed. Compiler exit $LASTEXITCODE"}
Get-Item -LiteralPath $Destination | Format-List Name,Length
