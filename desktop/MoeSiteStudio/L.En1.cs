using System.Collections.Generic;

namespace MoeSiteStudio;

public static partial class L
{
    private static void AddEn1(Dictionary<string, string> d)
    {
        d["取消"] = "Cancel"; d["确定"] = "OK"; d["默认"] = "Default"; d["关闭"] = "Close"; d["打开"] = "Open";
        d["更改…"] = "Change…"; d["保存并应用"] = "Save & Apply";
        d["最小化"] = "Minimize"; d["最大化 / 还原"] = "Maximize / Restore";
        d["萌站工坊 · 个人网站制造器"] = "MoeSite Studio · Personal Website Builder";
        d["萌站工坊"] = "MoeSite Studio";
        d["⚙ 设置"] = "⚙ Settings"; d["← 首页"] = "← Home"; d["＋ 页面"] = "+ Page";
        d["💾 保存"] = "💾 Save"; d["📦 导出网站"] = "📦 Export Site";
        d["🧩 组件"] = "🧩 Block"; d["⚙ 站点"] = "⚙ Site";
        d["🖥 桌面"] = "🖥 Desktop"; d["📱 手机"] = "📱 Mobile"; d["🖥 预览页"] = "🖥 Preview";
        d["详细设置 ↗"] = "Details ↗"; d["大"] = "Large"; d["小"] = "Small"; d["中"] = "Medium";
        d["特大"] = "Extra Large"; d["标准"] = "Standard"; d["纯文本"] = "Plain Text";

        d["本地 · 免登录 · 纯静态导出 · .NET 原生界面"] = "Local · No login · Static export · Native .NET";
        d["🌸 个人网站制造器 · MoeSite Builder"] = "🌸 Personal Website Maker · MoeSite Builder";
        d["不用写代码，"] = "No code needed,";
        d["把可爱的小站搭出来"] = "Build your cute little site";
        d["选一个模板（或从空白模板开始）→ 改改文字和图片 → 实时预览 → 导出成可以直接双击打开的静态网站。\n所有文件都保存在你自己的电脑里，不依赖任何云端服务。"] =
            "Pick a template (or start blank) → edit text & images → live preview → export a static site you can open by double-clicking.\nEverything stays on your own computer — no cloud services needed.";
        d["✦ 新建项目"] = "✦ New Project";
        d["📂 打开已有项目"] = "📂 Open Existing Project";
        d["✓ 图形化编辑，无需代码"] = "✓ Visual editing, no code";
        d["✓ 实时预览 = 最终导出效果"] = "✓ Live preview = exported result";
        d["✓ 本地保存，数据只在自己电脑上"] = "✓ Local storage, your data stays on your PC";
        d["✨ 从模板开始"] = "✨ Start from a Template";
        d["挑一个喜欢的风格，内容、配色和代码随时可以改"] = "Pick a style you like — content, colors and code are all editable";
        d["🕘 最近打开"] = "🕘 Recent Projects";
        d["继续上次没做完的小站（最多保留 10 个）"] = "Continue where you left off (up to 10)";
        d["空白画布"] = "Blank Canvas";
        d["✿  还没有打开过项目，点上面的「新建项目」开始吧～"] = "✿ No projects yet — click “New Project” above to start";
        d[" · 文件夹已不存在"] = " · Folder not found";
        d["✦ 用这个模板新建"] = "✦ Use This Template";
        d["从列表中移除"] = "Remove from list";
        d["选择项目文件夹（里面要有 project.json）"] = "Choose a project folder (must contain project.json)";
        d["编辑器设置：界面语言、颜色模式、界面字号、代码编辑器字号"] = "Editor settings: language, color mode, UI scale, code font size";

        d["编辑器设置"] = "Settings";
        d["编辑器设置（仅保存在本机，不影响导出网站）"] = "Editor Settings (stored locally, never written to exported sites)";
        d["调整界面字号 / 代码字号 / 语言会重新加载当前界面，但不会丢失未保存的修改。"] = "Changing UI scale, code font size or language reloads the editor, but unsaved edits are preserved.";
        d["界面语言"] = "Language";
        d["Switch between 简体中文 and English（界面会重新加载）"] = "Switch between 简体中文 and English. The UI reloads after applying.";
        d["颜色模式"] = "Color Mode";
        d["☀ 浅色模式"] = "☀ Light"; d["🌙 深色模式"] = "🌙 Dark";
        d["界面字号"] = "UI Scale";
        d["调整编辑器里文字与控件的整体大小"] = "Scale text and controls across the editor";
        d["代码编辑器字号"] = "Code Font Size";
        d["HTML / CSS / JavaScript 代码编辑器的字体大小"] = "Font size for the HTML / CSS / JavaScript code editor";

        d["📚 页面结构"] = "📚 Page Structure";
        d["🧩 组件库"] = "🧩 Block Library";
        d["单击添加 · 拖拽到结构或页面"] = "Click to add · Drag to structure or page";
        d["拖拽排序 · 双击详细设置"] = "Drag to reorder · Double-click for details";
        d["还没有区块\n点击左侧组件，或把组件拖到这里 ✨"] = "No blocks yet\nClick a block on the left, or drag one here ✨";
        d["上移"] = "Move Up"; d["下移"] = "Move Down"; d["复制一份"] = "Duplicate"; d["删除区块"] = "Delete Block";
        d["重命名当前页面"] = "Rename current page"; d["删除当前页面"] = "Delete current page";
        d["新建一个页面（会自动出现在顶部导航里）"] = "Add a page (it appears in the site navigation automatically)";
        d["项目名称"] = "Project name";
        d["编辑器设置：深浅色模式、界面字号、代码编辑器字号"] = "Editor settings: theme, UI scale, code font size";

        d["标题"] = "Heading"; d["段落"] = "Paragraph"; d["图片"] = "Image"; d["按钮"] = "Button"; d["卡片"] = "Card";
        d["分隔线"] = "Divider"; d["列表"] = "List"; d["引用"] = "Quote"; d["代码块"] = "Code Block";
        d["视频"] = "Video"; d["链接组"] = "Links"; d["相册"] = "Gallery"; d["间距"] = "Spacer"; d["纯色背景"] = "Solid Background"; d["自定义HTML"] = "Custom HTML";
        d["特效"] = "Effect"; d["页面特效"] = "Page effect"; d["一整块纯色背景"] = "A solid color block";
        d["✨ 效果库"] = "✨ Effect Library"; d["🧩 组件库"] = "🧩 Block Library";
        d["单击添加特效 · 拖拽到结构或页面"] = "Click to add an effect · Drag to structure or page";
        d["左键切换页面 · 右键重命名 / 删除"] = "Click to switch page · Right-click to rename / delete";
        d["✎ 重命名页面"] = "✎ Rename Page"; d["🗑 删除页面"] = "🗑 Delete Page";
        d["打字机文字"] = "Typewriter Text"; d["逐字打出的标题文字"] = "A title typed out character by character";
        d["流光渐变文字"] = "Flowing Gradient Text"; d["彩色流动的渐变文字"] = "Colorful animated gradient text";
        d["漂浮卡片"] = "Floating Card"; d["上下漂浮的小卡片"] = "A little card floating up and down";
        d["飘落花瓣"] = "Falling Petals"; d["全屏飘落的花瓣雨"] = "Full-screen falling petals";
        d["闪烁星光"] = "Twinkling Stars"; d["全屏闪烁的小星星"] = "Full-screen twinkling stars";
        d["鼠标光晕"] = "Cursor Glow"; d["跟随鼠标的柔和光晕"] = "A soft glow following the cursor";
        d["大标题 / 小标题"] = "Large / small heading"; d["一段文字"] = "A paragraph of text";
        d["展示一张图片"] = "Show an image"; d["带链接的按钮"] = "A button with a link";
        d["图文卡片"] = "Image + text card"; d["让内容分分区"] = "Split content into sections";
        d["无序 / 有序列表"] = "Bullet / numbered list"; d["引用一段话"] = "Quote a passage";
        d["展示代码片段"] = "Show a code snippet"; d["嵌入本地 / 网络视频"] = "Embed a local / web video";
        d["一排链接按钮"] = "A row of link pills"; d["图片网格"] = "Image grid";
        d["竖直留白"] = "Vertical space"; d["任意 HTML / CSS / JS 片段"] = "Arbitrary HTML / CSS / JS snippet";
    }
}
