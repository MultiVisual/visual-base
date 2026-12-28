// Single-draw-call DX11 informational HUD renderer matching the Liquid Glass menu style.
// Draws purely visual HUD elements: watermark/FPS pill, compass/clock bar, crosshair, toast banner.
#include "common.h"
#include "theme.h"
#include <d3d11_1.h>
#include <dxgi1_2.h>
#include <cmath>
#include <algorithm>
#include "out/overlay_vs.h"
#include "out/overlay_ps.h"

template <class T> static void Release(T*& p) { if (p) { p->Release(); p = nullptr; } }

struct Vtx { float x, y, u, v; UINT c; };
static std::vector<Vtx> g_v;
static float g_sw = 1280.f, g_sh = 720.f;
static const int A = 1024;
struct Glyph { short x, y, w, h; float adv; };
struct FontData { Glyph g[0x500]; float line, mid, cap; };
static FontData g_font[2];
struct Sprite { float x, y, s; };
static const Sprite sWhite{ 4, 4, 4 }, sDisc{ 16, 0, 64 }, sArrow{ 84, 0, 64 }, sRing{ 150, 0, 64 };
static StyleSettings g_look;

static UINT Col(UINT rgb, float a) {
    return (rgb >> 16 & 255) | (rgb & 0xFF00) | ((rgb & 255) << 16) |
           ((UINT)(255.f * (std::max)(0.f, (std::min)(1.f, a))) << 24);
}
static UINT Paint(Rgb c, float a) { return Col(Hex(c), a); }

static void Vert(float x, float y, float u, float v, UINT c) {
    g_v.push_back({ x / g_sw * 2.f - 1.f, 1.f - y / g_sh * 2.f, u / A, v / A, c });
}
static void Quad(float x, float y, float w, float h, float u, float v, float uw, float vh, UINT c) {
    Vert(x, y, u, v, c);         Vert(x + w, y, u + uw, v, c);         Vert(x, y + h, u, v + vh, c);
    Vert(x + w, y, u + uw, v, c); Vert(x + w, y + h, u + uw, v + vh, c); Vert(x, y + h, u, v + vh, c);
}
static void Rect_(float x, float y, float w, float h, UINT c) { Quad(x, y, w, h, sWhite.x + 1, sWhite.y + 1, 1, 1, c); }
static void Disc(float cx, float cy, float r, UINT c) { Quad(cx - r, cy - r, 2 * r, 2 * r, sDisc.x, sDisc.y, sDisc.s, sDisc.s, c); }

static void Nine(const Sprite& s, float x, float y, float w, float h, float r, const UINT c[4], bool middle) {
    float X[4] = { x, x + r, x + w - r, x + w }, Y[4] = { y, y + r, y + h - r, y + h }, U[4] = { 0, .5f, .5f, 1 };
    auto col = [&](int i, int j) {
        UINT o = 0;
        float u = w > 0 ? (X[i] - x) / w : 0.f, v = h > 0 ? (Y[j] - y) / h : 0.f;
        for (int b = 0; b < 32; b += 8) {
            auto q = [&](int n) { return float(c[n] >> b & 255); };
            o |= (UINT)((q(0) * (1 - u) + q(1) * u) * (1 - v) + (q(3) * (1 - u) + q(2) * u) * v) << b;
        }
        return o;
    };
    for (int j = 0; j < 3; j++) {
        for (int i = 0; i < 3; i++) {
            if ((middle || i != 1 || j != 1) && X[i + 1] > X[i] && Y[j + 1] > Y[j]) {
                auto P = [&](int a, int b) { Vert(X[a], Y[b], s.x + U[a] * s.s, s.y + U[b] * s.s, col(a, b)); };
                P(i, j); P(i + 1, j); P(i, j + 1);
                P(i + 1, j); P(i + 1, j + 1); P(i, j + 1);
            }
        }
    }
}

static void Panel(float x, float y, float w, float h, float r, float dense) {
    dense *= 0.6f + g_look.dark / 125.f;
    r = (std::min)(r, (std::min)(w, h) / 2.f);
    auto mix = [](float t, float sh) { return Mix(kNight, Accent(g_look.palette, t), sh); };
    UINT soft[4] = { Col(0, 0.07f), Col(0, 0.07f), Col(0, 0.07f), Col(0, 0.07f) };
    UINT fill[4] = { Paint(mix(0, 0.30f), dense), Paint(mix(1, 0.10f), dense), Paint(mix(1, 0.34f), dense), Paint(kNight, dense) };
    UINT rim[4]  = { Paint(kWhite, 0.75f), Paint(kWhite, 0.22f), Paint(kWhite, 0.42f), Paint(kWhite, 0.16f) };
    for (int i = 3; i > 0; i--)
        Nine(sDisc, x - i * 1.5f, y - i * 1.5f + 2.f, w + i * 3.f, h + i * 3.f, r + i * 1.5f, soft, true);
    Nine(sDisc, x, y, w, h, r, fill, true);
    Nine(sRing, x, y, w, h, r, rim, false);
}

static void Arrow(float cx, float cy, float r, float ang, UINT c) {
    float s = sinf(ang), k = cosf(ang);
    auto P = [&](float x, float y, float u, float v) {
        Vert(cx + (x * k - y * s) * r, cy + (x * s + y * k) * r, sArrow.x + u * sArrow.s, sArrow.y + v * sArrow.s, c);
    };
    P(-1, -1, 0, 0); P(1, -1, 1, 0); P(-1, 1, 0, 1);
    P(1, -1, 1, 0);  P(1, 1, 1, 1);  P(-1, 1, 0, 1);
}

static float TextW(const std::wstring& t, int f) {
    float w = 0.f;
    for (wchar_t c : t) if (c < 0x500) w += g_font[f].g[c].adv;
    return w;
}
static void Run(const std::wstring& t, float x, float y, int f, UINT c) {
    for (wchar_t ch : t) {
        if (ch >= 0x500) continue;
        const Glyph& g = g_font[f].g[ch];
        if (g.w) Quad(x - 2.f, y, (float)g.w, (float)g.h, (float)g.x, (float)g.y, (float)g.w, (float)g.h, c);
        x += g.adv;
    }
}
static void Text(const std::wstring& t, float x, float cy, int f, UINT rgb, float a, int align = 0) {
    float y = cy - g_font[f].mid;
    if (align == 1) x -= TextW(t, f) / 2.f;
    else if (align == 2) x -= TextW(t, f);
    x = floorf(x + 0.5f); y = floorf(y + 0.5f);
    UINT sh = Col(0x0B0C10, a * 0.72f);
    Run(t, x - 1, y, f, sh); Run(t, x + 1, y, f, sh); Run(t, x, y - 1, f, sh); Run(t, x, y + 1, f, sh);
    Run(t, x, y, f, Col(rgb, a));
}

static void BuildHud(const HudFrame& f, float u) {
    const float cx = g_sw / 2.f, cy = g_sh / 2.f, PI = 3.14159265f;
    Rgb acc0 = Accent(g_look.palette, 0.f), acc1 = Accent(g_look.palette, 1.f);

    // Top-left watermark pill
    if (f.watermark) {
        std::wstring title = f.title.empty() ? L"New Visual" : f.title;
        std::wstring right;
        if (f.showFps && f.fps > 0.f) {
            wchar_t b[32]; swprintf_s(b, L"%.0f FPS", f.fps);
            right = b;
        }
        float pad = 16.f * u, gap = right.empty() ? 0.f : 22.f * u;
        float tw = TextW(title, 0), rw = right.empty() ? 0.f : TextW(right, 0);
        float pw = pad * 2.f + tw + gap + rw + 6.f * u, ph = 38.f * u, px = 18.f * u, py = 18.f * u;
        Panel(px, py, pw, ph, ph / 2.f, 0.76f);
        Rect_(px + 12.f * u, py + 11.f * u, 3.f * u, ph - 22.f * u, Paint(acc0, 0.95f));
        Text(title, px + 21.f * u, py + ph / 2.f, 0, 0xFFFAF4, 1.f, 0);
        if (!right.empty()) {
            Rect_(px + 21.f * u + tw + 11.f * u, py + 12.f * u, 1.f * u, ph - 24.f * u, Col(0xFFFFFF, 0.25f));
            Text(right, px + pw - pad, py + ph / 2.f, 0, Hex(Mix(acc0, kWhite, 0.3f)), 1.f, 2);
        }
    }

    // Top-center compass & clock pill
    if (f.compass || f.showClock) {
        float bw = (f.compass ? 360.f : 180.f) * u, bh = (f.compass ? 56.f : 36.f) * u;
        float x = cx - bw / 2.f, y = 18.f * u;
        Panel(x, y, bw, bh, 18.f * u, 0.72f);
        if (f.compass) {
            static const struct { float a; const wchar_t* s; } dirs[] = {
                { 0.f, L"С" }, { PI * 0.25f, L"СВ" }, { PI * 0.5f, L"В" }, { PI * 0.75f, L"ЮВ" },
                { PI, L"Ю" }, { -PI * 0.75f, L"ЮЗ" }, { -PI * 0.5f, L"З" }, { -PI * 0.25f, L"СЗ" }
            };
            float half = bw / 2.f - 20.f * u, span = PI * 0.5f;
            for (int i = 0; i < 36; i++) {
                float d = (float)i * PI / 18.f - f.heading;
                while (d > PI) d -= 2 * PI; while (d < -PI) d += 2 * PI;
                if (fabsf(d) > span) continue;
                float tx = cx + d / span * half;
                bool major = (i % 3 == 0);
                Rect_(tx, y + (major ? 22.f : 26.f) * u, 1.5f * u, (major ? 9.f : 5.f) * u, Col(0xFFFFFF, major ? 0.55f : 0.25f));
            }
            for (auto& dir : dirs) {
                float d = dir.a - f.heading;
                while (d > PI) d -= 2 * PI; while (d < -PI) d += 2 * PI;
                if (fabsf(d) > span) continue;
                float fade = 1.f - (std::max)(0.f, (fabsf(d) - span * 0.75f) / (span * 0.25f));
                Text(dir.s, cx + d / span * half, y + 14.f * u, 0, dir.a == 0.f ? Hex(acc0) : 0xFFFAF4, fade, 1);
            }
            Arrow(cx, y + 34.f * u, 4.5f * u, 0.f, Paint(acc1, 0.95f));
        }
        if (f.showClock) {
            wchar_t b[64];
            swprintf_s(b, L"%02d:%02d", f.hour, f.minute);
            float ty = f.compass ? y + bh - 12.f * u : y + bh / 2.f;
            Text(b, cx, ty, 0, 0xD8D9DE, 0.95f, 1);
        }
    }

    // Minimalist crosshair
    if (f.crosshair) {
        float sz = (float)f.crosshairSize * u, gap = 3.f * u, t = (std::max)(1.5f, 2.f * u);
        UINT fg = Paint(acc0, 0.95f), bg = Col(0x0B0C10, 0.65f);
        auto bar = [&](float bx, float by, float bw, float bh) {
            Rect_(bx - 1, by - 1, bw + 2, bh + 2, bg);
            Rect_(bx, by, bw, bh, fg);
        };
        bar(cx - sz, cy - t / 2.f, sz - gap, t);
        bar(cx + gap, cy - t / 2.f, sz - gap, t);
        bar(cx - t / 2.f, cy - sz, t, sz - gap);
        bar(cx - t / 2.f, cy + gap, t, sz - gap);
        Disc(cx, cy, 2.f * u, bg);
        Disc(cx, cy, 1.3f * u, fg);
    }

    // Centered toast banner
    if (!f.banner.empty()) {
        float mw = 0.f;
        for (size_t i = 0; i < f.banner.size(); i++)
            mw = (std::max)(mw, TextW(f.banner[i], i == 0 ? 1 : 0));
        float pad = 22.f * u, step = 24.f * u;
        float bw = mw + pad * 2.f, bh = 18.f * u + f.banner.size() * step;
        float bx = cx - bw / 2.f, by = g_sh - bh - 44.f * u;
        Panel(bx, by, bw, bh, 20.f * u, 0.80f);
        for (size_t i = 0; i < f.banner.size(); i++)
            Text(f.banner[i], cx, by + 20.f * u + i * step, i == 0 ? 1 : 0, i == 0 ? 0xFFFAF4 : 0xD8D9DE, 1.f, 1);
    }
}

// ---- D3D11 pipeline & atlas ----
struct Dev {
    ID3D11Device* dev = nullptr;
    ID3D11DeviceContext* ctx = nullptr;
    ID3D11DeviceContext1* ctx1 = nullptr;
    ID3DDeviceContextState* state = nullptr;
    ID3D11VertexShader* vs = nullptr;
    ID3D11PixelShader* ps = nullptr;
    ID3D11InputLayout* layout = nullptr;
    ID3D11Buffer* vb = nullptr;
    ID3D11Texture2D* atlas = nullptr;
    ID3D11ShaderResourceView* srv = nullptr;
    ID3D11SamplerState* smp = nullptr;
    ID3D11BlendState* blend = nullptr;
    ID3D11RasterizerState* rast = nullptr;
    ID3D11DepthStencilState* ds = nullptr;
    UINT height = 0, vbCap = 0;
};
static Dev D;

static void DropDev() {
    Release(D.ds); Release(D.rast); Release(D.blend); Release(D.smp);
    Release(D.srv); Release(D.atlas); Release(D.vb); Release(D.layout);
    Release(D.ps); Release(D.vs); Release(D.state); Release(D.ctx1); Release(D.ctx);
    D = Dev();
}

static bool MakeAtlas(UINT h) {
    Release(D.srv); Release(D.atlas);
    std::vector<BYTE> px((size_t)A * A, 0);
    auto put = [&](int x, int y, float v) {
        if (x >= 0 && y >= 0 && x < A && y < A)
            px[(size_t)y * A + x] = (BYTE)(std::max)(0.f, (std::min)(255.f, v * 255.f));
    };
    for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) put(x, y, 1.f);
    for (int y = 0; y < 64; y++) {
        for (int x = 0; x < 64; x++) {
            float dx = (x + 0.5f) / 32.f - 1.f, dy = (y + 0.5f) / 32.f - 1.f;
            float r = sqrtf(dx * dx + dy * dy);
            put((int)sDisc.x + x, (int)sDisc.y + y, 1.f - (std::max)(0.f, (std::min)(1.f, (r - 0.94f) / 0.06f)));
            put((int)sRing.x + x, (int)sRing.y + y, (std::max)(0.f, (std::min)(1.f, 1.f - fabsf(r - 0.95f) / 0.05f)));
            float ax = fabsf(dx), ay = dy * 0.5f + 0.5f;
            float inside = ay >= 0.1f && ay <= 0.85f && ax <= ay * 0.72f ? 1.f : 0.f;
            put((int)sArrow.x + x, (int)sArrow.y + y, inside);
        }
    }

    float u = (std::max)(0.72f, (float)h / 1080.f);
    int sizes[2] = { (int)(18.f * u + 0.5f), (int)(26.f * u + 0.5f) };
    int cx = 4, cy = 72, rowH = 0;
    HDC dc = CreateCompatibleDC(nullptr);
    BITMAPINFO bi{};
    bi.bmiHeader = { sizeof(BITMAPINFOHEADER), A, -A, 1, 32, BI_RGB };
    void* bits = nullptr;
    HBITMAP bm = CreateDIBSection(dc, &bi, DIB_RGB_COLORS, &bits, nullptr, 0);
    HGDIOBJ oldBm = SelectObject(dc, bm);
    SetBkColor(dc, RGB(0, 0, 0));
    SetTextColor(dc, RGB(255, 255, 255));
    SetBkMode(dc, TRANSPARENT);
    for (int f = 0; f < 2; f++) {
        memset(&g_font[f], 0, sizeof(FontData));
        HFONT hf = CreateFontW(-sizes[f], 0, 0, 0, f ? FW_SEMIBOLD : FW_NORMAL, FALSE, FALSE, FALSE,
            DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, ANTIALIASED_QUALITY, DEFAULT_PITCH, L"Bahnschrift");
        HGDIOBJ oldF = SelectObject(dc, hf);
        TEXTMETRICW tm{}; GetTextMetricsW(dc, &tm);
        g_font[f].line = (float)tm.tmHeight;
        for (int c = 0x20; c < 0x500; c++) {
            wchar_t ch = (wchar_t)c;
            SIZE sz{}; GetTextExtentPoint32W(dc, &ch, 1, &sz);
            int gw = sz.cx + 4, gh = sz.cy + 2;
            if (cx + gw + 2 >= A) { cx = 4; cy += rowH + 2; rowH = 0; }
            if (cy + gh >= A) break;
            RECT rc{ cx + 2, cy, cx + gw, cy + gh };
            TextOutW(dc, rc.left, rc.top, &ch, 1);
            GdiFlush();
            for (int yy = 0; yy < gh; yy++) {
                UINT* src = (UINT*)bits + (cy + yy) * A + cx;
                for (int xx = 0; xx < gw; xx++) {
                    BYTE v = (BYTE)(src[xx] & 255);
                    if (v) px[(size_t)(cy + yy) * A + (cx + xx)] = v;
                }
            }
            g_font[f].g[c] = { (short)(cx + 2), (short)cy, (short)gw, (short)gh, (float)sz.cx };
            cx += gw + 2;
            rowH = (std::max)(rowH, gh);
        }
        // Optical middle of Cyrillic 'H'
        const Glyph& gH = g_font[f].g[L'Н'];
        int top = -1, bot = 0;
        for (int yy = 0; yy < gH.h; yy++) {
            for (int xx = 0; xx < gH.w; xx++) {
                if (px[(size_t)(gH.y + yy) * A + (gH.x - 2 + xx)] > 100) {
                    if (top < 0) top = yy;
                    bot = yy + 1;
                    break;
                }
            }
        }
        g_font[f].mid = top >= 0 ? (top + bot) / 2.f : g_font[f].line * 0.5f;
        g_font[f].cap = top >= 0 ? (float)(bot - top) : g_font[f].line * 0.7f;
        SelectObject(dc, oldF);
        DeleteObject(hf);
    }
    SelectObject(dc, oldBm); DeleteObject(bm); DeleteDC(dc);

    D3D11_TEXTURE2D_DESC td{};
    td.Width = A; td.Height = A; td.MipLevels = 1; td.ArraySize = 1;
    td.Format = DXGI_FORMAT_R8_UNORM; td.SampleDesc.Count = 1;
    td.Usage = D3D11_USAGE_IMMUTABLE; td.BindFlags = D3D11_BIND_SHADER_RESOURCE;
    D3D11_SUBRESOURCE_DATA init{ px.data(), (UINT)A, 0 };
    if (FAILED(D.dev->CreateTexture2D(&td, &init, &D.atlas))) return false;
    if (FAILED(D.dev->CreateShaderResourceView(D.atlas, nullptr, &D.srv))) return false;
    D.height = h;
    return true;
}

static bool InitDev(ID3D11Device* dev, UINT h) {
    DropDev();
    D.dev = dev;
    dev->GetImmediateContext(&D.ctx);
    D.ctx->QueryInterface(__uuidof(ID3D11DeviceContext1), (void**)&D.ctx1);
    D3D_FEATURE_LEVEL fl = dev->GetFeatureLevel();
    ID3D11Device1* d1 = nullptr;
    if (SUCCEEDED(dev->QueryInterface(__uuidof(ID3D11Device1), (void**)&d1))) {
        d1->CreateDeviceContextState(0, &fl, 1, D3D11_SDK_VERSION, __uuidof(ID3D11Device), nullptr, &D.state);
        d1->Release();
    }
    if (FAILED(dev->CreateVertexShader(g_vs, sizeof g_vs, nullptr, &D.vs))) return false;
    if (FAILED(dev->CreatePixelShader(g_ps, sizeof g_ps, nullptr, &D.ps))) return false;
    D3D11_INPUT_ELEMENT_DESC il[] = {
        { "POSITION", 0, DXGI_FORMAT_R32G32_FLOAT,   0, 0,  D3D11_INPUT_PER_VERTEX_DATA, 0 },
        { "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT,   0, 8,  D3D11_INPUT_PER_VERTEX_DATA, 0 },
        { "COLOR",    0, DXGI_FORMAT_R8G8B8A8_UNORM, 0, 16, D3D11_INPUT_PER_VERTEX_DATA, 0 },
    };
    if (FAILED(dev->CreateInputLayout(il, 3, g_vs, sizeof g_vs, &D.layout))) return false;
    D3D11_SAMPLER_DESC sd{}; sd.Filter = D3D11_FILTER_MIN_MAG_MIP_LINEAR;
    sd.AddressU = sd.AddressV = sd.AddressW = D3D11_TEXTURE_ADDRESS_CLAMP;
    dev->CreateSamplerState(&sd, &D.smp);
    D3D11_BLEND_DESC bd{}; bd.RenderTarget[0].BlendEnable = TRUE;
    bd.RenderTarget[0].SrcBlend = D3D11_BLEND_SRC_ALPHA;
    bd.RenderTarget[0].DestBlend = D3D11_BLEND_INV_SRC_ALPHA;
    bd.RenderTarget[0].BlendOp = D3D11_BLEND_OP_ADD;
    bd.RenderTarget[0].SrcBlendAlpha = D3D11_BLEND_ONE;
    bd.RenderTarget[0].DestBlendAlpha = D3D11_BLEND_INV_SRC_ALPHA;
    bd.RenderTarget[0].BlendOpAlpha = D3D11_BLEND_OP_ADD;
    bd.RenderTarget[0].RenderTargetWriteMask = D3D11_COLOR_WRITE_ENABLE_ALL;
    dev->CreateBlendState(&bd, &D.blend);
    D3D11_RASTERIZER_DESC rd{}; rd.FillMode = D3D11_FILL_SOLID; rd.CullMode = D3D11_CULL_NONE;
    dev->CreateRasterizerState(&rd, &D.rast);
    D3D11_DEPTH_STENCIL_DESC dd{}; dd.DepthEnable = FALSE;
    dev->CreateDepthStencilState(&dd, &D.ds);
    return MakeAtlas(h);
}

static DXGI_FORMAT Linear(DXGI_FORMAT f) {
    if (f == DXGI_FORMAT_R8G8B8A8_UNORM_SRGB) return DXGI_FORMAT_R8G8B8A8_UNORM;
    if (f == DXGI_FORMAT_B8G8R8A8_UNORM_SRGB) return DXGI_FORMAT_B8G8R8A8_UNORM;
    return f;
}

void OverlayDraw(IDXGISwapChain* sc, const HudFrame& f, const StyleSettings& style) {
    if (!sc) return;
    ID3D11Texture2D* bb = nullptr;
    if (FAILED(sc->GetBuffer(0, __uuidof(ID3D11Texture2D), (void**)&bb))) return;
    D3D11_TEXTURE2D_DESC td{}; bb->GetDesc(&td);
    ID3D11Device* dev = nullptr; bb->GetDevice(&dev);
    if (!D.dev || D.dev != dev) { if (!InitDev(dev, td.Height)) { dev->Release(); bb->Release(); return; } }
    else if (D.height != td.Height) MakeAtlas(td.Height);

    g_look = style;
    g_sw = (float)td.Width; g_sh = (float)td.Height;
    g_v.clear();
    float u = (std::max)(0.72f, g_sh / 1080.f);
    BuildHud(f, u);
    if (g_v.empty()) { dev->Release(); bb->Release(); return; }

    UINT need = (UINT)(g_v.size() * sizeof(Vtx));
    if (need > D.vbCap) {
        Release(D.vb);
        D.vbCap = (std::max)(need, 65536u);
        D3D11_BUFFER_DESC bd{ D.vbCap, D3D11_USAGE_DYNAMIC, D3D11_BIND_VERTEX_BUFFER, D3D11_CPU_ACCESS_WRITE, 0, 0 };
        if (FAILED(dev->CreateBuffer(&bd, nullptr, &D.vb))) { dev->Release(); bb->Release(); return; }
    }
    D3D11_MAPPED_SUBRESOURCE m{};
    if (FAILED(D.ctx->Map(D.vb, 0, D3D11_MAP_WRITE_DISCARD, 0, &m))) { dev->Release(); bb->Release(); return; }
    memcpy(m.pData, g_v.data(), need);
    D.ctx->Unmap(D.vb, 0);

    D3D11_RENDER_TARGET_VIEW_DESC rvd{};
    rvd.Format = Linear(td.Format);
    rvd.ViewDimension = td.SampleDesc.Count > 1 ? D3D11_RTV_DIMENSION_TEXTURE2DMS : D3D11_RTV_DIMENSION_TEXTURE2D;
    ID3D11RenderTargetView* rtv = nullptr;
    if (SUCCEEDED(dev->CreateRenderTargetView(bb, &rvd, &rtv))) {
        ID3DDeviceContextState* prev = nullptr;
        if (D.ctx1 && D.state) D.ctx1->SwapDeviceContextState(D.state, &prev);
        UINT stride = sizeof(Vtx), off = 0;
        D3D11_VIEWPORT vp{ 0, 0, g_sw, g_sh, 0, 1 };
        D.ctx->RSSetViewports(1, &vp);
        D.ctx->RSSetState(D.rast);
        D.ctx->OMSetRenderTargets(1, &rtv, nullptr);
        D.ctx->OMSetBlendState(D.blend, nullptr, 0xFFFFFFFF);
        D.ctx->OMSetDepthStencilState(D.ds, 0);
        D.ctx->IASetInputLayout(D.layout);
        D.ctx->IASetVertexBuffers(0, 1, &D.vb, &stride, &off);
        D.ctx->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
        D.ctx->VSSetShader(D.vs, nullptr, 0);
        D.ctx->PSSetShader(D.ps, nullptr, 0);
        D.ctx->PSSetShaderResources(0, 1, &D.srv);
        D.ctx->PSSetSamplers(0, 1, &D.smp);
        D.ctx->Draw((UINT)g_v.size(), 0);
        if (D.ctx1 && D.state) D.ctx1->SwapDeviceContextState(prev, nullptr);
        Release(prev);
        rtv->Release();
    }
    dev->Release();
    bb->Release();
}
