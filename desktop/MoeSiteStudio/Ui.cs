using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace MoeSiteStudio;

/// <summary>水色系视觉常量与通用控件工厂（纯代码构建 WPF 界面，无 XAML/网页）。</summary>
public static partial class Ui
{
    public static readonly Color ColBg = Color.FromRgb(0xF3, 0xFA, 0xFD);
    public static readonly Color ColBg2 = Color.FromRgb(0xE9, 0xF4, 0xFF);
    public static readonly Color ColPanel = Colors.White;
    public static readonly Color ColPanelSoft = Color.FromRgb(0xF5, 0xFB, 0xFE);
    public static readonly Color ColBorder = Color.FromRgb(0xDC, 0xED, 0xF5);
    public static readonly Color ColBorderStrong = Color.FromRgb(0xBF, 0xE0, 0xEC);
    public static readonly Color ColText = Color.FromRgb(0x1F, 0x42, 0x52);
    public static readonly Color ColMuted = Color.FromRgb(0x69, 0x92, 0xA3);
    public static readonly Color ColFaint = Color.FromRgb(0xA3, 0xC3, 0xCF);
    public static readonly Color ColPrimary = Color.FromRgb(0x3D, 0xBB, 0xD9);
    public static readonly Color ColPrimaryStrong = Color.FromRgb(0x1C, 0x98, 0xB8);
    public static readonly Color ColAccent = Color.FromRgb(0x6A, 0x8B, 0xFF);
    public static readonly Color ColDanger = Color.FromRgb(0xE0, 0x50, 0x6F);
    public static readonly Color ColDangerBg = Color.FromRgb(0xFF, 0xE6, 0xEE);
    public static readonly Color ColSoftBg = Color.FromRgb(0xEA, 0xF7, 0xFD);
    public static readonly Color ColHover = Color.FromRgb(0xE4, 0xF4, 0xFA);
    public static readonly Color ColWarnBg = Color.FromRgb(0xFF, 0xF9, 0xEC);
    public static readonly Color ColWarn = Color.FromRgb(0x9A, 0x6B, 0x06);
    public static readonly Color ColOk = Color.FromRgb(0x17, 0xA4, 0x8C);

    // 主题画刷：每次切换主题都创建全新实例（并重建样式与界面），绝不原地修改旧画刷。
    // 原因：模板 / 样式封存时 WPF 会把其中的画刷冻结（Freeze），之后原地改 Brush.Color 会抛
    // “Cannot modify a frozen Freezable”，这正是此前切换深色模式报错的原因。
    public static SolidColorBrush BrBg { get; private set; } = new(ColBg);
    public static SolidColorBrush BrBg2 { get; private set; } = new(ColBg2);
    public static SolidColorBrush BrPanel { get; private set; } = new(ColPanel);
    public static SolidColorBrush BrPanelSoft { get; private set; } = new(ColPanelSoft);
    public static SolidColorBrush BrBorder { get; private set; } = new(ColBorder);
    public static SolidColorBrush BrBorderStrong { get; private set; } = new(ColBorderStrong);
    public static SolidColorBrush BrText { get; private set; } = new(ColText);
    public static SolidColorBrush BrMuted { get; private set; } = new(ColMuted);
    public static SolidColorBrush BrFaint { get; private set; } = new(ColFaint);
    public static SolidColorBrush BrPrimary { get; private set; } = new(ColPrimary);
    public static SolidColorBrush BrPrimaryStrong { get; private set; } = new(ColPrimaryStrong);
    public static SolidColorBrush BrPrimarySoft { get; private set; } = new(Color.FromRgb(0xD8, 0xF3, 0xFA));
    public static SolidColorBrush BrAccent { get; private set; } = new(ColAccent);
    public static SolidColorBrush BrDanger { get; private set; } = new(ColDanger);
    public static SolidColorBrush BrDangerBg { get; private set; } = new(ColDangerBg);
    public static SolidColorBrush BrSoftBg { get; private set; } = new(ColSoftBg);
    public static SolidColorBrush BrHover { get; private set; } = new(ColHover);
    public static SolidColorBrush BrWarnBg { get; private set; } = new(ColWarnBg);
    public static SolidColorBrush BrWarn { get; private set; } = new(ColWarn);
    public static SolidColorBrush BrOk { get; private set; } = new(ColOk);
    public static SolidColorBrush BrSelection { get; private set; } = new(Color.FromRgb(0x7F, 0xD0, 0xE8));
    public static LinearGradientBrush BrGrad { get; private set; } = NewGrad(0x35B7D8, 0x6B90F8);

    public static bool IsDark { get; private set; }
    public static double FontScale { get; private set; } = 1.0;

    private static Color ColorOf(uint rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    private static SolidColorBrush NewBrush(uint rgb) => new(ColorOf(rgb));

    private static LinearGradientBrush NewGrad(uint a, uint b)
    {
        var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        g.GradientStops.Add(new GradientStop(ColorOf(a), 0));
        g.GradientStops.Add(new GradientStop(ColorOf(b), 1));
        return g;
    }

    /// <summary>切换应用界面主题（浅色 / 深色）：重建全部画刷实例，配合界面与样式的整体重建。</summary>
    public static void ApplyTheme(bool dark)
    {
        IsDark = dark;
        if (dark)
        {
            BrBg = NewBrush(0x0E161D); BrBg2 = NewBrush(0x12202A); BrPanel = NewBrush(0x16242E); BrPanelSoft = NewBrush(0x1C2E3A);
            BrBorder = NewBrush(0x273D4B); BrBorderStrong = NewBrush(0x37586B); BrText = NewBrush(0xE4F1F8); BrMuted = NewBrush(0x98B6C6);
            BrFaint = NewBrush(0x648494); BrPrimary = NewBrush(0x4FC1E0); BrPrimaryStrong = NewBrush(0x8ADCF2); BrPrimarySoft = NewBrush(0x1E3F4E);
            BrAccent = NewBrush(0x8EA2FF); BrDanger = NewBrush(0xFF7A97); BrDangerBg = NewBrush(0x472430); BrSoftBg = NewBrush(0x213A48);
            BrHover = NewBrush(0x223B49); BrWarnBg = NewBrush(0x3A3220); BrWarn = NewBrush(0xF5C86B); BrOk = NewBrush(0x4CD6B8);
            BrSelection = NewBrush(0x3B6C82);
            BrGrad = NewGrad(0x2A9FC4, 0x5675E8);
        }
        else
        {
            BrBg = NewBrush(0xF3FAFD); BrBg2 = NewBrush(0xE9F4FF); BrPanel = NewBrush(0xFFFFFF); BrPanelSoft = NewBrush(0xF5FBFE);
            BrBorder = NewBrush(0xDCEDF5); BrBorderStrong = NewBrush(0xBFE0EC); BrText = NewBrush(0x1F4252); BrMuted = NewBrush(0x6992A3);
            BrFaint = NewBrush(0xA3C3CF); BrPrimary = NewBrush(0x3DBBD9); BrPrimaryStrong = NewBrush(0x1C98B8); BrPrimarySoft = NewBrush(0xD8F3FA);
            BrAccent = NewBrush(0x6A8BFF); BrDanger = NewBrush(0xE0506F); BrDangerBg = NewBrush(0xFFE6EE); BrSoftBg = NewBrush(0xEAF7FD);
            BrHover = NewBrush(0xE4F4FA); BrWarnBg = NewBrush(0xFFF9EC); BrWarn = NewBrush(0x9A6B06); BrOk = NewBrush(0x17A48C);
            BrSelection = NewBrush(0x7FD0E8);
            BrGrad = NewGrad(0x35B7D8, 0x6B90F8);
        }
    }

    public static void SetFontScale(double scale)
    {
        FontScale = Math.Clamp(scale, 0.85, 1.3);
    }

    // ---------- 悬停 / 过渡动画 ----------

    /// <summary>鼠标悬停时轻微放大（带回弹缓动），离开还原。</summary>
    public static void AddHoverScale(FrameworkElement el, double to = 1.04, double ms = 140)
    {
        if (el == null) return;
        var st = el.RenderTransform as ScaleTransform;
        if (st == null)
        {
            st = new ScaleTransform(1, 1);
            el.RenderTransform = st;
            el.RenderTransformOrigin = new Point(0.5, 0.5);
        }
        el.MouseEnter += (s, e) => AnimateScale(st, to, ms);
        el.MouseLeave += (s, e) => AnimateScale(st, 1.0, ms);
    }

    private static void AnimateScale(ScaleTransform st, double to, double ms)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var dur = TimeSpan.FromMilliseconds(ms);
        st.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(to, dur) { EasingFunction = ease });
        st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(to, dur) { EasingFunction = ease });
    }

    /// <summary>给元素添加轻微的上浮悬停动画（卡片 / 可点击块）。</summary>
    public static void AddHoverLift(FrameworkElement el, double lift = -3, double ms = 150)
    {
        if (el == null) return;
        var tt = el.RenderTransform as TranslateTransform;
        if (tt == null)
        {
            tt = new TranslateTransform(0, 0);
            el.RenderTransform = tt;
        }
        el.MouseEnter += (s, e) => AnimateY(tt, lift, ms);
        el.MouseLeave += (s, e) => AnimateY(tt, 0, ms);
    }

    private static void AnimateY(TranslateTransform tt, double to, double ms) =>
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });

    /// <summary>页面切换 / 首次出现时的淡入 + 轻微上滑动画。</summary>
    public static void FadeSlideIn(UIElement el, double offsetY = 10, int ms = 190)
    {
        if (el == null) return;
        var tt = new TranslateTransform(0, offsetY);
        el.RenderTransform = tt;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var dur = TimeSpan.FromMilliseconds(ms);
        el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, dur) { EasingFunction = ease });
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offsetY, 0, dur) { EasingFunction = ease });
    }

    public static Brush HexBrush(string hex, Brush fallback)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex) && hex.StartsWith("#"))
            {
                var obj = ColorConverter.ConvertFromString(hex.Trim());
                if (obj is Color c) return new SolidColorBrush(c);
            }
        }
        catch { /* 忽略无效颜色 */ }
        return fallback ?? BrFaint;
    }

    public static DropShadowEffect Shadow(double blur = 18, double depth = 2, double opacity = 0.10)
        => new() { BlurRadius = blur, ShadowDepth = depth, Opacity = opacity, Color = Color.FromRgb(0x2D, 0x82, 0xA5) };

    public static Border Panel(UIElement child, double padding = 12, double radius = 16, Brush bg = null, bool shadow = true)
        => new()
        {
            Background = bg ?? BrPanel,
            BorderBrush = BrBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(radius),
            Padding = new Thickness(padding),
            Child = child,
            Effect = shadow ? Shadow() : null,
        };

    public static TextBlock Text(string text, double size = 13, Brush fg = null, bool bold = false, bool wrap = false)
        => new()
        {
            Text = L.T(text ?? ""),
            FontSize = size * FontScale,
            Foreground = fg ?? BrText,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center,
        };

    /// <summary>圆角按钮（主按钮 = 水色渐变；普通按钮 = 白底描边）。</summary>
    public static Button Btn(string text, bool primary, Action onClick, bool small = false)
    {
        var b = new Button
        {
            Content = L.T(text),
            FontSize = (small ? 12 : 13) * FontScale,
            FontWeight = FontWeights.SemiBold,
            Padding = small ? new Thickness(10, 4, 10, 4) : new Thickness(14, 7, 14, 7),
            Cursor = Cursors.Hand,
            BorderThickness = new Thickness(1),
            Foreground = primary ? Brushes.White : BrText,
            Background = primary ? BrGrad : BrPanel,
            BorderBrush = primary ? Brushes.Transparent : BrBorderStrong,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (primary) b.Effect = Shadow(14, 2, 0.26);

        var bd = new FrameworkElementFactory(typeof(Border), "bd");
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(small ? 8 : 11));
        bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
        bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
        bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bd.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(Button)) { VisualTree = bd };

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)(primary ? BrGrad : BrHover), "bd"));
        if (!primary) hover.Setters.Add(new Setter(Border.BorderBrushProperty, BrPrimary, "bd"));
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.82, "bd"));
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "bd"));
        tpl.Triggers.Add(hover);
        tpl.Triggers.Add(pressed);
        tpl.Triggers.Add(disabled);
        b.Template = tpl;
        b.Click += (s, e) => onClick?.Invoke();
        AddHoverScale(b, small ? 1.06 : 1.035, 150);
        return b;
    }

    /// <summary>圆角卡片式按钮（用于组件库 / 效果库磁贴）：支持点击与 UIA 无障碍调用，带悬停高亮与缩放。</summary>
    public static Button TileButton(UIElement content, Action onClick)
    {
        var b = new Button
        {
            Content = content,
            Background = BrPanelSoft,
            BorderBrush = BrBorder,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
            Cursor = Cursors.Hand,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        var bd = new FrameworkElementFactory(typeof(Border), "bd");
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(11));
        bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
        bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
        bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bd.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(Button)) { VisualTree = bd };
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, BrHover, "bd"));
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, BrPrimary, "bd"));
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.82, "bd"));
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "bd"));
        tpl.Triggers.Add(hover);
        tpl.Triggers.Add(pressed);
        tpl.Triggers.Add(disabled);
        b.Template = tpl;
        b.Click += (s, e) => onClick?.Invoke();
        AddHoverScale(b, 1.035, 130);
        return b;
    }

    public static TextBox Input(string value, Action<string> onChange = null, bool multiline = false, double height = double.NaN)
    {
        var tb = new TextBox
        {
            Text = value ?? "",
            FontSize = 13 * FontScale,
            Padding = new Thickness(8, 6, 8, 6),
            BorderBrush = BrBorderStrong,
            Background = BrPanel,
            Foreground = BrText,
            CaretBrush = BrText,
            SelectionBrush = BrSelection,
            VerticalContentAlignment = VerticalAlignment.Center,
            AcceptsReturn = multiline,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
        };
        if (multiline)
        {
            tb.VerticalContentAlignment = VerticalAlignment.Top;
            tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            tb.MinHeight = 72;
            if (!double.IsNaN(height)) tb.Height = height;
        }
        if (onChange != null) tb.TextChanged += (s, e) => onChange(tb.Text);
        return tb;
    }

    public static ComboBox Combo(string value, (string value, string label)[] options, Action<string> onChange)
    {
        var cb = new ComboBox { FontSize = 13 * FontScale, Padding = new Thickness(6, 4, 6, 4), Height = 32 * FontScale, VerticalContentAlignment = VerticalAlignment.Center, Background = BrPanel, Foreground = BrText, BorderBrush = BrBorderStrong };
        int sel = 0;
        for (int i = 0; i < options.Length; i++)
        {
            cb.Items.Add(new ComboBoxItem { Content = L.T(options[i].label), Tag = options[i].value });
            if (options[i].value == value) sel = i;
        }
        cb.SelectedIndex = options.Length > 0 ? Math.Min(sel, options.Length - 1) : -1;
        cb.SelectionChanged += (s, e) =>
        {
            if (cb.SelectedItem is ComboBoxItem it && it.Tag is string v) onChange?.Invoke(v);
        };
        return cb;
    }

    /// <summary>分段选择按钮组。</summary>
    public static WrapPanel Seg(string value, (string value, string label)[] options, Action<string> onChange)
    {
        var wrap = new WrapPanel();
        var buttons = new List<(Button btn, string value)>();
        void Paint(string current)
        {
            foreach (var (btn, v) in buttons)
            {
                var on = v == current;
                btn.Background = on ? BrPrimarySoft : BrPanel;
                btn.Foreground = on ? BrPrimaryStrong : BrText;
                btn.BorderBrush = on ? BrPrimary : BrBorderStrong;
            }
        }
        foreach (var (v, label) in options)
        {
            var btn = Btn(label, false, null, small: true);
            btn.Margin = new Thickness(0, 0, 6, 6);
            btn.Click += (s, e) => { onChange?.Invoke(v); Paint(v); };
            buttons.Add((btn, v));
            wrap.Children.Add(btn);
        }
        Paint(value);
        return wrap;
    }

    public static StackPanel Field(string label, UIElement control, string hint = null)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        var lab = Text(label, 12, BrText, bold: true);
        lab.Margin = new Thickness(0, 0, 0, 4);
        sp.Children.Add(lab);
        if (control != null) sp.Children.Add(control);
        if (!string.IsNullOrEmpty(hint))
        {
            var h = Text(hint, 11, BrFaint, wrap: true);
            h.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(h);
        }
        return sp;
    }

    public static CheckBox Check(string label, bool value, Action<bool> onChange)
    {
        var cb = new CheckBox
        {
            Content = L.T(label),
            IsChecked = value,
            FontSize = 13 * FontScale,
            Foreground = BrText,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        cb.Checked += (s, e) => onChange?.Invoke(true);
        cb.Unchecked += (s, e) => onChange?.Invoke(false);
        return cb;
    }

    public static UIElement SliderRow(int min, int max, int value, string suffix, Action<int> onChange)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            IsSnapToTickEnabled = true,
            TickFrequency = 1,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var valText = Text($"{slider.Value:0}{suffix}", 12, BrMuted, bold: true);
        valText.Margin = new Thickness(8, 0, 0, 0);
        valText.MinWidth = 42;
        slider.ValueChanged += (s, e) =>
        {
            var v = (int)Math.Round(slider.Value);
            valText.Text = $"{v}{suffix}";
            onChange?.Invoke(v);
        };
        Grid.SetColumn(slider, 0);
        Grid.SetColumn(valText, 1);
        grid.Children.Add(slider);
        grid.Children.Add(valText);
        return grid;
    }
}
