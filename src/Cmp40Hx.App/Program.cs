using System;
using System.Windows.Forms;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    internal static class Program
    {
        /// <summary>Folder that holds the config, log, drivers and unlocker (the exe's own folder by default).</summary>
        internal static AppPaths Paths { get; private set; }

        internal static ILog Log { get; private set; }

        [STAThread]
        private static int Main(string[] args)
        {
            if (!Environment.Is64BitOperatingSystem || !Environment.Is64BitProcess)
            {
                MessageBox.Show(Strings.Need64Bit, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            Paths = new AppPaths(ParseHome(args) ?? AppDomain.CurrentDomain.BaseDirectory);
            Log = new FileLog(Paths.LogFile);
            Log.Write("Start CMP40HX Toolkit " + typeof(Program).Assembly.GetName().Version + ", home=" + Paths.Root);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        /// <summary>
        /// Optional "--home &lt;folder&gt;" (or --home=&lt;folder&gt;) points the app at another toolkit folder,
        /// for example the PowerShell version's folder, to test against its real settings.
        /// </summary>
        private static string ParseHome(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--home", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    return args[i + 1];
                }
                const string prefix = "--home=";
                if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i].Substring(prefix.Length).Trim('"');
                }
            }
            return null;
        }
    }
}
