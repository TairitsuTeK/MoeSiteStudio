//! 项目校验：区分「错误」（阻止保存 / 导出）与「提示」（不阻止，但提醒用户完善）。

use crate::models::*;
use std::collections::HashSet;
use std::path::Path;

/// 页面别名中保留给站点固定文件的名字（非首页不可使用）。
pub const RESERVED_SLUGS: [&str; 4] = ["assets", "style.css", "site.js", "favicon.svg"];
pub const VALID_ALIGNS: [&str; 3] = ["left", "center", "right"];
pub const VALID_DECORATIONS: [&str; 3] = ["petals", "stars", "none"];
pub const VALID_FONTS: [&str; 4] = ["rounded", "modern", "serif", "hand"];
pub const VALID_IMAGE_EXTS: [&str; 9] = [
    "png", "jpg", "jpeg", "webp", "gif", "svg", "ico", "avif", "bmp",
];

// ---------------------------------------------------------------------------
// 基础判断
// ---------------------------------------------------------------------------

/// 是否为合法的十六进制颜色（#rgb / #rgba / #rrggbb / #rrggbbaa）。
pub fn is_hex_color(value: &str) -> bool {
    let Some(hex) = value.trim().strip_prefix('#') else {
        return false;
    };
    matches!(hex.len(), 3 | 4 | 6 | 8) && hex.chars().all(|c| c.is_ascii_hexdigit())
}

/// 是否是不含危险协议的链接（导出时仍会再次过滤）。
pub fn is_safe_href(href: &str) -> bool {
    let compact: String = href
        .chars()
        .filter(|c| !c.is_whitespace() && !c.is_control())
        .collect::<String>()
        .to_ascii_lowercase();
    !(compact.starts_with("javascript:")
        || compact.starts_with("vbscript:")
        || compact.starts_with("data:"))
}

/// 是否是安全的 `assets/` 内的文件名（不允许子目录与路径穿越）。
pub fn is_safe_asset_name(name: &str) -> bool {
    if name.is_empty() || name.len() > 200 || name.starts_with('.') || name.contains("..") {
        return false;
    }
    !name
        .chars()
        .any(|c| c == '/' || c == '\\' || c == ':' || c == '\0' || c.is_control())
}

/// 页面别名：小写字母 / 数字 / 连字符，以字母或数字开头。
pub fn is_valid_slug(slug: &str) -> bool {
    if slug.is_empty() || slug.len() > 40 {
        return false;
    }
    let mut chars = slug.chars();
    match chars.next() {
        Some(c) if c.is_ascii_lowercase() || c.is_ascii_digit() => {}
        _ => return false,
    }
    slug.chars()
        .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == '-')
}

/// 标题锚点：字母开头，只含字母 / 数字 / - / _。
pub fn is_valid_anchor(anchor: &str) -> bool {
    if anchor.is_empty() || anchor.len() > 40 {
        return false;
    }
    let mut chars = anchor.chars();
    match chars.next() {
        Some(c) if c.is_ascii_alphabetic() => {}
        _ => return false,
    }
    anchor
        .chars()
        .all(|c| c.is_ascii_alphanumeric() || c == '-' || c == '_')
}

// ---------------------------------------------------------------------------
// 对外入口
// ---------------------------------------------------------------------------

/// 仅根据项目数据本身校验。
pub fn validate(project: &Project) -> ValidationReport {
    validate_with_dir(project, None)
}

/// 校验项目；传入 `project_dir` 时会额外检查 `assets/` 里的图片文件是否存在。
pub fn validate_with_dir(project: &Project, project_dir: Option<&Path>) -> ValidationReport {
    let mut errors: Vec<ValidationIssue> = Vec::new();
    let mut warnings: Vec<ValidationIssue> = Vec::new();

    if project.format_version != FORMAT_VERSION {
        errors.push(ValidationIssue::new(
            "formatVersion",
            format!(
                "不支持的项目格式版本 {}（当前支持 {}）",
                project.format_version, FORMAT_VERSION
            ),
        ));
    }
    if project.name.trim().is_empty() {
        errors.push(ValidationIssue::new("name", "项目名称不能为空"));
    }

    validate_settings(project, &mut errors, &mut warnings);
    validate_pages(project, project_dir, &mut errors, &mut warnings);

    ValidationReport { errors, warnings }
}

// ---------------------------------------------------------------------------
// 站点设置
// ---------------------------------------------------------------------------

fn validate_settings(
    project: &Project,
    _errors: &mut Vec<ValidationIssue>,
    warnings: &mut Vec<ValidationIssue>,
) {
    let settings = &project.settings;
    if settings.site_title.trim().is_empty() {
        warnings.push(ValidationIssue::new(
            "settings.siteTitle",
            "站点标题为空，导出的网站会改用项目名称作为标题",
        ));
    }

    let theme = &settings.theme;
    let colors = [
        ("主色", "primary", &theme.primary),
        ("辅助色", "accent", &theme.accent),
        ("页面背景色", "background", &theme.background),
        ("卡片底色", "surface", &theme.surface),
        ("正文颜色", "text", &theme.text),
        ("次要文字颜色", "muted", &theme.muted),
    ];
    for (label, key, value) in colors {
        if !is_hex_color(value) {
            warnings.push(ValidationIssue::new(
                format!("settings.theme.{key}"),
                format!("主题的{label}「{value}」不是有效的十六进制颜色，将使用默认颜色"),
            ));
        }
    }

    if !VALID_FONTS.contains(&theme.font.as_str()) {
        warnings.push(ValidationIssue::new(
            "settings.theme.font",
            "字体设置无效，将使用默认字体",
        ));
    }
    if !VALID_DECORATIONS.contains(&settings.decorations.as_str()) {
        warnings.push(ValidationIssue::new(
            "settings.decorations",
            "装饰动效设置无效，将使用飘落花瓣",
        ));
    }
}

// ---------------------------------------------------------------------------
// 页面与区块
// ---------------------------------------------------------------------------

fn validate_pages(
    project: &Project,
    project_dir: Option<&Path>,
    errors: &mut Vec<ValidationIssue>,
    warnings: &mut Vec<ValidationIssue>,
) {
    if project.pages.is_empty() {
        errors.push(ValidationIssue::new("pages", "项目至少需要一个页面（首页）"));
        return;
    }

    let mut seen_page_ids: HashSet<String> = HashSet::new();
    let mut seen_slugs: HashSet<String> = HashSet::new();
    let mut home_count = 0usize;

    for (pi, page) in project.pages.iter().enumerate() {
        let base = format!("pages[{pi}]");

        if page.is_home {
            home_count += 1;
        }

        if page.id.trim().is_empty() {
            errors.push(ValidationIssue::new(format!("{base}.id"), "页面缺少 id"));
        } else if !seen_page_ids.insert(page.id.clone()) {
            errors.push(ValidationIssue::new(
                format!("{base}.id"),
                format!("页面 id「{}」重复了", page.id),
            ));
        }

        if page.title.trim().is_empty() {
            warnings.push(ValidationIssue::new(
                format!("{base}.title"),
                format!("第 {} 个页面的标题为空", pi + 1),
            ));
        }

        let slug = page.slug.trim();
        if page.is_home {
            if slug != "index" {
                errors.push(ValidationIssue::new(
                    format!("{base}.slug"),
                    "首页的别名必须是 index",
                ));
            }
        } else if !is_valid_slug(slug) {
            errors.push(ValidationIssue::new(
                format!("{base}.slug"),
                format!(
                    "页面「{}」的别名「{slug}」不合法：只能使用小写字母、数字和连字符",
                    page.title
                ),
            ));
        } else if slug == "index" || RESERVED_SLUGS.contains(&slug) {
            errors.push(ValidationIssue::new(
                format!("{base}.slug"),
                format!("页面别名「{slug}」是系统保留名称，请换一个"),
            ));
        }
        if !slug.is_empty() && !seen_slugs.insert(slug.to_string()) {
            errors.push(ValidationIssue::new(
                format!("{base}.slug"),
                format!("页面别名「{slug}」重复了，每个页面需要唯一的别名"),
            ));
        }

        if page.blocks.is_empty() {
            warnings.push(ValidationIssue::new(
                format!("{base}.blocks"),
                format!("页面「{}」还没有任何区块", page.title),
            ));
        }

        let mut seen_block_ids: HashSet<String> = HashSet::new();
        for (bi, block) in page.blocks.iter().enumerate() {
            let bpath = format!("{base}.blocks[{bi}]");
            if block.id.trim().is_empty() {
                errors.push(ValidationIssue::new(format!("{bpath}.id"), "区块缺少 id"));
            } else if !seen_block_ids.insert(block.id.clone()) {
                errors.push(ValidationIssue::new(
                    format!("{bpath}.id"),
                    format!("区块 id「{}」重复了", block.id),
                ));
            }
            validate_block(block, &bpath, page, project, project_dir, errors, warnings);
        }
    }

    if home_count == 0 {
        errors.push(ValidationIssue::new(
            "pages",
            "项目里必须有一个首页（isHome = true）",
        ));
    } else if home_count > 1 {
        errors.push(ValidationIssue::new("pages", "项目里只能有一个首页"));
    }
}

fn validate_block(
    block: &Block,
    path: &str,
    page: &Page,
    project: &Project,
    project_dir: Option<&Path>,
    errors: &mut Vec<ValidationIssue>,
    warnings: &mut Vec<ValidationIssue>,
) {
    let block_type = block.block_type.as_str();
    if !BLOCK_TYPES.contains(&block_type) {
        errors.push(ValidationIssue::on_block(
            path,
            format!("未知的区块类型「{block_type}」"),
            &page.id,
            &block.id,
        ));
        return;
    }

    let mut push_warn = |msg: String| {
        warnings.push(ValidationIssue::on_block(path, msg, &page.id, &block.id));
    };

    match block_type {
        "heading" => {
            if block.prop_str_or("text", "").trim().is_empty() {
                push_warn("标题区块还没有填写文字".into());
            }
            let level = block.prop_i64_or("level", 2);
            if !(1..=3).contains(&level) {
                push_warn("标题级别应为 1～3，将按 2 级标题显示".into());
            }
            check_choice(block, "align", "left", &VALID_ALIGNS, "对齐方式", &mut push_warn);
            check_optional_color(block, "color", &mut push_warn);
            let anchor = block.prop_str_or("anchor", "");
            if !anchor.trim().is_empty() && !is_valid_anchor(anchor.trim()) {
                push_warn(
                    "锚点名称只能由字母、数字、- 和 _ 组成，并且以字母开头（例如 works）".into(),
                );
            }
        }
        "paragraph" => {
            if block.prop_str_or("text", "").trim().is_empty() {
                push_warn("段落区块还没有填写文字".into());
            }
            let size = block.prop_str_or("size", "md");
            if !["sm", "md", "lg"].contains(&size.as_str()) {
                push_warn("字号设置无效，将使用「中」".into());
            }
            check_choice(block, "align", "left", &VALID_ALIGNS, "对齐方式", &mut push_warn);
            check_optional_color(block, "color", &mut push_warn);
        }
        "image" => {
            let src = block.prop_str_or("src", "");
            if src.trim().is_empty() {
                push_warn("图片区块还没有选择图片".into());
            } else {
                check_media_src(&src, "图片", project_dir, &mut push_warn);
            }
            let width = block.prop_str_or("width", "wide");
            if !["full", "wide", "medium", "small"].contains(&width.as_str()) {
                push_warn("图片宽度设置无效，将使用默认宽度".into());
            }
            check_choice(block, "align", "center", &VALID_ALIGNS, "对齐方式", &mut push_warn);
            let radius = block.prop_i64_or("radius", 18);
            if !(0..=64).contains(&radius) {
                push_warn("图片圆角应在 0～64 之间，将使用默认值".into());
            }
        }
        "button" => {
            if block.prop_str_or("label", "").trim().is_empty() {
                push_warn("按钮还没有填写文字".into());
            }
            let href = block.prop_str_or("href", "");
            check_link(&href, "按钮", project, &mut push_warn);
            let style = block.prop_str_or("style", "primary");
            if !["primary", "soft", "ghost"].contains(&style.as_str()) {
                push_warn("按钮样式设置无效，将使用主按钮样式".into());
            }
            check_choice(block, "align", "left", &VALID_ALIGNS, "对齐方式", &mut push_warn);
            let action = block.prop_str_or("action", "none");
            if !crate::models::BUTTON_ACTIONS.contains(&action.as_str()) {
                push_warn("按钮点击逻辑设置无效，将按普通按钮处理".into());
            }
            let anim = block.prop_str_or("anim", "none");
            if !crate::models::BUTTON_ANIMS.contains(&anim.as_str()) {
                push_warn("按钮点击动画设置无效，将不使用动画".into());
            }
            if matches!(action.as_str(), "scrollTo" | "toggleVisible")
                && block.prop_str_or("actionTarget", "").trim().is_empty()
            {
                push_warn("按钮选择了滚动到元素 / 显示隐藏元素，但还没有填写目标选择器".into());
            }
        }
        "card" => {
            let title = block.prop_str_or("title", "");
            let text = block.prop_str_or("text", "");
            if title.trim().is_empty() && text.trim().is_empty() {
                push_warn("卡片还没有填写标题和正文".into());
            }
            let image = block.prop_str_or("image", "");
            if !image.trim().is_empty() {
                check_media_src(&image, "卡片图片", project_dir, &mut push_warn);
            }
            let link_label = block.prop_str_or("linkLabel", "");
            let href = block.prop_str_or("href", "");
            if !link_label.trim().is_empty() && href.trim().is_empty() {
                push_warn("卡片填写了链接文字，但还没有设置链接地址".into());
            }
            if !href.trim().is_empty() {
                check_link(&href, "卡片链接", project, &mut push_warn);
            }
            let layout = block.prop_str_or("layout", "vertical");
            if !["vertical", "horizontal"].contains(&layout.as_str()) {
                push_warn("卡片布局设置无效，将使用上图下文".into());
            }
        }
        "divider" => {
            let style = block.prop_str_or("style", "solid");
            if !["solid", "dashed", "dotted", "gradient"].contains(&style.as_str()) {
                push_warn("分隔线样式设置无效，将使用实线".into());
            }
            let width = block.prop_str_or("width", "full");
            if !["full", "medium", "small"].contains(&width.as_str()) {
                push_warn("分隔线宽度设置无效，将使用全宽".into());
            }
            check_optional_color(block, "color", &mut push_warn);
        }
        "list" => {
            if block.prop_str_or("items", "").trim().is_empty() {
                push_warn("列表区块还没有填写内容（每行一项）".into());
            }
            check_optional_color(block, "color", &mut push_warn);
        }
        "quote" => {
            if block.prop_str_or("text", "").trim().is_empty() {
                push_warn("引用区块还没有填写文字".into());
            }
            check_optional_color(block, "color", &mut push_warn);
        }
        "code" => {
            if block.prop_str_or("code", "").trim().is_empty() {
                push_warn("代码块还没有填写代码".into());
            }
        }
        "video" => {
            let src = block.prop_str_or("src", "");
            if src.trim().is_empty() {
                push_warn("视频区块还没有填写视频地址".into());
            } else {
                check_media_src(&src, "视频", project_dir, &mut push_warn);
            }
        }
        "links" => {
            if block.prop_str_or("items", "").trim().is_empty() {
                push_warn("链接组还没有填写链接（每行：文字 | 链接）".into());
            }
        }
        "gallery" => {
            if block.prop_str_or("items", "").trim().is_empty() {
                push_warn("相册还没有添加图片（每行：图片地址 | 说明）".into());
            }
        }
        "spacer" => {
            let height = block.prop_i64_or("height", 48);
            if !(0..=400).contains(&height) {
                push_warn("间距高度应在 0～400 之间，将使用默认值".into());
            }
        }
        "colorblock" => {
            check_optional_color(block, "color", &mut push_warn);
            let height = block.prop_i64_or("height", 140);
            if !(20..=1200).contains(&height) {
                push_warn("纯色背景高度应在 20～1200 之间，将使用默认值".into());
            }
            let radius = block.prop_i64_or("radius", 18);
            if !(0..=64).contains(&radius) {
                push_warn("纯色背景圆角应在 0～64 之间，将使用默认值".into());
            }
        }
        "effect" => {
            let kind = block.prop_str_or("effect", "typewriter");
            if !crate::models::EFFECT_TYPES.contains(&kind.as_str()) {
                push_warn("未知的特效类型，将使用打字机文字效果".into());
            }
        }
        "html" => {
            if block.prop_str_or("html", "").trim().is_empty() {
                push_warn("自定义 HTML 区块还没有填写内容".into());
            }
        }
        _ => {}
    }
    let _ = errors;
}

// ---------------------------------------------------------------------------
// 区块内部检查
// ---------------------------------------------------------------------------

fn check_choice<F: FnMut(String)>(
    block: &Block,
    key: &str,
    default: &str,
    allowed: &[&str],
    label: &str,
    warn: &mut F,
) {
    let value = block.prop_str_or(key, default);
    if !allowed.contains(&value.as_str()) {
        warn(format!("{label}「{value}」无效，将使用默认值"));
    }
}

fn check_optional_color<F: FnMut(String)>(block: &Block, key: &str, warn: &mut F) {
    let value = block.prop_str_or(key, "");
    if !value.trim().is_empty() && !is_hex_color(&value) {
        warn(format!("颜色「{value}」不是有效的十六进制颜色，将使用主题颜色"));
    }
}

fn check_link<F: FnMut(String)>(href: &str, label: &str, project: &Project, warn: &mut F) {
    let h = href.trim();
    if h.is_empty() || h == "#" {
        warn(format!("{label}还没有设置链接地址"));
        return;
    }
    if !is_safe_href(h) {
        warn(format!("{label}使用了不支持的链接协议，导出时会被替换为 #"));
        return;
    }
    if let Some(slug) = h.strip_prefix("page:") {
        let slug = slug.trim();
        if !project.pages.iter().any(|p| p.slug == slug) {
            warn(format!("{label}指向的页面「{slug}」不存在"));
        }
    }
}

fn check_media_src<F: FnMut(String)>(
    src: &str,
    label: &str,
    project_dir: Option<&Path>,
    warn: &mut F,
) {
    let s = src.trim();
    let lower = s.to_ascii_lowercase();
    if lower.starts_with("http://") || lower.starts_with("https://") || lower.starts_with("data:image/")
    {
        return;
    }
    if !is_safe_href(s) {
        warn(format!("{label}地址使用了不支持的协议"));
        return;
    }
    if let Some(rest) = s.strip_prefix("assets/") {
        if !is_safe_asset_name(rest) {
            warn(format!("{label}路径「{s}」不合法"));
            return;
        }
        if let Some(dir) = project_dir {
            if !dir.join("assets").join(rest).is_file() {
                warn(format!("找不到{label}文件「{s}」，请重新选择图片"));
            }
        }
        return;
    }
    warn(format!(
        "{label}地址「{s}」不是站内 assets/ 路径，导出后可能无法显示"
    ));
}
