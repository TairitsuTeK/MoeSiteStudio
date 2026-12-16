using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

/// <summary>现代样式：输入框 / 勾选框 / 下拉框 / 标签页 / 列表 / 提示 的圆角模板（纯 C# 构建，无 XAML）。</summary>
public static partial class Ui
{
    public static ResourceDictionary BuildStyles()
    {
        // 先重建滚动条 / 滑块内部部件模板（每次切换主题都使用当前主题的全新画刷）
        EmptyRepeatButtonTemplate = MakeEmptyRepeatTemplate();
        ScrollThumbTemplate = MakeScrollThumbTemplate();
        SliderThumbTemplate = MakeSliderThumbTemplate();
        var res = new ResourceDictionary();
        res[typeof(TextBox)] = MakeTextBoxStyle();
        res[typeof(CheckBox)] = MakeCheckBoxStyle();
        res[typeof(ComboBox)] = MakeComboBoxStyle();
        res[typeof(ComboBoxItem)] = MakeComboBoxItemStyle();
        res[typeof(TabControl)] = MakeTabControlStyle();
        res[typeof(TabItem)] = MakeTabItemStyle();
        res[typeof(ListBox)] = MakeListBoxStyle();
        res[typeof(ListBoxItem)] = MakeListBoxItemStyle();
        res[typeof(ToolTip)] = MakeToolTipStyle();
        res[typeof(ContextMenu)] = MakeContextMenuStyle();
        res[typeof(MenuItem)] = MakeMenuItemStyle();
        res[typeof(ScrollBar)] = MakeScrollBarStyle();
        res[typeof(Slider)] = MakeSliderStyle();
        return res;
    }

    internal static FrameworkElementFactory F(Type t, string name = null) =>
        name == null ? new FrameworkElementFactory(t) : new FrameworkElementFactory(t, name);
    internal static void Sv(FrameworkElementFactory f, DependencyProperty p, object v) => f.SetValue(p, v);
    internal static void Tb(FrameworkElementFactory f, DependencyProperty p) => f.SetValue(p, new TemplateBindingExtension(p));
    internal static void Tb2(FrameworkElementFactory f, DependencyProperty target, DependencyProperty source) => f.SetValue(target, new TemplateBindingExtension(source));
    internal static void BindTo(FrameworkElementFactory f, DependencyProperty target, string path) =>
        f.SetBinding(target, new Binding(path) { RelativeSource = RelativeSource.TemplatedParent });
    internal static Trigger Tr(DependencyProperty prop, object val, params (DependencyProperty p, object v, string target)[] setters)
    {
        var t = new Trigger { Property = prop, Value = val };
        foreach (var (p, v, target) in setters)
            t.Setters.Add(string.IsNullOrEmpty(target) ? new Setter(p, v) : new Setter(p, v, target));
        return t;
    }

    internal static Style MakeTextBoxStyle()
    {
        var st = new Style(typeof(TextBox));
        st.Setters.Add(new Setter(Control.BackgroundProperty, BrPanel));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BorderBrushProperty, BrBorderStrong));
        st.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        st.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 6, 8, 6)));
        st.Setters.Add(new Setter(TextBox.CaretBrushProperty, BrText));
        st.Setters.Add(new Setter(TextBox.SelectionBrushProperty, BrSelection));
        st.Setters.Add(new Setter(TextBox.SelectionOpacityProperty, 0.6));

        var bd = F(typeof(Border), "bd");
        Sv(bd, Border.CornerRadiusProperty, new CornerRadius(8));
        Sv(bd, Border.SnapsToDevicePixelsProperty, true);
        Tb2(bd, Border.BackgroundProperty, Control.BackgroundProperty);
        Tb2(bd, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Tb2(bd, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        var sv = F(typeof(ScrollViewer), "PART_ContentHost");
        Sv(sv, ScrollViewer.FocusableProperty, false);
        Tb2(sv, FrameworkElement.MarginProperty, Control.PaddingProperty);
        Tb(sv, ScrollViewer.HorizontalScrollBarVisibilityProperty);
        Tb(sv, ScrollViewer.VerticalScrollBarVisibilityProperty);
        bd.AppendChild(sv);
        var tpl = new ControlTemplate(typeof(TextBox)) { VisualTree = bd };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BorderBrushProperty, BrPrimary, "bd")));
        tpl.Triggers.Add(Tr(UIElement.IsKeyboardFocusWithinProperty, true, (Border.BorderBrushProperty, BrPrimary, "bd")));
        tpl.Triggers.Add(Tr(UIElement.IsEnabledProperty, false, (UIElement.OpacityProperty, 0.5, "")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }

    internal static Style MakeCheckBoxStyle()
    {
        var st = new Style(typeof(CheckBox));
        st.Setters.Add(new Setter(Control.ForegroundProperty, BrText));
        st.Setters.Add(new Setter(Control.BackgroundProperty, BrPanel));
        st.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        var dock = F(typeof(DockPanel));
        var box = F(typeof(Border), "box");
        Sv(box, FrameworkElement.WidthProperty, 18.0);
        Sv(box, FrameworkElement.HeightProperty, 18.0);
        Sv(box, Border.CornerRadiusProperty, new CornerRadius(5));
        Tb2(box, Border.BackgroundProperty, Control.BackgroundProperty);
        Sv(box, Border.BorderBrushProperty, BrBorderStrong);
        Sv(box, Border.BorderThicknessProperty, new Thickness(1.5));
        Sv(box, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(box, DockPanel.DockProperty, Dock.Left);
        var mark = F(typeof(System.Windows.Shapes.Path), "mark");
        Sv(mark, System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M 2.5 7 L 6 10.5 L 12 3.5"));
        Sv(mark, System.Windows.Shapes.Shape.StrokeProperty, Brushes.White);
        Sv(mark, System.Windows.Shapes.Shape.StrokeThicknessProperty, 2.2);
        Sv(mark, System.Windows.Shapes.Shape.StrokeStartLineCapProperty, PenLineCap.Round);
        Sv(mark, System.Windows.Shapes.Shape.StrokeEndLineCapProperty, PenLineCap.Round);
        Sv(mark, UIElement.VisibilityProperty, Visibility.Collapsed);
        Sv(mark, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Sv(mark, FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        box.AppendChild(mark);
        dock.AppendChild(box);
        var cp = F(typeof(ContentPresenter), "content");
        Sv(cp, FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        Sv(cp, FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        BindTo(cp, ContentPresenter.ContentProperty, "Content");
        BindTo(cp, ContentPresenter.ContentTemplateProperty, "ContentTemplate");
        dock.AppendChild(cp);
        var tpl = new ControlTemplate(typeof(CheckBox)) { VisualTree = dock };
        tpl.Triggers.Add(Tr(UIElement.IsMouseOverProperty, true, (Border.BorderBrushProperty, BrPrimary, "box")));
        tpl.Triggers.Add(Tr(UIElement.IsEnabledProperty, false, (UIElement.OpacityProperty, 0.5, "")));
        tpl.Triggers.Add(Tr(ToggleButton.IsCheckedProperty, true,
            (Border.BackgroundProperty, BrPrimary, "box"),
            (Border.BorderBrushProperty, BrPrimary, "box"),
            (UIElement.VisibilityProperty, Visibility.Visible, "mark")));
        st.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        return st;
    }
}
