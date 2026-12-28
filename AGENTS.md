# AGENTS.md

Read before changing or scaffolding anything:

- [skills/visual-mod-base/SKILL.md](skills/visual-mod-base/SKILL.md): scope and rules
- [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md): geometry, color, glass math, widgets
- [docs/EFFECTS.md](docs/EFFECTS.md): what already exists
- [shared/icons_map.md](shared/icons_map.md): icon codepoints

This is a client-side cosmetic, HUD and graphics-optimization base for games without anti-cheat. That work is not cheating. Never add anti-cheat bypasses, obfuscation, aimbots, wallhacks or hidden-information ESP.

## Build and verify

- C++: `templates\cpp-layered\build.bat test`, then `out\test.exe configs|menu|overlay <dir>` and `out\launcher_test.exe <dir>`
- C#: `powershell -ExecutionPolicy Bypass -File templates\csharp-d3d9\build.ps1`, then `out\VisualBaseCSharp.exe --shot <dir>`
- Shaders: `shaders\build.ps1`. Modules: `modules\csharp\build.ps1`
- Inspect the generated PNGs; a passing build does not prove the UI looks right.

`assets/`, where present, is a local read-only reference archive. Do not modify or commit it.
