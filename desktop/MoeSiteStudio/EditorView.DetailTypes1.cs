using System.Text.Json.Nodes;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private List<TabItem> BuildBlockTabs(JsonObject block)
    {
        var p = PropsOf(block);
        var tabs = J.S(block, "type") switch
        {
            "heading" => TabsHeading(p),
            "paragraph" => TabsParagraph(p),
            "image" => TabsImage(p),
            "button" => TabsButton(p),
            "card" => TabsCard(p),
            "divider" => TabsDivider(p),
            "list" => TabsList(p),
            "quote" => TabsQuote(p),
            "code" => TabsCode(p),
            "video" => TabsVideo(p),
            "links" => TabsLinks(p),
            "gallery" => TabsGallery(p),
            "spacer" => TabsSpacer(p),
            "colorblock" => TabsColorblock(p),
            "effect" => TabsEffect(p),
            "html" => TabsHtml(p),
            _ => new List<TabItem>(),
        };
        tabs.Add(AppearanceTab(block));
        tabs.Add(CssCodeTab(block));
        return tabs;
    }

    private List<TabItem> TabsHeading(JsonObject p) => new()
    {
        Tab("内容",
            Ui.Field("标题文字", TxtField(J.S(p, "text"), t => PatchProp("text", t), true, 72)),
            Ui.Field("锚点名称（可选）", TxtField(J.S(p, "anchor"), t => PatchProp("anchor", t)), "填写后可以用 #锚点 链接跳到这个标题，例如 about")),
        Tab("样式",
            Ui.Field("标题级别", SegField("h" + J.I(p, "level", 2), new[] { ("h1", "大标题 H1"), ("h2", "中标题 H2"), ("h3", "小标题 H3") }, v => PatchProp("level", v == "h1" ? 1 : v == "h3" ? 3 : 2))),
            Ui.Field("对齐方式", SegField(J.S(p, "align", "left"), AlignOptions(), v => PatchProp("align", v))),
            Ui.Field("文字颜色", ColorField(J.S(p, "color"), true, ThemePrimary(), hex => PatchProp("color", hex)))),
    };

    private List<TabItem> TabsParagraph(JsonObject p) => new()
    {
        Tab("内容", Ui.Field("段落文字", TxtField(J.S(p, "text"), t => PatchProp("text", t), true, 110))),
        Tab("样式",
            Ui.Field("字号", SegField(J.S(p, "size", "md"), new[] { ("sm", "小"), ("md", "中"), ("lg", "大") }, v => PatchProp("size", v))),
            Ui.Field("对齐方式", SegField(J.S(p, "align", "left"), AlignOptions(), v => PatchProp("align", v))),
            Ui.Field("文字颜色", ColorField(J.S(p, "color"), true, ThemePrimary(), hex => PatchProp("color", hex)))),
    };

    private List<TabItem> TabsImage(JsonObject p) => new()
    {
        Tab("图片",
            Ui.Field("图片", ImageField(J.S(p, "src"), v => PatchProp("src", v))),
            Ui.Field("替代文字 alt（无障碍 / 图片加载失败时显示）", TxtField(J.S(p, "alt"), t => PatchProp("alt", t))),
            Ui.Field("图片说明（显示在图片下方，可选）", TxtField(J.S(p, "caption"), t => PatchProp("caption", t)))),
        Tab("样式",
            Ui.Field("显示宽度", SegField(J.S(p, "width", "wide"), new[] { ("small", "小图"), ("medium", "中图"), ("wide", "宽图"), ("full", "铺满") }, v => PatchProp("width", v))),
            Ui.Field("圆角大小", Ui.SliderRow(0, 48, J.I(p, "radius", 18), "px", v => PatchProp("radius", v))),
            Ui.Field("对齐方式", SegField(J.S(p, "align", "center"), AlignOptions(), v => PatchProp("align", v)))),
    };

    private List<TabItem> TabsButton(JsonObject p) => new()
    {
        Tab("内容",
            Ui.Field("按钮文字", TxtField(J.S(p, "label"), t => PatchProp("label", t))),
            Ui.Field("点击后跳转到", LinkField(J.S(p, "href"), v => PatchProp("href", v))),
            CheckField("在新标签页打开（外部链接）", J.B(p, "newTab", false), b => PatchProp("newTab", b))),
        Tab("样式",
            Ui.Field("按钮风格", SegField(J.S(p, "style", "primary"), new[] { ("primary", "渐变主按钮"), ("soft", "柔和半透明"), ("ghost", "描边按钮") }, v => PatchProp("style", v))),
            Ui.Field("对齐方式", SegField(J.S(p, "align", "left"), AlignOptions(), v => PatchProp("align", v)))),
        Tab("JS 逻辑",
            Ui.Field("点击按钮时执行的 JavaScript（可选）", CodeField(J.S(p, "js"), CodeEditor.CodeLang.Js, t => PatchProp("js", t), 170),
                "例如：alert('你好！') 或 document.body.classList.toggle('party')；留空则只做普通链接跳转。当跳转地址为 # 或为空时会自动阻止页面跳回顶部。支持语法高亮与代码补全（Ctrl+空格）、Ctrl+F 查找")),
    };

    private List<TabItem> TabsCard(JsonObject p) => new()
    {
        Tab("内容",
            Ui.Field("卡片标题", TxtField(J.S(p, "title"), t => PatchProp("title", t))),
            Ui.Field("卡片正文", TxtField(J.S(p, "text"), t => PatchProp("text", t), true, 84))),
        Tab("图片", Ui.Field("卡片图片（可选）", ImageField(J.S(p, "image"), v => PatchProp("image", v)))),
        Tab("链接",
            Ui.Field("链接文字（留空则不显示链接）", TxtField(J.S(p, "linkLabel"), t => PatchProp("linkLabel", t))),
            Ui.Field("链接地址", LinkField(J.S(p, "href"), v => PatchProp("href", v)))),
        Tab("样式",
            Ui.Field("图文布局", SegField(J.S(p, "layout", "vertical"), new[] { ("vertical", "上图下文"), ("horizontal", "左图右文") }, v => PatchProp("layout", v))),
            CheckField("强调描边（看起来更醒目）", J.B(p, "accent", false), b => PatchProp("accent", b))),
    };

    private List<TabItem> TabsDivider(JsonObject p) => new()
    {
        Tab("样式",
            Ui.Field("线条样式", SegField(J.S(p, "style", "solid"), new[] { ("solid", "实线"), ("dashed", "虚线"), ("dotted", "点线"), ("gradient", "渐变色带") }, v => PatchProp("style", v))),
            Ui.Field("长度", SegField(J.S(p, "width", "full"), new[] { ("small", "短"), ("medium", "中"), ("full", "全宽") }, v => PatchProp("width", v))),
            Ui.Field("线条颜色", ColorField(J.S(p, "color"), true, ThemePrimary(), hex => PatchProp("color", hex)))),
    };

    private List<TabItem> TabsHtml(JsonObject p) => new()
    {
        Tab("HTML 源码",
            Ui.Field("原样输出到页面（不转义，支持任意 HTML / CSS / JS）", CodeField(J.S(p, "html"), CodeEditor.CodeLang.Html, t => PatchProp("html", t), 320),
                "支持语法高亮与代码补全：Ctrl+空格 补全标签/属性，Ctrl+F 查找；<marquee>、<table>、<font>、<iframe>、<style>、<script> 都能直接写")),
    };
}
