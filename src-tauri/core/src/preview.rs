//! 本地临时静态预览服务。
//!
//! 编辑器的中间预览区通过 iframe 加载 `http://127.0.0.1:<随机端口>`，
//! 页面内容由与导出完全相同的渲染函数实时生成；图片直接从项目的 `assets/` 目录读取，
//! 因此预览效果与最终导出的静态网站一致。

use crate::error::{AppError, AppResult};
use crate::models::*;
use crate::render;
use crate::validate;
use std::path::{Path, PathBuf};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex, RwLock};
use std::thread::{self, JoinHandle};
use std::time::Duration;
use tiny_http::{Header, Request, Response, Server, StatusCode};

/// 预览服务当前持有的项目草稿。
pub struct PreviewState {
    pub project: Project,
    pub project_dir: PathBuf,
    pub revision: u64,
}

struct PreviewHandle {
    port: u16,
    state: Arc<RwLock<PreviewState>>,
    stop: Arc<AtomicBool>,
    join: Option<JoinHandle<()>>,
}

/// 预览服务管理器（作为 Tauri 全局状态使用）。
#[derive(Default)]
pub struct PreviewManager {
    inner: Mutex<Option<PreviewHandle>>,
}

impl PreviewManager {
    /// 启动（或更新）预览服务，返回本地访问地址与当前版本号。
    pub fn start(&self, project_dir: &Path, project: &Project) -> AppResult<PreviewInfo> {
        let mut guard = self
            .inner
            .lock()
            .map_err(|_| AppError::new("preview", "预览服务状态异常"))?;

        if let Some(handle) = guard.as_ref() {
            let mut st = handle
                .state
                .write()
                .map_err(|_| AppError::new("preview", "预览服务状态异常"))?;
            st.project = project.clone();
            st.project_dir = project_dir.to_path_buf();
            st.revision += 1;
            return Ok(PreviewInfo {
                base_url: format!("http://127.0.0.1:{}", handle.port),
                revision: st.revision,
            });
        }

        let server = Server::http("127.0.0.1:0")
            .map_err(|e| AppError::new("preview", format!("本地预览服务启动失败：{e}")))?;
        let port = server
            .server_addr()
            .to_ip()
            .map(|addr| addr.port())
            .ok_or_else(|| AppError::new("preview", "无法获取预览服务端口"))?;

        let state = Arc::new(RwLock::new(PreviewState {
            project: project.clone(),
            project_dir: project_dir.to_path_buf(),
            revision: 1,
        }));
        let stop = Arc::new(AtomicBool::new(false));
        let state_for_thread = Arc::clone(&state);
        let stop_for_thread = Arc::clone(&stop);
        let join = thread::Builder::new()
            .name("moesite-preview".into())
            .spawn(move || serve_loop(server, state_for_thread, stop_for_thread))
            .map_err(|e| AppError::new("preview", format!("无法创建预览线程：{e}")))?;

        *guard = Some(PreviewHandle {
            port,
            state,
            stop,
            join: Some(join),
        });
        Ok(PreviewInfo {
            base_url: format!("http://127.0.0.1:{port}"),
            revision: 1,
        })
    }

    /// 推送新的项目草稿并返回校验结果。
    pub fn update(&self, project_dir: &Path, project: &Project) -> AppResult<PreviewUpdate> {
        let report = validate::validate_with_dir(project, Some(project_dir));
        let info = self.start(project_dir, project)?;
        Ok(PreviewUpdate {
            revision: info.revision,
            report,
        })
    }

    /// 停止预览服务（关闭项目或退出时调用）。
    pub fn stop(&self) {
        let handle = match self.inner.lock() {
            Ok(mut guard) => guard.take(),
            Err(_) => None,
        };
        if let Some(h) = handle {
            h.stop.store(true, Ordering::SeqCst);
            if let Some(join) = h.join {
                let _ = join.join();
            }
        }
    }
}

impl Drop for PreviewManager {
    fn drop(&mut self) {
        self.stop();
    }
}

// ---------------------------------------------------------------------------
// 简易 HTTP 服务
// ---------------------------------------------------------------------------

fn serve_loop(server: Server, state: Arc<RwLock<PreviewState>>, stop: Arc<AtomicBool>) {
    loop {
        if stop.load(Ordering::SeqCst) {
            break;
        }
        match server.recv_timeout(Duration::from_millis(150)) {
            Ok(Some(request)) => {
                let _ = handle_request(request, &state);
            }
            Ok(None) => {}
            Err(_) => break,
        }
    }
}

struct HttpReply {
    status: u16,
    content_type: &'static str,
    body: Vec<u8>,
}

fn html_reply(html: String) -> HttpReply {
    HttpReply {
        status: 200,
        content_type: "text/html; charset=utf-8",
        body: html.into_bytes(),
    }
}

fn text_reply(status: u16, message: &str) -> HttpReply {
    HttpReply {
        status,
        content_type: "text/plain; charset=utf-8",
        body: message.as_bytes().to_vec(),
    }
}

fn handle_request(request: Request, state: &RwLock<PreviewState>) -> std::io::Result<()> {
    let method = request.method().as_str().to_ascii_uppercase();
    if method != "GET" && method != "HEAD" {
        return respond(
            request,
            HttpReply {
                status: 405,
                content_type: "text/plain; charset=utf-8",
                body: b"Method Not Allowed".to_vec(),
            },
        );
    }
    let url = request.url().to_string();
    let path = url.split(['?', '#']).next().unwrap_or("/");
    let path = percent_decode(path);
    let reply = route(&path, state);
    respond(request, reply)
}

fn respond(request: Request, reply: HttpReply) -> std::io::Result<()> {
    let mut response =
        Response::from_data(reply.body).with_status_code(StatusCode(reply.status));
    if let Ok(header) = Header::from_bytes("Content-Type", reply.content_type) {
        response.add_header(header);
    }
    if let Ok(header) = Header::from_bytes("Cache-Control", "no-store, max-age=0") {
        response.add_header(header);
    }
    if let Ok(header) = Header::from_bytes("X-Content-Type-Options", "nosniff") {
        response.add_header(header);
    }
    request.respond(response)
}

/// 根据请求路径生成响应（与导出使用同一套渲染函数）。
fn route(path: &str, state: &RwLock<PreviewState>) -> HttpReply {
    let st = match state.read() {
        Ok(guard) => guard,
        Err(_) => return text_reply(500, "预览服务暂时不可用"),
    };
    let project = &st.project;

    match path {
        "/" | "/index.html" => match render::home_page(project) {
            Some(page) => html_reply(render::render_page_html(project, page)),
            None => text_reply(404, "页面不存在"),
        },
        "/style.css" => HttpReply {
            status: 200,
            content_type: "text/css; charset=utf-8",
            body: render::render_css(project).into_bytes(),
        },
        "/site.js" => HttpReply {
            status: 200,
            content_type: "text/javascript; charset=utf-8",
            body: render::render_site_js().as_bytes().to_vec(),
        },
        "/favicon.svg" => HttpReply {
            status: 200,
            content_type: "image/svg+xml; charset=utf-8",
            body: render::render_favicon(project).into_bytes(),
        },
        _ => {
            if let Some(name) = path.strip_prefix("/assets/") {
                return serve_asset(name, &st.project_dir);
            }
            if let Some(file) = path.strip_prefix('/') {
                if file.ends_with(".html") && !file.contains('/') {
                    if let Some(page) = render::page_by_file(project, file) {
                        return html_reply(render::render_page_html(project, page));
                    }
                }
            }
            text_reply(404, "404 Not Found")
        }
    }
}

fn serve_asset(name: &str, project_dir: &Path) -> HttpReply {
    if !validate::is_safe_asset_name(name) {
        return text_reply(400, "Bad Request");
    }
    let file = project_dir.join("assets").join(name);
    match std::fs::read(&file) {
        Ok(bytes) => HttpReply {
            status: 200,
            content_type: mime_for(name),
            body: bytes,
        },
        Err(_) => text_reply(404, "找不到图片"),
    }
}

fn mime_for(name: &str) -> &'static str {
    let ext = name
        .rsplit('.')
        .next()
        .unwrap_or("")
        .to_ascii_lowercase();
    match ext.as_str() {
        "png" => "image/png",
        "jpg" | "jpeg" => "image/jpeg",
        "webp" => "image/webp",
        "gif" => "image/gif",
        "svg" => "image/svg+xml; charset=utf-8",
        "ico" => "image/x-icon",
        "avif" => "image/avif",
        "bmp" => "image/bmp",
        _ => "application/octet-stream",
    }
}

/// 简单的百分号解码（用于 URL 中的中文文件名）。
fn percent_decode(input: &str) -> String {
    fn hex_value(byte: u8) -> Option<u8> {
        match byte {
            b'0'..=b'9' => Some(byte - b'0'),
            b'a'..=b'f' => Some(byte - b'a' + 10),
            b'A'..=b'F' => Some(byte - b'A' + 10),
            _ => None,
        }
    }
    let bytes = input.as_bytes();
    let mut out: Vec<u8> = Vec::with_capacity(bytes.len());
    let mut i = 0;
    while i < bytes.len() {
        if bytes[i] == b'%' && i + 2 < bytes.len() {
            if let (Some(high), Some(low)) = (hex_value(bytes[i + 1]), hex_value(bytes[i + 2])) {
                out.push(high * 16 + low);
                i += 3;
                continue;
            }
        }
        out.push(bytes[i]);
        i += 1;
    }
    String::from_utf8_lossy(&out).into_owned()
}
