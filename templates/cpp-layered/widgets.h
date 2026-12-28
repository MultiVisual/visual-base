// Reusable Liquid Glass widget primitives and FontAwesome 5 Free Solid icon codepoints.
#pragma once
#include <string>
#include <vector>
#include <map>
#include <initializer_list>
#include <algorithm>
#include <cmath>
#include "canvas.h"

namespace ico {
    const wchar_t
        Person   = 0xf007, Eye     = 0xf06e, Target  = 0xf05b, Panels  = 0xf009,
        Snow     = 0xf2dc, Moon    = 0xf186, Sun     = 0xf185, Cloud   = 0xf0c2,
        Magic    = 0xf0d0, Star    = 0xf005, Close   = 0xf00d, Up      = 0xf077,
        Down     = 0xf078, Disk    = 0xf0c7, Undo    = 0xf0e2, Bolt    = 0xf0e7,
        Palette  = 0xf53f, Rocket  = 0xf135, Image   = 0xf03e, Broom   = 0xf51a,
        Folder   = 0xf07b, Pen     = 0xf304, Bin     = 0xf2ed, Again   = 0xf2f1,
        Sliders  = 0xf1de, Speed   = 0xf3fd, Compass = 0xf14e, Film    = 0xf008,
        Heart    = 0xf004, Camera  = 0xf030, Drop    = 0xf043, Leaf    = 0xf06c,
        Tree     = 0xf1bb, World   = 0xf0ac, Clock   = 0xf017, Pin     = 0xf3c5,
        Music    = 0xf001, Play    = 0xf04b, Pause   = 0xf04c, Friends = 0xf0c0,
        Note     = 0xf249, Seedling= 0xf4d8, Shield  = 0xf3ed, Rain    = 0xf73d;
}

namespace ui {

struct Stop { std::string key; float x, y, w, h; bool slider; };

struct State {
    bool shown = false, dragging = false, clicked = false, down = false, done = false, moving = false;
    float mx = -1000.f, my = -1000.f, dt = 0.016f;
    double now = 0.0;
    int step = 0;
    int palette = 0, move = 0;
    std::string active, focus, press;
    std::wstring field, text;
    std::map<std::string, float> anims;
    std::vector<Stop> stops;
};

static const float PAD = 20.f;
static const float LINE = 22.f;

inline float Clamp(float v, float a = 0.f, float b = 1.f) { return v < a ? a : v > b ? b : v; }
inline Rgb Acc(const State& s, float t) { return Accent(s.palette, t, (float)fmod(s.now, 6000.0), s.move); }
inline Rgb InkOnAccent(const State& s) { return ContrastInk(Acc(s, 0.5f)); }

inline float Anim(State& s, const std::string& key, float to, float speed = 14.f) {
    auto i = s.anims.find(key);
    if (i == s.anims.end()) { s.anims[key] = to; return to; }
    float& v = i->second;
    if (fabsf(to - v) < 0.003f) v = to;
    else { v += (to - v) * (std::min)(1.f, s.dt * speed); s.moving = true; }
    return v;
}

inline bool Over(const State& s, float x, float y, float w, float h) {
    return s.shown && !s.dragging && s.mx >= x && s.my >= y && s.mx < x + w && s.my < y + h;
}

inline float Hot(State& s, const std::string& key, bool on) {
    return Anim(s, "hot " + key, on ? 1.f : 0.f);
}

inline bool Click(State& s, const std::string& key, float x, float y, float w, float h, bool slider = false) {
    s.stops.push_back({ key, x, y, w, h, slider });
    return (s.clicked && Over(s, x, y, w, h)) || (!slider && s.press == key);
}

inline bool Caret() { return GetTickCount64() % 1000 < 550; }
inline std::wstring Num(const wchar_t* f, int v) { wchar_t b[64]; swprintf_s(b, f, v); return b; }

inline std::wstring KeyName(int k) {
    switch (k) {
    case VK_MENU:     return L"Alt";
    case VK_CONTROL:  return L"Ctrl";
    case VK_SHIFT:    return L"Shift";
    case VK_MBUTTON:  return L"Колёсико";
    case VK_XBUTTON1: return L"Мышь 4";
    case VK_XBUTTON2: return L"Мышь 5";
    }
    wchar_t b[32] = L"?";
    UINT sc = MapVirtualKeyW(k, MAPVK_VK_TO_VSC);
    if (k >= VK_PRIOR && k <= VK_DELETE) sc |= 0x100;
    GetKeyNameTextW(sc << 16, b, 32);
    return b;
}

// ---- Visual building blocks ----
inline void Candy(const State& s, float x, float y, float w, float h, float r, float on) {
    if (on < 0.01f) return;
    cv::Halo(x, y, w, h, r, 14.f, cv::A(Acc(s, 0.6f), 85.f * on));
    cv::RoundH(x, y, w, h, r, cv::A(Acc(s, 0.f), 235.f * on), cv::A(Acc(s, 1.f), 235.f * on));
    cv::Sheen(x + 1.5f, y + 1.5f, w - 3.f, h - 3.f, r - 1.5f, on);
    cv::Rim(x, y, w, h, r, on);
}

inline void Card(float x, float y, float w, float h, float r = 26.f) {
    cv::RoundV(x, y, w, h, r, cv::A(kNight, 62.f), cv::A(kNight, 44.f));
    cv::RoundV(x, y, w, h, r, cv::A(kWhite, 26.f), cv::A(kWhite, 8.f));
    cv::Rim(x, y, w, h, r, 0.42f);
}

inline void Knob(float x, float y, float w, float h) {
    cv::Shadow(x, y, w, h, h / 2.f, 5.f, 2.f, cv::A(kBlack, 70.f));
    cv::RoundV(x, y, w, h, h / 2.f, cv::Solid(kWhite), cv::Solid({ 234, 236, 240 }));
}

inline void Switch(State& s, const std::string& key, float x, float y, bool state, float hot) {
    float on = Anim(s, "on " + key, state ? 1.f : 0.f);
    float kw = 32.f + 40.f * on * (1.f - on); // stretches like a drop mid-slide
    cv::Round(x, y, 58.f, 28.f, 14.f, cv::A(kWhite, 42.f + 24.f * hot));
    if (on < 0.99f) cv::Rim(x, y, 58.f, 28.f, 14.f, 0.4f * (1.f - on));
    Candy(s, x, y, 58.f, 28.f, 14.f, on);
    Knob(x + 3.f + (52.f - kw) * on, y + 3.f, kw, 22.f);
}

inline void Badge(State& s, const std::string& key, wchar_t icon, float cx, float cy, bool state) {
    float on = Anim(s, "badge " + key, state ? 1.f : 0.f, 12.f);
    cv::Disc(cx, cy, 21.f, cv::A(kWhite, 30.f));
    Candy(s, cx - 21.f, cy - 21.f, 42.f, 42.f, 21.f, on);
    cv::IconAt(20, cx, cy, cv::Solid(Mix(kWhite, InkOnAccent(s), on)), icon);
}

inline void Titles(float x, float cy, cv::Ink c, const wchar_t* label, const wchar_t* hint) {
    cv::Pair(cv::Bold + 17, 14, x, cy, LINE, c, label, cv::Solid(kMuted), hint);
}

inline void Hint(float x, float y, const wchar_t* t) {
    cv::TextMid(14, x, y + 56.f, cv::A(kMuted, 175.f), t);
}

// ---- Interactive widgets ----
inline void Row(State& s, const char* id, wchar_t icon, const wchar_t* label, const wchar_t* hint,
                int& v, float x, float y, float w, float h = 74.f) {
    std::string key = id;
    float hot = Hot(s, key, Over(s, x, y, w, h)), cy = y + h / 2.f;
    if (Click(s, key, x, y, w, h)) v ^= 1;
    Card(x, y, w, h);
    Badge(s, key, icon, x + PAD + 21.f, cy, v != 0);
    Titles(x + PAD + 58.f, cy, cv::Solid(Mix(kText, Acc(s, 0.f), hot * 0.6f)), label, hint);
    Switch(s, key, x + w - PAD - 58.f, cy - 14.f, v != 0, hot);
}

inline void Cell(State& s, const char* id, wchar_t icon, const wchar_t* label, const wchar_t* hint,
                 int& v, float x, float y, float w, float h = 118.f) {
    std::string key = id;
    float hot = Hot(s, key, Over(s, x, y, w, h)), cy = y + 38.f;
    if (Click(s, key, x, y, w, h)) v ^= 1;
    Card(x, y, w, h);
    Badge(s, key, icon, x + PAD + 21.f, cy, v != 0);
    Switch(s, key, x + w - PAD - 58.f, cy - 14.f, v != 0, hot);
    cv::TextMid(cv::Bold + 17, x + PAD, y + h - 24.f - LINE, cv::Solid(Mix(kText, Acc(s, 0.f), hot * 0.6f)), label);
    cv::TextMid(14, x + PAD, y + h - 24.f, cv::Solid(kMuted), cv::Fit(14, hint, w - PAD * 1.6f));
}

inline void Tile(State& s, const char* id, int idx, int& selected, wchar_t icon,
                 const wchar_t* title, const wchar_t* hint, float x, float y, float w, float h) {
    std::string key = std::string(id) + std::to_string(idx);
    if (Click(s, key, x, y, w, h)) selected = idx;
    float on = Anim(s, key, selected == idx ? 1.f : 0.f);
    float hot = Hot(s, key, Over(s, x, y, w, h));
    float g = 12.f * hot;
    if (on > 0.01f) cv::Halo(x, y, w, h, 22.f, 14.f, cv::A(Acc(s, 0.6f), 95.f * on));
    cv::RoundV(x, y, w, h, 22.f, cv::A(kNight, 70.f), cv::A(kNight, 40.f));
    cv::Round(x, y, w, h, 22.f,
        cv::A(Acc(s, 0.f), g + 58.f * on), cv::A(Acc(s, 0.5f), g + 30.f * on),
        cv::A(Acc(s, 1.f), g + 80.f * on), cv::A(Acc(s, 0.5f), g + 40.f * on));
    cv::Rim(x, y, w, h, 22.f, 0.4f + 0.3f * hot);
    if (on > 0.01f) cv::Border(x + 1.f, y + 1.f, w - 2.f, h - 2.f, 22.f, cv::A(Mix(Acc(s, 0.3f), kWhite, 0.25f), 245.f * on), 2.f);
    cv::IconAt(26, x + w / 2.f, y + 36.f, cv::Solid(Mix(kMuted, kWhite, on)), icon);
    cv::TextCenter(cv::Bold + 17, x + w / 2.f, y + 72.f, cv::Solid(kWhite), title);
    cv::TextCenter(14, x + w / 2.f, y + 95.f, cv::Solid(kMuted), hint);
}

inline void Slide(State& s, const char* id, const wchar_t* label, int lo, int hi, int step,
                  int& v, const std::wstring& value, float x, float y, float w, bool off = false) {
    std::string key = id;
    float before = cv::Alpha;
    if (off) cv::Alpha *= 0.45f;
    if (!off) {
        if (Click(s, key, x - 6.f, y, w + 12.f, 48.f, true)) s.active = key;
        if (s.active == key)
            v = (std::max)(lo, (std::min)(hi, lo + (int)floorf((hi - lo) * Clamp((s.mx - x) / w) / step + 0.5f) * step));
        if (s.step && s.focus == key)
            v = (std::max)(lo, (std::min)(hi, v + s.step * step));
    }
    float part = Anim(s, "pos " + key, Clamp((v - lo) / float(hi - lo)), s.active == key ? 60.f : 16.f);
    float hot = Hot(s, "s " + key, !off && (s.active == key || Over(s, x, y, w, 48.f)));
    cv::TextMid(14, x, y + 12.f, cv::Solid(kMuted), label);
    cv::TextRight(cv::Bold + 15, x + w, y + 12.f, cv::Solid(kText), value);
    float by = y + 31.f, fill = (std::max)(7.f, w * part);
    cv::Round(x, by, w, 7.f, 3.5f, cv::A(kWhite, 38.f));
    cv::Halo(x, by, fill, 7.f, 3.5f, 8.f, cv::A(Acc(s, 0.4f), 70.f));
    cv::RoundH(x, by, fill, 7.f, 3.5f, cv::Solid(Acc(s, 0.f)), cv::Solid(Acc(s, 0.25f + 0.75f * part)));
    float kw = 26.f + 6.f * hot, kh = 17.f + 3.f * hot;
    Knob(x + (w - kw) * part, by + 3.5f - kh / 2.f, kw, kh);
    cv::Alpha = before;
}

inline bool Press(State& s, const char* id, wchar_t icon, const wchar_t* label,
                  float x, float y, float w, float h, bool bright) {
    std::string key = id;
    float hot = Hot(s, key, Over(s, x, y, w, h));
    if (bright) Candy(s, x, y, w, h, h / 2.f, 0.82f + 0.18f * hot);
    else {
        cv::Round(x, y, w, h, h / 2.f, cv::A(kWhite, 26.f + 30.f * hot));
        cv::Rim(x, y, w, h, h / 2.f, 0.5f + 0.4f * hot);
    }
    cv::Ink c = cv::Solid(bright ? InkOnAccent(s) : kWhite);
    float tx = x + (w - cv::Width(cv::Bold + 15, label) - (icon ? 26.f : 0.f)) / 2.f;
    if (icon) { cv::IconAt(16, tx + 8.f, y + h / 2.f, c, icon); tx += 26.f; }
    cv::TextMid(cv::Bold + 15, tx, y + h / 2.f, c, label);
    return Click(s, key, x, y, w, h);
}

inline void Pick(State& s, const char* id, std::initializer_list<const wchar_t*> names,
                 int& v, float x, float y, float w, float h) {
    int n = (int)names.size(), i = 0;
    float one = (w - 6.f * (n - 1)) / n;
    for (const wchar_t* t : names) {
        std::string key = id + std::to_string(i);
        if (Click(s, key, x, y, one, h)) v = i;
        float on = Anim(s, "pick " + key, v == i ? 1.f : 0.f);
        float hot = Hot(s, key, Over(s, x, y, one, h));
        cv::Round(x, y, one, h, h / 2.f, cv::A(kWhite, 26.f + 22.f * hot));
        cv::Rim(x, y, one, h, h / 2.f, 0.4f);
        Candy(s, x, y, one, h, h / 2.f, on);
        cv::TextCenter(14, x + one / 2.f, y + h / 2.f, cv::Solid(Mix(kText, InkOnAccent(s), on)), t);
        x += one + 6.f;
        i++;
    }
}

inline void Swatch(int paletteIndex, float x, float y, float r, bool on, float hot) {
    r += 1.5f * hot;
    if (on) cv::Border(x - r - 4.f, y - r - 4.f, (r + 4.f) * 2.f, (r + 4.f) * 2.f, r + 4.f, cv::Solid(kWhite), 2.f);
    bool rb = kPalettes[paletteIndex].rainbow;
    Rgb a = Accent(paletteIndex, 0.f);
    Rgb b = Accent(paletteIndex, rb ? 0.25f : 0.5f);
    Rgb c = Accent(paletteIndex, rb ? 0.55f : 1.f);
    Rgb d = rb ? Accent(paletteIndex, 0.8f) : b;
    cv::Round(x - r, y - r, r * 2.f, r * 2.f, r, cv::Solid(a), cv::Solid(b), cv::Solid(c), cv::Solid(d));
    cv::Rim(x - r, y - r, r * 2.f, r * 2.f, r, 0.9f);
}

inline bool SmallBtn(State& s, const std::string& key, wchar_t icon, float cx, float cy, Rgb c) {
    float r = 16.f;
    float hot = Hot(s, key, Over(s, cx - r, cy - r, r * 2.f, r * 2.f));
    cv::Disc(cx, cy, r, cv::A(c, 46.f + 70.f * hot));
    cv::Rim(cx - r, cy - r, r * 2.f, r * 2.f, r, 0.5f + 0.4f * hot);
    cv::IconAt(14, cx, cy, cv::Solid(kWhite), icon);
    return Click(s, key, cx - r, cy - r, r * 2.f, r * 2.f);
}

inline void OpenField(State& s, const std::wstring& field, const std::wstring& text) {
    s.field = field; s.text = text; s.done = false;
}

inline void Field(State& s, const char* id, const std::wstring& field, float x, float y, float w, float h, const wchar_t* hint) {
    std::string key = id;
    bool on = s.field == field, over = Over(s, x, y, w, h);
    if (!on && Click(s, key, x, y, w, h)) { OpenField(s, field, L""); on = true; }
    else if (on) s.stops.push_back({ key, x, y, w, h, false });
    float hot = Hot(s, key, over), cy = y + h / 2.f, line = cv::Caps(15).cap / cv::K;
    cv::Round(x, y, w, h, h / 2.f, cv::A(kNight, 110.f));
    cv::Rim(x, y, w, h, h / 2.f, 0.5f + 0.3f * hot);
    if (on) cv::Border(x, y, w, h, h / 2.f, cv::Solid(Acc(s, 0.3f)), 1.8f);
    cv::TextMid(15, x + 18.f, cy, cv::Solid(on ? kWhite : kMuted), on ? s.text : hint);
    if (on && Caret()) cv::Round(x + 20.f + cv::Width(15, s.text), cy - line / 2.f - 4.f, 1.8f, line + 8.f, 0.9f, cv::Solid(kWhite));
}

} // namespace ui
