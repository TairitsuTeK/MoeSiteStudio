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
    }
}
