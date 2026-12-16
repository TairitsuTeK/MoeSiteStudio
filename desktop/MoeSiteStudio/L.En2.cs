using System.Collections.Generic;

namespace MoeSiteStudio;

public static partial class L
{
    private static void AddEn2(Dictionary<string, string> d)
    {
        // 基础设置
        d["单击组件查看基础设置；双击组件打开详细设置标签页。"] = "Click a block to view basic settings; double-click a block to open its detail tabs.";
        d["对齐方式"] = "Alignment"; d["左对齐"] = "Left"; d["居中"] = "Center"; d["右对齐"] = "Right"; d["不对齐"] = "None";
        d["不对齐（可在预览中自由拖动）"] = "None (free drag in preview)";
        d["选择「不对齐」后，可在预览页直接拖动组件到任意位置"] = "Choose None to drag the block anywhere in the preview";
        d["已开启「不对齐」：直接在预览页按住组件拖动到任意位置即可"] = "Free mode on: drag this block anywhere in the preview";
        d["字体颜色"] = "Text Color"; d["留空 = 使用主题文字颜色"] = "Empty = theme text color";
        d["字体大小（0 = 默认大小）"] = "Font Size (0 = default)";
        d["标题文字"] = "Heading Text"; d["段落文字"] = "Paragraph Text"; d["标题级别"] = "Heading Level"; d["字号"] = "Text Size";
        d["图片说明（可选）"] = "Caption (optional)";
        d["按钮文字"] = "Button Label"; d["点击后跳转到"] = "Link Target"; d["按钮风格"] = "Button Style";
        d["主按钮"] = "Primary"; d["柔和"] = "Soft"; d["描边"] = "Outline";
        d["按钮颜色"] = "Button Color"; d["留空 = 使用按钮风格的默认颜色"] = "Empty = default style color";
        d["按钮宽度（0 = 随文字自适应）"] = "Button Width (0 = auto)"; d["按钮高度（0 = 随内容自适应）"] = "Button Height (0 = auto)";
        d["卡片标题"] = "Card Title"; d["卡片正文"] = "Card Text"; d["链接文字（可选）"] = "Link Label (optional)";
        d["线条样式"] = "Line Style"; d["实线"] = "Solid"; d["虚线"] = "Dashed"; d["点线"] = "Dotted"; d["渐变"] = "Gradient";
        d["长度"] = "Length"; d["短"] = "Short"; d["全宽"] = "Full";
        d["列表内容（每行一项）"] = "List Items (one per line)"; d["使用数字编号（有序列表）"] = "Numbered list (ordered)";
        d["引用文字"] = "Quote Text"; d["出处 / 作者（可选）"] = "Source / Author (optional)";
        d["语言"] = "Language";
        d["代码内容与代码补全请在「CSS代码 / 详细设置」标签页的代码编辑器里修改。"] = "Edit code and use code completion in the “CSS Code / Details” tabs.";
        d["视频地址"] = "Video URL"; d["视频说明（可选）"] = "Video Caption (optional)";
        d["assets/xxx.mp4 或 https://…mp4"] = "assets/xxx.mp4 or https://…mp4";
        d["每行一条：文字 | 链接"] = "One per line: Text | Link"; d["如：关于我 | page:about"] = "e.g. About | page:about";
        d["每行一张：图片地址 | 说明"] = "One per line: Image Path | Caption"; d["如：assets/sakura-painting.svg | 我的画"] = "e.g. assets/art.svg | My Art";
        d["空白高度"] = "Spacer Height";
        d["HTML 源码（支持代码补全 / 语法高亮）请在详细设置标签页的代码编辑器中修改（点击右上角「详细设置 ↗」）。"] = "Edit HTML source (with highlighting & completion) in the detail tabs — click “Details ↗” at the top right.";

        // 详细设置标签
        d["内容"] = "Content"; d["样式"] = "Style"; d["图片"] = "Image"; d["链接"] = "Link";
        d["HTML 源码"] = "HTML Source"; d["代码"] = "Code"; d["视频"] = "Video"; d["链接组"] = "Links";
        d["相册"] = "Gallery"; d["间距"] = "Spacer"; d["外观"] = "Appearance"; d["CSS代码"] = "CSS Code";
        d["修改实时生效 · 中键关闭标签页"] = "Changes apply live · Middle-click to close a tab";
        d["左键切换 · 中键关闭此标签页"] = "Click to switch · Middle-click to close";
        d["实时预览页面"] = "Live page preview";

        // 详细设置字段
        d["锚点名称（可选）"] = "Anchor (optional)";
        d["填写后可以用 #锚点 链接跳到这个标题，例如 about"] = "Allows linking to this heading with #anchor, e.g. about";
        d["大标题 H1"] = "Large H1"; d["中标题 H2"] = "Medium H2"; d["小标题 H3"] = "Small H3";
        d["文字颜色"] = "Text Color";
        d["替代文字 alt（无障碍 / 图片加载失败时显示）"] = "Alt Text (accessibility / fallback)";
        d["图片说明（显示在图片下方，可选）"] = "Image Caption (shown below image, optional)";
        d["显示宽度"] = "Display Width"; d["小图"] = "Small"; d["中图"] = "Medium"; d["宽图"] = "Wide"; d["铺满"] = "Full";
        d["圆角大小"] = "Corner Radius";
        d["在新标签页打开（外部链接）"] = "Open in new tab (external link)";
        d["渐变主按钮"] = "Gradient Primary"; d["柔和半透明"] = "Soft Translucent"; d["描边按钮"] = "Outline Button";
        d["卡片图片（可选）"] = "Card Image (optional)";
        d["链接文字（留空则不显示链接）"] = "Link Label (empty = hide link)"; d["链接地址"] = "Link URL";
        d["图文布局"] = "Card Layout"; d["上图下文"] = "Image on top"; d["左图右文"] = "Image on left";
        d["强调描边（看起来更醒目）"] = "Accent border (make it stand out)";
        d["渐变色带"] = "Gradient Bar"; d["线条颜色"] = "Line Color";
        d["原样输出到页面（不转义，支持任意 HTML / CSS / JS）"] = "Output raw HTML (supports arbitrary HTML / CSS / JS)";
        d["支持语法高亮与代码补全：Ctrl+空格 补全标签/属性，Ctrl+F 查找；<marquee>、<table>、<font>、<iframe>、<style>、<script> 都能直接写"] = "Syntax highlighting & completion (Ctrl+Space), Ctrl+F to find; <marquee>, <table>, <font>, <iframe>, <style>, <script> all work.";
        d["出处 / 作者（可选，显示为「— 出处」）"] = "Source / Author (optional, shown as “— Source”)";
        d["语言（仅用于标注，不执行）"] = "Language (label only, not executed)";
        d["代码内容（自动转义，以纯代码形式显示）"] = "Code Content (escaped, displayed as code)";
        d["支持语法高亮、行号、自动缩进、括号配对与代码补全（Ctrl+空格）；Ctrl+F 查找"] = "Syntax highlighting, line numbers, auto-indent, bracket pairing and code completion (Ctrl+Space); Ctrl+F to find.";
        d["视频地址（assets/xxx.mp4 或 https://…mp4）"] = "Video URL (assets/xxx.mp4 or https://…mp4)";
        d["支持浏览器原生播放的 mp4 / webm / ogg 视频"] = "Supports browser-native mp4 / webm / ogg video";
        d["封面图地址（可选）"] = "Poster URL (optional)";
        d["自动播放（静音）"] = "Autoplay (muted)"; d["循环播放"] = "Loop";
        d["每行一条：显示文字 | 链接地址"] = "One per line: Label | URL";
        d["例如：关于我 | page:about；也可以写外部网址 https://example.com；只写一行地址时会直接用地址作为文字"] = "e.g. About | page:about; external URLs like https://example.com also work; a bare URL is used as its own label.";
        d["每行一张：图片地址 | 说明（说明可省略）"] = "One per line: Image Path | Caption (caption optional)";
        d["例如：assets/sakura-painting.svg | 我的画；图片地址可以是 assets/ 下的图片或 https:// 图片地址"] = "e.g. assets/art.svg | My Art; image paths can be in assets/ or https:// URLs.";
        d["在相邻组件之间插入一段竖直留白"] = "Insert vertical space between neighboring blocks";

        // 按钮 JS 逻辑 / 纯色背景 / 效果库
        d["点击时执行的 JS 逻辑（可选）"] = "JavaScript on Click (optional)";
        d["例如：alert('你好！')；留空则只做普通链接跳转（详细设置 → JS 逻辑 提供代码高亮编辑器）"] = "e.g. alert('Hello!'); leave empty for a normal link (Details → JS Logic has a highlighted code editor)";
        d["JS 逻辑"] = "JS Logic";
        d["点击按钮时执行的 JavaScript（可选）"] = "JavaScript to Run on Click (optional)";
        d["例如：alert('你好！') 或 document.body.classList.toggle('party')；留空则只做普通链接跳转。当跳转地址为 # 或为空时会自动阻止页面跳回顶部。支持语法高亮与代码补全（Ctrl+空格）、Ctrl+F 查找"] =
            "e.g. alert('Hello!') or document.body.classList.toggle('party'); leave empty for a plain link. When the link is # or empty, page jump is prevented automatically. Supports highlighting, completion (Ctrl+Space) and Ctrl+F.";
        d["背景"] = "Background";
        d["背景颜色"] = "Background Color"; d["留空 = 默认浅水色 #a8e4f6"] = "Empty = default aqua #a8e4f6";
        d["背景高度"] = "Background Height"; d["背景圆角"] = "Background Corner Radius";
        d["效果"] = "Effect"; d["特效类型"] = "Effect Type";
        d["文字内容（文字类特效使用）"] = "Text (for text effects)";
        d["打字机文字 / 流光渐变文字 / 漂浮卡片会显示这里的文字；飘落花瓣 / 闪烁星光 / 鼠标光晕会忽略此项"] =
            "Shown by Typewriter / Gradient Text / Floating Card; ignored by Falling Petals / Twinkling Stars / Cursor Glow.";
        d["打字机 / 流光文字 / 漂浮卡片 会显示这里的文字；飘落花瓣 / 星光 / 鼠标光晕忽略此项"] =
            "Shown by Typewriter / Gradient Text / Floating Card; ignored by Falling Petals / Stars / Cursor Glow.";

        // 按钮点击交互（可视化逻辑 / 动画）与完全自定义 JS
        d["点击交互"] = "Click Interaction";
        d["点击逻辑（可视化选择，无需写代码）"] = "Click Action (visual, no code)";
        d["仅跳转 / 无动作"] = "Link only / No action";
        d["弹出提示"] = "Show Alert"; d["复制文字"] = "Copy Text";
        d["切换深浅色 / 夜间模式"] = "Toggle Dark Mode";
        d["回到页面顶部"] = "Scroll to Top"; d["滚动到指定元素"] = "Scroll to Element";
        d["显示 / 隐藏元素"] = "Show / Hide Element"; d["返回上一页"] = "Go Back"; d["切换全屏"] = "Toggle Fullscreen";
        d["选择后点击按钮会执行对应动作；选择「仅跳转 / 无动作」时保持普通链接跳转"] =
            "Clicking the button runs the chosen action; choose “Link only / No action” to keep normal link navigation.";
        d["提示文字 / 复制内容（弹出提示 / 复制文字使用）"] = "Message / Copy Text (for Alert / Copy)";
        d["例如：你好呀 ✨ 或 要复制的文字"] = "e.g. Hello! ✨ or the text to copy";
        d["目标选择器（滚动到元素 / 显示隐藏元素使用）"] = "Target Selector (for Scroll to / Show-Hide Element)";
        d["例如 #about、.card、#gallery；标题锚点可在该标题的「内容」标签里设置"] =
            "e.g. #about, .card, #gallery; heading anchors can be set in the heading's Content tab.";
        d["点击动画（无需写代码）"] = "Click Animation (no code)";
        d["点击按钮时播放的动画；粒子与波纹动画会自动生成元素"] = "Animation played on click; particle and ripple animations generate elements automatically.";
        d["动画 / 粒子颜色（可选，留空 = 主题色）"] = "Animation / Particle Color (optional, empty = theme color)";
        d["无动画"] = "No Animation"; d["弹跳"] = "Bounce"; d["抖动"] = "Shake"; d["脉冲放大"] = "Pulse";
        d["旋转"] = "Spin"; d["摇摆"] = "Swing"; d["波纹扩散"] = "Ripple";
        d["彩纸爆发"] = "Confetti Burst"; d["爱心飘散"] = "Floating Hearts"; d["星光闪烁"] = "Sparkling Stars";
        d["完全自定义 JS（高级，可选；填写后优先于上面的可视化设置）"] = "Full Custom JS (advanced, optional; overrides the visual settings above)";
        d["可视化设置已覆盖主流点击逻辑与动画；如果需要任意 JS（控制其它元素、读写数据、联动多个动作等），可在这里编写。填写后优先执行这里的代码，并覆盖上面的可视化逻辑 / 动画（留空则使用可视化设置）。支持语法高亮、代码补全（Ctrl+空格）和 Ctrl+F 查找；点击下面按钮可一键插入常用片段。"] =
            "Visual settings cover common click logic and animations. For arbitrary JS (control other elements, read/write data, chain actions), write it here. Non-empty code takes priority and overrides visual settings. Supports highlighting, completion (Ctrl+Space) and Ctrl+F; use the buttons below to insert common snippets.";
        d["常用自定义代码片段（点击插入到光标处）"] = "Common Custom Snippets (click to insert at caret)";
        d["＋ 弹窗"] = "+ Alert"; d["＋ 复制"] = "+ Copy"; d["＋ 夜间模式"] = "+ Dark Mode";
        d["＋ 平滑滚动"] = "+ Smooth Scroll"; d["＋ 显示 / 隐藏"] = "+ Show / Hide";
        d["＋ 当前时间"] = "+ Current Time"; d["＋ 返回顶部"] = "+ Scroll to Top";
        d["清空自定义代码"] = "Clear Custom Code";
        d["点击逻辑"] = "Click Action"; d["点击动画"] = "Click Animation";
        d["提示文字、目标选择器、动画颜色和完全自定义 JS 请在详细设置 →「点击交互」中设置。"] =
            "Set messages, target selectors, animation colors and full custom JS in Details → “Click Interaction”.";

        // 按钮点击交互：两大分类（点击逻辑 / 本体运动：颜色、大小、位置）与勾选展开详细设定
        d["点我"] = "Click";
        d["① 点击逻辑"] = "① Click Action";
        d["勾选一种点击逻辑（打勾后展开详细设定）；全部不勾选 = 仅普通链接跳转"] =
            "Tick one click action (details expand when ticked); tick none = plain link navigation only.";
        d["② 本体运动（颜色 / 大小 / 位置）"] = "② Button Motion (Color / Size / Position)";
        d["勾选按钮本体的运动效果（可同时勾选多种组合；打勾后展开详细设定）"] =
            "Tick one or more motions for the button itself (combine them freely; details expand when ticked).";
        d["▾ 点击逻辑详细设定"] = "▾ Click Action Details";
        d["▾ 本体运动详细设定"] = "▾ Button Motion Details";
        d["💬 弹出提示框"] = "💬 Show alert"; d["📋 已复制到剪贴板"] = "📋 Copied to clipboard";
        d["🌙 日间 ⇄ 夜间"] = "🌙 Day ⇄ Night"; d["⬆ 平滑回到顶部"] = "⬆ Scroll to top";
        d["🎯 滚动到目标位置"] = "🎯 Scroll to target"; d["👁 显示 ⇄ 隐藏"] = "👁 Show ⇄ Hide";
        d["↩ 返回上一页"] = "↩ Go back"; d["⛶ 进入 / 退出全屏"] = "⛶ Enter / exit fullscreen";
        d["🎨 按钮颜色闪烁"] = "🎨 Color flash"; d["⤢ 放大后回弹"] = "⤢ Scale & bounce back";
        d["↕ 弹跳 / 抖动 / 移动"] = "↕ Bounce / shake / move";
        d["提示文字"] = "Message Text"; d["要复制的文字"] = "Text to Copy";
        d["弹出提示框里显示的文字，例如：你好呀 ✨"] = "Text shown in the alert dialog, e.g. Hello! ✨";
        d["复制到剪贴板的内容；留空时复制按钮文字"] = "Text copied to the clipboard; empty = copy button label";
        d["滚动目标选择器"] = "Scroll Target Selector"; d["要显示 / 隐藏的元素选择器"] = "Show / Hide Element Selector";
        d["例如 #about、.card、#gallery；标题锚点可在标题详细设置的「内容」标签里填写"] =
            "e.g. #about, .card, #gallery; heading anchors can be set in the heading's Content tab.";
        d["点击按钮时在日间 / 夜间配色之间切换，无需额外设置。"] = "Toggles day / night colors on click. No extra settings needed.";
        d["点击按钮平滑滚动到页面顶部，无需额外设置。"] = "Smoothly scrolls to the top on click. No extra settings needed.";
        d["点击按钮返回上一页（浏览器历史），无需额外设置。"] = "Goes back in browser history on click. No extra settings needed.";
        d["点击按钮切换浏览器全屏，无需额外设置。"] = "Toggles browser fullscreen on click. No extra settings needed.";
        d["颜色变化 · 目标颜色"] = "Color Change · Target Color";
        d["点击时按钮表面闪烁到该颜色，再恢复原样"] = "The button surface flashes to this color on click, then restores.";
        d["颜色变化 · 闪烁时长"] = "Color Change · Flash Duration";
        d["大小变化 · 放大倍数（%）"] = "Size Change · Scale (%)";
        d["大小变化 · 持续时间"] = "Size Change · Duration";
        d["位置变化 · 运动方式"] = "Position Change · Motion Type";
        d["上下弹跳"] = "Bounce vertically"; d["左右抖动"] = "Shake horizontally";
        d["向上轻跳"] = "Hop up"; d["向下轻沉"] = "Dip down";
        d["向左轻移"] = "Shift left"; d["向右轻移"] = "Shift right";
        d["位置变化 · 运动幅度"] = "Position Change · Distance";
        d["位置变化 · 持续时间"] = "Position Change · Duration";
        d["本体运动（颜色 / 大小 / 位置）、点击逻辑详细设定和完全自定义 JS 请在详细设置 →「点击交互」中勾选并设置。"] =
            "Tick Button Motion (Color / Size / Position), click action details and full custom JS in Details → “Click Interaction”.";

        // 萌站积木（组件积木逻辑编辑器）
        d["积木逻辑"] = "Block Logic"; d["可视化交互"] = "Visual Interaction";
        d["萌站积木 · 可视化 JS 逻辑"] = "Moe Blocks · Visual JS Logic";
        d["萌站积木 · 拖拽式可视化交互"] = "Moe Blocks · Drag-and-Drop Visual Interactions";
        d["画布（Ctrl+滚轮缩放）"] = "Canvas (Ctrl+Wheel to zoom)"; d["重置"] = "Reset";
        d["当这个组件"] = "When this component"; d["被点击"] = "is clicked";
        d["页面加载完成"] = "page loaded"; d["滚动到可见"] = "scrolled into view";
        d["时执行："] = "do:";
        d["查看生成的 JS（随组件一起导出）"] = "View generated JS (exported with the component)";
        d["⚡ 动作"] = "⚡ Actions"; d["🧩 元素"] = "🧩 Elements"; d["💫 运动"] = "💫 Motion";
        d["✨ 特效"] = "✨ Effects"; d["🔁 控制"] = "🔁 Control";
        d["弹出提示"] = "Show Alert"; d["复制文字"] = "Copy Text"; d["切换夜间模式"] = "Toggle Dark Mode";
        d["回到页面顶部"] = "Scroll to Top"; d["跳转页面 / 网址"] = "Go to Page / URL";
        d["返回上一页"] = "Go Back"; d["切换全屏"] = "Toggle Fullscreen";
        d["滚动到元素"] = "Scroll to Element"; d["显示 / 隐藏元素"] = "Show / Hide Element";
        d["设置元素文字"] = "Set Element Text"; d["切换样式类"] = "Toggle CSS Class";
        d["颜色闪烁"] = "Color Flash"; d["放大回弹"] = "Scale Bounce"; d["位移运动"] = "Move";
        d["彩纸爆发"] = "Confetti Burst"; d["爱心飘散"] = "Floating Hearts"; d["星光闪烁"] = "Sparkling Stars";
        d["等待 N 秒"] = "Wait N Seconds"; d["重复 N 次"] = "Repeat N Times";
    }
}
