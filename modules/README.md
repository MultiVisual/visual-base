# Modules

Effects that do not depend on a game or a renderer. Copy the file into your project.

## csharp/Winter.cs

C# 5, no references. Implement `ICanvas` (`Disc`, `Glow`, `Line`, `Triangle`) with your renderer; `csharp/Preview.cs` does it with GDI+.

| Type | Use |
|---|---|
| `Snowfall` | `Draw(canvas, width, height, dt, cameraDx, cameraDy)` once per frame |
| `Decor.Garland` | lights along the top of the screen |
| `Decor.SnowCap` | snow and icicles on top of a panel |
| `SantaHat.Pixels(size)` | premultiplied ARGB sprite, upload once |
| `SnowNoise.Pixels()` | tiling noise for the snow and water shaders |

```powershell
powershell -ExecutionPolicy Bypass -File modules\csharp\build.ps1
```

This writes `modules\csharp\out\winter.png`.
