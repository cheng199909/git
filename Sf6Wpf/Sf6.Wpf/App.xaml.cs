using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace Sf6.Wpf
{
    // ==================== 区域：WPF 入口 ====================
    /* 未处理异常写入 crash.log。允许多开，各实例使用不同串口。 */
    public partial class App : Application
    {
        #region 启动

        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            WriteStartLog();
            base.OnStartup(e);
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
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " start\r\n", Encoding.UTF8);
            }
            catch
            {
            }
        }

        #endregion
    }
}
