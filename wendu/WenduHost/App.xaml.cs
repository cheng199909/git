using System.Linq;
using System.Windows;

namespace WenduHost
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            string err;
            if (!Proto.Check(out err))
            {
                MessageBox.Show(err, "温度上位机");
                Shutdown(1);
                return;
            }
            if ((e.Args != null) && e.Args.Any(a => a == "--check"))
            {
                Shutdown(0);
                return;
            }
            base.OnStartup(e);
            var win = new MainWindow();
            win.Show();
        }
    }
}
