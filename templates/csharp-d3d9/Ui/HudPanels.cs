using System;

namespace VisualBase
{
    /// <summary>Purely visual/HUD draggable Liquid Glass panels: watermark, info clock, crosshair, snowfall.</summary>
    static class HudPanels
    {
        public static readonly string[] CrossShapes = { "Крест", "Точка", "Круг", "Уголки", "С точкой", "Птичка", "Треуг.", "Косой" };

        public static void PaintAll(float fps, bool drawCrosshair)
        {
            float k = Draw.S;
            if (Config.On("snow")) Snowfall(Config.Get("snow_amount"));
            if (Config.On("vignette")) Vignette(Config.Get("vignette_power") / 100f);
            if (Config.On("tint")) Draw.Rect(0, 0, Draw.ScreenWidth, Draw.ScreenHeight, Theme.Accent(0.5f).A(Config.Get("tint_power") * 1.4f));

            using (Theme.As("panels"))
            {
                if (Config.On("water"))
                {
                    float w = 216 * k, h = 48 * k;
                    float x = (Draw.ScreenWidth - w) * Config.Get("water_left") / 10000f;
                    float y = (Draw.ScreenHeight - h) * Config.Get("water_top") / 10000f;
                    Theme.Glass(x, y, w, h, h / 2f);
                    Draw.Logo(x + 28 * k, y + h / 2f, 34 * k, 1f);
                    Draw.TextMid(Draw.Bold + 15, x + 52 * k, y + h / 2f, Theme.White.Solid, Brand.ShortName);
                    string f = ((int)Math.Round(fps)) + " FPS";
                    Draw.Rect(x + 122 * k, y + 13 * k, Math.Max(1f, k), h - 26 * k, Theme.White.A(48));
                    Draw.TextMid(Draw.Bold + 15, x + w - 16 * k - Draw.TextWidth(Draw.Bold + 15, f), y + h / 2f, Theme.Accent(0).Solid, f);
                }
                if (Config.On("info"))
                {
                    float w = 166 * k, h = 38 * k;
                    float x = (Draw.ScreenWidth - w) * Config.Get("info_left") / 10000f;
                    float y = (Draw.ScreenHeight - h) * Config.Get("info_top") / 10000f;
                    Theme.Glass(x, y, w, h, h / 2f);
                    Draw.IconAt(14, x + 22 * k, y + h / 2f, Theme.Accent(0.3f).Solid, Icons.Clock);
                    string t = DateTime.Now.ToString("HH:mm:ss");
                    Draw.TextMid(15, x + 42 * k, y + h / 2f, Theme.Text.Solid, t);
                }
            }

            if (drawCrosshair && Config.On("cross"))
            {
                using (Theme.As("cross"))
                    Crosshair(Draw.ScreenWidth / 2f, Draw.ScreenHeight / 2f, Config.Get("cross_shape"), Config.Get("cross_size"), Config.Get("cross_width"));
            }
        }

        public static void Crosshair(float cx, float cy, int shape, float size, float width)
        {
            float k = Draw.S;
            float sz = size * k, w = Math.Max(1f, width * k), gap = sz * Config.Get("cross_gap") / 100f;
            uint fg = Theme.Accent(0).Solid, edge = Theme.Black.A(170);
            bool outline = Config.On("cross_edge");

            if (shape == 1) // dot
            {
                if (outline) Draw.Disc(cx, cy, Math.Max(2f, w * 0.9f) + k, edge);
                Draw.Disc(cx, cy, Math.Max(1.5f, w * 0.9f), fg);
                return;
            }
            if (shape == 2) // circle
            {
                if (outline) Draw.Circle(cx, cy, sz, edge, w + 1.5f * k);
                Draw.Circle(cx, cy, sz, fg, w);
                return;
            }
            if (shape == 5) // chevron
            {
                Draw.Line(cx - sz, cy + sz * 0.5f, cx, cy - sz * 0.35f, fg, w);
                Draw.Line(cx, cy - sz * 0.35f, cx + sz, cy + sz * 0.5f, fg, w);
                return;
            }
            if (shape == 6) // triangle
            {
                Draw.Line(cx, cy - sz, cx + sz * 0.85f, cy + sz * 0.65f, fg, w);
                Draw.Line(cx + sz * 0.85f, cy + sz * 0.65f, cx - sz * 0.85f, cy + sz * 0.65f, fg, w);
                Draw.Line(cx - sz * 0.85f, cy + sz * 0.65f, cx, cy - sz, fg, w);
                return;
            }
            if (shape == 7) // diagonal X
            {
                float d = sz * 0.7f, g = gap * 0.6f;
                Draw.Line(cx - d, cy - d, cx - g, cy - g, fg, w);
                Draw.Line(cx + g, cy - g, cx + d, cy - d, fg, w);
                Draw.Line(cx - d, cy + d, cx - g, cy + g, fg, w);
                Draw.Line(cx + g, cy + g, cx + d, cy + d, fg, w);
                return;
            }
            if (shape == 3) // corners
            {
                float c = sz * 0.45f;
                Draw.Line(cx - sz, cy - sz, cx - sz + c, cy - sz, fg, w);
                Draw.Line(cx - sz, cy - sz, cx - sz, cy - sz + c, fg, w);
                Draw.Line(cx + sz, cy - sz, cx + sz - c, cy - sz, fg, w);
                Draw.Line(cx + sz, cy - sz, cx + sz, cy - sz + c, fg, w);
                Draw.Line(cx - sz, cy + sz, cx - sz + c, cy + sz, fg, w);
                Draw.Line(cx - sz, cy + sz, cx - sz, cy + sz - c, fg, w);
                Draw.Line(cx + sz, cy + sz, cx + sz - c, cy + sz, fg, w);
                Draw.Line(cx + sz, cy + sz, cx + sz, cy + sz - c, fg, w);
                return;
            }
            // 0 = cross, 4 = cross + dot
            if (outline)
            {
                Draw.Line(cx - sz, cy, cx - gap, cy, edge, w + 1.5f * k);
                Draw.Line(cx + gap, cy, cx + sz, cy, edge, w + 1.5f * k);
                Draw.Line(cx, cy - sz, cx, cy - gap, edge, w + 1.5f * k);
                Draw.Line(cx, cy + gap, cx, cy + sz, edge, w + 1.5f * k);
            }
            Draw.Line(cx - sz, cy, cx - gap, cy, fg, w);
            Draw.Line(cx + gap, cy, cx + sz, cy, fg, w);
            Draw.Line(cx, cy - sz, cx, cy - gap, fg, w);
            Draw.Line(cx, cy + gap, cx, cy + sz, fg, w);
            if (shape == 4) Draw.Disc(cx, cy, Math.Max(1.5f, w * 0.7f), fg);
        }

        static void Vignette(float power)
        {
            float w = Draw.ScreenWidth, h = Draw.ScreenHeight, e = Math.Min(w, h) * 0.35f;
            uint dark = Theme.Black.A(170 * power), none = Theme.Black.A(0);
            Draw.Gradient(0, 0, w, e, dark, dark, none, none);
            Draw.Gradient(0, h - e, w, e, none, none, dark, dark);
            Draw.Gradient(0, 0, e, h, dark, none, none, dark);
            Draw.Gradient(w - e, 0, e, h, none, dark, dark, none);
        }

        static float Seed(int i, int n)
        {
            double v = Math.Sin(i * 127.1 + n * 311.7) * 43758.5453;
            return (float)(v - Math.Floor(v));
        }

        static void Snowfall(int amount)
        {
            int n = Math.Max(0, Math.Min(120, amount));
            float w = Draw.ScreenWidth, h = Draw.ScreenHeight, k = Draw.S;
            double t = Anim.Now;
            using (Theme.As("snow"))
            {
                for (int i = 0; i < n; i++)
                {
                    float sp = 24f + Seed(i, 1) * 48f;
                    float x = ((Seed(i, 2) * w + (float)Math.Sin(t * 0.7 + i) * 24f * k) % w + w) % w;
                    float y = (float)((Seed(i, 3) * h + t * sp * k) % h);
                    float r = (1.1f + Seed(i, 4) * 2.2f) * k;
                    Draw.Disc(x, y, r, Rgb.Mix(Theme.White, Theme.Accent(0.5f), Theme.Personal ? 0.35f : 0.05f).A(80 + 110 * Seed(i, 5)));
                }
            }
        }
    }
}
