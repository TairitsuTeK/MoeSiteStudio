using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    private void HookMaximize()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0024 && WindowState != WindowState.Minimized)
        {
            var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            mmi.ptMaxPosition.X = 0;
            mmi.ptMaxPosition.Y = 0;
            var wa = SystemParameters.WorkArea;
            var dpi = VisualTreeHelper.GetDpi(this);
            mmi.ptMaxSize.X = (int)Math.Round(wa.Width * dpi.DpiScaleX);
            mmi.ptMaxSize.Y = (int)Math.Round(wa.Height * dpi.DpiScaleY);
            Marshal.StructureToPtr(mmi, lParam, true);
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void ApplyPrefs(bool scaleChanged)
    {
        Prefs.Apply();
        Background = Ui.BrBg;
        FontSize = 13.5 * Ui.FontScale;
        if (!scaleChanged) return;
        var ed = _root.Children.OfType<EditorView>().FirstOrDefault();
        if (ed != null)
        {
            var snap = ed.Snapshot();
            ed.Deactivate();
            _root.Children.Clear();
            _root.Children.Add(new EditorView(this, snap.Dir, snap.Project, snap.Dirty, snap.SavedAt, snap.PageId));
            _root.Children.Add(_toast);
            return;
        }
        if (_root.Children.OfType<LandingView>().Any()) ShowLanding();
    }

    private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        var editor = _root.Children.OfType<EditorView>().FirstOrDefault();
        if (editor != null && editor.IsDirty)
        {
            var r = MessageBox.Show(this, "当前项目还有未保存的修改，退出前要保存吗？\n\n是：保存并退出　否：直接退出　取消：留在编辑器",
                "萌站工坊", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel) { e.Cancel = true; return; }
            if (r == MessageBoxResult.Yes && !editor.SaveNow()) { e.Cancel = true; return; }
        }
        try { Core.Call("preview.stop", null); } catch { }
    }

    public void Toast(string message)
    {
        _toastText.Text = message;
        _toast.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    public void ShowLanding()
    {
        _root.Children.Clear();
        _root.Children.Add(new LandingView(this));
        _root.Children.Add(_toast);
    }

    public void OpenEditor(string dir, JsonNode project)
    {
        _root.Children.Clear();
        _root.Children.Add(new EditorView(this, dir, project));
        _root.Children.Add(_toast);
    }

    /// <summary>把项目记录到「最近打开」（Rust 核心持久化）。</summary>
    public void Remember(string dir, string name)
    {
        try
        {
            Core.Call("recent.add", new { file = RecentFile, path = dir, name = name ?? "" });
        }
        catch
        {
            // 最近列表写入失败不影响主流程
        }
    }
}
