# Builds ReverseDetent.dll with the C# compiler that ships with Windows, and runs the lever tests.
# Add -Install to copy it into the game's BepInEx plugins folder.
param(
    [string]$Game = "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option",
    [switch]$Install
)
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$here = $PSScriptRoot
$out = Join-Path $here 'bin'
New-Item -ItemType Directory -Force $out | Out-Null

& $csc /nologo /out:"$out\LeverTests.exe" "$here\Lever.cs" "$here\Chimera.cs" "$here\LeverTests.cs"
if ($LASTEXITCODE) { throw 'Test build failed' }
& "$out\LeverTests.exe"
if ($LASTEXITCODE) { throw 'Lever tests failed' }

$managed = "$Game\NuclearOption_Data\Managed"
$refs = @("$Game\BepInEx\core\BepInEx.dll", "$Game\BepInEx\core\0Harmony.dll") + (
    'netstandard', 'Assembly-CSharp', 'Rewired_Core', 'Mirage', 'Unity.TextMeshPro', 'UnityEngine.UI',
    'UnityEngine', 'UnityEngine.CoreModule' | ForEach-Object { "$managed\$_.dll" })
& $csc /nologo /target:library /optimize+ /nowarn:1684,1701,1702 /out:"$out\ReverseDetent.dll" ($refs | ForEach-Object { "/reference:$_" }) "$here\Lever.cs" "$here\Chimera.cs" "$here\Plugin.cs"
if ($LASTEXITCODE) { throw 'Mod build failed' }
Write-Output "Built $out\ReverseDetent.dll"

if ($Install) {
    $dest = "$Game\BepInEx\plugins\ReverseDetent"
    New-Item -ItemType Directory -Force $dest | Out-Null
    Copy-Item "$out\ReverseDetent.dll" $dest -Force
    Write-Output "Installed to $dest"
}
