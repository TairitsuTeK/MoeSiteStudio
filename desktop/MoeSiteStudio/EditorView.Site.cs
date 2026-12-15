using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    private static List<(string id, string label, JsonObject theme, string decorations)> _presetCache;

    private static List<(string id, string label, JsonObject theme, string decorations)> Presets()
    {
        if (_presetCache != null) return _presetCache;
        var list = new List<(string, string, JsonObject, string)>();
        try
        {
            if (Core.Call("templates.list", null) is JsonArray arr)
            {
                foreach (var tn in arr)
                {
                    if (tn is not JsonObject t) continue;
                    var id = J.S(t, "id");
                    if (id == "blank") continue;
                    var theme = (J.Obj(t, "theme") ?? new JsonObject()).DeepClone() as JsonObject ?? new JsonObject();
                    list.Add((id, J.S(t, "emoji") + " " + J.S(t, "name"), theme, J.S(t, "decorations", "petals")));
                }
            }
        }
        catch { }
        _presetCache = list;
        return list;
    }

    private static StackPanel SectionHead(string text)
    {
        var tb = Ui.Text(text, 12.5, Ui.BrPrimaryStrong, bold: true);
        tb.Margin = new Thickness(0, 4, 0, 8);
        var sp = new StackPanel();
        sp.Children.Add(tb);
        return sp;
    }

    private static Border Divider() => new Border { Height = 1, Background = Ui.BrBorder, Margin = new Thickness(0, 6, 0, 10) };

    private void RefreshSitePanel()
    {
        if (_siteHost == null) return;
        _siteHost.Children.Clear();
        var settings = _settings;
        var theme = ThemeObj();

        _siteHost.Children.Add(Ui.Field("站点标题", Ui.Input(J.S(settings, "siteTitle"), t => PatchSetting("siteTitle", t)), "显示在浏览器标签页和顶部导航"));
        _siteHost.Children.Add(Ui.Field("站点描述（可选）", Ui.Input(J.S(settings, "siteDescription"), t => PatchSetting("siteDescription", t))));
        _siteHost.Children.Add(Ui.Field("页脚文字", Ui.Input(J.S(settings, "footerText"), t => PatchSetting("footerText", t)), "支持 {year} 和 {siteTitle} 占位符"));

        _siteHost.Children.Add(Divider());
        _siteHost.Children.Add(SectionHead("页头页脚"));
        var showHeader = Ui.Check("显示顶部导航（站点栏）", J.B(settings, "showHeader", true), b => PatchSetting("showHeader", b));
        showHeader.Margin = new Thickness(0, 0, 0, 6);
        _siteHost.Children.Add(showHeader);
        var showFooter = Ui.Check("显示页脚", J.B(settings, "showFooter", true), b => PatchSetting("showFooter", b));
        showFooter.Margin = new Thickness(0, 0, 0, 4);
        _siteHost.Children.Add(showFooter);
        var hfHint = Ui.Text("空白模板默认关闭这两项：之后添加组件也不会突然冒出导航和页脚；想要的话在这里打开即可。", 10.5, Ui.BrFaint, wrap: true);
        hfHint.Margin = new Thickness(0, 0, 0, 8);
        _siteHost.Children.Add(hfHint);

        _siteHost.Children.Add(Divider());
        _siteHost.Children.Add(SectionHead("主题预设"));
        var presetWrap = new WrapPanel();
        foreach (var (id, label, _, _) in Presets())
        {
            var presetId = id;
            var selected = J.S(theme, "preset") == presetId;
            var btn = Ui.Btn(label, false, () => ApplyPreset(presetId), small: true);
            btn.Margin = new Thickness(0, 0, 6, 6);
            if (selected)
            {
                btn.Background = Ui.BrPrimarySoft;
                btn.BorderBrush = Ui.BrPrimary;
                btn.Foreground = Ui.BrPrimaryStrong;
            }
            presetWrap.Children.Add(btn);
        }
        _siteHost.Children.Add(presetWrap);

        _siteHost.Children.Add(Divider());
        _siteHost.Children.Add(SectionHead("自定义配色"));
        _siteHost.Children.Add(Ui.Field("主色", ColorField(J.S(theme, "primary"), false, "#4fb8dc", hex => PatchTheme("primary", hex))));
        _siteHost.Children.Add(Ui.Field("强调色", ColorField(J.S(theme, "accent"), false, "#6f8cff", hex => PatchTheme("accent", hex))));
        _siteHost.Children.Add(Ui.Field("页面背景", ColorField(J.S(theme, "background"), false, "#f2fbfe", hex => PatchTheme("background", hex))));
        _siteHost.Children.Add(Ui.Field("卡片表面", ColorField(J.S(theme, "surface"), false, "#ffffff", hex => PatchTheme("surface", hex))));
        _siteHost.Children.Add(Ui.Field("正文文字", ColorField(J.S(theme, "text"), false, "#1f4252", hex => PatchTheme("text", hex))));
        _siteHost.Children.Add(Ui.Field("次要文字", ColorField(J.S(theme, "muted"), false, "#6c93a4", hex => PatchTheme("muted", hex))));

        _siteHost.Children.Add(Divider());
        _siteHost.Children.Add(SectionHead("字体与动效"));
        _siteHost.Children.Add(Ui.Field("字体风格", Ui.Combo(J.S(theme, "font", "rounded"),
            new[] { ("rounded", "圆润可爱（默认）"), ("modern", "现代简洁"), ("serif", "优雅衬线"), ("hand", "手写风格") },
            v => PatchTheme("font", v, false))));
        _siteHost.Children.Add(Ui.Field("装饰动效", Ui.Combo(J.S(settings, "decorations", "petals"),
            new[] { ("petals", "🌸 花瓣飘落"), ("stars", "✨ 星光闪烁"), ("none", "⬜ 无动效（纯静态，最干净）") },
            v => PatchSetting("decorations", v)), "选「无动效」时不渲染光斑、花瓣与入场动画，背景保持纯色"));

        _siteHost.Children.Add(Divider());
        _siteHost.Children.Add(SectionHead("高级 · 极致自由度"));
        _siteHost.Children.Add(Ui.Field("自定义 CSS（追加到每个页面）", CodeField(J.S(settings, "customCss"), CodeEditor.CodeLang.Css, t => PatchSetting("customCss", t), 150),
            "直接写 CSS：可以覆盖任何样式，做老式 / 像素风 / 现代玻璃拟态 / 动画等。支持语法高亮与补全（Ctrl+空格）、Ctrl+F 查找。"));
        _siteHost.Children.Add(Ui.Field("自定义 JS（追加到每个页面末尾）", CodeField(J.S(settings, "customJs"), CodeEditor.CodeLang.Js, t => PatchSetting("customJs", t), 150),
            "直接写 JavaScript：点击特效、打字机、时钟、雪花、彩蛋都可以。留空则不输出。支持代码补全。"));
        var freeHint = Ui.Text("🧪 每个区块还可以设置自定义 class / 内联 style（双击组件 → 中间标签页「高级 · 自定义代码」），以及背景 / 圆角 / 内边距 / 边框 / 阴影等「外观 · 自由度」设置；配合这里的 CSS / JS 与「自定义 HTML」区块，几乎任何效果都能实现。", 10.5, Ui.BrFaint, wrap: true);
        freeHint.Margin = new Thickness(0, 2, 0, 6);
        _siteHost.Children.Add(freeHint);
    }

    private void PatchTheme(string key, string value, bool markCustom = true)
    {
        var theme = ThemeObj();
        theme[key] = value;
        if (markCustom) theme["preset"] = "custom";
        MarkDirty();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void ApplyPreset(string id)
    {
        foreach (var (pid, _, theme, deco) in Presets())
        {
            if (pid != id) continue;
            var target = ThemeObj();
            foreach (var kv in theme.ToList())
            {
                if (kv.Key == "preset" || kv.Key == "mode" || kv.Key == "primary" || kv.Key == "accent" || kv.Key == "background" || kv.Key == "surface" || kv.Key == "text" || kv.Key == "muted" || kv.Key == "font")
                    target[kv.Key] = kv.Value?.DeepClone();
            }
            target["preset"] = id;
            _settings["decorations"] = deco;
            MarkDirty();
            RefreshSitePanel();
            _previewTimer.Stop();
            _previewTimer.Start();
            _win.Toast($"已应用主题「{id}」的配色与动效");
            return;
        }
    }
}
