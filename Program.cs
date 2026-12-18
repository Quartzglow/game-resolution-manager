using System;
using System.Threading;
using System.Windows.Forms;

namespace GameResolutionManager
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool minimized = false;
            foreach (string arg in args)
                if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase)) minimized = true;

            bool createdNew = false;
            using (Mutex mutex = new Mutex(true, "Local\\GameResolutionManager", out createdNew))
            {
                if (!createdNew)
                {
                    if (!minimized)
                        MessageBox.Show("Game Resolution Manager уже запущен.\nПриложение работает в трее.",
                            "Game Resolution Manager", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    ConfigStore.Log("Необработанная ошибка: " + e.Exception.Message);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Exception ex = e.ExceptionObject as Exception;
                    ConfigStore.Log("Критическая ошибка: " + (ex != null ? ex.Message : "unknown"));
                };

                Application.Run(new MainForm(minimized));
            }
        }
    }
}
