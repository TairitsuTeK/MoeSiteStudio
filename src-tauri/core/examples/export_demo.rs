//! 开发用小工具：把内置模板直接导出成静态网站，方便在浏览器里检查渲染效果。
//!
//! 用法（在仓库根目录执行）：
//! ```bash
//! cargo run --manifest-path src-tauri/core/Cargo.toml --example export_demo -- sakura ./export-demo/sakura
//! ```
//! 第一个参数是模板 id（sakura / starry / mint），第二个参数是导出目录。

use moesite_core::{export, project};
use std::path::PathBuf;

fn main() {
    let mut args = std::env::args().skip(1);
    let template = args.next().unwrap_or_else(|| "sakura".to_string());
    let out = args.next().unwrap_or_else(|| format!("export-demo/{template}"));

    ensure_frontend_marker();
    let parent = std::env::temp_dir().join(format!(
        "moesite-demo-{}-{}",
        std::process::id(),
        template
    ));
    let handle = project::create_project(&parent, "示例项目", &template).expect("创建示例项目失败");
    let result = export::export_project(
        &PathBuf::from(&handle.dir),
        &handle.project,
        &PathBuf::from(&out),
    )
    .expect("导出失败");

    println!(
        "导出了 {} 个文件，共 {} 字节 → {}",
        result.files.len(),
        result.total_bytes,
        result.target_dir
    );
    println!("在浏览器中打开：{}", result.index_html);
}

/// 占位函数：保持结构清晰，方便以后扩展为批量导出全部模板。
fn ensure_frontend_marker() {}
