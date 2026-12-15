using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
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

    // 可修改的共享画刷：切换浅色 / 深色时直接改颜色，所有控件实时跟随刷新
    public static readonly SolidColorBrush BrBg = new(ColBg);
    public static readonly SolidColorBrush BrBg2 = new(ColBg2);
    public static readonly SolidColorBrush BrPanel = new(ColPanel);
    public static readonly SolidColorBrush BrPanelSoft = new(ColPanelSoft);
    public static readonly SolidColorBrush BrBorder = new(ColBorder);
    public static readonly SolidColorBrush BrBorderStrong = new(ColBorderStrong);
    public static readonly SolidColorBrush BrText = new(ColText);
    public static readonly SolidColorBrush BrMuted = new(ColMuted);
    public static readonly SolidColorBrush BrFaint = new(ColFaint);
    public static readonly SolidColorBrush BrPrimary = new(ColPrimary);
    public static readonly SolidColorBrush BrPrimaryStrong = new(ColPrimaryStrong);
    public static readonly SolidColorBrush BrPrimarySoft = new(Color.FromRgb(0xD8, 0xF3, 0xFA));
    public static readonly SolidColorBrush BrAccent = new(ColAccent);
    public static readonly SolidColorBrush BrDanger = new(ColDanger);
    public static readonly SolidColorBrush BrDangerBg = new(ColDangerBg);
    public static readonly SolidColorBrush BrSoftBg = new(ColSoftBg);
    public static readonly SolidColorBrush BrHover = new(ColHover);
    public static readonly SolidColorBrush BrWarnBg = new(ColWarnBg);
    public static readonly SolidColorBrush BrWarn = new(ColWarn);
    public static readonly SolidColorBrush BrOk = new(ColOk);
    public static readonly SolidColorBrush BrSelection = new(Color.FromRgb(0x7F, 0xD0, 0xE8));
    public static readonly LinearGradientBrush BrGrad = new() { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };

    public static bool IsDark { get; private set; }
    public static double FontScale { get; private set; } = 1.0;

    static Ui()
    {
        BrGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0x35, 0xB7, 0xD8), 0));
        BrGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0x6B, 0x90, 0xF8), 1));
    }

    private static void SetBrush(SolidColorBrush b, uint rgb) =>
        b.Color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    /// <summary>切换应用界面主题（浅色 / 深色）。</summary>
    public static void ApplyTheme(bool dark)
    {
        IsDark = dark;
        if (dark)
        {
            SetBrush(BrBg, 0x0E161D); SetBrush(BrBg2, 0x12202A); SetBrush(BrPanel, 0x16242E); SetBrush(BrPanelSoft, 0x1C2E3A);
            SetBrush(BrBorder, 0x273D4B); SetBrush(BrBorderStrong, 0x37586B); SetBrush(BrText, 0xE4F1F8); SetBrush(BrMuted, 0x98B6C6);
            SetBrush(BrFaint, 0x648494); SetBrush(BrPrimary, 0x4FC1E0); SetBrush(BrPrimaryStrong, 0x8ADCF2); SetBrush(BrPrimarySoft, 0x1E3F4E);
            SetBrush(BrAccent, 0x8EA2FF); SetBrush(BrDanger, 0xFF7A97); SetBrush(BrDangerBg, 0x472430); SetBrush(BrSoftBg, 0x213A48);
            SetBrush(BrHover, 0x223B49); SetBrush(BrWarnBg, 0x3A3220); SetBrush(BrWarn, 0xF5C86B); SetBrush(BrOk, 0x4CD6B8);
            SetBrush(BrSelection, 0x3B6C82);
            BrGrad.GradientStops[0].Color = Color.FromRgb(0x2A, 0x9F, 0xC4);
            BrGrad.GradientStops[1].Color = Color.FromRgb(0x56, 0x75, 0xE8);
        }
        else
        {
            SetBrush(BrBg, 0xF3FAFD); SetBrush(BrBg2, 0xE9F4FF); SetBrush(BrPanel, 0xFFFFFF); SetBrush(BrPanelSoft, 0xF5FBFE);
            SetBrush(BrBorder, 0xDCEDF5); SetBrush(BrBorderStrong, 0xBFE0EC); SetBrush(BrText, 0x1F4252); SetBrush(BrMuted, 0x6992A3);
            SetBrush(BrFaint, 0xA3C3CF); SetBrush(BrPrimary, 0x3DBBD9); SetBrush(BrPrimaryStrong, 0x1C98B8); SetBrush(BrPrimarySoft, 0xD8F3FA);
            SetBrush(BrAccent, 0x6A8BFF); SetBrush(BrDanger, 0xE0506F); SetBrush(BrDangerBg, 0xFFE6EE); SetBrush(BrSoftBg, 0xEAF7FD);
            SetBrush(BrHover, 0xE4F4FA); SetBrush(BrWarnBg, 0xFFF9EC); SetBrush(BrWarn, 0x9A6B06); SetBrush(BrOk, 0x17A48C);
            SetBrush(BrSelection, 0x7FD0E8);
            BrGrad.GradientStops[0].Color = Color.FromRgb(0x35, 0xB7, 0xD8);
            BrGrad.GradientStops[1].Color = Color.FromRgb(0x6B, 0x90, 0xF8);
        }
    }

    public static void SetFontScale(double scale)
    {
        FontScale = Math.Clamp(scale, 0.85, 1.3);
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
            Text = text ?? "",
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
            Content = text,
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
            cb.Items.Add(new ComboBoxItem { Content = options[i].label, Tag = options[i].value });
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
            Content = label,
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
