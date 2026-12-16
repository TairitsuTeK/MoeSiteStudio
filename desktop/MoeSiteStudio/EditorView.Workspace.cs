using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    /// <summary>中间工作区：上面显示「预览页」或「组件详细设置页」，底部是标签栏（预览页 + 已打开的各组件设置标签，中键可关闭）。</summary>
    private Grid BuildWorkspace()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var host = new Grid();
        _previewPageHost = new Grid();
        _previewPageHost.Children.Add(BuildPreviewArea());
        host.Children.Add(_previewPageHost);
        _detailPageHost = BuildDetailPage();
        _detailPageHost.Visibility = Visibility.Collapsed;
        host.Children.Add(_detailPageHost);
        root.Children.Add(host);

        var bar = new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
            Padding = new Thickness(5, 4, 5, 4), Margin = new Thickness(0, 8, 0, 0),
        };
        var scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        _workspaceTabsHost = new StackPanel { Orientation = Orientation.Horizontal };
        scroll.Content = _workspaceTabsHost;
        bar.Child = scroll;
        SetRow(bar, 1);
        root.Children.Add(bar);
        AttachAddDrop(root);
        AttachAddDrop(_previewPageHost);
        return root;
    }

    private Border BuildDetailPage()
    {
        var root = new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
            Effect = Ui.Shadow(10, 2, 0.06),
        };
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var head = new DockPanel { Margin = new Thickness(16, 12, 12, 4) };
        var hint = Ui.Text("修改实时生效 · 中键关闭标签页", 11, Ui.BrMuted);
        hint.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(hint, Dock.Right);
        head.Children.Add(hint);
        _detailTitle = Ui.Text("", 15, Ui.BrText, bold: true);
        _detailTitle.TextTrimming = TextTrimming.CharacterEllipsis;
        head.Children.Add(_detailTitle);
        grid.Children.Add(head);
        // 自定义标签栏（WrapPanel 自动换行，避免标签按钮互相遮挡重叠）
        _detailTabBar = new WrapPanel { Margin = new Thickness(12, 4, 12, 0) };
        SetRow(_detailTabBar, 1);
        grid.Children.Add(_detailTabBar);
        _detailTabContent = new ContentControl { Margin = new Thickness(12, 0, 12, 10), Focusable = false };
        SetRow(_detailTabContent, 2);
        grid.Children.Add(_detailTabContent);
        root.Child = grid;
        return root;
    }

    private void RefreshWorkspaceTabs()
    {
        if (_workspaceTabsHost == null) return;
        _workspaceTabsHost.Children.Clear();
        _workspaceTabsHost.Children.Add(MakeWorkspaceTab("", "🖥 预览页", false, null));
        foreach (var id in _openTabs.ToList())
        {
            var b = BlockById(id);
            if (b == null)
            {
                _openTabs.Remove(id);
                continue;
            }
            var meta = MetaOf(J.S(b, "type"));
            var tabId = id;
            _workspaceTabsHost.Children.Add(MakeWorkspaceTab(id, $"{meta.Glyph} {L.T(meta.Label)}", true, () => CloseDetailTab(tabId)));
        }
    }

    private Border MakeWorkspaceTab(string id, string label, bool closable, Action onClose)
    {
        var active = _activeTab == id;
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = L.T(label), FontSize = 12.5 * Ui.FontScale, FontWeight = active ? FontWeights.Bold : FontWeights.SemiBold,
            Foreground = active ? Ui.BrPrimaryStrong : Ui.BrText, VerticalAlignment = VerticalAlignment.Center,
        });
        if (closable)
        {
            var x = new TextBlock { Text = "✕", FontSize = 10, Margin = new Thickness(8, 0, 0, 0), Foreground = Ui.BrMuted, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(x);
            x.MouseLeftButtonDown += (s, e) => { e.Handled = true; onClose?.Invoke(); };
        }
        var tab = new Border
        {
            Child = sp, Padding = new Thickness(11, 5, 11, 5), Margin = new Thickness(0, 0, 5, 0), CornerRadius = new CornerRadius(9),
            Cursor = Cursors.Hand, Background = active ? Ui.BrPrimarySoft : Brushes.Transparent,
            BorderBrush = active ? Ui.BrPrimary : Brushes.Transparent, BorderThickness = new Thickness(1),
            ToolTip = closable ? L.T("左键切换 · 中键关闭此标签页") : L.T("实时预览页面"),
        };
        tab.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            SwitchWorkspace(id);
        };
        if (closable)
        {
            tab.MouseDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Middle)
                {
                    e.Handled = true;
                    onClose?.Invoke();
                }
            };
        }
        tab.MouseEnter += (s, e) => { if (!active) tab.Background = Ui.BrHover; };
        tab.MouseLeave += (s, e) => { if (!active) tab.Background = Brushes.Transparent; };
        Ui.AddHoverScale(tab, 1.04, 120);
        return tab;
    }
}
