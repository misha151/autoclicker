using System;
using System.Threading;
using System.Windows.Forms;

namespace SimpleAutoClicker
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\SimpleAutoClicker.SingleInstance", out created))
            {
                if (!created) return;
                NativeMethods.DisablePowerThrottling();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
