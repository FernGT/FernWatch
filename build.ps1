param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Gorilla Tag",
    [switch]$Install
)
$ErrorActionPreference = "Stop"
$managed = Join-Path $GameDir "Gorilla Tag_Data\Managed"
$core = Join-Path $GameDir "BepInEx\core"
$out = Join-Path $PSScriptRoot "FernWatch.dll"
$refs = @("mscorlib", "netstandard", "System", "System.Core", "Assembly-CSharp", "Unity.InputSystem",
    "UnityEngine", "UnityEngine.CoreModule", "UnityEngine.PhysicsModule",
    "UnityEngine.ImageConversionModule", "UnityEngine.VRModule", "UnityEngine.XRModule", "UnityEngine.UI", "UnityEngine.UIModule",
    "UnityEngine.TextRenderingModule", "UnityEngine.UnityWebRequestModule", "UnityEngine.VideoModule", "UnityEngine.AudioModule", "UnityEngine.JSONSerializeModule", "Unity.TextMeshPro", "PhotonUnityNetworking", "PhotonRealtime", "Photon3Unity3D", "PhotonVoice", "PhotonVoice.API", "PhotonVoice.PUN") |
    ForEach-Object { "/r:" + (Join-Path $managed "$_.dll") }
$refs += @("BepInEx", "0Harmony") | ForEach-Object { "/r:" + (Join-Path $core "$_.dll") }

& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /nowarn:1701 /noconfig /nostdlib+ /target:library /optimize+ "/out:$out" "/resource:$(Join-Path $PSScriptRoot 'FernWatch.png'),FernWatch.png" "/resource:$(Join-Path $PSScriptRoot 'FernBoard.png'),FernBoard.png" "/resource:$(Join-Path $PSScriptRoot 'Shork.mesh'),Shork.mesh" "/resource:$(Join-Path $PSScriptRoot 'Shork.jpg'),Shork.jpg" $refs (Get-ChildItem $PSScriptRoot -Filter *.cs).FullName
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $out"

if ($Install) {
    Copy-Item $out (Join-Path $GameDir "BepInEx\plugins\FernWatch.dll") -Force
    Write-Host "Installed to BepInEx\plugins"
}
