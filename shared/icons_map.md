# Icon map

`shared/icons.ttf` is Font Awesome 5 Free Solid. C# uses `'\uf007'`, C++ uses `0xf007`.

| Name | Codepoint | Used for |
|---|---|---|
| Person | `U+F007` | character |
| Eye | `U+F06E` | visuals |
| Target | `U+F05B` | crosshair |
| Panels | `U+F009` | HUD panels |
| Snow | `U+F2DC` | winter |
| Moon / Sun / Cloud | `U+F186` / `U+F185` / `U+F0C2` | sky, brightness, weather |
| Magic | `U+F0D0` | effects, shaders, auto tuning |
| Star | `U+F005` | style, favourite |
| Close | `U+F00D` | close |
| Up / Down | `U+F077` / `U+F078` | scrolling |
| Disk | `U+F0C7` | save |
| Undo / Again | `U+F0E2` / `U+F2F1` | reset, refresh |
| Bolt / Speed / Rocket | `U+F0E7` / `U+F3FD` / `U+F135` | FPS, performance, presets |
| Palette / Image / Drop | `U+F53F` / `U+F03E` / `U+F043` | color, picture |
| Broom | `U+F51A` | remove clutter effects |
| Folder / FolderOpen | `U+F07B` / `U+F07C` | configs |
| Pen / Bin | `U+F304` / `U+F2ED` | rename, delete |
| Sliders | `U+F1DE` | settings |
| Compass / Pin / World | `U+F14E` / `U+F3C5` / `U+F0AC` | navigation, world |
| Clock | `U+F017` | time |
| Camera / Film | `U+F030` / `U+F008` | camera, blur, video |
| Heart | `U+F004` | interface |
| Leaf / Tree / Seedling | `U+F06C` / `U+F1BB` / `U+F4D8` | vegetation, seasons |
| Music | `U+F001` | music, dances |
| Play / Pause / Next / Prev | `U+F04B` / `U+F04C` / `U+F051` / `U+F048` | media player |
| Rain / Fog / Wind / Heat | `U+F73D` / `U+F75F` / `U+F72E` / `U+F06D` | weather |
| Feather / Shirt / Shoes | `U+F52D` / `U+F553` / `U+F54B` | cosmetics |
| Motorcycle / Car / Bicycle / Helicopter | `U+F21C` / `U+F1B9` / `U+F206` / `U+F533` | vehicles |
| Plane / Boat / Truck / Train | `U+F072` / `U+F21A` / `U+F0D1` / `U+F238` | vehicles |
| Friends / Note / Bulb / Gift / Shield / Move | `U+F0C0` / `U+F249` / `U+F0EB` / `U+F06B` / `U+F3ED` / `U+F0B2` | misc |

GDI+ note: load the font with `AddMemoryFont` and get the family through `GetFamilies`, not by name (see `canvas.h`).
