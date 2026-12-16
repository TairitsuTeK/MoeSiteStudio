using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private static string ComposeBorder(int width, string style, string color)
    {
        if (string.IsNullOrWhiteSpace(style)) return "";
        var c = string.IsNullOrWhiteSpace(color) ? "#4fb8dc" : color.Trim();
        return $"{Math.Clamp(width, 1, 12)}px {style} {c}";
    }

    private static (int width, string style, string color) ParseBorder(string raw)
    {
        var r = (raw ?? "").Trim();
        var m = Regex.Match(r, @"^(\d+)\s*px\s+(solid|dashed|dotted|double|groove|ridge|inset|outset)\s+(.+)$", RegexOptions.IgnoreCase);
        if (m.Success)
        {
            var w = int.TryParse(m.Groups[1].Value, out var parsed) ? parsed : 2;
            return (Math.Clamp(w, 1, 12), m.Groups[2].Value.ToLowerInvariant(), m.Groups[3].Value.Trim());
        }
        return (2, "", "");
    }

    /// <summary>边框选择器：样式下拉 + 粗细滑块 + 颜色选择（不让用户手写 CSS border）。</summary>
    private UIElement[] BorderPickerFields(JsonObject block, JsonObject p, Action onChanged = null)
    {
        var (bw, bs, bc) = ParseBorder(J.S(p, "boxBorder"));
        if (string.IsNullOrEmpty(bc)) bc = ThemePrimary();
        void Apply()
        {
            PatchProp("boxBorder", ComposeBorder(bw, bs, bc));
            onChanged?.Invoke();
        }
        var styleCombo = Ui.Combo(bs, new[]
        {
            ("", "无边框"), ("solid", "实线"), ("dashed", "虚线"), ("dotted", "点线"), ("double", "双线"),
        }, v => { bs = v; Apply(); });
        var widthSlider = Ui.SliderRow(1, 8, bw, "px", v => { bw = v; if (!string.IsNullOrEmpty(bs)) Apply(); });
        var colorField = ColorField(bc, false, ThemePrimary(), hex => { bc = hex; if (!string.IsNullOrEmpty(bs)) Apply(); });
        return new UIElement[]
        {
            Ui.Field("边框样式", styleCombo),
            Ui.Field("边框粗细", widthSlider),
            Ui.Field("边框颜色", colorField),
        };
    }

    /// <summary>按区块类型适配「外观」字段：分隔线 / 间距 / 图片 / 按钮只显示各自真正生效的设置。</summary>
    private TabItem AppearanceTab(JsonObject block)
    {
        var p = PropsOf(block);
        var type = J.S(block, "type");
        bool isDivider = type == "divider", isSpacer = type == "spacer", isButton = type == "button", isImage = type == "image", isColorBlock = type == "colorblock";
        var fields = new List<UIElement>();

        UIElement PaddingField() => Ui.Field("内边距", Ui.SliderRow(0, 96, J.I(p, "boxPadding", 0), "px", v => PatchProp("boxPadding", v)));
        UIElement MarginTopField() => Ui.Field(isDivider || isSpacer ? "上间距" : "上外边距", Ui.SliderRow(0, 120, J.I(p, "boxMarginTop", 0), "px", v => PatchProp("boxMarginTop", v)));
        UIElement MarginBottomField() => Ui.Field(isDivider || isSpacer ? "下间距" : "下外边距", Ui.SliderRow(0, 120, J.I(p, "boxMarginBottom", 0), "px", v => PatchProp("boxMarginBottom", v)));
        UIElement MaxWidthField() => Ui.Field("最大宽度（0 = 跟随页面容器；也可在预览里拖动左右边 / 右下角缩放）", Ui.SliderRow(0, 1200, J.I(p, "boxMaxWidth", 0), "px", v => PatchProp("boxMaxWidth", v)));
        UIElement MinHeightField() => Ui.Field("最小高度（0 = 随内容自适应；也可在预览里拖动底边 / 右下角缩放）", Ui.SliderRow(0, 1200, J.I(p, "boxMinHeight", 0), "px", v => PatchProp("boxMinHeight", v)));
        UIElement ShadowField() => CheckField("添加柔和阴影", J.B(p, "boxShadow", false), b => PatchProp("boxShadow", b));

        if (isDivider)
        {
            fields.Add(MaxWidthField());
            fields.Add(MarginTopField());
            fields.Add(MarginBottomField());
        }
        else if (isSpacer)
        {
            fields.Add(MarginTopField());
            fields.Add(MarginBottomField());
        }
        else if (isColorBlock)
        {
            // 纯色背景的颜色 / 高度 / 圆角在「背景」标签里设置，这里只保留位置和宽度
            fields.Add(MarginTopField());
            fields.Add(MarginBottomField());
            fields.Add(MaxWidthField());
        }
        else if (isButton)
        {
            fields.Add(Ui.Field("按钮颜色（背景色 / 渐变，留空 = 使用按钮风格默认）", TxtField(J.S(p, "boxBg"), t => PatchProp("boxBg", t.Trim())),
                "例如：#ff6fa5 或 linear-gradient(135deg,#35b7d8,#6b90f8)"));
            fields.Add(Ui.Field("按钮宽度（0 = 随文字自适应；也可直接在预览里拖动按钮边线）", Ui.SliderRow(0, 600, J.I(p, "btnWidth", 0), "px", v => PatchProp("btnWidth", v))));
            fields.Add(Ui.Field("按钮高度（0 = 随内容自适应；也可直接在预览里拖动按钮底边）", Ui.SliderRow(0, 200, J.I(p, "btnHeight", 0), "px", v => PatchProp("btnHeight", v))));
            fields.Add(Ui.Field("按钮内边距", Ui.SliderRow(0, 96, J.I(p, "boxPadding", 0), "px", v => PatchProp("boxPadding", v))));
            fields.Add(Ui.Field("按钮圆角", Ui.SliderRow(0, 64, J.I(p, "boxRadius", 24), "px", v => PatchProp("boxRadius", v))));
            fields.AddRange(BorderPickerFields(block, p));
            fields.Add(ShadowField());
            fields.Add(MarginTopField());
            fields.Add(MarginBottomField());
        }
        else
        {
            UIElement radiusField = null;
            bool hasBg = !string.IsNullOrWhiteSpace(J.S(p, "boxBg"));
            bool hasBorder = !string.IsNullOrWhiteSpace(J.S(p, "boxBorder"));
            bool hasShadow = J.B(p, "boxShadow", false);
            void UpdateRadius()
            {
                if (radiusField == null) return;
                radiusField.Visibility = (hasBg || hasBorder || hasShadow) ? Visibility.Visible : Visibility.Collapsed;
            }
            fields.Add(Ui.Field("背景（背景色 / 渐变，留空 = 透明）", TxtField(J.S(p, "boxBg"), t =>
            {
                PatchProp("boxBg", t.Trim());
                hasBg = t.Trim().Length > 0;
                UpdateRadius();
            }), "例如：#eef8ff 或 linear-gradient(135deg,#4fb8dc,#6f8cff)"));
            if (type == "card")
            {
                // 卡片自带独立的卡片表面：圆角直接作用于卡片本身
                fields.Add(Ui.Field("卡片圆角", Ui.SliderRow(0, 64, J.I(p, "cardRadius", 24), "px", v => PatchProp("cardRadius", v))));
            }
            else if (!isImage)
            {
                radiusField = Ui.Field("圆角大小", Ui.SliderRow(0, 64, J.I(p, "boxRadius", 0), "px", v => PatchProp("boxRadius", v)),
                    "仅当区块设置了背景、边框或阴影时圆角才会显示");
                fields.Add(radiusField);
            }
            fields.Add(PaddingField());
            fields.Add(MarginTopField());
            fields.Add(MarginBottomField());
            fields.Add(MaxWidthField());
            fields.Add(MinHeightField());
            fields.AddRange(BorderPickerFields(block, p, () =>
            {
                hasBorder = !string.IsNullOrWhiteSpace(J.S(PropsOf(block), "boxBorder"));
                UpdateRadius();
            }));
            fields.Add(CheckField("添加柔和阴影", hasShadow, b =>
            {
                PatchProp("boxShadow", b);
                hasShadow = b;
                UpdateRadius();
            }));
            UpdateRadius();
        }
        return Tab("外观", fields.ToArray());
    }
}
