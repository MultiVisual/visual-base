<div align="center">

<img src="shared/logo.png" alt="Логотип MultiVisuals Base" width="140" />

# MultiVisuals Base

**Готова база для клієнтських візуальних модів — два шаблони меню Liquid Glass (C++17 і C# D3D9), лаунчери, HLSL-шейдери, зимові ефекти та генератор проєктів в одну команду.**

[![English](https://img.shields.io/badge/lang-English-1E1F26?style=flat-square)](README.md)
[![Українська](https://img.shields.io/badge/lang-%D0%A3%D0%BA%D1%80%D0%B0%D1%97%D0%BD%D1%81%D1%8C%D0%BA%D0%B0-FF387C?style=flat-square)](README.uk.md)
[![Русский](https://img.shields.io/badge/lang-%D0%A0%D1%83%D1%81%D1%81%D0%BA%D0%B8%D0%B9-1E1F26?style=flat-square)](README.ru.md)

<p>
  <img src="https://img.shields.io/badge/%D0%A8%D0%B0%D0%B1%D0%BB%D0%BE%D0%BD%D0%B8-C%2B%2B17_%7C_C%23_D3D9-FF387C?style=for-the-badge" alt="Шаблони" />
  <img src="https://img.shields.io/badge/%D0%A8%D0%B5%D0%B9%D0%B4%D0%B5%D1%80%D0%B8-HLSL_Pack-FFB03A?style=for-the-badge" alt="HLSL Шейдери" />
  <img src="https://img.shields.io/badge/%D0%9B%D1%96%D1%86%D0%B5%D0%BD%D0%B7%D1%96%D1%8F-All_Rights_Reserved-1E1F26?style=for-the-badge" alt="Ліцензія" />
  <img src="https://img.shields.io/badge/%D0%9F%D0%BB%D0%B0%D1%82%D1%84%D0%BE%D1%80%D0%BC%D0%B0-Windows_10%2F11-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/%D0%97%D0%B0%D0%BB%D0%B5%D0%B6%D0%BD%D0%BE%D1%81%D1%82%D1%96-Zero_Third--Party-2EA44F?style=for-the-badge" alt="Без залежностей" />
  <a href="https://discord.gg/PhByFpv6pc"><img src="https://img.shields.io/badge/Discord-%D0%A1%D0%BF%D1%96%D0%BB%D1%8C%D0%BD%D0%BE%D1%82%D0%B0-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Discord" /></a>
</p>

**[Генератор](#scaffold)** • **[Скріншоти](#showcase)** • **[Можливості](#features)** • **[Збірка та прев’ю](#build)** • **[Структура](#architecture)** • **[Документація](#community)**

</div>

---

<a id="scaffold"></a>
## ⚡ Створити новий візуальний мод

Виділено з **Ari Visual**, **Rera Visual** та **SOTF Visual**, щоб кожен новий мод не починався з порожньої папки.

```powershell
# Шаблон C++17 (x64 — Unity, Unreal, DX11, DX12, Vulkan, OpenGL)
.\new-visual.ps1 -Name "MyGame Visual" -Short "MyGame" -Stack cpp -Out "..\MyGameVisual"

# Шаблон C# 5 / .NET 4.8 D3D9 (x86 — .NET, XNA, Direct3D 9)
.\new-visual.ps1 -Name "Retro Visual" -Short "Retro" -Stack csharp -Out "..\RetroVisual"
```

Після створення замініть `assets\logo.png`, додайте вкладки з готових віджетів і реалізуйте адаптер гри (див. [`docs/INTEGRATION.md`](docs/INTEGRATION.md)).

| Прапорець `-Stack` | Для яких ігор | Рендеринг | Зовнішні бібліотеки |
| :--- | :--- | :--- | :--- |
| **`cpp`** | x64 ігри на будь-якому рендерері (DX11/DX12/Vulkan/OpenGL/Unity/Unreal) | Окреме програмне layered-вікно + опційний DX11 HUD | Нуль |
| **`csharp`** | 32-бітні .NET, XNA або Direct3D 9 ігри | Пакетний D3D9 рендер скла з розмиттям + WinForms лаунчер | Нуль NuGet |

> [!NOTE]
> **Область застосування:** Косметика, HUD, комфорт і продуктивність для ігор без античіту. Без аімботів, волхаків, обходів античіту й обфускації. Будь-яка зміна в грі має повністю відкочуватися.

---

<a id="showcase"></a>
## 🖼️ Демонстрація

| Меню C++17 (Layered Window) | Меню C# / Direct3D 9 |
| :---: | :---: |
| <img src="docs/images/menu-cpp.png" alt="Меню C++17" width="460" /> | <img src="docs/images/menu-csharp.png" alt="Меню C# D3D9" width="460" /> |

---

<a id="features"></a>
## ✨ Ключові можливості

- **🧱 Два готові шаблони** — `templates/cpp-layered/` (C++17, layered-вікно + DX11 HUD + Win32 лаунчер) та `templates/csharp-d3d9/` (C# 5 / .NET 4.8, пакетний D3D9 + WinForms лаунчер).
- **🪟 Дизайн-система Liquid Glass** — Єдина геометрія, заломлення світла на краях, 15 палітр (`shared/palettes.json`) + власний HSV-градієнт, анімовані перемикачі й оптичне центрування кирилиці/латиниці.
- **🌈 Набір HLSL-шейдерів** — `color_grade.hlsl`, `depth_post.hlsl` (AO, тіні, bloom, промені сонця, вода, серпанок) і `world_snow.hlsl`.
- **❄️ Зимовий модуль C# на 4 виклики** — `modules/csharp/Winter.cs` додає снігопад, гірлянди, снігові шапки, ковпаки Санти та шумову текстуру.
- **🧪 Офлайн-прев’ю та скріншоти** — Перевіряйте меню, лаунчери, шейдери й конфіги без запуску гри.
- **🤖 Вбудована навичка для AI-агентів** — `AGENTS.md`, `CLAUDE.md`, `GEMINI.md` та `skills/visual-mod-base/SKILL.md` автоматично пояснюють правила дизайн-системи й архітектури.

---

<a id="build"></a>
## 🛠️ Збірка та прев’ю (без гри)

**Шаблон C++17** (потрібні Visual Studio C++ Build Tools і Windows SDK):

```powershell
cd templates\cpp-layered
.\build.bat test
.\out\MenuDemo.exe

# Автотести та PNG-скріншоти
.\out\test.exe configs .\tmp_shots
.\out\test.exe menu .\tmp_shots
.\out\test.exe overlay .\tmp_shots
.\out\launcher_test.exe .\tmp_shots
```

**Шаблон C# / D3D9** (вбудований компілятор Windows):

```powershell
powershell -ExecutionPolicy Bypass -File templates\csharp-d3d9\build.ps1
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --preview
.\templates\csharp-d3d9\out\VisualBaseCSharp.exe --shot .\tmp_shots
```

**HLSL-шейдери та зимовий модуль:**

```powershell
powershell -ExecutionPolicy Bypass -File shaders\build.ps1
powershell -ExecutionPolicy Bypass -File modules\csharp\build.ps1
```

<details>
<summary><b>🤖 Використання навички для AI-агентів</b></summary>

`new-visual.ps1` копіює `AGENTS.md`, `CLAUDE.md`, `GEMINI.md` та `skills/visual-mod-base/SKILL.md` у кожен новий проєкт.
Щоб зробити навичку глобальною, скопіюйте папку `skills/visual-mod-base` у `~/.claude/skills/`, `~/.codex/skills/` або `~/.gemini/skills/`.

</details>

---

<a id="architecture"></a>
## 📂 Структура репозиторію

| Шлях | Вміст |
| :--- | :--- |
| `new-visual.ps1` | Генератор проєктів (`-Name`, `-Short`, `-Stack`, `-Out`) |
| `templates/cpp-layered/` | Шаблон C++17: меню, DX11 HUD, Win32 лаунчер |
| `templates/csharp-d3d9/` | Шаблон C# 5 / .NET 4.8: D3D9 меню, WinForms лаунчер, HUD |
| `shaders/` | `color_grade.hlsl`, `depth_post.hlsl`, `world_snow.hlsl`, скрипт збірки |
| `modules/csharp/` | `Winter.cs` — перевикористовувані зимові ефекти + прев’ю |
| `shared/` | Шрифт іконок Font Awesome, логотип, `palettes.json`, `icons_map.md` |
| `docs/` | `DESIGN_SYSTEM.md`, `INTEGRATION.md`, `EFFECTS.md`, зображення |
| `skills/visual-mod-base/` | Правила проєкту у вигляді навички для агентів |

---

<a id="community"></a>
## 📚 Документація та посилання

<div align="center">

[![Discord](https://img.shields.io/badge/Discord-Multi_Visual-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/PhByFpv6pc)
[![Дизайн-система](https://img.shields.io/badge/Docs-Design_System-FF387C?style=for-the-badge&logo=readthedocs&logoColor=white)](docs/DESIGN_SYSTEM.md)
[![Інтеграція](https://img.shields.io/badge/Docs-Integration-FFB03A?style=for-the-badge&logo=readthedocs&logoColor=111216)](docs/INTEGRATION.md)
[![Каталог ефектів](https://img.shields.io/badge/Docs-Effects-3B82F6?style=for-the-badge&logo=readthedocs&logoColor=white)](docs/EFFECTS.md)
[![Профіль MultiVisual](https://img.shields.io/badge/MultiVisual-%D0%9F%D1%80%D0%BE%D1%84%D1%96%D0%BB%D1%8C_GitHub-181717?style=for-the-badge&logo=github)](https://github.com/MultiVisual)
[![Third-Party](https://img.shields.io/badge/Credits-Notices-1E1F26?style=for-the-badge)](THIRD_PARTY_NOTICES.md)

</div>

---

<div align="center">
  <sub>Рядки UI у шаблонах — російською, код і документація — англійською. Сторонні шрифти зазначені у <a href="THIRD_PARTY_NOTICES.md">THIRD_PARTY_NOTICES.md</a>. Приватний репозиторій — усі права захищено.</sub>
</div>
