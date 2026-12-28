using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace VisualBase
{
    /// <summary>Frame timing and exponential value smoothing for UI animations.</summary>
    static class Anim
    {
        static readonly Stopwatch watch = Stopwatch.StartNew();
        static readonly Dictionary<string, float> values = new Dictionary<string, float>();
        static double last;

        public static float Dt = 1f / 60f;
        public static double Now;

        public static void Tick()
        {
            double cur = watch.Elapsed.TotalSeconds;
            Dt = last > 0 ? Math.Min(0.05f, Math.Max(0.001f, (float)(cur - last))) : 1f / 60f;
            last = cur;
            Now = cur;
        }

        public static float Smooth(string id, float target, float speed)
        {
            float v;
            if (!values.TryGetValue(id, out v)) v = target;
            v += (target - v) * Math.Min(1f, speed * Dt);
            if (Math.Abs(target - v) < 0.002f) v = target;
            values[id] = v;
            return v;
        }

        public static void Set(string id, float value) { values[id] = value; }
        public static void Reset() { values.Clear(); }
    }
}
