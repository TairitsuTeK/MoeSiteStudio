using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private void RebuildDetailTabs()
    {
        if (_detailTabs == null) return;
        var block = BlockById(_activeTab.Length > 0 ? _activeTab : _blockId);
        if (block == null) return;
        var meta = MetaOf(J.S(block, "type"));
        if (_detailTitle != null) _detailTitle.Text = $"🧩 {meta.Label} · 详细设置（{meta.Hint}）";
        _detailTabs.Items.Clear();
        foreach (var tab in BuildBlockTabs(block)) _detailTabs.Items.Add(tab);
        if (_detailTabs.Items.Count > 0) _detailTabs.SelectedIndex = 0;
    }

    /// <summary>预览里直接拖动缩放后同步详细设置里的数值，同时保持当前选中的标签页不跳回第一个。</summary>
    private void RefreshDetailKeepTabIfOpen()
    {
        if (_detailTabs == null || _activeTab.Length == 0) return;
        if (BlockById(_activeTab) == null) return;
        var idx = _detailTabs.SelectedIndex;
        RebuildDetailTabs();
        if (idx >= 0 && idx < _detailTabs.Items.Count) _detailTabs.SelectedIndex = idx;
    }

    private static TabItem Tab(string header, params UIElement[] fields)
    {
        var sp = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
        foreach (var f in fields) sp.Children.Add(f);
        return new TabItem
        {
            Header = header,
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = sp, Padding = new Thickness(0, 0, 6, 0),
            },
        };
    }

    private void PatchProp(string key, object value)
    {
        var block = BlockById(_blockId);
        if (block == null) return;
        SetProp(PropsOf(block), key, value);
        MarkDirty();
        UpdateRowSummary(_blockId);
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void PatchSetting(string key, object value)
    {
        if (_settings == null) return;
        SetProp(_settings, key, value);
        MarkDirty();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private static void SetProp(JsonObject obj, string key, object value)
    {
        switch (value)
        {
            case string s: obj[key] = s; break;
            case bool b: obj[key] = b; break;
            case int i: obj[key] = i; break;
            case long l: obj[key] = l; break;
            case double d: obj[key] = d; break;
            default: obj[key] = value?.ToString() ?? ""; break;
        }
    }

    private JsonObject ThemeObj()
    {
        if (_settings["theme"] is JsonObject th) return th;
        var nt = new JsonObject
        {
            ["preset"] = "aqua", ["mode"] = "light", ["primary"] = "#4fb8dc", ["accent"] = "#6f8cff",
            ["background"] = "#f2fbfe", ["surface"] = "#ffffff", ["text"] = "#1f4252", ["muted"] = "#6c93a4", ["font"] = "rounded",
        };
        _settings["theme"] = nt;
        return nt;
    }

    private string ThemePrimary() => J.S(ThemeObj(), "primary", "#4fb8dc");

    private static (string, string)[] AlignOptions() => new[] { ("left", "左对齐"), ("center", "居中"), ("right", "右对齐") };

    private TabItem AdvancedTab(JsonObject block)
    {
        var p = PropsOf(block);
        return Tab("高级 · 代码",
            Ui.Field("自定义 CSS 类名（customClass）", TxtField(J.S(p, "customClass"), t => PatchProp("customClass", t)),
                "会加到该区块的 <section class=\"…\"> 上，配合「站点设置 → 自定义 CSS」可以实现任意样式"),
            Ui.Field("自定义内联样式（customStyle）", CodeField(J.S(p, "customStyle"), CodeEditor.CodeLang.Css, t => PatchProp("customStyle", t), 140),
                "例如：border:2px dashed #333; transform:rotate(-1deg); 支持语法高亮与补全（Ctrl+空格）"),
            Ui.Field("区块 ID（只读，可用于高级 CSS 选择器）", Ui.Text(J.S(block, "id"), 12, Ui.BrMuted),
                "想实现老 IE 风格（<marquee>、<table>、<font> 等），可添加「自定义 HTML」区块，或在右侧「站点设置 → 自定义 CSS / JS」里直接写代码"));
    }

    private TabItem AppearanceTab(JsonObject block)
    {
        var p = PropsOf(block);
        return Tab("外观",
            Ui.Field("背景（背景色 / 渐变，留空 = 透明）", TxtField(J.S(p, "boxBg"), t => PatchProp("boxBg", t.Trim())),
                "例如：#eef8ff 或 linear-gradient(135deg,#4fb8dc,#6f8cff)"),
            Ui.Field("圆角大小", Ui.SliderRow(0, 64, J.I(p, "boxRadius", 0), "px", v => PatchProp("boxRadius", v))),
            Ui.Field("内边距", Ui.SliderRow(0, 96, J.I(p, "boxPadding", 0), "px", v => PatchProp("boxPadding", v))),
            Ui.Field("上外边距", Ui.SliderRow(0, 120, J.I(p, "boxMarginTop", 0), "px", v => PatchProp("boxMarginTop", v))),
            Ui.Field("下外边距", Ui.SliderRow(0, 120, J.I(p, "boxMarginBottom", 0), "px", v => PatchProp("boxMarginBottom", v))),
            Ui.Field("最大宽度（0 = 跟随页面容器；也可在预览里拖动左右边 / 右下角缩放）", Ui.SliderRow(0, 1200, J.I(p, "boxMaxWidth", 0), "px", v => PatchProp("boxMaxWidth", v))),
            Ui.Field("最小高度（0 = 随内容自适应；也可在预览里拖动底边 / 右下角缩放）", Ui.SliderRow(0, 1200, J.I(p, "boxMinHeight", 0), "px", v => PatchProp("boxMinHeight", v))),
            Ui.Field("边框（CSS border 写法，留空 = 无）", TxtField(J.S(p, "boxBorder"), t => PatchProp("boxBorder", t.Trim())),
                "例如：2px dashed #4fb8dc 或 1px solid rgba(0,0,0,.2)"),
            CheckField("添加柔和阴影", J.B(p, "boxShadow", false), b => PatchProp("boxShadow", b)));
    }
}
