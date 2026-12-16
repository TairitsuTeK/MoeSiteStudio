using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MoeSiteStudio;

/// <summary>
/// 统一的现代化弹窗底座：无边框圆角卡片 + 渐变品牌图标标题栏 + 自绘关闭按钮，
/// 与应用主界面保持一致的水色系外观；替代 Windows 经典的单边框标题栏窗口。
/// 卡片紧贴窗口边界（不再保留透明阴影外边距），窗口尺寸 = 卡片尺寸。
/// </summary>
public class ModernWindow : Window
{
    private readonly ContentControl _bodyHost;
    private readonly Border _card;
    private bool _closing;
    private bool _closed;

    public UIElement Body
    {
        get => _bodyHost.Content as UIElement;
        set => _bodyHost.Content = value;
    }

    public ModernWindow(Window owner, string title, double width, double height)
    {
        Title = title;
        Owner = owner;
        // 以前卡片外侧有 18px 透明阴影边距；现在卡片贴满窗口，窗口宽高相应减去 36，卡片内容尺寸保持不变
        Width = Math.Max(220, width - 36);
        Height = Math.Max(140, height - 36);
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        FontFamily = owner?.FontFamily ?? new FontFamily("Microsoft YaHei UI, Segoe UI");
        FontSize = 13.5 * Ui.FontScale;

        _card = new Border
        {
            Margin = new Thickness(0), Background = Ui.BrBg, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20),
        };
        var card = _card;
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
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // 关闭时先淡出并轻微下沉，动画结束后再真正关闭；保留 DialogResult 与 ShowDialog 行为
        if (!_closed && IsLoaded)
        {
            e.Cancel = true;
            if (_closing) return;
            _closing = true;
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            var dur = TimeSpan.FromMilliseconds(130);
            var fade = new DoubleAnimation(1, 0, dur) { EasingFunction = ease };
            fade.Completed += (s, a) =>
            {
                _closed = true;
                Close();
            };
            _card.BeginAnimation(OpacityProperty, fade);
            var tt = new TranslateTransform(0, 0);
            _card.RenderTransform = tt;
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 8, dur) { EasingFunction = ease });
            return;
        }
        base.OnClosing(e);
    }
}
