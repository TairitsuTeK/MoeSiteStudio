//! 导出静态网站到指定文件夹。
//!
//! 导出产物（纯静态，可直接双击 index.html 在浏览器中打开）：
//! - `index.html` / `<slug>.html`
//! - `style.css` / `site.js` / `favicon.svg`
//! - `assets/`：仅包含被页面引用到的图片

use crate::error::{AppError, AppResult};
use crate::models::*;
use crate::render;
use crate::validate;
use std::collections::BTreeSet;
use std::fs;
use std::path::Path;

/// 收集所有页面引用到的站内图片（`assets/` 后面的文件名，去重排序）。
pub fn collect_referenced_assets(project: &Project) -> Vec<String> {
    let mut set: BTreeSet<String> = BTreeSet::new();
    for page in &project.pages {
        for block in &page.blocks {
            let src = match block.block_type.as_str() {
                "image" => Some(block.prop_str_or("src", "")),
                "card" => Some(block.prop_str_or("image", "")),
                _ => None,
            };
            if let Some(s) = src {
                if let Some(rest) = s.trim().strip_prefix("assets/") {
                    if !rest.is_empty() {
                        set.insert(rest.to_string());
                    }
                }
            }
        }
    }
    set.into_iter().collect()
}

/// 判断两个路径是否指向同一个文件夹。
fn same_path(a: &Path, b: &Path) -> bool {
    if let (Ok(ca), Ok(cb)) = (fs::canonicalize(a), fs::canonicalize(b)) {
        return ca == cb;
    }
    let normalize = |p: &Path| {
        p.to_string_lossy()
            .replace('/', std::path::MAIN_SEPARATOR_STR)
            .trim_end_matches(std::path::MAIN_SEPARATOR)
            .to_lowercase()
    };
    normalize(a) == normalize(b)
}

fn write_file(
    target_dir: &Path,
    files: &mut Vec<ExportedFile>,
    rel: &str,
    bytes: &[u8],
) -> AppResult<()> {
    let dest = target_dir.join(rel);
    if let Some(parent) = dest.parent() {
        fs::create_dir_all(parent)
            .map_err(|e| AppError::io(format!("无法创建文件夹 {}", parent.display()), e))?;
    }
    fs::write(&dest, bytes).map_err(|e| AppError::io(format!("无法写入 {rel}"), e))?;
    files.push(ExportedFile {
        path: rel.to_string(),
        bytes: bytes.len() as u64,
    });
    Ok(())
}

/// 把项目渲染并导出为纯静态网站。
pub fn export_project(
    project_dir: &Path,
    project: &Project,
    target_dir: &Path,
) -> AppResult<ExportResult> {
    if target_dir.as_os_str().is_empty() {
        return Err(AppError::invalid("请选择导出文件夹"));
    }

    let report = validate::validate_with_dir(project, Some(project_dir));
    if let Some(first) = report.errors.first() {
        return Err(AppError::validation(format!(
            "还有 {} 个问题需要修正，暂时无法导出：{}",
            report.errors.len(),
            first.message
        )));
    }
    if same_path(project_dir, target_dir) {
        return Err(AppError::invalid(
            "导出文件夹不能是项目文件夹本身，请换一个文件夹（默认是项目下的 export 文件夹）",
        ));
    }

    fs::create_dir_all(target_dir).map_err(|e| {
        AppError::io(
            format!("无法创建导出文件夹 {}", target_dir.display()),
            e,
        )
    })?;

    let mut files: Vec<ExportedFile> = Vec::new();
    let mut warnings = report.warnings.clone();

    // 1. 各页面的 HTML
    for page in &project.pages {
        let file = render::page_file_name(page);
        let html = render::render_page_html(project, page);
        write_file(target_dir, &mut files, &file, html.as_bytes())?;
    }

    // 2. 共享的样式 / 脚本 / 图标
    let css = render::render_css(project);
    write_file(target_dir, &mut files, "style.css", css.as_bytes())?;
    write_file(
        target_dir,
        &mut files,
        "site.js",
        render::render_site_js().as_bytes(),
    )?;
    let favicon = render::render_favicon(project);
    write_file(target_dir, &mut files, "favicon.svg", favicon.as_bytes())?;

    // 3. 复制被引用到的站内图片
    let assets_src = project_dir.join("assets");
    for name in collect_referenced_assets(project) {
        if !validate::is_safe_asset_name(&name) {
            warnings.push(ValidationIssue::new(
                "assets",
                format!("跳过了不合法的图片路径：assets/{name}"),
            ));
            continue;
        }
        let src = assets_src.join(&name);
        if !src.is_file() {
            warnings.push(ValidationIssue::new(
                "assets",
                format!("缺少图片文件 assets/{name}，已跳过"),
            ));
            continue;
        }
        let bytes = fs::read(&src)
            .map_err(|e| AppError::io(format!("无法读取图片 assets/{name}"), e))?;
        write_file(target_dir, &mut files, &format!("assets/{name}"), &bytes)?;
    }

    let total_bytes: u64 = files.iter().map(|f| f.bytes).sum();
    let index_html = target_dir.join("index.html");
    Ok(ExportResult {
        target_dir: target_dir.to_string_lossy().into_owned(),
        index_html: index_html.to_string_lossy().into_owned(),
        files,
        total_bytes,
        report: ValidationReport {
            errors: Vec::new(),
            warnings,
        },
    })
}
