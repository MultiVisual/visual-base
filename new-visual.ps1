<#
.SYNOPSIS
    Creates a new MultiVisuals project from either the C++17 layered template or the C# D3D9 template.
.EXAMPLE
    .\new-visual.ps1 -Name "MyGame Visual" -Short "MyGame" -Stack cpp -Out "..\MyGameVisual"
    .\new-visual.ps1 -Name "Retro Visual" -Short "Retro" -Stack csharp -Out "..\RetroVisual"
#>
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [Parameter(Mandatory = $true)][string]$Short,
    [string]$Subtitle = "Визуальный мод, v1.0",
    [Parameter(Mandatory = $true)][ValidateSet('cpp', 'csharp')][string]$Stack,
    [Parameter(Mandatory = $true)][string]$Out
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$tpl = if ($Stack -eq 'cpp') { Join-Path $root 'templates\cpp-layered' } else { Join-Path $root 'templates\csharp-d3d9' }
if (-not (Test-Path $tpl)) { throw "Template not found: $tpl" }

$target = [IO.Path]::GetFullPath($Out)
if (Test-Path $target) {
    $items = Get-ChildItem -Force $target
    if ($items.Count -gt 0) { throw "Target directory is not empty: $target" }
}
New-Item -ItemType Directory -Force -Path $target | Out-Null

# Copy template files (skip any stray out\ artifacts)
Get-ChildItem -Path $tpl -Recurse -File | Where-Object { $_.FullName -notmatch '\\out\\' } | ForEach-Object {
    $rel = $_.FullName.Substring($tpl.Length + 1)
    $dst = Join-Path $target $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $dst) | Out-Null
    Copy-Item $_.FullName $dst -Force
}

$safeId = ($Short -replace '[^A-Za-z0-9]', '')
if ([string]::IsNullOrEmpty($safeId)) { $safeId = 'CustomVisual' }
$folderName = "${safeId}Visual"
$tag = 'Visual'
if ($Name -match '\s+(\S+)$') { $tag = $Matches[1] }

if ($Stack -eq 'cpp') {
    $brandPath = Join-Path $target 'brand.h'
    $text = @"
// Central branding for this visual mod.
#pragma once

#define APP_NAME           L"$Name"
#define APP_SHORT          L"$Short"
#define APP_TAG            L"$tag"
#define APP_SUBTITLE       L"$Subtitle"
#define APP_FOLDER         L"$folderName"
#define APP_INI_NAME       L"$folderName.ini"
#define APP_VERSION        L"1.0"
#define APP_WINDOW_CLASS   L"${folderName}Menu"
#define APP_LAUNCHER_CLASS L"${folderName}Launcher"
#define APP_MUTEX          L"Local\\${folderName}.Window"
"@
    [IO.File]::WriteAllText($brandPath, $text, (New-Object Text.UTF8Encoding $false))
} else {
    $brandPath = Join-Path $target 'Brand.cs'
    $text = @"
namespace VisualBase
{
    /// <summary>Central branding for this visual mod.</summary>
    static class Brand
    {
        public const string Name = "$Name";
        public const string ShortName = "$Short";
        public const string Tag = "$tag";
        public const string Subtitle = "$Subtitle";
        public const string DataFolderName = "$folderName";
        public const string IniFileName = "$folderName.ini";
        public const string LogFileName = "$folderName.log";
        public const string MutexName = "Local\\${folderName}_window";
        public const string Version = "1.0";
        public const string TargetProcessName = "";
    }
}
"@
    [IO.File]::WriteAllText($brandPath, $text, (New-Object Text.UTF8Encoding $false))
}

# Copy AI skill and project docs so Claude, Codex, and Gemini immediately recognize this as a visual mod
foreach ($doc in @('AGENTS.md', 'CLAUDE.md', 'GEMINI.md')) {
    Copy-Item (Join-Path $root $doc) (Join-Path $target $doc) -Force
}
New-Item -ItemType Directory -Force -Path (Join-Path $target 'docs') | Out-Null
foreach ($doc in @('DESIGN_SYSTEM.md', 'INTEGRATION.md', 'EFFECTS.md')) {
    Copy-Item (Join-Path $root "docs\$doc") (Join-Path $target "docs\$doc") -Force
}
New-Item -ItemType Directory -Force -Path (Join-Path $target 'shared') | Out-Null
Copy-Item (Join-Path $root 'shared\icons_map.md') (Join-Path $target 'shared\icons_map.md') -Force
Copy-Item (Join-Path $root 'shared\palettes.json') (Join-Path $target 'shared\palettes.json') -Force
New-Item -ItemType Directory -Force -Path (Join-Path $target 'skills\visual-mod-base') | Out-Null
Copy-Item (Join-Path $root 'skills\visual-mod-base\SKILL.md') (Join-Path $target 'skills\visual-mod-base\SKILL.md') -Force

Write-Host "Scaffolded '$Name' ($Stack) -> $target" -ForegroundColor Green
if ($Stack -eq 'cpp') {
    Write-Host "Build: cd `"$target`" ; .\build.bat test"
} else {
    Write-Host "Build: powershell -ExecutionPolicy Bypass -File `"$target\build.ps1`""
}
