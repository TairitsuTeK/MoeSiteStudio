//! 项目数据模型：与 `project.json` 一一对应。
//!
//! 约定：JSON 字段一律使用 camelCase（`#[serde(rename_all = "camelCase")]`），
//! 区块使用 `{ "id", "type", "props" }` 结构，`props` 的具体字段由区块类型决定。

use serde::{Deserialize, Serialize};
use serde_json::Value;

/// 当前 `project.json` 的格式版本。
pub const FORMAT_VERSION: u32 = 1;

/// 支持的全部区块类型（含高自由度的 html 区块与扩展区块）。
pub const BLOCK_TYPES: [&str; 16] = [
    "heading",
    "paragraph",
    "image",
    "button",
    "card",
    "divider",
    "list",
    "quote",
    "code",
    "video",
    "links",
    "gallery",
    "spacer",
    "colorblock",
    "effect",
    "html",
];

/// 效果库内置特效类型（含用户自定义积木特效 preset 的 custom 类型）。
pub const EFFECT_TYPES: [&str; 7] = [
    "typewriter",
    "gradienttext",
    "floatcard",
    "petals",
    "stars",
    "cursor-glow",
    "custom",
];

/// 按钮可视化「点击逻辑」类型（无需写代码）。
pub const BUTTON_ACTIONS: [&str; 9] = [
    "none",
    "alert",
    "copy",
    "toggleTheme",
    "scrollTop",
    "scrollTo",
    "toggleVisible",
    "back",
    "fullscreen",
];

/// 按钮可视化「点击动画」类型（无需写代码）。
pub const BUTTON_ANIMS: [&str; 10] = [
    "none",
    "bounce",
    "shake",
    "pulse",
    "spin",
    "swing",
    "ripple",
    "confetti",
    "hearts",
    "stars",
];

/// 默认主题色（水色系），与前端预设 THEME_PRESETS[0] 保持一致。
pub const DEFAULT_PRIMARY: &str = "#4fb8dc";
pub const DEFAULT_ACCENT: &str = "#6f8cff";
pub const DEFAULT_BACKGROUND: &str = "#f2fbfe";
pub const DEFAULT_SURFACE: &str = "#ffffff";
pub const DEFAULT_TEXT: &str = "#1f4252";
pub const DEFAULT_MUTED: &str = "#6c93a4";
pub const DEFAULT_FONT: &str = "rounded";
pub const DEFAULT_MODE: &str = "light";
pub const DEFAULT_DECORATIONS: &str = "petals";
pub const DEFAULT_FOOTER_TEXT: &str = "© {year} {siteTitle} · 用 ♡ 制作";

// ---------------------------------------------------------------------------
// 项目 / 设置 / 页面 / 区块
// ---------------------------------------------------------------------------

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct Project {
    pub format_version: u32,
    #[serde(default)]
    pub id: String,
    #[serde(default)]
    pub name: String,
    #[serde(default)]
    pub created_at: String,
    #[serde(default)]
    pub updated_at: String,
    #[serde(default)]
    pub settings: SiteSettings,
    #[serde(default)]
    pub pages: Vec<Page>,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct SiteSettings {
    #[serde(default = "default_site_title")]
    pub site_title: String,
    #[serde(default)]
    pub site_description: String,
    #[serde(default = "default_footer_text")]
    pub footer_text: String,
    #[serde(default)]
    pub theme: Theme,
    #[serde(default = "default_decorations")]
    pub decorations: String,
    /// 是否显示顶部导航（空白模板默认关闭，可在站点设置里打开）
    #[serde(default = "default_true")]
    pub show_header: bool,
    /// 是否显示页脚（空白模板默认关闭）
    #[serde(default = "default_true")]
    pub show_footer: bool,
    /// 自定义 CSS：原样追加到导出页面的 <style> 中（高自由度）
    #[serde(default)]
    pub custom_css: String,
    /// 自定义 JS：原样追加到导出页面末尾的 <script> 中（高自由度）
    #[serde(default)]
    pub custom_js: String,
}

impl Default for SiteSettings {
    fn default() -> Self {
        Self {
            site_title: default_site_title(),
            site_description: String::new(),
            footer_text: default_footer_text(),
            theme: Theme::default(),
            decorations: default_decorations(),
            show_header: true,
            show_footer: true,
            custom_css: String::new(),
            custom_js: String::new(),
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct Theme {
    /// 配色预设标识（仅用于界面展示，真正生效的是下面这些颜色值）
    #[serde(default = "default_preset")]
    pub preset: String,
    /// "light" 或 "dark"
    #[serde(default = "default_mode")]
    pub mode: String,
    #[serde(default = "default_primary")]
    pub primary: String,
    #[serde(default = "default_accent")]
    pub accent: String,
    #[serde(default = "default_background")]
    pub background: String,
    #[serde(default = "default_surface")]
    pub surface: String,
    #[serde(default = "default_text")]
    pub text: String,
    #[serde(default = "default_muted")]
    pub muted: String,
    /// 字体：rounded / modern / serif / hand
    #[serde(default = "default_font")]
    pub font: String,
}

impl Default for Theme {
    fn default() -> Self {
        Self {
            preset: default_preset(),
            mode: default_mode(),
            primary: default_primary(),
            accent: default_accent(),
            background: default_background(),
            surface: default_surface(),
            text: default_text(),
            muted: default_muted(),
            font: default_font(),
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct Page {
    pub id: String,
    #[serde(default)]
    pub title: String,
    /// 页面别名：首页固定为 `index`，其它页面为 `page-N` 形式，决定导出文件名
    #[serde(default)]
    pub slug: String,
    #[serde(default)]
    pub is_home: bool,
    #[serde(default)]
    pub blocks: Vec<Block>,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
pub struct Block {
    pub id: String,
    #[serde(rename = "type")]
    pub block_type: String,
    #[serde(default)]
    pub props: Value,
}

impl Block {
    pub fn prop(&self, key: &str) -> Option<&Value> {
        self.props.as_object().and_then(|map| map.get(key))
    }

    pub fn prop_str(&self, key: &str) -> Option<String> {
        match self.prop(key) {
            Some(Value::String(s)) => Some(s.clone()),
            Some(Value::Number(n)) => Some(n.to_string()),
            Some(Value::Bool(b)) => Some(b.to_string()),
            _ => None,
        }
    }

    pub fn prop_str_or(&self, key: &str, default: &str) -> String {
        self.prop_str(key).unwrap_or_else(|| default.to_string())
    }

    pub fn prop_bool_or(&self, key: &str, default: bool) -> bool {
        self.prop(key).and_then(Value::as_bool).unwrap_or(default)
    }

    pub fn prop_i64_or(&self, key: &str, default: i64) -> i64 {
        self.prop(key).and_then(Value::as_i64).unwrap_or(default)
    }
}

// ---------------------------------------------------------------------------
// 校验结果
// ---------------------------------------------------------------------------

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct ValidationIssue {
    /// 出问题的位置，例如 `pages[0].blocks[2]`
    pub path: String,
    pub message: String,
    #[serde(skip_serializing_if = "Option::is_none")]
    pub block_id: Option<String>,
    #[serde(skip_serializing_if = "Option::is_none")]
    pub page_id: Option<String>,
}

impl ValidationIssue {
    pub fn new(path: impl Into<String>, message: impl Into<String>) -> Self {
        Self {
            path: path.into(),
            message: message.into(),
            block_id: None,
            page_id: None,
        }
    }

    pub fn on_block(
        path: impl Into<String>,
        message: impl Into<String>,
        page_id: &str,
        block_id: &str,
    ) -> Self {
        Self {
            path: path.into(),
            message: message.into(),
            block_id: Some(block_id.to_string()),
            page_id: Some(page_id.to_string()),
        }
    }
}

#[derive(Debug, Clone, Default, Serialize, Deserialize, PartialEq)]
pub struct ValidationReport {
    pub errors: Vec<ValidationIssue>,
    pub warnings: Vec<ValidationIssue>,
}

impl ValidationReport {
    pub fn is_ok(&self) -> bool {
        self.errors.is_empty()
    }

    pub fn is_clean(&self) -> bool {
        self.errors.is_empty() && self.warnings.is_empty()
    }
}

// ---------------------------------------------------------------------------
// 命令返回值
// ---------------------------------------------------------------------------

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct TemplateSummary {
    pub id: String,
    pub name: String,
    pub tagline: String,
    pub description: String,
    pub mode: String,
    pub theme: Theme,
    pub decorations: String,
    pub page_count: usize,
    pub block_count: usize,
    pub emoji: String,
    pub highlights: Vec<String>,
}

/// 新建 / 打开项目后的返回：项目文件夹 + 项目内容
#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct ProjectHandle {
    pub dir: String,
    pub project: Project,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct SaveResult {
    pub updated_at: String,
    pub report: ValidationReport,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct ImportedAsset {
    /// 项目内相对路径，例如 `assets/avatar.png`
    pub path: String,
    pub name: String,
    pub size: u64,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct ExportedFile {
    pub path: String,
    pub bytes: u64,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct ExportResult {
    pub target_dir: String,
    pub index_html: String,
    pub files: Vec<ExportedFile>,
    pub total_bytes: u64,
    pub report: ValidationReport,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct PreviewInfo {
    pub base_url: String,
    pub revision: u64,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct PreviewUpdate {
    pub revision: u64,
    pub report: ValidationReport,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct RecentEntry {
    pub path: String,
    pub name: String,
    pub opened_at: String,
}

/// 最近项目 + 文件夹是否仍然存在
#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct RecentEntryView {
    pub path: String,
    pub name: String,
    pub opened_at: String,
    pub exists: bool,
}

// ---------------------------------------------------------------------------
// Serde 默认值
// ---------------------------------------------------------------------------

fn default_site_title() -> String {
    "我的小站".to_string()
}
fn default_true() -> bool {
    true
}
fn default_footer_text() -> String {
    DEFAULT_FOOTER_TEXT.to_string()
}
fn default_decorations() -> String {
    DEFAULT_DECORATIONS.to_string()
}
fn default_preset() -> String {
    "aqua".to_string()
}
fn default_mode() -> String {
    DEFAULT_MODE.to_string()
}
fn default_primary() -> String {
    DEFAULT_PRIMARY.to_string()
}
fn default_accent() -> String {
    DEFAULT_ACCENT.to_string()
}
fn default_background() -> String {
    DEFAULT_BACKGROUND.to_string()
}
fn default_surface() -> String {
    DEFAULT_SURFACE.to_string()
}
fn default_text() -> String {
    DEFAULT_TEXT.to_string()
}
fn default_muted() -> String {
    DEFAULT_MUTED.to_string()
}
fn default_font() -> String {
    DEFAULT_FONT.to_string()
}
