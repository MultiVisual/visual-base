// Headless verification harness for the C++17 Liquid Glass base (configs, menu, DX11 HUD overlay).
#include "common.h"
#include "brand.h"
#include <stdio.h>
#include <stdarg.h>
#include <d3d11.h>
#include <algorithm>
namespace Gdiplus { using std::min; using std::max; }
#include <gdiplus.h>

std::mutex g_lock;
VisualSettings g_visuals;
StyleSettings g_style;
RuntimeStatus g_status;
HWND g_game;

void MenuShot(HWND, const UINT*, int, int, int, float, float, bool, std::vector<UINT>&, int&, int&);
double MenuCost(bool);

void Log(const char* f, ...) { va_list a; va_start(a, f); vprintf(f, a); va_end(a); puts(""); fflush(stdout); }
void MenuSettingsChanged() {}
void MenuOpened(HWND) {}
void MenuClosed(HWND) {}

static int g_fail;
#define CHECK(x) do { bool ok_ = (x); if (!ok_) g_fail++; printf("%s %s\n", ok_ ? "ok  " : "FAIL", #x); fflush(stdout); } while (0)

static void MakeBackdrop(int GW, int GH, std::vector<UINT>& full, std::vector<UINT>& quarter, int& qw, int& qh) {
    Gdiplus::Bitmap big(GW, GH, PixelFormat32bppRGB);
    {
        Gdiplus::Graphics g(&big);
        g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
        g.Clear(Gdiplus::Color(255, 19, 24, 34));
        auto orb = [&](float x, float y, float r, Gdiplus::Color c) {
            Gdiplus::GraphicsPath p; p.AddEllipse(x - r, y - r, r * 2, r * 2);
            Gdiplus::PathGradientBrush b(&p); b.SetCenterColor(c);
            Gdiplus::Color none(0, c.GetR(), c.GetG(), c.GetB()); int n = 1;
            b.SetSurroundColors(&none, &n); b.SetBlendBellShape(1.f); g.FillPath(&b, &p);
        };
        orb(GW * 0.18f, GH * 0.22f, GW * 0.40f, Gdiplus::Color(220, 255, 140, 56));
        orb(GW * 0.85f, GH * 0.25f, GW * 0.42f, Gdiplus::Color(200, 72, 132, 255));
        orb(GW * 0.72f, GH * 0.88f, GW * 0.40f, Gdiplus::Color(210, 245, 56, 128));
        orb(GW * 0.28f, GH * 0.85f, GW * 0.35f, Gdiplus::Color(150, 44, 210, 175));
    }
    full.resize((size_t)GW * GH);
    qw = GW / 4; qh = GH / 4;
    quarter.resize((size_t)qw * qh);
    Gdiplus::Bitmap q(qw, qh, PixelFormat32bppRGB);
    {
        Gdiplus::Graphics h(&q);
        h.SetInterpolationMode(Gdiplus::InterpolationModeHighQualityBicubic);
        h.DrawImage(&big, 0, 0, qw, qh);
    }
    Gdiplus::BitmapData d1{}, d2{};
    Gdiplus::Rect r1(0, 0, GW, GH), r2(0, 0, qw, qh);
    big.LockBits(&r1, Gdiplus::ImageLockModeRead, PixelFormat32bppRGB, &d1);
    for (int y = 0; y < GH; y++) memcpy(&full[(size_t)y * GW], (BYTE*)d1.Scan0 + y * d1.Stride, (size_t)GW * 4);
    big.UnlockBits(&d1);
    q.LockBits(&r2, Gdiplus::ImageLockModeRead, PixelFormat32bppRGB, &d2);
    for (int y = 0; y < qh; y++) memcpy(&quarter[(size_t)y * qw], (BYTE*)d2.Scan0 + y * d2.Stride, (size_t)qw * 4);
    q.UnlockBits(&d2);
}

int main(int c, char** v) {
    if (c < 3) {
        puts("Usage: test.exe <configs|menu|overlay> <out_dir>");
        return 2;
    }
    wchar_t outDir[MAX_PATH];
    MultiByteToWideChar(CP_UTF8, 0, v[2], -1, outDir, MAX_PATH);
    CreateDirectoryW(outDir, nullptr);

    Gdiplus::GdiplusStartupInput gi; ULONG_PTR gt = 0; Gdiplus::GdiplusStartup(&gt, &gi, nullptr);
    CLSID png; CLSIDFromString(L"{557CF406-1A04-11D3-9A73-0000F81EF32E}", &png);

    if (!strcmp(v[1], "configs")) {
        g_folder = std::wstring(outDir) + L"\\cfg_test\\";
        CreateDirectoryW(g_folder.c_str(), nullptr);
        ConfigScan();
        for (auto n : std::vector<std::wstring>(g_configs)) ConfigDelete(n);
        CHECK(g_configs.empty());
        VisualSettings vs; vs.colorBoost = 7; vs.crosshair = 1; vs.crosshairSize = 18;
        StyleSettings ys; ys.palette = 5; ys.dark = 65; ys.snow = 0;
        ConfigSave(L"", vs, ys, false);
        ConfigSave(L"CON", vs, ys, false);
        ConfigSave(L"Мой стиль", vs, ys, false);
        CHECK(g_configs.size() == 3);
        VisualSettings vr; StyleSettings yr;
        ConfigLoad(L"Мой стиль", vr, yr);
        CHECK(vr.colorBoost == 7 && vr.crosshair == 1 && vr.crosshairSize == 18);
        CHECK(yr.palette == 5 && yr.dark == 65 && yr.snow == 0);
        ConfigRename(L"CON_", L"Renamed");
        CHECK(std::find(g_configs.begin(), g_configs.end(), L"Renamed") != g_configs.end());
        ConfigDelete(L"Renamed");
        CHECK(g_configs.size() == 2);
        printf("failures: %d\n", g_fail);
        return g_fail ? 1 : 0;
    }

    if (!strcmp(v[1], "menu")) {
        g_folder = std::wstring(outDir) + L"\\menu_cfg\\";
        CreateDirectoryW(g_folder.c_str(), nullptr);
        ConfigScan();
        if (g_configs.empty()) {
            VisualSettings vs; StyleSettings ys;
            ConfigSave(L"Закат по умолчанию", vs, ys, true);
            ys.palette = 5; ys.snow = 0;
            ConfigSave(L"Океан минимал", vs, ys, true);
        }
        HWND w = CreateWindowExW(WS_EX_NOACTIVATE, L"STATIC", L"dummy", WS_POPUP, 0, 0, 1280, 720, 0, 0, 0, 0);
        MenuCreate(GetModuleHandleW(nullptr));
        g_status.ready = true; g_status.fps = 144.f;
        int GW = 1280, GH = 720, qw = 0, qh = 0;
        std::vector<UINT> full, quarter;
        MakeBackdrop(GW, GH, full, quarter, qw, qh);

        auto shot = [&](int n, int tab, float mx, float my, bool click) {
            std::vector<UINT> p; int ow = 0, oh = 0;
            MenuShot(w, quarter.data(), qw, qh, tab, mx, my, click, p, ow, oh);
            Gdiplus::Bitmap out(GW, GH, PixelFormat32bppRGB);
            {
                Gdiplus::Graphics g(&out);
                Gdiplus::Bitmap bg(GW, GH, GW * 4, PixelFormat32bppRGB, (BYTE*)full.data());
                g.DrawImage(&bg, 0, 0, GW, GH);
                Gdiplus::Bitmap m(ow, oh, ow * 4, PixelFormat32bppPARGB, (BYTE*)p.data());
                float scale = ow / 988.f;
                int x = (int)((GW - 860.f * scale) / 2.f - 64.f * scale);
                int y = (int)((GH - 640.f * scale) / 2.f - 64.f * scale);
                g.DrawImage(&m, x, y, ow, oh);
            }
            wchar_t fn[MAX_PATH]; swprintf_s(fn, L"%s\\menu%d.png", outDir, n);
            out.Save(fn, &png, nullptr);
        };
        shot(0, 0, 380, 160, false);
        shot(1, 1, 380, 160, false);
        shot(2, 2, 300, 200, false);
        shot(3, 3, -1000, -1000, false);
        printf("menu cost: full %.2f ms, idle %.2f ms\n", MenuCost(false), MenuCost(true));
        MenuDestroy(GetModuleHandleW(nullptr));
        DestroyWindow(w);
        return 0;
    }

    if (!strcmp(v[1], "overlay")) {
        HWND w = CreateWindowExW(0, L"STATIC", L"", WS_POPUP, 0, 0, 1280, 720, 0, 0, 0, 0);
        DXGI_SWAP_CHAIN_DESC d{};
        d.BufferDesc.Format = DXGI_FORMAT_R8G8B8A8_UNORM;
        d.BufferDesc.Width = 1280; d.BufferDesc.Height = 720;
        d.SampleDesc.Count = 1;
        d.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
        d.BufferCount = 1; d.OutputWindow = w; d.Windowed = TRUE;
        auto create = (PFN_D3D11_CREATE_DEVICE_AND_SWAP_CHAIN)GetProcAddress(LoadLibraryA("d3d11.dll"), "D3D11CreateDeviceAndSwapChain");
        IDXGISwapChain* sc = nullptr; ID3D11Device* dev = nullptr; ID3D11DeviceContext* ctx = nullptr;
        if (FAILED(create(0, D3D_DRIVER_TYPE_WARP, 0, 0, 0, 0, D3D11_SDK_VERSION, &d, &sc, &dev, 0, &ctx))) return 1;
        ID3D11Texture2D *bb = nullptr, *st = nullptr;
        sc->GetBuffer(0, __uuidof(ID3D11Texture2D), (void**)&bb);
        ID3D11RenderTargetView* rt = nullptr; dev->CreateRenderTargetView(bb, 0, &rt);
        float col[4] = { .18f, .24f, .32f, 1.f };
        ctx->ClearRenderTargetView(rt, col);

        HudFrame f;
        f.id = 1; f.title = APP_NAME; f.fps = 144.f;
        f.watermark = true; f.showFps = true; f.showClock = true; f.compass = true;
        f.crosshair = true; f.crosshairSize = 11; f.heading = 0.45f; f.hour = 18; f.minute = 42;
        f.banner = { L"База MultiVisuals (DX11 HUD)", L"Чисто визуальный интерфейс без игровых читов" };
        StyleSettings st_look; st_look.palette = 0; st_look.dark = 50;
        OverlayDraw(sc, f, st_look);

        D3D11_TEXTURE2D_DESC t{}; bb->GetDesc(&t);
        t.Usage = D3D11_USAGE_STAGING; t.BindFlags = 0; t.CPUAccessFlags = D3D11_CPU_ACCESS_READ;
        dev->CreateTexture2D(&t, 0, &st);
        ctx->CopyResource(st, bb);
        D3D11_MAPPED_SUBRESOURCE m{}; ctx->Map(st, 0, D3D11_MAP_READ, 0, &m);
        Gdiplus::Bitmap b(t.Width, t.Height, PixelFormat32bppRGB);
        for (UINT y = 0; y < t.Height; y++) {
            for (UINT x = 0; x < t.Width; x++) {
                BYTE* p = (BYTE*)m.pData + y * m.RowPitch + x * 4;
                b.SetPixel(x, y, Gdiplus::Color(p[0], p[1], p[2]));
            }
        }
        wchar_t fn[MAX_PATH]; swprintf_s(fn, L"%s\\overlay.png", outDir);
        int sr = b.Save(fn, &png, nullptr);
        printf("overlay save status=%d\n", sr);
        ctx->Unmap(st, 0);
        st->Release(); rt->Release(); bb->Release(); ctx->Release(); dev->Release(); sc->Release();
        DestroyWindow(w);
        return sr == Gdiplus::Ok ? 0 : 1;
    }

    return 2;
}
