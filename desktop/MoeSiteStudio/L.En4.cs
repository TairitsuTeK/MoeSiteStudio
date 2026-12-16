using System.Collections.Generic;

namespace MoeSiteStudio;

public static partial class L
{
    private static void AddEn4(Dictionary<string, string> d)
    {
        // 预览 / 工作区
        d["正在准备预览…"] = "Preparing preview…";
        d["💡 单击文字直接修改 · 单击组件看右侧基础设置 · 双击组件打开详细设置 · 直接拖动预览里的组件可移动位置，拖左右边 / 底边 / 右下角可缩放 · 左侧组件可拖到结构列表或页面上"] =
            "💡 Click text to edit inline · Click a block for basic settings · Double-click for details · Drag blocks in preview to reorder, drag edges / corner to resize · Drag blocks from the library onto the structure list or page";
        d["♻ 正在同步…"] = "Syncing…";
        d["导出完成！"] = "Export complete!";

        // 对话框
        d["选择颜色"] = "Pick a Color";
        d["颜色预览"] = "Color Preview";
        d["十六进制颜色（#rrggbb）"] = "Hex Color (#rrggbb)";
        d["颜色格式不正确"] = "Invalid Color Format";
        d["请输入有效的十六进制颜色，例如 #4fb8dc 或 #fff"] = "Please enter a valid hex color, e.g. #4fb8dc or #fff";
        d["点击选择颜色"] = "Click to pick a color";
        d["留空 = 使用主题颜色"] = "Empty = use theme color";
        d["选择图片"] = "Choose Image";
        d["图片文件|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.svg;*.bmp;*.ico"] = "Image files|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.svg;*.bmp;*.ico";
        d["📁 从电脑导入图片"] = "📁 Import Image";
        d["清除"] = "Clear";
        d["（还没有图片）"] = "(No image yet)";
        d["图片预览不可用"] = "Image preview unavailable";
        d["图片路径：assets/图片名、站内路径，或 https:// 图片地址"] = "Image path: assets/name, site path, or https:// URL";
        d["站内页面：page:页面slug；锚点：#about；外部网址：https://…"] = "Site page: page:slug; anchor: #about; external URL: https://…";
        d["— 快捷选择链接 —"] = "— Quick link picker —";
        d["回到页面顶部 #"] = "Back to top #";
        d["外部网址 https://…"] = "External URL https://…";
        d["新建页面"] = "New Page"; d["页面标题（例如：关于我 / 我的作品）"] = "Page title (e.g. About / My Works)"; d["新页面"] = "New Page";
        d["重命名页面"] = "Rename Page"; d["新的页面标题"] = "New page title";
        d["删除页面"] = "Delete Page";
        d["打开项目"] = "Open Project";
        d["当前项目还有未保存的修改，要先保存再返回首页吗？\n\n是：保存并返回　否：不保存返回　取消：留在编辑器"] =
            "This project has unsaved changes. Save before returning to Home?\n\nYes: save & return   No: discard & return   Cancel: stay in editor";
        d["还有未保存的修改"] = "Unsaved Changes";
        d["当前项目还有未保存的修改，退出前要保存吗？"] = "This project has unsaved changes. Save before exiting?";
        d["当前项目还有未保存的修改，要先保存再返回首页吗？"] = "This project has unsaved changes. Save before returning home?";
        d["保存并退出"] = "Save & Exit"; d["直接退出"] = "Exit Without Saving"; d["继续编辑"] = "Keep Editing";
        d["保存并返回"] = "Save & Go Back"; d["不保存返回"] = "Go Back Without Saving";
        d["保存后可以随时继续编辑；不保存将丢失这次修改。"] = "You can continue editing after saving; discarding will lose these changes.";

        // 新建项目 / 导出对话框
        d["新建项目"] = "New Project"; d["项目名称"] = "Project Name"; d["保存位置"] = "Save Location";
        d["选择模板"] = "Choose Template"; d["✦ 创建项目"] = "✦ Create Project";
        d["导出网站"] = "Export Site"; d["导出到"] = "Export To";
        d["🚀 开始导出"] = "🚀 Start Export";
        d["📂 打开文件夹"] = "📂 Open Folder"; d["🌐 在浏览器中打开"] = "🌐 Open in Browser";
        d["导出完成"] = "Export Complete";
        d["导出文件列表"] = "Exported Files";
        d["只导出静态文件（HTML / CSS / JS / assets），可直接上传到任意静态托管或本地双击打开"] = "Exports static files only (HTML / CSS / JS / assets) — upload anywhere or open locally.";
        d["未命名页面"] = "Untitled Page"; d["未命名"] = "Untitled";
        d["标题"] = "Title"; d["说明"] = "Description";

        // 新建项目 / 导出细节
        d["起个名字、选个模板、挑个保存位置，就可以开始搭建了（所有文件都会保存在本地文件夹里）"] = "Name it, pick a template and choose a folder — everything is saved locally.";
        d["会作为项目文件夹名和默认站点标题；之后随时可以改"] = "Used as the project folder name and default site title; editable later.";
        d["选择起始模板"] = "Starting Template";
        d["会在该位置下新建一个以项目名命名的文件夹"] = "A new folder named after the project will be created here.";
        d["选择保存位置"] = "Choose Save Location";
        d["请先填写项目名称"] = "Please enter a project name";
        d["请选择保存位置"] = "Please choose a save location";
        d["创建失败："] = "Create failed: ";
        d["📦 导出静态网站"] = "📦 Export Static Site";
        d["导出的文件全部是本地静态网页，可以直接双击打开，也可以上传到任何静态托管空间。"] = "All exported files are local static web pages — open them directly or upload to any static host.";
        d["导出到文件夹"] = "Export Folder";
        d["目标文件夹里的同名文件会被覆盖（不会改动项目文件夹）"] = "Files with the same name in the target folder will be overwritten (project folder is untouched).";
        d["选择导出位置"] = "Choose Export Folder";
        d["请先选择导出文件夹"] = "Please choose an export folder first";
        d["输出目录："] = "Output folder: ";
        d["（有 {n} 条小提示，不影响使用）"] = " ({n} hints, safe to ignore)";
        d["导出失败："] = "Export failed: ";
        d["📁 从电脑导入图片"] = "📁 Import Image";

        // 模板
        d["樱色个人主页"] = "Sakura Homepage"; d["甜甜的二次元自我介绍"] = "A sweet anime-style introduction";
        d["粉色樱花主题的个人主页，自带「关于我」第二页、头像、爱好卡片和渐变按钮，适合可爱的你。"] = "A pink sakura personal homepage with an About page, avatar, hobby cards and gradient buttons — made for cute vibes.";
        d["樱粉 · 飘落花瓣"] = "Sakura pink · Falling petals";
        d["星夜作品集"] = "Starry Portfolio"; d["把作品装进夜空里"] = "Put your works into the night sky";
        d["深蓝星夜主题的作品集，适合展示插画、海报和设计作品，自带星光闪烁动效与作品卡片。"] = "A deep-blue starry portfolio for illustrations, posters and designs, with twinkling stars and work cards.";
        d["星夜 · 闪烁星光"] = "Starry night · Twinkling stars";
        d["薄荷小介绍"] = "Mint Intro"; d["清爽的一页式介绍页"] = "A fresh one-page introduction";
        d["薄荷绿的一页式小介绍，适合小店、社团、活动或任何想快速介绍的事物，带菜单卡片和锚点导航。"] = "A mint-green one-page intro for shops, clubs, events or anything quick to present, with menu cards and anchor navigation.";
        d["薄荷 · 清爽一页"] = "Mint · Fresh one-pager";
        d["空白模板"] = "Blank Template"; d["一张白纸，自由发挥"] = "A blank sheet, total freedom";
        d["只有一页纯白空白页的项目：没有任何装饰、页头页脚和预设区块，从零开始添加内容吧。"] = "A single pure-white empty page with no decorations, header/footer or preset blocks — start from zero.";
        d["纯白 · 从零开始"] = "Pure white · From scratch";
    }
}
