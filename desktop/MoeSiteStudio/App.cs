using System.Windows;

namespace MoeSiteStudio;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            Run(args);
        }
        catch (Exception ex)
        {
            Diag.Log("startup fatal: " + ex);
            try { Dlg.Warn(null, "启动失败：" + ex.Message + "\n\n详细信息已写入日志。", "萌站工坊"); }
            catch { MessageBox.Show("启动失败：" + ex.Message + "\n\n详细信息已写入日志。", "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }

    private static void Run(string[] args)
    {
        Prefs.Load();
        Prefs.Apply();
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Resources.MergedDictionaries.Add(Ui.BuildStyles());
        // 防止同一个界面异常在布局循环里反复触发、弹出一堆警告窗口
        string lastErrKey = "";
        int errRepeat = 0;
        app.DispatcherUnhandledException += (s, e) =>
        {
            Diag.Log("dispatcher exception: " + e.Exception);
            e.Handled = true;
            var key = e.Exception.GetType().Name + "|" + e.Exception.Message;
            if (key == lastErrKey) errRepeat++;
            else { lastErrKey = key; errRepeat = 1; }
            if (errRepeat <= 2)
            {
                try { Dlg.Warn(null, e.Exception.Message, L.T("萌站工坊")); }
                catch { MessageBox.Show(e.Exception.Message, L.T("萌站工坊"), MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        };
        var win = new MainWindow();

        // 支持命令行参数 / 快捷方式直接打开已有项目文件夹：MoeSiteStudio.exe "D:\我的项目"
        if (args != null && args.Length > 0)
        {
            var path = args[0];
            try
            {
                var data = Core.Call("project.open", new { path });
                var dir = J.S(data, "dir");
                var project = J.Obj(data, "project");
                if (project != null)
                {
                    win.Remember(dir, J.S(project, "name"));
                    win.OpenEditor(dir, project);
                }
            }
            catch
            {
                // 参数不是有效项目时安静回退到首页
            }
        }
        app.Run(win);
    }
}
