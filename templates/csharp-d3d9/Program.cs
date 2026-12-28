using System;
using System.Threading;
using System.Windows.Forms;

namespace VisualBase
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--shot")
                return D3D9PreviewHost.RunHeadlessTests(args[1]);

            if (args.Length >= 1 && args[0] == "--preview")
            {
                Application.EnableVisualStyles();
                Config.Load(Config.DefaultFolder());
                D3D9PreviewHost.RunInteractive();
                return 0;
            }

            bool first;
            using (var one = new Mutex(true, Brand.MutexName, out first))
            {
                if (!first) return 0;
                Application.EnableVisualStyles();
                Config.Load(Config.DefaultFolder());
                Application.Run(new LauncherForm(new DemoBridge()));
                GC.KeepAlive(one);
            }
            return 0;
        }
    }
}
