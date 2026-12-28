// Software Liquid Glass painter (SSE2 + GDI+): soft rounded shapes, blurred refracted glass,
// directional rim lighting, optical text centering, and vector icons. Premultiplied BGRA surface.
#pragma once
#include <windows.h>
#include <objidl.h>
#include <algorithm>
namespace Gdiplus { using std::min; using std::max; }
#include <gdiplus.h>
#include <emmintrin.h>
#include <string>
#include <vector>
#include <map>
#include "theme.h"
#include "measure.h"

namespace cv {

struct Ink { __m128 c; }; // b, g, r in 0..255, alpha 0..1
inline Ink A(Rgb c, float a) { return { _mm_setr_ps(c.b, c.g, c.r, (std::max)(0.f, (std::min)(255.f, a)) / 255.f) }; }
inline Ink Solid(Rgb c) { return A(c, 255.f); }
inline __m128 Lerp(__m128 a, __m128 b, float t) { return _mm_add_ps(a, _mm_mul_ps(_mm_sub_ps(b, a), _mm_set1_ps(t))); }

static UINT* px;
static int W, H;
static float K = 1.f, OX, OY, Alpha = 1.f;
static HDC dc;
static HBITMAP bmp;
static HGDIOBJ old;
static Gdiplus::Bitmap* surf;
static Gdiplus::Graphics* gfx;

static inline void Dot(UINT* d, __m128 c, float cov) {
    const __m128 rgb = _mm_castsi128_ps(_mm_setr_epi32(-1, -1, -1, 0));
    const __m128 full = _mm_setr_ps(0, 0, 0, 255);
    float a = _mm_cvtss_f32(_mm_shuffle_ps(c, c, 0xFF)) * cov;
    if (a <= 0.001f) return;
    __m128i z = _mm_setzero_si128(), s = _mm_cvtsi32_si128((int)*d);
    __m128 b = _mm_cvtepi32_ps(_mm_unpacklo_epi16(_mm_unpacklo_epi8(s, z), z));
    __m128 r = _mm_add_ps(_mm_mul_ps(_mm_or_ps(_mm_and_ps(c, rgb), full), _mm_set1_ps(a)), _mm_mul_ps(b, _mm_set1_ps(1.f - a)));
    __m128i i = _mm_cvtps_epi32(r);
    i = _mm_packs_epi32(i, i);
    *d = (UINT)_mm_cvtsi128_si32(_mm_packus_epi16(i, i));
}

struct Box { float x, y, w, h, r; int x0, y0, x1, y1; };

static Box Place(float x, float y, float w, float h, float r, float grow) {
    Box b{ (x + OX) * K, (y + OY) * K, w * K, h * K, r * K };
    b.r = (std::max)(0.5f, (std::min)(b.r, (std::min)(b.w, b.h) / 2.f));
    b.x0 = (std::max)(0, (int)floorf(b.x - grow - 1.f));
    b.y0 = (std::max)(0, (int)floorf(b.y - grow - 1.f));
    b.x1 = (std::min)(W, (int)ceilf(b.x + b.w + grow + 1.f));
    b.y1 = (std::min)(H, (int)ceilf(b.y + b.h + grow + 1.f));
    return b;
}

template <class F> static void Edge(const Box& b, float inner, float outer, F f) {
    float hx = b.w / 2.f - b.r, hy = b.h / 2.f - b.r;
    float cx = b.x + b.w / 2.f, cy = b.y + b.h / 2.f, deep = (std::max)(b.r, inner) + 1.f;
    for (int y = b.y0; y < b.y1; y++) {
        float dy = y + 0.5f - cy, qy = fabsf(dy) - hy, sy = dy < 0 ? -1.f : 1.f;
        UINT* row = px + y * W;
        int skipA = b.x1, skipB = b.x1;
        if (qy - b.r < -inner) {
            skipA = (int)ceilf(b.x + deep);
            skipB = (int)floorf(b.x + b.w - deep);
        }
        for (int x = b.x0; x < b.x1; x++) {
            if (x >= skipA && x < skipB) x = skipB;
            if (x >= b.x1) break;
            float dx = x + 0.5f - cx, qx = fabsf(dx) - hx, sx = dx < 0 ? -1.f : 1.f;
            float d, nx, ny;
            if (qx > 0 && qy > 0) {
                float l = sqrtf(qx * qx + qy * qy);
                d = l - b.r; nx = sx * qx / l; ny = sy * qy / l;
            } else if (qx > qy) {
                d = qx - b.r; nx = sx; ny = 0;
            } else {
                d = qy - b.r; nx = 0; ny = sy;
            }
            if (d > -inner && d < outer) f(row + x, x, y, d, nx, ny);
        }
    }
}

// Rounded rectangle; corner colours clockwise from top-left.
static void Round(float x, float y, float w, float h, float r, Ink a, Ink b, Ink c, Ink d) {
    if (w <= 0 || h <= 0) return;
    Box o = Place(x, y, w, h, r, 0);
    float hx = o.w / 2.f - o.r, hy = o.h / 2.f - o.r, cx = o.x + o.w / 2.f, cy = o.y + o.h / 2.f;
    for (int j = o.y0; j < o.y1; j++) {
        float v = (std::max)(0.f, (std::min)(1.f, (j + 0.5f - o.y) / o.h));
        float qy = fabsf(j + 0.5f - cy) - hy;
        __m128 L = Lerp(a.c, d.c, v), R = Lerp(b.c, c.c, v);
        UINT* row = px + j * W;
        __m128 step = _mm_mul_ps(_mm_sub_ps(R, L), _mm_set1_ps(1.f / o.w));
        auto at = [&](int i) { return Lerp(L, R, (std::max)(0.f, (std::min)(1.f, (i + 0.5f - o.x) / o.w))); };
        auto soft_ = [&](int i) {
            float qx = fabsf(i + 0.5f - cx) - hx;
            float dist = qx > 0 && qy > 0 ? sqrtf(qx * qx + qy * qy) - o.r : (std::max)(qx, qy) - o.r;
            float cov = 0.5f - dist;
            if (cov > 0) Dot(row + i, at(i), (cov < 1.f ? cov : 1.f) * Alpha);
        };
        int a0 = (std::max)(o.x0, (std::min)(o.x1, (int)ceilf(o.x + o.r + 1.f)));
        int b0 = (std::max)(a0, (std::min)(o.x1, (int)floorf(o.x + o.w - o.r - 1.f)));
        float mid = (std::min)(1.f, 0.5f - (qy - o.r)) * Alpha;
        for (int i = o.x0; i < a0; i++) soft_(i);
        if (mid > 0.001f && b0 > a0) {
            const __m128 rgb = _mm_castsi128_ps(_mm_setr_epi32(-1, -1, -1, 0));
            const __m128 full = _mm_setr_ps(0, 0, 0, 255), one = _mm_set1_ps(1.f), m = _mm_set1_ps(mid);
            const __m128i z = _mm_setzero_si128();
            __m128 col = at(a0);
            for (int i = a0; i < b0; i++, col = _mm_add_ps(col, step)) {
                __m128 al = _mm_mul_ps(_mm_shuffle_ps(col, col, 0xFF), m);
                __m128 bg = _mm_cvtepi32_ps(_mm_unpacklo_epi16(_mm_unpacklo_epi8(_mm_cvtsi32_si128((int)row[i]), z), z));
                __m128i v4 = _mm_cvtps_epi32(_mm_add_ps(_mm_mul_ps(_mm_or_ps(_mm_and_ps(col, rgb), full), al), _mm_mul_ps(bg, _mm_sub_ps(one, al))));
                v4 = _mm_packs_epi32(v4, v4);
                row[i] = (UINT)_mm_cvtsi128_si32(_mm_packus_epi16(v4, v4));
            }
        }
        for (int i = b0; i < o.x1; i++) soft_(i);
    }
}

static void Round(float x, float y, float w, float h, float r, Ink c) { Round(x, y, w, h, r, c, c, c, c); }
static void RoundH(float x, float y, float w, float h, float r, Ink l, Ink e) { Round(x, y, w, h, r, l, e, e, l); }
static void RoundV(float x, float y, float w, float h, float r, Ink t, Ink b) { Round(x, y, w, h, r, t, t, b, b); }

static void Sheen(float x, float y, float w, float h, float r, float on) {
    Box o = Place(x, y, w, h, r, 0);
    o.y1 = (std::min)(o.y1, (int)(o.y + o.h * 0.5f));
    Edge(o, 1e6f, 0.f, [&](UINT* p, int, int j, float d, float, float) {
        float v = (j + 0.5f - o.y) / (o.h * 0.5f);
        Dot(p, Solid(kWhite).c, (90.f - 82.f * v) / 255.f * on * (std::min)(1.f, -d) * Alpha);
    });
}

static void Disc(float x, float y, float r, Ink c) { Round(x - r, y - r, r * 2.f, r * 2.f, r, c); }

static void Border(float x, float y, float w, float h, float r, Ink c, float width) {
    float half = (std::max)(0.5f, width * K / 2.f);
    Edge(Place(x, y, w, h, r, half + 1.f), half + 1.f, half + 1.f, [&](UINT* p, int, int, float d, float, float) {
        Dot(p, c.c, (std::min)(1.f, half + 0.5f - fabsf(d)) * Alpha);
    });
}

static void Shadow(float x, float y, float w, float h, float r, float spread, float drop, Ink c) {
    spread *= K; drop *= K;
    Edge(Place(x, y, w, h, r, spread + drop), 0.5f, spread + drop, [&](UINT* p, int, int, float d, float, float ny) {
        float q = 1.f - (std::max)(0.f, d) / (spread + drop * ny);
        if (q > 0) Dot(p, c.c, q * q * (std::min)(1.f, d + 0.5f) * Alpha);
    });
}

static void Halo(float x, float y, float w, float h, float r, float spread, Ink c) { Shadow(x, y, w, h, r, spread, 0, c); }
static void Glow(float x, float y, float r, Ink c) { Halo(x - 0.5f, y - 0.5f, 1.f, 1.f, 0.5f, r, c); }

// Directional Fresnel highlight along the rounded rim.
static void Rim(float x, float y, float w, float h, float r, float power) {
    float s = (std::max)(1.f, K), line = (std::max)(1.f, 1.3f * s);
    Box b = Place(x, y, w, h, r, 1.f);
    float glow = (std::max)(line + 1.5f, (std::min)(9.f * s, (std::min)(b.w, b.h) / 3.f));
    Ink white = Solid(kWhite);
    Edge(b, glow, 0.5f, [&](UINT* p, int, int, float d, float nx, float ny) {
        float dot = -(nx * 0.55f + ny * 0.835f);
        float lit = power * (0.13f + (dot > 0 ? 0.87f : 0.5f) * powf(fabsf(dot), 2.4f));
        float in = -d;
        float q = in < 0.5f ? in + 0.5f : in < line ? 1.f : in < line + 1.f ? 1.f - 0.78f * (in - line) : 0.22f * (glow - in) / (glow - line - 1.f);
        Dot(p, white.c, 235.f / 255.f * (std::min)(1.f, lit * q) * Alpha);
    });
}

// ---- Blurred backdrop glass ----
struct Picture { int w = 0, h = 0; std::vector<__m128> p; };
static Picture sharp, soft;
static RECT shot;

static __m128 Sample(const Picture& s, float u, float v) {
    float x = (std::max)(0.f, (std::min)(s.w - 1.001f, u * s.w - 0.5f));
    float y = (std::max)(0.f, (std::min)(s.h - 1.001f, v * s.h - 0.5f));
    int i = (int)x, j = (int)y;
    const __m128* p = &s.p[j * s.w + i];
    return Lerp(Lerp(p[0], p[1], x - i), Lerp(p[s.w], p[s.w + 1], x - i), y - j);
}

static void Blur(Picture& s, int r) {
    std::vector<__m128> t(s.p.size());
    __m128 k = _mm_set1_ps(1.f / (2 * r + 1));
    for (int pass = 0; pass < 2; pass++) {
        int n = pass ? s.h : s.w, m = pass ? s.w : s.h;
        int st = pass ? s.w : 1, ln = pass ? 1 : s.w;
        for (int l = 0; l < m; l++) {
            const __m128* a = &s.p[l * ln];
            __m128 sum = _mm_setzero_ps();
            for (int i = -r; i <= r; i++) sum = _mm_add_ps(sum, a[(std::max)(0, (std::min)(n - 1, i)) * st]);
            for (int i = 0; i < n; i++) {
                t[l * ln + i * st] = _mm_mul_ps(sum, k);
                sum = _mm_add_ps(_mm_sub_ps(sum, a[(std::max)(0, i - r) * st]), a[(std::min)(n - 1, i + r + 1) * st]);
            }
        }
        s.p.swap(t);
    }
}

static void SetPicture(const UINT* from, int w, int h) {
    sharp.w = w; sharp.h = h; sharp.p.resize((size_t)w * h);
    __m128i z = _mm_setzero_si128();
    for (int i = 0; i < w * h; i++)
        sharp.p[i] = _mm_cvtepi32_ps(_mm_unpacklo_epi16(_mm_unpacklo_epi8(_mm_cvtsi32_si128((int)(from[i] | 0xFF000000)), z), z));
    soft.w = w / 2; soft.h = h / 2; soft.p.resize((size_t)soft.w * soft.h);
    __m128 q = _mm_set1_ps(0.25f);
    for (int j = 0; j < soft.h; j++) {
        for (int i = 0; i < soft.w; i++) {
            const __m128* p = &sharp.p[(j * 2) * w + i * 2];
            soft.p[j * soft.w + i] = _mm_mul_ps(q, _mm_add_ps(_mm_add_ps(p[0], p[1]), _mm_add_ps(p[w], p[w + 1])));
        }
    }
    for (int i = 0; i < 3; i++) Blur(soft, 3);
}

static bool Capture(RECT r) {
    shot = r;
    int w = (r.right - r.left) / 4, h = (r.bottom - r.top) / 4;
    soft.p.clear();
    if (w < 16 || h < 16) return false;
    HDC s = GetDC(nullptr), m = CreateCompatibleDC(s);
    BITMAPINFO bi{};
    bi.bmiHeader = { sizeof(BITMAPINFOHEADER), w, -h, 1, 32, BI_RGB };
    void* bits = nullptr;
    HBITMAP b = CreateDIBSection(m, &bi, DIB_RGB_COLORS, &bits, nullptr, 0);
    bool ok = false;
    if (b) {
        HGDIOBJ o = SelectObject(m, b);
        SetStretchBltMode(m, HALFTONE);
        SetBrushOrgEx(m, 0, 0, nullptr);
        ok = StretchBlt(m, 0, 0, w, h, s, r.left, r.top, r.right - r.left, r.bottom - r.top, SRCCOPY) != 0;
        GdiFlush();
        if (ok) SetPicture((UINT*)bits, w, h);
        SelectObject(m, o);
        DeleteObject(b);
    }
    DeleteDC(m);
    ReleaseDC(nullptr, s);
    return ok;
}

static void Glass(float x, float y, float w, float h, float r, float bend, int wx, int wy) {
    if (soft.p.empty()) { Round(x, y, w, h, r, A({ 20, 20, 24 }, 235)); return; }
    Box b = Place(x, y, w, h, r, 0);
    bend *= K;
    float iw = 1.f / (shot.right - shot.left), ih = 1.f / (shot.bottom - shot.top);
    const __m128 one = _mm_setr_ps(1, 1, 1, 0), full = _mm_setr_ps(0, 0, 0, 1);
    Edge(b, 1e6f, 0.5f, [&](UINT* p, int i, int j, float d, float nx, float ny) {
        float u = i + 0.5f + wx - shot.left, v = j + 0.5f + wy - shot.top;
        float a = (std::min)(1.f, (std::max)(0.f, -d / bend));
        float e = (1.f - a) * (1.f - a), pull = bend * 2.4f * e;
        u -= nx * pull; v -= ny * pull;
        __m128 c = Sample(soft, u * iw, v * ih);
        if (e > 0.01f) c = Lerp(c, Sample(sharp, u * iw, v * ih), 0.78f * e);
        Dot(p, _mm_add_ps(_mm_mul_ps(c, one), full), (std::min)(1.f, 0.5f - d) * Alpha);
    });
}

template <class F> static void Snow(float x0, float x1, Rgb top, float ta, Rgb low, float la, F f) {
    int a = (std::max)(0, (int)((x0 + OX) * K)), b = (std::min)(W, (int)((x1 + OX) * K));
    for (int i = a; i < b; i++) {
        float t, e;
        f((i + 0.5f) / K - OX, t, e);
        t = (t + OY) * K; e = (e + OY) * K;
        if (e <= t) continue;
        for (int j = (std::max)(0, (int)t); j < (std::min)(H, (int)ceilf(e)); j++) {
            float cov = (std::min)(j + 1.f, e) - (std::max)((float)j, t);
            float q = (std::max)(0.f, (std::min)(1.f, (j + 0.5f - t) / (e - t)));
            if (cov > 0) Dot(px + j * W + i, Lerp(A(top, ta).c, A(low, la).c, q), cov * Alpha);
        }
    }
}

// ---- Typography & Vector Icons ----
static const int Bold = 1000, Icon = 2000;
static Gdiplus::PrivateFontCollection* icons;
static std::map<int, Gdiplus::Font*> fonts;
static std::map<std::pair<int, std::wstring>, float> widths;
static Gdiplus::StringFormat* fmt;

static Gdiplus::Font* GetFont(int size) {
    auto i = fonts.find(size);
    if (i != fonts.end()) return i->second;
    using namespace Gdiplus;
    float p = (size % 1000) * K;
    Font* f = nullptr;
    if (size > Icon) {
        FontFamily fam; int n = 0;
        if (icons) icons->GetFamilies(1, &fam, &n);
        if (n) f = new Font(&fam, p, FontStyleRegular, UnitPixel);
    } else {
        FontFamily fam(size > Bold ? L"Bahnschrift SemiBold" : L"Bahnschrift");
        if (fam.IsAvailable()) f = new Font(&fam, p, FontStyleRegular, UnitPixel);
    }
    if (!f) {
        FontFamily fam(L"Segoe UI");
        f = new Font(&fam, p, size > Bold && size < Icon ? FontStyleBold : FontStyleRegular, UnitPixel);
    }
    return fonts[size] = f;
}

static float Width(int size, const std::wstring& t) {
    auto k = std::make_pair(size, t);
    auto i = widths.find(k);
    if (i != widths.end()) return i->second;
    if (widths.size() > 600) widths.clear();
    Gdiplus::RectF r;
    gfx->MeasureString(t.c_str(), -1, GetFont(size), Gdiplus::PointF(0, 0), fmt, &r);
    return widths[k] = r.Width / K;
}

static std::map<int, CapLine> caps;
struct Shape { Gdiplus::GraphicsPath* path; float x, y; };
static std::map<int, Shape> shapes;

static const CapLine& Caps(int size) {
    auto i = caps.find(size);
    return i != caps.end() ? i->second : caps[size] = MeasureCaps(*GetFont(size), (size % 1000) * K, 1.f);
}

static Gdiplus::Color Plain(Ink c) {
    alignas(16) float v[4];
    _mm_store_ps(v, c.c);
    return Gdiplus::Color((BYTE)(v[3] * Alpha * 255.f + 0.5f), (BYTE)v[2], (BYTE)v[1], (BYTE)v[0]);
}

static void TextMid(int size, float x, float cy, Ink c, const std::wstring& t) {
    Gdiplus::Color k = Plain(c);
    if (k.GetA() < 3 || t.empty()) return;
    Gdiplus::SolidBrush b(k);
    gfx->DrawString(t.c_str(), -1, GetFont(size),
        Gdiplus::PointF(floorf((x + OX) * K + 0.5f), floorf((cy + OY) * K - Caps(size).mid + 0.5f)), fmt, &b);
}

static void TextCenter(int size, float cx, float cy, Ink c, const std::wstring& t) {
    TextMid(size, cx - Width(size, t) / 2.f, cy, c, t);
}

static void TextRight(int size, float x, float cy, Ink c, const std::wstring& t) {
    TextMid(size, x - Width(size, t), cy, c, t);
}

static void Pair(int one, int two, float x, float cy, float step, Ink a, const std::wstring& t, Ink b, const std::wstring& u) {
    float first = cy - (step + (Caps(two).cap - Caps(one).cap) / 2.f / K) / 2.f;
    TextMid(one, x, first, a, t);
    TextMid(two, x, first + step, b, u);
}

static void IconAt(int size, float cx, float cy, Ink c, wchar_t i) {
    using namespace Gdiplus;
    Shape& s = shapes[(size << 16) | i];
    if (!s.path) {
        FontFamily fam, spare(L"Segoe UI");
        int n = 0;
        if (icons) icons->GetFamilies(1, &fam, &n);
        s.path = new GraphicsPath;
        s.path->AddString(&i, 1, n ? &fam : &spare, FontStyleRegular, size * K, PointF(0, 0), StringFormat::GenericTypographic());
        GraphicsPath* flat = s.path->Clone();
        flat->Flatten(nullptr, 0.1f);
        RectF r; flat->GetBounds(&r);
        delete flat;
        s.x = r.X + r.Width / 2.f;
        s.y = r.Y + r.Height / 2.f;
    }
    Color k = Plain(c);
    if (k.GetA() < 3) return;
    SolidBrush b(k);
    gfx->SetPixelOffsetMode(PixelOffsetModeHalf);
    gfx->TranslateTransform((cx + OX) * K - s.x, (cy + OY) * K - s.y);
    gfx->FillPath(&b, s.path);
    gfx->ResetTransform();
    gfx->SetPixelOffsetMode(PixelOffsetModeDefault);
}

static std::wstring Fit(int size, std::wstring t, float room) {
    if (Width(size, t) <= room) return t;
    while (t.size() > 1 && Width(size, t + L"…") > room) t.pop_back();
    return t + L"…";
}

static void Wrap(int size, float x, float cy, float w, float step, Ink c, const std::wstring& t) {
    std::wstring line;
    for (size_t a = 0; a < t.size();) {
        size_t b = t.find(L' ', a);
        if (b == std::wstring::npos) b = t.size();
        std::wstring word = t.substr(a, b - a);
        std::wstring n = line.empty() ? word : line + L" " + word;
        if (!line.empty() && Width(size, n) > w) { TextMid(size, x, cy, c, line); cy += step; line = word; }
        else line = n;
        a = b + 1;
    }
    TextMid(size, x, cy, c, line);
}

// ---- Surface lifetime ----
static void DropFonts() {
    for (auto& f : fonts) delete f.second;
    fonts.clear(); widths.clear(); caps.clear();
    for (auto& s : shapes) delete s.second.path;
    shapes.clear();
}

static void Close() {
    DropFonts();
    delete gfx; gfx = nullptr;
    delete surf; surf = nullptr;
    if (dc) { SelectObject(dc, old); DeleteObject(bmp); DeleteDC(dc); }
    dc = nullptr; bmp = nullptr; px = nullptr; W = H = 0;
}

static bool Open(float k, float w, float h) {
    int nw = (int)ceilf(w * k), nh = (int)ceilf(h * k);
    if (px && k == K && nw == W && nh == H) return true;
    Close();
    K = k;
    BITMAPINFO bi{};
    bi.bmiHeader = { sizeof(BITMAPINFOHEADER), nw, -nh, 1, 32, BI_RGB };
    dc = CreateCompatibleDC(nullptr);
    bmp = CreateDIBSection(dc, &bi, DIB_RGB_COLORS, (void**)&px, nullptr, 0);
    if (!bmp) { DeleteDC(dc); dc = nullptr; px = nullptr; return false; }
    old = SelectObject(dc, bmp);
    W = nw; H = nh;
    surf = new Gdiplus::Bitmap(W, H, W * 4, PixelFormat32bppPARGB, (BYTE*)px);
    gfx = new Gdiplus::Graphics(surf);
    gfx->SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAliasGridFit);
    gfx->SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
    gfx->SetInterpolationMode(Gdiplus::InterpolationModeBilinear);
    if (!fmt) {
        fmt = new Gdiplus::StringFormat(Gdiplus::StringFormat::GenericTypographic());
        fmt->SetFormatFlags(fmt->GetFormatFlags() | Gdiplus::StringFormatFlagsMeasureTrailingSpaces | Gdiplus::StringFormatFlagsNoClip | Gdiplus::StringFormatFlagsNoWrap);
    }
    return true;
}

static void Shutdown() {
    Close();
    delete fmt; fmt = nullptr;
    delete icons; icons = nullptr;
    sharp.p.clear(); soft.p.clear();
}

} // namespace cv
