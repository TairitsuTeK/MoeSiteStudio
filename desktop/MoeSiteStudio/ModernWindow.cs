using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MoeSiteStudio;

/// <summary>
/// 统一的现代化弹窗底座：无边框圆角卡片 + 柔和阴影 + 渐变品牌图标标题栏 + 自绘关闭按钮，
/// 与应用主界面保持一致的水色系外观；替代 Windows 经典的单边框标题栏窗口。
/// </summary>
public class ModernWindow : Window
{
    private readonly ContentControl _bodyHost;

    public UIElement Body
    {
        get => _bodyHost.Content as UIElement;
        set => _bodyHost.Content = value;
    }

    public ModernWindow(Window owner, string title, double width, double height)
    {
        Title = title;
        Owner = owner;
        Width = width;
        Height = height;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        FontFamily = owner?.FontFamily ?? new FontFamily("Microsoft YaHei UI, Segoe UI");
        FontSize = 13.5 * Ui.FontScale;

        var card = new Border
        {
            Margin = new Thickness(18), Background = Ui.BrBg, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20), Effect = Ui.Shadow(28, 6, 0.22),
        };
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var head = new DockPanel { Margin = new Thickness(18, 12, 12, 4), Background = Brushes.Transparent };
        var close = new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Cursor = Cursors.Hand,
            Child = new TextBlock
            {
                Text = "✕", FontSize = 11, Foreground = Ui.BrMuted,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
            ToolTip = L.T("关闭"),
        };
        close.MouseEnter += (s, e) => close.Background = Ui.BrHover;
        close.MouseLeave += (s, e) => close.Background = Brushes.Transparent;
        close.MouseLeftButtonDown += (s, e) => { e.Handled = true; Close(); };
        DockPanel.SetDock(close, Dock.Right);
        head.Children.Add(close);
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Background = Ui.BrGrad,
            Child = new TextBlock
            {
                Text = "✦", Foreground = Brushes.White, FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        });
        var titleText = Ui.Text(title, 14.5, Ui.BrText, bold: true);
        titleText.Margin = new Thickness(9, 0, 0, 0);
        titleRow.Children.Add(titleText);
        head.Children.Add(titleRow);
        head.MouseLeftButtonDown += (s, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        };
        grid.Children.Add(head);

        _bodyHost = new ContentControl { Margin = new Thickness(0), Focusable = false };
        Grid.SetRow(_bodyHost, 1);
        grid.Children.Add(_bodyHost);
        card.Child = grid;
        base.Content = card;

        PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };
        Loaded += (s, e) =>
        {
            card.Opacity = 0;
            var tt = new TranslateTransform(0, 10);
            card.RenderTransform = tt;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(190)) { EasingFunction = ease });
        };
        SourceInitialized += (s, e) => Win11.Apply(this, false);
    }
}
