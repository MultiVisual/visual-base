# Builds the C# 5 (.NET 4.8 / Direct3D 9) MultiVisuals base using Windows' built-in csc.exe.
param([string]$Out = (Join-Path $PSScriptRoot 'out\VisualBaseCSharp.exe'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$outDir = Split-Path $Out
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }

# Regenerate app.ico from assets\logo.png so rebranding only needs a new PNG.
$logoPath = Join-Path $PSScriptRoot 'assets\logo.png'
$iconPath = Join-Path $PSScriptRoot 'assets\app.ico'
$logo = [Drawing.Image]::FromFile($logoPath)
function New-IconImage([int]$s) {
    $b = New-Object Drawing.Bitmap $s, $s, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($b)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $w = $s * $logo.Width / $logo.Height
    $g.DrawImage($logo, [single](($s - $w) / 2), [single]0, [single]$w, [single]$s)
    $m = New-Object IO.MemoryStream
    $b.Save($m, [Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $b.Dispose()
    , $m.ToArray()
}
$sizes = 256, 48, 32, 16
$images = foreach ($s in $sizes) { , (New-IconImage $s) }
$w = New-Object IO.BinaryWriter ([IO.File]::Create($iconPath))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $w.Write([byte]($sizes[$i] % 256)); $w.Write([byte]($sizes[$i] % 256)); $w.Write([uint16]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $w.Write([byte[]]$image) }
$w.Close()
$logo.Dispose()

$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$sources = Get-ChildItem $PSScriptRoot -Filter *.cs -Recurse | Where-Object { $_.FullName -notmatch '\\out\\' } | ForEach-Object { $_.FullName }
$res = @(
    "/resource:$PSScriptRoot\assets\icons.ttf,icons.ttf",
    "/resource:$PSScriptRoot\assets\logo.png,logo.png"
)
& $csc /nologo /codepage:65001 /target:winexe /platform:x86 /unsafe /optimize+ /warn:4 "/win32icon:$iconPath" "/win32manifest:$PSScriptRoot\app.manifest" $res "/out:$Out" $sources
if ($LASTEXITCODE -ne 0) { throw 'C# build failed' }
Get-Item $Out | Select-Object FullName, Length
