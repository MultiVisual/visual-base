# Connecting a template to a game

The templates run on their own with demo data. To attach one to a game you write a small adapter and leave the UI, theme, config and test code alone.

## Rules for the adapter

- Keep every game-specific address, offset and API call inside it.
- Remember the original value of everything you change and restore it when the option is turned off or the mod detaches.
- Check what you are about to patch. If another mod already changed it, chain to it or skip the feature; do not overwrite blindly.
- A missing feature is fine, a crash is not: log it and disable that option.

## C++ (`templates/cpp-layered`)

The contract is declared in `common.h`.

| You provide | Used for |
|---|---|
| `MenuSettingsChanged()` | read `g_visuals` / `g_style`, apply them to the game, save the INI |
| `MenuOpened(HWND)` / `MenuClosed(HWND)` | release and restore mouse capture |
| a `HudFrame` passed to `OverlayDraw(swapChain, frame, g_style)` | HUD on a DX11 swap chain, once per present |
| `MenuToggle(gameWindow)` and `MenuFrame()` | open the menu on your hotkey and drive its animation |

The demo implementations of the first two rows are at the bottom of `menu.cpp`. `GameBridge_OnApplySettings` and `GameBridge_OnDetachRequest` are declared as a suggested shape for your adapter; the template does not call them.

`g_visuals`, `g_style` and `g_status` are shared between threads: take `g_lock`.

For a new setting: add the field to `VisualSettings`, read and write it in `configs.cpp`, add the control in `menu.cpp`, apply it in the adapter.

## C# (`templates/csharp-d3d9`)

- The launcher talks to the game through `IGameBridge` (`Launcher/LauncherForm.cs`): `FindGame`, `IsConnected`, `Connect`, `Disconnect`. `DemoBridge` is the stub to replace.
- Set `TargetProcessName` in `Brand.cs`.
- Draw the menu and HUD from the game's frame, using `Demo/D3D9PreviewHost.cs` as the reference for call order and device reset handling. Release GPU resources before `Reset`.
- Settings are string keys in `Core/Config.cs`.

## Depth effects

`shaders/depth_post.hlsl` and `shaders/world_snow.hlsl` need the frame, its depth buffer and the camera matrices. Constant layouts are listed in [shaders/README.md](../shaders/README.md). If the game does not expose readable depth, ship only the color grade and screen-space effects.
