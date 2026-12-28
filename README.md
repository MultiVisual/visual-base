# MultiVisuals

A starting point for client-side visual mods: menu, launcher, HUD, themes, configs and a set of effects.
It was pulled out of three of our own mods (Ari Visual, Rera Visual, SOTF Visual) so the next game does not start from an empty folder.

| C++17 layered menu | C# / Direct3D 9 menu |
|---|---|
| ![C++ menu](docs/images/menu-cpp.png) | ![C# menu](docs/images/menu-csharp.png) |

## What is in here

| Path | Contents |
|---|---|
| `templates/cpp-layered/` | C++17. Software-rendered glass menu in a layered window, DX11 HUD, Win32 launcher. No third-party libraries. |
| `templates/csharp-d3d9/` | C# 5 / .NET 4.8. Batched Direct3D 9 glass menu with blur and refraction, WinForms launcher. No NuGet. |
| `shaders/` | Color grade, depth-aware post stack (AO, shadows, bloom, rays, water, haze) and world-space snow. |
| `modules/csharp/` | Winter effects that only need four drawing calls: snowfall, lights, snow caps, Santa hat, noise texture. |
| `shared/` | Icon font, logo, `palettes.json`, icon map. |
| `docs/` | Design system, integration guide, effect catalogue. |
| `skills/visual-mod-base/` | The same rules packaged as a skill for coding agents. |

## Start a new mod

```powershell
.\new-visual.ps1 -Name "MyGame Visual" -Short "MyGame" -Stack cpp -Out "..\MyGameVisual"
```

Use `-Stack csharp` for the .NET template. Then replace `assets\logo.png`, add your tabs with the existing widgets and write the game adapter (see [docs/INTEGRATION.md](docs/INTEGRATION.md)).

### Which stack

- **`cpp`**: x64 games on any renderer (Unity, Unreal, DX11, DX12, Vulkan, OpenGL). The menu is its own window and never touches the game's graphics API.
- **`csharp`**: 32-bit .NET, XNA or Direct3D 9 games, where the menu is drawn inside the game's frame.

## Build and test

Everything can be checked without a game running.

C++ (needs Visual Studio C++ Build Tools and the Windows SDK):

```powershell
cd templates\cpp-layered
.\build.bat test
.\out\MenuDemo.exe
```

`out\test.exe configs|menu|overlay <dir>` and `out\launcher_test.exe <dir>` run the tests and write screenshots.

C# (uses the compiler that ships with Windows):

```powershell
powershell -ExecutionPolicy Bypass -File templates\csharp-d3d9\build.ps1
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --preview
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --shot .\tmp_shots
```

Shaders and modules:

```powershell
powershell -ExecutionPolicy Bypass -File shaders\build.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File modules\csharp\build.ps1
```

## Working with coding agents

`AGENTS.md`, `CLAUDE.md` and `GEMINI.md` point agents at [the skill](skills/visual-mod-base/SKILL.md), and `new-visual.ps1` copies them into each new project. To make the skill available everywhere, copy `skills/visual-mod-base` into `~/.claude/skills/`, `~/.codex/skills/` or `~/.gemini/skills/`.

## Scope

Cosmetics, HUD, comfort and performance settings, for games without anti-cheat. No aimbots, wallhacks, hidden-information ESP, anti-cheat bypasses or obfuscation. Every change a mod makes to a game has to be undone when it is switched off.

## Notes

- Menu and launcher strings in the templates are in Russian; code and documentation are in English.
- Third-party assets are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
- Private repository. No license has been granted yet.
