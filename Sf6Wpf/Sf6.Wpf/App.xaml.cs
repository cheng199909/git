using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace Sf6.Wpf
{
    // ==================== 区域：WPF 入口 ====================
    /* 未处理异常写入 crash.log；已有实例则前置窗口，避免重复启动失败。 */
    public partial class App : Application
    {
        #region 字段

        private const int SwRestore = 9;

        #endregion

        #region 启动

        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            WriteStartLog();
            switch (ActivateOld() ? 1 : 0)
            {
                case 1:
                    Shutdown();
                    break;
                default:
                    base.OnStartup(e);
                    break;
            }
        }

        #endregion

        #region 异常

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            ShowCrash(e.Exception);
            e.Handled = true;
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ShowCrash(e.ExceptionObject as Exception);
        }

        private static void ShowCrash(Exception ex)
        {
            string msg = (ex == null) ? "未知错误" : ex.ToString();
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                File.WriteAllText(path, DateTime.Now + "\r\n" + msg, Encoding.UTF8);
            }
            catch
            {
            }
            MessageBox.Show(msg, "启动失败");
        }

        #endregion

        #region 内部

        private static void WriteStartLog()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "start.log");
                File.WriteAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " start\r\n", Encoding.UTF8);
            }
            catch
            {
            }
        }

        private static bool ActivateOld()
        {
            bool found = false;
            Process me = Process.GetCurrentProcess();
            Process[] all;
            int i;
            Process p;
            try
            {
                all = Process.GetProcessesByName(me.ProcessName);
                for (i = 0; i < all.Length; i++)
                {
                    p = all[i];
                    switch ((p.Id != me.Id) && (p.MainWindowHandle != IntPtr.Zero) ? 1 : 0)
                    {
                        case 1:
                            ShowWindow(p.MainWindowHandle, SwRestore);
                            SetForegroundWindow(p.MainWindowHandle);
                            found = true;
                            break;
                        default:
                            break;
                    }
                }
            }
            catch
            {
                found = false;
            }
            return found;
        }

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int cmd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        #endregion
    }
}
