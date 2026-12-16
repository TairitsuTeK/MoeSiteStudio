using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private void AddBasicText(string label, string key, JsonObject p, bool multiline = false, double height = double.NaN, string hint = null)
    {
        _basicHost!.Children.Add(Ui.Field(label, Ui.Input(J.S(p, key), t => PatchProp(key, t), multiline, height), hint));
    }

    private void AddBasicAlign(JsonObject p, string def)
    {
        var options = new[]
        {
            ("left", "左对齐"), ("center", "居中"), ("right", "右对齐"), ("free", "不对齐（可在预览中自由拖动）"),
        };
        var combo = Ui.Combo(J.S(p, "align", def), options, v =>
        {
            PatchProp("align", v);
            if (v == "free") _win.Toast(L.T("已开启「不对齐」：直接在预览页按住组件拖动到任意位置即可"));
        });
        _basicHost!.Children.Add(Ui.Field("对齐方式", combo, "选择「不对齐」后，可在预览页直接拖动组件到任意位置"));
    }

    /// <summary>含文字组件的基础文字样式：字体颜色 + 字体大小（0 = 默认）。</summary>
    private void AddBasicTextStyle(JsonObject p)
    {
        _basicHost!.Children.Add(Ui.Field("字体颜色", ColorField(J.S(p, "color"), true, ThemePrimary(), hex => PatchProp("color", hex)),
            "留空 = 使用主题文字颜色"));
        _basicHost!.Children.Add(Ui.Field("字体大小（0 = 默认大小）", Ui.SliderRow(0, 96, J.I(p, "fontSize", 0), "px", v => PatchProp("fontSize", v))));
    }

    private void AddBasicFields(string type, JsonObject p)
    {
        switch (type)
        {
            case "heading":
                AddBasicText("标题文字", "text", p, true, 60);
                _basicHost!.Children.Add(Ui.Field("标题级别", Ui.Seg("h" + J.I(p, "level", 2), new[] { ("h1", "H1"), ("h2", "H2"), ("h3", "H3") }, v => PatchProp("level", v == "h1" ? 1 : v == "h3" ? 3 : 2))));
                AddBasicAlign(p, "left");
                AddBasicTextStyle(p);
                break;
            case "paragraph":
                AddBasicText("段落文字", "text", p, true, 84);
                _basicHost!.Children.Add(Ui.Field("字号", Ui.Seg(J.S(p, "size", "md"), new[] { ("sm", "小"), ("md", "中"), ("lg", "大") }, v => PatchProp("size", v))));
                AddBasicAlign(p, "left");
                AddBasicTextStyle(p);
                break;
            case "image":
                _basicHost!.Children.Add(Ui.Field("图片", ImageField(J.S(p, "src"), v => PatchProp("src", v))));
                AddBasicText("图片说明（可选）", "caption", p);
                AddBasicAlign(p, "center");
                break;
            case "button":
                AddBasicText("按钮文字", "label", p);
                _basicHost!.Children.Add(Ui.Field("点击后跳转到", LinkField(J.S(p, "href"), v => PatchProp("href", v))));
                _basicHost.Children.Add(Ui.Field("按钮风格", Ui.Seg(J.S(p, "style", "primary"), new[] { ("primary", "主按钮"), ("soft", "柔和"), ("ghost", "描边") }, v => PatchProp("style", v))));
                _basicHost.Children.Add(Ui.Field("按钮颜色", ColorField(J.S(p, "boxBg"), true, ThemePrimary(), hex => PatchProp("boxBg", hex)), "留空 = 使用按钮风格的默认颜色"));
                AddBasicTextStyle(p);
                _basicHost.Children.Add(Ui.Field("按钮宽度（0 = 随文字自适应）", Ui.SliderRow(0, 600, J.I(p, "btnWidth", 0), "px", v => PatchProp("btnWidth", v))));
                _basicHost.Children.Add(Ui.Field("按钮高度（0 = 随内容自适应）", Ui.SliderRow(0, 200, J.I(p, "btnHeight", 0), "px", v => PatchProp("btnHeight", v))));
                var fxHint = Ui.Text("点击后的交互动作、动画与特效请在「详细设置 ↗ → 可视化交互」中用积木配置。", 11.5, Ui.BrMuted, wrap: true);
                fxHint.Margin = new Thickness(0, 0, 0, 8);
                _basicHost.Children.Add(fxHint);
                AddBasicAlign(p, "left");
                break;
            case "card":
                AddBasicText("卡片标题", "title", p);
                AddBasicText("卡片正文", "text", p, true, 70);
                AddBasicText("链接文字（可选）", "linkLabel", p);
                AddBasicTextStyle(p);
                AddBasicAlign(p, "left");
                break;
            case "divider":
                _basicHost!.Children.Add(Ui.Field("线条样式", Ui.Seg(J.S(p, "style", "solid"), new[] { ("solid", "实线"), ("dashed", "虚线"), ("dotted", "点线"), ("gradient", "渐变") }, v => PatchProp("style", v))));
                _basicHost.Children.Add(Ui.Field("长度", Ui.Seg(J.S(p, "width", "full"), new[] { ("small", "短"), ("medium", "中"), ("full", "全宽") }, v => PatchProp("width", v))));
                AddBasicAlign(p, "left");
                break;
            case "list":
                AddBasicText("列表内容（每行一项）", "items", p, true, 100);
                var ordered = Ui.Check("使用数字编号（有序列表）", J.B(p, "ordered", false), b => PatchProp("ordered", b));
                ordered.Margin = new Thickness(0, 2, 0, 8);
                _basicHost!.Children.Add(ordered);
                AddBasicAlign(p, "left");
                AddBasicTextStyle(p);
                break;
            case "quote":
                AddBasicText("引用文字", "text", p, true, 84);
                AddBasicText("出处 / 作者（可选）", "cite", p);
                AddBasicAlign(p, "left");
                AddBasicTextStyle(p);
                break;
            case "code":
                _basicHost!.Children.Add(Ui.Field("语言", Ui.Combo(J.S(p, "language", "html"), new[] { ("html", "HTML"), ("css", "CSS"), ("js", "JavaScript"), ("text", "纯文本") }, v => PatchProp("language", v))));
                var codeHint = Ui.Text("代码内容与代码补全请在「CSS代码 / 详细设置」标签页的代码编辑器里修改。", 11.5, Ui.BrMuted, wrap: true);
                codeHint.Margin = new Thickness(0, 2, 0, 8);
                _basicHost.Children.Add(codeHint);
                AddBasicAlign(p, "left");
                break;
            case "video":
                AddBasicText("视频地址", "src", p, false, double.NaN, "assets/xxx.mp4 或 https://…mp4");
                AddBasicText("视频说明（可选）", "caption", p);
                AddBasicAlign(p, "left");
                break;
            case "links":
                AddBasicText("每行一条：文字 | 链接", "items", p, true, 100, "如：关于我 | page:about");
                AddBasicAlign(p, "left");
                AddBasicTextStyle(p);
                break;
            case "gallery":
                AddBasicText("每行一张：图片地址 | 说明", "items", p, true, 100, "如：assets/sakura-painting.svg | 我的画");
                AddBasicAlign(p, "left");
                break;
            case "spacer":
                _basicHost!.Children.Add(Ui.Field("空白高度", Ui.SliderRow(0, 400, J.I(p, "height", 48), "px", v => PatchProp("height", v))));
                AddBasicAlign(p, "left");
                break;
            case "colorblock":
                _basicHost!.Children.Add(Ui.Field("背景颜色", ColorField(J.S(p, "color"), true, "#a8e4f6", hex => PatchProp("color", hex)), "留空 = 默认浅水色 #a8e4f6"));
                _basicHost.Children.Add(Ui.Field("背景高度", Ui.SliderRow(20, 800, J.I(p, "height", 140), "px", v => PatchProp("height", v))));
                _basicHost.Children.Add(Ui.Field("背景圆角", Ui.SliderRow(0, 64, J.I(p, "radius", 18), "px", v => PatchProp("radius", v))));
                break;
            case "effect":
            {
                var fxOpts = new List<(string, string)>();
                foreach (var eff in Effects) fxOpts.Add((eff.Id, eff.Label));
                _basicHost!.Children.Add(Ui.Field("特效类型", Ui.Combo(J.S(p, "effect", "typewriter"), fxOpts.ToArray(), v => PatchProp("effect", v))));
                AddBasicText("文字内容（文字类特效使用）", "text", p, true, 64, "打字机 / 流光文字 / 漂浮卡片 会显示这里的文字；飘落花瓣 / 星光 / 鼠标光晕忽略此项");
                break;
            }
            case "html":
                var htmlHint = Ui.Text("HTML 源码（支持代码补全 / 语法高亮）请在详细设置标签页的代码编辑器中修改（点击右上角「详细设置 ↗」）。", 11.5, Ui.BrMuted, wrap: true);
                htmlHint.Margin = new Thickness(0, 2, 0, 8);
                _basicHost!.Children.Add(htmlHint);
                AddBasicAlign(p, "left");
                break;
        }
    }
}
