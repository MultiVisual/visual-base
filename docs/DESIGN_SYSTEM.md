# Liquid Glass design system

The shared visual language of the MultiVisuals mods. Sizes are logical units at 1080p.

## 1. Geometry

### In-game menu

| Element | Value |
|---|---|
| Window | `860 x 640`, corner radius `44` |
| Sidebar (`Side`) | `234`; inner card at `x+12, y+12`, `200 x 616`, `r = 33` |
| Header | `100`; drag zone is `y < 92` |
| Close button | `42 x 42`, centre `(w - 43, 43)` |
| Card padding (`Pad`) | `20` |
| Card radius | `24..26` |
| Tile radius | `22` |
| Sidebar item | height `45..46`, step `53..55` |
| Open animation | scale `0.94 -> 1.0` |
| User scale (`menu_size`) | `80%..125%` |

### Launcher

| Element | Value |
|---|---|
| Client area | `460 x 424`, DPI scaled |
| Background | `#111216` with 4 radial light orbs (`PathGradientBrush`) |
| Status card | `(18, 156, w-36, h-174)`, `r = 34`, rim power `210` |
| Logo height | `132..140` |
| Action button | `(40, 334, 380, 50)`, gradient `Sun -> Dusk` |
| Title bar | dark on Windows 10/11 (`DwmSetWindowAttribute(hwnd, 20, &on, 4)`) |

Light orbs, as `(x, y)`, radius, ARGB:

1. `(0.86w, 0.05h)`, `0.62w`, `(235, 255, 150, 48)`
2. `(0.08w, 0.30h)`, `0.52w`, `(200, 238, 44, 96)`
3. `(0.92w, 1.02h)`, `0.60w`, `(170, 240, 60, 72)`
4. `(0.30w, 1.10h)`, `0.40w`, `(120, 255, 170, 60)`

## 2. Color

### Base tokens

| Token | Value |
|---|---|
| `Night` | `#0D0E12` |
| `Deep` | `Mix(rgb(15,16,20), Accent(1), 0.05)` |
| `Text` | `#FFFAF4` |
| `Muted` | `#D8D9DE` |
| `Sun` | `rgb(255,176,58)` |
| `Dusk` | `rgb(255,56,124)` |
| `Ink` (text on accent fills) | white if `0.3R + 0.59G + 0.11B < 88`, otherwise `rgb(28,20,22)` |

### Palettes

15 gradients, stored in [`shared/palettes.json`](../shared/palettes.json). The order is part of the config format, so append only. The C# template adds a 16th, user-defined HSV gradient.

### Color motion (`move`)

| Value | Behaviour |
|---|---|
| `0` | still |
| `1` | flows: `t = 0.5 - 0.5 * cos((t + 0.3 * phase) * pi)` |
| `2` | breathes: `k = 0.8 + 0.2 * sin(2.4 * phase)` |

## 3. Typography

- `Bahnschrift` / `Bahnschrift SemiBold`, falling back to `Segoe UI`.
- Sizes: `14` hints, `15` body and tabs, `17` card titles, `22` brand, `34` tab title.
- Icons: Font Awesome 5 Free Solid (`shared/icons.ttf`) at `16`, `20`, `26`. See [icons_map.md](../shared/icons_map.md).
- **Optical centering**: do not centre text by font line metrics. Scan the alpha pixels of a capital `Н` (Cyrillic) and place the middle of its visible body on `cy`. See `measure.h` and `Core/Draw.cs`.

## 4. Glass rendering

1. **Shadow**: quadratic falloff from the edge, offset down (`spread 20..60`, `drop 8..22`, black with alpha `80..120`).
2. **Glass**: a blurred copy of the background (1/8 resolution) with lens refraction near the edge:
   - `a = clamp(-d / bend, 0, 1)`, `e = (1 - a)^2`
   - `pull = 2.4 * bend * e` along the inward normal
   - a sharper copy (1/4) is mixed in at the very edge, which reads as thick glass
3. **Window tint**, four corner colors clockwise:
   - top left `Mixed(0, 0.34)`, alpha `112..132 * Dark`
   - top right `Mixed(1, 0.12)`, alpha `124..150 * Dark`
   - bottom right `Mixed(1, 0.42)`, alpha `128..150 * Dark`
   - bottom left `Night`, alpha `136..162 * Dark`
4. **Rim light**: `dot = -(0.55 nx + 0.835 ny)`, `lit = power * (0.13 + (dot > 0 ? 0.87 : 0.5) * |dot|^2.4)`. Bright top left, weaker bounce bottom right, inner halo up to `9 * scale`.
5. **Candy** (accent glass):
   - halo: spread `14`, `Accent(0.6)` with alpha `85 * on * Shine`
   - horizontal gradient `Accent(0) -> Accent(1)`, alpha `235 * on`
   - white sheen on the upper half, rim strength `on`
6. **Winter decoration** (optional): snow caps on the top and bottom edges, soft flakes behind text and controls.

## 5. Widgets

| Widget | Purpose |
|---|---|
| `Card` | translucent glass container |
| `Row` / `Toggle` / `Switch` | switch whose knob stretches mid-animation (`width += 40 * on * (1 - on)`) |
| `Cell` / `Tile` | selectable tile with highlight and frame |
| `Slider` / `Slide` | slider with a glowing fill and a knob that grows on hover |
| `Press` / `Pill` | pill button, candy or glass |
| `Pick` / `Chips` | mutually exclusive pills |
| `Stepper` | `< value >` row |
| `Swatch` / `Swatches` | palette dots, 8 per row plus 5 quick ones in the sidebar |
| `ColorPicker` (C#) | saturation/value square, hue strip, two gradient stops, HEX field |
| `Field` | text input with a blinking caret |
| `KeyBind` | captures a key, `Esc` cancels |
| `Configs` | named INI profiles with two-click confirmation for overwrite and delete |
| `DragPanel` (C#) | draggable HUD panel, coordinates normalised to `0..10000` |
