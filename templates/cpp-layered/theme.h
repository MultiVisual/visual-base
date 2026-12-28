// Shared MultiVisuals theme system: 15 two-colour gradients over dark night glass.
#pragma once
#include <algorithm>
#include <cmath>

struct Rgb { float r, g, b; };
inline Rgb Mix(Rgb a, Rgb b, float t) { return { a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t }; }

struct Palette { const wchar_t* name; Rgb from, to; bool rainbow; };

static const Palette kPalettes[] = {
    { L"Закат",   { 255, 176, 58  }, { 255, 56,  124 }, false },
    { L"Агава",   { 206, 255, 84  }, { 18,  196, 146 }, false },
    { L"Лёд",     { 236, 246, 255 }, { 104, 160, 255 }, false },
    { L"Радуга",  { 0,   0,   0   }, { 0,   0,   0   }, true  },
    { L"Сакура",  { 255, 214, 232 }, { 255, 104, 172 }, false },
    { L"Океан",   { 96,  240, 255 }, { 24,  104, 255 }, false },
    { L"Огонь",   { 255, 226, 70  }, { 255, 48,  20  }, false },
    { L"Изумруд", { 150, 255, 176 }, { 0,   176, 92  }, false },
    { L"Аметист", { 226, 170, 255 }, { 122, 66,  255 }, false },
    { L"Золото",  { 255, 238, 160 }, { 226, 152, 30  }, false },
    { L"Неон",    { 40,  246, 255 }, { 255, 40,  214 }, false },
    { L"Мята",    { 224, 255, 240 }, { 96,  226, 196 }, false },
    { L"Кровь",   { 255, 104, 92  }, { 176, 10,  34  }, false },
    { L"Серебро", { 255, 255, 255 }, { 150, 160, 178 }, false },
    { L"Космос",  { 126, 132, 255 }, { 232, 78,  200 }, false },
};

static const int kPaletteCount = (int)(sizeof kPalettes / sizeof *kPalettes);
static const Rgb kNight{ 13, 14, 18 };
static const Rgb kWhite{ 255, 255, 255 };
static const Rgb kText{ 255, 250, 244 };
static const Rgb kMuted{ 216, 217, 222 };
static const Rgb kBlack{ 0, 0, 0 };
static const Rgb kSun{ 255, 176, 58 };
static const Rgb kDusk{ 255, 56, 124 };

inline Rgb Hue(float h) {
    auto ch = [&](float o) {
        float k = fmodf(o + h * 6.f, 6.f);
        if (k < 0.f) k += 6.f;
        return 255.f * (1.f - 0.65f * (std::max)(0.f, (std::min)(1.f, (std::min)(k, 4.f - k))));
    };
    return { ch(5.f), ch(3.f), ch(1.f) };
}

// t: 0 = first colour, 1 = second colour. move: 0 = still, 1 = flows, 2 = breathes.
inline Rgb Accent(int palette, float t, float phase = 0.f, int move = 0) {
    int idx = (std::max)(0, (std::min)(kPaletteCount - 1, palette));
    const Palette& p = kPalettes[idx];
    if (p.rainbow) return Hue(fmodf(t + (move ? phase * 0.15f : 0.f), 1.f));
    if (move == 1) t = 0.5f - 0.5f * cosf((t + phase * 0.3f) * 3.14159265f);
    Rgb c = Mix(p.from, p.to, t);
    if (move == 2) {
        float k = 0.8f + 0.2f * sinf(phase * 2.4f);
        c = { c.r * k, c.g * k, c.b * k };
    }
    return c;
}

// Adaptive text colour drawn on top of bright accent fills.
inline Rgb ContrastInk(Rgb c) {
    return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f < 88.f ? kWhite : Rgb{ 28, 20, 22 };
}

inline unsigned Hex(Rgb c) {
    return ((unsigned)c.r << 16) | ((unsigned)c.g << 8) | (unsigned)c.b;
}
