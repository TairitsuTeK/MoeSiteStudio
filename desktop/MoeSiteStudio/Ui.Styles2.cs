using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public static partial class Ui
{
    internal static Style MakeComboBoxStyle()
    {
        var st = new Style(typeof(ComboBox));
        st.Setters.Add(new Setter(Control.BackgroundProperty, BrPanel));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BorderBrushProperty, BrBorderStrong));
        st.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 0, 28, 0)));
        st.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        st.Setters.Add(new Setter(Control.SnapsToDevicePixelsProperty, true));

        var root = F(typeof(Grid));
        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(8));
        Tb2(bd, Border.BackgroundProperty, Control.BackgroundProperty);
        Tb2(bd, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Tb2(bd, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        root.AppendChild(bd);

        var cp = F(typeof(ContentPresenter), "content");
        Sv(cp, UIElement.IsHitTestVisibleProperty, false);
        Tb2(cp, FrameworkElement.MarginProperty, Control.PaddingProperty);
        Sv(cp, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(cp, FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        BindTo(cp, ContentPresenter.ContentProperty, "SelectionBoxItem");
        BindTo(cp, ContentPresenter.ContentTemplateProperty, "SelectionBoxItemTemplate");
        root.AppendChild(cp);

        var arrow = F(typeof(System.Windows.Shapes.Path));
        Sv(arrow, System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M 0 0 L 4.5 4.5 L 9 0"));
        Sv(arrow, System.Windows.Shapes.Shape.StrokeProperty, BrMuted);
        Sv(arrow, System.Windows.Shapes.Shape.StrokeThicknessProperty, 1.8);
        Sv(arrow, FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        Sv(arrow, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(arrow, FrameworkElement.MarginProperty, new Thickness(0, 1, 11, 0));
        Sv(arrow, UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(arrow);

        var toggle = F(typeof(ToggleButton));
        Sv(toggle, FrameworkElement.FocusableProperty, false);
        Sv(toggle, ButtonBase.ClickModeProperty, ClickMode.Press);
        Sv(toggle, Control.BackgroundProperty, Brushes.Transparent);
        Sv(toggle, Control.BorderThicknessProperty, new Thickness(0));
        toggle.SetBinding(ToggleButton.IsCheckedProperty, new Binding("IsDropDownOpen") { RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var tbTpl = new ControlTemplate(typeof(ToggleButton));
        var tbBorder = F(typeof(Border));
        Sv(tbBorder, Border.BackgroundProperty, Brushes.Transparent);
        tbTpl.VisualTree = tbBorder;
        Sv(toggle, Control.TemplateProperty, tbTpl);
        root.AppendChild(toggle);

        var popup = F(typeof(Popup), "PART_Popup");
        Sv(popup, Popup.PlacementProperty, PlacementMode.Bottom);
        Sv(popup, Popup.AllowsTransparencyProperty, true);
        Sv(popup, Popup.FocusableProperty, false);
        Sv(popup, Popup.PopupAnimationProperty, PopupAnimation.Fade);
        popup.SetBinding(Popup.IsOpenProperty, new Binding("IsDropDownOpen") { RelativeSource = RelativeSource.TemplatedParent });
        var popBorder = F(typeof(Border), "drop");
        Sv(popBorder, Border.BackgroundProperty, BrPanel);
        Sv(popBorder, Border.BorderBrushProperty, BrBorderStrong);
        Sv(popBorder, Border.BorderThicknessProperty, new Thickness(1));
        Sv(popBorder, Border.CornerRadiusProperty, new CornerRadius(10));
        Sv(popBorder, FrameworkElement.MarginProperty, new Thickness(0, 4, 0, 0));
        Sv(popBorder, UIElement.EffectProperty, Shadow(14, 2, 0.18));
        var sv = F(typeof(ScrollViewer));
        Sv(sv, ScrollViewer.MaxHeightProperty, 260.0);
        Sv(sv, ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        Sv(sv, ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        Sv(sv, FrameworkElement.MarginProperty, new Thickness(4));
        sv.AppendChild(F(typeof(ItemsPresenter)));
        popBorder.AppendChild(sv);
        popup.AppendChild(popBorder);
        root.AppendChild(popup);

        var tpl = new ControlTemplate(typeof(ComboBox)) { VisualTree = root };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BorderBrushProperty, BrPrimary, "bd")));
        tpl.Triggers.Add(Tr(ComboBox.IsDropDownOpenProperty, true, (Border.BorderBrushProperty, BrPrimary, "bd")));
        tpl.Triggers.Add(Tr(UIElement.IsEnabledProperty, false, (UIElement.OpacityProperty, 0.5, "")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }
}
