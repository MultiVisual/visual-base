using System;

namespace VisualBase
{
    struct Rgb
    {
        public float R, G, B;
        public Rgb(float r, float g, float b) { R = r; G = g; B = b; }

        public static Rgb Mix(Rgb a, Rgb b, float t)
        {
            return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        public uint A(float alpha)
        {
            uint a = (uint)Math.Max(0, Math.Min(255, alpha));
            return a << 24 | (uint)Math.Max(0, Math.Min(255, R)) << 16 | (uint)Math.Max(0, Math.Min(255, G)) << 8 | (uint)Math.Max(0, Math.Min(255, B));
        }

        public static Rgb operator *(Rgb c, float k)
        {
            return new Rgb(Math.Min(255, c.R * k), Math.Min(255, c.G * k), Math.Min(255, c.B * k));
        }

        public uint Solid { get { return A(255); } }
    }
}
