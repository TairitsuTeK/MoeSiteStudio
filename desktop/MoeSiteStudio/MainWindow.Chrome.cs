using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MoeSiteStudio;

public partial class MainWindow
{
    private Border BuildTitleBar()
    {
        // 标题栏与下方内容使用同一背景色且不画分隔线，无缝融合
        var bar = new Border { Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Background = Brushes.Transparent };
        try
        {
            left.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")),
                Width = 18, Height = 18, VerticalAlignment = VerticalAlignment.Center,
            });
        }
        catch { }
        var title = Ui.Text(AppTitle, 12, Ui.BrText, bold: true);
        title.Margin = new Thickness(8, 0, 0, 0);
        left.Children.Add(title);
        grid.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 4, 0) };
        right.Children.Add(WinButton("\uE921", L.T("最小化"), () => WindowState = WindowState.Minimized, false));
        var maxBtn = WinButton("\uE922", L.T("最大化 / 还原"), ToggleMaximize, false);
        _maxGlyph = maxBtn.Tag as TextBlock;
        right.Children.Add(maxBtn);
        right.Children.Add(WinButton("\uE8BB", L.T("关闭"), Close, true));
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);
        bar.Child = grid;

        bar.MouseLeftButtonDown += (s, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            try { DragMove(); } catch { }
        };
        return bar;
    }

    private Border WinButton(string glyph, string tip, Action act, bool danger)
    {
        // Windows 11 风格窗口按钮：Segoe Fluent Icons 字形 + 悬停淡入圆角底色
        var tb = new TextBlock
        {
            Text = glyph, FontSize = 10,
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            Foreground = Ui.BrText,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var overlay = new Border
        {
            CornerRadius = new CornerRadius(7), Margin = new Thickness(4, 5, 4, 5), Opacity = 0,
            Background = danger ? new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C)) : new SolidColorBrush(Ui.BrHover.Color),
            IsHitTestVisible = false,
        };
        var grid = new Grid();
        grid.Children.Add(overlay);
        grid.Children.Add(tb);
        var b = new Border { Width = 46, Height = 38, Background = Brushes.Transparent, Child = grid, Cursor = Cursors.Hand, ToolTip = tip, Tag = tb };
        b.MouseEnter += (s, e) =>
        {
            tb.Foreground = danger ? Brushes.White : Ui.BrPrimaryStrong;
            FadeOverlay(overlay, 1.0, 130);
        };
        b.MouseLeave += (s, e) =>
        {
            tb.Foreground = Ui.BrText;
            FadeOverlay(overlay, 0.0, 160);
        };
        b.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            act?.Invoke();
        };
        return b;
    }

    private static void FadeOverlay(UIElement el, double to, int ms)
    {
        var anim = new System.Windows.Media.Animation.DoubleAnimation(el.Opacity, to, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut },
            FillBehavior = System.Windows.Media.Animation.FillBehavior.HoldEnd,
        };
        el.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (_maxGlyph != null) _maxGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }
}
