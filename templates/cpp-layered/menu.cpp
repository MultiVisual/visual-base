// Liquid Glass settings menu: software-rendered into a WS_EX_LAYERED popup window
// so it stays sharp and smooth on any graphics API (DX11/DX12/Vulkan/OpenGL).
#include "common.h"
#include "brand.h"
#include "widgets.h"
#include "assets.h"
#include <windowsx.h>
#include <dwmapi.h>
#include <stdarg.h>

using namespace cv;

static const float WIN_W = 860, WIN_H = 640, SIDE = 234, HEAD = 100, MARGIN = 64, BELOW = 86;
static HWND g_wnd, g_owner;
static HINSTANCE g_inst;
static bool g_base, g_broken, g_waitKey;
static float g_fade, g_appear = 1.f;
static int g_x, g_y, g_tab;
static POINT g_grab;
static std::wstring g_sure, g_over;
static int g_from;
static Gdiplus::Bitmap* g_logo;
static HCURSOR g_cursor;
static std::vector<UINT> g_back, g_still;
static ui::State U;
static VisualSettings V;
static StyleSettings Y;
static RuntimeStatus G;

// ---- Tabs ----
static void TabVisuals(float x, float y, float w) {
    static const wchar_t* names[] = { L"Баланс", L"Кино", L"Чёткий" };
    static const wchar_t* hints[] = { L"мягкий вид по умолчанию", L"контраст и виньетка", L"минимум размытия" };
    static const wchar_t icons[]  = { ico::Star, ico::Film, ico::Bolt };
    float tw = (w - 20.f) / 3.f, th = 124.f;
    for (int i = 0; i < 3; i++) {
        int was = V.preset;
        ui::Tile(U, "preset", i, V.preset, icons[i], names[i], hints[i], x + i * (tw + 10.f), y, tw, th);
        if (V.preset != was) {
            VisualSettings p = VisualPreset(V.preset);
            p.watermark = V.watermark; p.fps = V.fps; p.clock = V.clock; p.compass = V.compass;
            p.crosshair = V.crosshair; p.crosshairSize = V.crosshairSize; p.hudOpacity = V.hudOpacity;
            p.zoom = V.zoom; p.zoomKey = V.zoomKey;
            V = p;
        }
    }

    y += th + 12.f;
    ui::Card(x, y, w, 194.f);
    float sw = w - ui::PAD * 2.f, left = x + ui::PAD;
    ui::Slide(U, "color", L"Сочные цвета", 0, 10, 1, V.colorBoost,
        V.colorBoost ? ui::Num(L"+%d%%", V.colorBoost * 4) : L"как в игре", left, y + 14.f, sw);
    ui::Slide(U, "night", L"Комфорт в темноте", 0, 10, 1, V.nightBoost,
        V.nightBoost ? ui::Num(L"%d%%", V.nightBoost * 10) : L"выключено", left, y + 72.f, sw);
    int z = V.zoom ? V.zoom - 1 : 0;
    ui::Slide(U, "zoom", L"Плавный зум (удержание)", 0, 5, 1, z,
        z ? ui::Num(L"×%d", z + 1) : L"выключено", left, y + 130.f, sw - 146.f);
    V.zoom = z ? z + 1 : 0;
    std::wstring keyLabel = g_waitKey ? L"нажми…" : ui::KeyName(V.zoomKey);
    if (ui::Press(U, "zoom_key", 0, keyLabel.c_str(), x + w - ui::PAD - 124.f, y + 138.f, 124.f, 34.f, g_waitKey))
        g_waitKey = !g_waitKey;

    y += 206.f;
    ui::Row(U, "noblur", ico::Film, L"Без размытия экрана", L"Убирает motion blur при движении камеры", V.noMotionBlur, x, y, w);
    y += 84.f;
    ui::Row(U, "vignette", ico::Eye, L"Виньетка", L"Мягкое затемнение по краям экрана", V.vignette, x, y, w, 66.f);
}

static void TabHud(float x, float y, float w) {
    float cw = (w - 10.f) / 2.f, ch = 116.f;
    ui::Cell(U, "wm",      ico::Panels,  L"Ватермарка",    L"Логотип и название в углу", V.watermark, x, y, cw, ch);
    ui::Cell(U, "fps",     ico::Speed,   L"Счётчик FPS",   L"Плавный FPS в верхней панели", V.fps, x + cw + 10.f, y, cw, ch);
    ui::Cell(U, "clock",   ico::Clock,   L"Часы",          L"Время в верхней панели HUD", V.clock, x, y + ch + 10.f, cw, ch);
    ui::Cell(U, "compass", ico::Compass, L"Компас",        L"Стороны света вверху экрана", V.compass, x + cw + 10.f, y + ch + 10.f, cw, ch);

    y += (ch + 10.f) * 2.f;
    ui::Row(U, "cross", ico::Target, L"Прицел", L"Аккуратный крестик в центре экрана", V.crosshair, x, y, w, 72.f);
    y += 84.f;
    ui::Card(x, y, w, 134.f);
    float sw = w - ui::PAD * 2.f, left = x + ui::PAD;
    ui::Slide(U, "csize", L"Размер прицела", 4, 28, 1, V.crosshairSize, ui::Num(L"%d px", V.crosshairSize), left, y + 12.f, sw, !V.crosshair);
    ui::Slide(U, "hopa",  L"Плотность HUD-панелей", 20, 100, 5, V.hudOpacity, ui::Num(L"%d%%", V.hudOpacity), left, y + 72.f, sw);
}

static void TabStyle(float x, float y, float w) {
    ui::Card(x, y, w, 176.f);
    TextMid(Bold + 17, x + ui::PAD, y + 26.f, Solid(kText), L"Цвет меню и панелей");
    float cell = (w - 28.f) / 8.f;
    for (int i = 0; i < kPaletteCount; i++) {
        float cx = x + 14.f + cell * (i % 8 + 0.5f), cy = y + 66.f + (i / 8) * 58.f;
        std::string key = "theme" + std::to_string(i);
        if (ui::Click(U, key, cx - cell / 2.f, cy - 20.f, cell, 56.f)) Y.palette = i;
        ui::Swatch(i, cx, cy, 13.f, Y.palette == i, ui::Hot(U, key, ui::Over(U, cx - cell / 2.f, cy - 20.f, cell, 56.f)));
        TextCenter(14, cx, cy + 28.f, Solid(Y.palette == i ? kWhite : kMuted), kPalettes[i].name);
    }
    y += 186.f;
    ui::Card(x, y, w, 146.f);
    TextMid(14, x + ui::PAD, y + 22.f, Solid(kMuted), L"Движение цвета");
    ui::Pick(U, "move", { L"Стоит", L"Перелив", L"Дышит" }, Y.move, x + 20.f, y + 36.f, w - 40.f, 32.f);
    float sw = (w - 64.f) / 2.f;
    ui::Slide(U, "dark", L"Плотность стекла", 0, 100, 5, Y.dark, ui::Num(L"%d%%", Y.dark), x + 20.f, y + 84.f, sw);
    ui::Slide(U, "size", L"Размер меню", 80, 125, 5, Y.size, ui::Num(L"%d%%", Y.size), x + 44.f + sw, y + 84.f, sw);
    ui::Row(U, "snow", ico::Snow, L"Зимнее настроение", L"Снежинки в меню и снег по краям окна", Y.snow, x, y + 156.f, w);
}

static const int ROWS = 6;
static void TabConfigs(float x, float y, float w) {
    float bh = 42.f, gap = 10.f, rh = 50.f, left = x + ui::PAD, by = y + 44.f;
    ui::Card(x, y, w, 106.f);
    TextMid(Bold + 17, left, y + 25.f, Solid(kText), L"Сохранить то, что настроено сейчас");
    ui::Field(U, "new", L"new", left, by, w - ui::PAD * 2.f - 160.f, bh, L"Нажми и напиши название");
    bool typed = U.field == L"new";
    if (ui::Press(U, "config save", ico::Disk, L"Сохранить", x + w - ui::PAD - 150.f, by, 150.f, bh, true) || (typed && U.done)) {
        ConfigSave(typed ? U.text : L"", V, Y, false);
        U.field.clear();
        g_from = 0;
        for (int i = 0; i < (int)g_configs.size(); i++) if (g_configs[i] == g_configName) g_from = i;
    }

    y += 116.f;
    ui::Card(x, y, w, 24.f + ROWS * rh);
    int count = (int)g_configs.size();
    g_from = (std::max)(0, (std::min)(g_from, count - ROWS));
    float mid = y + 12.f + ROWS * rh / 2.f;
    if (!count) {
        TextCenter(Bold + 17, x + w / 2.f, mid - 26.f, Solid(kText), L"Пока ничего не сохранено");
        TextCenter(14, x + w / 2.f, mid, Solid(kMuted), L"Настрой всё под себя, напиши название и нажми «Сохранить».");
        TextCenter(14, x + w / 2.f, mid + 22.f, Solid(kMuted), L"Файл конфига можно отдать другу: он кладёт его в configs.");
    }
    for (int i = 0; i < ROWS && g_from + i < count; i++) {
        std::wstring name = g_configs[g_from + i], field = L"name " + name;
        std::string n = std::to_string(i);
        float h = rh - 6.f, ry = y + 15.f + i * rh, cy = ry + h / 2.f, rx = left;
        float bin = x + w - ui::PAD - 16.f - (count > ROWS ? 44.f : 0.f);
        float pen = bin - 38.f, disk = pen - 38.f, room = disk - 28.f - rx;
        if (U.field == field) {
            ui::Field(U, ("config" + n).c_str(), field, rx, ry, room, h, L"");
            if (U.done || (U.clicked && !ui::Over(U, rx, ry, room, h))) {
                std::wstring to = U.text;
                U.field.clear();
                ConfigRename(name, to);
                U.clicked = false;
                break;
            }
        } else {
            bool mine = g_configName == name;
            std::string key = "config" + n;
            if (ui::Click(U, key, rx, ry, room, h)) { ConfigLoad(name, V, Y); g_sure.clear(); g_over.clear(); break; }
            float on = ui::Anim(U, "mine " + key, mine ? 1.f : 0.f);
            float hot = ui::Hot(U, key, ui::Over(U, rx, ry, room, h));
            Round(rx, ry, room, h, h / 2.f, A(kWhite, 12.f + 26.f * hot));
            ui::Candy(U, rx, ry, room, h, h / 2.f, on);
            Rgb c = Mix(kText, ui::InkOnAccent(U), on);
            const wchar_t* state = g_sure == name ? L"Удалить? Ещё раз" : g_over == name ? L"Перезаписать? Ещё раз" : mine ? L"Загружен" : hot > 0.5f ? L"Загрузить" : L"";
            IconAt(16, rx + 24.f, cy, Solid(c), ico::Sliders);
            TextMid(Bold + 15, rx + 46.f, cy, Solid(c), Fit(Bold + 15, name, room - 76.f - Width(14, state)));
            TextRight(14, rx + room - 18.f, cy,
                Solid(mine ? c : g_sure == name ? Rgb{ 255, 120, 110 } : g_over == name ? Rgb{ 255, 206, 90 } : c), state);
        }
        if (ui::SmallBtn(U, "disk" + n, ico::Disk, disk, cy, g_over == name ? Rgb{ 255, 176, 58 } : kWhite)) {
            g_sure.clear();
            if (g_over != name) g_over = name;
            else { g_over.clear(); ConfigSave(name, V, Y, true); break; }
        }
        if (ui::SmallBtn(U, "pen" + n, ico::Pen, pen, cy, kWhite)) {
            g_sure.clear(); g_over.clear(); ui::OpenField(U, field, name);
        }
        if (ui::SmallBtn(U, "bin" + n, ico::Bin, bin, cy, g_sure == name ? Rgb{ 255, 60, 60 } : kWhite)) {
            g_over.clear();
            if (g_sure != name) g_sure = name;
            else { g_sure.clear(); ConfigDelete(name); break; }
        }
    }
    if (count > ROWS) {
        for (int i = 0; i < 2; i++) {
            if (ui::SmallBtn(U, i ? "cfg down" : "cfg up", i ? ico::Down : ico::Up,
                x + w - ui::PAD - 16.f, y + 15.f + (i ? ROWS - 1 : 0) * rh + (rh - 6.f) / 2.f, kWhite))
                g_from = (std::max)(0, (std::min)(count - ROWS, g_from + (i ? ROWS : -ROWS)));
        }
    }
    y += 34.f + ROWS * rh;
    float bw = (w - gap * 2.f) / 3.f;
    if (ui::Press(U, "config folder", ico::Folder, L"Открыть папку", x, y, bw, bh, false)) ConfigFolder();
    if (ui::Press(U, "config scan", ico::Again, L"Обновить", x + bw + gap, y, bw, bh, false)) { g_configNote.clear(); ConfigScan(); }
    TextMid(14, x + (bw + gap) * 2.f + 6.f, y + bh / 2.f, Solid(Mix(ui::Acc(U, 0.2f), kWhite, 0.2f)), Fit(14, g_configNote, bw - 10.f));
}

// ---- Window chrome ----
static float Bump(float t) { return 0.5f + 0.27f * sinf(t * 1.7f + 1.f) + 0.23f * sinf(t * 4.1f); }
static float Arc(float dx, float w, float r) {
    dx = (std::min)(dx, w - dx);
    return dx >= r ? 0.f : r - sqrtf((std::max)(0.f, r * r - (r - dx) * (r - dx)));
}

static void Base() {
    memset(px, 0, (size_t)W * H * 4);
    float before = Alpha, d = Y.dark / 50.f, r = 44.f;
    Alpha = 1.f;
    auto mixed = [](float t, float sh) { return Mix(kNight, Accent(Y.palette, t), sh); };
    Shadow(0, 0, WIN_W, WIN_H, r, 60.f, 22.f, A(kBlack, 120.f));
    Glass(0, 0, WIN_W, WIN_H, r, 34.f, g_x, g_y);
    Round(0, 0, WIN_W, WIN_H, r,
        A(mixed(0, 0.34f), 112.f * d), A(mixed(1, 0.12f), 124.f * d),
        A(mixed(1, 0.42f), 128.f * d), A(kNight, 136.f * d));
    Rim(0, 0, WIN_W, WIN_H, r, 1.f);
    if (Y.snow) {
        Snow(r * 0.3f, WIN_W - r * 0.3f, { 244, 249, 255 }, 215, { 186, 208, 242 }, 150, [&](float x, float& t, float& e) {
            float q = (x - r * 0.3f) / (WIN_W - r * 0.6f) * 70.f;
            e = WIN_H - Arc(x, WIN_W, r) - 1.f;
            t = e - (5.f + 11.f * Bump(x / 70.f)) * sqrtf((std::min)(1.f, (std::max)(0.f, (std::min)(q, 70.f - q)) / 8.f));
        });
        float from = r * 0.35f, span = WIN_W - from * 2.f;
        Snow(from, WIN_W - from, kWhite, 250, { 198, 218, 246 }, 240, [&](float x, float& t, float& e) {
            float q = ui::Clamp((x - from) / span);
            float end = sqrtf((std::min)(1.f, (std::min)(q, 1.f - q) * 7.f));
            float edge = Arc(x, WIN_W, r), h = 13.f * end * (0.45f + 0.75f * Bump(x / 26.f));
            t = edge - h;
            e = edge + h * (0.25f + 0.55f * Bump(x / 11.f + 3.f));
        });
    }
    RoundV(12.f, 12.f, 200.f, WIN_H - 24.f, 33.f, A(kWhite, 24.f), A(kWhite, 10.f));
    Rim(12.f, 12.f, 200.f, WIN_H - 24.f, 33.f, 0.5f);
    g_back.assign(px, px + (size_t)W * H);
    Alpha = before;
    g_base = false;
}

static const struct { const wchar_t* name; const wchar_t* about; wchar_t icon; void (*paint)(float, float, float); } kTabs[] = {
    { L"Визуал",      L"Цвета, комфорт зрения, зум и размытие",          ico::Eye,     TabVisuals },
    { L"HUD и экран", L"Ватермарка, FPS, часы, компас и прицел",         ico::Panels,  TabHud     },
    { L"Стиль меню",  L"Палитры, стекло, размер и зимнее настроение",    ico::Palette, TabStyle   },
    { L"Конфиги",     L"Сохранение и обмен наборами настроек",           ico::Folder,  TabConfigs },
};
static const int TABS = (int)(sizeof kTabs / sizeof *kTabs), STYLE_TAB = 2, CONFIGS_TAB = 3;

static void OpenTab(int i) {
    if (i != g_tab) {
        g_tab = i; g_appear = 0.f; g_waitKey = false;
        U.field.clear(); g_sure.clear(); g_over.clear(); g_configNote.clear();
        if (i == CONFIGS_TAB) ConfigScan();
    }
}

static void Sidebar() {
    float x = 12.f, y = 12.f, w = 200.f;
    Glow(x + 48.f, y + 46.f, 46.f, A(ui::Acc(U, 0.4f), 60.f));
    Pair(Bold + 22, 15, x + 98.f, 59.f, 24.f, Solid(kWhite), APP_SHORT, Solid(Mix(ui::Acc(U, 0.f), kWhite, 0.35f)), APP_TAG);
    float top = 112.f, step = 55.f, tx = x + 12.f, tw = w - 24.f, th = 46.f;
    ui::Candy(U, tx, top + ui::Anim(U, "tab", (float)g_tab) * step, tw, th, th / 2.f, 1.f);
    for (int i = 0; i < TABS; i++) {
        float ty = top + i * step;
        std::string key = "tab" + std::to_string(i);
        if (ui::Click(U, key, tx, ty, tw, th)) OpenTab(i);
        bool on = g_tab == i;
        float hot = ui::Hot(U, key, !on && ui::Over(U, tx, ty, tw, th));
        if (hot > 0.01f) Round(tx, ty, tw, th, th / 2.f, A(kWhite, 34.f * hot));
        Ink c = Solid(on ? ui::InkOnAccent(U) : Mix(kMuted, kWhite, hot));
        IconAt(16, tx + 25.f, ty + th / 2.f, c, kTabs[i].icon);
        TextMid(on ? Bold + 15 : 15, tx + 47.f, ty + th / 2.f, c, kTabs[i].name);
    }
    float ly = 536.f, sx = x + w / 2.f - 72.f;
    std::wstring name = std::wstring(L"Цвет: ") + kPalettes[Y.palette].name;
    float more = ui::Hot(U, "colors", ui::Over(U, x, ly - 6.f, w, 26.f));
    if (U.clicked && ui::Over(U, x, ly - 6.f, w, 26.f)) OpenTab(STYLE_TAB);
    TextCenter(14, x + w / 2.f, ly + 8.f, Solid(Mix(kMuted, kWhite, more)), name);
    for (int q = 0; q < 5; q++, sx += 36.f) {
        int i = q == 4 && Y.palette > 4 ? Y.palette : q;
        bool over = ui::Over(U, sx - 16.f, 582.f - 16.f, 32.f, 32.f);
        if (U.clicked && over) Y.palette = i;
        ui::Swatch(i, sx, 582.f, 11.f, Y.palette == i, ui::Hot(U, "quick" + std::to_string(q), over));
    }
}

static void Alive() {
    if (g_logo) {
        float lh = 84.f, lw = lh * g_logo->GetWidth() / (float)g_logo->GetHeight();
        float bob = (Y.snow || Y.move) ? 1.5f * sinf((float)fmod(U.now, 6000.0) * 1.6f) : 0.f;
        gfx->DrawImage(g_logo, Gdiplus::RectF((62.f - lw / 2.f + OX) * K, (59.f - lh / 2.f + bob + OY) * K, lw * K, lh * K));
    }
    if (Y.snow) {
        for (int i = 0; i < 60; i++) {
            float speed = 16.f + (i * 37 % 26), size = 1.f + (i * 13 % 17) / 8.f;
            float dx = fmodf(i * 97.3f + 14.f * sinf((float)fmod(U.now, 6000.0) * 0.7f + i) + WIN_W, WIN_W);
            float dy = (float)fmod(i * 61.7 + U.now * speed, WIN_H);
            if (dy < Arc(dx, WIN_W, 44.f) + 4.f || dy > WIN_H - Arc(dx, WIN_W, 44.f) - 4.f || (dx < 110.f && dy < 106.f)) continue;
            float a = 70.f + (i * 29 % 90);
            Edge(Place(dx - size, dy - size, size * 2.f, size * 2.f, size, 1.f), 1e6f, 0.5f,
                [&](UINT* p, int, int, float d, float, float) {
                    size_t n = p - px;
                    UINT u = g_still[n], v = g_back[n];
                    int diff = 0;
                    for (int b = 0; b < 24; b += 8) diff += abs((int)(u >> b & 255) - (int)(v >> b & 255));
                    float q = ui::Clamp((130.f - diff) / 60.f);
                    if (q > 0) Dot(p, A(kWhite, a).c, q * (std::min)(1.f, 0.5f - d));
                });
        }
    }
}

static void Paint() {
    U.stops.clear();
    U.moving = false;
    U.palette = Y.palette;
    U.move = Y.move;
    OX = OY = MARGIN;
    if (g_base) Base();
    memcpy(px, g_back.data(), (size_t)W * H * 4);
    float hot = ui::Hot(U, "close", ui::Over(U, WIN_W - 64.f, 22.f, 42.f, 42.f)), cx = WIN_W - 43.f;
    Round(cx - 21.f, 22.f, 42.f, 42.f, 21.f, A(kWhite, 26.f + 40.f * hot));
    Rim(cx - 21.f, 22.f, 42.f, 42.f, 21.f, 0.6f + 0.4f * hot);
    IconAt(16, cx, 43.f, A(kWhite, 215.f + 40.f * hot), ico::Close);
    if (G.ready && G.fps > 0.f) {
        std::wstring f = ui::Num(L"%d FPS", (int)(G.fps + 0.5f));
        float fw = Width(Bold + 17, f) + 30.f;
        Round(cx - 33.f - fw, 25.f, fw, 36.f, 18.f, A(kWhite, 22.f));
        Rim(cx - 33.f - fw, 25.f, fw, 36.f, 18.f, 0.4f);
        TextMid(Bold + 17, cx - 18.f - fw, 43.f, Solid(Mix(ui::Acc(U, 0.f), kWhite, 0.3f)), f);
    }
    Sidebar();
    g_appear += (1.f - g_appear) * (std::min)(1.f, U.dt * 11.f);
    if (g_appear > 0.995f) g_appear = 1.f; else U.moving = true;
    TextMid(Bold + 34, SIDE + 4.f, 43.f, Solid(kWhite), kTabs[g_tab].name);
    TextMid(15, SIDE + 6.f, 75.f, g_waitKey ? Solid(Mix(ui::Acc(U, 0.f), kWhite, 0.2f)) : A(kWhite, 215.f),
        g_waitKey ? L"Нажми клавишу для зума. Esc: отменить" : kTabs[g_tab].about);
    Alpha = g_appear;
    OY = MARGIN + (1.f - g_appear) * 16.f;
    kTabs[g_tab].paint(SIDE, HEAD, WIN_W - SIDE - 22.f);
    Alpha = 1.f;
    OY = MARGIN;
    for (const ui::Stop& s : U.stops)
        if (s.key == U.focus) Border(s.x - 2.f, s.y - 2.f, s.w + 4.f, s.h + 4.f, (std::min)(s.h / 2.f + 2.f, 24.f), Solid(kWhite), 1.8f);
    if (Y.move) U.moving = true;
    g_still.assign(px, px + (size_t)W * H);
    Alive();
}

static bool g_dirty = true;
static float Scale() {
    RECT r; GetWindowRect(g_owner, &r);
    float h = float(r.bottom - r.top), w = float(r.right - r.left);
    float k = (std::max)(0.8f, h / 1080.f) * Y.size / 100.f;
    float fit = (std::min)(h * 0.97f / (WIN_H + 20.f), w * 0.98f / WIN_W);
    return (std::max)(0.55f, (std::min)(k, fit));
}

static void Show() {
    POINT at{ g_x, g_y + (int)((1.f - g_fade) * 18.f * K) }, from{};
    SIZE sz{ W, H };
    BLENDFUNCTION b{ AC_SRC_OVER, 0, (BYTE)(255.f * g_fade), AC_SRC_ALPHA };
    UpdateLayeredWindow(g_wnd, nullptr, &at, &sz, dc, &from, 0, &b, ULW_ALPHA);
}

static void Render() {
    static LARGE_INTEGER fr, last;
    LARGE_INTEGER t; QueryPerformanceCounter(&t);
    if (!fr.QuadPart) QueryPerformanceFrequency(&fr);
    U.dt = last.QuadPart ? (std::min)(0.05f, float(t.QuadPart - last.QuadPart) / fr.QuadPart) : 0.016f;
    last = t;
    U.now += U.dt;
    { std::lock_guard<std::mutex> l(g_lock); V = g_visuals; Y = g_style; G = g_status; }
    VisualSettings v0 = V; StyleSettings y0 = Y;
    Paint();
    g_dirty = false;
    bool vc = memcmp(&V, &v0, sizeof V) != 0, yc = memcmp(&Y, &y0, sizeof Y) != 0;
    if (vc || yc) {
        { std::lock_guard<std::mutex> l(g_lock); if (vc) g_visuals = V; if (yc) g_style = Y; }
        MenuSettingsChanged();
        g_dirty = true;
        if (yc) g_base = true;
    }
}

static void Resize() {
    float k = Scale();
    int cx = g_x + W / 2, cy = g_y + H / 2;
    if (k == K && px) return;
    if (!Open(k, WIN_W + MARGIN * 2.f, WIN_H + MARGIN + BELOW)) return;
    g_x = cx - W / 2; g_y = cy - H / 2;
    g_base = g_dirty = true;
}

static void Quit() {
    if (!U.shown) return;
    U.shown = false; U.active.clear(); U.field.clear(); g_sure.clear(); g_over.clear();
    g_waitKey = U.dragging = U.down = false;
    if (GetCapture() == g_wnd) ReleaseCapture();
    SetWindowLongPtrW(g_wnd, GWL_EXSTYLE, GetWindowLongPtrW(g_wnd, GWL_EXSTYLE) | WS_EX_TRANSPARENT);
    MenuClosed(g_owner);
}

void MenuFrame() {
    static ULONGLONG at;
    if (g_broken || !px || (!U.shown && g_fade <= 0.f)) return;
    ULONGLONG now = GetTickCount64();
    bool fading = g_fade != (U.shown ? 1.f : 0.f);
    if (!U.field.empty()) {
        static bool blink;
        bool b = ui::Caret();
        if (b != blink) { blink = b; g_dirty = true; }
        if (!U.shown) U.field.clear();
    }
    bool full = g_dirty || U.moving || fading;
    if (!full && !(Y.snow && now - at >= 40)) return;
    if (now - at < (U.active.empty() && !U.dragging && Y.move && !g_dirty ? 40u : 12u)) return;
    if (!full) {
        U.now += (now - at) / 1000.0;
        at = now;
        memcpy(px, g_still.data(), (size_t)W * H * 4);
        Alive();
        Show();
        return;
    }
    at = now;
    if (U.active != "size") Resize();
    Render();
    if (fading) {
        g_fade += U.shown ? U.dt * 7.f : -U.dt * 9.f;
        g_fade = ui::Clamp(g_fade);
        if (!U.shown && g_fade < 0.03f) { g_fade = 0.f; ShowWindow(g_wnd, SW_HIDE); return; }
        if (g_fade > 0.98f && U.shown) g_fade = 1.f;
    }
    Show();
}

static void TakeKey(int k) {
    g_waitKey = false;
    { std::lock_guard<std::mutex> l(g_lock); g_visuals.zoomKey = k; }
    MenuSettingsChanged();
    g_dirty = true;
}

static void Now() {
    Render();
    U.clicked = U.done = false;
    U.press.clear();
    U.step = 0;
    g_dirty = true;
}

static void Move(int d) {
    if (U.stops.empty()) return;
    int n = (int)U.stops.size(), i = -1;
    for (int q = 0; q < n; q++) if (U.stops[q].key == U.focus) i = q;
    if (i < 0) for (int q = 0; q < n; q++) if (U.stops[q].key == "tab" + std::to_string(g_tab)) i = q - d;
    U.focus = U.stops[((i + d) % n + n) % n].key;
    g_dirty = true;
}

static LRESULT CALLBACK Proc(HWND h, UINT m, WPARAM w, LPARAM l) {
    if (m == WM_MOUSEMOVE || m == WM_LBUTTONDOWN || m == WM_LBUTTONUP) {
        U.mx = GET_X_LPARAM(l) / K - MARGIN;
        U.my = GET_Y_LPARAM(l) / K - MARGIN;
        g_dirty = true;
    }
    switch (m) {
    case WM_SETCURSOR: SetCursor(g_cursor ? g_cursor : LoadCursor(nullptr, IDC_ARROW)); return TRUE;
    case WM_MOUSEMOVE:
        if (U.dragging) {
            POINT p; GetCursorPos(&p);
            g_x += p.x - g_grab.x; g_y += p.y - g_grab.y;
            g_grab = p; g_base = true;
        }
        { TRACKMOUSEEVENT t{ sizeof t, TME_LEAVE, h }; TrackMouseEvent(&t); }
        return 0;
    case WM_MOUSELEAVE: if (!U.down) { U.mx = U.my = -1000.f; g_dirty = true; } return 0;
    case WM_LBUTTONDOWN:
        if (!U.shown) return 0;
        U.focus.clear(); U.down = true; SetCapture(h);
        if (U.mx >= WIN_W - 64 && U.mx < WIN_W - 22 && U.my >= 22 && U.my < 64) {
            ReleaseCapture(); U.down = false; MenuToggle(g_owner); return 0;
        }
        if (U.my >= 0 && U.my < 92 && U.mx >= 0 && U.mx < WIN_W) {
            U.dragging = true; GetCursorPos(&g_grab); return 0;
        }
        U.clicked = true; Now(); return 0;
    case WM_LBUTTONUP:
    case WM_CAPTURECHANGED:
        if (U.down) { U.down = U.dragging = false; U.active.clear(); if (m == WM_LBUTTONUP) ReleaseCapture(); g_dirty = true; }
        return 0;
    case WM_MBUTTONDOWN: if (g_waitKey) TakeKey(VK_MBUTTON); return 0;
    case WM_XBUTTONDOWN: if (g_waitKey) TakeKey(HIWORD(w) == XBUTTON1 ? VK_XBUTTON1 : VK_XBUTTON2); return TRUE;
    case WM_SYSKEYDOWN:  if (g_waitKey) { TakeKey((int)w); return 0; } break;
    case WM_SYSCOMMAND:  if ((w & 0xFFF0) == SC_KEYMENU) return 0; break;
    case WM_KEYDOWN:
        if (!U.shown) return 0;
        if (g_waitKey) { if (w == VK_ESCAPE) { g_waitKey = false; g_dirty = true; } else if (!(GetKeyState(VK_RSHIFT) < 0)) TakeKey((int)w); return 0; }
        if (!U.field.empty()) { if (w == VK_ESCAPE) { U.field.clear(); g_dirty = true; } else if (w == VK_RETURN) { U.done = true; Now(); } return 0; }
        if (w == VK_ESCAPE) { MenuToggle(g_owner); return 0; }
        if (w == VK_DOWN || w == VK_TAB) Move(1);
        else if (w == VK_UP) Move(-1);
        else if (w == VK_LEFT || w == VK_RIGHT) {
            bool sl = false;
            for (auto& q : U.stops) if (q.key == U.focus) sl = q.slider;
            if (sl) { U.step = w == VK_RIGHT ? 1 : -1; Now(); }
            else Move(w == VK_RIGHT ? 1 : -1);
        }
        else if ((w == VK_RETURN || w == VK_SPACE) && !U.focus.empty()) { U.press = U.focus; Now(); }
        return 0;
    case WM_CHAR:
        if (U.field.empty() || !U.shown) return 0;
        if (w == 8) { if (!U.text.empty()) U.text.pop_back(); }
        else if (ConfigLetter((wchar_t)w) && U.text.size() < 28 && !(w == L' ' && U.text.empty())) U.text += (wchar_t)w;
        g_dirty = true;
        return 0;
    case WM_MOUSEWHEEL:
        if (U.shown && g_tab == CONFIGS_TAB && U.field.empty()) {
            g_from += GET_WHEEL_DELTA_WPARAM(w) < 0 ? 1 : -1;
            g_sure.clear(); g_over.clear(); g_dirty = true;
        }
        return 0;
    case WM_ACTIVATE: if (LOWORD(w) == WA_INACTIVE) Quit(); return 0;
    case WM_CLOSE: return 0;
    }
    return DefWindowProcW(h, m, w, l);
}

static HGLOBAL Resource(int id, void** data, DWORD* size) {
    HRSRC r = FindResourceW(g_inst, MAKEINTRESOURCEW(id), RT_RCDATA);
    HGLOBAL h = r ? LoadResource(g_inst, r) : nullptr;
    *data = h ? LockResource(h) : nullptr;
    *size = r ? SizeofResource(g_inst, r) : 0;
    return h;
}

static void MakeCursor(float k) {
    if (g_cursor) { DestroyCursor(g_cursor); g_cursor = nullptr; }
    int n = 40;
    Gdiplus::Bitmap b(n, n, PixelFormat32bppARGB);
    {
        Gdiplus::Graphics g(&b);
        g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
        g.TranslateTransform(4.f, 4.f);
        g.ScaleTransform(k, k);
        Gdiplus::PointF p[] = { { 0, 0 }, { 0, 20 }, { 5.2f, 15.4f }, { 14.6f, 14.6f } };
        Rgb a = Accent(Y.palette, 0.5f);
        for (int i = 4; i > 0; i--) {
            Gdiplus::Pen glow(Gdiplus::Color(26, (BYTE)a.r, (BYTE)a.g, (BYTE)a.b), i * 2.2f);
            glow.SetLineJoin(Gdiplus::LineJoinRound);
            g.DrawPolygon(&glow, p, 4);
        }
        Gdiplus::SolidBrush f(Gdiplus::Color(255, 255, 255, 255));
        g.FillPolygon(&f, p, 4);
        Gdiplus::Pen e(Gdiplus::Color(255, 13, 14, 18), 1.6f);
        e.SetLineJoin(Gdiplus::LineJoinRound);
        g.DrawPolygon(&e, p, 4);
    }
    HICON ic = nullptr;
    if (b.GetHICON(&ic) != Gdiplus::Ok) return;
    ICONINFO ii; GetIconInfo(ic, &ii);
    ii.fIcon = FALSE; ii.xHotspot = ii.yHotspot = 4;
    g_cursor = (HCURSOR)CreateIconIndirect(&ii);
    DeleteObject(ii.hbmColor); DeleteObject(ii.hbmMask); DestroyIcon(ic);
}

static ULONG_PTR g_gdip;
void MenuDestroy(HINSTANCE inst) {
    U.shown = false; g_fade = 0.f;
    if (g_wnd) DestroyWindow(g_wnd);
    g_wnd = nullptr;
    delete g_logo; g_logo = nullptr;
    Shutdown();
    if (g_cursor) DestroyCursor(g_cursor);
    g_cursor = nullptr;
    g_back.clear(); g_still.clear(); U.anims.clear(); U.stops.clear();
    UnregisterClassW(APP_WINDOW_CLASS, inst);
    if (g_gdip) Gdiplus::GdiplusShutdown(g_gdip);
    g_gdip = 0;
}

void MenuCreate(HINSTANCE inst) {
    g_inst = inst; g_broken = false;
    Gdiplus::GdiplusStartupInput in;
    Gdiplus::GdiplusStartup(&g_gdip, &in, nullptr);
    void* p = nullptr; DWORD n = 0;
    if (Resource(RES_ICONS, &p, &n), p) {
        icons = new Gdiplus::PrivateFontCollection;
        icons->AddMemoryFont(p, n);
    }
    if (Resource(RES_LOGO, &p, &n), p) {
        if (HGLOBAL h = GlobalAlloc(GMEM_MOVEABLE, n)) {
            memcpy(GlobalLock(h), p, n); GlobalUnlock(h);
            IStream* s = nullptr;
            if (SUCCEEDED(CreateStreamOnHGlobal(h, TRUE, &s))) {
                Gdiplus::Bitmap full(s);
                int lh = 168, lw = full.GetHeight() ? (int)(lh * full.GetWidth() / full.GetHeight()) : 0;
                if (lw) {
                    g_logo = new Gdiplus::Bitmap(lw, lh, PixelFormat32bppPARGB);
                    Gdiplus::Graphics g(g_logo);
                    g.SetInterpolationMode(Gdiplus::InterpolationModeHighQualityBicubic);
                    g.SetPixelOffsetMode(Gdiplus::PixelOffsetModeHighQuality);
                    g.DrawImage(&full, Gdiplus::RectF(0, 0, (float)lw, (float)lh));
                }
                s->Release();
            }
        }
    }
    WNDCLASSW c{};
    c.lpfnWndProc = Proc; c.hInstance = inst; c.lpszClassName = APP_WINDOW_CLASS;
    RegisterClassW(&c);
    g_wnd = CreateWindowExW(WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_LAYERED,
        c.lpszClassName, APP_NAME, WS_POPUP, 0, 0, 16, 16, nullptr, nullptr, inst, nullptr);
}

bool MenuVisible() { return U.shown; }
void MenuRefresh() { g_dirty = true; }

static bool Prepare(HWND owner) {
    g_owner = owner;
    { std::lock_guard<std::mutex> l(g_lock); Y = g_style; }
    RECT r; GetWindowRect(owner, &r);
    if (!Open(Scale(), WIN_W + MARGIN * 2.f, WIN_H + MARGIN + BELOW)) return false;
    g_x = (r.left + r.right - (int)(WIN_W * K)) / 2 - (int)(MARGIN * K);
    g_y = (r.top + r.bottom - (int)(WIN_H * K)) / 2 - (int)(MARGIN * K);
    g_base = g_dirty = true; U.focus.clear(); U.mx = U.my = -1000.f; g_appear = 0.f;
    if (g_tab == CONFIGS_TAB) ConfigScan();
    return true;
}

void MenuToggle(HWND owner) {
    if (U.shown) { SetForegroundWindow(owner); Quit(); return; }
    if (g_broken) return;
    RECT r; GetWindowRect(owner, &r);
    if (g_fade <= 0.f) Capture(r);
    if (!Prepare(owner)) return;
    MakeCursor((std::max)(1.f, K));
    MenuOpened(owner);
    SetWindowLongPtrW(g_wnd, GWL_EXSTYLE, GetWindowLongPtrW(g_wnd, GWL_EXSTYLE) & ~WS_EX_TRANSPARENT);
    U.shown = true;
    g_fade = (std::max)(g_fade, 0.05f);
    Now();
    Show();
    SetWindowPos(g_wnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
    SetForegroundWindow(g_wnd);
    SetFocus(g_wnd);
}

#ifdef MENU_TEST
void MenuShot(HWND owner, const UINT* picture, int w, int h, int tab, float mx, float my, bool click,
              std::vector<UINT>& out, int& ow, int& oh) {
    GetWindowRect(owner, &shot);
    if (picture) SetPicture(picture, w, h);
    if (!px) { Prepare(owner); U.shown = true; g_fade = 1.f; }
    if (tab >= 0) OpenTab(tab);
    U.mx = mx; U.my = my; U.clicked = click;
    Render(); U.clicked = false;
    for (int i = 0; i < 40; i++) { Sleep(10); Render(); }
    out.assign(px, px + (size_t)W * H);
    ow = W; oh = H;
}
double MenuCost(bool idle) {
    LARGE_INTEGER a, b, f; QueryPerformanceFrequency(&f); QueryPerformanceCounter(&a);
    for (int i = 0; i < 30; i++) {
        if (idle) { memcpy(px, g_still.data(), (size_t)W * H * 4); Alive(); }
        else Render();
    }
    QueryPerformanceCounter(&b);
    return double(b.QuadPart - a.QuadPart) * 1000.0 / f.QuadPart / 30.0;
}
#endif

#ifdef MENU_DEMO
// Interactive standalone desktop preview (no game required).
std::mutex g_lock;
VisualSettings g_visuals;
StyleSettings g_style;
RuntimeStatus g_status;
HWND g_game;

void Log(const char* f, ...) { va_list a; va_start(a, f); vprintf(f, a); va_end(a); puts(""); }
void MenuSettingsChanged() { ConfigWrite(DefaultConfigFolder() + APP_INI_NAME, g_visuals, g_style); }
void MenuOpened(HWND) {}
void MenuClosed(HWND) { PostQuitMessage(0); }

static LRESULT CALLBACK BackProc(HWND h, UINT m, WPARAM w, LPARAM l) {
    if (m == WM_PAINT) {
        PAINTSTRUCT ps; HDC dc = BeginPaint(h, &ps);
        RECT r; GetClientRect(h, &r);
        Gdiplus::Graphics g(dc);
        g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
        g.Clear(Gdiplus::Color(255, 17, 18, 22));
        auto orb = [&](float x, float y, float rad, Gdiplus::Color c) {
            Gdiplus::GraphicsPath p; p.AddEllipse(x - rad, y - rad, rad * 2, rad * 2);
            Gdiplus::PathGradientBrush b(&p); b.SetCenterColor(c);
            Gdiplus::Color none(0, c.GetR(), c.GetG(), c.GetB()); int n = 1;
            b.SetSurroundColors(&none, &n); b.SetBlendBellShape(1.f); g.FillPath(&b, &p);
        };
        float fw = (float)r.right, fh = (float)r.bottom;
        orb(fw * 0.2f, fh * 0.2f, fw * 0.45f, Gdiplus::Color(210, 255, 120, 60));
        orb(fw * 0.85f, fh * 0.3f, fw * 0.48f, Gdiplus::Color(190, 90, 120, 255));
        orb(fw * 0.55f, fh * 0.9f, fw * 0.45f, Gdiplus::Color(180, 240, 56, 124));
        EndPaint(h, &ps);
        return 0;
    }
    if (m == WM_DESTROY) { PostQuitMessage(0); return 0; }
    return DefWindowProcW(h, m, w, l);
}

int WINAPI wWinMain(HINSTANCE inst, HINSTANCE, PWSTR, int) {
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    g_folder = DefaultConfigFolder();
    ConfigRead(g_folder + APP_INI_NAME, g_visuals, g_style);
    g_status.fps = 144.f;
    g_status.ready = true;
    WNDCLASSW wc{}; wc.lpfnWndProc = BackProc; wc.hInstance = inst; wc.lpszClassName = L"NewVisualDemoBg";
    RegisterClassW(&wc);
    int sw = 1280, sh = 760;
    HWND bg = CreateWindowExW(0, wc.lpszClassName, APP_NAME L" — Preview",
        WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX,
        (GetSystemMetrics(SM_CXSCREEN) - sw) / 2, (GetSystemMetrics(SM_CYSCREEN) - sh) / 2,
        sw, sh, nullptr, nullptr, inst, nullptr);
    BOOL dark = TRUE; DwmSetWindowAttribute(bg, 20, &dark, sizeof dark);
    ShowWindow(bg, SW_SHOW);
    UpdateWindow(bg);
    MenuCreate(inst);
    MenuToggle(bg);
    MSG msg{};
    while (true) {
        while (PeekMessageW(&msg, nullptr, 0, 0, PM_REMOVE)) {
            if (msg.message == WM_QUIT) { MenuDestroy(inst); return 0; }
            TranslateMessage(&msg); DispatchMessageW(&msg);
        }
        MenuFrame();
        Sleep(8);
    }
}
#endif
