---
name: visual-mod-base
description: Build client-side visual, cosmetic, HUD, comfort and graphics-optimization mods for games without anti-cheat on the MultiVisuals base (C++17 layered and C# Direct3D 9 templates). Use when creating, styling, extending or debugging a "Visual" project or its menu, launcher, config, HUD, shader or effect code.
---

# Visual mod base

## Scope

In scope:
- Menus, launchers, themes, custom cursors.
- Sky, weather, seasonal decoration, vignette, color grading, post processing.
- Cosmetic character and item styling, local or shared between consenting friends.
- HUD: watermark, FPS, clock, compass, coordinates, speedometer, media player, toasts, crosshair.
- Comfort: field of view, zoom, brightness for dark scenes, UI scale, blur reduction.
- Performance: LOD distance, foliage/grass/rain/shadow/cloud toggles, render scale, frame-time auto tuning.
- INI profiles under `%AppData%\MultiVisuals\<AppFolder>\`, screenshot test harnesses.

Out of scope, never implement:
- Anti-cheat bypasses, stealth, obfuscation, hiding from security software.
- Aimbots, triggerbots, wallhacks, ESP for hidden information, speed or god mode, packet spoofing, economy exploits.
- Changes to a game that cannot be cleanly reverted.

A launcher, overlay or render hook alone does not make a project a cheat.

## Stacks

| Stack | Path | When |
|---|---|---|
| C++17 | `templates/cpp-layered/` | x64 games on any renderer; the menu is a separate layered window, plus a DX11 HUD |
| C# 5 / D3D9 | `templates/csharp-d3d9/` | 32-bit .NET, XNA or Direct3D 9 games; menu drawn in the game's frame |

## Rules

Full detail in `docs/DESIGN_SYSTEM.md`. Keep:
- Menu `860 x 640`, radius `44`, sidebar `234`, header `100`, card radius `24..26`, padding `20`, tile radius `22`.
- Launcher `460 x 424`, `#111216` with four light orbs, status card `r = 34`, action button `Sun -> Dusk`.
- The 15 palettes of `shared/palettes.json`, in order.
- Bahnschrift, Font Awesome 5 Solid, optical centering by the measured pixels of Cyrillic `Н`.
- Sliding candy tab indicator, stretching toggle knob, growing slider thumb, 5 quick swatches in the sidebar.
- Atomic INI writes, sanitised Windows reserved names, two-click confirmation before overwrite or delete.

## Workflow

1. Scaffold: `.\new-visual.ps1 -Name "MyGame Visual" -Short "MyGame" -Stack cpp -Out "..\MyGameVisual"` (or `-Stack csharp`).
2. Rebrand `brand.h` or `Brand.cs`, replace `assets\logo.png`.
3. Add tabs with the existing widgets (`widgets.h`, `Ui\Widgets.cs`).
4. Check `docs/EFFECTS.md` before writing an effect from scratch.
5. Put all game-specific code in one reversible adapter (`docs/INTEGRATION.md`).
6. Verify without the game:
   - C++: `build.bat test`, then `out\test.exe configs|menu|overlay <dir>` and `out\launcher_test.exe <dir>`.
   - C#: `build.ps1`, then `out\VisualBaseCSharp.exe --shot <dir>`.
   - Open the PNGs and look at them.

## Code notes

- C++: put `namespace Gdiplus { using std::min; using std::max; }` before `<gdiplus.h>`, call `(std::min)` / `(std::max)`, build with `/MT /utf-8 /std:c++17`.
- C#: the Windows `csc.exe` is C# 5: no string interpolation, `out var`, `nameof`, `?.` or expression-bodied members.
