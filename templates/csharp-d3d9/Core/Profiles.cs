using System;
using System.Collections.Generic;
using System.IO;

namespace VisualBase
{
    /// <summary>Named shareable INI profiles stored in configs\.</summary>
    static class Profiles
    {
        public static List<string> List = new List<string>();
        public static string Current, Note;

        public static string Folder { get { return Path.Combine(Log.Folder ?? Config.DefaultFolder(), "configs"); } }
        static string At(string name) { return Path.Combine(Folder, name + ".ini"); }

        public static bool Good(char c) { return c >= 32 && c != 127 && Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0 && c != '.'; }

        public static string Clean(string name)
        {
            string s = "";
            foreach (char c in name ?? "") if (Good(c)) s += c;
            s = s.Trim();
            string big = s.ToUpperInvariant();
            if (big == "CON" || big == "PRN" || big == "AUX" || big == "NUL" ||
                (big.Length == 4 && (big.StartsWith("COM") || big.StartsWith("LPT"))))
                return s + "_";
            return s;
        }

        public static void Scan()
        {
            var list = new List<string>();
            Try(delegate
            {
                Directory.CreateDirectory(Folder);
                foreach (string f in Directory.GetFiles(Folder, "*.ini")) list.Add(Path.GetFileNameWithoutExtension(f));
            });
            list.Sort(StringComparer.CurrentCultureIgnoreCase);
            List = list;
        }

        static bool Try(Action what)
        {
            try { what(); return true; }
            catch (Exception e) { Note = "Не получилось: " + e.Message; Log.Write("config file error: " + e.Message); return false; }
        }

        public static string Fresh()
        {
            for (int i = 1; ; i++)
                if (!List.Exists(n => string.Equals(n, "Конфиг " + i, StringComparison.OrdinalIgnoreCase)))
                    return "Конфиг " + i;
        }

        public static void Save(string name)
        {
            name = Clean(name);
            if (name == "") name = Fresh();
            if (!Try(delegate { Directory.CreateDirectory(Folder); File.WriteAllLines(At(name), Config.Lines()); })) return;
            Current = name;
            Note = "«" + name + "» сохранён";
            Scan();
        }

        public static void Load(string name)
        {
            string[] lines = null;
            if (!Try(delegate { lines = File.ReadAllLines(At(name)); })) return;
            Config.Apply(lines);
            Current = name;
            Note = "«" + name + "» загружен";
        }

        public static void Rename(string from, string to)
        {
            to = Clean(to);
            if (to == "" || to == from) return;
            if (!string.Equals(from, to, StringComparison.OrdinalIgnoreCase) && File.Exists(At(to)))
            {
                Note = "«" + to + "» уже есть";
                return;
            }
            if (!Try(delegate { File.Move(At(from), At(to)); })) return;
            if (Current == from) Current = to;
            Note = "Теперь это «" + to + "»";
            Scan();
        }

        public static void Delete(string name)
        {
            if (!Try(delegate { File.Delete(At(name)); })) return;
            if (Current == name) Current = null;
            Note = "«" + name + "» удалён";
            Scan();
        }

        public static void OpenFolder()
        {
            Try(delegate { Directory.CreateDirectory(Folder); System.Diagnostics.Process.Start("explorer.exe", "\"" + Folder + "\""); });
        }
    }
}
