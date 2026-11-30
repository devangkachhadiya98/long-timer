using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace LongTimer
{
    static class Program
    {
        public static bool Rendering;
        public static bool Testing;
        public static readonly uint ActivityMessage = Native.RegisterWindowMessage("LongTimer.Desktop.Activity.v1");
        public static readonly uint ShowMessage = Native.RegisterWindowMessage("LongTimer.Desktop.Show.v1");
        public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LongTimer", "Data");

        [STAThread]
        static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            if (args.Length >= 2 && args[0] == "--render")
            {
                Rendering = true;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var f = new MainForm(false))
                {
                    f.RenderScreens(args[1], args.Length > 2 ? Int32.Parse(args[2]) : 1220);
                }
                return;
            }
            ToastRegistration.IdentifyProcess();
            if (args.Contains("--verify-notification"))
            {
                Environment.ExitCode = WindowsNotice.VerifyDelivery() ? 0 : 1;
                return;
            }
            bool openActivity = args.Contains(WindowsNotice.OpenActivity);
            bool testing = args.Contains("--test");
            Testing = testing;
            if (!testing)
                ToastRegistration.EnsureRegistered(Application.ExecutablePath);
            if (testing)
                DataDir = Path.Combine(Path.GetTempPath(), "LongTimer-UI-Test");
            bool created;
            using (var mutex = new Mutex(true, "Local\\LongTimer.Desktop.v1" + (testing ? ".Test" : ""), out created))
            {
                if (!created)
                {
                    Native.PostMessage(new IntPtr(0xffff), openActivity ? ActivityMessage : ShowMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => MessageBox.Show(e.Exception.Message, "Long Timer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Application.Run(new MainForm(args.Contains("--tray"), args.Contains("--sign-in"), openActivity));
            }
        }
    }

    static class Native
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);
    }
}
