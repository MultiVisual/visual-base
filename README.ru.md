<div align="center">

<img src="shared/logo.png" alt="Логотип MultiVisuals Base" width="140" />

# MultiVisuals Base

**Готовая основа для клиентских визуальных модов — два шаблона меню Liquid Glass (C++17 и C# D3D9), лаунчеры, HLSL-шейдеры, зимние эффекты и генератор проектов в одну команду.**

[![English](https://img.shields.io/badge/lang-English-1E1F26?style=flat-square)](README.md)
[![Українська](https://img.shields.io/badge/lang-%D0%A3%D0%BA%D1%80%D0%B0%D1%97%D0%BD%D1%81%D1%8C%D0%BA%D0%B0-1E1F26?style=flat-square)](README.uk.md)
[![Русский](https://img.shields.io/badge/lang-%D0%A0%D1%83%D1%81%D1%81%D0%BA%D0%B8%D0%B9-FF387C?style=flat-square)](README.ru.md)

<p>
  <img src="https://img.shields.io/badge/%D0%A8%D0%B0%D0%B1%D0%BB%D0%BE%D0%BD%D1%8B-C%2B%2B17_%7C_C%23_D3D9-FF387C?style=for-the-badge" alt="Шаблоны" />
  <img src="https://img.shields.io/badge/%D0%A8%D0%B5%D0%B9%D0%B4%D0%B5%D1%80%D1%8B-HLSL_Pack-FFB03A?style=for-the-badge" alt="HLSL Шейдеры" />
  <img src="https://img.shields.io/badge/%D0%9B%D0%B8%D1%86%D0%B5%D0%BD%D0%B7%D0%B8%D1%8F-All_Rights_Reserved-1E1F26?style=for-the-badge" alt="Лицензия" />
  <img src="https://img.shields.io/badge/%D0%9F%D0%BB%D0%B0%D1%82%D1%84%D0%BE%D1%80%D0%BC%D0%B0-Windows_10%2F11-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/%D0%97%D0%B0%D0%B2%D0%B8%D1%81%D0%B8%D0%BC%D0%BE%D1%81%D1%82%D0%B8-Zero_Third--Party-2EA44F?style=for-the-badge" alt="Без зависимостей" />
  <a href="https://discord.gg/PhByFpv6pc"><img src="https://img.shields.io/badge/Discord-%D0%A1%D0%BE%D0%BE%D0%B1%D1%89%D0%B5%D1%81%D1%82%D0%B2%D0%BE-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Discord" /></a>
</p>

**[Генератор](#scaffold)** • **[Скриншоты](#showcase)** • **[Возможности](#features)** • **[Сборка и превью](#build)** • **[Структура](#architecture)** • **[Документация](#community)**

</div>

---

<a id="scaffold"></a>
## ⚡ Создать новый визуальный мод

Вынесено из **Ari Visual**, **Rera Visual** и **SOTF Visual**, чтобы каждый новый мод не начинался с пустой папки.

```powershell
# Шаблон C++17 (x64 — Unity, Unreal, DX11, DX12, Vulkan, OpenGL)
.\new-visual.ps1 -Name "MyGame Visual" -Short "MyGame" -Stack cpp -Out "..\MyGameVisual"

# Шаблон C# 5 / .NET 4.8 D3D9 (x86 — .NET, XNA, Direct3D 9)
.\new-visual.ps1 -Name "Retro Visual" -Short "Retro" -Stack csharp -Out "..\RetroVisual"
```

После создания замените `assets\logo.png`, добавьте вкладки из готовых виджетов и напишите адаптер игры (см. [`docs/INTEGRATION.md`](docs/INTEGRATION.md)).

| Флаг `-Stack` | Для каких игр | Рендеринг | Внешние библиотеки |
| :--- | :--- | :--- | :--- |
| **`cpp`** | x64 игры на любом рендерере (DX11/DX12/Vulkan/OpenGL/Unity/Unreal) | Отдельное программное layered-окно + опциональный DX11 HUD | Ноль |
| **`csharp`** | 32-битные .NET, XNA или Direct3D 9 игры | Пакетный D3D9 рендер стекла с размытием + WinForms лаунчер | Ноль NuGet |

> [!NOTE]
> **Область применения:** Косметика, HUD, комфорт и производительность для игр без античита. Без аимботов, волхаков, обходов античита и обфускации. Любое изменение в игре должно полностью откатываться.

---

<a id="showcase"></a>
## 🖼️ Демонстрация

| Меню C++17 (Layered Window) | Меню C# / Direct3D 9 |
| :---: | :---: |
| <img src="docs/images/menu-cpp.png" alt="Меню C++17" width="460" /> | <img src="docs/images/menu-csharp.png" alt="Меню C# D3D9" width="460" /> |

---

<a id="features"></a>
## ✨ Ключевые возможности

- **🧱 Два готовых шаблона** — `templates/cpp-layered/` (C++17, layered-окно + DX11 HUD + Win32 лаунчер) и `templates/csharp-d3d9/` (C# 5 / .NET 4.8, пакетный D3D9 + WinForms лаунчер).
- **🪟 Дизайн-система Liquid Glass** — Единая геометрия, преломление света на краях, 15 палитр (`shared/palettes.json`) + свой HSV-градиент, анимированные переключатели и оптическое центрирование кириллицы/латиницы.
- **🌈 Набор HLSL-шейдеров** — `color_grade.hlsl`, `depth_post.hlsl` (AO, тени, bloom, лучи солнца, вода, дымка) и `world_snow.hlsl`.
- **❄️ Зимний модуль C# на 4 вызова** — `modules/csharp/Winter.cs` добавляет снегопад, гирлянды, снежные шапки, колпаки Санты и текстуру шума.
- **🧪 Офлайн-превью и скриншоты** — Проверяйте меню, лаунчеры, шейдеры и конфиги без запуска игры.
- **🤖 Встроенный скилл для AI-агентов** — `AGENTS.md`, `CLAUDE.md`, `GEMINI.md` и `skills/visual-mod-base/SKILL.md` сразу передают правила дизайн-системы и архитектуры.

---

<a id="build"></a>
## 🛠️ Сборка и превью (без игры)

**Шаблон C++17** (нужны Visual Studio C++ Build Tools и Windows SDK):

```powershell
cd templates\cpp-layered
.\build.bat test
.\out\MenuDemo.exe

# Автотесты и PNG-скриншоты
.\out\test.exe configs .\tmp_shots
.\out\test.exe menu .\tmp_shots
.\out\test.exe overlay .\tmp_shots
.\out\launcher_test.exe .\tmp_shots
```

**Шаблон C# / D3D9** (встроенный компилятор Windows):

```powershell
powershell -ExecutionPolicy Bypass -File templates\csharp-d3d9\build.ps1
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --preview
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --shot .\tmp_shots
```

**HLSL-шейдеры и зимний модуль:**

```powershell
powershell -ExecutionPolicy Bypass -File shaders\build.ps1
powershell -ExecutionPolicy Bypass -File modules\csharp\build.ps1
```

<details>
<summary><b>🤖 Использование скилла для AI-агентов</b></summary>

`new-visual.ps1` копирует `AGENTS.md`, `CLAUDE.md`, `GEMINI.md` и `skills/visual-mod-base/SKILL.md` в каждый новый проект.
Чтобы сделать скилл глобальным, скопируйте папку `skills/visual-mod-base` в `~/.claude/skills/`, `~/.codex/skills/` или `~/.gemini/skills/`.

</details>

---

<a id="architecture"></a>
## 📂 Структура репозитория

| Путь | Содержимое |
| :--- | :--- |
| `new-visual.ps1` | Генератор проектов (`-Name`, `-Short`, `-Stack`, `-Out`) |
| `templates/cpp-layered/` | Шаблон C++17: меню, DX11 HUD, Win32 лаунчер |
| `templates/csharp-d3d9/` | Шаблон C# 5 / .NET 4.8: D3D9 меню, WinForms лаунчер, HUD |
| `shaders/` | `color_grade.hlsl`, `depth_post.hlsl`, `world_snow.hlsl`, скрипт сборки |
| `modules/csharp/` | `Winter.cs` — переиспользуемые зимние эффекты + превью |
| `shared/` | Шрифт иконок Font Awesome, логотип, `palettes.json`, `icons_map.md` |
| `docs/` | `DESIGN_SYSTEM.md`, `INTEGRATION.md`, `EFFECTS.md`, изображения |
| `skills/visual-mod-base/` | Правила проекта в виде скилла для агентов |

---

<a id="community"></a>
## 📚 Документация и ссылки

<div align="center">

[![Discord](https://img.shields.io/badge/Discord-Multi_Visual-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/PhByFpv6pc)
[![Дизайн-система](https://img.shields.io/badge/Docs-Design_System-FF387C?style=for-the-badge&logo=readthedocs&logoColor=white)](docs/DESIGN_SYSTEM.md)
[![Интеграция](https://img.shields.io/badge/Docs-Integration-FFB03A?style=for-the-badge&logo=readthedocs&logoColor=111216)](docs/INTEGRATION.md)
[![Каталог эффектов](https://img.shields.io/badge/Docs-Effects-3B82F6?style=for-the-badge&logo=readthedocs&logoColor=white)](docs/EFFECTS.md)
[![Профиль MultiVisual](https://img.shields.io/badge/MultiVisual-%D0%9F%D1%80%D0%BE%D1%84%D0%B8%D0%BB%D1%8C_GitHub-181717?style=for-the-badge&logo=github)](https://github.com/MultiVisual)
[![Third-Party](https://img.shields.io/badge/Credits-Notices-1E1F26?style=for-the-badge)](THIRD_PARTY_NOTICES.md)

</div>

---

<div align="center">
  <sub>Строки UI в шаблонах — на русском, код и документация — на английском. Сторонние шрифты указаны в <a href="THIRD_PARTY_NOTICES.md">THIRD_PARTY_NOTICES.md</a>. Приватный репозиторий — все права защищены.</sub>
</div>
