using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace VisualBase
{
    /// <summary>Hardware-batched Direct3D 9 Liquid Glass renderer with optical cap-height centering.</summary>
    static unsafe partial class Draw
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public float X, Y, Z, W; public uint Color; public float U, V; }

        class Glyph { public float U0, V0, U1, V1, W, H, Advance, Left, Right, Top, Bottom; }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn0(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn1(IntPtr self, IntPtr a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn2(IntPtr self, IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn3(IntPtr self, IntPtr a, IntPtr b, IntPtr c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn4(IntPtr self, IntPtr a, IntPtr b, IntPtr c, IntPtr d);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnOut(IntPtr self, int a, out IntPtr result);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnBackBuffer(IntPtr self, int chain, int index, int type, out IntPtr result);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnTexture(IntPtr self, int w, int h, int levels, int usage, int format, int pool, out IntPtr texture, IntPtr shared);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnLock(IntPtr self, int level, int* locked, IntPtr rect, int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnRect(IntPtr self, ref ScissorBox rect);

        [StructLayout(LayoutKind.Sequential)]
        struct ScissorBox { public int Left, Top, Right, Bottom; }

        static readonly Dictionary<IntPtr, Delegate> cache = new Dictionary<IntPtr, Delegate>();

        static T Method<T>(IntPtr obj, int index) where T : class
        {
            IntPtr address = ((IntPtr**)obj)[0][index];
            Delegate d;
            if (!cache.TryGetValue(address, out d) || !(d is T))
            {
                d = Marshal.GetDelegateForFunctionPointer(address, typeof(T));
                cache[address] = d;
            }
            return d as T;
        }

        public const int Bold = 1000, Icon = 2000;
        static readonly int[] FontSizes = { 14, 15, 17, Bold + 15, Bold + 17, Bold + 22, Bold + 34, Icon + 14, Icon + 16, Icon + 20, Icon + 26 };
        static int atlasSize;
        static PrivateFontCollection iconFont;
        static readonly Dictionary<int, Dictionary<char, Glyph>> fonts = new Dictionary<int, Dictionary<char, Glyph>>();
        static readonly Dictionary<int, float> capMiddle = new Dictionary<int, float>();
        static IntPtr device, atlas, logo;
        static bool logoTried;
        static float logoRatio = 1f, atlasScale;
        static int capacity = 60000, count;
        static Vertex* vertices = (Vertex*)Marshal.AllocHGlobal(60000 * sizeof(Vertex));
        static float White { get { return 2.5f / atlasSize; } }

        public static int ScreenWidth = 1280, ScreenHeight = 720;
        public static float Alpha = 1f, Zoom = 1f, ZoomX, ZoomY, S = 1f;

        static readonly List<ScissorBox> boxes = new List<ScissorBox>();
        static int clipNow = -1;

        static void State(int state, int value) { Method<Fn2>(device, 57)(device, (IntPtr)state, (IntPtr)value); }
        static void Stage(int stage, int type, int value) { Method<Fn3>(device, 67)(device, (IntPtr)stage, (IntPtr)type, (IntPtr)value); }
        static void Sampler(int type, int value) { Method<Fn3>(device, 69)(device, IntPtr.Zero, (IntPtr)type, (IntPtr)value); }
        static void Release(IntPtr obj) { if (obj != IntPtr.Zero) Method<Fn0>(obj, 2)(obj); }

        public static void Frame(IntPtr dev, int screenW, int screenH, Action paint)
        {
            device = dev;
            ScreenWidth = screenW;
            ScreenHeight = screenH;
            if (Method<Fn0>(dev, 3)(dev) != 0) { ReleaseTargets(); return; }
            S = Math.Max(0.8f, Math.Min(2.2f, ScreenHeight / 1080f));
            S = Math.Max(0.6f, Math.Min(S, Math.Min((ScreenWidth - 16) / 860f, (ScreenHeight - 16) / 640f)));
            if (atlas == IntPtr.Zero || atlasScale != S) BuildAtlas();
            if (atlas == IntPtr.Zero) return;
            if (logo == IntPtr.Zero && !logoTried) { logoTried = true; LoadLogo(); }

            count = 0;
            segments.Clear();
            boxes.Clear();
            clipNow = -1;
            Use(Paper.Atlas);
            Alpha = Zoom = 1f;
            paint();
            if (count == 0) return;

            IntPtr block, target, back, depth = IntPtr.Zero;
            if (Method<FnOut>(dev, 59)(dev, 1, out block) != 0) return;
            Method<FnOut>(dev, 38)(dev, 0, out target);
            Method<Fn1>(dev, 40)(dev, (IntPtr)(&depth));
            Method<Fn1>(dev, 39)(dev, IntPtr.Zero);
            if (Method<FnBackBuffer>(dev, 18)(dev, 0, 0, 0, out back) == 0)
            {
                Method<Fn2>(dev, 37)(dev, IntPtr.Zero, back);
                if (Method<Fn0>(dev, 41)(dev) == 0)
                {
                    Render(back);
                    Method<Fn0>(dev, 42)(dev);
                }
                Release(back);
            }
            if (target != IntPtr.Zero) Method<Fn2>(dev, 37)(dev, IntPtr.Zero, target);
            if (depth != IntPtr.Zero) Method<Fn1>(dev, 39)(dev, depth);
            Method<Fn0>(block, 5)(block);
            Release(block);
            Release(target);
            Release(depth);
        }

        static void Setup()
        {
            Method<Fn1>(device, 92)(device, IntPtr.Zero);
            Method<Fn1>(device, 107)(device, IntPtr.Zero);
            Method<Fn1>(device, 89)(device, (IntPtr)0x144);
            Method<Fn2>(device, 65)(device, IntPtr.Zero, atlas);
            State(7, 0); State(8, 3); State(9, 2); State(14, 0); State(15, 0); State(19, 5); State(20, 6); State(22, 1);
            State(27, 1); State(28, 0); State(52, 0); State(137, 0); State(152, 0); State(168, 15); State(171, 1);
            State(174, 0); State(194, 0); State(206, 0);
            Stage(0, 1, 4); Stage(0, 2, 2); Stage(0, 3, 0); Stage(0, 4, 4); Stage(0, 5, 2); Stage(0, 6, 0); Stage(0, 11, 0); Stage(0, 24, 0);
            Stage(1, 1, 1); Stage(1, 4, 1);
            Sampler(1, 3); Sampler(2, 3); Sampler(5, 2); Sampler(6, 2); Sampler(7, 0); Sampler(11, 0);
        }

        public static void ReleaseResources()
        {
            Release(atlas);
            atlas = IntPtr.Zero;
            ReleaseTargets();
            Release(logo);
            logo = IntPtr.Zero;
            logoTried = false;
            glassFailed = false;
        }

        // ---- Clipping ----
        public static void Clip(float x, float y, float w, float h)
        {
            float x2 = x + w, y2 = y + h;
            if (Zoom != 1f)
            {
                x = (x - ZoomX) * Zoom + ZoomX; y = (y - ZoomY) * Zoom + ZoomY;
                x2 = (x2 - ZoomX) * Zoom + ZoomX; y2 = (y2 - ZoomY) * Zoom + ZoomY;
            }
            var b = new ScissorBox
            {
                Left = Math.Max(0, (int)x), Top = Math.Max(0, (int)y),
                Right = Math.Min(ScreenWidth, (int)x2), Bottom = Math.Min(ScreenHeight, (int)y2)
            };
            if (b.Right < b.Left) b.Right = b.Left;
            if (b.Bottom < b.Top) b.Bottom = b.Top;
            boxes.Add(b);
            clipNow = boxes.Count - 1;
            Use(Paper.Atlas, true);
        }

        public static void Unclip()
        {
            clipNow = -1;
            Use(Paper.Atlas, true);
        }

        static void ApplyClip(int clip)
        {
            State(174, clip >= 0 ? 1 : 0);
            if (clip < 0) return;
            ScissorBox b = boxes[clip];
            Method<FnRect>(device, 75)(device, ref b);
        }

        // ---- Font & icon atlas ----
        static void BuildAtlas()
        {
            ReleaseResources();
            fonts.Clear();
            var chars = new List<char>();
            for (char c = ' '; c <= '~'; c++) chars.Add(c);
            for (char c = 'А'; c <= 'я'; c++) chars.Add(c);
            foreach (char c in "ЁёІіЇїЄєҐґ«»…") chars.Add(c);
            LoadIcons();
            atlasSize = S > 0.9f ? 2048 : 1024;

            using (var bitmap = new Bitmap(atlasSize, atlasSize, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bitmap))
            using (var format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.FillRectangle(Brushes.White, 0, 0, 6, 6);
                int x = 8, y = 0, line = 0;
                foreach (int size in FontSizes)
                {
                    var glyphs = new Dictionary<char, Glyph>();
                    using (var font = MakeFont(size))
                    {
                        IEnumerable<char> set = size > Icon ? (IEnumerable<char>)Icons.All : chars;
                        foreach (char c in set)
                        {
                            SizeF m = g.MeasureString(c.ToString(), font, PointF.Empty, format);
                            int w = (int)Math.Ceiling(m.Width) + 4, h = (int)Math.Ceiling(m.Height) + 2;
                            if (x + w > atlasSize) { x = 0; y += line + 5; line = 0; }
                            if (y < 8 && x < 8) x = 8;
                            line = Math.Max(line, h);
                            g.DrawString(c.ToString(), font, Brushes.White, x + 2, y, format);
                            glyphs[c] = new Glyph
                            {
                                U0 = x / (float)atlasSize, V0 = y / (float)atlasSize,
                                U1 = (x + w) / (float)atlasSize, V1 = (y + h) / (float)atlasSize,
                                W = w, H = h, Advance = m.Width
                            };
                            x += w + 3;
                        }
                    }
                    fonts[size] = glyphs;
                }
                g.Flush();
                Measure(bitmap);
                if (y + line > atlasSize) Log.Write("font texture is too small: " + (y + line));
                Upload(bitmap);
            }
            atlasScale = S;
        }

        static void Measure(Bitmap bitmap)
        {
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, atlasSize, atlasSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            foreach (int size in FontSizes)
            {
                foreach (char c in new List<char>(fonts[size].Keys))
                {
                    Glyph g = fonts[size][c];
                    int x0 = (int)Math.Round(g.U0 * atlasSize), y0 = (int)Math.Round(g.V0 * atlasSize);
                    int left = (int)g.W, right = 0, top = (int)g.H, bottom = 0;
                    for (int y = 0; y < g.H && y0 + y < atlasSize; y++)
                    {
                        uint* row = (uint*)((byte*)data.Scan0 + (y0 + y) * data.Stride) + x0;
                        for (int x = 0; x < g.W && x0 + x < atlasSize; x++)
                        {
                            if (row[x] >> 24 < 96) continue;
                            left = Math.Min(left, x); right = Math.Max(right, x + 1);
                            top = Math.Min(top, y); bottom = Math.Max(bottom, y + 1);
                        }
                    }
                    g.Left = left; g.Right = right; g.Top = top; g.Bottom = bottom;
                }
            }
            bitmap.UnlockBits(data);
            capMiddle.Clear();
            foreach (int size in FontSizes)
                if (size < Icon) capMiddle[size] = (fonts[size]['Н'].Top + fonts[size]['Н'].Bottom) / 2f;
        }

        static void LoadIcons()
        {
            if (iconFont != null) return;
            using (var stream = typeof(Draw).Assembly.GetManifestResourceStream("icons.ttf"))
            {
                var data = new byte[stream.Length];
                stream.Read(data, 0, data.Length);
                IntPtr memory = Marshal.AllocHGlobal(data.Length);
                Marshal.Copy(data, 0, memory, data.Length);
                iconFont = new PrivateFontCollection();
                iconFont.AddMemoryFont(memory, data.Length);
            }
        }

        static void LoadLogo()
        {
            using (var stream = typeof(Draw).Assembly.GetManifestResourceStream("logo.png"))
            {
                if (stream == null) return;
                using (var bitmap = new Bitmap(stream))
                {
                    int w = bitmap.Width, h = bitmap.Height;
                    logoRatio = w / (float)h;
                    if (Method<FnTexture>(device, 23)(device, w, h, 0, 0x400, 21, 1, out logo, IntPtr.Zero) != 0) { logo = IntPtr.Zero; return; }
                    int* locked = stackalloc int[2];
                    if (Method<FnLock>(logo, 19)(logo, 0, locked, IntPtr.Zero, 0) != 0) { Release(logo); logo = IntPtr.Zero; return; }
                    BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    for (int y = 0; y < h; y++)
                    {
                        uint* from = (uint*)((byte*)data.Scan0 + y * data.Stride);
                        uint* to = (uint*)((byte*)locked[1] + y * locked[0]);
                        for (int x = 0; x < w; x++) to[x] = (from[x] >> 24) < 8 ? 0x00B8BEC8u : from[x];
                    }
                    bitmap.UnlockBits(data);
                    Method<Fn1>(logo, 20)(logo, IntPtr.Zero);
                }
            }
        }

        static Font MakeFont(int size)
        {
            float pixels = (size % 1000) * S;
            if (size > Icon) return new Font(iconFont.Families[0], pixels, GraphicsUnit.Pixel);
            string name = size > Bold ? "Bahnschrift SemiBold" : "Bahnschrift";
            var font = new Font(name, pixels, GraphicsUnit.Pixel);
            if (font.Name == name) return font;
            font.Dispose();
            return new Font("Segoe UI", pixels, size > Bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        static void Upload(Bitmap bitmap)
        {
            IntPtr texture;
            if (Method<FnTexture>(device, 23)(device, atlasSize, atlasSize, 1, 0, 21, 1, out texture, IntPtr.Zero) != 0)
            {
                Log.Write("font texture was not created");
                return;
            }
            int* locked = stackalloc int[2];
            if (Method<FnLock>(texture, 19)(texture, 0, locked, IntPtr.Zero, 0) != 0) { Release(texture); return; }
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, atlasSize, atlasSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < atlasSize; y++)
            {
                uint* from = (uint*)((byte*)data.Scan0 + y * data.Stride);
                uint* to = (uint*)((byte*)locked[1] + y * locked[0]);
                for (int x = 0; x < atlasSize; x++) to[x] = from[x] | 0x00FFFFFFu;
            }
            bitmap.UnlockBits(data);
            Method<Fn1>(texture, 20)(texture, IntPtr.Zero);
            atlas = texture;
        }

        public static float TextWidth(int size, string text)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float w = 0f;
            foreach (char c in text) { Glyph g; if (fonts[size].TryGetValue(c, out g)) w += g.Advance; }
            return w;
        }

        public static void Text(int size, float x, float y, uint color, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            float px = x, py = (float)Math.Round(y);
            foreach (char c in text)
            {
                Glyph g;
                if (!fonts[size].TryGetValue(c, out g)) continue;
                float gx = (float)Math.Round(px) - 2f;
                Push(gx, py, color, g.U0, g.V0); Push(gx + g.W, py, color, g.U1, g.V0); Push(gx + g.W, py + g.H, color, g.U1, g.V1);
                Push(gx, py, color, g.U0, g.V0); Push(gx + g.W, py + g.H, color, g.U1, g.V1); Push(gx, py + g.H, color, g.U0, g.V1);
                px += g.Advance;
            }
        }

        public static void TextMid(int size, float x, float cy, uint color, string text)
        {
            Text(size, x, cy - capMiddle[size], color, text);
        }

        public static void TextCenter(int size, float cx, float cy, uint color, string text)
        {
            TextMid(size, cx - TextWidth(size, text) / 2f, cy, color, text);
        }

        public static void IconAt(int size, float x, float y, uint color, char icon)
        {
            Glyph g = fonts[Icon + size][icon];
            float ox = (g.Left + g.Right) / 2f, oy = (g.Top + g.Bottom) / 2f;
            float gx = x - ox, gy = y - oy;
            Push(gx, gy, color, g.U0, g.V0); Push(gx + g.W, gy, color, g.U1, g.V0); Push(gx + g.W, gy + g.H, color, g.U1, g.V1);
            Push(gx, gy, color, g.U0, g.V0); Push(gx + g.W, gy + g.H, color, g.U1, g.V1); Push(gx, gy + g.H, color, g.U0, g.V1);
        }

        public static void Logo(float x, float y, float h, float alpha)
        {
            if (logo == IntPtr.Zero) return;
            float w = h * logoRatio;
            uint c = (uint)(255 * alpha) << 24 | 0x00FFFFFFu;
            x -= w / 2f; y -= h / 2f;
            Use(Paper.Logo);
            Push(x, y, c, 0, 0); Push(x + w, y, c, 1, 0); Push(x + w, y + h, c, 1, 1);
            Push(x, y, c, 0, 0); Push(x + w, y + h, c, 1, 1); Push(x, y + h, c, 0, 1);
            Use(Paper.Atlas);
        }

        // ---- Geometry primitives ----
        static void Push(float x, float y, uint color, float u, float v)
        {
            if (count == capacity)
            {
                capacity *= 2;
                vertices = (Vertex*)Marshal.ReAllocHGlobal((IntPtr)vertices, (IntPtr)(capacity * sizeof(Vertex)));
            }
            if (Zoom != 1f) { x = (x - ZoomX) * Zoom + ZoomX; y = (y - ZoomY) * Zoom + ZoomY; }
            if (Alpha < 1f) color = (uint)((color >> 24) * Alpha) << 24 | (color & 0x00FFFFFFu);
            Vertex* p = vertices + count++;
            p->X = x - 0.5f; p->Y = y - 0.5f; p->Z = 0f; p->W = 1f; p->Color = color; p->U = u; p->V = v;
        }

        public static void Triangle(float x1, float y1, uint c1, float x2, float y2, uint c2, float x3, float y3, uint c3)
        {
            Push(x1, y1, c1, White, White); Push(x2, y2, c2, White, White); Push(x3, y3, c3, White, White);
        }

        public static void Quad(float x1, float y1, uint c1, float x2, float y2, uint c2, float x3, float y3, uint c3, float x4, float y4, uint c4)
        {
            Triangle(x1, y1, c1, x2, y2, c2, x3, y3, c3);
            Triangle(x1, y1, c1, x3, y3, c3, x4, y4, c4);
        }

        public static void Rect(float x, float y, float w, float h, uint c) { Gradient(x, y, w, h, c, c, c, c); }
        public static void Gradient(float x, float y, float w, float h, uint a, uint b, uint c, uint d) { Quad(x, y, a, x + w, y, b, x + w, y + h, c, x, y + h, d); }

        public static void Line(float x1, float y1, float x2, float y2, uint color, float width)
        {
            float dx = x2 - x1, dy = y2 - y1, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len, ny = dx / len, inner = Math.Max(0, width / 2f - 0.5f), outer = inner + 1f;
            uint clear = color & 0x00FFFFFFu;
            Quad(x1 + nx * outer, y1 + ny * outer, clear, x2 + nx * outer, y2 + ny * outer, clear, x2 + nx * inner, y2 + ny * inner, color, x1 + nx * inner, y1 + ny * inner, color);
            if (inner > 0) Quad(x1 + nx * inner, y1 + ny * inner, color, x2 + nx * inner, y2 + ny * inner, color, x2 - nx * inner, y2 - ny * inner, color, x1 - nx * inner, y1 - ny * inner, color);
            Quad(x1 - nx * inner, y1 - ny * inner, color, x2 - nx * inner, y2 - ny * inner, color, x2 - nx * outer, y2 - ny * outer, clear, x1 - nx * outer, y1 - ny * outer, clear);
        }

        public static void Disc(float x, float y, float r, uint color)
        {
            int n = r < 6 ? 14 : r < 14 ? 22 : 40;
            uint clear = color & 0x00FFFFFFu;
            float pc = 1f, ps = 0f, r2 = r + 1f;
            for (int i = 1; i <= n; i++)
            {
                float c = (float)Math.Cos(i * 2 * Math.PI / n), s = (float)Math.Sin(i * 2 * Math.PI / n);
                Triangle(x, y, color, x + pc * r, y + ps * r, color, x + c * r, y + s * r, color);
                Quad(x + pc * r, y + ps * r, color, x + pc * r2, y + ps * r2, clear, x + c * r2, y + s * r2, clear, x + c * r, y + s * r, color);
                pc = c; ps = s;
            }
        }

        public static void Circle(float x, float y, float r, uint color, float width)
        {
            const int n = 40;
            float px = x + r, py = y;
            for (int i = 1; i <= n; i++)
            {
                float qx = x + r * (float)Math.Cos(i * 2 * Math.PI / n), qy = y + r * (float)Math.Sin(i * 2 * Math.PI / n);
                Line(px, py, qx, qy, color, width);
                px = qx; py = qy;
            }
        }

        const int Corner = 9;
        static readonly float[][] cosines = { Table(false, 4), Table(false, 6), Table(false, Corner) };
        static readonly float[][] sines = { Table(true, 4), Table(true, 6), Table(true, Corner) };
        static int outline;
        static readonly float[] ox = new float[Corner * 4], oy = new float[Corner * 4], nx = new float[Corner * 4], ny = new float[Corner * 4];

        static float[] Table(bool sine, int corner)
        {
            var t = new float[corner * 4];
            for (int k = 0; k < t.Length; k++)
            {
                double a = Math.PI + k / corner * Math.PI / 2 + k % corner * Math.PI / 2 / (corner - 1);
                t[k] = (float)(sine ? Math.Sin(a) : Math.Cos(a));
            }
            return t;
        }

        public static float Rounding = 1f;
        public static float Turn(float r) { return Rounding >= 1f ? r : Math.Max(Math.Min(r, 2f * S), r * Rounding); }

        static void Outline(float x, float y, float w, float h, float tl, float tr, float br, float bl)
        {
            if (Rounding < 1f)
            {
                float side = Math.Min(w, h) / 2f;
                tl = Turn(Math.Min(tl, side)); tr = Turn(Math.Min(tr, side));
                br = Turn(Math.Min(br, side)); bl = Turn(Math.Min(bl, side));
            }
            float most = Math.Min(Math.Max(Math.Max(tl, tr), Math.Max(br, bl)), Math.Min(w, h) / 2f);
            int kind = most < 8 ? 0 : most < 22 ? 1 : 2, corner = kind == 0 ? 4 : kind == 1 ? 6 : Corner;
            float[] cos = cosines[kind], sin = sines[kind];
            outline = corner * 4;
            for (int q = 0; q < 4; q++)
            {
                float r = q == 0 ? tl : q == 1 ? tr : q == 2 ? br : bl;
                r = Math.Max(0.5f, Math.Min(r, Math.Min(w, h) / 2f));
                float cx = q == 0 || q == 3 ? x + r : x + w - r, cy = q < 2 ? y + r : y + h - r;
                for (int i = 0; i < corner; i++)
                {
                    int k = q * corner + i;
                    nx[k] = cos[k]; ny[k] = sin[k];
                    ox[k] = cx + nx[k] * r; oy[k] = cy + ny[k] * r;
                }
            }
        }

        static uint Blend(uint a, uint b, float t)
        {
            uint result = 0;
            for (int s = 0; s < 32; s += 8)
            {
                float p = a >> s & 255, q = b >> s & 255;
                result |= (uint)(p + (q - p) * t) << s;
            }
            return result;
        }

        static uint Fade(uint c, float k) { return (uint)((c >> 24) * Math.Max(0f, Math.Min(1f, k))) << 24 | (c & 0x00FFFFFFu); }

        static void Band(float from, uint c1, float to, uint c2)
        {
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                Quad(ox[i] + nx[i] * from, oy[i] + ny[i] * from, c1, ox[j] + nx[j] * from, oy[j] + ny[j] * from, c1,
                    ox[j] + nx[j] * to, oy[j] + ny[j] * to, c2, ox[i] + nx[i] * to, oy[i] + ny[i] * to, c2);
            }
        }

        static uint ColorAt(int i, float x, float y, float w, float h, uint a, uint b, uint c, uint d)
        {
            float u = Math.Max(0, Math.Min(1, (ox[i] - x) / w)), v = Math.Max(0, Math.Min(1, (oy[i] - y) / h));
            return Blend(Blend(a, b, u), Blend(d, c, u), v);
        }

        public static void Round(float x, float y, float w, float h, float tl, float tr, float br, float bl, uint a, uint b, uint c, uint d)
        {
            if (w <= 0 || h <= 0) return;
            Outline(x, y, w, h, tl, tr, br, bl);
            bool plain = a == b && b == c && c == d;
            float mx = x + w / 2f, my = y + h / 2f;
            uint middle = plain ? a : Blend(Blend(a, b, 0.5f), Blend(d, c, 0.5f), 0.5f);
            uint first = plain ? a : ColorAt(0, x, y, w, h, a, b, c, d), p = first;
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                uint q = plain ? a : j == 0 ? first : ColorAt(j, x, y, w, h, a, b, c, d);
                Triangle(mx, my, middle, ox[i] - nx[i] * 0.5f, oy[i] - ny[i] * 0.5f, p, ox[j] - nx[j] * 0.5f, oy[j] - ny[j] * 0.5f, q);
                Quad(ox[i] - nx[i] * 0.5f, oy[i] - ny[i] * 0.5f, p, ox[j] - nx[j] * 0.5f, oy[j] - ny[j] * 0.5f, q,
                    ox[j] + nx[j] * 0.5f, oy[j] + ny[j] * 0.5f, q & 0x00FFFFFFu, ox[i] + nx[i] * 0.5f, oy[i] + ny[i] * 0.5f, p & 0x00FFFFFFu);
                p = q;
            }
        }

        public static void Round(float x, float y, float w, float h, float r, uint c) { Round(x, y, w, h, r, r, r, r, c, c, c, c); }
        public static void RoundH(float x, float y, float w, float h, float r, uint left, uint right) { Round(x, y, w, h, r, r, r, r, left, right, right, left); }
        public static void RoundV(float x, float y, float w, float h, float r, uint top, uint bottom) { Round(x, y, w, h, r, r, r, r, top, top, bottom, bottom); }

        public static void Border(float x, float y, float w, float h, float r, uint c, float width)
        {
            Outline(x, y, w, h, r, r, r, r);
            float half = Math.Max(0.5f, width / 2f);
            Band(-half - 0.5f, c & 0x00FFFFFFu, -half + 0.5f, c);
            if (half > 0.5f) Band(-half + 0.5f, c, half - 0.5f, c);
            Band(half - 0.5f, c, half + 0.5f, c & 0x00FFFFFFu);
        }

        public static void Shadow(float x, float y, float w, float h, float r, float spread, float drop, uint c)
        {
            Outline(x, y, w, h, r, r, r, r);
            int steps = spread < 12 ? 3 : spread < 30 ? 5 : 8;
            for (int s = 0; s < steps; s++)
            {
                float p = s / (float)steps, q = (s + 1) / (float)steps;
                uint c1 = Fade(c, (1 - p) * (1 - p)), c2 = Fade(c, (1 - q) * (1 - q));
                for (int i = 0; i < outline; i++)
                {
                    int j = (i + 1) % outline;
                    float d1a = Math.Max(0, (spread + drop * ny[i]) * p), d1b = Math.Max(0, (spread + drop * ny[j]) * p);
                    float d2a = Math.Max(0, (spread + drop * ny[i]) * q), d2b = Math.Max(0, (spread + drop * ny[j]) * q);
                    Quad(ox[i] + nx[i] * d1a, oy[i] + ny[i] * d1a, c1, ox[j] + nx[j] * d1b, oy[j] + ny[j] * d1b, c1,
                        ox[j] + nx[j] * d2b, oy[j] + ny[j] * d2b, c2, ox[i] + nx[i] * d2a, oy[i] + ny[i] * d2a, c2);
                }
            }
        }

        public static void Halo(float x, float y, float w, float h, float r, float spread, uint c) { Shadow(x, y, w, h, r, spread, 0, c); }

        public static void Glow(float x, float y, float r, uint color)
        {
            const int n = 22;
            uint clear = color & 0x00FFFFFFu;
            float pc = 1f, ps = 0f;
            for (int i = 1; i <= n; i++)
            {
                float c = (float)Math.Cos(i * 2 * Math.PI / n), s = (float)Math.Sin(i * 2 * Math.PI / n);
                Triangle(x, y, color, x + pc * r, y + ps * r, clear, x + c * r, y + s * r, clear);
                pc = c; ps = s;
            }
        }
    }
}
