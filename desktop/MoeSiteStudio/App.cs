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
            MessageBox.Show("启动失败：" + ex.Message + "\n\n详细信息已写入日志。", "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void Run(string[] args)
    {
        Prefs.Load();
        Prefs.Apply();
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Resources.MergedDictionaries.Add(Ui.BuildStyles());
        app.DispatcherUnhandledException += (s, e) =>
        {
            Diag.Log("dispatcher exception: " + e.Exception);
            MessageBox.Show(e.Exception.Message, "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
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
