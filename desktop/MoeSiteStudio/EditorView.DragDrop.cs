using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    /// <summary>
    /// WPF 的 OLE 拖放会在鼠标下直接命中元素，并只检查「该元素自身」的 AllowDrop（不会向上找父级）。
    /// 因此拖拽开始时把编辑器可视树内所有元素都临时设为 AllowDrop=true，
    /// 这样拖到结构列表的行/按钮/文字、预览区工具栏等任意位置都能收到 DragOver / Drop 并冒泡到对应处理逻辑。
    /// </summary>
    private void EnableDropEverywhere()
    {
        try { EnableDropRec(this); } catch { }
    }

    private static void EnableDropRec(DependencyObject d)
    {
        if (d == null) return;
        if (d is UIElement ue && !ue.AllowDrop) ue.AllowDrop = true;
        var count = VisualTreeHelper.GetChildrenCount(d);
        for (var i = 0; i < count; i++) EnableDropRec(VisualTreeHelper.GetChild(d, i));
    }
    /// <summary>在编辑器根部（Preview 阶段）统一检测拖拽，避免鼠标移出小方块后丢失 MouseMove 事件。</summary>
    private void OnRootPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (_dragTile != null && _dragPayload is string type)
        {
            var pos = e.GetPosition(this);
            if (Math.Abs(pos.X - _dragStartPoint.X) < 6 && Math.Abs(pos.Y - _dragStartPoint.Y) < 6) return;
            var src = _dragTile;
            _dragTile = null;
            _dragPayload = null;
            Diag.Log("drag start tile: " + type);
            EnableDropEverywhere();
            var data = new DataObject();
            data.SetData("pwb/type", type);
            // 同时放一份文本标记：拖到预览网页（WebView2 子窗口）时由编辑桥 JS 接收
            data.SetData(DataFormats.UnicodeText, "moesite-add:" + type);
            // 拖拽结束后按钮可能补发一次 Click，用该标记避免重复添加
            _suppressTileClick = true;
            try { DragDrop.DoDragDrop(src, data, DragDropEffects.Copy); } catch { }
            Dispatcher.BeginInvoke(new Action(() => _suppressTileClick = false), System.Windows.Threading.DispatcherPriority.Input);
        }
        else if (_dragRow != null && _dragPayload is int from)
        {
            var pos = e.GetPosition(this);
            if (Math.Abs(pos.X - _dragStartPoint.X) < 7 && Math.Abs(pos.Y - _dragStartPoint.Y) < 7) return;
            var src = _dragRow;
            _dragRow = null;
            _dragPayload = null;
            Diag.Log("drag start row: " + from);
            EnableDropEverywhere();
            var data = new DataObject();
            data.SetData("pwb/index", from);
            try { DragDrop.DoDragDrop(src, data, DragDropEffects.Move); } catch { }
        }
    }

    private void OnRootPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        // 普通单击由组件库磁贴按钮自身的 Click 事件添加；这里只清理拖拽状态
        _dragTile = null;
        _dragRow = null;
        _dragPayload = null;
    }

    // ---------- 根部兜底拖放：鼠标落在任何子元素（行、按钮、空白处）都能正确接收 ----------

    private bool IsInBlockList(DragEventArgs e)
    {
        if (_blockListPanel == null) return false;
        var p = e.GetPosition(_blockListPanel);
        return p.X >= 0 && p.Y >= 0 && p.X <= _blockListPanel.ActualWidth && p.Y <= _blockListPanel.ActualHeight;
    }

    private bool IsInWorkspace(DragEventArgs e)
    {
        if (_previewPageHost != null)
        {
            var p = e.GetPosition(_previewPageHost);
            if (p.X >= 0 && p.Y >= 0 && p.X <= _previewPageHost.ActualWidth && p.Y <= _previewPageHost.ActualHeight) return true;
        }
        if (_detailPageHost != null)
        {
            var d = e.GetPosition(_detailPageHost);
            if (d.X >= 0 && d.Y >= 0 && d.X <= _detailPageHost.ActualWidth && d.Y <= _detailPageHost.ActualHeight) return true;
        }
        return false;
    }

    private void OnRootDragOver(object sender, DragEventArgs e)
    {
        if (e.Handled) return;
        var hasType = e.Data.GetDataPresent("pwb/type") && e.Data.GetData("pwb/type") is string t0 && IsKnownBlockType(t0);
        var hasIndex = e.Data.GetDataPresent("pwb/index");
        if (!hasType && !hasIndex) return;
        if (IsInBlockList(e) && !hasType)
        {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
            ShowDropLine(DropRowIndexFor(e.GetPosition(_blockListPanel).Y));
            return;
        }
        if (IsInBlockList(e))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
            ShowDropLine(DropRowIndexFor(e.GetPosition(_blockListPanel).Y));
            return;
        }
        HideDropLine();
        if (hasType && IsInWorkspace(e))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    private void OnRootDrop(object sender, DragEventArgs e)
    {
        if (e.Handled) return;
        if (e.Data.GetDataPresent("pwb/type") && e.Data.GetData("pwb/type") is string type && IsKnownBlockType(type))
        {
            if (IsInBlockList(e))
            {
                var idx = DropBlockIndexFor(e.GetPosition(_blockListPanel).Y);
                HideDropLine();
                e.Handled = true;
                Diag.Log("drop blocklist(root): " + type + " idx=" + idx);
                AddBlock(type, idx);
            }
            else if (IsInWorkspace(e))
            {
                HideDropLine();
                e.Handled = true;
                Diag.Log("drop workspace(root): " + type);
                var blocks = Blocks();
                if (blocks != null) AddBlock(type, blocks.Count);
            }
            return;
        }
        if (e.Data.GetDataPresent("pwb/index") && IsInBlockList(e))
        {
            var raw = e.Data.GetData("pwb/index");
            var from = raw is int i ? i : (raw is string s && int.TryParse(s, out var parsed) ? parsed : -1);
            if (from >= 0)
            {
                var idx = DropBlockIndexFor(e.GetPosition(_blockListPanel).Y);
                HideDropLine();
                e.Handled = true;
                Diag.Log("reorder blocklist(root): " + from + " -> " + idx);
                MoveBlock(from, idx);
            }
        }
    }

    /// <summary>中间工作区（预览区外框、提示条、底部标签栏等 WPF 区域）也接受从组件库拖入：追加到页面末尾。</summary>
    private void AttachAddDrop(UIElement el)
    {
        el.AllowDrop = true;
        el.DragOver += (s, e) =>
        {
            if (e.Data.GetDataPresent("pwb/type") && e.Data.GetData("pwb/type") is string t && IsKnownBlockType(t))
            {
                e.Effects = DragDropEffects.Copy;
                e.Handled = true;
            }
        };
        el.Drop += (s, e) =>
        {
            if (e.Data.GetDataPresent("pwb/type") && e.Data.GetData("pwb/type") is string t && IsKnownBlockType(t))
            {
                e.Handled = true;
                Diag.Log("drop workspace: " + t);
                var blocks = Blocks();
                if (blocks != null) AddBlock(t, blocks.Count);
            }
        };
    }
}
