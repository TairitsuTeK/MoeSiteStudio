using System.Collections.Generic;

namespace MoeSiteStudio;

public static partial class L
{
    private static void AddEn3(Dictionary<string, string> d)
    {
        // 外观
        d["背景（背景色 / 渐变，留空 = 透明）"] = "Background (color / gradient, empty = transparent)";
        d["例如：#eef8ff 或 linear-gradient(135deg,#4fb8dc,#6f8cff)"] = "e.g. #eef8ff or linear-gradient(135deg,#4fb8dc,#6f8cff)";
        d["圆角大小"] = "Corner Radius"; d["卡片圆角"] = "Card Corner Radius"; d["内边距"] = "Padding";
        d["仅当区块设置了背景、边框或阴影时圆角才会显示"] = "Radius is shown only when this block has a background, border or shadow";
        d["上外边距"] = "Margin Top"; d["下外边距"] = "Margin Bottom"; d["上间距"] = "Top Spacing"; d["下间距"] = "Bottom Spacing";
        d["最大宽度（0 = 跟随页面容器；也可在预览里拖动左右边 / 右下角缩放）"] = "Max Width (0 = follow page container; also drag edges / corner in preview)";
        d["最小高度（0 = 随内容自适应；也可在预览里拖动底边 / 右下角缩放）"] = "Min Height (0 = fit content; also drag the bottom edge / corner in preview)";
        d["添加柔和阴影"] = "Add Soft Shadow";
        d["边框样式"] = "Border Style"; d["边框粗细"] = "Border Width"; d["边框颜色"] = "Border Color";
        d["无边框"] = "None"; d["双线"] = "Double";
        d["按钮颜色（背景色 / 渐变，留空 = 使用按钮风格默认）"] = "Button Color (color / gradient, empty = style default)";
        d["例如：#ff6fa5 或 linear-gradient(135deg,#35b7d8,#6b90f8)"] = "e.g. #ff6fa5 or linear-gradient(135deg,#35b7d8,#6b90f8)";
        d["按钮宽度（0 = 随文字自适应；也可直接在预览里拖动按钮边线）"] = "Button Width (0 = auto; also drag the button edge in preview)";
        d["按钮高度（0 = 随内容自适应；也可直接在预览里拖动按钮底边）"] = "Button Height (0 = auto; also drag the button bottom edge in preview)";
        d["按钮内边距"] = "Button Padding"; d["按钮圆角"] = "Button Corner Radius";

        // CSS代码标签
        d["当前区块 CSS（直接修改，自动同步到外观与基础设置）"] = "Current Block CSS (edit directly; syncs to Appearance & Basic settings)";
        d["支持 CSS 语法高亮、补全（Ctrl+空格）与查找（Ctrl+F）；修改背景、圆角、边距、边框、字号、颜色、按钮宽高等会自动同步回「外观」与基础设置"] =
            "CSS syntax highlighting, completion (Ctrl+Space) and search (Ctrl+F); edits to background, radius, spacing, border, font size, color, button size, etc. sync back to Appearance and Basic settings.";
        d["自定义 CSS 类名（customClass）"] = "Custom CSS Class (customClass)";
        d["会加到该区块的 <section class=\"…\"> 上，配合站点设置里的自定义 CSS 实现更多效果"] = "Added to this block's <section class=\"…\">; combine with custom CSS in Site Settings for more effects.";

        // 站点设置
        d["站点标题"] = "Site Title"; d["显示在浏览器标签页和顶部导航"] = "Shown in browser tabs and top navigation";
        d["站点描述（可选）"] = "Site Description (optional)";
        d["页脚文字"] = "Footer Text"; d["支持 {year} 和 {siteTitle} 占位符"] = "Supports {year} and {siteTitle} placeholders";
        d["页头页脚"] = "Header & Footer";
        d["显示顶部导航（站点栏）"] = "Show top navigation (site bar)";
        d["显示页脚"] = "Show footer";
        d["空白模板默认关闭这两项：之后添加组件也不会突然冒出导航和页脚；想要的话在这里打开即可。"] = "Blank templates start with these off: adding blocks will not suddenly show a nav bar or footer. Turn them on here if you want them.";
        d["主题预设"] = "Theme Presets"; d["自定义配色"] = "Custom Colors";
        d["主色"] = "Primary"; d["强调色"] = "Accent"; d["页面背景"] = "Page Background";
        d["卡片表面"] = "Card Surface"; d["正文文字"] = "Body Text"; d["次要文字"] = "Muted Text";
        d["字体与动效"] = "Font & Effects";
        d["字体风格"] = "Font Style";
        d["圆润可爱（默认）"] = "Rounded & Cute (default)"; d["现代简洁"] = "Modern Clean"; d["优雅衬线"] = "Elegant Serif"; d["手写风格"] = "Handwriting";
        d["装饰动效"] = "Decorative Effects";
        d["🌸 花瓣飘落"] = "🌸 Falling Petals"; d["✨ 星光闪烁"] = "✨ Twinkling Stars"; d["⬜ 无动效（纯静态，最干净）"] = "⬜ No effects (static, cleanest)";
        d["选「无动效」时不渲染光斑、花瓣与入场动画，背景保持纯色"] = "With “No effects”, glow layers, petals and reveal animations are disabled for a clean background.";
        d["高级 · 极致自由度"] = "Advanced · Full Freedom";
        d["自定义 CSS（追加到每个页面）"] = "Custom CSS (appended to every page)";
        d["自定义 JS（追加到每个页面末尾）"] = "Custom JS (appended to every page)";
        d["直接写 CSS：可以覆盖任何样式，做老式 / 像素风 / 现代玻璃拟态 / 动画等。支持语法高亮与补全（Ctrl+空格）、Ctrl+F 查找。"] = "Write CSS directly: override anything, retro / pixel / glassmorphism / animations. Supports highlighting, completion (Ctrl+Space) and Ctrl+F.";
        d["直接写 JavaScript：点击特效、打字机、时钟、雪花、彩蛋都可以。留空则不输出。支持代码补全。"] = "Write JavaScript directly: click effects, typewriter, clocks, snow, easter eggs. Empty = not output. Supports code completion.";
        d["每个区块还支持「外观」（按区块类型适配的背景 / 圆角 / 内边距 / 边框 / 阴影）与「CSS代码」（直接编辑当前区块 CSS / customClass），配合这里的 CSS / JS 与「自定义HTML」区块可实现各种效果。"] =
            "Each block also supports “Appearance” (type-aware background / radius / padding / border / shadow) and “CSS Code” (edit this block's CSS / customClass). Combine with custom CSS / JS and the Custom HTML block for unlimited effects.";
    }
}
