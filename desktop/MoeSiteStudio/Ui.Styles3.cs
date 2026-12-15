using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public static partial class Ui
{
    internal static Style MakeComboBoxItemStyle()
    {
        var st = new Style(typeof(ComboBoxItem));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(2, 1, 2, 1)));
        st.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(7));
        Tb2(bd, Border.BackgroundProperty, Control.BackgroundProperty);
        Sv(bd, Border.PaddingProperty, new Thickness(10, 6, 10, 6));
        var cp = F(typeof(ContentPresenter));
        Sv(cp, ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        Sv(cp, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        BindTo(cp, ContentPresenter.ContentProperty, "Content");
        BindTo(cp, ContentPresenter.ContentTemplateProperty, "ContentTemplate");
        bd.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BackgroundProperty, BrHover, "bd")));
        tpl.Triggers.Add(Tr(Selector.IsSelectedProperty, true,
            (Border.BackgroundProperty, BrPrimarySoft, "bd"),
            (Control.ForegroundProperty, BrPrimaryStrong, "")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }

    internal static Style MakeTabControlStyle()
    {
        var st = new Style(typeof(TabControl));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        var dock = F(typeof(DockPanel));
        var tp = F(typeof(TabPanel), "HeaderPanel");
        Sv(tp, System.Windows.Controls.Panel.IsItemsHostProperty, true);
        Sv(tp, DockPanel.DockProperty, Dock.Top);
        Sv(tp, FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));
        dock.AppendChild(tp);
        var cp = F(typeof(ContentPresenter), "PART_SelectedContentHost");
        Sv(cp, ContentPresenter.ContentSourceProperty, "SelectedContent");
        dock.AppendChild(cp);
        st.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(TabControl)) { VisualTree = dock }));
        return st;
    }

    internal static Style MakeTabItemStyle()
    {
        var st = new Style(typeof(TabItem));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 6, 12, 6)));
        st.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 6, 0)));
        st.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(9));
        Tb2(bd, Border.BackgroundProperty, Control.BackgroundProperty);
        Tb2(bd, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Tb2(bd, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        var cp = F(typeof(ContentPresenter));
        Sv(cp, ContentPresenter.ContentSourceProperty, "Header");
        Sv(cp, FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        Sv(cp, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bd.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(TabItem)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BackgroundProperty, BrHover, "bd")));
        tpl.Triggers.Add(Tr(Selector.IsSelectedProperty, true,
            (Border.BackgroundProperty, BrPrimarySoft, "bd"),
            (Border.BorderBrushProperty, BrPrimary, "bd"),
            (Control.ForegroundProperty, BrPrimaryStrong, "")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }
}
