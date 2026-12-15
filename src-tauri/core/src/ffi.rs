//! C ABI 导出层：供 .NET（WPF）前端通过 P/Invoke 调用 Rust 核心。
//!
//! 只有一个统一入口 [`moesite_call`]：`method` 为方法名，`payload` 为 JSON 字符串；
//! 返回值是 `{"ok":true,"data":...}` 或 `{"ok":false,"error":{"code","message"}}` 的 JSON，
//! 调用方用完后需要调用 [`moesite_free`] 释放内存。

use crate::error::{AppError, AppResult};
use crate::models::*;
use crate::preview::PreviewManager;
use crate::{export, project, recent, templates, validate};
use serde_json::{json, Value};
use std::ffi::{c_char, CStr, CString};
use std::path::Path;
use std::sync::OnceLock;

static PREVIEW: OnceLock<PreviewManager> = OnceLock::new();

fn preview() -> &'static PreviewManager {
    PREVIEW.get_or_init(PreviewManager::default)
}

fn to_c_string(text: String) -> *mut c_char {
    CString::new(text)
        .unwrap_or_else(|_| {
            CString::new(
                "{\"ok\":false,\"error\":{\"code\":\"ffi\",\"message\":\"response contained NUL\"}}",
            )
            .expect("static JSON has no NUL")
        })
        .into_raw()
}

fn envelope_ok(data: Value) -> String {
    json!({ "ok": true, "data": data }).to_string()
}

fn envelope_err(err: AppError) -> String {
    json!({ "ok": false, "error": { "code": err.code, "message": err.message } }).to_string()
}

/// 统一调用入口。`method` 为方法名，`payload` 为 JSON 参数（可为 NULL，视为 `{}`）。
///
/// 支持的方法：`templates.list`、`project.create`、`project.open`、`project.save`、
/// `project.validate`、`asset.import`、`export.run`、`preview.start`、`preview.update`、
/// `preview.stop`、`recent.list`、`recent.add`、`recent.remove`
#[no_mangle]
pub extern "C" fn moesite_call(method: *const c_char, payload: *const c_char) -> *mut c_char {
    let method = if method.is_null() {
        String::new()
    } else {
        unsafe { CStr::from_ptr(method) }
            .to_string_lossy()
            .into_owned()
    };
    let payload_str = if payload.is_null() {
        "{}".to_string()
    } else {
        unsafe { CStr::from_ptr(payload) }
            .to_string_lossy()
            .into_owned()
    };
    let payload: Value = serde_json::from_str(&payload_str).unwrap_or(Value::Null);

    let result: AppResult<Value> = dispatch(&method, &payload);
    let text = match result {
        Ok(data) => envelope_ok(data),
        Err(err) => envelope_err(err),
    };
    to_c_string(text)
}

/// 释放 [`moesite_call`] 返回的字符串。
#[no_mangle]
pub extern "C" fn moesite_free(ptr: *mut c_char) {
    if !ptr.is_null() {
        unsafe {
            let _ = CString::from_raw(ptr);
        }
    }
}

fn dispatch(method: &str, payload: &Value) -> AppResult<Value> {
    match method {
        "templates.list" => {
            Ok(serde_json::to_value(templates::list_templates()).unwrap_or(Value::Null))
        }
        "project.create" => {
            let parent = req_str(payload, "parentDir")?;
            let name = req_str(payload, "name")?;
            let template_id = req_str(payload, "templateId")?;
            let handle = project::create_project(Path::new(&parent), &name, &template_id)?;
            Ok(serde_json::to_value(handle).unwrap_or(Value::Null))
        }
        "project.open" => {
            let path = req_str(payload, "path")?;
            let handle = project::open_project(Path::new(&path))?;
            let report = validate::validate(&handle.project);
            if let Some(first) = report.errors.first() {
                return Err(AppError::invalid(format!(
                    "无法打开这个项目：{}（{}）",
                    first.message, first.path
                )));
            }
            Ok(serde_json::to_value(handle).unwrap_or(Value::Null))
        }
        "project.save" => {
            let dir = req_str(payload, "dir")?;
            let mut prj = req_project(payload)?;
            let res = project::save_project(Path::new(&dir), &mut prj)?;
            Ok(json!({
                "updatedAt": res.updated_at,
                "report": serde_json::to_value(res.report).unwrap_or(Value::Null),
            }))
        }
        "project.validate" => {
            let prj = req_project(payload)?;
            let report = match opt_str(payload, "dir") {
                Some(dir) => validate::validate_with_dir(&prj, Some(Path::new(&dir))),
                None => validate::validate(&prj),
            };
            Ok(serde_json::to_value(report).unwrap_or(Value::Null))
        }
        "asset.import" => {
            let dir = req_str(payload, "dir")?;
            let source = req_str(payload, "sourcePath")?;
            let asset = project::import_asset(Path::new(&dir), Path::new(&source))?;
            Ok(serde_json::to_value(asset).unwrap_or(Value::Null))
        }
        "export.run" => {
            let dir = req_str(payload, "dir")?;
            let prj = req_project(payload)?;
            let target = req_str(payload, "targetDir")?;
            let res = export::export_project(Path::new(&dir), &prj, Path::new(&target))?;
            Ok(serde_json::to_value(res).unwrap_or(Value::Null))
        }
        "preview.start" => {
            let dir = req_str(payload, "dir")?;
            let prj = req_project(payload)?;
            let info = preview().start(Path::new(&dir), &prj)?;
            Ok(serde_json::to_value(info).unwrap_or(Value::Null))
        }
        "preview.update" => {
            let dir = req_str(payload, "dir")?;
            let prj = req_project(payload)?;
            let up = preview().update(Path::new(&dir), &prj)?;
            Ok(serde_json::to_value(up).unwrap_or(Value::Null))
        }
        "preview.stop" => {
            preview().stop();
            Ok(Value::Null)
        }
        "recent.list" => {
            let file = req_str(payload, "file")?;
            let entries = recent::load(Path::new(&file));
            Ok(serde_json::to_value(recent::to_views(entries)).unwrap_or(Value::Null))
        }
        "recent.add" => {
            let file = req_str(payload, "file")?;
            let path = req_str(payload, "path")?;
            let name = opt_str(payload, "name").unwrap_or_default();
            let mut entries = recent::load(Path::new(&file));
            recent::add(
                &mut entries,
                RecentEntry {
                    path,
                    name,
                    opened_at: project::now_iso(),
                },
            );
            recent::save(Path::new(&file), &entries)?;
            Ok(serde_json::to_value(recent::to_views(entries)).unwrap_or(Value::Null))
        }
        "recent.remove" => {
            let file = req_str(payload, "file")?;
            let path = req_str(payload, "path")?;
            let mut entries = recent::load(Path::new(&file));
            recent::remove(&mut entries, &path);
            recent::save(Path::new(&file), &entries)?;
            Ok(serde_json::to_value(recent::to_views(entries)).unwrap_or(Value::Null))
        }
        other => Err(AppError::new("unknown_method", format!("未知的方法：{other}"))),
    }
}

fn req_str(payload: &Value, key: &str) -> AppResult<String> {
    payload
        .get(key)
        .and_then(Value::as_str)
        .map(|s| s.to_string())
        .ok_or_else(|| AppError::new("bad_request", format!("缺少参数 {key}")))
}

fn opt_str(payload: &Value, key: &str) -> Option<String> {
    payload
        .get(key)
        .and_then(Value::as_str)
        .filter(|s| !s.is_empty())
        .map(|s| s.to_string())
}

fn req_project(payload: &Value) -> AppResult<Project> {
    let value = payload
        .get("project")
        .ok_or_else(|| AppError::new("bad_request", "缺少参数 project"))?;
    serde_json::from_value::<Project>(value.clone())
        .map_err(|e| AppError::invalid(format!("项目数据格式不正确：{e}")))
}
