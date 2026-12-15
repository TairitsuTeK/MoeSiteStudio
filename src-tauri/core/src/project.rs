//! 项目文件操作：新建、打开、保存、导入图片。
//!
//! 一个项目就是一个本地文件夹：
//! ```text
//! 我的小站/
//! ├─ project.json   页面数据（唯一数据源）
//! ├─ assets/        图片等素材
//! └─ export/        默认导出目录
//! ```

use crate::error::{AppError, AppResult};
use crate::models::*;
use crate::templates;
use crate::validate;
use std::fs;
use std::path::{Path, PathBuf};

pub const PROJECT_FILE: &str = "project.json";
pub const ASSETS_DIR: &str = "assets";
pub const EXPORT_DIR: &str = "export";
/// 单张导入图片的大小上限（30 MB）
pub const MAX_ASSET_BYTES: u64 = 30 * 1024 * 1024;

/// 当前时间的 ISO-8601（UTC）字符串。
pub fn now_iso() -> String {
    chrono::Utc::now().to_rfc3339_opts(chrono::SecondsFormat::Secs, true)
}

/// 生成短 id，例如 `blk_3f9a1c2b`。
pub fn new_id(prefix: &str) -> String {
    let raw = uuid::Uuid::new_v4().simple().to_string();
    format!("{prefix}_{}", &raw[..8])
}

/// 把项目名转换为安全的文件夹名（保留中文与普通字符，去掉非法字符）。
pub fn sanitize_folder_name(name: &str) -> String {
    let mut out = String::new();
    for ch in name.trim().chars() {
        let illegal = matches!(ch, '<' | '>' | ':' | '"' | '/' | '\\' | '|' | '?' | '*')
            || ch.is_control();
        if illegal {
            continue;
        }
        if ch.is_whitespace() {
            if !out.ends_with(' ') {
                out.push(' ');
            }
        } else {
            out.push(ch);
        }
    }
    let trimmed = out.trim().trim_end_matches('.').trim().to_string();
    let mut result: String = if trimmed.is_empty() {
        "我的小站".to_string()
    } else {
        trimmed.chars().take(60).collect()
    };
    // Windows 保留设备名（CON、NUL 等）不能直接作为文件夹名
    let reserved = [
        "con", "prn", "aux", "nul", "com1", "com2", "com3", "com4", "lpt1", "lpt2", "lpt3",
    ];
    if reserved.contains(&result.to_lowercase().as_str()) {
        result.push_str("-site");
    }
    result
}

/// 把图片文件名转换为安全的小写文件名（保留中文与字母数字）。
pub fn sanitize_asset_stem(input: &str) -> String {
    let mut out = String::new();
    for ch in input.chars() {
        if ch.is_alphanumeric() {
            for lower in ch.to_lowercase() {
                out.push(lower);
            }
        } else if !out.ends_with('-') {
            out.push('-');
        }
    }
    let trimmed = out.trim_matches('-').to_string();
    let limited: String = trimmed.chars().take(48).collect();
    if limited.is_empty() {
        "image".to_string()
    } else {
        limited
    }
}

// ---------------------------------------------------------------------------
// 读写 project.json
// ---------------------------------------------------------------------------

/// 原子写入 project.json（先写临时文件再重命名）。
pub fn write_project_file(dir: &Path, project: &Project) -> AppResult<()> {
    fs::create_dir_all(dir).map_err(|e| AppError::io("无法创建项目文件夹", e))?;
    let json = serde_json::to_string_pretty(project)
        .map_err(|e| AppError::io("无法序列化项目数据", e))?;
    let target = dir.join(PROJECT_FILE);
    let tmp = dir.join("project.json.tmp");
    fs::write(&tmp, json.as_bytes()).map_err(|e| AppError::io("无法写入 project.json", e))?;
    if let Err(err) = fs::rename(&tmp, &target) {
        let _ = fs::remove_file(&tmp);
        return Err(AppError::io("无法保存 project.json", err));
    }
    Ok(())
}

pub fn read_project_file(dir: &Path) -> AppResult<Project> {
    let file = dir.join(PROJECT_FILE);
    let text = fs::read_to_string(&file)
        .map_err(|e| AppError::io(format!("无法读取 {}", file.display()), e))?;
    serde_json::from_str::<Project>(&text)
        .map_err(|e| AppError::invalid(format!("project.json 格式不正确：{e}")))
}

/// 确保项目文件夹里存在 assets/ 与 export/。
pub fn ensure_project_dirs(dir: &Path) -> AppResult<()> {
    fs::create_dir_all(dir.join(ASSETS_DIR))
        .map_err(|e| AppError::io("无法创建 assets 文件夹", e))?;
    fs::create_dir_all(dir.join(EXPORT_DIR))
        .map_err(|e| AppError::io("无法创建 export 文件夹", e))?;
    Ok(())
}

// ---------------------------------------------------------------------------
// 新建 / 打开 / 保存
// ---------------------------------------------------------------------------

/// 根据模板在 `parent_dir` 下创建新项目文件夹。
pub fn create_project(parent_dir: &Path, name: &str, template_id: &str) -> AppResult<ProjectHandle> {
    let display_name = name.trim();
    if display_name.is_empty() {
        return Err(AppError::invalid("请填写项目名称"));
    }
    if parent_dir.as_os_str().is_empty() {
        return Err(AppError::invalid("请选择项目保存位置"));
    }

    let folder = sanitize_folder_name(display_name);
    let dir = parent_dir.join(&folder);
    if dir.exists() {
        if !dir.is_dir() {
            return Err(AppError::exists(format!(
                "{} 已存在同名文件，请换一个项目名称或保存位置",
                dir.display()
            )));
        }
        let empty = fs::read_dir(&dir)
            .map(|mut it| it.next().is_none())
            .unwrap_or(false);
        if !empty {
            return Err(AppError::exists(format!(
                "文件夹 {} 已经存在且不为空，请换一个项目名称或保存位置",
                dir.display()
            )));
        }
    }

    let (mut project, assets) = templates::instantiate(template_id, display_name)?;
    let now = now_iso();
    project.created_at = now.clone();
    project.updated_at = now;

    fs::create_dir_all(parent_dir).map_err(|e| AppError::io("无法创建保存位置", e))?;
    ensure_project_dirs(&dir)?;
    for asset in assets {
        let dest = dir.join(ASSETS_DIR).join(asset.name);
        fs::write(&dest, asset.bytes)
            .map_err(|e| AppError::io(format!("无法写入模板素材 {}", asset.name), e))?;
    }
    write_project_file(&dir, &project)?;

    Ok(ProjectHandle {
        dir: dir.to_string_lossy().into_owned(),
        project,
    })
}

/// 把传入路径解析为项目文件夹（允许直接传入 project.json）。
pub fn resolve_project_dir(path: &Path) -> AppResult<PathBuf> {
    if path.is_file() {
        let is_project_file = path
            .file_name()
            .map(|n| n.to_string_lossy().eq_ignore_ascii_case(PROJECT_FILE))
            .unwrap_or(false);
        if is_project_file {
            return Ok(path
                .parent()
                .map(Path::to_path_buf)
                .unwrap_or_else(|| path.to_path_buf()));
        }
        return Err(AppError::invalid("请选择项目文件夹（或其中的 project.json）"));
    }
    Ok(path.to_path_buf())
}

/// 打开已有项目。
pub fn open_project(path: &Path) -> AppResult<ProjectHandle> {
    let dir = resolve_project_dir(path)?;
    let project_file = dir.join(PROJECT_FILE);
    if !project_file.is_file() {
        return Err(AppError::not_found(format!(
            "在 {} 里没有找到 project.json，请选择正确的项目文件夹",
            dir.display()
        )));
    }
    let project = read_project_file(&dir)?;
    ensure_project_dirs(&dir)?;
    Ok(ProjectHandle {
        dir: dir.to_string_lossy().into_owned(),
        project,
    })
}

/// 保存项目：先校验（有错误则拒绝保存），再原子写入 project.json。
pub fn save_project(dir: &Path, project: &mut Project) -> AppResult<SaveResult> {
    let report = validate::validate_with_dir(project, Some(dir));
    if let Some(first) = report.errors.first() {
        return Err(AppError::validation(format!(
            "还有 {} 个问题需要修正：{}",
            report.errors.len(),
            first.message
        )));
    }

    let now = now_iso();
    if project.id.trim().is_empty() {
        project.id = new_id("prj");
    }
    if project.created_at.trim().is_empty() {
        project.created_at = now.clone();
    }
    project.updated_at = now.clone();

    ensure_project_dirs(dir)?;
    write_project_file(dir, project)?;

    Ok(SaveResult {
        updated_at: now,
        report,
    })
}

// ---------------------------------------------------------------------------
// 图片导入
// ---------------------------------------------------------------------------

/// 把外部图片复制进项目的 `assets/` 文件夹，返回相对路径（`assets/xxx.png`）。
///
/// - 文件名会被规范化为安全的小写名称
/// - 若同名文件内容完全相同则直接复用；否则自动追加 `-2`、`-3` …
pub fn import_asset(project_dir: &Path, source_path: &Path) -> AppResult<ImportedAsset> {
    if !source_path.is_file() {
        return Err(AppError::not_found(format!(
            "找不到要导入的文件：{}",
            source_path.display()
        )));
    }
    let ext = source_path
        .extension()
        .map(|e| e.to_string_lossy().to_lowercase())
        .unwrap_or_default();
    if !validate::VALID_IMAGE_EXTS.contains(&ext.as_str()) {
        return Err(AppError::invalid(format!(
            "不支持的图片格式「.{ext}」，支持 PNG / JPG / WebP / GIF / SVG / AVIF / BMP / ICO"
        )));
    }

    let bytes = fs::read(source_path).map_err(|e| AppError::io("无法读取图片文件", e))?;
    if bytes.is_empty() {
        return Err(AppError::invalid("图片文件是空的，请换一张图片"));
    }
    if bytes.len() as u64 > MAX_ASSET_BYTES {
        return Err(AppError::invalid("图片太大了（超过 30 MB），请压缩后再导入"));
    }

    let assets_dir = project_dir.join(ASSETS_DIR);
    fs::create_dir_all(&assets_dir).map_err(|e| AppError::io("无法创建 assets 文件夹", e))?;

    let stem_raw = source_path
        .file_stem()
        .map(|s| s.to_string_lossy().into_owned())
        .unwrap_or_default();
    let stem = sanitize_asset_stem(&stem_raw);

    let mut counter = 1u32;
    loop {
        let candidate = if counter == 1 {
            format!("{stem}.{ext}")
        } else {
            format!("{stem}-{counter}.{ext}")
        };
        let dest = assets_dir.join(&candidate);
        if !dest.exists() {
            fs::write(&dest, &bytes).map_err(|e| AppError::io("无法写入图片文件", e))?;
            return Ok(ImportedAsset {
                path: format!("{ASSETS_DIR}/{candidate}"),
                name: candidate,
                size: bytes.len() as u64,
            });
        }
        if let Ok(existing) = fs::read(&dest) {
            if existing == bytes {
                return Ok(ImportedAsset {
                    path: format!("{ASSETS_DIR}/{candidate}"),
                    name: candidate,
                    size: bytes.len() as u64,
                });
            }
        }
        counter += 1;
        if counter > 999 {
            return Err(AppError::exists("同名图片太多了，请改名后再导入"));
        }
    }
}