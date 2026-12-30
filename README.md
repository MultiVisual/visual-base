<div align="center">

<img src="shared/logo.png" alt="MultiVisuals Base Logo" width="140" />

# MultiVisuals Base

**Reusable foundation for client-side visual mods — dual C++17 & C# D3D9 Liquid Glass menu templates, launchers, HLSL shaders, winter effects, and a one-command project scaffolder.**

[![English](https://img.shields.io/badge/lang-English-FF387C?style=flat-square)](README.md)
[![Українська](https://img.shields.io/badge/lang-%D0%A3%D0%BA%D1%80%D0%B0%D1%97%D0%BD%D1%81%D1%8C%D0%BA%D0%B0-1E1F26?style=flat-square)](README.uk.md)
[![Русский](https://img.shields.io/badge/lang-%D0%A0%D1%83%D1%81%D1%81%D0%BA%D0%B8%D0%B9-1E1F26?style=flat-square)](README.ru.md)

<p>
  <img src="https://img.shields.io/badge/Templates-C%2B%2B17_%7C_C%23_D3D9-FF387C?style=for-the-badge" alt="Templates" />
  <img src="https://img.shields.io/badge/Shaders-HLSL_Pack-FFB03A?style=for-the-badge" alt="HLSL Shaders" />
  <img src="https://img.shields.io/badge/License-All_Rights_Reserved-1E1F26?style=for-the-badge" alt="License" />
  <img src="https://img.shields.io/badge/Platform-Windows_10%2F11-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/Deps-Zero_Third--Party-2EA44F?style=for-the-badge" alt="Zero Dependencies" />
  <a href="https://discord.gg/PhByFpv6pc"><img src="https://img.shields.io/badge/Discord-Join_Community-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Discord" /></a>
</p>

**[Scaffold](#scaffold)** • **[Showcase](#showcase)** • **[Features](#features)** • **[Build & Preview](#build)** • **[Structure](#architecture)** • **[Docs](#community)**

</div>

---

<a id="scaffold"></a>
## ⚡ Start a New Visual Mod

Extracted from **Ari Visual**, **Rera Visual**, and **SOTF Visual** so new game mods never start from an empty folder.

```powershell
# C++17 layered template (x64 — Unity, Unreal, DX11, DX12, Vulkan, OpenGL)
.\new-visual.ps1 -Name "MyGame Visual" -Short "MyGame" -Stack cpp -Out "..\MyGameVisual"

# C# 5 / .NET 4.8 D3D9 template (x86 — .NET, XNA, Direct3D 9)
.\new-visual.ps1 -Name "Retro Visual" -Short "Retro" -Stack csharp -Out "..\RetroVisual"
```

After scaffolding, swap `assets\logo.png`, add tabs with the built-in widgets, and implement the game adapter (see [`docs/INTEGRATION.md`](docs/INTEGRATION.md)).

| Stack Flag | Best For | Rendering Approach | External Deps |
| :--- | :--- | :--- | :--- |
| **`cpp`** | x64 games on any renderer (DX11/DX12/Vulkan/OpenGL/Unity/Unreal) | Separate software-rendered layered window + optional DX11 HUD | Zero third-party libs |
| **`csharp`** | 32-bit .NET, XNA, or Direct3D 9 games | Batched D3D9 glass menu with blur & refraction + WinForms launcher | Zero NuGet packages |

> [!NOTE]
> **Strict scope:** Cosmetics, HUD, comfort, and performance settings for games without anti-cheat. No aimbots, wallhacks, hidden-info ESP, anti-cheat bypasses, or obfuscation. Every change to a game must be fully reversible.

---

<a id="showcase"></a>
## 🖼️ Showcase

| C++17 Layered Glass Menu | C# / Direct3D 9 Glass Menu |
| :---: | :---: |
| <img src="docs/images/menu-cpp.png" alt="C++17 layered menu" width="460" /> | <img src="docs/images/menu-csharp.png" alt="C# D3D9 menu" width="460" /> |

---

<a id="features"></a>
## ✨ Key Features

- **🧱 Dual Production Templates** — `templates/cpp-layered/` (C++17, layered window + DX11 HUD + Win32 launcher) and `templates/csharp-d3d9/` (C# 5 / .NET 4.8, batched D3D9 glass + WinForms launcher).
- **🪟 Liquid Glass Design System** — Unified geometry, rim-lit refraction, 15 shared palettes (`shared/palettes.json`) + custom HSV gradient picker, animated stretch toggles, and optical Cyrillic/Latin centering.
- **🌈 Reusable HLSL Shader Pack** — Standalone `color_grade.hlsl`, `depth_post.hlsl` (AO, shadows, bloom, god rays, water, haze), and `world_snow.hlsl`.
- **❄️ 4-Call C# Winter Module** — Drop-in `modules/csharp/Winter.cs` adding snowfall, garlands, snow caps, Santa hats, and procedural noise texture with only four draw primitives.
- **🧪 Offline Preview & Screenshot Runners** — Test menus, launchers, shaders, and configs without running any game.
- **🤖 Built-In Coding Agent Skill** — Includes `AGENTS.md`, `CLAUDE.md`, `GEMINI.md`, and `skills/visual-mod-base/SKILL.md` so AI coding agents instantly follow the design system and architecture rules.

---

<a id="build"></a>
## 🛠️ Build & Preview (No Game Required)

**C++17 Template** (requires Visual Studio C++ Build Tools & Windows SDK):

```powershell
cd templates\cpp-layered
.\build.bat test
.\out\MenuDemo.exe

# Automated tests & PNG screenshots
.\out\test.exe configs .\tmp_shots
.\out\test.exe menu .\tmp_shots
.\out\test.exe overlay .\tmp_shots
.\out\launcher_test.exe .\tmp_shots
```

**C# / D3D9 Template** (uses the C# compiler built into Windows):

```powershell
powershell -ExecutionPolicy Bypass -File templates\csharp-d3d9\build.ps1
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --preview
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --shot .\tmp_shots
```

**HLSL Shaders & Winter Module:**

```powershell
powershell -ExecutionPolicy Bypass -File shaders\build.ps1
powershell -ExecutionPolicy Bypass -File modules\csharp\build.ps1
```

<details>
<summary><b>🤖 Using the Included AI Agent Skill</b></summary>

`new-visual.ps1` automatically copies `AGENTS.md`, `CLAUDE.md`, `GEMINI.md`, and `skills/visual-mod-base/SKILL.md` into every new project.
To make the skill globally available across your workspace, copy `skills/visual-mod-base` into `~/.claude/skills/`, `~/.codex/skills/`, or `~/.gemini/skills/`.

</details>

---

<a id="architecture"></a>
## 📂 Repository Structure

| Path | Contents |
| :--- | :--- |
| `new-visual.ps1` | One-command project generator (`-Name`, `-Short`, `-Stack`, `-Out`) |
| `templates/cpp-layered/` | C++17 software-rendered layered glass menu, DX11 HUD, Win32 launcher |
| `templates/csharp-d3d9/` | C# 5 / .NET 4.8 batched D3D9 glass menu, WinForms launcher, drag HUD |
| `shaders/` | `color_grade.hlsl`, `depth_post.hlsl`, `world_snow.hlsl`, compiler script |
| `modules/csharp/` | `Winter.cs` reusable seasonal effects + preview harness |
| `shared/` | Font Awesome icon font, logo, `palettes.json`, `icons_map.md` |
| `docs/` | `DESIGN_SYSTEM.md`, `INTEGRATION.md`, `EFFECTS.md`, preview images |
| `skills/visual-mod-base/` | Reusable rules packaged as an agent skill |

---

<a id="community"></a>
## 📚 Documentation & Links

<div align="center">

[![Discord](https://img.shields.io/badge/Discord-Multi_Visual-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/PhByFpv6pc)
[![Design System](https://img.shields.io/badge/Docs-Design_System-FF387C?style=for-the-badge&logo=readthedocs&logoColor=white)](docs/DESIGN_SYSTEM.md)
[![Integration Guide](https://img.shields.io/badge/Docs-Integration-FFB03A?style=for-the-badge&logo=readthedocs&logoColor=111216)](docs/INTEGRATION.md)
[![Effect Catalogue](https://img.shields.io/badge/Docs-Effects-3B82F6?style=for-the-badge&logo=readthedocs&logoColor=white)](docs/EFFECTS.md)
[![MultiVisual Profile](https://img.shields.io/badge/MultiVisual-GitHub_Profile-181717?style=for-the-badge&logo=github)](https://github.com/MultiVisual)
[![Third-Party](https://img.shields.io/badge/Credits-Notices-1E1F26?style=for-the-badge)](THIRD_PARTY_NOTICES.md)

</div>

---

<div align="center">
  <sub>Template UI strings are in Russian; code and documentation are in English. Third-party fonts are credited in <a href="THIRD_PARTY_NOTICES.md">THIRD_PARTY_NOTICES.md</a>. Private repository — all rights reserved.</sub>
</div>
