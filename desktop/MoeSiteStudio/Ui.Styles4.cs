using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public static partial class Ui
{
    internal static Style MakeListBoxStyle()
    {
        var st = new Style(typeof(ListBox));
        st.Setters.Add(new Setter(Control.BackgroundProperty, BrPanel));
        st.Setters.Add(new Setter(Control.BorderBrushProperty, BrBorderStrong));
        st.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(3)));
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(10));
        Tb2(bd, Border.BackgroundProperty, Control.BackgroundProperty);
        Tb2(bd, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Tb2(bd, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        var sv = F(typeof(ScrollViewer), "PART_ScrollViewer");
        Sv(sv, ScrollViewer.FocusableProperty, false);
        Sv(sv, ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        Sv(sv, ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        Tb(sv, Control.PaddingProperty);
        sv.AppendChild(F(typeof(ItemsPresenter)));
        bd.AppendChild(sv);
        st.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ListBox)) { VisualTree = bd }));
        return st;
    }

    internal static Style MakeListBoxItemStyle()
    {
        var st = new Style(typeof(ListBoxItem));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(6));
        Sv(bd, Border.PaddingProperty, new Thickness(8, 5, 8, 5));
        Sv(bd, Border.MarginProperty, new Thickness(1));
        Tb2(bd, Border.BackgroundProperty, Control.BackgroundProperty);
        var cp = F(typeof(ContentPresenter));
        Sv(cp, ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        BindTo(cp, ContentPresenter.ContentProperty, "Content");
        BindTo(cp, ContentPresenter.ContentTemplateProperty, "ContentTemplate");
        bd.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BackgroundProperty, BrHover, "bd")));
        tpl.Triggers.Add(Tr(Selector.IsSelectedProperty, true,
            (Border.BackgroundProperty, BrPrimarySoft, "bd"),
            (Control.ForegroundProperty, BrPrimaryStrong, "")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }

    internal static Style MakeToolTipStyle()
    {
        var st = new Style(typeof(ToolTip));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.FontSizeProperty, 12.0 * FontScale));
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(8));
        Sv(bd, Border.BackgroundProperty, BrPanel);
        Sv(bd, Border.BorderBrushProperty, BrBorderStrong);
        Sv(bd, Border.BorderThicknessProperty, new Thickness(1));
        Sv(bd, Border.PaddingProperty, new Thickness(10, 6, 10, 6));
        Sv(bd, UIElement.EffectProperty, Shadow(12, 2, 0.18));
        var cp = F(typeof(ContentPresenter));
        BindTo(cp, ContentPresenter.ContentProperty, "Content");
        BindTo(cp, ContentPresenter.ContentTemplateProperty, "ContentTemplate");
        bd.AppendChild(cp);
        st.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ToolTip)) { VisualTree = bd }));
        return st;
    }
}
