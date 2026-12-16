using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MoeSiteStudio;

public enum UnsavedChoice { Save, Discard, Cancel }

/// <summary>通用小对话框：确认、输入框、颜色选择、未保存退出确认。</summary>
public static class Dlg
{
    /// <summary>现代化确认弹窗（圆角卡片 + 渐变图标），替代 Windows 经典 MessageBox。</summary>
    public static bool Confirm(Window owner, string title, string message)
    {
        bool ok = false;
        var dlg = new ModernWindow(owner, title, 480, 250);
        var root = new StackPanel { Margin = new Thickness(20, 6, 20, 18) };
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(new Border
        {
            Width = 44, Height = 44, CornerRadius = new CornerRadius(14), Background = Ui.BrPrimarySoft, VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = "?", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Ui.BrPrimaryStrong, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var text = Ui.Text(message, 13, Ui.BrText, bold: true, wrap: true);
        text.Margin = new Thickness(12, 2, 0, 0);
        Grid.SetColumn(text, 1);
        body.Children.Add(text);
        root.Children.Add(body);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        row.Children.Add(Ui.Btn("取消", false, () => dlg.Close()));
        var yes = Ui.Btn("确定", true, () => { ok = true; dlg.Close(); });
        yes.Margin = new Thickness(8, 0, 0, 0);
        row.Children.Add(yes);
        root.Children.Add(row);
        dlg.Body = root;
        dlg.ShowDialog();
        return ok;
    }

    public static void Warn(Window owner, string message, string title = "萌站工坊")
        => Message(owner, title, message, "⚠", Ui.BrWarnBg, Ui.BrWarn);

    public static void Info(Window owner, string message, string title = "萌站工坊")
        => Message(owner, title, message, "✦", Ui.BrPrimarySoft, Ui.BrPrimaryStrong);

    private static void Message(Window owner, string title, string message, string glyph, Brush iconBg, Brush iconFg)
    {
        var dlg = new ModernWindow(owner, title, 470, 240);
        var root = new StackPanel { Margin = new Thickness(20, 6, 20, 18) };
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(new Border
        {
            Width = 44, Height = 44, CornerRadius = new CornerRadius(14), Background = iconBg, VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = glyph, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = iconFg, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var text = Ui.Text(message, 13, Ui.BrText, bold: true, wrap: true);
        text.Margin = new Thickness(12, 3, 0, 0);
        Grid.SetColumn(text, 1);
        body.Children.Add(text);
        root.Children.Add(body);
        var ok = Ui.Btn("确定", true, () => dlg.Close());
        ok.HorizontalAlignment = HorizontalAlignment.Right;
        ok.Margin = new Thickness(0, 16, 0, 0);
        root.Children.Add(ok);
        dlg.Body = root;
        dlg.ShowDialog();
    }

    /// <summary>现代化的未保存修改确认窗口：保存 / 不保存 / 继续编辑。</summary>
    public static UnsavedChoice AskUnsaved(Window owner, string heading, string message,
        string saveLabel = "保存并退出", string discardLabel = "直接退出", string cancelLabel = "继续编辑")
    {
        var choice = UnsavedChoice.Cancel;
        var dlg = new Window
        {
            // 卡片贴满窗口（去掉原先 18px 透明阴影边距），宽度相应减去 36，内容布局保持不变
            Title = L.T(heading), Owner = owner, Width = 464, SizeToContent = SizeToContent.Height,
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            FontFamily = owner?.FontFamily ?? new FontFamily("Microsoft YaHei UI, Segoe UI"),
            FontSize = 13.5 * Ui.FontScale,
        };
        var card = new Border
        {
            Margin = new Thickness(0), Background = Ui.BrBg, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20), Padding = new Thickness(22, 16, 22, 20),
        };
        var root = new StackPanel();

        // 标题栏（可拖动）
        var head = new DockPanel { Background = Brushes.Transparent };
        var close = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Cursor = Cursors.Hand,
            Child = new TextBlock { Text = "✕", FontSize = 11, Foreground = Ui.BrMuted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            ToolTip = L.T("关闭"),
        };
        close.MouseEnter += (s, e) => close.Background = Ui.BrHover;
        close.MouseLeave += (s, e) => close.Background = Brushes.Transparent;
        close.MouseLeftButtonDown += (s, e) => { choice = UnsavedChoice.Cancel; dlg.Close(); };
        DockPanel.SetDock(close, Dock.Right);
        head.Children.Add(close);
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Background = Ui.BrGrad,
            Child = new TextBlock { Text = "✦", Foreground = Brushes.White, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var title = Ui.Text(heading, 14.5, Ui.BrText, bold: true);
        title.Margin = new Thickness(9, 0, 0, 0);
        titleRow.Children.Add(title);
        head.Children.Add(titleRow);
        head.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { dlg.DragMove(); } catch { } } };
        root.Children.Add(head);

        // 内容区：警告图标 + 提示文字
        var body = new Grid { Margin = new Thickness(0, 16, 0, 18) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(new Border
        {
            Width = 46, Height = 46, CornerRadius = new CornerRadius(14), Background = Ui.BrWarnBg, VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = "⚠", FontSize = 20, Foreground = Ui.BrWarn, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var texts = new StackPanel { Margin = new Thickness(13, 1, 0, 0) };
        texts.Children.Add(Ui.Text(message, 13, Ui.BrText, bold: true, wrap: true));
        var sub = Ui.Text("保存后可以随时继续编辑；不保存将丢失这次修改。", 11.5, Ui.BrMuted, wrap: true);
        sub.Margin = new Thickness(0, 6, 0, 0);
        texts.Children.Add(sub);
        Grid.SetColumn(texts, 1);
        body.Children.Add(texts);
        root.Children.Add(body);

        // 操作按钮
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancelBtn = Ui.Btn(cancelLabel, false, () => { choice = UnsavedChoice.Cancel; dlg.Close(); });
        var discardBtn = Ui.Btn(discardLabel, false, () => { choice = UnsavedChoice.Discard; dlg.Close(); });
        discardBtn.Foreground = Ui.BrDanger;
        discardBtn.BorderBrush = Ui.BrDanger;
        discardBtn.Margin = new Thickness(8, 0, 0, 0);
        var saveBtn = Ui.Btn(saveLabel, true, () => { choice = UnsavedChoice.Save; dlg.Close(); });
        saveBtn.Margin = new Thickness(8, 0, 0, 0);
        row.Children.Add(cancelBtn);
        row.Children.Add(discardBtn);
        row.Children.Add(saveBtn);
        root.Children.Add(row);

        card.Child = root;
        dlg.Content = card;
        var openTt = new TranslateTransform(0, 10);
        card.RenderTransform = openTt;
        card.Opacity = 0;
        dlg.Loaded += (s, e) =>
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            card.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease });
            openTt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(190)) { EasingFunction = ease });
        };
        bool closing = false, closed = false;
        dlg.Closing += (s, e) =>
        {
            if (closed || !dlg.IsLoaded) return;
            e.Cancel = true;
            if (closing) return;
            closing = true;
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            var dur = TimeSpan.FromMilliseconds(130);
            var fade = new DoubleAnimation(1, 0, dur) { EasingFunction = ease };
            fade.Completed += (a, b) => { closed = true; dlg.Close(); };
            card.BeginAnimation(UIElement.OpacityProperty, fade);
            var tt = new TranslateTransform(0, 0);
            card.RenderTransform = tt;
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 8, dur) { EasingFunction = ease });
        };
        dlg.PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape) { choice = UnsavedChoice.Cancel; dlg.Close(); e.Handled = true; }
            else if (e.Key == Key.Enter) { choice = UnsavedChoice.Save; dlg.Close(); e.Handled = true; }
        };
        dlg.ShowDialog();
        return choice;
    }

    public static string Prompt(Window owner, string title, string label, string initial)
    {
        var dlg = MakeWindow(owner, title, 430, 235);
        var root = new StackPanel { Margin = new Thickness(20, 6, 20, 16) };
        root.Children.Add(Ui.Field(label, Ui.Input(initial)));
        var input = (TextBox)((StackPanel)root.Children[0]).Children[1];
        string result = null;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        row.Children.Add(Ui.Btn("取消", false, () => dlg.Close()));
        var btn = Ui.Btn("确定", true, () => { });
        btn.Margin = new Thickness(8, 0, 0, 0);
        btn.Click += (s, e) => { result = input.Text.Trim(); dlg.Close(); };
        row.Children.Add(btn);
        root.Children.Add(row);
        dlg.Body = root;
        dlg.Loaded += (s, e) => { input.Focus(); input.SelectAll(); };
        input.KeyDown += (s, e) => { if (e.Key == Key.Enter) { result = input.Text.Trim(); dlg.Close(); } };
        dlg.ShowDialog();
        return result;
    }

    /// <summary>创建统一的现代化弹窗底座（无边框圆角卡片 + 自绘标题栏，替代系统经典标题栏）。</summary>
    public static ModernWindow MakeWindow(Window owner, string title, double width, double height)
        => new(owner, title, width, height);

    private static readonly string[] Palette =
    {
        "#4fb8dc", "#6f8cff", "#1c98b8", "#35b7d8", "#2fc8b8", "#7cd6f0",
        "#a8e4f6", "#d6f2fb", "#ffffff", "#f2fbfe", "#1f4252", "#6c93a4",
        "#000000", "#333333", "#666666", "#999999", "#ff6fa5", "#ffb703",
        "#16a34a", "#f97316", "#8b5cf6", "#0ea5e9", "#e64d72", "#8a7a9e",
    };

    /// <summary>颜色选择对话框：十六进制输入 + 水色系/基础色板。返回 null 表示取消。</summary>
    public static string PickColor(Window owner, string initial, string title = "选择颜色")
    {
        var dlg = MakeWindow(owner, L.T(title), 400, 405);
        var root = new StackPanel { Margin = new Thickness(18, 4, 18, 16) };
        var preview = new Border { Height = 42, CornerRadius = new CornerRadius(10), BorderBrush = Ui.BrBorderStrong, BorderThickness = new Thickness(1) };
        var hex = Ui.Input(initial ?? "#4fb8dc");
        var err = Ui.Text("", 11, Ui.BrDanger);
        void PaintPreview(string h) { preview.Background = Ui.HexBrush(h, Brushes.White); }
        PaintPreview(hex.Text);
        hex.TextChanged += (s, e) => { PaintPreview(hex.Text); if (err != null) err.Text = ""; };
        root.Children.Add(Ui.Field("颜色预览", preview));
        root.Children.Add(Ui.Field("十六进制颜色（#rrggbb）", hex));
        root.Children.Add(err);

        var wrap = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        foreach (var c in Palette)
        {
            var sw = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 6, 6),
                Background = Ui.HexBrush(c, Brushes.Gray),
                BorderBrush = Ui.BrBorderStrong,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                ToolTip = c,
            };
            sw.MouseLeftButtonDown += (s, e) => { hex.Text = c; PaintPreview(c); };
            wrap.Children.Add(sw);
        }
        root.Children.Add(wrap);

        string result = null;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(Ui.Btn("取消", false, () => dlg.Close()));
        var ok = Ui.Btn("确定", true, () => { });
        ok.Margin = new Thickness(8, 0, 0, 0);
        ok.Click += (s, e) =>
        {
            var v = hex.Text.Trim();
            if (!Regex.IsMatch(v, "^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$"))
            {
                err.Text = "请输入有效的十六进制颜色，例如 #4fb8dc 或 #fff";
                hex.Focus();
                return;
            }
            result = v;
            dlg.Close();
        };
        row.Children.Add(ok);
        root.Children.Add(row);
        dlg.Body = root;
        dlg.ShowDialog();
        return result;
    }
}
