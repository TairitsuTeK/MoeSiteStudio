using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    /// <summary>右侧面板：顶部切换「组件基础 / 站点设置」；单击组件时优先显示基础设置。</summary>
    private Border BuildRightPanel()
    {
        var dock = new DockPanel();
        _rightTabHost = new StackPanel { Margin = new Thickness(12, 10, 12, 4) };
        DockPanel.SetDock(_rightTabHost, Dock.Top);
        dock.Children.Add(_rightTabHost);

        var host = new Grid();
        _basicHost = new StackPanel { Margin = new Thickness(14, 2, 10, 14) };
        _basicScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _basicHost, Padding = new Thickness(0, 0, 4, 0),
        };
        host.Children.Add(_basicScroll);
        _siteHost = new StackPanel { Margin = new Thickness(14, 2, 10, 14) };
        _siteScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _siteHost, Padding = new Thickness(0, 0, 4, 0), Visibility = Visibility.Collapsed,
        };
        host.Children.Add(_siteScroll);
        dock.Children.Add(host);

        return new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16),
            Child = dock, Effect = Ui.Shadow(),
        };
    }

    private void ApplyRightMode()
    {
        if (_rightTabHost == null) return;
        _rightTabHost.Children.Clear();
        _rightTabHost.Children.Add(Ui.Seg(_rightMode, new[] { ("block", "🧩 组件"), ("site", "⚙ 站点") }, v =>
        {
            _rightMode = v;
            ApplyRightMode();
        }));
        if (_basicScroll != null) _basicScroll.Visibility = _rightMode == "block" ? Visibility.Visible : Visibility.Collapsed;
        if (_siteScroll != null) _siteScroll.Visibility = _rightMode == "site" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshBasicPanelSafe()
    {
        if (_basicHost == null || _rightMode != "block") return;
        if (_basicHost.IsKeyboardFocusWithin) return;
        RefreshBasicPanel();
    }

    private void RefreshBasicPanel()
    {
        if (_basicHost == null) return;
        _basicHost.Children.Clear();
        var block = BlockById(_blockId);
        if (block == null)
        {
            var empty = Ui.Text("单击组件查看基础设置；双击组件打开详细设置标签页。", 12, Ui.BrMuted, wrap: true);
            empty.Margin = new Thickness(0, 8, 0, 0);
            _basicHost.Children.Add(empty);
            return;
        }
        var type = J.S(block, "type");
        var meta = MetaOf(type);
        var p = PropsOf(block);
        var head = new DockPanel { Margin = new Thickness(0, 4, 0, 8) };
        var advanced = Ui.Btn("详细设置 ↗", true, () => OpenDetailTabFor(_blockId), small: true);
        advanced.Margin = new Thickness(6, 0, 0, 0);
        DockPanel.SetDock(advanced, Dock.Right);
        head.Children.Add(advanced);
        var title = Ui.Text($"🧩 {L.T(meta.Label)}", 14, Ui.BrText, bold: true);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        head.Children.Add(title);
        _basicHost.Children.Add(head);

        AddBasicFields(type, p);
    }
}
