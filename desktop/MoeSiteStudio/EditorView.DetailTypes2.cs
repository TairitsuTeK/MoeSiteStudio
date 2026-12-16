using System.Text.Json.Nodes;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private List<TabItem> TabsList(JsonObject p) => new()
    {
        Tab("内容",
            Ui.Field("列表内容（每行一项）", TxtField(J.S(p, "items"), t => PatchProp("items", t), true, 120)),
            CheckField("使用数字编号（有序列表）", J.B(p, "ordered", false), b => PatchProp("ordered", b))),
        Tab("样式",
            Ui.Field("对齐方式", SegField(J.S(p, "align", "left"), AlignOptions(), v => PatchProp("align", v))),
            Ui.Field("文字颜色", ColorField(J.S(p, "color"), true, ThemePrimary(), hex => PatchProp("color", hex)))),
    };

    private List<TabItem> TabsQuote(JsonObject p) => new()
    {
        Tab("内容",
            Ui.Field("引用文字", TxtField(J.S(p, "text"), t => PatchProp("text", t), true, 110)),
            Ui.Field("出处 / 作者（可选，显示为「— 出处」）", TxtField(J.S(p, "cite"), t => PatchProp("cite", t)))),
        Tab("样式", Ui.Field("文字颜色", ColorField(J.S(p, "color"), true, ThemePrimary(), hex => PatchProp("color", hex)))),
    };

    private List<TabItem> TabsCode(JsonObject p) => new()
    {
        Tab("代码",
            Ui.Field("语言（仅用于标注，不执行）", Ui.Combo(J.S(p, "language", "html"),
                new[] { ("html", "HTML"), ("css", "CSS"), ("js", "JavaScript"), ("text", "纯文本"), ("", "不标注") }, v => PatchProp("language", v))),
            Ui.Field("代码内容（自动转义，以纯代码形式显示）", CodeField(J.S(p, "code"), CodeLangOf(J.S(p, "language", "html")), t => PatchProp("code", t), 300),
                "支持语法高亮、行号、自动缩进、括号配对与代码补全（Ctrl+空格）；Ctrl+F 查找")),
    };

    private List<TabItem> TabsVideo(JsonObject p) => new()
    {
        Tab("视频",
            Ui.Field("视频地址（assets/xxx.mp4 或 https://…mp4）", TxtField(J.S(p, "src"), t => PatchProp("src", t)), "支持浏览器原生播放的 mp4 / webm / ogg 视频"),
            Ui.Field("封面图地址（可选）", TxtField(J.S(p, "poster"), t => PatchProp("poster", t))),
            Ui.Field("视频说明（可选）", TxtField(J.S(p, "caption"), t => PatchProp("caption", t))),
            CheckField("自动播放（静音）", J.B(p, "autoplay", false), b => PatchProp("autoplay", b)),
            CheckField("循环播放", J.B(p, "loop", false), b => PatchProp("loop", b))),
    };

    private List<TabItem> TabsLinks(JsonObject p) => new()
    {
        Tab("链接组",
            Ui.Field("每行一条：显示文字 | 链接地址", TxtField(J.S(p, "items"), t => PatchProp("items", t), true, 120),
                "例如：关于我 | page:about；也可以写外部网址 https://example.com；只写一行地址时会直接用地址作为文字")),
    };

    private List<TabItem> TabsGallery(JsonObject p) => new()
    {
        Tab("相册",
            Ui.Field("每行一张：图片地址 | 说明（说明可省略）", TxtField(J.S(p, "items"), t => PatchProp("items", t), true, 140),
                "例如：assets/sakura-painting.svg | 我的画；图片地址可以是 assets/ 下的图片或 https:// 图片地址")),
    };

    private List<TabItem> TabsSpacer(JsonObject p) => new()
    {
        Tab("间距", Ui.Field("空白高度", Ui.SliderRow(0, 400, J.I(p, "height", 48), "px", v => PatchProp("height", v)), "在相邻组件之间插入一段竖直留白")),
    };

    private List<TabItem> TabsColorblock(JsonObject p) => new()
    {
        Tab("背景",
            Ui.Field("背景颜色", ColorField(J.S(p, "color"), true, "#a8e4f6", hex => PatchProp("color", hex)), "留空 = 默认浅水色 #a8e4f6"),
            Ui.Field("背景高度", Ui.SliderRow(20, 800, J.I(p, "height", 140), "px", v => PatchProp("height", v))),
            Ui.Field("背景圆角", Ui.SliderRow(0, 64, J.I(p, "radius", 18), "px", v => PatchProp("radius", v)))),
    };

    private List<TabItem> TabsEffect(JsonObject p)
    {
        var opts = new List<(string, string)>();
        foreach (var eff in Effects) opts.Add((eff.Id, eff.Label));
        return new()
        {
            Tab("效果",
                Ui.Field("特效类型", Ui.Combo(J.S(p, "effect", "typewriter"), opts.ToArray(), v => PatchProp("effect", v))),
                Ui.Field("文字内容（文字类特效使用）", TxtField(J.S(p, "text"), t => PatchProp("text", t), true, 64),
                    "打字机文字 / 流光渐变文字 / 漂浮卡片会显示这里的文字；飘落花瓣 / 闪烁星光 / 鼠标光晕会忽略此项")),
        };
    }

    private static CodeEditor.CodeLang CodeLangOf(string language)
    {
        var l = (language ?? "").Trim().ToLowerInvariant();
        if (l == "css") return CodeEditor.CodeLang.Css;
        if (l == "js" || l == "javascript") return CodeEditor.CodeLang.Js;
        if (l == "text" || l == "") return CodeEditor.CodeLang.Plain;
        return CodeEditor.CodeLang.Html;
    }
}
