using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VisualBase
{
    /// <summary>Pluggable game adapter interface for attaching/detaching a visual mod.</summary>
    interface IGameBridge
    {
        int FindGame();
        bool IsConnected(int pid);
        void Connect(int pid);
        void Disconnect(int pid);
    }

    sealed class DemoBridge : IGameBridge
    {
        public int FindGame() { return 0; }
        public bool IsConnected(int pid) { return false; }
        public void Connect(int pid) { }
        public void Disconnect(int pid) { }
    }

    static class Shape
    {
        public static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(r * 2f, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Rim(Graphics g, float x, float y, float w, float h, float r, int power)
        {
            using (var path = Round(x + 0.5f, y + 0.5f, w - 1f, h - 1f, r))
            using (var brush = new LinearGradientBrush(new RectangleF(x - 1, y - 1, w + 2, h + 2), Color.White, Color.White, 55f))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Color.FromArgb(power, 255, 255, 255), Color.FromArgb(power / 6, 255, 255, 255), Color.FromArgb(power / 8, 255, 255, 255), Color.FromArgb(power / 2, 255, 255, 255) },
                    Positions = new[] { 0f, 0.4f, 0.7f, 1f }
                };
                using (var pen = new Pen(brush, 1.3f)) g.DrawPath(pen, path);
            }
        }
    }

    class GlassButton : Button
    {
        public Color From, To, Ink;
        public Action<Graphics> Under;
        bool hot, pressed;

        public GlassButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            g.TranslateTransform(-Left, -Top);
            if (Under != null) Under(g);
            g.Restore(state);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float inset = pressed && Enabled ? 2f : 0f, w = Width - inset * 2f, h = Height - inset * 2f, r = h / 2f;
            Color a = Enabled ? From : Color.FromArgb(34, 255, 255, 255), b = Enabled ? To : a;
            using (var path = Shape.Round(inset + 0.5f, inset + 0.5f, w - 1f, h - 1f, r))
            using (var brush = new LinearGradientBrush(new RectangleF(0, 0, Width, Height), a, b, 0f)) g.FillPath(brush, path);
            using (var path = Shape.Round(inset + 3f, inset + 2f, w - 6f, h * 0.48f, h * 0.24f))
            using (var brush = new LinearGradientBrush(new RectangleF(0, inset, Width, h * 0.5f + 2f), Color.FromArgb(hot && Enabled ? 120 : 76, 255, 255, 255), Color.FromArgb(6, 255, 255, 255), 90f))
                if (Enabled) g.FillPath(brush, path);
            Shape.Rim(g, inset, inset, w, h, r, Enabled ? 220 : 90);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Ink : Color.FromArgb(150, 152, 160),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Sunset-Glass WinForms launcher (460x424, DPI-aware, dark title bar).</summary>
    class LauncherForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        static readonly Color Back = Color.FromArgb(17, 18, 22), Ink = Color.FromArgb(250, 248, 244), Muted = Color.FromArgb(196, 198, 205);
        static readonly Color Sun = Color.FromArgb(255, 176, 58), Dusk = Color.FromArgb(255, 56, 124);

        readonly IGameBridge bridge;
        readonly float k;
        readonly Font big, normal, small;
        readonly Image logo;
        readonly GlassButton button = new GlassButton();
        readonly Timer timer = new Timer { Interval = 1000 };
        int game;
        bool connected, busy;
        string error;

        public LauncherForm(IGameBridge gameBridge)
        {
            bridge = gameBridge;
            using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
            big = MakeFont(30); normal = MakeFont(19); small = MakeFont(15);
            Text = Brand.Name;
            logo = Image.FromStream(typeof(LauncherForm).Assembly.GetManifestResourceStream("logo.png"));
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(P(460), P(424));
            BackColor = Back;
            DoubleBuffered = true;

            button.SetBounds(P(40), P(334), P(380), P(50));
            button.Under = Scenery;
            button.Font = normal;
            button.Click += OnButton;
            Controls.Add(button);

            timer.Tick += delegate { RefreshState(); };
            timer.Start();
            RefreshState();
        }

        int P(float v) { return (int)Math.Round(v * k); }

        Font MakeFont(float size)
        {
            var f = new Font("Bahnschrift", size * k, GraphicsUnit.Pixel);
            return f.Name == "Bahnschrift" ? f : new Font("Segoe UI", size * k, GraphicsUnit.Pixel);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int on = 1;
            DwmSetWindowAttribute(Handle, 20, ref on, 4);
        }

        void RefreshState()
        {
            if (busy) return;
            int pid = bridge.FindGame();
            if (pid != game) error = null;
            game = pid;
            connected = pid != 0 && bridge.IsConnected(pid);
            button.Enabled = true;
            button.Text = pid == 0 ? "Открыть предпросмотр меню" : connected ? "Отключить от игры" : "Подключить к игре";
            button.From = connected ? Color.FromArgb(56, 255, 255, 255) : Sun;
            button.To = connected ? button.From : Dusk;
            button.Ink = connected ? Ink : Color.FromArgb(38, 18, 14);
            Invalidate(true);
        }

        async void OnButton(object sender, EventArgs e)
        {
            if (game == 0)
            {
                D3D9PreviewHost.RunInteractive();
                return;
            }
            int pid = game; bool leave = connected;
            busy = true; error = null;
            button.Enabled = false;
            button.Text = leave ? "Отключаю…" : "Подключаю…";
            try { await Task.Run(delegate { if (leave) bridge.Disconnect(pid); else bridge.Connect(pid); }); }
            catch (Exception x) { error = x.Message; }
            busy = false;
            RefreshState();
        }

        void Scenery(Graphics g) { PaintScenery(g, ClientSize.Width, ClientSize.Height, k); }

        static void PaintScenery(Graphics g, int w, int h, float scale)
        {
            Func<float, int> sc = delegate(float v) { return (int)Math.Round(v * scale); };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(Back)) g.FillRectangle(brush, 0, 0, w, h);
            Light(g, w * 0.86f, h * 0.05f, w * 0.62f, Color.FromArgb(235, 255, 150, 48));
            Light(g, w * 0.08f, h * 0.30f, w * 0.52f, Color.FromArgb(200, 238, 44, 96));
            Light(g, w * 0.92f, h * 1.02f, w * 0.60f, Color.FromArgb(170, 240, 60, 72));
            Light(g, w * 0.30f, h * 1.10f, w * 0.40f, Color.FromArgb(120, 255, 170, 60));
            float x = sc(18), y = sc(156), cw = w - sc(36), ch = h - sc(174), r = sc(34);
            for (int i = 6; i > 0; i--)
                using (var path = Shape.Round(x - i, y - i + sc(3), cw + i * 2, ch + i * 2, r + i))
                using (var shade = new SolidBrush(Color.FromArgb(9, 0, 0, 0))) g.FillPath(shade, path);
            using (var path = Shape.Round(x, y, cw, ch, r))
            using (var glass = new LinearGradientBrush(new RectangleF(x, y, cw, ch), Color.FromArgb(158, 22, 22, 27), Color.FromArgb(188, 13, 14, 18), 90f)) g.FillPath(glass, path);
            Shape.Rim(g, x, y, cw, ch, r, 210);
        }

        static void Light(Graphics g, float x, float y, float r, Color color)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x - r, y - r, r * 2, r * 2);
                using (var brush = new PathGradientBrush(path) { CenterColor = color, SurroundColors = new[] { Color.FromArgb(0, color) } })
                {
                    brush.SetSigmaBellShape(1f);
                    g.FillPath(brush, path);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintAll(e.Graphics, ClientSize.Width, ClientSize.Height, k, logo, big, normal, small,
                game == 0 ? 0 : connected ? 2 : 1, error);
        }

        static void PaintAll(Graphics g, int w, int h, float scale, Image img, Font fBig, Font fNorm, Font fSmall, int state, string err)
        {
            Func<float, int> sc = delegate(float v) { return (int)Math.Round(v * scale); };
            PaintScenery(g, w, h, scale);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(img, sc(24), sc(8), sc(132) * img.Width / img.Height, sc(132));
            g.PixelOffsetMode = PixelOffsetMode.Default;

            TextRenderer.DrawText(g, Brand.Name, fBig, new Rectangle(sc(164), sc(40), sc(280), sc(44)), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Brand.Subtitle, fSmall, new Rectangle(sc(166), sc(82), sc(280), sc(24)), Color.FromArgb(255, 238, 226), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            Color dot = state == 0 ? Color.FromArgb(150, 152, 160) : state == 2 ? Color.FromArgb(150, 214, 110) : Sun;
            using (var brush = new SolidBrush(dot)) g.FillEllipse(brush, sc(42), sc(185), sc(11), sc(11));
            string title = state == 0 ? "База готова" : state == 2 ? "Визуалы в игре" : "Игра найдена";
            string hint = err ?? (state == 0
                ? "Подключи адаптер IGameBridge для своей игры или нажми кнопку ниже, чтобы открыть интерактивное меню Liquid Glass."
                : state == 2
                ? "Меню открывается в игре. Нажми кнопку ниже, чтобы чисто отключить визуалы."
                : "Дождись загрузки и нажми кнопку ниже для подключения.");
            TextRenderer.DrawText(g, title, fNorm, new Rectangle(sc(62), sc(178), sc(360), sc(28)), Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, hint, fSmall, new Rectangle(sc(42), sc(216), sc(376), sc(102)), err != null ? Color.FromArgb(255, 150, 130) : Muted, TextFormatFlags.WordBreak);
        }

        /// <summary>Headless PNG renderer for automated visual verification.</summary>
        public static void SaveStatePng(string outPath, int state)
        {
            const int w = 460, h = 424;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            using (var img = Image.FromStream(typeof(LauncherForm).Assembly.GetManifestResourceStream("logo.png")))
            using (var fBig = new Font("Bahnschrift", 30, GraphicsUnit.Pixel))
            using (var fNorm = new Font("Bahnschrift", 19, GraphicsUnit.Pixel))
            using (var fSmall = new Font("Bahnschrift", 15, GraphicsUnit.Pixel))
            {
                PaintAll(g, w, h, 1f, img, fBig, fNorm, fSmall, state, null);
                float bx = 40f, by = 334f, bw = 380f, bh = 50f, br = 25f;
                Color a = state == 2 ? Color.FromArgb(56, 255, 255, 255) : Sun;
                Color b = state == 2 ? a : Dusk;
                using (var path = Shape.Round(bx + 0.5f, by + 0.5f, bw - 1f, bh - 1f, br))
                using (var brush = new LinearGradientBrush(new RectangleF(bx, by, bw, bh), a, b, 0f)) g.FillPath(brush, path);
                using (var path = Shape.Round(bx + 3f, by + 2f, bw - 6f, bh * 0.48f, bh * 0.24f))
                using (var brush = new LinearGradientBrush(new RectangleF(bx, by, bw, bh * 0.5f + 2f), Color.FromArgb(80, 255, 255, 255), Color.FromArgb(6, 255, 255, 255), 90f))
                    g.FillPath(brush, path);
                Shape.Rim(g, bx, by, bw, bh, br, 220);
                string label = state == 0 ? "Открыть предпросмотр меню" : state == 2 ? "Отключить от игры" : "Подключить к игре";
                Color ink = state == 2 ? Ink : Color.FromArgb(38, 18, 14);
                TextRenderer.DrawText(g, label, fNorm, new Rectangle((int)bx, (int)by, (int)bw, (int)bh), ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                bmp.Save(outPath, ImageFormat.Png);
            }
        }
    }
}
