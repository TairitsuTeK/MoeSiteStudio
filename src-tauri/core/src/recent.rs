//! 最近打开项目列表的持久化（JSON 文件，最多保留 10 条）。
//!
//! 具体存放位置由调用方决定（Tauri 端放在应用配置目录的 `recent.json`）。

use crate::error::{AppError, AppResult};
use crate::models::{RecentEntry, RecentEntryView};
use std::fs;
use std::path::Path;

pub const MAX_RECENT: usize = 10;

fn normalize(path: &str) -> String {
    path.replace('/', std::path::MAIN_SEPARATOR_STR)
        .trim_end_matches(std::path::MAIN_SEPARATOR)
        .to_lowercase()
}

fn same_path(a: &str, b: &str) -> bool {
    normalize(a) == normalize(b)
}

/// 从磁盘读取最近项目列表；文件不存在或损坏时返回空列表。
pub fn load(path: &Path) -> Vec<RecentEntry> {
    let Ok(text) = fs::read_to_string(path) else {
        return Vec::new();
    };
    let mut entries: Vec<RecentEntry> = serde_json::from_str(&text).unwrap_or_default();
    entries.truncate(MAX_RECENT);
    entries
}

/// 写入最近项目列表。
pub fn save(path: &Path, entries: &[RecentEntry]) -> AppResult<()> {
    if let Some(parent) = path.parent() {
        fs::create_dir_all(parent).map_err(|e| AppError::io("无法创建配置文件夹", e))?;
    }
    let json = serde_json::to_string_pretty(entries)
        .map_err(|e| AppError::io("无法序列化最近项目记录", e))?;
    fs::write(path, json.as_bytes()).map_err(|e| AppError::io("无法写入最近项目记录", e))?;
    Ok(())
}

/// 把条目插入列表最前面（去重、截断）。
pub fn add(entries: &mut Vec<RecentEntry>, entry: RecentEntry) {
    entries.retain(|e| !same_path(&e.path, &entry.path));
    entries.insert(0, entry);
    entries.truncate(MAX_RECENT);
}

/// 从列表中移除某个路径。
pub fn remove(entries: &mut Vec<RecentEntry>, path: &str) {
    entries.retain(|e| !same_path(&e.path, path));
}

/// 转成前端展示用的视图，并标记项目文件夹是否仍然存在。
pub fn to_views(entries: Vec<RecentEntry>) -> Vec<RecentEntryView> {
    entries
        .into_iter()
        .map(|e| {
            let exists = Path::new(&e.path)
                .join(crate::project::PROJECT_FILE)
                .is_file();
            RecentEntryView {
                path: e.path,
                name: e.name,
                opened_at: e.opened_at,
                exists,
            }
        })
        .collect()
}
