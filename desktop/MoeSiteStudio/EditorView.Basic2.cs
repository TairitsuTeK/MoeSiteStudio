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
        _basicHost!.Children.Add(Ui.Field("对齐方式", Ui.Seg(J.S(p, "align", def), AlignOptions(), v => PatchProp("align", v))));
    }

    private void AddBasicFields(string type, JsonObject p)
    {
        switch (type)
        {
            case "heading":
                AddBasicText("标题文字", "text", p, true, 60);
                _basicHost!.Children.Add(Ui.Field("标题级别", Ui.Seg("h" + J.I(p, "level", 2), new[] { ("h1", "H1"), ("h2", "H2"), ("h3", "H3") }, v => PatchProp("level", v == "h1" ? 1 : v == "h3" ? 3 : 2))));
                AddBasicAlign(p, "left");
                break;
            case "paragraph":
                AddBasicText("段落文字", "text", p, true, 84);
                _basicHost!.Children.Add(Ui.Field("字号", Ui.Seg(J.S(p, "size", "md"), new[] { ("sm", "小"), ("md", "中"), ("lg", "大") }, v => PatchProp("size", v))));
                AddBasicAlign(p, "left");
                break;
            case "image":
                _basicHost!.Children.Add(Ui.Field("图片", ImageField(J.S(p, "src"), v => PatchProp("src", v))));
                AddBasicText("图片说明（可选）", "caption", p);
                break;
            case "button":
                AddBasicText("按钮文字", "label", p);
                _basicHost!.Children.Add(Ui.Field("点击后跳转到", LinkField(J.S(p, "href"), v => PatchProp("href", v))));
                _basicHost.Children.Add(Ui.Field("按钮风格", Ui.Seg(J.S(p, "style", "primary"), new[] { ("primary", "主按钮"), ("soft", "柔和"), ("ghost", "描边") }, v => PatchProp("style", v))));
                break;
            case "card":
                AddBasicText("卡片标题", "title", p);
                AddBasicText("卡片正文", "text", p, true, 70);
                AddBasicText("链接文字（可选）", "linkLabel", p);
                break;
            case "divider":
                _basicHost!.Children.Add(Ui.Field("线条样式", Ui.Seg(J.S(p, "style", "solid"), new[] { ("solid", "实线"), ("dashed", "虚线"), ("dotted", "点线"), ("gradient", "渐变") }, v => PatchProp("style", v))));
                _basicHost.Children.Add(Ui.Field("长度", Ui.Seg(J.S(p, "width", "full"), new[] { ("small", "短"), ("medium", "中"), ("full", "全宽") }, v => PatchProp("width", v))));
                break;
            case "list":
                AddBasicText("列表内容（每行一项）", "items", p, true, 100);
                var ordered = Ui.Check("使用数字编号（有序列表）", J.B(p, "ordered", false), b => PatchProp("ordered", b));
                ordered.Margin = new Thickness(0, 2, 0, 8);
                _basicHost!.Children.Add(ordered);
                break;
            case "quote":
                AddBasicText("引用文字", "text", p, true, 84);
                AddBasicText("出处 / 作者（可选）", "cite", p);
                break;
            case "code":
                _basicHost!.Children.Add(Ui.Field("语言", Ui.Combo(J.S(p, "language", "html"), new[] { ("html", "HTML"), ("css", "CSS"), ("js", "JavaScript"), ("text", "纯文本") }, v => PatchProp("language", v))));
                var codeHint = Ui.Text("代码内容与代码补全请在详细设置标签页的代码编辑器里修改。", 11.5, Ui.BrMuted, wrap: true);
                codeHint.Margin = new Thickness(0, 2, 0, 8);
                _basicHost.Children.Add(codeHint);
                _basicHost.Children.Add(Ui.Btn("打开代码编辑器 ↗", false, () => OpenDetailTabFor(_blockId), small: true));
                break;
            case "video":
                AddBasicText("视频地址", "src", p, false, double.NaN, "assets/xxx.mp4 或 https://…mp4");
                AddBasicText("视频说明（可选）", "caption", p);
                break;
            case "links":
                AddBasicText("每行一条：文字 | 链接", "items", p, true, 100, "如：关于我 | page:about");
                break;
            case "gallery":
                AddBasicText("每行一张：图片地址 | 说明", "items", p, true, 100, "如：assets/sakura-painting.svg | 我的画");
                break;
            case "spacer":
                _basicHost!.Children.Add(Ui.Field("空白高度", Ui.SliderRow(0, 400, J.I(p, "height", 48), "px", v => PatchProp("height", v))));
                break;
            case "html":
                var htmlHint = Ui.Text("HTML 源码（支持代码补全 / 语法高亮）请在详细设置标签页的代码编辑器中修改。", 11.5, Ui.BrMuted, wrap: true);
                htmlHint.Margin = new Thickness(0, 2, 0, 8);
                _basicHost!.Children.Add(htmlHint);
                _basicHost.Children.Add(Ui.Btn("打开 HTML 代码编辑器 ↗", false, () => OpenDetailTabFor(_blockId), small: true));
                break;
        }
    }
}
