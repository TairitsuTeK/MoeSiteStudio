using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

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
        Win11.Apply(this, true);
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

    /// <summary>
    /// 应用设置变更（深浅色 / 界面字号 / 代码字号）：重建主题画刷、样式与整个窗口界面（保留编辑器中未保存的修改）。
    /// 注意：WPF 会在模板封存时冻结其中的画刷，因此主题切换不能原地改旧画刷颜色，必须整体重建。
    /// </summary>
    public void ApplyPrefs(bool rebuild = true)
    {
        var ed = _root?.Children.OfType<EditorView>().FirstOrDefault();
        (string Dir, System.Text.Json.Nodes.JsonObject Project, bool Dirty, string SavedAt, string PageId)? snap = null;
        if (ed != null)
        {
            snap = ed.Snapshot();
            ed.Deactivate();
        }
        // 先把旧内容（编辑器视图 / Toast）从旧根节点上取下，
        // 否则重建根节点后 Toast 仍属于旧父级，会抛「元素已经是另一个元素的逻辑子元素」。
        _root?.Children.Clear();
        Prefs.Apply();
        Title = L.T(AppTitle);
        Background = Ui.BrBg;
        FontSize = 13.5 * Ui.FontScale;
        if (_toastText != null) _toastText.FontSize = 13 * Ui.FontScale;
        if (!rebuild)
        {
            Win11.Apply(this, true);
            return;
        }
        if (Application.Current != null)
        {
            Application.Current.Resources.MergedDictionaries.Clear();
            Application.Current.Resources.MergedDictionaries.Add(Ui.BuildStyles());
        }
        BuildShell();
        Win11.Apply(this, true);
        if (snap != null)
        {
            var s = snap.Value;
            var view = new EditorView(this, s.Dir, s.Project, s.Dirty, s.SavedAt, s.PageId);
            _root.Children.Clear();
            _root.Children.Add(view);
            _root.Children.Add(_toast);
            Ui.FadeSlideIn(view, 0, 190);
        }
        else
        {
            ShowLanding();
        }
    }

    private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_closeAnimDone && IsLoaded)
        {
            e.Cancel = true;
            if (_allowClose)
            {
                // 用户已确认退出（或窗口本身没有未保存内容）：播放关闭动画后再真正关闭
                if (!_closeAnimating) PlayCloseAnimation();
                return;
            }
            var editor = _root.Children.OfType<EditorView>().FirstOrDefault();
            if (editor != null && editor.IsDirty)
            {
                if (_closePromptOpen) return;
                _closePromptOpen = true;
                // 关闭事件中不能直接弹模态窗口，延迟到下一轮消息循环再显示
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        var r = Dlg.AskUnsaved(this, "还有未保存的修改", "当前项目还有未保存的修改，退出前要保存吗？",
                            "保存并退出", "直接退出", "继续编辑");
                        if (r == UnsavedChoice.Cancel) return;
                        if (r == UnsavedChoice.Save && !editor.SaveNow()) return;
                        _allowClose = true;
                        Close();
                    }
                    finally
                    {
                        _closePromptOpen = false;
                    }
                }), DispatcherPriority.Normal);
                return;
            }
            if (!_closeAnimating) PlayCloseAnimation();
            return;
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
        var view = new LandingView(this);
        _root.Children.Add(view);
        _root.Children.Add(_toast);
        Ui.FadeSlideIn(view, 10, 200);
    }

    public void OpenEditor(string dir, JsonNode project)
    {
        _root.Children.Clear();
        var view = new EditorView(this, dir, project);
        _root.Children.Add(view);
        _root.Children.Add(_toast);
        Ui.FadeSlideIn(view, 0, 180);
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
