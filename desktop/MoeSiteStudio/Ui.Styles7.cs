using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public static partial class Ui
{
    /// <summary>现代圆角右键菜单（页面标签右键重命名 / 删除）。</summary>
    internal static Style MakeContextMenuStyle()
    {
        var st = new Style(typeof(ContextMenu));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        st.Setters.Add(new Setter(ContextMenu.HasDropShadowProperty, false));
        st.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 168.0));

        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.BackgroundProperty, BrPanel);
        Sv(bd, Border.BorderBrushProperty, BrBorder);
        Sv(bd, Border.BorderThicknessProperty, new Thickness(1));
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(12));
        Sv(bd, Border.PaddingProperty, new Thickness(6));
        Sv(bd, UIElement.EffectProperty, Shadow(18, 2, 0.18));
        var ip = F(typeof(ItemsPresenter));
        Sv(ip, KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        Sv(ip, Grid.IsSharedSizeScopeProperty, true);
        bd.AppendChild(ip);
        var tpl = new ControlTemplate(typeof(ContextMenu)) { VisualTree = bd };
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }

    internal static Style MakeMenuItemStyle()
    {
        var st = new Style(typeof(MenuItem));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        st.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));

        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.BackgroundProperty, Brushes.Transparent);
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(8));
        Sv(bd, Border.PaddingProperty, new Thickness(11, 7, 18, 7));
        var cp = F(typeof(ContentPresenter), "cp");
        Sv(cp, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(cp, FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        BindTo(cp, ContentPresenter.ContentProperty, "Header");
        bd.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(MenuItem)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(MenuItem.IsHighlightedProperty, true,
            (Border.BackgroundProperty, BrPrimarySoft, "bd"),
            (Control.ForegroundProperty, BrPrimaryStrong, "")));
        tpl.Triggers.Add(Tr(UIElement.IsEnabledProperty, false, (UIElement.OpacityProperty, 0.45, "")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }
}
