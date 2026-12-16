using System.Text.Json.Nodes;

namespace MoeSiteStudio;

public partial class EditorView
{
    private record BlockMeta(string Type, string Label, string Hint, string Glyph, string Tone, string ToneBg);

    private static readonly BlockMeta[] Metas =
    {
        new("heading", "标题", "大标题 / 小标题", "T", "#1c98b8", "#d8f3fa"),
        new("paragraph", "段落", "一段文字", "¶", "#5b7cf0", "#e6ebff"),
        new("image", "图片", "展示一张图片", "◨", "#17a48c", "#dcf7f0"),
        new("button", "按钮", "带链接的按钮", "⬭", "#7a5af5", "#ece6ff"),
        new("card", "卡片", "图文卡片", "▤", "#e0568c", "#ffe4ef"),
        new("divider", "分隔线", "让内容分分区", "―", "#3b82c4", "#e0f2fe"),
        new("list", "列表", "无序 / 有序列表", "≡", "#0e8f8b", "#d9f5f2"),
        new("quote", "引用", "引用一段话", "❝", "#b06a1f", "#fdf0dd"),
        new("code", "代码块", "展示代码片段", "{ }", "#475569", "#e2e8f0"),
        new("video", "视频", "嵌入本地 / 网络视频", "▶", "#c2410c", "#ffe8d9"),
        new("links", "链接组", "一排链接按钮", "↗", "#4f46e5", "#e6e6ff"),
        new("gallery", "相册", "图片网格", "▦", "#0f766e", "#d7f4ee"),
        new("spacer", "间距", "竖直留白", "↕", "#64748b", "#e8eef4"),
        new("colorblock", "纯色背景", "一整块纯色背景", "▇", "#0e8f8b", "#d9f5f2"),
        new("html", "自定义HTML", "任意 HTML / CSS / JS 片段", "</>", "#475569", "#e2e8f0"),
    };

    private record EffectMeta(string Id, string Label, string Hint, string Glyph, string Tone, string ToneBg);

    /// <summary>效果库内置特效（点击 / 拖拽添加到页面，内部以 type=effect 的区块保存）。</summary>
    private static readonly EffectMeta[] Effects =
    {
        new("typewriter", "打字机文字", "逐字打出的标题文字", "⌨", "#1c98b8", "#d8f3fa"),
        new("gradienttext", "流光渐变文字", "彩色流动的渐变文字", "A", "#e0568c", "#ffe4ef"),
        new("floatcard", "漂浮卡片", "上下漂浮的小卡片", "▢", "#7a5af5", "#ece6ff"),
        new("petals", "飘落花瓣", "全屏飘落的花瓣雨", "❀", "#e0568c", "#ffe4ef"),
        new("stars", "闪烁星光", "全屏闪烁的小星星", "✦", "#b06a1f", "#fdf0dd"),
        new("cursor-glow", "鼠标光晕", "跟随鼠标的柔和光晕", "◉", "#0e8f8b", "#d9f5f2"),
    };

    private static EffectMeta EffectOf(string id)
    {
        foreach (var e in Effects) if (e.Id == id) return e;
        return null;
    }

    private static string EffectLabelOf(string id) => EffectOf(id)?.Label ?? "打字机文字";

    private static string DefaultEffectText(string id) => id switch
    {
        "gradienttext" => "✨ 闪闪发光的文字 ✨",
        "floatcard" => "漂浮的小卡片",
        "typewriter" => "欢迎来到我的小站 ✦",
        _ => "",
    };

    /// <summary>按钮可视化「点击逻辑」选项（无需写代码）。</summary>
    private static (string, string)[] ButtonActionOptions() => new[]
    {
        ("none", "仅跳转 / 无动作"),
        ("alert", "弹出提示"),
        ("copy", "复制文字"),
        ("toggleTheme", "切换深浅色 / 夜间模式"),
        ("scrollTop", "回到页面顶部"),
        ("scrollTo", "滚动到指定元素"),
        ("toggleVisible", "显示 / 隐藏元素"),
        ("back", "返回上一页"),
        ("fullscreen", "切换全屏"),
    };

    private static string ButtonActionLabel(string action)
    {
        foreach (var (v, label) in ButtonActionOptions()) if (v == action) return label;
        return "无动作";
    }

    private static BlockMeta MetaOf(string type)
    {
        if (type == "effect") return new BlockMeta("effect", "特效", "页面动效", "✨", "#7a5af5", "#ece6ff");
        foreach (var m in Metas) if (m.Type == type) return m;
        return new BlockMeta(type ?? "?", type ?? "未知", "", "?", "#697386", "#eef2f6");
    }

    private static bool IsKnownBlockType(string type)
    {
        if (string.IsNullOrEmpty(type)) return false;
        if (type == "effect") return true;
        if (type.StartsWith("effectcustom:", StringComparison.Ordinal)) return FxPresetStore.Find(type.Substring(13)) != null;
        if (type.StartsWith("effect:", StringComparison.Ordinal)) return EffectOf(type.Substring(7)) != null;
        foreach (var m in Metas) if (m.Type == type) return true;
        return false;
    }

    private JsonArray Pages => _project["pages"] as JsonArray;

    private JsonObject FindPage(string id)
    {
        var pages = Pages;
        if (pages == null) return null;
        foreach (var p in pages)
            if (p is JsonObject po && J.S(po, "id") == id) return po;
        return null;
    }

    private JsonObject Page()
    {
        var p = FindPage(_pageId);
        if (p != null) return p;
        var pages = Pages;
        if (pages != null && pages.Count > 0 && pages[0] is JsonObject first)
        {
            _pageId = J.S(first, "id");
            return first;
        }
        return null;
    }

    private JsonArray Blocks()
    {
        var p = Page();
        if (p == null) return null;
        if (p["blocks"] is JsonArray arr) return arr;
        arr = new JsonArray();
        p["blocks"] = arr;
        return arr;
    }

    private JsonObject BlockById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var arr = Blocks();
        if (arr == null) return null;
        foreach (var b in arr)
            if (b is JsonObject bo && J.S(bo, "id") == id) return bo;
        return null;
    }

    private int BlockIndex(string id)
    {
        var arr = Blocks();
        if (arr == null) return -1;
        for (int i = 0; i < arr.Count; i++)
            if (arr[i] is JsonObject bo && J.S(bo, "id") == id) return i;
        return -1;
    }

    private JsonObject PropsOf(JsonNode block)
    {
        if (block is not JsonObject bo) return new JsonObject();
        if (bo["props"] is JsonObject p) return p;
        var np = new JsonObject();
        bo["props"] = np;
        return np;
    }

    private static string NewBlockId() => "blk_" + Guid.NewGuid().ToString("N").Substring(0, 8);

    private static JsonObject NewBlock(string type)
    {
        JsonObject props;
        if (type != null && type.StartsWith("effectcustom:", StringComparison.Ordinal))
        {
            var preset = FxPresetStore.Find(type.Substring(13));
            if (preset != null)
            {
                props = new JsonObject
                {
                    ["effect"] = "custom",
                    ["fxPresetId"] = preset.Id,
                    ["fxName"] = preset.Name,
                    ["fxConfig"] = FxPresetStore.CompactConfig(preset.Config),
                    ["text"] = "",
                };
                return new JsonObject { ["id"] = NewBlockId(), ["type"] = "effect", ["props"] = props };
            }
        }
        if (type != null && type.StartsWith("effect:", StringComparison.Ordinal))
        {
            var eff = EffectOf(type.Substring(7));
            var eid = eff?.Id ?? "typewriter";
            props = new JsonObject { ["effect"] = eid, ["text"] = DefaultEffectText(eid) };
            return new JsonObject { ["id"] = NewBlockId(), ["type"] = "effect", ["props"] = props };
        }
        switch (type)
        {
            case "heading":
                props = new JsonObject { ["text"] = "新的标题", ["level"] = 2, ["align"] = "left", ["color"] = "", ["anchor"] = "" };
                break;
            case "paragraph":
                props = new JsonObject { ["text"] = "在这里写一段介绍文字吧～", ["size"] = "md", ["align"] = "left", ["color"] = "" };
                break;
            case "image":
                props = new JsonObject { ["src"] = "", ["alt"] = "", ["caption"] = "", ["width"] = "wide", ["radius"] = 18, ["align"] = "center" };
                break;
            case "button":
                props = new JsonObject
                {
                    ["label"] = "点我一下", ["href"] = "#", ["style"] = "primary", ["align"] = "left", ["newTab"] = false, ["boxRadius"] = 24,
                    ["action"] = "none", ["actionText"] = "你好呀 ✨", ["actionTarget"] = "", ["anim"] = "none", ["animColor"] = "",
                    ["motionColor"] = false, ["motionColorValue"] = "#ffb703", ["motionColorMs"] = 650,
                    ["motionSize"] = false, ["motionScale"] = 118, ["motionSizeMs"] = 500,
                    ["motionPos"] = false, ["motionMove"] = "bounce", ["motionDistance"] = 12, ["motionPosMs"] = 500,
                };
                break;
            case "card":
                props = new JsonObject { ["title"] = "卡片标题", ["text"] = "这里是卡片的介绍文字。", ["image"] = "", ["linkLabel"] = "", ["href"] = "", ["layout"] = "vertical", ["accent"] = true, ["cardRadius"] = 24 };
                break;
            case "divider":
                props = new JsonObject { ["style"] = "gradient", ["color"] = "", ["width"] = "full" };
                break;
            case "list":
                props = new JsonObject { ["items"] = "第一项\n第二项\n第三项", ["ordered"] = false, ["align"] = "left", ["color"] = "" };
                break;
            case "quote":
                props = new JsonObject { ["text"] = "在这里写一句想引用的话。", ["cite"] = "", ["color"] = "" };
                break;
            case "code":
                props = new JsonObject { ["code"] = "<h1>Hello, MoeSite!</h1>\n<p>这是一个代码展示区块。</p>", ["language"] = "html" };
                break;
            case "video":
                props = new JsonObject { ["src"] = "", ["poster"] = "", ["caption"] = "", ["autoplay"] = false, ["loop"] = false };
                break;
            case "links":
                props = new JsonObject { ["items"] = "关于我 | page:about\n外部链接 | https://example.com" };
                break;
            case "gallery":
                props = new JsonObject { ["items"] = "assets/sakura-painting.svg | 我的画" };
                break;
            case "spacer":
                props = new JsonObject { ["height"] = 48 };
                break;
            case "colorblock":
                props = new JsonObject { ["color"] = "#a8e4f6", ["height"] = 140, ["radius"] = 18 };
                break;
            case "effect":
                props = new JsonObject { ["effect"] = "typewriter", ["text"] = DefaultEffectText("typewriter") };
                break;
            case "html":
                props = new JsonObject { ["html"] = "<marquee>在这里写任意 HTML（双击组件，在顶部标签页里编辑）</marquee>" };
                break;
            default:
                props = new JsonObject();
                break;
        }
        return new JsonObject { ["id"] = NewBlockId(), ["type"] = type, ["props"] = props };
    }

    private static string OneLine(string s, int max = 64)
    {
        var t = (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        return t.Length > max ? t.Substring(0, max) + "…" : t;
    }

    private static int CountLines(string s)
        => (s ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Count(x => !string.IsNullOrWhiteSpace(x));

    /// <summary>区块在结构列表里显示的一行摘要。</summary>
    private static string Summarize(JsonObject block)
    {
        var p = block["props"] as JsonObject ?? new JsonObject();
        string Pick(params string[] keys)
        {
            foreach (var k in keys)
            {
                var v = J.S(p, k).Trim();
                if (v.Length > 0) return v;
            }
            return "";
        }
        switch (J.S(block, "type"))
        {
            case "heading":
            {
                var h = Pick("text");
                return $"H{J.I(p, "level", 2)} · " + (h.Length > 0 ? OneLine(h) : "（空标题）");
            }
            case "paragraph":
            {
                var t = Pick("text");
                return t.Length > 0 ? OneLine(t) : "（空段落）";
            }
            case "image":
            {
                var s = Pick("src", "caption");
                return s.Length > 0 ? OneLine(s) : "图片待添加";
            }
            case "button":
            {
                var href = Pick("href");
                var extra = "";
                var act = J.S(p, "action", "none");
                if (act.Length > 0 && act != "none") extra += " · 逻辑：" + ButtonActionLabel(act);
                var motion = new List<string>();
                if (J.B(p, "motionColor", false)) motion.Add("颜色");
                if (J.B(p, "motionSize", false)) motion.Add("大小");
                if (J.B(p, "motionPos", false)) motion.Add("位置");
                if (motion.Count > 0) extra += " · 运动：" + string.Join("/", motion);
                return "按钮：" + Pick("label") + (href.Length > 0 ? " → " + OneLine(href, 30) : "") + extra;
            }
            case "card":
            {
                var t = Pick("title");
                return t.Length > 0 ? "卡片：" + OneLine(t) : "（空卡片）";
            }
            case "divider":
                return $"分隔线 · {J.S(p, "style", "solid")}";
            case "list":
            {
                var t = Pick("items");
                return "列表：" + (t.Length > 0 ? OneLine(t) : "（空列表）");
            }
            case "quote":
            {
                var t = Pick("text");
                return "引用：" + (t.Length > 0 ? OneLine(t) : "（空引用）");
            }
            case "code":
                return "代码 · " + J.S(p, "language", "text");
            case "video":
            {
                var s = Pick("src", "caption");
                return "视频：" + (s.Length > 0 ? OneLine(s) : "视频待添加");
            }
            case "links":
                return $"链接组 · {CountLines(J.S(p, "items"))} 个链接";
            case "gallery":
                return $"相册 · {CountLines(J.S(p, "items"))} 张图片";
            case "spacer":
                return $"间距 · {J.I(p, "height", 48)}px";
            case "colorblock":
            {
                var c = Pick("color");
                return "纯色背景" + (c.Length > 0 ? " · " + OneLine(c, 20) : "");
            }
            case "effect":
                if (J.S(p, "effect") == "custom") return "特效：自定义 · " + J.S(p, "fxName", "未命名预设");
                return "特效：" + EffectLabelOf(J.S(p, "effect", "typewriter"));
            case "html":
            {
                var ht = Pick("html");
                return ht.Length > 0 ? "HTML：" + OneLine(ht) : "（空 HTML）";
            }
            default:
                return "";
        }
    }
}
