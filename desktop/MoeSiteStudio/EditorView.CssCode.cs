using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private static bool TryPx(string value, out int n)
    {
        n = 0;
        var m = Regex.Match((value ?? "").Trim(), @"^(-?\d+(?:\.\d+)?)px$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        if (!double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return false;
        n = (int)Math.Round(d);
        return true;
    }

    /// <summary>把区块当前的属性（外观 / 样式 / 文字 / 按钮 / 自定义样式）合成为一份可直接编辑的 CSS 文本。</summary>
    private string CurrentCss(JsonObject block)
    {
        var p = PropsOf(block);
        var type = J.S(block, "type");
        var sb = new StringBuilder();
        sb.AppendLine(L.T("/* 当前区块样式：修改后会自动同步回「外观」和基础设置 */", "/* Current block CSS: edits sync back to Appearance / Basic settings */"));
        void Add(string k, string v) { if (!string.IsNullOrWhiteSpace(v)) sb.Append(k).Append(':').Append(v).AppendLine(";"); }
        void AddInt(string k, string prop, int min, int max)
        {
            if (!p.TryGetPropertyValue(prop, out var node) || node == null) return;
            int v = J.I(p, prop, 0);
            if (v >= min && v <= max) Add(k, v + "px");
        }
        var bg = J.S(p, "boxBg").Trim();
        if (bg.Length > 0) Add("background", bg);
        AddInt("padding", "boxPadding", 0, type == "button" ? 120 : 160);
        if (type == "card")
        {
            var cr = Math.Clamp(J.I(p, "cardRadius", 24), 0, 96);
            Add("border-radius", cr + "px");
        }
        else
        {
            AddInt("border-radius", "boxRadius", 0, 96);
            if (type == "button" && !p.ContainsKey("boxRadius")) Add("border-radius", "24px");
        }
        AddInt("margin-top", "boxMarginTop", 0, 240);
        AddInt("margin-bottom", "boxMarginBottom", 0, 240);
        var mw = J.I(p, "boxMaxWidth", 0);
        if (mw >= 200 && mw <= 1600)
        {
            Add("width", "100%");
            Add("max-width", mw + "px");
            Add("margin-left", "auto");
            Add("margin-right", "auto");
        }
        var mh = J.I(p, "boxMinHeight", 0);
        if (mh >= 1 && mh <= (type == "button" ? 600 : 2000)) Add("min-height", mh + "px");
        if (J.B(p, "boxShadow", false)) Add("box-shadow", "0 12px 32px rgba(20,40,60,.16)");
        var border = J.S(p, "boxBorder").Trim();
        if (border.Length > 0) Add("border", border);
        if (J.S(p, "align") == "free")
        {
            var fx = Math.Clamp(J.I(p, "freeX", 0), -2000, 2000);
            var fy = Math.Clamp(J.I(p, "freeY", 0), -2000, 2000);
            Add("transform", $"translate({fx}px,{fy}px)");
            Add("position", "relative");
            Add("z-index", "2");
        }
        if (type == "button")
        {
            AddInt("width", "btnWidth", 40, 1200);
            AddInt("height", "btnHeight", 24, 400);
        }
        if (IsHexColor(J.S(p, "color"))) Add("color", J.S(p, "color").Trim());
        AddInt("font-size", "fontSize", 8, 96);
        var custom = J.S(p, "customStyle").Trim();
        if (custom.Length > 0) sb.AppendLine(custom);
        return sb.ToString().TrimEnd() + "\n";
    }

    private TabItem CssCodeTab(JsonObject block)
    {
        var p = PropsOf(block);
        var id = J.S(block, "id");
        const string hint = "支持 CSS 语法高亮、补全（Ctrl+空格）与查找（Ctrl+F）；修改背景、圆角、边距、边框、字号、颜色、按钮宽高等会自动同步回「外观」与基础设置";
        return Tab("CSS代码",
            Ui.Field("当前区块 CSS（直接修改，自动同步到外观与基础设置）", CodeField(CurrentCss(block), CodeEditor.CodeLang.Css, t => ApplyCssText(id, t), 300), hint),
            Ui.Field("自定义 CSS 类名（customClass）", TxtField(J.S(p, "customClass"), t => PatchProp("customClass", t)),
                "会加到该区块的 <section class=\"…\"> 上，配合站点设置里的自定义 CSS 实现更多效果"));
    }
}
