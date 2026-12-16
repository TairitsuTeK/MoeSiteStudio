using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    private static bool IsHexColor(string s) => System.Text.RegularExpressions.Regex.IsMatch((s ?? "").Trim(), "^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$");

    private UIElement TxtField(string value, Action<string> onChange, bool multiline = false, double height = double.NaN) => Ui.Input(value, onChange, multiline, height);

    private UIElement SegField(string value, (string, string)[] options, Action<string> onChange) => Ui.Seg(value, options, onChange);

    private UIElement CheckField(string label, bool value, Action<bool> onChange)
    {
        var cb = Ui.Check(label, value, onChange);
        cb.Margin = new Thickness(0, 2, 0, 8);
        return cb;
    }

    /// <summary>现代代码编辑器字段（语法高亮 / 行号 / 补全 / 查找）。</summary>
    private UIElement CodeField(string value, CodeEditor.CodeLang lang, Action<string> onChange, double height = 220)
    {
        var editor = new CodeEditor(lang, value ?? "", height);
        editor.TextChanged += t => onChange(t);
        return editor;
    }

    private UIElement ColorField(string value, bool allowEmpty, string fallback, Action<string> onChange)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Brush Normal(string v) => string.IsNullOrWhiteSpace(v) ? Ui.HexBrush(fallback, Ui.BrPrimary) : Ui.HexBrush(v, Ui.BrPrimary);
        var swatch = new Border
        {
            Width = 32, Height = 30, CornerRadius = new CornerRadius(8), Background = Normal(value), BorderBrush = Ui.BrBorderStrong,
            BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand, ToolTip = L.T("点击选择颜色"),
        };
        var hex = Ui.Input(string.IsNullOrWhiteSpace(value) ? "" : value, t =>
        {
            if (allowEmpty && string.IsNullOrWhiteSpace(t)) { onChange(""); swatch.Background = Normal(""); }
            else if (IsHexColor(t)) { onChange(t.Trim()); swatch.Background = Normal(t.Trim()); }
        });
        if (allowEmpty) hex.ToolTip = L.T("留空 = 使用主题颜色");
        hex.Margin = new Thickness(6, 0, 6, 0);
        swatch.MouseLeftButtonDown += (s, e) =>
        {
            var initial = IsHexColor(hex.Text) ? hex.Text.Trim() : fallback;
            var picked = Dlg.PickColor(Window.GetWindow(this), initial, "选择颜色");
            if (picked != null)
            {
                hex.Text = picked;
                onChange(picked);
                swatch.Background = Normal(picked);
            }
        };
        grid.Children.Add(swatch);
        Grid.SetColumn(hex, 1);
        grid.Children.Add(hex);
        if (allowEmpty)
        {
            var reset = Ui.Btn("默认", false, () =>
            {
                hex.Text = "";
                onChange("");
                swatch.Background = Normal("");
            }, small: true);
            Grid.SetColumn(reset, 2);
            grid.Children.Add(reset);
        }
        return grid;
    }
}
