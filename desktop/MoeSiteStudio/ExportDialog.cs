using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MoeSiteStudio;

/// <summary>导出对话框：选择目标文件夹 → 导出静态网站 → 打开文件夹 / 浏览器打开。</summary>
public class ExportDialog : Window
{
    private readonly EditorView _editor;
    private readonly TextBox _targetBox;
    private readonly TextBlock _status;
    private readonly TextBlock _files;
    private readonly StackPanel _resultActions;
    private string _indexHtml = "";

    public ExportDialog(EditorView editor, Window owner, string projectDir)
    {
        _editor = editor;
        Title = L.T("导出网站");
        Owner = owner;
        Width = 620;
        Height = 520;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.BrBg;
        FontFamily = owner.FontFamily;
        FontSize = 13.5;

        var root = new StackPanel { Margin = new Thickness(22, 16, 22, 16) };
        root.Children.Add(Ui.Text("📦 导出静态网站", 21, Ui.BrText, bold: true));
        var sub = Ui.Text("导出的文件全部是本地静态网页，可以直接双击打开，也可以上传到任何静态托管空间。", 12.5, Ui.BrMuted, wrap: true);
        sub.Margin = new Thickness(0, 4, 0, 12);
        root.Children.Add(sub);

        _targetBox = Ui.Input(Path.Combine(projectDir, "export"));
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(_targetBox);
        var change = Ui.Btn("更改…", false, () =>
        {
            var start = Directory.Exists(_targetBox.Text) ? _targetBox.Text : projectDir;
            var dlg = new OpenFolderDialog { Title = L.T("选择导出位置"), InitialDirectory = Directory.Exists(start) ? start : null };
            if (dlg.ShowDialog(this) == true) _targetBox.Text = dlg.FolderName;
        }, small: true);
        change.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(change, 1);
        row.Children.Add(change);
        root.Children.Add(Ui.Field("导出到文件夹", row, "目标文件夹里的同名文件会被覆盖（不会改动项目文件夹）"));

        var run = Ui.Btn("🚀 开始导出", true, RunExport);
        run.HorizontalAlignment = HorizontalAlignment.Left;
        run.Padding = new Thickness(22, 9, 22, 9);
        root.Children.Add(run);

        _status = Ui.Text("", 13, Ui.BrText, bold: true, wrap: true);
        _status.Margin = new Thickness(0, 12, 0, 4);
        root.Children.Add(_status);

        _files = new TextBlock { FontSize = 11.5, Foreground = Ui.BrMuted, TextWrapping = TextWrapping.Wrap, LineHeight = 19 };
        root.Children.Add(new ScrollViewer { Height = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _files, Margin = new Thickness(0, 2, 0, 8) });

        _resultActions = new StackPanel { Orientation = Orientation.Horizontal };
        _resultActions.Children.Add(Ui.Btn("📂 打开文件夹", false, () => OpenTarget(Path.GetDirectoryName(_indexHtml ?? "")), small: false));
        var openBrowser = Ui.Btn("🌐 在浏览器中打开", false, () =>
        {
            if (File.Exists(_indexHtml)) Process.Start(new ProcessStartInfo(_indexHtml) { UseShellExecute = true });
        }, small: false);
        openBrowser.Margin = new Thickness(8, 0, 0, 0);
        _resultActions.Children.Add(openBrowser);
        var close = Ui.Btn("关闭", false, Close, small: false);
        close.Margin = new Thickness(8, 0, 0, 0);
        _resultActions.Children.Add(close);
        _resultActions.Visibility = Visibility.Collapsed;
        root.Children.Add(_resultActions);
        Content = root;
    }

    private void RunExport()
    {
        var target = _targetBox.Text.Trim();
        if (string.IsNullOrEmpty(target))
        {
            _status.Foreground = Ui.BrDanger;
            _status.Text = L.T("请先选择导出文件夹");
            return;
        }
        try
        {
            var res = _editor.ExportTo(target);
            _indexHtml = J.S(res, "indexHtml");
            var targetDir = J.S(res, "targetDir");
            var files = J.Arr(res, "files");
            var count = files?.Count ?? 0;
            _status.Foreground = Ui.BrOk;
            _status.Text = L.IsEn
                ? $"✓ Export succeeded! {count} files, {FormatSize(NumberOf(res["totalBytes"]))} total"
                : $"✓ 导出成功！共 {count} 个文件，合计 {FormatSize(NumberOf(res["totalBytes"]))}";
            var sb = new StringBuilder();
            sb.AppendLine(L.T("输出目录：") + targetDir);
            if (files != null)
                foreach (var fn in files)
                {
                    if (fn is not JsonObject f) continue;
                    var fsz = FormatSize(NumberOf(f["bytes"]));
                    sb.AppendLine(L.IsEn ? $"  · {J.S(f, "path")} ({fsz})" : $"  · {J.S(f, "path")}（{fsz}）");
                }
            _files.Text = sb.ToString();
            var report = J.Obj(res, "report");
            var warns = report != null ? (J.Arr(report, "warnings")?.Count ?? 0) : 0;
            if (warns > 0) _status.Text += L.IsEn ? $" ({warns} hints, safe to ignore)" : $"（有 {warns} 条小提示，不影响使用）";
            _resultActions.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            _status.Foreground = Ui.BrDanger;
            _status.Text = L.T("导出失败：") + ex.Message;
            _resultActions.Visibility = Visibility.Collapsed;
        }
    }

    private static long NumberOf(JsonNode n)
    {
        if (n is JsonValue v)
        {
            if (v.TryGetValue<long>(out var l)) return l;
            if (v.TryGetValue<double>(out var d)) return (long)d;
            if (v.TryGetValue<int>(out var i)) return i;
        }
        return 0;
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return bytes + " B";
        if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
        return (bytes / 1024.0 / 1024.0).ToString("0.00") + " MB";
    }

    private void OpenTarget(string folder)
    {
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true }); } catch { }
    }
}