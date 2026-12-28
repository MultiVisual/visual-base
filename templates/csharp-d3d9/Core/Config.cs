using System;
using System.Collections.Generic;
using System.IO;

namespace VisualBase
{
    /// <summary>INI settings with clamped ranges and debounced auto-save under %AppData%\MultiVisuals.</summary>
    static class Config
    {
        static readonly Dictionary<string, int> values = new Dictionary<string, int>
        {
            // Theme & glass appearance
            { "palette", 0 }, { "theme_move", 0 }, { "theme_speed", 100 },
            { "menu_tint", 50 }, { "menu_dark", 50 }, { "menu_round", 100 }, { "menu_bend", 50 },
            { "menu_light", 50 }, { "menu_glow", 50 }, { "menu_back", 1 }, { "menu_shade", 0 },
            { "menu_edge", 0 }, { "menu_size", 100 }, { "menu_show", 0 },
            { "cursor_kind", 0 }, { "cursor_trail", 0 }, { "winter_menu", 1 },

            // Purely visual / HUD settings
            { "water", 1 }, { "water_left", 160 }, { "water_top", 220 },
            { "info", 1 }, { "info_left", 160 }, { "info_top", 1200 },
            { "cross", 1 }, { "cross_shape", 0 }, { "cross_size", 11 }, { "cross_width", 2 },
            { "cross_gap", 45 }, { "cross_edge", 1 },
            { "vignette", 0 }, { "vignette_power", 45 },
            { "tint", 0 }, { "tint_power", 12 },
            { "snow", 1 }, { "snow_amount", 45 }
        };

        static Config()
        {
            for (int i = 0; i < Theme.Parts.Length; i++)
            {
                string key = "c_" + Theme.Parts[i];
                values[key] = 0;
                for (int n = 1; n < 3; n++)
                {
                    values[key + n + "_h"] = (n == 1 ? 190 : 285) + i * 24 % 75;
                    values[key + n + "_s"] = 75;
                    values[key + n + "_v"] = 100;
                }
            }
        }

        static string path;
        static int changedAt;
        static bool changed;

        public static string DefaultFolder()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(Path.Combine(appData, "MultiVisuals"), Brand.DataFolderName);
            Directory.CreateDirectory(Path.Combine(dir, "configs"));
            return dir;
        }

        public static int Get(string key)
        {
            int v;
            return values.TryGetValue(key, out v) ? v : 0;
        }

        public static bool On(string key) { return Get(key) != 0; }

        public static void Set(string key, int value)
        {
            if (!values.ContainsKey(key) || values[key] == value) return;
            values[key] = value;
            changed = true;
            changedAt = Environment.TickCount;
        }

        public static void Load(string folder)
        {
            Log.Folder = folder;
            path = Path.Combine(folder, Brand.IniFileName);
            if (!File.Exists(path)) return;
            Apply(File.ReadAllLines(path));
            changed = false;
        }

        public static void Apply(string[] lines)
        {
            foreach (string line in lines)
            {
                int eq = line.IndexOf('=');
                int value;
                if (eq > 0)
                {
                    string k = line.Substring(0, eq).Trim();
                    if (values.ContainsKey(k) && int.TryParse(line.Substring(eq + 1).Trim(), out value))
                        Set(k, Limit(k, value));
                }
            }
        }

        static readonly Dictionary<string, int> kinds = new Dictionary<string, int>
        {
            { "cross_shape", 8 }, { "theme_move", 3 }, { "menu_back", 5 }, { "menu_show", 3 }, { "cursor_kind", 3 }
        };

        public static int Limit(string key, int v)
        {
            int lo = 0, hi = 10000;
            if (key == "palette") hi = Theme.Own;
            else if (key.StartsWith("c_"))
            {
                hi = key.EndsWith("_h") ? 360 : (key.EndsWith("_s") || key.EndsWith("_v")) ? 100 : 2;
                if (key.EndsWith("_v")) lo = 8;
            }
            else if (key == "theme_speed") hi = 300;
            else if (key == "menu_size") { lo = 80; hi = 125; }
            else if (key == "cross_gap") hi = 150;
            else if (key == "cross_size") { lo = 4; hi = 24; }
            else if (key == "cross_width") { lo = 1; hi = 5; }
            else if (kinds.ContainsKey(key)) hi = kinds[key] - 1;
            else if (key.StartsWith("menu_") || key.EndsWith("_power") || key == "snow_amount") hi = 100;
            return Math.Max(lo, Math.Min(hi, v));
        }

        public static string[] Lines()
        {
            var lines = new List<string>();
            foreach (KeyValuePair<string, int> pair in values) lines.Add(pair.Key + "=" + pair.Value);
            return lines.ToArray();
        }

        public static void SaveIfNeeded(bool now)
        {
            if (string.IsNullOrEmpty(path) || !changed || (!now && Environment.TickCount - changedAt < 1000)) return;
            changed = false;
            try { File.WriteAllLines(path, Lines()); }
            catch (Exception e) { Log.Write("settings not saved: " + e.Message); }
        }
    }

    static class Log
    {
        public static string Folder;

        public static void Write(string text)
        {
            if (string.IsNullOrEmpty(Folder)) return;
            try
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(Path.Combine(Folder, Brand.LogFileName), DateTime.Now.ToString("HH:mm:ss ") + text + "\r\n");
            }
            catch (Exception) { }
        }
    }
}
