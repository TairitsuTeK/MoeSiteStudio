using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MoeSiteStudio;

public static partial class Ui
{
    internal static Style MakeScrollBarStyle()
    {
        var st = new Style(typeof(ScrollBar));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(Control.TemplateProperty, MakeScrollBarTemplate(true)));
        st.Triggers.Add(Tr(ScrollBar.OrientationProperty, Orientation.Horizontal,
            (Control.TemplateProperty, MakeScrollBarTemplate(false), "")));
        return st;
    }

    private static ControlTemplate MakeScrollBarTemplate(bool vertical)
    {
        var root = F(typeof(Grid));
        Sv(root, System.Windows.Controls.Panel.BackgroundProperty, Brushes.Transparent);
        if (vertical) Sv(root, FrameworkElement.WidthProperty, 12.0);
        else Sv(root, FrameworkElement.HeightProperty, 12.0);
        var track = F(typeof(MoeScrollTrack), "PART_Track");
        Sv(track, FrameworkElement.MarginProperty, vertical ? new Thickness(0, 2, 0, 2) : new Thickness(2, 0, 2, 0));
        Tb2(track, Track.OrientationProperty, ScrollBar.OrientationProperty);
        Tb2(track, Track.MinimumProperty, RangeBase.MinimumProperty);
        Tb2(track, Track.MaximumProperty, RangeBase.MaximumProperty);
        Tb2(track, Track.ValueProperty, RangeBase.ValueProperty);
        Tb2(track, Track.ViewportSizeProperty, ScrollBar.ViewportSizeProperty);
        Sv(track, Track.IsDirectionReversedProperty, vertical);
        root.AppendChild(track);
        return new ControlTemplate(typeof(ScrollBar)) { VisualTree = root };
    }

    internal static Style MakeSliderStyle()
    {
        var st = new Style(typeof(Slider));
        st.Setters.Add(new Setter(FrameworkElement.HeightProperty, 26.0));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(Control.TemplateProperty, MakeSliderTemplate()));
        return st;
    }

    private static ControlTemplate MakeSliderTemplate()
    {
        var root = F(typeof(Grid));
        Sv(root, System.Windows.Controls.Panel.BackgroundProperty, Brushes.Transparent);
        var rail = F(typeof(Border));
        Sv(rail, Border.HeightProperty, 4.0);
        Sv(rail, Border.CornerRadiusProperty, new CornerRadius(2));
        Sv(rail, Border.BackgroundProperty, BrBorderStrong);
        Sv(rail, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(rail, FrameworkElement.MarginProperty, new Thickness(10, 0, 10, 0));
        Sv(rail, UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(rail);
        var track = F(typeof(MoeSliderTrack), "PART_Track");
        Sv(track, FrameworkElement.MarginProperty, new Thickness(6, 0, 6, 0));
        Tb2(track, Track.MinimumProperty, RangeBase.MinimumProperty);
        Tb2(track, Track.MaximumProperty, RangeBase.MaximumProperty);
        Tb2(track, Track.ValueProperty, RangeBase.ValueProperty);
        Sv(track, Track.IsDirectionReversedProperty, false);
        root.AppendChild(track);
        return new ControlTemplate(typeof(Slider)) { VisualTree = root };
    }
}
