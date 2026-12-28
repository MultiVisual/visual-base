using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisualBase
{
    /// <summary>Standalone Direct3D 9 host for interactive preview (--preview) and headless PNG verification (--shot).</summary>
    static unsafe class D3D9PreviewHost
    {
        [StructLayout(LayoutKind.Sequential)]
        struct PresentParams
        {
            public int BackBufferWidth, BackBufferHeight, BackBufferFormat, BackBufferCount;
            public int MultiSampleType, MultiSampleQuality, SwapEffect;
            public IntPtr hDeviceWindow;
            public int Windowed, EnableAutoDepthStencil, AutoDepthStencilFormat, Flags;
            public int FullScreen_RefreshRateInHz, PresentationInterval;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct LockedRect { public int Pitch; public IntPtr Bits; }

        [DllImport("d3d9.dll")] static extern IntPtr Direct3DCreate9(uint sdkVersion);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnCreateDev(IntPtr self, uint adapter, int devType, IntPtr hwnd, uint flags, ref PresentParams pp, out IntPtr dev);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn0(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnPresent(IntPtr self, IntPtr src, IntPtr dst, IntPtr hwnd, IntPtr dirty);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnClear(IntPtr self, int count, IntPtr rects, int flags, uint color, float z, int stencil);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnGetBB(IntPtr self, int chain, int index, int type, out IntPtr surf);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnCreateOff(IntPtr self, int w, int h, int fmt, int pool, out IntPtr surf, IntPtr shared);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnGetRTD(IntPtr self, IntPtr src, IntPtr dst);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnLockR(IntPtr self, out LockedRect lr, IntPtr rect, int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnTexture(IntPtr self, int w, int h, int levels, int usage, int format, int pool, out IntPtr texture, IntPtr shared);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnLockTex(IntPtr self, int level, out LockedRect lr, IntPtr rect, int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn1(IntPtr self, IntPtr a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn2(IntPtr self, IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn3(IntPtr self, IntPtr a, IntPtr b, IntPtr c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn4(IntPtr self, IntPtr a, IntPtr b, IntPtr c, IntPtr d);

        [StructLayout(LayoutKind.Sequential)]
        struct BgVertex { public float X, Y, Z, W; public uint Color; public float U, V; }

        static T Vt<T>(IntPtr obj, int index) where T : class
        {
            IntPtr addr = ((IntPtr**)obj)[0][index];
            return Marshal.GetDelegateForFunctionPointer(addr, typeof(T)) as T;
        }

        static void Rel(IntPtr obj) { if (obj != IntPtr.Zero) Vt<Fn0>(obj, 2)(obj); }

        static bool CreateDevice(IntPtr hwnd, int w, int h, out IntPtr d3d, out IntPtr dev)
        {
            d3d = Direct3DCreate9(32);
            dev = IntPtr.Zero;
            if (d3d == IntPtr.Zero) return false;
            var pp = new PresentParams
            {
                BackBufferWidth = w, BackBufferHeight = h, BackBufferFormat = 21, BackBufferCount = 1,
                SwapEffect = 1, hDeviceWindow = hwnd, Windowed = 1, PresentationInterval = unchecked((int)0x80000000)
            };
            int hr = Vt<FnCreateDev>(d3d, 16)(d3d, 0, 1, hwnd, 0x20, ref pp, out dev);
            if (hr != 0) hr = Vt<FnCreateDev>(d3d, 16)(d3d, 0, 2, hwnd, 0x20, ref pp, out dev);
            return hr == 0 && dev != IntPtr.Zero;
        }

        static IntPtr BuildBackdropTexture(IntPtr dev, int w, int h)
        {
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(255, 19, 24, 34));
                Action<float, float, float, Color> orb = delegate(float x, float y, float r, Color c)
                {
                    using (var p = new GraphicsPath())
                    {
                        p.AddEllipse(x - r, y - r, r * 2, r * 2);
                        using (var b = new PathGradientBrush(p) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } })
                        {
                            b.SetSigmaBellShape(1f);
                            g.FillPath(b, p);
                        }
                    }
                };
                orb(w * 0.16f, h * 0.18f, w * 0.38f, Color.FromArgb(230, 255, 146, 52));
                orb(w * 0.86f, h * 0.22f, w * 0.42f, Color.FromArgb(210, 72, 134, 255));
                orb(w * 0.72f, h * 0.88f, w * 0.40f, Color.FromArgb(215, 244, 56, 128));
                orb(w * 0.26f, h * 0.86f, w * 0.34f, Color.FromArgb(165, 36, 212, 174));

                IntPtr tex;
                if (Vt<FnTexture>(dev, 23)(dev, w, h, 1, 0, 21, 1, out tex, IntPtr.Zero) != 0) return IntPtr.Zero;
                LockedRect lr;
                if (Vt<FnLockTex>(tex, 19)(tex, 0, out lr, IntPtr.Zero, 0) != 0) { Rel(tex); return IntPtr.Zero; }
                BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < h; y++)
                {
                    uint* src = (uint*)((byte*)bd.Scan0 + y * bd.Stride);
                    uint* dst = (uint*)((byte*)lr.Bits + y * lr.Pitch);
                    for (int x = 0; x < w; x++) dst[x] = src[x];
                }
                bmp.UnlockBits(bd);
                Vt<Fn1>(tex, 20)(tex, IntPtr.Zero);
                return tex;
            }
        }

        static void DrawBackdrop(IntPtr dev, IntPtr tex, int w, int h)
        {
            Vt<Fn1>(dev, 92)(dev, IntPtr.Zero);
            Vt<Fn1>(dev, 107)(dev, IntPtr.Zero);
            Vt<Fn1>(dev, 89)(dev, (IntPtr)0x144);
            Vt<Fn2>(dev, 65)(dev, IntPtr.Zero, tex);
            Vt<Fn2>(dev, 57)(dev, (IntPtr)7, (IntPtr)0);
            Vt<Fn2>(dev, 57)(dev, (IntPtr)27, (IntPtr)0);
            Vt<Fn3>(dev, 67)(dev, (IntPtr)0, (IntPtr)1, (IntPtr)2);
            Vt<Fn3>(dev, 67)(dev, (IntPtr)0, (IntPtr)4, (IntPtr)2);
            BgVertex* v = stackalloc BgVertex[6];
            v[0] = new BgVertex { X = -0.5f, Y = -0.5f, W = 1f, Color = 0xFFFFFFFFu, U = 0f, V = 0f };
            v[1] = new BgVertex { X = w - 0.5f, Y = -0.5f, W = 1f, Color = 0xFFFFFFFFu, U = 1f, V = 0f };
            v[2] = new BgVertex { X = w - 0.5f, Y = h - 0.5f, W = 1f, Color = 0xFFFFFFFFu, U = 1f, V = 1f };
            v[3] = v[0]; v[4] = v[2];
            v[5] = new BgVertex { X = -0.5f, Y = h - 0.5f, W = 1f, Color = 0xFFFFFFFFu, U = 0f, V = 1f };
            Vt<Fn0>(dev, 41)(dev);
            Vt<Fn4>(dev, 83)(dev, (IntPtr)4, (IntPtr)2, (IntPtr)v, (IntPtr)sizeof(BgVertex));
            Vt<Fn0>(dev, 42)(dev);
        }

        static void SaveBackbuffer(IntPtr dev, int w, int h, string path)
        {
            IntPtr bb, sys;
            if (Vt<FnGetBB>(dev, 18)(dev, 0, 0, 0, out bb) != 0) return;
            if (Vt<FnCreateOff>(dev, 36)(dev, w, h, 21, 2, out sys, IntPtr.Zero) != 0) { Rel(bb); return; }
            if (Vt<FnGetRTD>(dev, 32)(dev, bb, sys) == 0)
            {
                LockedRect lr;
                if (Vt<FnLockR>(sys, 13)(sys, out lr, IntPtr.Zero, 1) == 0)
                {
                    using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                    {
                        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                        for (int y = 0; y < h; y++)
                        {
                            uint* src = (uint*)((byte*)lr.Bits + y * lr.Pitch);
                            uint* dst = (uint*)((byte*)bd.Scan0 + y * bd.Stride);
                            for (int x = 0; x < w; x++) dst[x] = src[x] | 0xFF000000u;
                        }
                        bmp.UnlockBits(bd);
                        bmp.Save(path, ImageFormat.Png);
                    }
                    Vt<Fn0>(sys, 14)(sys);
                }
            }
            Rel(sys);
            Rel(bb);
        }

        public static void RunInteractive()
        {
            const int w = 1280, h = 720;
            var form = new Form
            {
                Text = Brand.Name + " — Live D3D9 Preview",
                ClientSize = new Size(w, h),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedSingle,
                MaximizeBox = false
            };
            bool clickQueued = false, mouseDown = false;
            form.MouseMove += delegate(object s, MouseEventArgs e) { Widgets.Mx = e.X; Widgets.My = e.Y; };
            form.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { mouseDown = true; clickQueued = true; Widgets.Mx = e.X; Widgets.My = e.Y; } };
            form.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) mouseDown = false; };
            form.KeyPress += delegate(object s, KeyPressEventArgs e)
            {
                if (Widgets.TypingField == null) return;
                if (e.KeyChar == '\r') { Widgets.TypingDone = true; e.Handled = true; }
                else if (e.KeyChar == '\b') { if (Widgets.TypingText.Length > 0) Widgets.TypingText = Widgets.TypingText.Substring(0, Widgets.TypingText.Length - 1); e.Handled = true; }
                else if (e.KeyChar == 27) { Widgets.TypingField = null; e.Handled = true; }
                else if (Profiles.Good(e.KeyChar) && Widgets.TypingText.Length < 28) { Widgets.TypingText += e.KeyChar; e.Handled = true; }
            };
            form.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Insert || e.KeyCode == Keys.RShiftKey) MenuWindow.Open = !MenuWindow.Open;
            };
            form.Show();

            IntPtr d3d, dev;
            if (!CreateDevice(form.Handle, w, h, out d3d, out dev))
            {
                MessageBox.Show("Direct3D 9 device could not be created.", Brand.Name);
                form.Close();
                return;
            }
            IntPtr bg = BuildBackdropTexture(dev, w, h);
            MenuWindow.Open = true;
            while (form.Created && !form.IsDisposed)
            {
                Application.DoEvents();
                if (!form.Created || form.IsDisposed) break;
                Anim.Tick();
                Theme.Update();
                Widgets.Down = mouseDown;
                Widgets.Clicked = clickQueued;
                clickQueued = false;
                DrawBackdrop(dev, bg, w, h);
                Draw.Frame(dev, w, h, delegate
                {
                    Draw.Backdrop();
                    HudPanels.PaintAll(144f, false);
                    MenuWindow.Paint(false);
                });
                Vt<FnPresent>(dev, 17)(dev, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                Config.SaveIfNeeded(false);
                System.Threading.Thread.Sleep(8);
            }
            Config.SaveIfNeeded(true);
            Draw.ReleaseResources();
            Rel(bg); Rel(dev); Rel(d3d);
        }

        public static int RunHeadlessTests(string outDir)
        {
            Directory.CreateDirectory(outDir);
            int fail = 0;
            Action<bool, string> check = delegate(bool ok, string msg)
            {
                if (!ok) fail++;
                Console.WriteLine((ok ? "ok   " : "FAIL ") + msg);
            };

            // 1. Config & Profiles unit checks
            string cfgDir = Path.Combine(outDir, "cfg_test");
            if (Directory.Exists(cfgDir)) Directory.Delete(cfgDir, true);
            Directory.CreateDirectory(cfgDir);
            Config.Load(cfgDir);
            Config.Set("palette", 5);
            Config.Set("cross_size", 18);
            Profiles.Scan();
            Profiles.Save("");
            Profiles.Save("CON");
            Profiles.Save("Океан стиль");
            check(Profiles.List.Count == 3, "saved 3 profiles");
            Config.Set("palette", 0);
            Profiles.Load("Океан стиль");
            check(Config.Get("palette") == 5 && Config.Get("cross_size") == 18, "loaded profile roundtrip");
            Profiles.Rename("CON_", "Renamed");
            check(Profiles.List.Contains("Renamed"), "reserved name sanitized and renamed");
            Profiles.Delete("Renamed");
            check(Profiles.List.Count == 2, "deleted profile");

            // 2. Launcher PNG captures
            LauncherForm.SaveStatePng(Path.Combine(outDir, "launcher_idle.png"), 0);
            LauncherForm.SaveStatePng(Path.Combine(outDir, "launcher_ready.png"), 1);
            LauncherForm.SaveStatePng(Path.Combine(outDir, "launcher_active.png"), 2);

            // 3. D3D9 Liquid Glass menu PNG captures
            const int w = 1280, h = 720;
            using (var form = new Form { ClientSize = new Size(w, h), ShowInTaskbar = false, Opacity = 0 })
            {
                form.CreateControl();
                IntPtr d3d, dev;
                if (!CreateDevice(form.Handle, w, h, out d3d, out dev))
                {
                    Console.WriteLine("FAIL Direct3D 9 device creation failed");
                    return 1;
                }
                IntPtr bg = BuildBackdropTexture(dev, w, h);
                Config.Set("palette", 0);
                Config.Set("snow", 1);
                Config.Set("winter_menu", 1);
                string[] names = { "menu_visual.png", "menu_colors.png", "menu_style.png", "menu_configs.png" };
                for (int tab = 0; tab < 4; tab++)
                {
                    MenuWindow.Open = true;
                    MenuWindow.SetTab(tab);
                    Widgets.Mx = -100; Widgets.My = -100;
                    for (int f = 0; f < 10; f++)
                    {
                        Anim.Dt = 0.05f;
                        Anim.Now += 0.05;
                        Theme.Update();
                        DrawBackdrop(dev, bg, w, h);
                        Draw.Frame(dev, w, h, delegate
                        {
                            Draw.Backdrop();
                            HudPanels.PaintAll(144f, tab == 0);
                            MenuWindow.Paint(false);
                        });
                    }
                    SaveBackbuffer(dev, w, h, Path.Combine(outDir, names[tab]));
                }
                Draw.ReleaseResources();
                Rel(bg); Rel(dev); Rel(d3d);
            }
            check(fail == 0, "all headless checks passed");
            return fail == 0 ? 0 : 1;
        }
    }
}
