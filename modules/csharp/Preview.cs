// GDI+ reference implementation of ICanvas. Renders Winter.cs to a PNG so it can be checked without a game.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MultiVisuals.Effects
{
    sealed class GdiCanvas : ICanvas
    {
        readonly Graphics g;
        public GdiCanvas(Graphics graphics) { g = graphics; g.SmoothingMode = SmoothingMode.AntiAlias; }

        static Color C(uint argb) { return Color.FromArgb(unchecked((int)argb)); }

        public void Disc(float x, float y, float r, uint argb)
        {
            using (var b = new SolidBrush(C(argb))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
        }

        public void Glow(float x, float y, float r, uint argb)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x - r, y - r, r * 2, r * 2);
                using (var b = new PathGradientBrush(path))
                {
                    b.CenterColor = C(argb);
                    b.SurroundColors = new[] { Color.FromArgb(0, C(argb)) };
                    g.FillPath(b, path);
                }
            }
        }

        public void Line(float x1, float y1, float x2, float y2, float width, uint argb)
        {
            using (var p = new Pen(C(argb), width)) g.DrawLine(p, x1, y1, x2, y2);
        }

        public void Triangle(float x1, float y1, float x2, float y2, float x3, float y3, uint argb)
        {
            using (var b = new SolidBrush(C(argb)))
                g.FillPolygon(b, new[] { new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3) });
        }
    }

    static class Preview
    {
        static int Main(string[] args)
        {
            string path = args.Length > 0 ? args[0] : "winter.png";
            using (var picture = new Bitmap(1280, 720, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(picture))
            {
                g.Clear(Color.FromArgb(17, 18, 22));
                var canvas = new GdiCanvas(g);
                var snow = new Snowfall();
                snow.Draw(canvas, 1280, 720, 1f / 60, 0, 0);
                Decor.Garland(canvas, 1280, 1.3f);
                using (var panel = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(panel, 420, 300, 440, 180);
                Decor.SnowCap(canvas, 420, 860, 300, 16, 3, true);

                const int size = 192;
                int[] hat = SantaHat.Pixels(size);
                using (var sprite = new Bitmap(size, size, PixelFormat.Format32bppPArgb))
                {
                    var data = sprite.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                    Marshal.Copy(hat, 0, data.Scan0, hat.Length);
                    sprite.UnlockBits(data);
                    g.DrawImage(sprite, 1000, 480, size, size);
                }
                picture.Save(path, ImageFormat.Png);
            }
            if (SnowNoise.Pixels().Length != SnowNoise.Size * SnowNoise.Size) return 1;
            Console.WriteLine("saved " + path);
            return 0;
        }
    }
}
