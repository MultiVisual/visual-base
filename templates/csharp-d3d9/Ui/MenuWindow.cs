using System;

namespace VisualBase
{
    /// <summary>Full 860x640 Liquid Glass settings menu (Visual, Colors, Style, Configs tabs).</summary>
    static class MenuWindow
    {
        const float Width = 860f, Height = 640f, Side = 234f, Header = 100f;
        public static bool Open = true;
        public static int ActiveTab;
        static float winX = -1f, winY, k, dragX, dragY, appear = 1f, shown = 1f, zoom = 1f;
        static bool dragging;
        static int partAt, second, configFrom;
        static string sureDelete, overWrite;
        static readonly Random dice = new Random();

        static readonly string[] Tabs = { "Визуал", "Цвета", "Стиль меню", "Конфиги" };
        static readonly string[] About =
        {
            "Панели HUD, прицел, атмосфера и снег",
            "15 готовых палитр, свой HSV-градиент и части интерфейса",
            "Стекло, скругление, фон окна, анимация и курсор",
            "Сохраняй наборы настроек и делись файлами"
        };
        static readonly char[] TabIcons = { Icons.Eye, Icons.Drop, Icons.Star, Icons.Folder };

        static readonly string[] LookNames = { "Стекло", "Ночь", "Неон", "Минимал", "Воздух" };
        static readonly string[] LookKeys = { "menu_tint", "menu_dark", "menu_round", "menu_bend", "menu_light", "menu_glow", "menu_back", "menu_shade", "menu_edge" };
        static readonly int[][] Looks =
        {
            new[] { 50, 50, 100, 50, 50, 50, 1, 0,  0 },
            new[] { 20, 95, 80,  30, 30, 25, 1, 35, 0 },
            new[] { 85, 72, 55,  50, 40, 100, 4, 25, 1 },
            new[] { 0,  85, 25,  0,  10, 0,  0, 0,  0 },
            new[] { 70, 14, 100, 100, 100, 60, 2, 0, 0 }
        };

        public static void SetTab(int i)
        {
            ActiveTab = Math.Max(0, Math.Min(Tabs.Length - 1, i));
            appear = 1f;
            if (ActiveTab == 3) Profiles.Scan();
        }

        public static void Paint(bool drawCursor)
        {
            shown += ((Open ? 1f : 0f) - shown) * Math.Min(1f, Anim.Dt * 13f);
            if (!Open && shown < 0.02f) { shown = 0f; return; }
            if (Open && shown > 0.995f) shown = 1f;

            k = Draw.S;
            float w = Width * k, h = Height * k;
            if (winX < 0f) { winX = (Draw.ScreenWidth - w) / 2f; winY = (Draw.ScreenHeight - h) / 2f; }

            if (Widgets.Active != "menu_size") zoom = Anim.Smooth("menu size", Config.Get("menu_size") / 100f, 12f);
            Theme.Use("menu");
            Draw.Rounding = Theme.Rounding;

            float rawX = Widgets.Mx, rawY = Widgets.My;
            float padX = w * (zoom - 1f) / 2f, padY = h * (zoom - 1f) / 2f;
            Widgets.Mx = winX + w / 2f + (rawX - winX - w / 2f) / zoom;
            Widgets.My = winY + h / 2f + (rawY - winY - h / 2f) / zoom;
            Widgets.MenuOpen = Open;

            if (Widgets.Click(winX + w - 64 * k, winY + 22 * k, 42 * k, 42 * k)) { Open = false; Widgets.Clicked = false; }
            else if (Widgets.Click(winX, winY, w, 92 * k)) { dragging = true; dragX = rawX - winX; dragY = rawY - winY; }
            if (!Widgets.Down) { dragging = false; Widgets.Active = null; }
            if (dragging)
            {
                winX = Math.Max(padX, Math.Min(Draw.ScreenWidth - w - padX, rawX - dragX));
                winY = Math.Max(padY, Math.Min(Draw.ScreenHeight - h - padY, rawY - dragY));
                Widgets.Mx = winX + w / 2f + (rawX - winX - w / 2f) / zoom;
                Widgets.My = winY + h / 2f + (rawY - winY - h / 2f) / zoom;
            }

            float x = (float)Math.Round(winX), y = (float)Math.Round(winY);
            int show = Config.Get("menu_show");
            Draw.Alpha = shown;
            if (Config.Get("menu_shade") > 0) Draw.Rect(0, 0, Draw.ScreenWidth, Draw.ScreenHeight, Theme.Black.A(Config.Get("menu_shade") * 2.55f));
            if (show == 1) y += (1f - shown) * 90 * k;
            else if (show == 2) x -= (1f - shown) * 120 * k;
            Draw.Zoom = zoom * (show == 0 ? 0.94f + 0.06f * shown : 1f);
            Draw.ZoomX = x + w / 2f;
            Draw.ZoomY = y + h / 2f;

            PaintChrome(x, y, w, h);
            PaintSidebar(x, y, h);

            appear += (1f - appear) * Math.Min(1f, Anim.Dt * 11f);
            float cx = x + Side * k, cy = y + Header * k, cw = w - (Side + 22) * k;
            Draw.TextMid(Draw.Bold + 34, cx + 4 * k, y + 43 * k, Theme.White.Solid, Tabs[ActiveTab]);
            Draw.TextMid(15, cx + 6 * k, y + 72 * k, Theme.White.A(215), About[ActiveTab]);
            Draw.Alpha = shown * appear;
            cy += (1f - appear) * 16 * k;

            switch (ActiveTab)
            {
                case 0: TabVisual(cx, cy, cw); break;
                case 1: TabColors(cx, cy, cw); break;
                case 2: TabStyle(cx, cy, cw); break;
                default: TabConfigs(cx, cy, cw); break;
            }

            Draw.Alpha = shown;
            Draw.Zoom = 1f;
            Draw.Rounding = 1f;
            Widgets.Mx = rawX; Widgets.My = rawY;
            if (drawCursor && Open) PaintCursor();
            Draw.Alpha = 1f;
            Theme.Use(null);
        }

        static void PaintChrome(float x, float y, float w, float h)
        {
            float r = 44 * k;
            Draw.Shadow(x, y, w, h, r, 60 * k, 22 * k, Theme.Black.A(120));
            if (Config.On("menu_edge")) Draw.Halo(x, y, w, h, r, 46 * k, Theme.Accent(0.5f).A((90 + 20 * (float)Math.Sin(Anim.Now * 2)) * Math.Max(0.4f, Theme.Shine)));
            Draw.Glass(x, y, w, h, r, 34 * k * Theme.Bend);
            float d = Theme.Dark;
            Draw.Round(x, y, w, h, r, r, r, r,
                Theme.Mixed(0, 0.34f).A(112 * d), Theme.Mixed(1, 0.12f).A(124 * d),
                Theme.Mixed(1, 0.42f).A(128 * d), Theme.Night.A(136 * d));
            PaintBackdrop(x, y, w, h);
            Draw.Rim(x, y, w, h, r, 1f);
            if (Config.On("menu_edge")) Draw.Border(x, y, w, h, r, Theme.Accent(0.5f + 0.5f * (float)Math.Sin(Anim.Now)).Solid, 2.4f * k);
            if (Config.On("winter_menu")) Draw.SnowCap(x, y, w, Draw.Turn(r), 12f);

            float bx = x + w - 43 * k, by = y + 43 * k, b = 21 * k;
            float hot = Widgets.Hot("close", Widgets.Over(bx - b, by - b, b * 2, b * 2));
            Draw.Round(bx - b, by - b, b * 2, b * 2, b, Theme.White.A(26 + 40 * hot));
            Draw.Rim(bx - b, by - b, b * 2, b * 2, b, 0.6f + 0.4f * hot);
            Draw.IconAt(16, bx, by, Theme.White.A(215 + 40 * hot), Icons.Close);
        }

        static void PaintSidebar(float x, float y, float h)
        {
            float px = x + 12 * k, py = y + 12 * k, w = 200 * k, ph = h - 24 * k, r = 33 * k;
            Draw.RoundV(px, py, w, ph, r, Theme.White.A(24), Theme.White.A(10));
            Draw.Rim(px, py, w, ph, r, 0.5f);

            Draw.Glow(px + 46 * k, py + 44 * k, 44 * k, Theme.Accent(0.4f).A(60));
            Draw.Logo(px + 46 * k, py + (45 + 1.5f * (float)Math.Sin(Anim.Now * 1.6)) * k, 80 * k, 1f);
            Draw.TextMid(Draw.Bold + 22, px + 92 * k, py + 34 * k, Theme.White.Solid, Brand.ShortName);
            Draw.TextMid(15, px + 92 * k, py + 58 * k, Rgb.Mix(Theme.Accent(0), Theme.White, 0.35f).Solid, Brand.Tag);

            float top = y + 112 * k, step = 55 * k, tx = px + 12 * k, tw = w - 24 * k, th = 46 * k;
            float place = Anim.Smooth("tab", ActiveTab, 14f);
            Widgets.Candy(tx, top + place * step, tw, th, th / 2f, 1f);
            for (int i = 0; i < Tabs.Length; i++)
            {
                float ty = top + i * step;
                if (Widgets.Click(tx, ty, tw, th) && ActiveTab != i)
                {
                    ActiveTab = i; appear = 0f; Widgets.TypingField = null; sureDelete = overWrite = null;
                    if (i == 3) Profiles.Scan();
                }
                bool on = ActiveTab == i;
                float hot = Widgets.Hot("tab" + i, !on && Widgets.Over(tx, ty, tw, th));
                if (hot > 0.01f) Draw.Round(tx, ty, tw, th, th / 2f, Theme.White.A(34 * hot));
                uint c = on ? Theme.Ink.Solid : Rgb.Mix(Theme.Muted, Theme.White, hot).Solid;
                Draw.IconAt(16, tx + 25 * k, ty + th / 2f, c, TabIcons[i]);
                Draw.TextMid(on ? Draw.Bold + 15 : 15, tx + 47 * k, ty + th / 2f, c, Tabs[i]);
            }

            float sx = px + w / 2f - 18 * k * 4, sy = y + h - 38 * k;
            int chosen = Math.Max(0, Math.Min(Theme.Own, Config.Get("palette")));
            string name = "Цвет: " + Theme.Palettes[chosen].Name;
            float more = Widgets.Hot("all colors", Widgets.Over(px, sy - 42 * k, w, 24 * k));
            if (Widgets.Click(px, sy - 42 * k, w, 24 * k) && ActiveTab != 1) { ActiveTab = 1; appear = 0f; }
            Draw.TextCenter(14, px + w / 2f, sy - 28 * k, Rgb.Mix(Theme.Muted, Theme.White, more).Solid, name);
            for (int q = 0; q < 5; q++, sx += 36 * k)
            {
                int i = q == 4 ? Theme.Own : q;
                Palette p = q == 4 ? OwnMain : Theme.Palettes[i];
                bool over = Widgets.Over(sx - 16 * k, sy - 16 * k, 32 * k, 32 * k);
                if (Widgets.Click(sx - 16 * k, sy - 16 * k, 32 * k, 32 * k)) Config.Set("palette", i);
                Widgets.Swatch(p, sx, sy, 11 * k, chosen == i, Widgets.Hot("pal" + i, over));
            }
        }

        // ---- Tabs ----
        static void TabVisual(float x, float y, float w)
        {
            float gap = 10 * k, half = (w - gap) / 2f;
            Widgets.Card(x, y, half, 118 * k);
            Widgets.Toggle("water", "Ватермарка и FPS", "Панель в углу экрана", x, y, half);
            Widgets.Toggle("info", "Часы HUD", "Текущее время в углу", x, y + 58 * k, half);

            Widgets.Card(x + half + gap, y, half, 118 * k);
            Widgets.Toggle("snow", "Снегопад", "Атмосферные снежинки", x + half + gap, y, half);
            Widgets.Slider("snow_amount", "Количество", 5, 120, Config.Get("snow_amount").ToString(), "snow", x + half + gap + 20 * k, y + 62 * k, half - 40 * k);

            float by = y + 128 * k;
            Widgets.Card(x, by, w, 268 * k);
            Widgets.Toggle("cross", "Свой прицел", "8 форм, настраиваемый размер и обводка", x, by, w);
            float tw = (w - 40 * k - 10 * k * 3) / 4f, th = 68 * k;
            for (int i = 0; i < 8; i++)
            {
                float tx = x + 20 * k + (i % 4) * (tw + 10 * k), ty = by + 58 * k + (i / 4) * (th + 8 * k);
                Widgets.Tile("cross_shape", i, tx, ty, tw, th);
                HudPanels.Crosshair((float)Math.Round(tx + tw / 2f), (float)Math.Round(ty + 25 * k), i, 8, 2f);
                Widgets.TileLabel("cross_shape", i, HudPanels.CrossShapes[i], tx, ty, tw, th);
            }
            float sw = (w - 88 * k) / 3f, sy = by + 212 * k;
            Widgets.Slider("cross_size", "Размер", 4, 24, Config.Get("cross_size") + " px", "cross", x + 20 * k, sy, sw);
            Widgets.Slider("cross_width", "Толщина", 1, 5, Config.Get("cross_width") + " px", "cross", x + 44 * k + sw, sy, sw);
            Widgets.Slider("cross_gap", "Просвет", 0, 150, Config.Get("cross_gap") + "%", "cross", x + 68 * k + sw * 2, sy, sw);

            by += 278 * k;
            Widgets.Card(x, by, w, 120 * k);
            float hw = (w - 64 * k) / 2f;
            Widgets.Toggle("vignette", "Тёмные края", "Виньетка по периметру", x, by, half);
            Widgets.Toggle("tint", "Оттенок темы", "Подкраска экрана", x + half + gap, by, half);
            Widgets.Slider("vignette_power", "Сила виньетки", 10, 100, Config.Get("vignette_power") + "%", "vignette", x + 20 * k, by + 62 * k, hw);
            Widgets.Slider("tint_power", "Сила оттенка", 3, 35, Config.Get("tint_power") + "%", "tint", x + 44 * k + hw, by + 62 * k, hw);
        }

        static Palette OwnMain { get { return new Palette { From = Theme.Color("main1"), To = Theme.Color("main2") }; } }

        static void SetColor(string key, int h, int s, int v)
        {
            Config.Set("c_" + key + "_h", Config.Limit("c_" + key + "_h", h));
            Config.Set("c_" + key + "_s", Config.Limit("c_" + key + "_s", s));
            Config.Set("c_" + key + "_v", Config.Limit("c_" + key + "_v", v));
        }

        static void MakeOwn(string part)
        {
            bool main = part == "main";
            if (main ? Config.Get("palette") == Theme.Own : Config.Get("c_" + part) == 1) return;
            string was = Theme.Use(main ? null : part);
            Rgb a = Theme.Current.Rainbow ? Theme.Hue(0) : Theme.Current.From;
            Rgb b = Theme.Current.Rainbow ? Theme.Hue(0.5) : Theme.Current.To;
            Theme.Use(was);
            int h, s, v;
            Theme.ToHsv(a, out h, out s, out v); SetColor(part + "1", h, s, v);
            Theme.ToHsv(b, out h, out s, out v); SetColor(part + "2", h, s, v);
            if (main) Config.Set("palette", Theme.Own); else Config.Set("c_" + part, 1);
        }

        static void TabColors(float x, float y, float w)
        {
            Widgets.Card(x, y, w, 172 * k);
            Draw.TextMid(Draw.Bold + 17, x + 20 * k, y + 25 * k, Theme.Text.Solid, "Готовые темы");
            float bw = 122 * k, bh = 32 * k;
            if (Widgets.Press("colors dice", Icons.Magic, "Случайно", x + w - 14 * k - bw * 2 - 8 * k, y + 10 * k, bw, bh, true))
            {
                int h = dice.Next(360), turn = dice.Next(3) == 0 ? 150 + dice.Next(60) : (dice.Next(2) * 2 - 1) * (25 + dice.Next(50));
                SetColor("main1", h, 45 + dice.Next(45), 100);
                SetColor("main2", (h + turn + 360) % 360, 70 + dice.Next(30), 88 + dice.Next(13));
                Config.Set("palette", Theme.Own);
            }
            if (Widgets.Press("colors reset", Icons.Undo, "Сбросить", x + w - 14 * k - bw, y + 10 * k, bw, bh, false))
            {
                Config.Set("palette", 0);
                foreach (string p in Theme.Parts) if (p != "main") Config.Set("c_" + p, 0);
                Config.Set("theme_move", 0); Config.Set("theme_speed", 100);
            }
            float cell = (w - 28 * k) / 8f;
            for (int i = 0; i < Theme.Palettes.Length; i++)
            {
                float cx = x + 14 * k + cell * (i % 8 + 0.5f), cy = y + (68 + i / 8 * 60) * k;
                bool over = Widgets.Over(cx - cell / 2f, cy - 20 * k, cell, 56 * k), on = Config.Get("palette") == i;
                if (Widgets.Click(cx - cell / 2f, cy - 20 * k, cell, 56 * k)) Config.Set("palette", i);
                Widgets.Swatch(i == Theme.Own ? OwnMain : Theme.Palettes[i], cx, cy, 13 * k, on, Widgets.Hot("theme" + i, over));
                Draw.TextCenter(14, cx, cy + 28 * k, on ? Theme.White.Solid : Theme.Muted.Solid, Theme.Palettes[i].Name);
            }

            float by = y + 182 * k, left = 250 * k;
            Widgets.Card(x, by, w, 336 * k);
            float ph = 42 * k, gap = 8 * k;
            for (int i = 0; i < Theme.Parts.Length; i++)
            {
                float px = x + 18 * k, py = by + 18 * k + i * (ph + gap);
                if (Widgets.Click(px, py, left, ph)) { partAt = i; Widgets.TypingField = null; }
                float on = Anim.Smooth("part" + i, partAt == i ? 1f : 0f, 14f);
                float hot = Widgets.Hot("part" + i, Widgets.Over(px, py, left, ph)), r = 14 * k;
                string was = Theme.Use(i == 0 ? null : Theme.Parts[i]);
                Palette now = Theme.Current; bool personal = Theme.Personal; Theme.Use(was);
                Draw.Round(px, py, left, ph, r, Theme.White.A(20 + 22 * hot + 26 * on));
                Draw.Rim(px, py, left, ph, r, 0.35f + 0.3f * on);
                if (on > 0.01f) Draw.Border(px, py, left, ph, r, Theme.White.A(220 * on), 1.6f * k);
                Widgets.Swatch(now, px + 20 * k, py + ph / 2f, (personal || i == 0 ? 7.5f : 5f) * k, false, 0f);
                Draw.TextMid(15, px + 38 * k, py + ph / 2f, Rgb.Mix(Theme.Muted, Theme.White, on).Solid, Theme.PartNames[i]);
            }
            PaintPicker(Theme.Parts[partAt], x + 18 * k + left + 20 * k, by + 18 * k, w - left - 56 * k);
            float ly = by + 274 * k;
            Draw.TextMid(14, x + 20 * k, ly + 4 * k, Theme.Muted.Solid, "Движение цвета");
            Widgets.Pick("theme_move", new[] { "Стоит", "Перелив", "Дышит" }, x + 18 * k, ly + 18 * k, left, 32 * k);
            Widgets.Slider("theme_speed", "Скорость", 0, 300, Config.Get("theme_speed") + "%", null, x + 38 * k + left, ly + 2 * k, w - left - 56 * k);
        }

        static void PaintPicker(string part, float x, float y, float w)
        {
            bool main = part == "main";
            float h = 32 * k;
            if (!main) Widgets.Pick("c_" + part, new[] { "Как тема", "Свой", "Радуга" }, x, y, w, h);
            else
            {
                Draw.TextMid(15, x, y + 8 * k, Theme.White.Solid, "Красит весь клиент сразу");
                Draw.TextMid(14, x, y + 25 * k, Theme.Muted.Solid, "Тяни точку на квадрате");
            }
            string key = part + (second + 1), id = "c_" + key;
            float qy = y + 42 * k, qh = 104 * k, hy = qy + qh + 12 * k, hh = 14 * k;
            if (Widgets.Click(x, qy, w, qh)) { Widgets.Active = "shade"; Widgets.TypingField = null; }
            if (Widgets.Click(x, hy - 5 * k, w, hh + 10 * k)) { Widgets.Active = "hue"; Widgets.TypingField = null; }
            float px = Math.Max(0f, Math.Min(1f, (Widgets.Mx - x) / w)), py = Math.Max(0f, Math.Min(1f, (Widgets.My - qy) / qh));
            if (Widgets.Active == "shade" || Widgets.Active == "hue") MakeOwn(part);
            if (Widgets.Active == "shade") { Config.Set(id + "_s", (int)Math.Round(px * 100)); Config.Set(id + "_v", Config.Limit(id + "_v", (int)Math.Round(100 - 100 * py))); }
            if (Widgets.Active == "hue") Config.Set(id + "_h", (int)Math.Round(px * 360));

            bool own = main ? Config.Get("palette") == Theme.Own : Config.Get("c_" + part) == 1;
            string was = Theme.Use(main ? null : part); Palette seen = Theme.Current; Theme.Use(was);
            Rgb[] pair = { seen.Rainbow ? Theme.Hue(0) : seen.From, seen.Rainbow ? Theme.Hue(0.5) : seen.To };
            int hue = Config.Get(id + "_h"), s = Config.Get(id + "_s"), v = Config.Get(id + "_v");
            if (!own) Theme.ToHsv(pair[second], out hue, out s, out v);

            uint white = Theme.White.Solid, pure = Theme.FromHsv(hue, 100, 100).Solid, none = Theme.Black.A(0), black = Theme.Black.Solid;
            Draw.Gradient(x, qy, w, qh, white, pure, pure, white);
            Draw.Gradient(x, qy, w, qh, none, none, black, black);
            Draw.Border(x, qy, w, qh, 2 * k, Theme.White.A(90), 1.4f * k);
            for (int i = 0; i < 24; i++)
            {
                uint a = Theme.FromHsv(i * 15, 100, 100).Solid, b = Theme.FromHsv(i * 15 + 15, 100, 100).Solid;
                Draw.Gradient(x + w * i / 24f, hy, w / 24f, hh, a, b, b, a);
            }
            Draw.Border(x, hy, w, hh, 2 * k, Theme.White.A(90), 1.4f * k);
            Widgets.Knob(x + w * s / 100f, qy + qh * (100 - v) / 100f, pair[second]);
            Widgets.Knob(x + w * hue / 360f, hy + hh / 2f, Theme.FromHsv(hue, 100, 100));

            float cy = hy + hh + 14 * k, cw = (w - 12 * k) * 0.29f, ch = 34 * k;
            for (int i = 0; i < 2; i++)
            {
                float cx = x + i * (cw + 6 * k), on = Anim.Smooth("second" + i, second == i ? 1f : 0f, 14f);
                if (Widgets.Click(cx, cy, cw, ch)) { second = i; Widgets.TypingField = null; }
                Draw.Round(cx, cy, cw, ch, 12 * k, pair[i].Solid);
                Draw.Rim(cx, cy, cw, ch, 12 * k, 0.6f);
                if (on > 0.01f) Draw.Border(cx - 2 * k, cy - 2 * k, cw + 4 * k, ch + 4 * k, 14 * k, Theme.White.A(255 * on), 2 * k);
            }
            float tx = x + (cw + 6 * k) * 2, tw = x + w - tx;
            string hex = "#" + (pair[second].Solid & 0xFFFFFFu).ToString("X6");
            if (Widgets.TypingField == "hex" && Widgets.TypingDone)
            {
                Rgb parsed;
                if (ParseHex(Widgets.TypingText, out parsed))
                {
                    int ah, bs, cv;
                    MakeOwn(part);
                    Theme.ToHsv(parsed, out ah, out bs, out cv);
                    SetColor(key, ah, bs, cv);
                }
                Widgets.TypingField = null; Widgets.TypingDone = false;
            }
            Widgets.Field("hex", tx, cy, tw, ch, hex);
        }

        static bool ParseHex(string text, out Rgb color)
        {
            uint c;
            text = (text ?? "").Trim().TrimStart('#');
            color = Theme.White;
            if (text.Length == 3) text = "" + text[0] + text[0] + text[1] + text[1] + text[2] + text[2];
            if (text.Length != 6 || !uint.TryParse(text, System.Globalization.NumberStyles.AllowHexSpecifier, null, out c)) return false;
            color = new Rgb(c >> 16, (c >> 8) & 255, c & 255);
            return true;
        }

        static bool Wears(int look)
        {
            for (int i = 0; i < LookKeys.Length; i++) if (Config.Get(LookKeys[i]) != Looks[look][i]) return false;
            return true;
        }

        static void TabStyle(float x, float y, float w)
        {
            float pad = 20 * k, gap = 10 * k, full = w - pad * 2, sw = (w - 64 * k) / 2f, rx = x + 44 * k + sw;
            Widgets.Card(x, y, w, 84 * k);
            Draw.TextMid(14, x + pad, y + 19 * k, Theme.Muted.Solid, "Готовый стиль меню и панелей");
            float one = (full - 8 * k * 4) / 5f;
            for (int i = 0; i < Looks.Length; i++)
            {
                float bx = x + pad + i * (one + 8 * k), ty = y + 36 * k, h = 36 * k;
                if (Widgets.Click(bx, ty, one, h)) for (int n = 0; n < LookKeys.Length; n++) Config.Set(LookKeys[n], Looks[i][n]);
                float on = Anim.Smooth("look" + i, Wears(i) ? 1f : 0f, 14f), hot = Widgets.Hot("look" + i, Widgets.Over(bx, ty, one, h));
                Draw.Round(bx, ty, one, h, h / 2f, Theme.White.A(26 + 22 * hot));
                Draw.Rim(bx, ty, one, h, h / 2f, 0.4f);
                Widgets.Candy(bx, ty, one, h, h / 2f, on);
                Draw.TextCenter(Draw.Bold + 15, bx + one / 2f, ty + h / 2f, Rgb.Mix(Theme.Text, Theme.Ink, on).Solid, LookNames[i]);
            }

            float by = y + 84 * k + gap;
            Widgets.Card(x, by, w, 164 * k);
            string[] keys = { "menu_tint", "menu_dark", "menu_round", "menu_bend", "menu_light", "menu_glow" };
            string[] names = { "Подкраска", "Плотность", "Скругление", "Изгиб стекла", "Блик по краю", "Свечение" };
            for (int i = 0; i < 6; i++)
                Widgets.Slider(keys[i], names[i], 0, 100, Config.Get(keys[i]) + "%", null, i % 2 == 0 ? x + pad : rx, by + (10 + i / 2 * 50) * k, sw);

            by += 164 * k + gap;
            Widgets.Card(x, by, w, 124 * k);
            Draw.TextMid(14, x + pad, by + 18 * k, Theme.Muted.Solid, "Фон меню");
            Widgets.Pick("menu_back", new[] { "Пусто", "Звёзды", "Пузыри", "Волны", "Сетка" }, x + pad, by + 32 * k, full, 32 * k);
            Widgets.Slider("menu_shade", "Затемнить фон", 0, 80, Config.Get("menu_shade") + "%", null, x + pad, by + 70 * k, sw);
            Widgets.Slider("menu_size", "Размер меню", 80, 125, Config.Get("menu_size") + "%", null, rx, by + 70 * k, sw);

            by += 124 * k + gap;
            Widgets.Card(x, by, w, 124 * k);
            Draw.TextMid(14, x + pad, by + 18 * k, Theme.Muted.Solid, "Появление");
            Draw.TextMid(14, rx, by + 18 * k, Theme.Muted.Solid, "Курсор");
            Widgets.Pick("menu_show", new[] { "Плавно", "Снизу", "Сбоку" }, x + pad, by + 32 * k, sw, 32 * k);
            Widgets.Pick("cursor_kind", new[] { "Стрелка", "Точка", "Кольцо" }, rx, by + 32 * k, sw, 32 * k);
            Widgets.Toggle("menu_edge", "Светящаяся рамка", null, x, by + 64 * k, sw + 40 * k);
            Widgets.Toggle("winter_menu", "Снег на окне", null, rx - pad, by + 64 * k, sw + 40 * k);
        }

        static void TabConfigs(float x, float y, float w)
        {
            const int rows = 6;
            float rh = 50 * k, gap = 10 * k, bh = 42 * k;
            Widgets.Card(x, y, w, 100 * k);
            Draw.TextMid(Draw.Bold + 17, x + 20 * k, y + 23 * k, Theme.Text.Solid, "Сохранить то, что настроено сейчас");
            Widgets.Field("new", x + 20 * k, y + 44 * k, w - 220 * k, bh, "Нажми и напиши название");
            bool enter = Widgets.TypingField == "new" && Widgets.TypingDone;
            if (Widgets.Press("config save", Icons.Disk, "Сохранить", x + w - 190 * k, y + 44 * k, 170 * k, bh, true) || enter)
            {
                Profiles.Save(Widgets.TypingField == "new" ? Widgets.TypingText : "");
                Widgets.TypingField = null; Widgets.TypingDone = false;
            }

            float by = y + 110 * k;
            Widgets.Card(x, by, w, 24 * k + rows * rh);
            int count = Profiles.List.Count;
            configFrom = Math.Max(0, Math.Min(configFrom, count - rows));
            if (count == 0)
            {
                Draw.TextCenter(Draw.Bold + 17, x + w / 2f, by + 130 * k, Theme.Text.Solid, "Пока ничего не сохранено");
                Draw.TextCenter(14, x + w / 2f, by + 158 * k, Theme.Muted.Solid, "Настрой всё под себя, напиши название и нажми «Сохранить».");
                Draw.TextCenter(14, x + w / 2f, by + 182 * k, Theme.Muted.Solid, "Файл конфига можно отдать другу: он кладёт его в configs.");
            }
            for (int i = 0; i < Math.Min(rows, count - configFrom); i++)
            {
                string name = Profiles.List[configFrom + i];
                float ry = by + 12 * k + i * rh, h = rh - 6 * k, rx = x + 12 * k, rw = w - (count > rows ? 74 : 24) * k, my2 = ry + h / 2f, r = 16 * k;
                float bin = rx + rw - 24 * k, pen = bin - 38 * k, disk = pen - 38 * k, room = rw - 128 * k;
                if (Widgets.TypingField == "name " + name)
                {
                    Widgets.Field("name " + name, rx, ry, room, h, "");
                    if (Widgets.TypingDone)
                    {
                        string to = Widgets.TypingText;
                        Widgets.TypingField = null; Widgets.TypingDone = false;
                        Profiles.Rename(name, to);
                        break;
                    }
                }
                else
                {
                    bool mine = Profiles.Current == name;
                    if (Widgets.Click(rx, ry, room, h)) { Profiles.Load(name); sureDelete = overWrite = null; }
                    float on = Anim.Smooth("config" + i, mine ? 1f : 0f, 14f), hot = Widgets.Hot("config" + i, Widgets.Over(rx, ry, room, h));
                    Draw.Round(rx, ry, room, h, h / 2f, Theme.White.A(12 + 26 * hot));
                    Widgets.Candy(rx, ry, room, h, h / 2f, on);
                    uint c = Rgb.Mix(Theme.Text, Theme.Ink, on).Solid;
                    string state = sureDelete == name ? "Удалить? Ещё раз" : overWrite == name ? "Перезаписать? Ещё раз" : mine ? "Загружен" : hot > 0.5f ? "Загрузить" : "";
                    Draw.IconAt(16, rx + 24 * k, my2, c, Icons.Sliders);
                    Draw.TextMid(Draw.Bold + 15, rx + 46 * k, my2, c, Widgets.Fit(Draw.Bold + 15, name, room - 70 * k - Draw.TextWidth(14, state)));
                    Draw.TextMid(14, rx + room - 16 * k - Draw.TextWidth(14, state), my2,
                        sureDelete == name ? new Rgb(255, 120, 110).Solid : overWrite == name && !mine ? new Rgb(255, 206, 90).Solid : c, state);
                }
                Widgets.RoundButton("disk" + i, Icons.Disk, disk, my2, r, overWrite == name ? new Rgb(255, 176, 58) : Theme.White);
                Widgets.RoundButton("pen" + i, Icons.Pen, pen, my2, r, Theme.White);
                Widgets.RoundButton("bin" + i, Icons.Bin, bin, my2, r, sureDelete == name ? new Rgb(255, 60, 60) : Theme.White);
                if (Widgets.Click(disk - r, my2 - r, r * 2, r * 2))
                {
                    sureDelete = null;
                    if (overWrite != name) overWrite = name;
                    else { overWrite = null; Profiles.Save(name); break; }
                }
                if (Widgets.Click(pen - r, my2 - r, r * 2, r * 2)) { sureDelete = overWrite = null; Widgets.TypingField = "name " + name; Widgets.TypingText = name; Widgets.TypingDone = false; }
                if (Widgets.Click(bin - r, my2 - r, r * 2, r * 2))
                {
                    overWrite = null;
                    if (sureDelete != name) sureDelete = name;
                    else { sureDelete = null; Profiles.Delete(name); break; }
                }
            }
            by += 34 * k + rows * rh;
            float bw = (w - gap * 2) / 3f;
            if (Widgets.Press("config folder", Icons.Folder, "Открыть папку", x, by, bw, bh, false)) Profiles.OpenFolder();
            if (Widgets.Press("config scan", Icons.Again, "Обновить", x + bw + gap, by, bw, bh, false)) { Profiles.Note = null; Profiles.Scan(); }
            if (Profiles.Note != null) Draw.TextMid(14, x + (bw + gap) * 2 + 6 * k, by + bh / 2f, Theme.Accent(0.2f).Solid, Widgets.Fit(14, Profiles.Note, bw - 10 * k));
        }

        // ---- Animated window backdrop ----
        static float Seed(int i, int n) { double v = Math.Sin(i * 127.1 + n * 311.7) * 43758.5453; return (float)(v - Math.Floor(v)); }

        static void PaintBackdrop(float x, float y, float w, float h)
        {
            int kind = Config.Get("menu_back");
            double t = Anim.Now;
            float edge = 16 * k;
            if (kind == 1)
                for (int i = 0; i < 65; i++)
                {
                    float px = x + edge + (w - edge * 2) * Seed(i, 1), py = y + edge + (h - edge * 2) * Seed(i, 2);
                    float on = 0.5f + 0.5f * (float)Math.Sin(t * (0.6 + Seed(i, 3) * 1.6) + i);
                    float r = (0.8f + 1.4f * Seed(i, 4)) * k;
                    Rgb c = Rgb.Mix(Theme.White, Theme.Accent(Seed(i, 5)), 0.45f);
                    if (i % 5 == 0) Draw.Glow(px, py, r * 5, c.A(70 * on));
                    Draw.Disc(px, py, r, c.A(40 + 170 * on));
                }
            else if (kind == 2)
                for (int i = 0; i < 20; i++)
                {
                    float r = (7 + 20 * Seed(i, 1)) * k;
                    float life = (float)((t * (0.03 + 0.05 * Seed(i, 2)) + Seed(i, 3)) % 1);
                    float fade = Math.Min(1f, Math.Min(life, 1f - life) * 6f);
                    float px = x + r + edge + (w - (r + edge) * 2) * Math.Max(0f, Math.Min(1f, Seed(i, 4) + 0.02f * (float)Math.Sin(t + i)));
                    float py = y + h - r - edge - (h - (r + edge) * 2) * life;
                    Draw.Disc(px, py, r, Theme.Accent(Seed(i, 5)).A(34 * fade));
                    Draw.Circle(px, py, r, Rgb.Mix(Theme.Accent(Seed(i, 5)), Theme.White, 0.4f).A(90 * fade), 1.2f * k);
                    Draw.Disc(px - r * 0.35f, py - r * 0.4f, r * 0.14f, Theme.White.A(120 * fade));
                }
            else if (kind == 3)
                for (int n = 0; n < 3; n++)
                {
                    float from = x + 3 * k, one = (w - 6 * k) / 36f, low = y + h - Draw.Turn(44 * k);
                    for (int i = 0; i < 36; i++)
                    {
                        float a = low - (70 + n * 34 + 20 * (float)Math.Sin(i * 0.23 + t * (0.7 + n * 0.25) + n * 2)) * k;
                        float b = low - (70 + n * 34 + 20 * (float)Math.Sin((i + 1) * 0.23 + t * (0.7 + n * 0.25) + n * 2)) * k;
                        uint c = Theme.Accent(n / 2f).A(62 - n * 12), d = Theme.Accent(n / 2f).A(0);
                        Draw.Quad(from + i * one, a, c, from + (i + 1) * one, b, c, from + (i + 1) * one, low, d, from + i * one, low, d);
                        Draw.Line(from + i * one, a, from + (i + 1) * one, b, Theme.Accent(n / 2f).A(120), 1.4f * k);
                    }
                }
            else if (kind == 4)
            {
                float step = 40 * k, run = (float)(t * 9 % 40) * k, inset = Math.Max(edge, Draw.Turn(44 * k) * 0.3f);
                for (float px = x + inset + run; px < x + w - inset; px += step) Draw.Line(px, y + inset, px, y + h - inset, Theme.Accent((px - x) / w).A(46), k);
                for (float py = y + inset + run; py < y + h - inset; py += step) Draw.Line(x + inset, py, x + w - inset, py, Theme.Accent((py - y) / h).A(46), k);
            }
        }

        static void PaintCursor()
        {
            float mx = Widgets.Mx, my = Widgets.My;
            if (mx < 0 || my < 0 || mx > Draw.ScreenWidth || my > Draw.ScreenHeight) return;
            int kind = Config.Get("cursor_kind");
            if (kind == 1)
            {
                Draw.Glow(mx, my, 20 * k, Theme.Accent(0.5f).A(130));
                Draw.Disc(mx, my, 6.5f * k, Theme.Night.A(200));
                Draw.Disc(mx, my, 5f * k, Theme.White.Solid);
                return;
            }
            if (kind == 2)
            {
                float r = (Widgets.Down ? 8 : 12) * k;
                Draw.Circle(mx, my, r, Theme.Accent(0.5f).Solid, 2 * k);
                Draw.Disc(mx, my, 2.5f * k, Theme.White.Solid);
                return;
            }
            Draw.Glow(mx + 2 * k, my + 2 * k, 16 * k, Theme.Accent(0.5f).A(100));
            Draw.Triangle(mx, my, Theme.White.Solid, mx, my + 20 * k, Theme.White.Solid, mx + 14.5f * k, my + 14.5f * k, Theme.White.Solid);
            Draw.Line(mx, my, mx, my + 20 * k, Theme.Night.Solid, 1.5f * k);
            Draw.Line(mx, my + 20 * k, mx + 14.5f * k, my + 14.5f * k, Theme.Night.Solid, 1.5f * k);
            Draw.Line(mx + 14.5f * k, my + 14.5f * k, mx, my, Theme.Night.Solid, 1.5f * k);
        }
    }
}
