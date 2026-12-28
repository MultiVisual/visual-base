using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VisualBase
{
    /// <summary>Liquid Glass backdrop blur (4-pass Kawase), refractive bezel, rim lighting, and snow caps.</summary>
    static unsafe partial class Draw
    {
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnStretch(IntPtr self, IntPtr from, IntPtr fromRect, IntPtr to, IntPtr toRect, int filter);

        enum Paper { Atlas, Blurred, Sharp, Copy, Logo }
        struct Segment { public int Start; public Paper Kind; public int Clip; }

        static readonly List<Segment> segments = new List<Segment>();
        static readonly IntPtr[] textures = new IntPtr[5], surfaces = new IntPtr[5];
        static int targetW, targetH, targetSamples = -1;
        static bool glassFailed;

        static void Use(Paper kind) { Use(kind, false); }
        static void Use(Paper kind, bool force)
        {
            if (!force && segments.Count > 0 && segments[segments.Count - 1].Kind == kind && segments[segments.Count - 1].Clip == clipNow) return;
            segments.Add(new Segment { Start = count, Kind = kind, Clip = clipNow });
        }

        public static void Backdrop()
        {
            if (glassFailed) return;
            segments.Add(new Segment { Start = count, Kind = Paper.Copy, Clip = -1 });
            Use(Paper.Atlas, true);
        }

        public static void ReleaseTargets()
        {
            for (int i = 0; i < textures.Length; i++)
            {
                Release(surfaces[i]); Release(textures[i]);
                surfaces[i] = textures[i] = IntPtr.Zero;
            }
            targetSamples = -1;
        }

        static bool Target(int i, int w, int h, int format)
        {
            if (Method<FnTexture>(device, 23)(device, Math.Max(1, w), Math.Max(1, h), 1, 1, format, 0, out textures[i], IntPtr.Zero) != 0) return false;
            return Method<FnOut>(textures[i], 18)(textures[i], 0, out surfaces[i]) == 0;
        }

        static bool Stretch(IntPtr from, IntPtr to, int filter)
        {
            return Method<FnStretch>(device, 34)(device, from, IntPtr.Zero, to, IntPtr.Zero, filter) == 0;
        }

        static bool Capture(IntPtr back)
        {
            int* d = stackalloc int[8];
            if (Method<Fn1>(back, 12)(back, (IntPtr)d) != 0) return false;
            int w = d[6], h = d[7];
            if (targetW != w || targetH != h || targetSamples != d[4])
            {
                ReleaseTargets();
                if (!Target(0, w / 2, h / 2, 22) || !Target(1, w / 4, h / 4, 22) || !Target(2, w / 8, h / 8, 22) || !Target(3, w / 8, h / 8, 22)
                    || (d[4] != 0 && !Target(4, w, h, d[0]))) { ReleaseTargets(); return false; }
                targetW = w; targetH = h; targetSamples = d[4];
            }
            IntPtr source = back;
            if (d[4] != 0)
            {
                if (!Stretch(back, surfaces[4], 0)) return false;
                source = surfaces[4];
            }
            if (!Stretch(source, surfaces[0], 2) || !Stretch(surfaces[0], surfaces[1], 2) || !Stretch(surfaces[1], surfaces[2], 2)) return false;
            return BlurPass(2, 3, 1.0f) && BlurPass(3, 2, 1.8f) && BlurPass(2, 3, 2.6f) && BlurPass(3, 2, 1.4f);
        }

        static bool BlurPass(int from, int to, float shift)
        {
            int w = Math.Max(1, targetW / 8), h = Math.Max(1, targetH / 8);
            if (Method<Fn2>(device, 37)(device, IntPtr.Zero, surfaces[to]) != 0 || Method<Fn0>(device, 41)(device) != 0) return false;
            Setup();
            Bind(textures[from], true);
            Vertex* v = stackalloc Vertex[24];
            for (int i = 0; i < 4; i++)
            {
                float du = (i % 2 == 0 ? -shift : shift) / w, dv = (i < 2 ? -shift : shift) / h;
                uint color = (uint)(255 / (i + 1)) << 24 | 0x00FFFFFFu;
                for (int j = 0; j < 6; j++)
                {
                    int px = (j == 1 || j == 2 || j == 4) ? 1 : 0;
                    int py = (j == 2 || j == 4 || j == 5) ? 1 : 0;
                    v[i * 6 + j] = new Vertex { X = px * w - 0.5f, Y = py * h - 0.5f, W = 1f, Color = color, U = px + du, V = py + dv };
                }
            }
            Method<Fn4>(device, 83)(device, (IntPtr)4, (IntPtr)8, (IntPtr)v, (IntPtr)sizeof(Vertex));
            Method<Fn0>(device, 42)(device);
            return true;
        }

        static void Bind(IntPtr texture, bool own)
        {
            Method<Fn2>(device, 65)(device, IntPtr.Zero, texture);
            Stage(0, 4, own ? 3 : 4);
        }

        static void Render(IntPtr back)
        {
            bool copied = false;
            Setup();
            Vertex* v = vertices;
            int lastClip = -2;
            for (int i = 0; i < segments.Count; i++)
            {
                Segment s = segments[i];
                if (s.Kind == Paper.Copy)
                {
                    Method<Fn0>(device, 42)(device);
                    copied = Capture(back);
                    if (!copied) { glassFailed = true; Log.Write("glass blur unavailable, using solid panels"); }
                    Method<Fn2>(device, 37)(device, IntPtr.Zero, back);
                    if (Method<Fn0>(device, 41)(device) != 0) return;
                    Setup();
                    lastClip = -2;
                    continue;
                }
                int end = i + 1 < segments.Count ? segments[i + 1].Start : count;
                if (end <= s.Start) continue;
                bool glass = s.Kind == Paper.Blurred || s.Kind == Paper.Sharp;
                if (glass && !copied) continue;
                if (s.Clip != lastClip) { ApplyClip(s.Clip); lastClip = s.Clip; }
                IntPtr tex = s.Kind == Paper.Atlas ? atlas : s.Kind == Paper.Logo ? logo : textures[s.Kind == Paper.Blurred ? 2 : 1];
                if (tex == IntPtr.Zero) continue;
                Bind(tex, glass);
                Sampler(7, s.Kind == Paper.Logo ? 2 : 0);
                for (int start = s.Start; start < end; start += 60000)
                    Method<Fn4>(device, 83)(device, (IntPtr)4, (IntPtr)(Math.Min(60000, end - start) / 3), (IntPtr)(v + start), (IntPtr)sizeof(Vertex));
            }
            if (lastClip >= 0) ApplyClip(-1);
        }

        static void PushGlass(float x, float y, float shiftX, float shiftY, uint color)
        {
            int at = count;
            Push(x, y, color, 0, 0);
            vertices[at].U = (vertices[at].X + 0.5f + shiftX) / ScreenWidth;
            vertices[at].V = (vertices[at].Y + 0.5f + shiftY) / ScreenHeight;
        }

        static void GlassBand(float d1, float pull1, uint c1, float d2, float pull2, uint c2)
        {
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                float ax = nx[i], ay = ny[i], bx = nx[j], by = ny[j];
                PushGlass(ox[i] - ax * d1, oy[i] - ay * d1, -ax * pull1, -ay * pull1, c1);
                PushGlass(ox[j] - bx * d1, oy[j] - by * d1, -bx * pull1, -by * pull1, c1);
                PushGlass(ox[j] - bx * d2, oy[j] - by * d2, -bx * pull2, -by * pull2, c2);
                PushGlass(ox[i] - ax * d1, oy[i] - ay * d1, -ax * pull1, -ay * pull1, c1);
                PushGlass(ox[j] - bx * d2, oy[j] - by * d2, -bx * pull2, -by * pull2, c2);
                PushGlass(ox[i] - ax * d2, oy[i] - ay * d2, -ax * pull2, -ay * pull2, c2);
            }
        }

        public static void Glass(float x, float y, float w, float h, float r, float bend)
        {
            r = Math.Min(r, Math.Min(w, h) / 2f);
            if (glassFailed) { Round(x, y, w, h, r, Theme.Deep.A(225)); return; }
            const uint full = 0xFFFFFFFFu, none = 0x00FFFFFFu;
            const int rings = 6;
            bend = Math.Max(1f, Math.Min(bend, Turn(r) * 0.95f));
            Outline(x, y, w, h, r, r, r, r);
            Use(Paper.Blurred);
            float mx = x + w / 2f, my = y + h / 2f;
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                PushGlass(mx, my, 0, 0, full);
                PushGlass(ox[i] - nx[i] * bend, oy[i] - ny[i] * bend, 0, 0, full);
                PushGlass(ox[j] - nx[j] * bend, oy[j] - ny[j] * bend, 0, 0, full);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) Use(Paper.Sharp);
                for (int i = 0; i < rings; i++)
                {
                    float a = i / (float)rings, b = (i + 1) / (float)rings;
                    float d1 = 0.5f + (bend - 0.5f) * a, d2 = 0.5f + (bend - 0.5f) * b;
                    float p1 = bend * 2.4f * (1 - a) * (1 - a), p2 = bend * 2.4f * (1 - b) * (1 - b);
                    uint c1 = pass == 0 ? full : (uint)(200 * (1 - a) * (1 - a)) << 24 | none;
                    uint c2 = pass == 0 ? full : (uint)(200 * (1 - b) * (1 - b)) << 24 | none;
                    if (i == 0) GlassBand(-0.5f, p1, none, d1, p1, c1);
                    GlassBand(d1, p1, c1, d2, p2, c2);
                }
            }
            Use(Paper.Atlas);
        }

        static readonly float[] lit = new float[Corner * 4];

        public static void Rim(float x, float y, float w, float h, float r, float power)
        {
            Outline(x, y, w, h, r, r, r, r);
            for (int i = 0; i < outline; i++)
            {
                float dot = -(nx[i] * 0.55f + ny[i] * 0.835f);
                lit[i] = power * Theme.Light * (0.13f + (dot > 0 ? 0.87f : 0.5f) * (float)Math.Pow(Math.Abs(dot), 2.4));
            }
            float line = Math.Max(1f, 1.3f * S), glow = Math.Min(9f * S, Math.Min(w, h) / 3f);
            if (Rounding < 1f) glow = Math.Min(glow, Math.Max(line + 1.5f, Turn(Math.Min(r, Math.Min(w, h) / 2f))));
            LitBand(0.5f, 0f, -0.5f, 1f);
            LitBand(-0.5f, 1f, -line, 1f);
            LitBand(-line, 1f, -line - 1f, 0.22f);
            LitBand(-line - 1f, 0.22f, -glow, 0f);
        }

        static void LitBand(float from, float k1, float to, float k2)
        {
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                uint a1 = (uint)(235 * Math.Min(1f, lit[i] * k1)) << 24 | 0x00FFFFFFu;
                uint b1 = (uint)(235 * Math.Min(1f, lit[j] * k1)) << 24 | 0x00FFFFFFu;
                uint a2 = (uint)(235 * Math.Min(1f, lit[i] * k2)) << 24 | 0x00FFFFFFu;
                uint b2 = (uint)(235 * Math.Min(1f, lit[j] * k2)) << 24 | 0x00FFFFFFu;
                Quad(ox[i] + nx[i] * from, oy[i] + ny[i] * from, a1, ox[j] + nx[j] * from, oy[j] + ny[j] * from, b1,
                    ox[j] + nx[j] * to, oy[j] + ny[j] * to, b2, ox[i] + nx[i] * to, oy[i] + ny[i] * to, a2);
            }
        }

        // ---- Lightweight winter snow cap along rounded top edges ----
        static float SnowBump(float t) { return 0.5f + 0.27f * (float)Math.Sin(t * 1.7f + 1f) + 0.23f * (float)Math.Sin(t * 4.1f); }

        public static void SnowCap(float x, float y, float w, float r, float thickness)
        {
            float from = x + r * 0.45f, to = x + w - r * 0.45f, span = to - from;
            if (span <= 8f) return;
            int steps = Math.Max(12, Math.Min(48, (int)(span / (14f * S))));
            uint topC = Theme.White.A(245), botC = new Rgb(198, 218, 246).A(225);
            for (int i = 0; i < steps; i++)
            {
                float q0 = i / (float)steps, q1 = (i + 1) / (float)steps;
                float x0 = from + span * q0, x1 = from + span * q1;
                float e0 = (float)Math.Sqrt(Math.Min(1f, Math.Min(q0, 1f - q0) * 7f));
                float e1 = (float)Math.Sqrt(Math.Min(1f, Math.Min(q1, 1f - q1) * 7f));
                float h0 = thickness * S * e0 * (0.45f + 0.75f * SnowBump(x0 / (26f * S)));
                float h1 = thickness * S * e1 * (0.45f + 0.75f * SnowBump(x1 / (26f * S)));
                float d0 = h0 * (0.25f + 0.45f * SnowBump(x0 / (11f * S) + 3f));
                float d1 = h1 * (0.25f + 0.45f * SnowBump(x1 / (11f * S) + 3f));
                Quad(x0, y - h0, topC, x1, y - h1, topC, x1, y + d1, botC, x0, y + d0, botC);
            }
        }
    }
}
