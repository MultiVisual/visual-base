# Compiles every shader in this folder with fxc from the Windows SDK into shaders\out.
param([string]$Out = (Join-Path $PSScriptRoot 'out'))
$ErrorActionPreference = 'Stop'

$fxc = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\fxc.exe" -ErrorAction SilentlyContinue |
    Sort-Object FullName | Select-Object -Last 1
if (-not $fxc) { throw 'fxc.exe not found: install the Windows 10/11 SDK' }
New-Item -ItemType Directory -Force -Path $Out | Out-Null

$jobs = @(
    @('color_grade', 'ps_3_0', 'Pixel'),
    @('depth_post', 'ps_3_0', 'Occlusion'),
    @('depth_post', 'ps_3_0', 'Smooth'),
    @('depth_post', 'ps_3_0', 'Bright'),
    @('depth_post', 'ps_3_0', 'Blur'),
    @('depth_post', 'ps_3_0', 'Rays'),
    @('depth_post', 'ps_3_0', 'Final'),
    @('world_snow', 'vs_3_0', 'Vertex'),
    @('world_snow', 'ps_3_0', 'Pixel')
)
foreach ($job in $jobs) {
    $name, $shaderProfile, $entry = $job
    $ext = if ($shaderProfile -like 'vs*') { 'vso' } else { 'pso' }
    $target = Join-Path $Out "$name`_$($entry.ToLower()).$ext"
    & $fxc.FullName /nologo /O3 /T $shaderProfile /E $entry /Fo $target (Join-Path $PSScriptRoot "$name.hlsl") | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Failed: $name $entry" }
    Write-Host "ok  $name $entry"
}
