using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using Ellipse = System.Windows.Shapes.Ellipse;
using Polygon = System.Windows.Shapes.Polygon;
using Rectangle = System.Windows.Shapes.Rectangle;
using ShapePath = System.Windows.Shapes.Path;

namespace MoeSiteStudio;

/// <summary>首页（水色系大厅）：新建项目（4 个模板）/ 打开已有项目 / 最近打开。</summary>
public partial class LandingView : Grid
{
    private readonly MainWindow _win;

    public LandingView(MainWindow win)
    {
        _win = win;
        var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        if (Ui.IsDark)
        {
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0x10, 0x1C, 0x26), 0));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0x14, 0x23, 0x2E), 0.5));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0x17, 0x29, 0x3A), 1));
        }
        else
        {
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0xE1, 0xF5, 0xFC), 0));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0xF2, 0xFA, 0xFE), 0.5));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0xE3, 0xEE, 0xFF), 1));
        }
        Background = grad;

        var content = new StackPanel { MaxWidth = 1080, Margin = new Thickness(24, 14, 24, 26), HorizontalAlignment = HorizontalAlignment.Center };
        // 主界面右上角设置入口（主界面也可以打开编辑器设置）
        var topBar = new Grid { Margin = new Thickness(4, 0, 4, 4) };
        var settingsBtn = Ui.Btn("⚙ 设置", false, () => SettingsDialog.Show(_win), small: true);
        settingsBtn.HorizontalAlignment = HorizontalAlignment.Right;
        settingsBtn.ToolTip = L.T("编辑器设置：界面语言、颜色模式、界面字号、代码编辑器字号");
        topBar.Children.Add(settingsBtn);
        content.Children.Add(topBar);
        content.Children.Add(BuildHero());
        content.Children.Add(SectionTitle("✨ 从模板开始", "挑一个喜欢的风格，内容、配色和代码随时可以改"));
        JsonArray templates = null;
        try { templates = Core.Call("templates.list", null) as JsonArray; } catch { }
        var grid = new UniformGrid { Columns = 4 };
        if (templates != null)
            foreach (var tn in templates)
                if (tn is JsonObject t) grid.Children.Add(BuildTemplateCard(t));
        content.Children.Add(grid);
        content.Children.Add(SectionTitle("🕘 最近打开", "继续上次没做完的小站（最多保留 10 个）"));
        content.Children.Add(BuildRecents());
        Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = content });
    }

    private static StackPanel SectionTitle(string title, string sub)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 8) };
        sp.Children.Add(Ui.Text(title, 21, Ui.BrText, bold: true));
        var s = Ui.Text(sub, 12.5, Ui.BrMuted);
        s.Margin = new Thickness(14, 0, 0, 0);
        s.VerticalAlignment = VerticalAlignment.Bottom;
        sp.Children.Add(s);
        return sp;
    }

    private FrameworkElement BuildHero()
    {
        var hero = new Grid { Margin = new Thickness(4, 4, 4, 6) };
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.18, GridUnitType.Star) });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.82, GridUnitType.Star) });

        var copy = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        brand.Children.Add(new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(12), Background = Ui.BrGrad, Effect = Ui.Shadow(12, 2, 0.25),
            Child = new TextBlock { Text = "✦", Foreground = Brushes.White, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var bn = Ui.Text("萌站工坊", 19, Ui.BrPrimaryStrong, bold: true);
        bn.Margin = new Thickness(9, 0, 0, 0);
        brand.Children.Add(bn);
        var tip = Ui.Text("本地 · 免登录 · 纯静态导出 · .NET 原生界面", 12, Ui.BrMuted);
        tip.Margin = new Thickness(14, 0, 0, 0);
        brand.Children.Add(tip);
        copy.Children.Add(brand);

        copy.Children.Add(new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999), Padding = new Thickness(14, 5, 14, 5), HorizontalAlignment = HorizontalAlignment.Left,
            Child = Ui.Text("🌸 个人网站制造器 · MoeSite Builder", 12, Ui.BrPrimaryStrong, bold: true),
        });
        var h1 = Ui.Text("不用写代码，", 36, Ui.BrText, bold: true);
        h1.Margin = new Thickness(0, 14, 0, 0);
        copy.Children.Add(h1);
        copy.Children.Add(Ui.Text("把可爱的小站搭出来", 36, Ui.BrGrad, bold: true));

        var sub = Ui.Text("选一个模板（或从空白模板开始）→ 改改文字和图片 → 实时预览 → 导出成可以直接双击打开的静态网站。\n所有文件都保存在你自己的电脑里，不依赖任何云端服务。", 13.5, Ui.BrMuted, wrap: true);
        sub.Margin = new Thickness(0, 12, 0, 0);
        sub.LineHeight = 25;
        copy.Children.Add(sub);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0) };
        var newBtn = Ui.Btn("✦ 新建项目", true, () => OpenNewProject(null));
        newBtn.Padding = new Thickness(22, 10, 22, 10);
        newBtn.FontSize = 15;
        actions.Children.Add(newBtn);
        var openBtn = Ui.Btn("📂 打开已有项目", false, OpenExisting);
        openBtn.Padding = new Thickness(20, 10, 20, 10);
        openBtn.FontSize = 15;
        openBtn.Margin = new Thickness(12, 0, 0, 0);
        actions.Children.Add(openBtn);
        copy.Children.Add(actions);

        var points = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 16, 0, 0) };
        foreach (var p in new[] { "✓ 图形化编辑，无需代码", "✓ 实时预览 = 最终导出效果", "✓ 本地保存，数据只在自己电脑上" })
        {
            var pt = Ui.Text(p, 12, Ui.BrMuted);
            pt.Margin = new Thickness(0, 0, 18, 0);
            points.Children.Add(pt);
        }
        copy.Children.Add(points);
        hero.Children.Add(copy);

        var art = BuildMascot();
        Grid.SetColumn(art, 1);
        hero.Children.Add(art);
        return hero;
    }

    /// <summary>主界面卡通形象：会漂浮、眨眼、闪光的「云朵星灵」（纯 WPF 矢量图形 + 动画）。</summary>
    private static FrameworkElement BuildMascot()
    {
        var root = new Canvas { Width = 260, Height = 260, Background = Brushes.Transparent, ToolTip = "云朵星灵 · 你的建站小伙伴" };

        // 光晕（呼吸缩放）
        var haloBrush = new RadialGradientBrush { GradientOrigin = new Point(0.5, 0.5), Center = new Point(0.5, 0.5), RadiusX = 0.5, RadiusY = 0.5 };
        haloBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x8C, 0x9F, 0xE3, 0xF8), 0));
        haloBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0x9F, 0xE3, 0xF8), 1));
        var halo = new Ellipse { Width = 240, Height = 240, Fill = haloBrush, Opacity = 0.9 };
        Canvas.SetLeft(halo, 10); Canvas.SetTop(halo, 6);
        var haloScale = new ScaleTransform(1, 1);
        halo.RenderTransform = haloScale;
        halo.RenderTransformOrigin = new Point(0.5, 0.5);
        root.Children.Add(halo);
        PulseScale(haloScale, 0.93, 1.07, 2.6);

        // 漂浮容器（上下缓动）
        var body = new Canvas { Width = 220, Height = 210 };
        Canvas.SetLeft(body, 20); Canvas.SetTop(body, 30);
        var floatT = new TranslateTransform(0, 0);
        body.RenderTransform = floatT;
        root.Children.Add(body);
        var floatAnim = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(3.8), RepeatBehavior = RepeatBehavior.Forever };
        floatAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        floatAnim.KeyFrames.Add(new EasingDoubleKeyFrame(-11, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.9)), new SineEase { EasingMode = EasingMode.EaseInOut }));
        floatAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.8)), new SineEase { EasingMode = EasingMode.EaseInOut }));
        floatT.BeginAnimation(TranslateTransform.YProperty, floatAnim);

        // 云朵身体
        var cloudGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0.4, 1) };
        cloudGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xFF, 0xFF), 0));
        cloudGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xCD, 0xF0, 0xFC), 1));
        var cloud = new ShapePath
        {
            Data = Geometry.Parse("M52,168 C24,168 8,148 8,124 C8,102 24,84 46,82 C52,52 80,32 112,32 C142,32 168,50 176,78 C198,78 216,96 216,120 C216,146 196,166 170,168 Z"),
            Fill = cloudGrad, Stroke = Ui.HexBrush("#54B6D9", Ui.BrPrimary), StrokeThickness = 5, StrokeLineJoin = PenLineJoin.Round,
            Effect = Ui.Shadow(18, 4, 0.16),
        };
        body.Children.Add(cloud);

        // 眼睛（带高光 + 随机延迟眨眼）
        var eyeBrush = Ui.HexBrush("#2F5670", Ui.BrText);
        foreach (var (ex, delay) in new[] { (80.0, 0.0), (130.0, 0.35) })
        {
            var eyeCanvas = new Canvas { Width = 16, Height = 20 };
            Canvas.SetLeft(eyeCanvas, ex); Canvas.SetTop(eyeCanvas, 104);
            eyeCanvas.Children.Add(new Ellipse { Width = 16, Height = 20, Fill = eyeBrush });
            var hl = new Ellipse { Width = 6, Height = 6, Fill = Brushes.White };
            Canvas.SetLeft(hl, 8); Canvas.SetTop(hl, 4);
            eyeCanvas.Children.Add(hl);
            var hl2 = new Ellipse { Width = 3, Height = 3, Fill = Brushes.White, Opacity = 0.85 };
            Canvas.SetLeft(hl2, 4); Canvas.SetTop(hl2, 11);
            eyeCanvas.Children.Add(hl2);
            var sc = new ScaleTransform(1, 1);
            eyeCanvas.RenderTransform = sc;
            eyeCanvas.RenderTransformOrigin = new Point(0.5, 0.5);
            body.Children.Add(eyeCanvas);
            StartBlink(sc, delay);
        }

        // 腮红（呼吸）
        foreach (var bx in new[] { 54.0, 148.0 })
        {
            var blush = new Ellipse { Width = 24, Height = 12, Fill = Ui.HexBrush("#FFB7CE", Brushes.Pink), Opacity = 0.72 };
            Canvas.SetLeft(blush, bx); Canvas.SetTop(blush, 130);
            body.Children.Add(blush);
            var pulse = new DoubleAnimation(0.55, 0.88, TimeSpan.FromSeconds(1.8))
            {
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            blush.BeginAnimation(UIElement.OpacityProperty, pulse);
        }

        // 微笑
        body.Children.Add(new ShapePath
        {
            Data = Geometry.Parse("M98,128 Q110,140 122,128"), Stroke = Ui.HexBrush("#2B93B8", Ui.BrPrimaryStrong),
            StrokeThickness = 4.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
        });

        // 头顶星星（摇摆）
        var star = new ShapePath
        {
            Data = Geometry.Parse("M0,-15 L4.4,-4.4 L15,-4 L6.6,2.6 L9.6,13 L0,6.6 L-9.6,13 L-6.6,2.6 L-15,-4 L-4.4,-4.4 Z"),
            Fill = Ui.BrGrad, Stroke = Brushes.White, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round,
        };
        var starT = new RotateTransform(0);
        star.RenderTransform = starT;
        Canvas.SetLeft(star, 110); Canvas.SetTop(star, 16);
        body.Children.Add(star);
        RotateWobble(starT, -10, 12, 2.2);

        // 周围闪烁的小星星
        AddSparkle(body, 18, 62, 9, 0.0, Ui.HexBrush("#8FD7F2", Ui.BrPrimary));
        AddSparkle(body, 186, 44, 11, 0.7, Ui.HexBrush("#FFD57A", Brushes.Gold));
        AddSparkle(body, 196, 148, 7, 1.3, Ui.HexBrush("#A9B8FF", Ui.BrAccent));

        return new Viewbox { Width = 286, Height = 286, Child = root, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    private static void PulseScale(ScaleTransform st, double from, double to, double seconds)
    {
        var anim = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, anim.Clone());
    }

    private static void RotateWobble(RotateTransform rt, double from, double to, double seconds)
    {
        var anim = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        rt.BeginAnimation(RotateTransform.AngleProperty, anim);
    }

    private static void StartBlink(ScaleTransform st, double delay)
    {
        var blink = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(4.6), RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(delay) };
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0))));
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4.0))));
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(0.08, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4.12))));
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4.24))));
        blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4.6))));
        st.BeginAnimation(ScaleTransform.ScaleYProperty, blink);
    }

    private static void AddSparkle(Canvas host, double left, double top, double size, double delay, Brush fill)
    {
        var s = size;
        var spark = new ShapePath
        {
            Data = Geometry.Parse($"M0,{-s} L{s * 0.28},{-s * 0.28} L{s},0 L{s * 0.28},{s * 0.28} L0,{s} L{-s * 0.28},{s * 0.28} L{-s},0 L{-s * 0.28},{-s * 0.28} Z"),
            Fill = fill, Opacity = 0.3,
        };
        Canvas.SetLeft(spark, left); Canvas.SetTop(spark, top);
        host.Children.Add(spark);
        var anim = new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(850))
        {
            AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(delay),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        spark.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    public static FrameworkElement BuildTemplateThumb(JsonObject t)
    {
        var id = J.S(t, "id");
        var theme = J.Obj(t, "theme") ?? new JsonObject();
        var bg = Ui.HexBrush(J.S(theme, "background", "#f2fbfe"), Brushes.White);
        var surface = Ui.HexBrush(J.S(theme, "surface", "#ffffff"), Brushes.White);
        var primary = Ui.HexBrush(J.S(theme, "primary", "#4fb8dc"), Ui.BrPrimary);
        var accent = Ui.HexBrush(J.S(theme, "accent", "#6f8cff"), Ui.BrAccent);
        var muted = Ui.HexBrush(J.S(theme, "muted", "#6c93a4"), Ui.BrMuted);
        var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        grad.GradientStops.Add(new GradientStop(((SolidColorBrush)primary).Color, 0));
        grad.GradientStops.Add(new GradientStop(((SolidColorBrush)accent).Color, 1));

        var root = new Grid { Height = 112, Background = bg };
        var bar = new Border { Height = 14, CornerRadius = new CornerRadius(7), Background = surface, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(9, 8, 9, 0) };
        var dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 0, 0) };
        foreach (var b in new Brush[] { primary, accent, muted })
            dots.Children.Add(new Ellipse { Width = 5.5, Height = 5.5, Fill = b, Margin = new Thickness(0, 0, 4, 0) });
        bar.Child = dots;
        root.Children.Add(bar);

        if (id == "blank")
        {
            root.Children.Add(new Rectangle { Margin = new Thickness(13, 28, 13, 10), Stroke = primary, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 3, 3 }, RadiusX = 8, RadiusY = 8 });
            var inner = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
            inner.Children.Add(new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = grad,
                Child = new TextBlock { Text = "+", Foreground = Brushes.White, FontSize = 16, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -2, 0, 0) },
            });
            var txt = Ui.Text("空白画布", 10.5, muted, bold: true);
            txt.HorizontalAlignment = HorizontalAlignment.Center;
            txt.Margin = new Thickness(0, 3, 0, 0);
            inner.Children.Add(txt);
            root.Children.Add(inner);
        }
        else
        {
            var body = new StackPanel { Margin = new Thickness(0, 26, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            body.Children.Add(new Border { Width = 116, Height = 9, CornerRadius = new CornerRadius(5), Background = grad });
            body.Children.Add(new Border { Width = 90, Height = 5, CornerRadius = new CornerRadius(3), Background = muted, Opacity = 0.45, Margin = new Thickness(0, 6, 0, 0) });
            body.Children.Add(new Border { Width = 60, Height = 5, CornerRadius = new CornerRadius(3), Background = muted, Opacity = 0.3, Margin = new Thickness(0, 4, 0, 0) });
            var cards = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            foreach (var c in new[] { primary, accent })
                cards.Children.Add(new Border { Width = 40, Height = 18, CornerRadius = new CornerRadius(6), Background = surface, BorderBrush = c, BorderThickness = new Thickness(1.3), Margin = new Thickness(3, 0, 3, 0) });
            body.Children.Add(cards);
            root.Children.Add(body);
        }
        return new Border { CornerRadius = new CornerRadius(11), ClipToBounds = true, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), Child = root };
    }

    private Border BuildTemplateCard(JsonObject t)
    {
        var id = J.S(t, "id");
        var stack = new StackPanel();
        stack.Children.Add(BuildTemplateThumb(t));
        stack.Children.Add(new TextBlock
        {
            Text = $"{J.S(t, "emoji")} {L.T(J.S(t, "name"))}", FontSize = 15, FontWeight = FontWeights.Bold,
            Foreground = Ui.BrText, Margin = new Thickness(2, 8, 2, 0), TextTrimming = TextTrimming.CharacterEllipsis,
        });
        var tag = Ui.Text(J.S(t, "tagline"), 11.5, Ui.BrPrimaryStrong, bold: true);
        tag.Margin = new Thickness(2, 2, 2, 0);
        stack.Children.Add(tag);
        var desc = Ui.Text(J.S(t, "description"), 11.5, Ui.BrMuted, wrap: true);
        desc.Margin = new Thickness(2, 4, 2, 0);
        desc.MinHeight = 48;
        stack.Children.Add(desc);
        var chips = new WrapPanel { Margin = new Thickness(0, 5, 0, 2) };
        var hl = J.Arr(t, "highlights");
        if (hl != null)
            foreach (var h in hl)
            {
                var htext = h?.GetValue<string>() ?? "";
                if (L.IsEn)
                {
                    var pm = System.Text.RegularExpressions.Regex.Match(htext, @"^(\d+) 个页面$");
                    var bm = System.Text.RegularExpressions.Regex.Match(htext, @"^(\d+) 个区块$");
                    if (pm.Success) htext = pm.Groups[1].Value + (pm.Groups[1].Value == "1" ? " page" : " pages");
                    else if (bm.Success) htext = bm.Groups[1].Value + (bm.Groups[1].Value == "1" ? " block" : " blocks");
                    else htext = L.T(htext);
                }
                chips.Children.Add(new Border
                {
                    Background = Ui.BrSoftBg, CornerRadius = new CornerRadius(999), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 5, 4),
                    Child = Ui.Text(htext, 10.5, Ui.BrMuted, bold: true),
                });
            }
        stack.Children.Add(chips);
        var useBtn = Ui.Btn("✦ 用这个模板新建", false, () => OpenNewProject(id), small: true);
        useBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
        useBtn.Margin = new Thickness(0, 4, 0, 0);
        stack.Children.Add(useBtn);
        var card = new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18),
            Padding = new Thickness(10), Margin = new Thickness(7), Child = stack, Effect = Ui.Shadow(16, 2, 0.09),
        };
        card.MouseEnter += (s, e) => card.BorderBrush = Ui.BrPrimary;
        card.MouseLeave += (s, e) => card.BorderBrush = Ui.BrBorder;
        Ui.AddHoverLift(card, -4, 160);
        return card;
    }

    private UIElement BuildRecents()
    {
        JsonArray recents = null;
        try { recents = Core.Call("recent.list", new { file = MainWindow.RecentFile }) as JsonArray; } catch { }
        if (recents == null || recents.Count == 0)
        {
            var empty = new Border
            {
                BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(16),
                Background = Ui.BrPanelSoft, Padding = new Thickness(18, 22, 18, 22),
            };
            var tb = Ui.Text("✿  还没有打开过项目，点上面的「新建项目」开始吧～", 13, Ui.BrMuted);
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            empty.Child = tb;
            return empty;
        }
        var list = new StackPanel();
        foreach (var rn in recents)
            if (rn is JsonObject r) list.Children.Add(BuildRecentRow(r));
        return list;
    }

    private Border BuildRecentRow(JsonObject r)
    {
        var path = J.S(r, "path");
        var name = J.S(r, "name");
        var exists = J.B(r, "exists", false);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(new Border
        {
            Width = 38, Height = 38, CornerRadius = new CornerRadius(12), Background = Ui.HexBrush("#E4EDFF", Ui.BrSoftBg),
            Child = new TextBlock { Text = "📄", FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var info = new StackPanel { Margin = new Thickness(10, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(Ui.Text(string.IsNullOrEmpty(name) ? Path.GetFileName(path.TrimEnd('\\', '/')) : name, 13.5, Ui.BrText, bold: true));
        info.Children.Add(Ui.Text(path, 11, Ui.BrMuted));
        var opened = J.S(r, "openedAt");
        if (DateTime.TryParse(opened, out var dt)) opened = dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        info.Children.Add(Ui.Text((exists ? "🕘 " : "⚠ ") + opened + (exists ? "" : L.T(" · 文件夹已不存在")), 10.5, exists ? Ui.BrFaint : Ui.BrDanger));
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var open = Ui.Btn("打开", false, () => OpenProjectPath(path), small: true);
        open.IsEnabled = exists;
        acts.Children.Add(open);
        var rm = Ui.Btn("✕", false, () =>
        {
            try { Core.Call("recent.remove", new { file = MainWindow.RecentFile, path }); } catch { }
            _win.ShowLanding();
        }, small: true);
        rm.Margin = new Thickness(5, 0, 0, 0);
        rm.ToolTip = L.T("从列表中移除");
        acts.Children.Add(rm);
        Grid.SetColumn(acts, 2);
        grid.Children.Add(acts);

        return new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(6, 5, 6, 5), Child = grid, Effect = Ui.Shadow(10, 2, 0.07),
            Opacity = exists ? 1 : 0.68,
        };
    }

    private void OpenNewProject(string templateId)
    {
        var dlg = new NewProjectDialog(_win, templateId);
        if (dlg.ShowDialog() == true && dlg.ResultDir != null)
        {
            _win.Remember(dlg.ResultDir, J.S(dlg.ResultProject, "name"));
            _win.OpenEditor(dlg.ResultDir, dlg.ResultProject);
        }
    }

    private void OpenExisting()
    {
        var dlg = new OpenFolderDialog { Title = L.T("选择项目文件夹（里面要有 project.json）") };
        if (dlg.ShowDialog(_win) != true) return;
        OpenProjectPath(dlg.FolderName);
    }

    private void OpenProjectPath(string path)
    {
        try
        {
            var data = Core.Call("project.open", new { path });
            var dir = J.S(data, "dir");
            var project = J.Obj(data, "project");
            _win.Remember(dir, J.S(project, "name"));
            _win.OpenEditor(dir, project);
        }
        catch (Exception ex)
        {
            MessageBox.Show(_win, $"打开项目失败：{ex.Message}", "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
