//! 内置模板：每个模板对应一份默认的 project.json 与若干内置图片素材。
//!
//! 模板文件位于 `core/templates/`，通过 `include_str!` / `include_bytes!` 编译进二进制，
//! 因此应用运行时不需要额外的资源目录。

use crate::error::{AppError, AppResult};
use crate::models::*;
use crate::project::{new_id, now_iso};

/// 模板自带的图片素材（会被复制到新项目的 assets/ 目录）。
pub struct TemplateAsset {
    pub name: &'static str,
    pub bytes: &'static [u8],
}

pub struct BuiltinTemplate {
    pub id: &'static str,
    pub name: &'static str,
    pub tagline: &'static str,
    pub description: &'static str,
    pub emoji: &'static str,
    /// 风格标签（展示在模板卡片上）
    pub vibe: &'static str,
    /// 默认 project.json 内容（id / 名称 / 时间在实例化时重新生成）
    pub json: &'static str,
    pub assets: &'static [TemplateAsset],
}

const SAKURA_ASSETS: &[TemplateAsset] = &[
    TemplateAsset {
        name: "sakura-avatar.svg",
        bytes: include_bytes!("../templates/assets/sakura-avatar.svg"),
    },
    TemplateAsset {
        name: "sakura-painting.svg",
        bytes: include_bytes!("../templates/assets/sakura-painting.svg"),
    },
    TemplateAsset {
        name: "sakura-game.svg",
        bytes: include_bytes!("../templates/assets/sakura-game.svg"),
    },
    TemplateAsset {
        name: "sakura-room.svg",
        bytes: include_bytes!("../templates/assets/sakura-room.svg"),
    },
];

const STARRY_ASSETS: &[TemplateAsset] = &[
    TemplateAsset {
        name: "starry-banner.svg",
        bytes: include_bytes!("../templates/assets/starry-banner.svg"),
    },
    TemplateAsset {
        name: "starry-work-moon.svg",
        bytes: include_bytes!("../templates/assets/starry-work-moon.svg"),
    },
    TemplateAsset {
        name: "starry-work-soda.svg",
        bytes: include_bytes!("../templates/assets/starry-work-soda.svg"),
    },
    TemplateAsset {
        name: "starry-work-star.svg",
        bytes: include_bytes!("../templates/assets/starry-work-star.svg"),
    },
];

const MINT_ASSETS: &[TemplateAsset] = &[
    TemplateAsset {
        name: "mint-banner.svg",
        bytes: include_bytes!("../templates/assets/mint-banner.svg"),
    },
    TemplateAsset {
        name: "mint-drink.svg",
        bytes: include_bytes!("../templates/assets/mint-drink.svg"),
    },
    TemplateAsset {
        name: "mint-lemon.svg",
        bytes: include_bytes!("../templates/assets/mint-lemon.svg"),
    },
];

/// 全部内置模板。
pub const TEMPLATES: &[BuiltinTemplate] = &[
    BuiltinTemplate {
        id: "sakura",
        name: "樱色个人主页",
        tagline: "甜甜的二次元自我介绍",
        description: "粉色樱花主题的个人主页，自带「关于我」第二页、头像、爱好卡片和渐变按钮，适合可爱的你。",
        emoji: "🌸",
        vibe: "樱粉 · 飘落花瓣",
        json: include_str!("../templates/sakura.json"),
        assets: SAKURA_ASSETS,
    },
    BuiltinTemplate {
        id: "starry",
        name: "星夜作品集",
        tagline: "把作品装进夜空里",
        description: "深蓝星夜主题的作品集，适合展示插画、海报和设计作品，自带星光闪烁动效与作品卡片。",
        emoji: "🌙",
        vibe: "星夜 · 闪烁星光",
        json: include_str!("../templates/starry.json"),
        assets: STARRY_ASSETS,
    },
    BuiltinTemplate {
        id: "mint",
        name: "薄荷小介绍",
        tagline: "清爽的一页式介绍页",
        description: "薄荷绿的一页式小介绍，适合小店、社团、活动或任何想快速介绍的事物，带菜单卡片和锚点导航。",
        emoji: "🍀",
        vibe: "薄荷 · 清爽一页",
        json: include_str!("../templates/mint.json"),
        assets: MINT_ASSETS,
    },
    BuiltinTemplate {
        id: "blank",
        name: "空白模板",
        tagline: "一张白纸，自由发挥",
        description: "只有一页纯白空白页的项目：没有任何装饰、页头页脚和预设区块，从零开始添加内容吧。",
        emoji: "📄",
        vibe: "纯白 · 从零开始",
        json: include_str!("../templates/blank.json"),
        assets: &[],
    },
];

/// 查找模板定义。
pub fn find(id: &str) -> Option<&'static BuiltinTemplate> {
    TEMPLATES.iter().find(|t| t.id == id)
}

fn parse_template(t: &BuiltinTemplate) -> AppResult<Project> {
    serde_json::from_str::<Project>(t.json)
        .map_err(|e| AppError::template(format!("内置模板「{}」数据损坏：{e}", t.id)))
}

/// 给前端展示的模板列表（含主题色和统计信息）。
pub fn list_templates() -> Vec<TemplateSummary> {
    TEMPLATES.iter().filter_map(|t| summary(t).ok()).collect()
}

fn summary(t: &BuiltinTemplate) -> AppResult<TemplateSummary> {
    let project = parse_template(t)?;
    let block_count: usize = project.pages.iter().map(|p| p.blocks.len()).sum();
    let highlights = vec![
        format!("{} 个页面", project.pages.len()),
        format!("{} 个区块", block_count),
        t.vibe.to_string(),
    ];
    Ok(TemplateSummary {
        id: t.id.to_string(),
        name: t.name.to_string(),
        tagline: t.tagline.to_string(),
        description: t.description.to_string(),
        mode: project.settings.theme.mode.clone(),
        theme: project.settings.theme.clone(),
        decorations: project.settings.decorations.clone(),
        page_count: project.pages.len(),
        block_count,
        emoji: t.emoji.to_string(),
        highlights,
    })
}

/// 根据模板生成一份全新的项目数据（重新生成全部 id 与时间戳）。
pub fn instantiate(
    template_id: &str,
    project_name: &str,
) -> AppResult<(Project, &'static [TemplateAsset])> {
    let t = find(template_id)
        .ok_or_else(|| AppError::template(format!("找不到模板「{template_id}」")))?;
    let mut project = parse_template(t)?;
    project.format_version = FORMAT_VERSION;
    project.id = new_id("prj");
    project.name = project_name.trim().to_string();
    let now = now_iso();
    project.created_at = now.clone();
    project.updated_at = now;
    for page in &mut project.pages {
        page.id = new_id("pg");
        for block in &mut page.blocks {
            block.id = new_id("blk");
        }
    }
    Ok((project, t.assets))
}
