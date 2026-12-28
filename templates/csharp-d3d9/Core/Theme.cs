using System;

namespace VisualBase
{
    class Palette
    {
        public string Name;
        public Rgb From, To;
        public bool Rainbow;
    }

    /// <summary>15 shared MultiVisuals palettes + custom HSV gradient + per-part theming & Liquid Glass.</summary>
    static class Theme
    {
        public static readonly Rgb Text = new Rgb(255, 250, 244), Muted = new Rgb(216, 217, 222), Black = new Rgb(0, 0, 0);
        public static readonly Rgb Night = new Rgb(13, 14, 18), White = new Rgb(255, 255, 255);
        public static readonly Rgb Sun = new Rgb(255, 176, 58), Dusk = new Rgb(255, 56, 124);

        public static Rgb Deep { get { return Rgb.Mix(new Rgb(15, 16, 20), Accent(1), 0.05f); } }

        public static Rgb Ink
        {
            get
            {
                Rgb c = Accent(0.5f);
                return c.R * 0.3f + c.G * 0.59f + c.B * 0.11f < 88 ? White : new Rgb(28, 20, 22);
            }
        }

        public static readonly Palette[] Palettes =
        {
            Make("Закат",   255, 176, 58,  255, 56,  124),
            Make("Агава",   206, 255, 84,  18,  196, 146),
            Make("Лёд",     236, 246, 255, 104, 160, 255),
            new Palette { Name = "Радуга", Rainbow = true },
            Make("Сакура",  255, 214, 232, 255, 104, 172),
            Make("Океан",   96,  240, 255, 24,  104, 255),
            Make("Огонь",   255, 226, 70,  255, 48,  20),
            Make("Изумруд", 150, 255, 176, 0,   176, 92),
            Make("Аметист", 226, 170, 255, 122, 66,  255),
            Make("Золото",  255, 238, 160, 226, 152, 30),
            Make("Неон",    40,  246, 255, 255, 40,  214),
            Make("Мята",    224, 255, 240, 96,  226, 196),
            Make("Кровь",   255, 104, 92,  176, 10,  34),
            Make("Серебро", 255, 255, 255, 150, 160, 178),
            Make("Космос",  126, 132, 255, 232, 78,  200),
            new Palette { Name = "Свои" }
        };

        public static readonly int Own = Palettes.Length - 1;

        static Palette Make(string name, int r, int g, int b, int r2, int g2, int b2)
        {
            return new Palette { Name = name, From = new Rgb(r, g, b), To = new Rgb(r2, g2, b2) };
        }

        public static readonly string[] Parts = { "main", "menu", "panels", "cross", "snow" };
        public static readonly string[] PartNames = { "Вся тема", "Меню", "Панели", "Прицел", "Снег" };

        static Palette now = Palettes[0];
        static string part;
        static float phase;
        static int move;

        public static Palette Current { get { return now; } }
        public static bool Personal;
        public static float Tint = 1, Dark = 1, Bend = 1, Light = 1, Shine = 1, Rounding = 1;

        public static void Update()
        {
            phase = (phase + Anim.Dt * Config.Get("theme_speed") / 100f) % 6000;
            move = Config.Get("theme_move");
            Tint = Config.Get("menu_tint") / 50f;
            Dark = Config.Get("menu_dark") / 50f;
            Bend = Config.Get("menu_bend") / 50f;
            Light = Config.Get("menu_light") / 50f;
            Shine = Config.Get("menu_glow") / 50f;
            Rounding = Config.Get("menu_round") / 100f;
            Use(null);
        }

        public static Rgb Color(string key)
        {
            return FromHsv(Config.Get("c_" + key + "_h"), Config.Get("c_" + key + "_s"), Config.Get("c_" + key + "_v"));
        }

        public static string Use(string name)
        {
            string before = part;
            part = name;
            int mode = name == null ? 0 : Config.Get("c_" + name);
            Personal = mode != 0;
            if (mode == 2) now = Palettes[3];
            else if (mode == 1) now = new Palette { Name = "Свои", From = Color(name + "1"), To = Color(name + "2") };
            else
            {
                int i = Math.Max(0, Math.Min(Own, Config.Get("palette")));
                now = i == Own ? new Palette { Name = "Свои", From = Color("main1"), To = Color("main2") } : Palettes[i];
            }
            return before;
        }

        public struct Scope : IDisposable
        {
            public string Before;
            public void Dispose() { Use(Before); }
        }

        public static Scope As(string name) { return new Scope { Before = Use(name) }; }

        public static Rgb FromHsv(float h, float s, float v)
        {
            s /= 100f; v = v / 100f * 255f;
            return new Rgb(Raw(h, 5, s, v), Raw(h, 3, s, v), Raw(h, 1, s, v));
        }

        static float Raw(float h, int offset, float s, float v)
        {
            float k = (offset + h / 60f) % 6f;
            if (k < 0) k += 6f;
            return v * (1f - s * Math.Max(0f, Math.Min(1f, Math.Min(k, 4f - k))));
        }

        public static void ToHsv(Rgb c, out int h, out int s, out int v)
        {
            float max = Math.Max(c.R, Math.Max(c.G, c.B)), d = max - Math.Min(c.R, Math.Min(c.G, c.B));
            float hue = d <= 0 ? 0 : max == c.R ? (c.G - c.B) / d + 6 : max == c.G ? (c.B - c.R) / d + 2 : (c.R - c.G) / d + 4;
            h = (int)Math.Round(hue % 6f * 60f);
            s = max <= 0 ? 0 : (int)Math.Round(100f * d / max);
            v = (int)Math.Round(max / 2.55f);
        }

        public static Rgb Hue(double h)
        {
            return new Rgb(Channel(h, 5), Channel(h, 3), Channel(h, 1));
        }

        static float Channel(double h, int offset)
        {
            double k = (offset + h * 6) % 6;
            if (k < 0) k += 6;
            return (float)(255 * (1 - 0.65 * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k)))));
        }

        public static Rgb Accent(float t)
        {
            if (now.Rainbow) return Hue((t + phase * 0.15) % 1);
            if (move == 1) t = 0.5f - 0.5f * (float)Math.Cos((t + phase * 0.3) * Math.PI);
            Rgb c = Rgb.Mix(now.From, now.To, t);
            return move == 2 ? c * (0.8f + 0.2f * (float)Math.Sin(phase * 2.4)) : c;
        }

        public static Rgb Loop(float t)
        {
            if (now.Rainbow) return Accent(t);
            Rgb c = Rgb.Mix(now.From, now.To, (float)(0.5 - 0.5 * Math.Cos((t + phase * 0.2) * 2 * Math.PI)));
            return move == 2 ? c * (0.8f + 0.2f * (float)Math.Sin(phase * 2.4)) : c;
        }

        public static void Glass(float x, float y, float w, float h, float r)
        {
            float k = Draw.S, before = Draw.Rounding;
            if (r < Math.Min(w, h) / 2 - 1 || w > h * 1.05f) Draw.Rounding = Rounding;
            Draw.Shadow(x, y, w, h, r, 20 * k, 8 * k, Black.A(80));
            Draw.Glass(x, y, w, h, r, 20 * k * Bend);
            Draw.Round(x, y, w, h, r, r, r, r, Mixed(0, 0.3f).A(112 * Dark), Night.A(128 * Dark), Night.A(140 * Dark), Mixed(1, 0.34f).A(124 * Dark));
            Draw.Rim(x, y, w, h, r, 0.85f);
            if (Config.On("winter_menu")) Draw.SnowCap(x, y, w, Draw.Turn(r), 6);
            Draw.Rounding = before;
        }

        public static Rgb Mixed(float t, float share) { return Rgb.Mix(Night, Accent(t), Math.Min(1, share * Tint)); }

        public static void Bar(float x, float y, float w, float h, float part)
        {
            Draw.Round(x, y, w, h, h / 2, White.A(34));
            float fill = w * Math.Max(0, Math.Min(1, part));
            if (fill < h) return;
            Draw.Halo(x, y, fill, h, h / 2, 6 * Draw.S, Accent(0.5f).A(60 * Shine));
            Draw.RoundH(x, y, fill, h, h / 2, Accent(0).Solid, Accent(1).Solid);
        }
    }
}
