// Engine-independent winter effects: parallax snowfall, a string of lights, snow caps with icicles,
// a Santa hat sprite and the tiling noise texture used by shaders/world_snow.hlsl.
// C# 5, no dependencies. Implement ICanvas with whatever your game draws with.
using System;

namespace MultiVisuals.Effects
{
    /// <summary>Colors are straight (not premultiplied) 0xAARRGGBB. Coordinates are screen pixels, Y down.</summary>
    public interface ICanvas
    {
        void Disc(float x, float y, float radius, uint argb);
        /// <summary>Soft radial falloff from argb in the centre to transparent at the radius.</summary>
        void Glow(float x, float y, float radius, uint argb);
        void Line(float x1, float y1, float x2, float y2, float width, uint argb);
        void Triangle(float x1, float y1, float x2, float y2, float x3, float y3, uint argb);
    }

    public static class Argb
    {
        public static uint Of(int r, int g, int b, float alpha)
        {
            int a = (int)Math.Max(0, Math.Min(255, alpha * 255));
            return (uint)(a << 24 | r << 16 | g << 8 | b);
        }
    }

    /// <summary>Three parallax layers of flakes. Call Draw once per frame.</summary>
    public sealed class Snowfall
    {
        const int Max = 260;
        readonly float[] x = new float[Max], y = new float[Max], depth = new float[Max], size = new float[Max],
            speed = new float[Max], phase = new float[Max], sway = new float[Max];
        float clock;

        /// <summary>0..1 share of the flakes that are drawn.</summary>
        public float Amount = 0.7f;
        /// <summary>0..1 flake size.</summary>
        public float Size = 0.4f;
        /// <summary>Horizontal drift in pixels per second at 720p. Negative blows left.</summary>
        public float Wind;

        public Snowfall() : this(1224) { }

        public Snowfall(int seed)
        {
            var r = new Random(seed);
            for (int i = 0; i < Max; i++)
            {
                x[i] = (float)r.NextDouble(); y[i] = (float)r.NextDouble();
                // layer: 0 far (many, tiny), 1 near (few, big and soft)
                float k = (float)r.NextDouble();
                depth[i] = k < 0.50f ? 0f : (k < 0.83f ? 0.5f : 1f);
                size[i] = 0.65f + (float)r.NextDouble() * 0.7f;
                speed[i] = 0.75f + (float)r.NextDouble() * 0.5f;
                phase[i] = (float)r.NextDouble() * 6.283f;
                sway[i] = 0.5f + (float)r.NextDouble();
            }
        }

        /// <param name="cameraDx">How far the camera moved since the last frame, in screen pixels.</param>
        public void Draw(ICanvas canvas, float width, float height, float dt, float cameraDx, float cameraDy)
        {
            clock += dt;
            float scale = height / 720f;
            // a teleport must not fling the whole sky sideways
            if (Math.Abs(cameraDx) > 300f || Math.Abs(cameraDy) > 300f) cameraDx = cameraDy = 0f;

            int count = (int)(Max * Math.Max(0f, Math.Min(1f, Amount)));
            float grow = 0.6f + Size * 1.2f;
            for (int i = 0; i < count; i++)
            {
                float z = depth[i];
                float parallax = 0.10f + z * 0.55f;
                float px = x[i] * width, py = y[i] * height;
                px += (Wind * (0.5f + z) + (float)Math.Sin(clock * sway[i] + phase[i]) * (10f + 14f * z)) * dt * scale - cameraDx * parallax;
                py += (34f + z * 70f) * speed[i] * dt * scale - cameraDy * parallax;
                if (py > height + 12f) { py -= height + 24f; px = (px + phase[i] * 97f) % width; }
                if (py < -12f) py += height + 24f;
                px = ((px % width) + width) % width;
                x[i] = px / width; y[i] = py / height;

                float radius = size[i] * grow * (1.1f + z * 3.4f) * scale;
                if (z < 0.25f)
                {
                    float twinkle = 0.65f + 0.35f * (float)Math.Sin(clock * 3f + phase[i] * 7f);
                    canvas.Disc(px, py, Math.Max(0.9f, radius), Argb.Of(244, 249, 255, 0.80f * twinkle));
                }
                else if (z < 0.75f)
                {
                    canvas.Glow(px, py, radius * 2.4f, Argb.Of(205, 226, 255, 0.20f));
                    canvas.Disc(px, py, radius, Argb.Of(244, 249, 255, 0.92f));
                }
                else
                {
                    canvas.Glow(px, py, radius * 2.6f, Argb.Of(205, 226, 255, 0.30f));
                    canvas.Disc(px, py, radius * 0.9f, Argb.Of(244, 249, 255, 0.45f));
                }
            }
        }
    }

    /// <summary>Decorations that stick to the screen edge or to UI panels.</summary>
    public static class Decor
    {
        static readonly int[][] Bulbs =
        {
            new[] { 255, 70, 80 }, new[] { 255, 200, 70 }, new[] { 90, 230, 120 }, new[] { 90, 170, 255 }, new[] { 255, 120, 220 }
        };

        /// <summary>A sagging string of blinking lights along the top edge.</summary>
        public static void Garland(ICanvas canvas, float width, float time)
        {
            int segments = Math.Max(3, (int)(width / 260f));
            float segmentWidth = width / segments;
            int bulb = 0;
            for (int s = 0; s < segments; s++)
            {
                float x0 = s * segmentWidth;
                float sag = 24f + 8f * (float)Math.Sin(s * 1.7f);
                float px = x0, py = 0f;
                for (int i = 1; i <= 24; i++)
                {
                    float u = i / 24f;
                    float nx = x0 + segmentWidth * u, ny = 4f * u * (1f - u) * sag + 2f;
                    canvas.Line(px, py, nx, ny, 2f, Argb.Of(18, 70, 40, 0.9f));
                    px = nx; py = ny;
                }
                int bulbs = Math.Max(3, (int)(segmentWidth / 52f));
                for (int b = 1; b <= bulbs; b++, bulb++)
                {
                    float u = b / (bulbs + 1f);
                    float bx = x0 + segmentWidth * u, by = 4f * u * (1f - u) * sag + 9f;
                    int[] c = Bulbs[bulb % Bulbs.Length];
                    float t = 0.55f + 0.45f * (float)Math.Sin(time * 2.4f + bulb * 1.3f);
                    canvas.Line(bx, by - 7f, bx, by - 3f, 3f, Argb.Of(20, 40, 30, 0.9f));
                    canvas.Glow(bx, by, 24f, Argb.Of(c[0], c[1], c[2], 0.30f * t));
                    canvas.Disc(bx, by, 4.2f, Argb.Of(c[0], c[1], c[2], 0.55f + 0.45f * t));
                    canvas.Disc(bx - 1.2f, by - 1.4f, 1.4f, Argb.Of(255, 255, 255, 0.65f * t));
                }
            }
        }

        /// <summary>A snow drift lying on the top edge of a panel, sloping down at both ends.</summary>
        public static void SnowCap(ICanvas canvas, float left, float right, float top, float thickness, int seed, bool icicles)
        {
            if (right - left < 30) return;
            float ramp = Math.Min((right - left) * 0.5f, Math.Max(thickness * 5f, 28f));
            float step = Math.Max(1.2f, thickness * 0.22f);
            for (int pass = 0; pass < 2; pass++)
            {
                for (float x = left; x <= right; x += step)
                {
                    float t = Math.Min((x - left) / ramp, (right - x) / ramp);
                    float f = t >= 1f ? 1f : (t <= 0f ? 0f : t * t * (3f - 2f * t));
                    float n = 0.5f + 0.5f * (float)(Math.Sin(x * 0.09 + seed) * 0.6 + Math.Sin(x * 0.031 + seed * 2.3) * 0.4);
                    float radius = thickness * (0.62f + 0.38f * n) * f * 0.5f;
                    if (radius < 0.25f) continue;
                    float alpha = Math.Min(1f, 0.25f + 0.75f * f);
                    if (pass == 0) canvas.Disc(x, top - radius, radius * 1.10f + 0.5f * f, Argb.Of(172, 198, 236, alpha * 0.85f));
                    else canvas.Disc(x, top - radius, radius, Argb.Of(249, 252, 255, alpha));
                }
            }
            if (!icicles) return;
            int k = 0;
            for (float x = left + ramp * 0.8f; x < right - ramp * 0.8f; x += 24 + (seed + k * 7) % 16, k++)
            {
                if (k % 3 == 1) continue;
                float length = 6f + ((seed * 13 + k * 29) % 17), y = top - 1f;
                canvas.Triangle(x - 3.5f, y, x + 3.5f, y, x, y + length, Argb.Of(214, 234, 255, 0.88f));
                canvas.Line(x - 1f, y + 1, x - 0.3f, y + length * 0.55f, 1f, Argb.Of(249, 252, 255, 0.75f));
            }
        }
    }

    /// <summary>
    /// A Santa hat rasterised once with supersampling: a drooping cone, a fur brim and a pom-pom.
    /// The anchor (centre of the brim) is at (size * 0.5, size * 0.77); the brim is size * 0.69 wide.
    /// </summary>
    public static class SantaHat
    {
        const int Steps = 110;

        /// <summary>size x size pixels, row by row, premultiplied 0xAARRGGBB.</summary>
        public static int[] Pixels(int size)
        {
            var cx = new float[Steps]; var cy = new float[Steps]; var cr = new float[Steps];
            for (int i = 0; i < Steps; i++)
            {
                float u = i / (Steps - 1f), v = 1f - u;
                cx[i] = v * v * 96f + 2f * v * u * 92f + u * u * 24f;
                cy[i] = v * v * 150f + 2f * v * u * 38f + u * u * 84f;
                cr[i] = 52f + (8f - 52f) * (float)Math.Pow(u, 0.85);
            }
            int ss = size >= 192 ? 2 : 3;
            float k = size / 192f, n = ss * ss;
            var data = new int[size * size];
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float sr, sg, sb;
                            if (!Sample((px + (sx + 0.5f) / ss) / k, (py + (sy + 0.5f) / ss) / k, cx, cy, cr, out sr, out sg, out sb)) continue;
                            r += sr; g += sg; b += sb; a += 255f;
                        }
                    data[py * size + px] = (int)(a / n) << 24 | (int)(r / n) << 16 | (int)(g / n) << 8 | (int)(b / n);
                }
            return data;
        }

        static bool Sample(float x, float y, float[] cx, float[] cy, float[] cr, out float red, out float green, out float blue)
        {
            // pom-pom
            float dx = x - 24f, dy = y - 84f;
            if (dx * dx + dy * dy <= 17f * 17f)
            {
                float shade = Math.Max(0f, Math.Min(1f, 0.5f + (dx * 0.5f + dy * 0.8f) / 34f));
                red = 255f - 38f * shade * shade; green = 255f - 22f * shade * shade; blue = 255f - 6f * shade * shade;
                return true;
            }
            // fur brim (rounded rectangle)
            float qx = Math.Abs(x - 96f) - 49f, qy = Math.Abs(y - 148f);
            float ox = Math.Max(qx, 0f);
            if ((float)Math.Sqrt(ox * ox + qy * qy) + Math.Min(Math.Max(qx, qy), 0f) - 17f <= 0f)
            {
                float t = Math.Max(0f, Math.Min(1f, (y - 131f) / 34f));
                t *= t;
                red = 255f - 40f * t; green = 255f - 26f * t; blue = 255f - 8f * t;
                return true;
            }
            // cone: a tube of varying radius around a curve, cut flat at the base
            if (y <= 152f)
            {
                float best = float.MaxValue;
                int at = 0;
                for (int i = 0; i < Steps; i++)
                {
                    float ex = x - cx[i], ey = y - cy[i];
                    float d = (float)Math.Sqrt(ex * ex + ey * ey) - cr[i];
                    if (d < best) { best = d; at = i; }
                }
                if (best <= 0f)
                {
                    float nx = (x - cx[at]) / cr[at], ny = (y - cy[at]) / cr[at];
                    float k = Math.Max(0f, Math.Min(1f, 0.55f - 0.45f * (nx * 0.55f + ny * 0.85f)));
                    red = 146f + 68f * k; green = 16f + 18f * k; blue = 30f + 18f * k;
                    if (k > 0.82f)
                    {
                        float h = (k - 0.82f) / 0.18f * 0.42f;
                        red += (248f - red) * h; green += (98f - green) * h; blue += (104f - blue) * h;
                    }
                    if (y > 128f)
                    {
                        float d = 1f - Math.Min(1f, (y - 128f) / 24f) * 0.38f;
                        red *= d; green *= d; blue *= d;
                    }
                    return true;
                }
            }
            red = green = blue = 0f;
            return false;
        }
    }

    /// <summary>Tiling value noise for shaders/world_snow.hlsl (s1) and the water waves in depth_post.hlsl (s6).</summary>
    public static class SnowNoise
    {
        public const int Size = 256;

        /// <summary>Size x Size, 0xAARRGGBB: rgb is the snow tint with sparkles, alpha is the coverage noise.</summary>
        public static uint[] Pixels()
        {
            const int n = Size;
            var random = new Random(7);
            var sum = new float[n * n];
            float lo = float.MaxValue, hi = float.MinValue;
            for (int cells = 4, step = 0; step < 6; cells *= 2, step++)
            {
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = (float)random.NextDouble();
                float power = (float)Math.Pow(0.62, step);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float fx = x * cells / (float)n, fy = y * cells / (float)n;
                        int ix = (int)fx, iy = (int)fy, jx = (ix + 1) % cells, jy = (iy + 1) % cells;
                        float u = fx - ix, v = fy - iy;
                        u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
                        sum[y * n + x] += power * ((grid[iy * cells + ix] * (1 - u) + grid[iy * cells + jx] * u) * (1 - v)
                            + (grid[jy * cells + ix] * (1 - u) + grid[jy * cells + jx] * u) * v);
                    }
            }
            foreach (float s in sum) { lo = Math.Min(lo, s); hi = Math.Max(hi, s); }
            var pixels = new uint[n * n];
            for (int i = 0; i < pixels.Length; i++)
            {
                float s = (sum[i] - lo) / (hi - lo);
                float white = 0.8f + 0.2f * s + (random.Next(90) == 0 ? 0.15f : 0);
                pixels[i] = Argb.Of((int)Math.Min(255, 246 * white), (int)Math.Min(255, 250 * white),
                    (int)Math.Min(255, 255 * (0.35f + 0.65f * white)), s * 127 / 255f);
            }
            return pixels;
        }
    }
}
