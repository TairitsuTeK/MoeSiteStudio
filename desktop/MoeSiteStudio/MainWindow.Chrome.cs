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
        var bar = new Border { Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(0, 0, 0, 1) };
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

        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(WinButton("─", "最小化", () => WindowState = WindowState.Minimized, false));
        var maxBtn = WinButton("□", "最大化 / 还原", ToggleMaximize, false);
        _maxGlyph = (TextBlock)maxBtn.Child;
        right.Children.Add(maxBtn);
        right.Children.Add(WinButton("✕", "关闭", Close, true));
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
        var tb = new TextBlock
        {
            Text = glyph, FontSize = 12, Foreground = Ui.BrText,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var b = new Border { Width = 46, Height = 36, Background = Brushes.Transparent, Child = tb, Cursor = Cursors.Hand, ToolTip = tip };
        b.MouseEnter += (s, e) =>
        {
            b.Background = danger ? Ui.BrDanger : Ui.BrHover;
            if (danger) tb.Foreground = Brushes.White;
        };
        b.MouseLeave += (s, e) =>
        {
            b.Background = Brushes.Transparent;
            if (danger) tb.Foreground = Ui.BrText;
        };
        b.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            act?.Invoke();
        };
        return b;
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (_maxGlyph != null) _maxGlyph.Text = WindowState == WindowState.Maximized ? "❐" : "□";
    }
}
