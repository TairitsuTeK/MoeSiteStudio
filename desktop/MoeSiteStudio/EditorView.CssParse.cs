using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MoeSiteStudio;

public partial class EditorView
{
    /// <summary>解析用户在「CSS代码」标签里编辑的 CSS，把已知属性同步回区块设置，其余写入 customStyle。</summary>
    private void ApplyCssText(string blockId, string text)
    {
        var block = BlockById(blockId);
        if (block == null) return;
        var p = PropsOf(block);
        var type = J.S(block, "type");
        // 以当前编辑器内容为准：先清空已知样式属性，再按解析结果重新写入（这样删除某一行也会同步移除对应设置）
        foreach (var k in new[] { "boxBg", "boxPadding", "boxRadius", "cardRadius", "boxMarginTop", "boxMarginBottom", "boxMaxWidth", "boxMinHeight", "boxShadow", "boxBorder", "color", "fontSize", "btnWidth", "btnHeight" })
            p.Remove(k);
        var isFree = J.S(p, "align") == "free";
        if (isFree) { p.Remove("freeX"); p.Remove("freeY"); }
        var clean = Regex.Replace(text ?? "", @"/\*.*?\*/", "", RegexOptions.Singleline);
        var custom = new List<string>();
        foreach (var piece in clean.Split(';'))
        {
            var decl = piece.Trim();
            var idx = decl.IndexOf(':');
            if (idx <= 0) continue;
            var key = decl.Substring(0, idx).Trim().ToLowerInvariant();
            var val = decl.Substring(idx + 1).Trim();
            if (key.Length == 0 || val.Length == 0) continue;
            switch (key)
            {
                case "background":
                    if (val == "none" || val == "transparent") p.Remove("boxBg"); else p["boxBg"] = val;
                    break;
                case "padding":
                    if (TryPx(val, out var pad) && pad >= 0 && pad <= 160) p["boxPadding"] = pad; else custom.Add(decl + ";");
                    break;
                case "border-radius":
                    if (type == "card")
                    {
                        if (TryPx(val, out var crad) && crad >= 0 && crad <= 96) p["cardRadius"] = crad; else custom.Add(decl + ";");
                    }
                    else if (TryPx(val, out var rad) && rad >= 0 && rad <= 96) p["boxRadius"] = rad;
                    else custom.Add(decl + ";");
                    break;
                case "margin-top":
                    if (TryPx(val, out var mt) && mt >= 0 && mt <= 240) p["boxMarginTop"] = mt; else custom.Add(decl + ";");
                    break;
                case "margin-bottom":
                    if (TryPx(val, out var mb) && mb >= 0 && mb <= 240) p["boxMarginBottom"] = mb; else custom.Add(decl + ";");
                    break;
                case "max-width":
                    if (val == "none") p.Remove("boxMaxWidth");
                    else if (TryPx(val, out var mw) && mw >= 200 && mw <= 1600) p["boxMaxWidth"] = mw;
                    else custom.Add(decl + ";");
                    break;
                case "min-height":
                    if (val == "0" || val == "0px" || val == "auto" || val == "none") p.Remove("boxMinHeight");
                    else if (TryPx(val, out var mh) && mh >= 1 && mh <= 2000) p["boxMinHeight"] = mh;
                    else custom.Add(decl + ";");
                    break;
                case "width":
                    if (val == "100%" || val == "auto") break;
                    if (type == "button" && TryPx(val, out var bw) && bw >= 40 && bw <= 1200) p["btnWidth"] = bw;
                    else custom.Add(decl + ";");
                    break;
                case "height":
                    if (type == "button" && TryPx(val, out var bh) && bh >= 24 && bh <= 400) p["btnHeight"] = bh;
                    else custom.Add(decl + ";");
                    break;
                case "margin-left":
                case "margin-right":
                    if (val != "auto") custom.Add(decl + ";");
                    break;
                case "color":
                    if (IsHexColor(val)) p["color"] = val; else custom.Add(decl + ";");
                    break;
                case "font-size":
                    if (TryPx(val, out var fs) && fs >= 8 && fs <= 96) p["fontSize"] = fs; else custom.Add(decl + ";");
                    break;
                case "box-shadow":
                    if (val == "none") p.Remove("boxShadow");
                    else if (val.Replace(" ", "") == "012px32pxrgba(20,40,60,.16)") p["boxShadow"] = true;
                    else custom.Add(decl + ";");
                    break;
                case "border":
                    if (val == "none" || val == "0") p.Remove("boxBorder"); else p["boxBorder"] = val;
                    break;
                case "transform":
                    if (J.S(p, "align") == "free")
                    {
                        var tm = Regex.Match(val, @"translate\(\s*(-?\d+(?:\.\d+)?)px\s*,\s*(-?\d+(?:\.\d+)?)px\s*\)");
                        if (tm.Success)
                        {
                            p["freeX"] = (int)Math.Clamp(Math.Round(double.Parse(tm.Groups[1].Value, CultureInfo.InvariantCulture)), -2000, 2000);
                            p["freeY"] = (int)Math.Clamp(Math.Round(double.Parse(tm.Groups[2].Value, CultureInfo.InvariantCulture)), -2000, 2000);
                            break;
                        }
                    }
                    custom.Add(decl + ";");
                    break;
                case "position":
                    if (!(J.S(p, "align") == "free" && val == "relative")) custom.Add(decl + ";");
                    break;
                case "z-index":
                    if (!(J.S(p, "align") == "free" && val == "2")) custom.Add(decl + ";");
                    break;
                default:
                    custom.Add(decl + ";");
                    break;
            }
        }
        if (custom.Count > 0) p["customStyle"] = string.Join("\n", custom);
        else p.Remove("customStyle");
        MarkDirty();
        UpdateRowSummary(blockId);
        _previewTimer.Stop();
        _previewTimer.Start();
    }
}
