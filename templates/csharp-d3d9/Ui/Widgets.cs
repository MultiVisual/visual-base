using System;

namespace VisualBase
{
    /// <summary>Immediate-mode Liquid Glass widgets shared across all tabs.</summary>
    static class Widgets
    {
        public static float Mx, My;
        public static bool Down, Clicked, TypingActive, TypingDone;
        public static string Active, TypingField, TypingText = "";
        public static bool MenuOpen = true;
        static float k { get { return Draw.S; } }

        public static bool Over(float x, float y, float w, float h)
        {
            return MenuOpen && Mx >= x && My >= y && Mx < x + w && My < y + h;
        }

        public static bool Click(float x, float y, float w, float h) { return Clicked && Over(x, y, w, h); }
        public static float Hot(string key, bool on) { return Anim.Smooth("hot " + key, on ? 1f : 0f, 14f); }

        public static string Fit(int size, string text, float room)
        {
            if (Draw.TextWidth(size, text) <= room) return text;
            while (text.Length > 1 && Draw.TextWidth(size, text + "…") > room)
                text = text.Substring(0, text.Length - 1);
            return text + "…";
        }

        public static void Candy(float x, float y, float w, float h, float r, float on)
        {
            if (on < 0.01f) return;
            Draw.Halo(x, y, w, h, r, 14 * k, Theme.Accent(0.6f).A(85 * on * Theme.Shine));
            Draw.RoundH(x, y, w, h, r, Theme.Accent(0).A(235 * on), Theme.Accent(1).A(235 * on));
            Draw.RoundV(x + 2 * k, y + 1.5f * k, w - 4 * k, h * 0.5f, Math.Min(r, h * 0.25f), Theme.White.A(90 * on), Theme.White.A(8 * on));
            Draw.Rim(x, y, w, h, r, on);
        }

        public static void Card(float x, float y, float w, float h)
        {
            float r = 26 * k;
            Draw.RoundV(x, y, w, h, r, Theme.Night.A(62), Theme.Night.A(44));
            Draw.RoundV(x, y, w, h, r, Theme.White.A(26), Theme.White.A(8));
            Draw.Rim(x, y, w, h, r, 0.42f);
        }

        public static bool Toggle(string key, string label, string hint, float x, float y, float w)
        {
            float h = 58 * k;
            bool over = Over(x, y, w, h), hit = Click(x, y, w, h);
            if (hit) Config.Set(key, Config.On(key) ? 0 : 1);
            float on = Anim.Smooth("on " + key, Config.On(key) ? 1f : 0f, 14f);
            float hot = Hot(key, over);
            Draw.TextMid(Draw.Bold + 17, x + 20 * k, y + (hint == null ? h / 2f : 20 * k), Rgb.Mix(Theme.Text, Theme.Accent(0), hot * 0.6f).Solid, label);
            if (hint != null) Draw.TextMid(14, x + 20 * k, y + 40 * k, Theme.Muted.Solid, Fit(14, hint, w - 110 * k));
            float tw = 58 * k, th = 28 * k, tx = x + w - tw - 20 * k, ty = y + (h - th) / 2f;
            Draw.Round(tx, ty, tw, th, th / 2f, Theme.White.A(42 + 24 * hot));
            if (on < 0.99f) Draw.Rim(tx, ty, tw, th, th / 2f, 0.4f * (1f - on));
            Candy(tx, ty, tw, th, th / 2f, on);
            float kw = (32 + 40 * on * (1 - on)) * k, kh = th - 6 * k, kx = tx + 3 * k + (tw - 6 * k - kw) * on;
            Draw.Shadow(kx, ty + 3 * k, kw, kh, kh / 2f, 5 * k, 2 * k, Theme.Black.A(70));
            Draw.RoundV(kx, ty + 3 * k, kw, kh, kh / 2f, Theme.White.Solid, new Rgb(234, 236, 240).Solid);
            return hit;
        }

        public static void Slider(string key, string label, int lo, int hi, string value, string owner, float x, float y, float w)
        {
            float h = 48 * k, before = Draw.Alpha;
            Draw.Alpha *= 0.4f + 0.6f * (owner == null ? 1f : Anim.Smooth("own " + owner, Config.On(owner) ? 1f : 0f, 12f));
            if (Click(x - 6 * k, y, w + 12 * k, h)) Active = key;
            if (Active == key) Config.Set(key, (int)Math.Round(lo + (hi - lo) * Math.Max(0f, Math.Min(1f, (Mx - x) / w))));
            float part = Math.Max(0f, Math.Min(1f, (Config.Get(key) - lo) / (float)(hi - lo)));
            part = Anim.Smooth("pos " + key, part, Active == key ? 60f : 16f);
            Draw.TextMid(14, x, y + 12 * k, Theme.Muted.Solid, label);
            Draw.TextMid(Draw.Bold + 15, x + w - Draw.TextWidth(Draw.Bold + 15, value), y + 12 * k, Theme.Text.Solid, value);
            float by = y + 31 * k, bh = 7 * k, hot = Hot("s " + key, Active == key || Over(x, y, w, h));
            Draw.Round(x, by, w, bh, bh / 2f, Theme.White.A(38));
            float fill = Math.Max(bh, w * part);
            Draw.Halo(x, by, fill, bh, bh / 2f, 8 * k, Theme.Accent(0.4f).A(70 * Theme.Shine));
            Draw.RoundH(x, by, fill, bh, bh / 2f, Theme.Accent(0).Solid, Theme.Accent(0.25f + 0.75f * part).Solid);
            float kw = (26 + 6 * hot) * k, kh = (17 + 3 * hot) * k, kx = x + (w - kw) * part, ky = by + bh / 2f - kh / 2f;
            Draw.Shadow(kx, ky, kw, kh, kh / 2f, 5 * k, 2 * k, Theme.Black.A(80));
            Draw.RoundV(kx, ky, kw, kh, kh / 2f, Theme.White.Solid, new Rgb(234, 236, 240).Solid);
            Draw.Alpha = before;
        }

        public static void Tile(string key, int index, float x, float y, float w, float h)
        {
            if (Click(x, y, w, h)) Config.Set(key, index);
            float on = Anim.Smooth(key + index, Config.Get(key) == index ? 1f : 0f, 14f);
            float hot = Hot(key + index, Over(x, y, w, h)), r = 22 * k;
            if (on > 0.01f) Draw.Halo(x, y, w, h, r, 14 * k, Theme.Accent(0.6f).A(95 * on * Theme.Shine));
            Draw.RoundV(x, y, w, h, r, Theme.Night.A(70), Theme.Night.A(40));
            Draw.Round(x, y, w, h, r, r, r, r, Theme.Accent(0).A(12 * hot + 58 * on), Theme.Accent(0.5f).A(12 * hot + 30 * on), Theme.Accent(1).A(12 * hot + 80 * on), Theme.Accent(0.5f).A(12 * hot + 40 * on));
            Draw.Rim(x, y, w, h, r, 0.4f + 0.3f * hot);
            if (on > 0.01f) Draw.Border(x + 1, y + 1, w - 2, h - 2, r, Rgb.Mix(Theme.Accent(0.3f), Theme.White, 0.25f).A(245 * on), 2 * k);
        }

        public static void TileLabel(string key, int index, string label, float x, float y, float w, float h)
        {
            bool on = Config.Get(key) == index;
            int size = on ? Draw.Bold + 15 : 14;
            Draw.TextCenter(size, x + w / 2f, y + h - 18 * k, on ? Theme.White.Solid : Theme.Muted.Solid, label);
        }

        public static bool Press(string id, char icon, string label, float x, float y, float w, float h, bool bright)
        {
            float hot = Hot(id, Over(x, y, w, h));
            if (bright) Candy(x, y, w, h, h / 2f, 0.82f + 0.18f * hot);
            else
            {
                Draw.Round(x, y, w, h, h / 2f, Theme.White.A(26 + 30 * hot));
                Draw.Rim(x, y, w, h, h / 2f, 0.5f + 0.4f * hot);
            }
            uint c = bright ? Theme.Ink.Solid : Theme.White.Solid;
            float tw = Draw.TextWidth(Draw.Bold + 15, label) + (icon != 0 ? 26 * k : 0f);
            float tx = x + (w - tw) / 2f;
            if (icon != 0) { Draw.IconAt(16, tx + 8 * k, y + h / 2f, c, icon); tx += 26 * k; }
            Draw.TextMid(Draw.Bold + 15, tx, y + h / 2f, c, label);
            return Click(x, y, w, h);
        }

        public static bool Pick(string key, string[] names, float x, float y, float w, float h)
        {
            float gap = 6 * k, one = (w - gap * (names.Length - 1)) / names.Length;
            bool hit = false;
            for (int i = 0; i < names.Length; i++, x += one + gap)
            {
                if (Click(x, y, one, h)) { Config.Set(key, i); hit = true; }
                float on = Anim.Smooth(key + i, Config.Get(key) == i ? 1f : 0f, 14f), hot = Hot(key + i, Over(x, y, one, h));
                Draw.Round(x, y, one, h, h / 2f, Theme.White.A(26 + 22 * hot));
                Draw.Rim(x, y, one, h, h / 2f, 0.4f);
                Candy(x, y, one, h, h / 2f, on);
                string name = Fit(14, names[i], one - 6 * k);
                Draw.TextCenter(14, x + one / 2f, y + h / 2f, Rgb.Mix(Theme.Text, Theme.Ink, on).Solid, name);
            }
            return hit;
        }

        public static float RoundButton(string key, char icon, float cx, float cy, float r, Rgb color)
        {
            float hot = Hot(key, Over(cx - r, cy - r, r * 2, r * 2));
            Draw.Round(cx - r, cy - r, r * 2, r * 2, r, color.A(46 + 70 * hot));
            Draw.Rim(cx - r, cy - r, r * 2, r * 2, r, 0.5f + 0.4f * hot);
            Draw.IconAt(16, cx, cy, Theme.White.Solid, icon);
            return hot;
        }

        public static void Swatch(Palette p, float x, float y, float r, bool on, float hot)
        {
            r += 1.5f * hot * k;
            Rgb a = p.Rainbow ? Theme.Hue(0) : p.From;
            Rgb b = p.Rainbow ? Theme.Hue(0.25) : Rgb.Mix(p.From, p.To, 0.5f);
            Rgb c = p.Rainbow ? Theme.Hue(0.55) : p.To;
            Rgb d = p.Rainbow ? Theme.Hue(0.8) : b;
            if (on) Draw.Border(x - r - 4 * k, y - r - 4 * k, (r + 4 * k) * 2, (r + 4 * k) * 2, r + 4 * k, Theme.White.Solid, 2 * k);
            Draw.Round(x - r, y - r, r * 2, r * 2, r, r, r, r, a.Solid, b.Solid, c.Solid, d.Solid);
            Draw.Rim(x - r, y - r, r * 2, r * 2, r, 0.9f);
        }

        public static void Field(string key, float x, float y, float w, float h, string hint)
        {
            bool on = TypingField == key;
            if (Click(x, y, w, h) && !on) { TypingField = key; TypingText = ""; TypingDone = false; TypingActive = true; }
            Draw.Round(x, y, w, h, h / 2f, Theme.Night.A(110));
            Draw.Rim(x, y, w, h, h / 2f, on ? 0.9f : 0.5f);
            if (on) Draw.Border(x, y, w, h, h / 2f, Theme.Accent(0.3f).Solid, 1.8f * k);
            string text = on ? TypingText : hint;
            Draw.TextMid(15, x + 18 * k, y + h / 2f, on ? Theme.White.Solid : Theme.Muted.Solid, Fit(15, text, w - 34 * k));
            if (on && Anim.Now % 1.0 < 0.55)
                Draw.Rect(x + 20 * k + Draw.TextWidth(15, text), y + h / 2f - 9 * k, 1.6f * k, 18 * k, Theme.White.Solid);
        }

        public static void Knob(float x, float y, Rgb color)
        {
            Draw.Disc(x, y, 9.5f * k, Theme.Black.A(120));
            Draw.Disc(x, y, 8.5f * k, Theme.White.Solid);
            Draw.Disc(x, y, 6f * k, color.Solid);
        }
    }
}
