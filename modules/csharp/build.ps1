# Builds the module preview with the C# 5 compiler that ships with Windows and renders out\winter.png.
$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /warn:4 /target:exe "/out:$out\preview.exe" /r:System.Drawing.dll (Join-Path $PSScriptRoot 'Winter.cs') (Join-Path $PSScriptRoot 'Preview.cs')
if ($LASTEXITCODE -ne 0) { throw 'module build failed' }
& "$out\preview.exe" (Join-Path $out 'winter.png')
if ($LASTEXITCODE -ne 0) { throw 'preview failed' }
