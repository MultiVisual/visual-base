// Game-agnostic settings, HUD frame, and interface contracts for MultiVisuals (C++17 stack).
// Contains strictly visual, cosmetic, HUD, and accessibility/optimization data.
#pragma once
#include <windows.h>
#include <mutex>
#include <string>
#include <vector>

struct VisualSettings {
    int preset = 0;         // 0 balanced, 1 cinematic, 2 clear
    int vignette = 0;       // screen-edge darkening toggle
    int vignettePower = 45; // 0..100
    int colorBoost = 0;     // saturation/contrast comfort 0..10
    int nightBoost = 0;     // dark-scene brightness comfort 0..10
    int zoom = 2;           // smooth hold-to-zoom multiplier (0 = off, 2..6)
    int zoomKey = VK_MENU;  // default Alt
    int noMotionBlur = 1;   // reduce screen-space motion blur

    // Informational HUD panels
    int watermark = 1;
    int fps = 1;
    int clock = 1;
    int compass = 1;
    int crosshair = 0;
    int crosshairSize = 10; // 4..28 px
    int hudOpacity = 70;    // 20..100
};

inline VisualSettings VisualPreset(int mode) {
    VisualSettings v;
    v.preset = mode;
    if (mode == 1) { v.vignette = 1; v.vignettePower = 55; v.colorBoost = 5; v.noMotionBlur = 0; }
    if (mode == 2) { v.vignette = 0; v.colorBoost = 3; v.nightBoost = 3; v.noMotionBlur = 1; }
    return v;
}

struct StyleSettings {
    int palette = 0;   // 0..14 (theme.h)
    int move = 0;      // 0 still, 1 flows, 2 breathes
    int dark = 50;     // glass density 0..100
    int size = 100;    // menu scale 80..125%
    int snow = 1;      // winter snow caps & flakes
};

struct RuntimeStatus {
    float fps = 0.f;
    bool ready = true;
    std::wstring note;
};

// Purely informational HUD frame pushed to overlay.cpp (DX11).
struct HudFrame {
    int id = 0;
    bool watermark = true;
    bool showFps = true;
    bool showClock = true;
    bool compass = true;
    bool crosshair = false;
    int crosshairSize = 10;
    float heading = 0.f;       // radians, 0 = North
    float fps = 0.f;
    int hour = 12, minute = 0;
    std::wstring title;        // e.g. APP_NAME
    std::wstring subtitle;     // optional secondary line
    std::vector<std::wstring> banner;
};

// Shared state guarded by g_lock
extern std::mutex g_lock;
extern VisualSettings g_visuals;
extern StyleSettings g_style;
extern RuntimeStatus g_status;
extern HWND g_game;

void Log(const char* fmt, ...);

// configs.cpp - INI persistence & named shareable profiles in %AppData%\MultiVisuals\<APP_FOLDER>\configs
extern std::wstring g_folder;
extern std::vector<std::wstring> g_configs;
extern std::wstring g_configName, g_configNote;
std::wstring DefaultConfigFolder();
bool ConfigRead(const std::wstring& file, VisualSettings& v, StyleSettings& y);
bool ConfigWrite(const std::wstring& file, const VisualSettings& v, const StyleSettings& y);
bool ConfigLetter(wchar_t c);
void ConfigScan();
void ConfigSave(std::wstring name, const VisualSettings& v, const StyleSettings& y, bool replace);
void ConfigLoad(const std::wstring& name, VisualSettings& v, StyleSettings& y);
void ConfigRename(const std::wstring& from, std::wstring to);
void ConfigDelete(const std::wstring& name);
void ConfigFolder();

// overlay.cpp — single-draw-call DX11 HUD renderer
struct IDXGISwapChain;
void OverlayDraw(IDXGISwapChain* sc, const HudFrame& f, const StyleSettings& style);

// menu.cpp — layered Liquid Glass menu
void MenuCreate(HINSTANCE inst);
void MenuDestroy(HINSTANCE inst);
void MenuToggle(HWND owner);
bool MenuVisible();
void MenuRefresh();
void MenuFrame();
void MenuSettingsChanged();
void MenuOpened(HWND owner);
void MenuClosed(HWND owner);

// Optional adapter callbacks for game integration (implement in your game_adapter.cpp)
void GameBridge_OnApplySettings(const VisualSettings& v);
void GameBridge_OnDetachRequest();
