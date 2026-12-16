using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace MoeSiteStudio;

/// <summary>
/// 萌站工坊自有品牌的「积木逻辑」编辑器（纯原生 WPF，无网页 / 无第三方积木库）：
/// 事件帽 + 分类积木调色板 + 拖拽/点选工作区 + 嵌套「重复」块 + 编译为 MoeSite.* 运行时 JS。
/// 积木 JSON 保存在组件 interactionBlocks，生成 JS 保存在 interactionJs，随组件一起渲染 / 导出。
/// </summary>
public sealed class BlockEditor : Grid
{
    public sealed class BlockNode
    {
        public string Id = "";
        public string Type = "";
        public Dictionary<string, string> Fields = new();
        public List<BlockNode> Children = new();
    }

    private sealed class DropInfo
    {
        public List<BlockNode> Parent;
        public BlockNode Node;
        public DropInfo(List<BlockNode> parent, BlockNode node) { Parent = parent; Node = node; }
    }

    private sealed class BlockDef
    {
        public string Type;
        public string Label;
        public string Preset;
        public BlockDef(string type, string label, string preset = null) { Type = type; Label = label; Preset = preset; }
    }

    private sealed class CategoryDef
    {
        public string Key, Label, Glyph, Color;
        public List<BlockDef> Blocks;
        public CategoryDef(string key, string label, string glyph, string color, List<BlockDef> blocks)
        {
            Key = key; Label = label; Glyph = glyph; Color = color; Blocks = blocks;
        }
    }

    /// <summary>积木或触发方式变化时触发：trigger、积木 JSON、编译出的 JS。</summary>
    public event Action<string, JsonArray, string> Changed;

    private readonly List<BlockNode> _top = new();
    private readonly Dictionary<FrameworkElement, DropInfo> _hitMap = new();
    private readonly Dictionary<BlockNode, Border> _cards = new();
    private readonly StackPanel _categoryHost = new();
    private readonly StackPanel _paletteHost = new();
    private readonly StackPanel _blocksHost = new();
    private readonly Canvas _overlay = new();
    private readonly CategoryDef[] _categories;
    private readonly Border _blocksArea;
    private readonly Border _workspaceDrop;
    private readonly TextBox _jsBox;
    private readonly CheckBox _jsToggle;
    private readonly string _componentType;
    private readonly bool _effectStudio;
    private readonly string _hatPrefix;
    private string _trigger = "click";
    private string _selectedCategory = "";
    private BlockNode _selectedNode;
    private BlockDef _pressedDef;
    private BlockNode _pressedNode;
    private Point _pressPoint;
    private bool _dragActive;
    private BlockDef _dragNewDef;
    private BlockNode _dragExisting;
    private FrameworkElement _dragGhost;
    private bool _suppressPaletteClick;
    private bool _ghostBuilding;
    private readonly ScaleTransform _workspaceScale = new(1, 1);
    private TextBlock _zoomLabel;
    private double _zoom = 1.0;
    public BlockEditor(string trigger, JsonArray blocks, string componentType = "generic", bool effectStudio = false)
    {
        _trigger = trigger == "load" || trigger == "visible" ? trigger : "click";
        _componentType = componentType ?? "generic";
        _effectStudio = effectStudio;
        _hatPrefix = ComponentHatPrefix(_componentType);
        _categories = BuildCategories();
        _selectedCategory = _categories.Length > 0 ? _categories[0].Key : "own";

        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 顶部标题栏（自有品牌「萌站积木」）
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
        var hintText = _effectStudio
            ? "点选或拖动左侧积木到右侧 · 拖 ⠿ 排序 · 位置 / 运动 / 强度 / 速度各保留一块，粒子可叠加多层"
            : "点选或拖动左侧积木到右侧 · 拖 ⠿ 排序 · 选中「重复」后再点左侧积木可嵌套 · 无需写代码";
        var hint = Ui.Text(hintText, 10.5, Ui.BrMuted);
        DockPanel.SetDock(hint, Dock.Right);
        head.Children.Add(hint);
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(8), Background = Ui.BrGrad,
            Child = new TextBlock { Text = "✦", Foreground = Brushes.White, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var title = Ui.Text(_effectStudio ? "萌站积木 · 自定义特效工作台" : "萌站积木 · 拖拽式可视化交互", 13, Ui.BrText, bold: true);
        title.Margin = new Thickness(7, 0, 0, 0);
        titleRow.Children.Add(title);
        var badge = new Border
        {
            Background = Ui.HexBrush(_effectStudio ? "#ede7ff" : ComponentToneBg(_componentType), Ui.BrPrimarySoft),
            CornerRadius = new CornerRadius(7), Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = Ui.Text(_effectStudio ? "特效参数" : ComponentLabel(_componentType) + "专属", 10, Ui.BrText, bold: true),
        };
        titleRow.Children.Add(badge);
        head.Children.Add(titleRow);
        SetRow(head, 0);
        Children.Add(head);

        // 主工作区：分类 | 调色板 | 积木工作区
        var main = new Grid { Height = 392 };
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(158) });
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var catBorder = new Border
        {
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(4),
        };
        catBorder.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _categoryHost };
        main.Children.Add(catBorder);

        var palBorder = new Border
        {
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
            Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(6),
        };
        palBorder.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _paletteHost };
        Grid.SetColumn(palBorder, 1);
        main.Children.Add(palBorder);
        var wsBorder = new Border
        {
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
            Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(9),
        };
        var wsStack = new StackPanel { LayoutTransform = _workspaceScale };
        wsStack.Children.Add(_effectStudio ? BuildEffectHat() : BuildEventHat());
        _blocksArea = new Border { Background = Brushes.Transparent, MinHeight = 220, Margin = new Thickness(0, 10, 0, 0), Child = _blocksHost };
        _blocksArea.MouseLeftButtonDown += (s, e) =>
        {
            var info = HitInfo(e.OriginalSource as DependencyObject);
            if (info == null || info.Node == null) ClearSelection();
        };
        wsStack.Children.Add(_blocksArea);
        var wsGrid = new Grid();
        wsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        wsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var zbar = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var zbtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var zOut = Ui.Btn("−", false, () => SetZoom(_zoom - 0.1), small: true);
        zOut.Padding = new Thickness(7, 2, 7, 2);
        zOut.MinWidth = 26;
        zbtns.Children.Add(zOut);
        _zoomLabel = Ui.Text("100%", 11, Ui.BrMuted, bold: true);
        _zoomLabel.Margin = new Thickness(5, 0, 5, 0);
        _zoomLabel.VerticalAlignment = VerticalAlignment.Center;
        zbtns.Children.Add(_zoomLabel);
        var zIn = Ui.Btn("＋", false, () => SetZoom(_zoom + 0.1), small: true);
        zIn.Padding = new Thickness(7, 2, 7, 2);
        zIn.MinWidth = 26;
        zbtns.Children.Add(zIn);
        var zReset = Ui.Btn("重置", false, () => SetZoom(1.0), small: true);
        zReset.Margin = new Thickness(5, 0, 0, 0);
        zbtns.Children.Add(zReset);
        DockPanel.SetDock(zbtns, Dock.Right);
        zbar.Children.Add(zbtns);
        zbar.Children.Add(new TextBlock { Text = L.T("画布（Ctrl+滚轮缩放）"), FontSize = 10.5 * Ui.FontScale, Foreground = Ui.BrMuted, VerticalAlignment = VerticalAlignment.Center });
        wsGrid.Children.Add(zbar);
        var wsScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Content = wsStack };
        SetRow(wsScroll, 1);
        wsGrid.Children.Add(wsScroll);
        wsBorder.Child = wsGrid;
        _workspaceDrop = wsBorder;
        Grid.SetColumn(wsBorder, 2);
        main.Children.Add(wsBorder);
        SetRow(main, 1);
        Children.Add(main);

        _jsToggle = Ui.Check(_effectStudio ? "查看生成的配置（随预设一起保存）" : "查看生成的 JS（随组件一起导出）", false, b =>
        {
            _jsBox.Visibility = b ? Visibility.Visible : Visibility.Collapsed;
        });
        _jsToggle.Margin = new Thickness(2, 8, 0, 4);
        SetRow(_jsToggle, 2);
        Children.Add(_jsToggle);
        _jsBox = Ui.Input("", null, true, 104);
        _jsBox.IsReadOnly = true;
        _jsBox.FontFamily = new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");
        _jsBox.FontSize = 11.5 * Ui.FontScale;
        _jsBox.Background = Ui.BrPanelSoft;
        _jsBox.Visibility = Visibility.Collapsed;
        _jsBox.Margin = new Thickness(0, 0, 0, 4);
        SetRow(_jsBox, 3);
        Children.Add(_jsBox);

        _overlay.IsHitTestVisible = false;
        _overlay.HorizontalAlignment = HorizontalAlignment.Stretch;
        _overlay.VerticalAlignment = VerticalAlignment.Stretch;
        SetRowSpan(_overlay, 4);
        Panel.SetZIndex(_overlay, 100);
        Children.Add(_overlay);

        LoadBlocks(blocks);
        RenderCategories();
        RenderPalette();
        RenderWorkspace();
        _jsBox.Text = CompileJs();
    }

    private Border BuildEventHat()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
            GradientStops =
            {
                new GradientStop(Color.FromRgb(0xF0, 0x9A, 0x2E), 0),
                new GradientStop(Color.FromRgb(0xD9, 0x6A, 0x2E), 1),
            },
        };
        var wrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        wrap.Children.Add(new TextBlock { Text = "✦", Foreground = Brushes.White, FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
        wrap.Children.Add(HatText(_hatPrefix));
        var cb = Ui.Combo(_trigger, new[] { ("click", "被点击"), ("load", "页面加载完成"), ("visible", "滚动到可见") }, v =>
        {
            _trigger = v;
            NotifyChanged();
        });
        cb.Width = 132;
        cb.Height = 28;
        cb.FontSize = 11.5 * Ui.FontScale;
        cb.Margin = new Thickness(5, 0, 5, 0);
        wrap.Children.Add(cb);
        wrap.Children.Add(HatText("时执行："));
        wrap.Children.Add(new TextBlock { Text = "萌站积木 · " + ComponentLabel(_componentType) + "专属", Foreground = Brushes.White, Opacity = 0.78, FontSize = 10.5 * Ui.FontScale, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
        return new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 8, 10, 8), Background = brush, Child = wrap, HorizontalAlignment = HorizontalAlignment.Left };
    }

    private Border BuildEffectHat()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
            GradientStops =
            {
                new GradientStop(Color.FromRgb(0x7A, 0x5A, 0xF5), 0),
                new GradientStop(Color.FromRgb(0xD9, 0x4C, 0x82), 1),
            },
        };
        var wrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        wrap.Children.Add(new TextBlock { Text = "✨", Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
        wrap.Children.Add(new TextBlock { Text = L.T("自定义特效 · 用积木搭出你的专属效果"), Foreground = Brushes.White, FontSize = 12 * Ui.FontScale, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        wrap.Children.Add(new TextBlock { Text = L.T("位置 · 运动 · 强度 · 速度 · 粒子"), Foreground = Brushes.White, Opacity = 0.8, FontSize = 10.5 * Ui.FontScale, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 0, 0) });
        return new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 8, 10, 8), Background = brush, Child = wrap, HorizontalAlignment = HorizontalAlignment.Left };
    }

    private static TextBlock HatText(string s) => new()
    {
        Text = L.T(s), Foreground = Brushes.White, FontSize = 12 * Ui.FontScale, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center,
    };
    // ---------- 每个组件专属的积木配置 ----------

    private static string ComponentLabel(string type) => type switch
    {
        "heading" => "标题", "paragraph" => "段落", "image" => "图片", "button" => "按钮", "card" => "卡片",
        "divider" => "分隔线", "list" => "列表", "quote" => "引用", "code" => "代码", "video" => "视频",
        "links" => "链接", "gallery" => "相册", "spacer" => "间距", "colorblock" => "背景", "effect" => "特效",
        "html" => "HTML", _ => "组件",
    };

    private static string ComponentGlyph(string type) => type switch
    {
        "heading" => "T", "paragraph" => "¶", "image" => "◨", "button" => "⬭", "card" => "▤",
        "divider" => "―", "list" => "≡", "quote" => "❝", "code" => "{ }", "video" => "▶",
        "links" => "↗", "gallery" => "▦", "spacer" => "↕", "colorblock" => "▇", "effect" => "✨",
        "html" => "</>", _ => "◆",
    };

    private static string ComponentColor(string type) => type switch
    {
        "heading" => "#1c98b8", "paragraph" => "#5b7cf0", "image" => "#17a48c", "button" => "#7a5af5", "card" => "#e0568c",
        "divider" => "#3b82c4", "list" => "#0e8f8b", "quote" => "#b06a1f", "code" => "#475569", "video" => "#c2410c",
        "links" => "#4f46e5", "gallery" => "#0f766e", "spacer" => "#64748b", "colorblock" => "#0e8f8b", "effect" => "#7a5af5",
        "html" => "#475569", _ => "#1c98b8",
    };

    private static string ComponentToneBg(string type) => type switch
    {
        "heading" => "#d8f3fa", "paragraph" => "#e6ebff", "image" => "#dcf7f0", "button" => "#ece6ff", "card" => "#ffe4ef",
        "divider" => "#e0f2fe", "list" => "#d9f5f2", "quote" => "#fdf0dd", "code" => "#e2e8f0", "video" => "#ffe8d9",
        "links" => "#e6e6ff", "gallery" => "#d7f4ee", "spacer" => "#e8eef4", "colorblock" => "#d9f5f2", "effect" => "#ece6ff",
        "html" => "#e2e8f0", _ => "#d8f3fa",
    };

    private static string ComponentHatPrefix(string type) => type switch
    {
        "heading" => "当这个标题", "paragraph" => "当这个段落", "image" => "当这张图片", "button" => "当这个按钮", "card" => "当这张卡片",
        "divider" => "当这条分隔线", "list" => "当这个列表", "quote" => "当这段引用", "code" => "当这个代码块", "video" => "当这个视频",
        "links" => "当这组链接", "gallery" => "当这个相册", "spacer" => "当这段留白", "colorblock" => "当这块背景", "effect" => "当这个特效",
        "html" => "当这个 HTML 区块", _ => "当这个组件",
    };

    /// <summary>每个组件专属的「本组件」积木（不是所有组件共用同一套模板）。</summary>
    private static List<BlockDef> ComponentOwnBlocks(string type)
    {
        BlockDef C(string label, string action) => new("comp_action", label, action);
        return type switch
        {
            "heading" => new()
            {
                C("改标题文字", "heading_text"), C("标题打字机重播", "heading_retype"),
                C("标题彩虹流光", "heading_rainbow"), C("标题发光", "heading_glow"), C("标题弹跳", "heading_bounce"),
            },
            "paragraph" => new()
            {
                C("改段落文字", "para_text"), C("段落打字机重播", "para_retype"),
                C("段落荧光高亮", "para_highlight"), C("段落放大强调", "para_emphasize"), C("段落渐隐渐现", "para_fade"),
            },
            "image" => new()
            {
                C("图片放大 / 还原", "image_zoom"), C("图片旋转一圈", "image_rotate"), C("图片 3D 翻转", "image_flip"),
                C("图片抖动", "image_shake"), C("图片模糊 / 清晰切换", "image_blur"), C("更换图片地址", "image_swap"),
            },
            "button" => new()
            {
                new("action_alert", "弹出提示"), C("复制按钮文字", "button_copy_self"), new("action_theme", "切换夜间模式"),
                new("action_navigate", "跳转页面 / 网址"), new("action_scroll_top", "回到页面顶部"),
                new("action_fullscreen", "切换全屏"), C("按钮弹跳", "button_bounce"),
            },
            "card" => new()
            {
                C("改卡片标题", "card_title"), C("改卡片正文", "card_text"), C("卡片 3D 翻转", "card_flip"),
                C("卡片倾斜晃动", "card_tilt"), C("卡片描边发光", "card_glow"), C("展开 / 收起正文", "card_expand"),
            },
            "divider" => new()
            {
                C("分隔线伸展", "divider_grow"), C("分隔线流光", "divider_glow"), C("分隔线抖动", "divider_shake"),
            },
            "list" => new()
            {
                C("列表逐项亮起", "list_stagger"), C("追加列表项", "list_append"), C("列表放大强调", "list_grow"),
            },
            "quote" => new()
            {
                C("改引用文字", "quote_text"), C("引用打字机重播", "quote_retype"), C("复制引用文字", "quote_copy"),
                C("引用发光", "quote_glow"), C("引用漂浮弹跳", "quote_float"),
            },
            "code" => new()
            {
                C("复制代码内容", "code_copy"), C("切换自动换行", "code_wrap"), C("代码高亮闪烁", "code_flash"),
            },
            "video" => new()
            {
                C("播放 / 暂停", "video_play"), C("静音 / 取消静音", "video_mute"), C("重新播放", "video_replay"),
                C("切换播放倍速", "video_speed"), C("全屏播放", "video_fullscreen"),
            },
            "links" => new()
            {
                C("链接逐个跳动", "links_wave"), C("聚焦悬停高亮", "links_dim"),
            },
            "gallery" => new()
            {
                C("相册图片放大", "gallery_zoom"), C("相册 3D 翻转", "gallery_flip"), C("相册随机打乱", "gallery_shuffle"),
            },
            "spacer" => new()
            {
                C("切换空白高度", "spacer_toggle"), C("间距呼吸伸缩", "spacer_breathe"),
            },
            "colorblock" => new()
            {
                C("切换背景颜色", "colorblock_swap"), C("背景呼吸闪烁", "colorblock_pulse"), C("背景流光变色", "colorblock_gradient"),
            },
            "effect" => new()
            {
                C("重播当前特效", "effect_replay"), C("显示 / 隐藏特效", "effect_toggle"),
            },
            "html" => new()
            {
                C("替换 HTML 内容", "html_update"), C("显示 / 隐藏 HTML", "html_toggle"),
            },
            _ => new() { C("弹出提示", "generic_alert") },
        };
    }

    private static List<BlockDef> FxPaletteBlocks()
    {
        var list = new List<BlockDef>
        {
            new("fx_burst", "彩纸爆发", "confetti"),
            new("fx_burst", "爱心飘散", "hearts"),
            new("fx_burst", "星光闪烁", "stars"),
        };
        foreach (var p in FxPresetStore.All)
            list.Add(new BlockDef("fx_preset", "特效：" + p.Name, p.Id));
        return list;
    }

    private CategoryDef[] BuildCategories()
    {
        if (_effectStudio)
        {
            return new[]
            {
                new CategoryDef("pos", "位置", "📍", "#0ea5e9", new List<BlockDef>
                {
                    new("fxpos", "元素本身", "self"), new("fxpos", "点击位置", "click"), new("fxpos", "跟随鼠标", "cursor"),
                    new("fxpos", "屏幕中心", "center"), new("fxpos", "页面顶部", "top"), new("fxpos", "随机位置", "random"),
                    new("fxpos", "指定元素（选择器）", "selector"),
                }),
                new CategoryDef("mot", "运动", "💫", "#d94c82", new List<BlockDef>
                {
                    new("fxmotion", "向上飘", "up"), new("fxmotion", "向下落", "down"), new("fxmotion", "向外扩散", "burst"),
                    new("fxmotion", "向内汇聚", "implode"), new("fxmotion", "左右摆动", "swing"), new("fxmotion", "旋转飞舞", "spin"),
                    new("fxmotion", "上下弹跳", "bounce"), new("fxmotion", "随机飘散", "random"),
                }),
                new CategoryDef("int", "强度", "🔥", "#e0568c", new List<BlockDef>
                {
                    new("fxintensity", "轻微强度（2 级）", "2"), new("fxintensity", "适中强度（5 级）", "5"), new("fxintensity", "强烈爆发（8 级）", "8"),
                }),
                new CategoryDef("spd", "速度", "⚡", "#c07810", new List<BlockDef>
                {
                    new("fxspeed", "慢速（0.6 倍）", "0.6"), new("fxspeed", "适中速度（1 倍）", "1"),
                    new("fxspeed", "快速（1.6 倍）", "1.6"), new("fxspeed", "极速（2.4 倍）", "2.4"),
                }),
                new CategoryDef("par", "粒子", "✨", "#7a5af5", new List<BlockDef>
                {
                    new("fxparticle", "星星粒子", "star"), new("fxparticle", "花瓣粒子", "petal"), new("fxparticle", "爱心粒子", "heart"),
                    new("fxparticle", "彩纸粒子", "confetti"), new("fxparticle", "圆点粒子", "dot"), new("fxparticle", "雪花粒子", "snow"),
                    new("fxparticle", "气泡粒子", "bubble"),
                }),
            };
        }
        return new[]
        {
            new CategoryDef("own", ComponentLabel(_componentType), ComponentGlyph(_componentType), ComponentColor(_componentType), ComponentOwnBlocks(_componentType)),
            new CategoryDef("motion", "运动", "💫", "#d94c82", new List<BlockDef>
            {
                new("motion_color", "颜色闪烁"), new("motion_size", "放大回弹"), new("motion_move", "位移运动"),
            }),
            new CategoryDef("fx", "特效", "✨", "#7a5af5", FxPaletteBlocks()),
            new CategoryDef("ctrl", "控制", "🔁", "#c07810", new List<BlockDef>
            {
                new("control_wait", "等待 N 秒"), new("control_repeat", "重复 N 次"),
            }),
        };
    }

    private CategoryDef CategoryOf(string type)
    {
        if (type == null) return _categories[0];
        if (_effectStudio)
        {
            if (type == "fxpos") return Cat("pos");
            if (type == "fxmotion") return Cat("mot");
            if (type == "fxintensity") return Cat("int");
            if (type == "fxspeed") return Cat("spd");
            if (type == "fxparticle") return Cat("par");
            return _categories[0];
        }
        if (type == "fx_preset" || type.StartsWith("fx_", StringComparison.Ordinal)) return Cat("fx");
        if (type.StartsWith("motion_", StringComparison.Ordinal)) return Cat("motion");
        if (type.StartsWith("control_", StringComparison.Ordinal)) return Cat("ctrl");
        return Cat("own");
    }

    private CategoryDef Cat(string key)
    {
        foreach (var c in _categories) if (c.Key == key) return c;
        return _categories[0];
    }

    private CategoryDef CurrentCategory()
    {
        foreach (var c in _categories) if (c.Key == _selectedCategory) return c;
        return _categories[0];
    }

    private void LoadBlocks(JsonArray arr)
    {
        _top.Clear();
        if (arr != null)
        {
            foreach (var item in arr)
                if (item is JsonObject o)
                {
                    var node = ParseNode(o);
                    if (node != null) _top.Add(node);
                }
        }
        if (_effectStudio && _top.Count == 0) _top.AddRange(DefaultEffectNodes());
    }

    private static string NewNodeId() => "b_" + Guid.NewGuid().ToString("N").Substring(0, 8);

    private static List<BlockNode> DefaultEffectNodes()
    {
        return new List<BlockNode>
        {
            new() { Id = NewNodeId(), Type = "fxpos", Fields = { ["value"] = "self", ["selector"] = ".card" } },
            new() { Id = NewNodeId(), Type = "fxmotion", Fields = { ["move"] = "up", ["distance"] = "60" } },
            new() { Id = NewNodeId(), Type = "fxintensity", Fields = { ["level"] = "5" } },
            new() { Id = NewNodeId(), Type = "fxspeed", Fields = { ["speed"] = "1" } },
            new() { Id = NewNodeId(), Type = "fxparticle", Fields = { ["shape"] = "star", ["count"] = "24", ["color"] = "" } },
        };
    }

    private static BlockNode ParseNode(JsonObject o)
    {
        var node = new BlockNode { Id = J.S(o, "id"), Type = J.S(o, "type") };
        if (string.IsNullOrEmpty(node.Id)) node.Id = "b_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        if (string.IsNullOrEmpty(node.Type)) return null;
        if (o["fields"] is JsonObject fo)
            foreach (var kv in fo) node.Fields[kv.Key] = kv.Value?.ToString() ?? "";
        if (o["body"] is JsonArray ba)
            foreach (var c in ba)
                if (c is JsonObject co)
                {
                    var child = ParseNode(co);
                    if (child != null) node.Children.Add(child);
                }
        return node;
    }

    private static JsonArray SerializeNodes(List<BlockNode> list)
    {
        var arr = new JsonArray();
        foreach (var n in list)
        {
            var fields = new JsonObject();
            foreach (var kv in n.Fields) fields[kv.Key] = kv.Value ?? "";
            var o = new JsonObject { ["id"] = n.Id, ["type"] = n.Type, ["fields"] = fields };
            if (n.Children.Count > 0) o["body"] = SerializeNodes(n.Children);
            arr.Add(o);
        }
        return arr;
    }
    private void RenderCategories()
    {
        _categoryHost.Children.Clear();
        foreach (var cat in _categories)
        {
            var key = cat.Key;
            var btn = Ui.Btn(cat.Glyph + " " + cat.Label, false, () =>
            {
                _selectedCategory = key;
                RenderCategories();
                RenderPalette();
            }, small: true);
            btn.HorizontalAlignment = HorizontalAlignment.Stretch;
            btn.Margin = new Thickness(0, 0, 0, 4);
            btn.Padding = new Thickness(2, 5, 2, 5);
            btn.FontSize = 10.5 * Ui.FontScale;
            if (cat.Key == _selectedCategory)
            {
                btn.Background = Ui.HexBrush(cat.Color, Ui.BrPrimary);
                btn.Foreground = Brushes.White;
                btn.BorderBrush = Brushes.Transparent;
            }
            _categoryHost.Children.Add(btn);
        }
    }

    private void RenderPalette()
    {
        _paletteHost.Children.Clear();
        var cat = CurrentCategory();
        foreach (var def in cat.Blocks)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(new Border
            {
                Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Ui.HexBrush(cat.Color, Ui.BrPrimary),
                Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center,
            });
            content.Children.Add(Ui.Text(def.Label, 11.5, Ui.BrText, bold: true));
            var tile = Ui.TileButton(content, () =>
            {
                if (_suppressPaletteClick) return;
                AddNewBlock(def);
            });
            tile.Margin = new Thickness(0, 0, 0, 5);
            tile.Padding = new Thickness(7, 6, 7, 6);
            System.Windows.Automation.AutomationProperties.SetName(tile, L.T(def.Label));
            tile.ToolTip = L.IsEn ? $"Click to add \"{L.T(def.Label)}\" (or drag it into the workspace)" : $"点击添加「{def.Label}」（也可以直接拖到右侧工作区）";
            tile.PreviewMouseLeftButtonDown += (s, e) =>
            {
                _pressedDef = def;
                _pressPoint = e.GetPosition(this);
            };
            _paletteHost.Children.Add(tile);
        }
        if (!_effectStudio && cat.Key == "fx" && FxPresetStore.All.Count == 0)
        {
            var tip = Ui.Text("还没有自定义特效：在左侧「效果库 → 创建自定义特效」用积木保存一个预设，就会出现在这里。", 10, Ui.BrMuted, wrap: true);
            tip.Margin = new Thickness(2, 4, 2, 2);
            _paletteHost.Children.Add(tip);
        }
    }

    private void NotifyChanged()
    {
        var js = CompileJs();
        if (_jsBox != null) _jsBox.Text = js;
        Changed?.Invoke(_trigger, SerializeNodes(_top), js);
    }

    private BlockNode CreateNode(BlockDef def)
    {
        var n = new BlockNode { Id = NewNodeId(), Type = def.Type };
        switch (def.Type)
        {
            case "comp_action":
            {
                var action = def.Preset ?? "";
                n.Fields["action"] = action;
                switch (action)
                {
                    case "heading_text": n.Fields["text"] = "新的标题"; break;
                    case "para_text": n.Fields["text"] = "新的段落文字"; break;
                    case "quote_text": n.Fields["text"] = "新的引用文字"; break;
                    case "card_title": n.Fields["text"] = "新的卡片标题"; break;
                    case "card_text": n.Fields["text"] = "新的卡片正文"; break;
                    case "image_swap": n.Fields["url"] = "assets/sakura-painting.svg"; break;
                    case "list_append": n.Fields["text"] = "新的一项"; break;
                    case "colorblock_swap": n.Fields["color"] = "#ffd6e7"; break;
                    case "html_update": n.Fields["html"] = "<p>新的 HTML 内容</p>"; break;
                }
                break;
            }
            case "fx_preset":
            {
                var preset = FxPresetStore.Find(def.Preset);
                n.Fields["presetId"] = preset?.Id ?? def.Preset ?? "";
                n.Fields["name"] = preset?.Name ?? def.Label;
                n.Fields["config"] = preset != null ? FxPresetStore.CompactConfig(preset.Config) : "{}";
                break;
            }
            case "fxpos": n.Fields["value"] = def.Preset ?? "self"; n.Fields["selector"] = ".card"; break;
            case "fxmotion": n.Fields["move"] = def.Preset ?? "up"; n.Fields["distance"] = "60"; break;
            case "fxintensity": n.Fields["level"] = def.Preset ?? "5"; break;
            case "fxspeed": n.Fields["speed"] = def.Preset ?? "1"; break;
            case "fxparticle": n.Fields["shape"] = def.Preset ?? "star"; n.Fields["count"] = "24"; n.Fields["color"] = ""; break;
            case "action_alert": n.Fields["text"] = "你好呀 ✨"; break;
            case "action_copy": n.Fields["text"] = "要复制的文字"; break;
            case "action_scroll_to": n.Fields["selector"] = "#about"; break;
            case "action_toggle_visible": n.Fields["selector"] = ".card"; break;
            case "action_navigate": n.Fields["url"] = "page:about"; break;
            case "motion_color": n.Fields["color"] = "#ffb703"; n.Fields["ms"] = "650"; break;
            case "motion_size": n.Fields["scale"] = "118"; n.Fields["ms"] = "500"; break;
            case "motion_move": n.Fields["move"] = "bounce"; n.Fields["distance"] = "12"; n.Fields["ms"] = "500"; break;
            case "fx_burst": n.Fields["kind"] = def.Preset ?? "confetti"; n.Fields["color"] = ""; break;
            case "control_wait": n.Fields["seconds"] = "0.5"; break;
            case "control_repeat": n.Fields["times"] = "3"; break;
            case "element_set_text": n.Fields["selector"] = ".heading"; n.Fields["text"] = "新文字"; break;
            case "element_toggle_class": n.Fields["selector"] = ".card"; n.Fields["className"] = "active"; break;
        }
        return n;
    }

    private void AddNewBlock(BlockDef def)
    {
        if (_effectStudio && (def.Type == "fxpos" || def.Type == "fxmotion" || def.Type == "fxintensity" || def.Type == "fxspeed"))
        {
            // 位置 / 运动 / 强度 / 速度各保留一块：点击左侧新积木即替换旧参数
            _top.RemoveAll(x => x.Type == def.Type);
        }
        var node = CreateNode(def);
        List<BlockNode> target = _top;
        if (!_effectStudio && _selectedNode != null && _selectedNode.Type == "control_repeat" && ContainsNode(_top, _selectedNode)) target = _selectedNode.Children;
        target.Add(node);
        _selectedNode = node;
        RenderWorkspace();
        NotifyChanged();
    }
    private void RenderWorkspace()
    {
        _hitMap.Clear();
        _cards.Clear();
        _blocksHost.Children.Clear();
        if (_selectedNode != null && !ContainsNode(_top, _selectedNode)) _selectedNode = null;
        _hitMap[_blocksArea] = new DropInfo(_top, null);
        _hitMap[_workspaceDrop] = new DropInfo(_top, null);
        foreach (var n in _top.ToList()) _blocksHost.Children.Add(BuildNodeVisual(n, _top));
        PaintSelection();
    }

    private void SelectNode(BlockNode node)
    {
        _selectedNode = node;
        PaintSelection();
    }

    private void ClearSelection()
    {
        _selectedNode = null;
        PaintSelection();
    }

    private void PaintSelection()
    {
        foreach (var kv in _cards)
        {
            var on = ReferenceEquals(kv.Key, _selectedNode);
            kv.Value.BorderBrush = on ? Brushes.White : Brushes.Transparent;
        }
    }

    private static bool ContainsNode(List<BlockNode> list, BlockNode node)
    {
        foreach (var n in list)
        {
            if (ReferenceEquals(n, node)) return true;
            if (n.Children.Count > 0 && ContainsNode(n.Children, node)) return true;
        }
        return false;
    }

    private static bool RemoveNode(List<BlockNode> list, BlockNode node)
    {
        if (list.Remove(node)) return true;
        foreach (var n in list)
            if (n.Children.Count > 0 && RemoveNode(n.Children, node)) return true;
        return false;
    }

    private static bool IsListInside(BlockNode node, List<BlockNode> list)
    {
        if (ReferenceEquals(node.Children, list)) return true;
        foreach (var child in node.Children)
            if (IsListInside(child, list)) return true;
        return false;
    }

    private DropInfo HitInfo(DependencyObject d)
    {
        var cur = d;
        while (cur != null)
        {
            if (cur is FrameworkElement fe && _hitMap.TryGetValue(fe, out var info)) return info;
            DependencyObject parent = null;
            try { parent = VisualTreeHelper.GetParent(cur); } catch { }
            if (parent == null && cur is FrameworkElement fel)
            {
                try { parent = fel.Parent; } catch { }
            }
            cur = parent;
        }
        return null;
    }

    private void MoveNode(List<BlockNode> parent, BlockNode node, int delta)
    {
        int i = parent.IndexOf(node);
        int j = i + delta;
        if (i < 0 || j < 0 || j >= parent.Count) return;
        parent.RemoveAt(i);
        parent.Insert(j, node);
        _selectedNode = node;
        RenderWorkspace();
        NotifyChanged();
    }
    private TextBlock InlineLabel(string text) => new()
    {
        Text = L.T(text), Foreground = Brushes.White, FontWeight = FontWeights.SemiBold,
        FontSize = 12 * Ui.FontScale, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0),
    };

    private TextBox InlineText(BlockNode n, string key, double width, string def)
    {
        var tb = new TextBox
        {
            Text = n.Fields.TryGetValue(key, out var v) ? v : def,
            Width = width, Height = 26, FontSize = 11.5 * Ui.FontScale, Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(0, 0, 4, 0), VerticalContentAlignment = VerticalAlignment.Center,
            Background = Ui.BrPanel, Foreground = Ui.BrText, BorderBrush = Ui.BrBorderStrong, CaretBrush = Ui.BrText, SelectionBrush = Ui.BrSelection,
        };
        tb.TextChanged += (s, e) => { n.Fields[key] = tb.Text ?? ""; NotifyChanged(); };
        return tb;
    }

    private TextBox InlineNum(BlockNode n, string key, double width, string def)
    {
        var tb = new TextBox
        {
            Text = n.Fields.TryGetValue(key, out var v) ? v : def,
            Width = width, Height = 26, FontSize = 11.5 * Ui.FontScale, Padding = new Thickness(5, 2, 5, 2),
            Margin = new Thickness(0, 0, 4, 0), VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center,
            Background = Ui.BrPanel, Foreground = Ui.BrText, BorderBrush = Ui.BrBorderStrong, CaretBrush = Ui.BrText, SelectionBrush = Ui.BrSelection,
        };
        tb.TextChanged += (s, e) => { n.Fields[key] = tb.Text ?? ""; NotifyChanged(); };
        return tb;
    }

    private ComboBox InlineCombo(BlockNode n, string key, (string, string)[] options, double width, string def)
    {
        string cur = n.Fields.TryGetValue(key, out var v) ? v : def;
        var cb = Ui.Combo(cur, options, val => { n.Fields[key] = val; NotifyChanged(); });
        cb.Width = width;
        cb.Height = 27;
        cb.FontSize = 11 * Ui.FontScale;
        cb.Padding = new Thickness(4, 2, 4, 2);
        cb.Margin = new Thickness(0, 0, 4, 0);
        return cb;
    }

    private Border ColorSwatch(BlockNode n, string key, string def)
    {
        string cur = n.Fields.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : def;
        var sw = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(7), Background = Ui.HexBrush(cur, Ui.BrPrimary),
            BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 4, 0),
            ToolTip = L.T("点击选择颜色"), Tag = "no-drag",
        };
        sw.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            var picked = Dlg.PickColor(Window.GetWindow(this), string.IsNullOrEmpty(cur) ? "#4fb8dc" : cur, "选择颜色");
            if (!string.IsNullOrEmpty(picked))
            {
                n.Fields[key] = picked;
                RenderWorkspace();
                NotifyChanged();
            }
        };
        return sw;
    }

    private Border MiniBtn(string glyph, string tip, Action onClick)
    {
        var b = new Border
        {
            Width = 21, Height = 21, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Cursor = Cursors.Hand,
            Margin = new Thickness(3, 0, 0, 0), ToolTip = L.T(tip), VerticalAlignment = VerticalAlignment.Center, Tag = "no-drag",
            Child = new TextBlock { Text = glyph, Foreground = Brushes.White, FontSize = 10.5 * Ui.FontScale, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        b.MouseEnter += (s, e) => b.Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255));
        b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
        b.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            onClick?.Invoke();
        };
        return b;
    }
    private static string CompActionLabel(string action) => action switch
    {
        "heading_text" => "改标题文字", "heading_retype" => "标题打字机重播", "heading_rainbow" => "标题彩虹流光",
        "heading_glow" => "标题发光", "heading_bounce" => "标题弹跳",
        "para_text" => "改段落文字", "para_retype" => "段落打字机重播", "para_highlight" => "段落荧光高亮",
        "para_emphasize" => "段落放大强调", "para_fade" => "段落渐隐渐现",
        "image_zoom" => "图片放大 / 还原", "image_rotate" => "图片旋转一圈", "image_flip" => "图片 3D 翻转",
        "image_shake" => "图片抖动", "image_blur" => "图片模糊 / 清晰切换", "image_swap" => "更换图片地址",
        "button_copy_self" => "复制按钮文字", "button_bounce" => "按钮弹跳",
        "card_title" => "改卡片标题", "card_text" => "改卡片正文", "card_flip" => "卡片 3D 翻转",
        "card_tilt" => "卡片倾斜晃动", "card_glow" => "卡片描边发光", "card_expand" => "展开 / 收起正文",
        "divider_grow" => "分隔线伸展", "divider_glow" => "分隔线流光", "divider_shake" => "分隔线抖动",
        "list_stagger" => "列表逐项亮起", "list_append" => "追加列表项", "list_grow" => "列表放大强调",
        "quote_text" => "改引用文字", "quote_retype" => "引用打字机重播", "quote_copy" => "复制引用文字",
        "quote_glow" => "引用发光", "quote_float" => "引用漂浮弹跳",
        "code_copy" => "复制代码内容", "code_wrap" => "切换自动换行", "code_flash" => "代码高亮闪烁",
        "video_play" => "播放 / 暂停", "video_mute" => "静音 / 取消静音", "video_replay" => "重新播放",
        "video_speed" => "切换播放倍速", "video_fullscreen" => "全屏播放",
        "links_wave" => "链接逐个跳动", "links_dim" => "聚焦悬停高亮",
        "gallery_zoom" => "相册图片放大", "gallery_flip" => "相册 3D 翻转", "gallery_shuffle" => "相册随机打乱",
        "spacer_toggle" => "切换空白高度", "spacer_breathe" => "间距呼吸伸缩",
        "colorblock_swap" => "切换背景颜色", "colorblock_pulse" => "背景呼吸闪烁", "colorblock_gradient" => "背景流光变色",
        "effect_replay" => "重播当前特效", "effect_toggle" => "显示 / 隐藏特效",
        "html_update" => "替换 HTML 内容", "html_toggle" => "显示 / 隐藏 HTML",
        "generic_alert" => "弹出提示", _ => action,
    };

    private FrameworkElement BuildNodeVisual(BlockNode node, List<BlockNode> parent)
    {
        var cat = CategoryOf(node.Type);
        var color = Ui.HexBrush(cat.Color, Ui.BrPrimary);
        bool ghost = _ghostBuilding;
        // 上下积木互相咬合：下一块的顶部凸起覆盖上一块底边 5px，卡片边缘紧贴
        var wrapper = new StackPanel { Margin = new Thickness(0, 0, 0, -5) };
        if (!ghost) _hitMap[wrapper] = new DropInfo(parent, node);
        wrapper.Children.Add(new Border
        {
            Width = 26, Height = 6, CornerRadius = new CornerRadius(3, 3, 0, 0), Background = color,
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(16, 0, 0, -1), IsHitTestVisible = false,
        });
        var card = new Border
        {
            Background = color, CornerRadius = new CornerRadius(11), Padding = new Thickness(8, 6, 8, 6),
            BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(2), Effect = Ui.Shadow(7, 1, 0.14),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        if (!ghost)
        {
            _cards[node] = card;
            wrapper.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (IsInteractiveSource(e.OriginalSource as DependencyObject)) return;
                SelectNode(node);
                _pressedNode = node;
                _pressPoint = e.GetPosition(this);
            };
        }
        var root = new StackPanel();
        var line = new WrapPanel { Orientation = Orientation.Horizontal };
        var grip = new TextBlock
        {
            Text = "⠿", Foreground = Brushes.White, Opacity = 0.85, FontSize = 13 * Ui.FontScale, Margin = new Thickness(0, 0, 6, 0),
            Cursor = Cursors.SizeAll, VerticalAlignment = VerticalAlignment.Center, ToolTip = L.T("按住积木任意空白处拖动排序 / 拖入重复块"),
        };
        line.Children.Add(grip);

        switch (node.Type)
        {
            case "action_alert":
                line.Children.Add(InlineLabel("弹出提示"));
                line.Children.Add(InlineText(node, "text", 132, "你好呀 ✨"));
                break;
            case "action_copy":
                line.Children.Add(InlineLabel("复制文字"));
                line.Children.Add(InlineText(node, "text", 132, "要复制的文字"));
                break;
            case "action_theme":
                line.Children.Add(InlineLabel("切换夜间模式 / 深浅色"));
                break;
            case "action_scroll_top":
                line.Children.Add(InlineLabel("回到页面顶部"));
                break;
            case "action_navigate":
                line.Children.Add(InlineLabel("跳转到"));
                line.Children.Add(InlineText(node, "url", 138, "page:about"));
                break;
            case "action_back":
                line.Children.Add(InlineLabel("返回上一页"));
                break;
            case "action_fullscreen":
                line.Children.Add(InlineLabel("切换全屏"));
                break;
            case "action_scroll_to":
                line.Children.Add(InlineLabel("滚动到元素"));
                line.Children.Add(InlineText(node, "selector", 122, "#about"));
                break;
            case "action_toggle_visible":
                line.Children.Add(InlineLabel("显示 / 隐藏元素"));
                line.Children.Add(InlineText(node, "selector", 122, ".card"));
                break;
            case "element_set_text":
                line.Children.Add(InlineLabel("设置文字"));
                line.Children.Add(InlineText(node, "selector", 92, ".heading"));
                line.Children.Add(InlineLabel("为"));
                line.Children.Add(InlineText(node, "text", 112, "新文字"));
                break;
            case "element_toggle_class":
                line.Children.Add(InlineLabel("切换样式类"));
                line.Children.Add(InlineText(node, "selector", 92, ".card"));
                line.Children.Add(InlineLabel("类名"));
                line.Children.Add(InlineText(node, "className", 86, "active"));
                break;
            case "motion_color":
                line.Children.Add(InlineLabel("颜色闪烁"));
                line.Children.Add(ColorSwatch(node, "color", "#ffb703"));
                line.Children.Add(InlineLabel("时长"));
                line.Children.Add(InlineNum(node, "ms", 44, "650"));
                line.Children.Add(InlineLabel("ms"));
                break;
            case "motion_size":
                line.Children.Add(InlineLabel("放大"));
                line.Children.Add(InlineNum(node, "scale", 42, "118"));
                line.Children.Add(InlineLabel("% · 时长"));
                line.Children.Add(InlineNum(node, "ms", 44, "500"));
                line.Children.Add(InlineLabel("ms"));
                break;
            case "motion_move":
                line.Children.Add(InlineLabel("位移"));
                line.Children.Add(InlineCombo(node, "move", new[]
                {
                    ("bounce", "上下弹跳"), ("shake", "左右抖动"), ("up", "向上轻跳"),
                    ("down", "向下轻沉"), ("left", "向左轻移"), ("right", "向右轻移"),
                }, 104, "bounce"));
                line.Children.Add(InlineNum(node, "distance", 40, "12"));
                line.Children.Add(InlineLabel("px · 时长"));
                line.Children.Add(InlineNum(node, "ms", 44, "500"));
                line.Children.Add(InlineLabel("ms"));
                break;
            case "fx_burst":
                line.Children.Add(InlineLabel("粒子"));
                line.Children.Add(InlineCombo(node, "kind", new[]
                {
                    ("confetti", "彩纸爆发"), ("hearts", "爱心飘散"), ("stars", "星光闪烁"),
                }, 104, "confetti"));
                line.Children.Add(InlineLabel("颜色"));
                line.Children.Add(ColorSwatch(node, "color", ""));
                break;
            case "comp_action":
            {
                var action = node.Fields.TryGetValue("action", out var av) ? av : "";
                line.Children.Add(InlineLabel(CompActionLabel(action)));
                switch (action)
                {
                    case "heading_text":
                        line.Children.Add(InlineText(node, "text", 132, "新的标题")); break;
                    case "para_text":
                        line.Children.Add(InlineText(node, "text", 132, "新的段落文字")); break;
                    case "quote_text":
                        line.Children.Add(InlineText(node, "text", 132, "新的引用文字")); break;
                    case "card_title":
                        line.Children.Add(InlineText(node, "text", 120, "新的卡片标题")); break;
                    case "card_text":
                        line.Children.Add(InlineText(node, "text", 120, "新的卡片正文")); break;
                    case "list_append":
                        line.Children.Add(InlineText(node, "text", 112, "新的一项")); break;
                    case "image_swap":
                        line.Children.Add(InlineText(node, "url", 150, "assets/sakura-painting.svg")); break;
                    case "html_update":
                        line.Children.Add(InlineText(node, "html", 170, "<p>新的 HTML 内容</p>")); break;
                    case "colorblock_swap":
                        line.Children.Add(ColorSwatch(node, "color", "#ffd6e7")); break;
                }
                break;
            }
            case "fx_preset":
            {
                line.Children.Add(InlineLabel("播放自定义特效"));
                string pname = node.Fields.TryGetValue("name", out var pn) && !string.IsNullOrEmpty(pn) ? pn : "预设";
                line.Children.Add(new TextBlock
                {
                    Text = "「" + pname + "」", Foreground = Brushes.White, FontWeight = FontWeights.Bold,
                    FontSize = 12 * Ui.FontScale, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0),
                });
                break;
            }
            case "fxpos":
            {
                line.Children.Add(InlineLabel("效果位置"));
                var cb = Ui.Combo(node.Fields.TryGetValue("value", out var pv) ? pv : "self", new[]
                {
                    ("self", "元素本身"), ("click", "点击位置"), ("cursor", "跟随鼠标"), ("center", "屏幕中心"),
                    ("top", "页面顶部"), ("random", "随机位置"), ("selector", "指定元素"),
                }, v =>
                {
                    node.Fields["value"] = v;
                    RenderWorkspace();
                    NotifyChanged();
                });
                cb.Width = 112; cb.Height = 27; cb.FontSize = 11 * Ui.FontScale; cb.Padding = new Thickness(4, 2, 4, 2); cb.Margin = new Thickness(0, 0, 4, 0);
                line.Children.Add(cb);
                if ((node.Fields.TryGetValue("value", out var pv2) ? pv2 : "") == "selector")
                {
                    line.Children.Add(InlineLabel("选择器"));
                    line.Children.Add(InlineText(node, "selector", 100, ".card"));
                }
                break;
            }
            case "fxmotion":
                line.Children.Add(InlineLabel("基本运动"));
                line.Children.Add(InlineCombo(node, "move", new[]
                {
                    ("up", "向上飘"), ("down", "向下落"), ("burst", "向外扩散"), ("implode", "向内汇聚"),
                    ("swing", "左右摆动"), ("spin", "旋转飞舞"), ("bounce", "上下弹跳"), ("random", "随机飘散"),
                }, 108, "up"));
                line.Children.Add(InlineLabel("幅度"));
                line.Children.Add(InlineNum(node, "distance", 40, "60"));
                line.Children.Add(InlineLabel("px"));
                break;
            case "fxintensity":
                line.Children.Add(InlineLabel("效果强度"));
                line.Children.Add(InlineNum(node, "level", 36, "5"));
                line.Children.Add(InlineLabel("级（1-10）"));
                break;
            case "fxspeed":
                line.Children.Add(InlineLabel("播放速度"));
                line.Children.Add(InlineNum(node, "speed", 40, "1"));
                line.Children.Add(InlineLabel("倍（越大越快）"));
                break;
            case "fxparticle":
                line.Children.Add(InlineLabel("粒子"));
                line.Children.Add(InlineCombo(node, "shape", new[]
                {
                    ("star", "星星"), ("petal", "花瓣"), ("heart", "爱心"), ("confetti", "彩纸"),
                    ("dot", "圆点"), ("snow", "雪花"), ("bubble", "气泡"),
                }, 92, "star"));
                line.Children.Add(InlineLabel("数量"));
                line.Children.Add(InlineNum(node, "count", 40, "24"));
                line.Children.Add(InlineLabel("颜色"));
                line.Children.Add(ColorSwatch(node, "color", ""));
                break;
            case "control_wait":
                line.Children.Add(InlineLabel("等待"));
                line.Children.Add(InlineNum(node, "seconds", 44, "0.5"));
                line.Children.Add(InlineLabel("秒"));
                break;
            case "control_repeat":
                line.Children.Add(InlineLabel("重复"));
                line.Children.Add(InlineNum(node, "times", 40, "3"));
                line.Children.Add(InlineLabel("次"));
                break;
            default:
                line.Children.Add(InlineLabel(node.Type));
                break;
        }

        line.Children.Add(MiniBtn("↑", "上移", () => MoveNode(parent, node, -1)));
        line.Children.Add(MiniBtn("↓", "下移", () => MoveNode(parent, node, 1)));
        line.Children.Add(MiniBtn("✕", "删除积木", () =>
        {
            parent.Remove(node);
            if (ReferenceEquals(_selectedNode, node)) _selectedNode = null;
            RenderWorkspace();
            NotifyChanged();
        }));
        root.Children.Add(line);

        if (node.Type == "control_repeat")
        {
            root.Children.Add(new TextBlock
            {
                Text = L.T("↳ 把要重复的积木放进这里（拖动，或选中本积木后点击左侧积木添加）"),
                Foreground = Brushes.White, Opacity = 0.82, FontSize = 10 * Ui.FontScale,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 5, 0, 0),
            });
            var bodyBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(42, 255, 255, 255)), CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 6, 8, 4), Margin = new Thickness(0, 6, 0, 0), MinHeight = 42,
            };
            if (!ghost) _hitMap[bodyBorder] = new DropInfo(node.Children, null);
            var bodyStack = new StackPanel { Background = Brushes.Transparent };
            if (node.Children.Count == 0)
            {
                bodyStack.Children.Add(new TextBlock
                {
                    Text = L.T("把积木拖到这里，或选中「重复」后点击左侧积木添加"), Foreground = Brushes.White, Opacity = 0.78,
                    FontSize = 10.5 * Ui.FontScale, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 4, 0, 4),
                });
            }
            else
            {
                foreach (var child in node.Children.ToList()) bodyStack.Children.Add(BuildNodeVisual(child, node.Children));
            }
            bodyBorder.Child = bodyStack;
            root.Children.Add(bodyBorder);
        }

        card.Child = root;
        wrapper.Children.Add(card);
        return wrapper;
    }
    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            if (_dragActive) FinishDrag(e.GetPosition(this));
            else
            {
                _pressedDef = null;
                _pressedNode = null;
            }
            return;
        }
        var pos = e.GetPosition(this);
        if (_dragActive)
        {
            UpdateGhost(pos);
            return;
        }
        if (_pressedDef == null && _pressedNode == null) return;
        if (Math.Abs(pos.X - _pressPoint.X) < 5 && Math.Abs(pos.Y - _pressPoint.Y) < 5) return;
        BeginDrag(pos);
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_dragActive)
        {
            var pos = e.GetPosition(this);
            FinishDrag(pos);
            e.Handled = true;
            return;
        }
        _pressedDef = null;
        _pressedNode = null;
        base.OnPreviewMouseLeftButtonUp(e);
    }

    private string LabelOfType(string type)
    {
        foreach (var cat in _categories)
            foreach (var b in cat.Blocks)
                if (b.Type == type) return b.Label;
        return type ?? "积木";
    }

    private void BeginDrag(Point pos)
    {
        _dragNewDef = _pressedDef;
        _dragExisting = _pressedNode;
        _pressedDef = null;
        _pressedNode = null;
        _dragActive = true;
        if (_dragExisting == null && _dragNewDef == null)
        {
            _dragActive = false;
            return;
        }
        if (_dragNewDef != null) _suppressPaletteClick = true;
        var ghostNode = _dragNewDef != null ? CreateNode(_dragNewDef) : _dragExisting;
        _dragGhost = BuildGhostVisual(ghostNode);
        _overlay.Children.Add(_dragGhost);
        UpdateGhost(pos);
        Mouse.Capture(this);
    }

    /// <summary>拖动残影：用相同渲染器重建完整积木外观（含参数与「重复」内部嵌套），而不是简化标签。</summary>
    private FrameworkElement BuildGhostVisual(BlockNode node)
    {
        _ghostBuilding = true;
        FrameworkElement visual;
        try
        {
            visual = BuildNodeVisual(node, new List<BlockNode>());
        }
        finally
        {
            _ghostBuilding = false;
        }
        visual.IsHitTestVisible = false;
        visual.Opacity = 0.94;
        visual.Effect = Ui.Shadow(16, 3, 0.28);
        // 让完整积木残影在拖动时也有清晰的宽度（避免测量为 0）
        visual.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return visual;
    }

    private static bool IsInteractiveSource(DependencyObject d)
    {
        var cur = d;
        while (cur != null)
        {
            if (cur is TextBoxBase || cur is ComboBox || cur is Slider || cur is ButtonBase) return true;
            if (cur is FrameworkElement fe && string.Equals(fe.Tag as string, "no-drag", StringComparison.Ordinal)) return true;
            DependencyObject parent = null;
            try { parent = VisualTreeHelper.GetParent(cur); } catch { }
            if (parent == null && cur is FrameworkElement fel)
            {
                try { parent = fel.Parent; } catch { }
            }
            cur = parent;
        }
        return false;
    }

    private void SetZoom(double z)
    {
        _zoom = Math.Clamp(Math.Round(z, 2), 0.5, 2.0);
        _workspaceScale.ScaleX = _zoom;
        _workspaceScale.ScaleY = _zoom;
        if (_zoomLabel != null) _zoomLabel.Text = $"{(int)Math.Round(_zoom * 100)}%";
    }

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            SetZoom(_zoom + (e.Delta > 0 ? 0.1 : -0.1));
            e.Handled = true;
            return;
        }
        base.OnPreviewMouseWheel(e);
    }

    private void UpdateGhost(Point pos)
    {
        if (_dragGhost == null) return;
        Canvas.SetLeft(_dragGhost, pos.X + 12);
        Canvas.SetTop(_dragGhost, pos.Y + 12);
    }
    private bool FindDropTarget(Point pos, out FrameworkElement hitEl, out DropInfo info)
    {
        hitEl = null;
        info = null;
        DependencyObject cur = null;
        try { cur = InputHitTest(pos) as DependencyObject; } catch { }
        while (cur != null)
        {
            if (cur is FrameworkElement fe && _hitMap.TryGetValue(fe, out var di))
            {
                hitEl = fe;
                info = di;
                return true;
            }
            DependencyObject parent = null;
            try { parent = VisualTreeHelper.GetParent(cur); } catch { }
            if (parent == null && cur is FrameworkElement fel)
            {
                try { parent = fel.Parent; } catch { }
            }
            cur = parent;
        }
        return false;
    }

    private void FinishDrag(Point pos)
    {
        bool wasNew = _dragNewDef != null;
        var newDef = _dragNewDef;
        var existing = _dragExisting;
        _dragActive = false;
        _dragNewDef = null;
        _dragExisting = null;
        if (_dragGhost != null)
        {
            _overlay.Children.Remove(_dragGhost);
            _dragGhost = null;
        }
        Mouse.Capture(null);
        if (wasNew)
        {
            Dispatcher.BeginInvoke(new Action(() => _suppressPaletteClick = false), DispatcherPriority.Input);
        }
        if (newDef == null && existing == null) return;
        if (!FindDropTarget(pos, out var hitEl, out var info)) return;
        bool after = false;
        if (info.Node != null && hitEl != null)
        {
            try
            {
                double top = hitEl.TranslatePoint(new Point(0, 0), this).Y;
                after = pos.Y > top + hitEl.ActualHeight / 2;
            }
            catch { }
        }
        if (existing != null)
        {
            if (ReferenceEquals(info.Node, existing) || IsListInside(existing, info.Parent)) return;
            if (!RemoveNode(_top, existing)) return;
            int idx;
            if (info.Node != null)
            {
                int ni = info.Parent.IndexOf(info.Node);
                idx = ni < 0 ? info.Parent.Count : ni + (after ? 1 : 0);
            }
            else idx = info.Parent.Count;
            idx = Math.Clamp(idx, 0, info.Parent.Count);
            info.Parent.Insert(idx, existing);
            _selectedNode = existing;
            RenderWorkspace();
            NotifyChanged();
            return;
        }
        if (newDef != null)
        {
            var node = CreateNode(newDef);
            int idx = info.Parent.Count;
            if (info.Node != null)
            {
                int ni = info.Parent.IndexOf(info.Node);
                idx = ni < 0 ? info.Parent.Count : ni + (after ? 1 : 0);
            }
            idx = Math.Clamp(idx, 0, info.Parent.Count);
            info.Parent.Insert(idx, node);
            _selectedNode = node;
            RenderWorkspace();
            NotifyChanged();
        }
    }
    private string CompileJs() => _effectStudio ? CompileEffectConfigJson(true) : CompileNodes(_top, "", 0).Trim();

    /// <summary>把自定义特效积木整理为 { position, selector, motion:{move,distance}, intensity, speed, particles:[...] } 配置。</summary>
    public JsonObject BuildEffectConfig()
    {
        string pos = "self", selector = "", move = "up";
        int distance = 60, intensity = 5;
        double speed = 1.0;
        var particles = new JsonArray();
        foreach (var n in _top)
        {
            string F(string key, string def) => n.Fields.TryGetValue(key, out var v) && v != null ? v : def;
            switch (n.Type)
            {
                case "fxpos":
                    pos = F("value", "self");
                    if (pos != "self" && pos != "click" && pos != "cursor" && pos != "center" && pos != "top" && pos != "random" && pos != "selector") pos = "self";
                    selector = F("selector", "").Trim();
                    break;
                case "fxmotion":
                    move = F("move", "up");
                    if (move != "up" && move != "down" && move != "burst" && move != "implode" && move != "swing" && move != "spin" && move != "bounce" && move != "random") move = "up";
                    distance = ParseInt(F("distance", "60"), 60, 10, 400);
                    break;
                case "fxintensity":
                    intensity = ParseInt(F("level", "5"), 5, 1, 10);
                    break;
                case "fxspeed":
                    speed = ParseDouble(F("speed", "1"), 1, 0.2, 4);
                    break;
                case "fxparticle":
                {
                    string shape = F("shape", "star");
                    if (shape != "star" && shape != "petal" && shape != "heart" && shape != "confetti" && shape != "dot" && shape != "snow" && shape != "bubble") shape = "star";
                    particles.Add(new JsonObject
                    {
                        ["shape"] = shape,
                        ["count"] = ParseInt(F("count", "24"), 24, 1, 120),
                        ["color"] = F("color", "").Trim(),
                    });
                    break;
                }
            }
        }
        if (particles.Count == 0)
            particles.Add(new JsonObject { ["shape"] = "star", ["count"] = 24, ["color"] = "" });
        return new JsonObject
        {
            ["position"] = pos,
            ["selector"] = selector,
            ["motion"] = new JsonObject { ["move"] = move, ["distance"] = distance },
            ["intensity"] = intensity,
            ["speed"] = Math.Round(speed, 2),
            ["particles"] = particles,
        };
    }

    private string CompileEffectConfigJson(bool pretty)
    {
        var cfg = BuildEffectConfig();
        if (pretty)
        {
            return cfg.ToJsonString(new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            });
        }
        return cfg.ToJsonString(Core.JsonOpts);
    }

    public JsonArray ExportBlocks() => SerializeNodes(_top).DeepClone() as JsonArray ?? new JsonArray();

    public JsonObject ExportEffectConfig() => BuildEffectConfig();

    private static string Q(string s) => System.Text.Json.JsonSerializer.Serialize(s ?? "");

    private static int ParseInt(string s, int def, int min, int max)
    {
        return int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, min, max) : def;
    }

    private static double ParseDouble(string s, double def, double min, double max)
    {
        return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, min, max) : def;
    }

    private static void CompileCompAction(StringBuilder sb, string indent, Func<string, string, string> F)
    {
        void C(string call) => sb.Append(indent).Append(call).Append('\n');
        string action = F("action", "");
        switch (action)
        {
            case "heading_text": C("MoeSite.setOwnText(el, " + Q(F("text", "新的标题")) + ");"); break;
            case "para_text": C("MoeSite.setOwnText(el, " + Q(F("text", "新的段落文字")) + ");"); break;
            case "quote_text": C("MoeSite.setOwnText(el, " + Q(F("text", "新的引用文字")) + ");"); break;
            case "card_title": C("MoeSite.setText(el, \".card-title\", " + Q(F("text", "新的卡片标题")) + ");"); break;
            case "card_text": C("MoeSite.setText(el, \".card-text\", " + Q(F("text", "新的卡片正文")) + ");"); break;
            case "heading_retype":
            case "para_retype":
            case "quote_retype": C("MoeSite.retype(el);"); break;
            case "heading_rainbow": C("MoeSite.togglePartClass(el, \".heading\", \"fx-text-rainbow\");"); break;
            case "heading_glow": C("MoeSite.togglePartClass(el, \".heading\", \"fx-text-glow\");"); break;
            case "heading_bounce": C("MoeSite.movePart(el, \".heading\", \"bounce\", 14, 650);"); break;
            case "para_highlight": C("MoeSite.togglePartClass(el, \".paragraph\", \"fx-para-mark\");"); break;
            case "para_emphasize": C("MoeSite.scalePart(el, \".paragraph\", 112, 500);"); break;
            case "para_fade": C("MoeSite.fade(el, 900);"); break;
            case "image_zoom": C("MoeSite.imageZoom(el, 125, 500);"); break;
            case "image_rotate": C("MoeSite.spinPart(el, \"img\", 360, 800);"); break;
            case "image_flip": C("MoeSite.flipPart(el, \"img\", 800);"); break;
            case "image_shake": C("MoeSite.movePart(el, \"img\", \"shake\", 10, 550);"); break;
            case "image_blur": C("MoeSite.togglePartClass(el, \"img\", \"fx-img-blur\");"); break;
            case "image_swap": C("MoeSite.swapImage(el, " + Q(F("url", "")) + ");"); break;
            case "button_copy_self": C("MoeSite.copyOwnText(el);"); break;
            case "button_bounce": C("MoeSite.movePart(el, \".btn\", \"bounce\", 12, 600);"); break;
            case "card_flip": C("MoeSite.flipPart(el, \".card\", 900);"); break;
            case "card_tilt": C("MoeSite.tiltPart(el, \".card\", 6, 650);"); break;
            case "card_glow": C("MoeSite.togglePartClass(el, \".card\", \"fx-card-glow\");"); break;
            case "card_expand": C("MoeSite.togglePartClass(el, \".card\", \"fx-card-collapsed\");"); break;
            case "divider_grow": C("MoeSite.growPart(el, \".divider-line\", 500);"); break;
            case "divider_glow": C("MoeSite.togglePartClass(el, \".divider-line\", \"fx-divider-glow\");"); break;
            case "divider_shake": C("MoeSite.movePart(el, \".divider-line\", \"shake\", 8, 550);"); break;
            case "list_stagger": C("MoeSite.stagger(el);"); break;
            case "list_append": C("MoeSite.appendListItem(el, " + Q(F("text", "新的一项")) + ");"); break;
            case "list_grow": C("MoeSite.scalePart(el, \"ul, ol\", 110, 450);"); break;
            case "quote_copy": C("MoeSite.copyPart(el, \".quote-text\");"); break;
            case "quote_glow": C("MoeSite.togglePartClass(el, \".quote\", \"fx-quote-glow\");"); break;
            case "quote_float": C("MoeSite.movePart(el, \".quote\", \"bounce\", 10, 600);"); break;
            case "code_copy": C("MoeSite.copyCode(el);"); break;
            case "code_wrap": C("MoeSite.togglePartClass(el, \"pre\", \"fx-code-wrap\");"); break;
            case "code_flash": C("MoeSite.colorPart(el, \"pre\", \"#ffb703\", 650);"); break;
            case "video_play": C("MoeSite.videoToggle(el);"); break;
            case "video_mute": C("MoeSite.videoMute(el);"); break;
            case "video_replay": C("MoeSite.videoReplay(el);"); break;
            case "video_speed": C("MoeSite.videoSpeed(el);"); break;
            case "video_fullscreen": C("MoeSite.videoFullscreen(el);"); break;
            case "links_wave": C("MoeSite.pillWave(el);"); break;
            case "links_dim": C("MoeSite.togglePartClass(el, \".link-pills\", \"fx-links-dim\");"); break;
            case "gallery_zoom": C("MoeSite.galleryZoom(el);"); break;
            case "gallery_flip": C("MoeSite.galleryFlip(el);"); break;
            case "gallery_shuffle": C("MoeSite.galleryShuffle(el);"); break;
            case "spacer_toggle": C("MoeSite.spacerToggle(el);"); break;
            case "spacer_breathe": C("MoeSite.togglePartClass(el, null, \"fx-spacer-breathe\");"); break;
            case "colorblock_swap": C("MoeSite.colorBlockSwap(el, " + Q(F("color", "#ffd6e7")) + ");"); break;
            case "colorblock_pulse": C("MoeSite.togglePartClass(el, \".solid-colorbox\", \"fx-bg-pulse\");"); break;
            case "colorblock_gradient": C("MoeSite.togglePartClass(el, \".solid-colorbox\", \"fx-color-flow\");"); break;
            case "effect_replay": C("MoeSite.replayEffect(el);"); break;
            case "effect_toggle": C("MoeSite.toggleSelf(el);"); break;
            case "html_update": C("MoeSite.setHtml(el, " + Q(F("html", "<p>新的 HTML 内容</p>")) + ");"); break;
            case "html_toggle": C("MoeSite.toggleSelf(el);"); break;
            case "generic_alert": C("await MoeSite.alert(\"你好呀 ✨\");"); break;
        }
    }

    private static string CompileNodes(List<BlockNode> nodes, string indent, int depth)
    {
        var sb = new StringBuilder();
        foreach (var n in nodes)
        {
            string F(string key, string def) => n.Fields.TryGetValue(key, out var v) && v != null ? v : def;
            switch (n.Type)
            {
                case "comp_action":
                    CompileCompAction(sb, indent, F);
                    break;
                case "fx_preset":
                {
                    string cfg = F("config", "{}");
                    try
                    {
                        var parsed = JsonNode.Parse(cfg);
                        cfg = parsed != null ? parsed.ToJsonString(Core.JsonOpts) : "{}";
                    }
                    catch
                    {
                        cfg = "{}";
                    }
                    sb.Append(indent).Append("MoeSite.customFx(el, ").Append(cfg).Append(", event);\n");
                    break;
                }
                case "action_alert":
                    sb.Append(indent).Append("await MoeSite.alert(").Append(Q(F("text", "你好呀 ✨"))).Append(");\n");
                    break;
                case "action_copy":
                    sb.Append(indent).Append("MoeSite.copy(").Append(Q(F("text", "要复制的文字"))).Append(");\n");
                    break;
                case "action_theme":
                    sb.Append(indent).Append("MoeSite.toggleTheme();\n");
                    break;
                case "action_scroll_top":
                    sb.Append(indent).Append("MoeSite.scrollTop();\n");
                    break;
                case "action_navigate":
                    sb.Append(indent).Append("MoeSite.navigate(").Append(Q(F("url", "page:about"))).Append(");\n");
                    break;
                case "action_back":
                    sb.Append(indent).Append("MoeSite.back();\n");
                    break;
                case "action_fullscreen":
                    sb.Append(indent).Append("MoeSite.fullscreen();\n");
                    break;
                case "action_scroll_to":
                    sb.Append(indent).Append("MoeSite.scrollTo(").Append(Q(F("selector", "#about"))).Append(", el);\n");
                    break;
                case "action_toggle_visible":
                    sb.Append(indent).Append("MoeSite.toggleVisible(").Append(Q(F("selector", ".card"))).Append(", el);\n");
                    break;
                case "element_set_text":
                    sb.Append(indent).Append("MoeSite.setText(el, ").Append(Q(F("selector", ".heading"))).Append(", ").Append(Q(F("text", "新文字"))).Append(");\n");
                    break;
                case "element_toggle_class":
                    sb.Append(indent).Append("MoeSite.toggleClass(el, ").Append(Q(F("selector", ".card"))).Append(", ").Append(Q(F("className", "active"))).Append(");\n");
                    break;
                case "motion_color":
                    sb.Append(indent).Append("MoeSite.motionColor(el, ").Append(Q(F("color", "#ffb703"))).Append(", ")
                        .Append(ParseInt(F("ms", "650"), 650, 50, 5000)).Append(");\n");
                    break;
                case "motion_size":
                    sb.Append(indent).Append("MoeSite.motionSize(el, ")
                        .Append(ParseInt(F("scale", "118"), 118, 105, 160)).Append(", ")
                        .Append(ParseInt(F("ms", "500"), 500, 50, 5000)).Append(");\n");
                    break;
                case "motion_move":
                    sb.Append(indent).Append("MoeSite.motionMove(el, ").Append(Q(F("move", "bounce"))).Append(", ")
                        .Append(ParseInt(F("distance", "12"), 12, 2, 80)).Append(", ")
                        .Append(ParseInt(F("ms", "500"), 500, 50, 5000)).Append(");\n");
                    break;
                case "fx_burst":
                    sb.Append(indent).Append("MoeSite.burst(el, ").Append(Q(F("kind", "confetti"))).Append(", ").Append(Q(F("color", ""))).Append(");\n");
                    break;
                case "control_wait":
                    sb.Append(indent).Append("await MoeSite.wait(")
                        .Append(ParseDouble(F("seconds", "0.5"), 0.5, 0.05, 60).ToString("0.###", CultureInfo.InvariantCulture)).Append(");\n");
                    break;
                case "control_repeat":
                {
                    int times = ParseInt(F("times", "3"), 3, 1, 50);
                    sb.Append(indent).Append("for (var i").Append(depth).Append(" = 0; i").Append(depth).Append(" < ").Append(times).Append("; i").Append(depth).Append("++) {\n");
                    sb.Append(CompileNodes(n.Children, indent + "  ", depth + 1));
                    sb.Append(indent).Append("}\n");
                    break;
                }
            }
        }
        return sb.ToString();
    }
}











