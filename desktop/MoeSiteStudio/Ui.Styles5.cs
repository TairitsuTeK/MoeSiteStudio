using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MoeSiteStudio;

/// <summary>细圆角滚动条使用的 Track：Track.Thumb 等是普通 CLR 属性，无法用 FrameworkElementFactory 赋值，因此用 C# 子类创建内部部件。</summary>
public sealed class MoeScrollTrack : Track
{
    public MoeScrollTrack()
    {
        DecreaseRepeatButton = new RepeatButton { Focusable = false, Template = Ui.EmptyRepeatButtonTemplate };
        IncreaseRepeatButton = new RepeatButton { Focusable = false, Template = Ui.EmptyRepeatButtonTemplate };
        Thumb = new Thumb { Focusable = false, Template = Ui.ScrollThumbTemplate };
    }
}

/// <summary>现代圆点滑块使用的 Track。</summary>
public sealed class MoeSliderTrack : Track
{
    public MoeSliderTrack()
    {
        DecreaseRepeatButton = new RepeatButton { Focusable = false, Template = Ui.EmptyRepeatButtonTemplate };
        IncreaseRepeatButton = new RepeatButton { Focusable = false, Template = Ui.EmptyRepeatButtonTemplate };
        Thumb = new Thumb { Focusable = false, Template = Ui.SliderThumbTemplate };
    }
}

public static partial class Ui
{
    internal static ControlTemplate EmptyRepeatButtonTemplate;
    internal static ControlTemplate ScrollThumbTemplate;
    internal static ControlTemplate SliderThumbTemplate;

    private static ControlTemplate MakeEmptyRepeatTemplate()
    {
        var bd = F(typeof(Border));
        Sv(bd, Border.BackgroundProperty, Brushes.Transparent);
        return new ControlTemplate(typeof(RepeatButton)) { VisualTree = bd };
    }

    private static ControlTemplate MakeScrollThumbTemplate()
    {
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(4));
        Sv(bd, Border.BackgroundProperty, BrMuted);
        Sv(bd, Border.OpacityProperty, 0.8);
        Sv(bd, FrameworkElement.MarginProperty, new Thickness(3));
        var tpl = new ControlTemplate(typeof(Thumb)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true,
            (Border.BackgroundProperty, BrPrimary, "bd"), (UIElement.OpacityProperty, 1.0, "bd")));
        tpl.Triggers.Add(Tr(Thumb.IsDraggingProperty, true,
            (Border.BackgroundProperty, BrPrimary, "bd"), (UIElement.OpacityProperty, 1.0, "bd")));
        return tpl;
    }

    private static ControlTemplate MakeSliderThumbTemplate()
    {
        var bd = F(typeof(Border), "knob");
        Sv(bd, FrameworkElement.WidthProperty, 18.0);
        Sv(bd, FrameworkElement.HeightProperty, 18.0);
        Sv(bd, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(9));
        Sv(bd, Border.BackgroundProperty, BrPanel);
        Sv(bd, Border.BorderBrushProperty, BrPrimary);
        Sv(bd, Border.BorderThicknessProperty, new Thickness(2.5));
        Sv(bd, UIElement.EffectProperty, Shadow(8, 1, 0.18));
        var tpl = new ControlTemplate(typeof(Thumb)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BorderBrushProperty, BrPrimaryStrong, "knob")));
        tpl.Triggers.Add(Tr(Thumb.IsDraggingProperty, true, (Border.BackgroundProperty, BrPrimarySoft, "knob")));
        return tpl;
    }
}
