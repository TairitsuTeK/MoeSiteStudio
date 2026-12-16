//! moesite-core 集成测试：覆盖模板、校验、渲染、项目读写、图片导入、导出与本地预览服务。

use moesite_core::models::*;
use moesite_core::preview::PreviewManager;
use moesite_core::project;
use moesite_core::recent;
use moesite_core::render;
use moesite_core::templates;
use moesite_core::validate;
use moesite_core::export;
use std::fs;
use std::io::{Read, Write};
use std::net::TcpStream;
use std::path::PathBuf;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::time::Duration;

static COUNTER: AtomicUsize = AtomicUsize::new(0);

fn temp_dir(tag: &str) -> PathBuf {
    let n = COUNTER.fetch_add(1, Ordering::SeqCst);
    let dir = std::env::temp_dir().join(format!(
        "moesite-test-{}-{}-{}",
        std::process::id(),
        tag,
        n
    ));
    let _ = fs::remove_dir_all(&dir);
    fs::create_dir_all(&dir).unwrap();
    dir
}

fn http_get(base_url: &str, path: &str) -> (u16, String) {
    let addr = base_url.trim_start_matches("http://");
    let mut stream = TcpStream::connect(addr).expect("连接预览服务失败");
    stream
        .set_read_timeout(Some(Duration::from_secs(10)))
        .unwrap();
    write!(
        stream,
        "GET {path} HTTP/1.1\r\nHost: {addr}\r\nConnection: close\r\n\r\n"
    )
    .unwrap();
    let mut raw = Vec::new();
    stream.read_to_end(&mut raw).unwrap();
    let text = String::from_utf8_lossy(&raw).into_owned();
    let (head, body) = text.split_once("\r\n\r\n").unwrap_or((text.as_str(), ""));
    let status = head
        .lines()
        .next()
        .and_then(|line| line.split_whitespace().nth(1))
        .and_then(|code| code.parse::<u16>().ok())
        .unwrap_or(0);
    (status, body.to_string())
}

// ---------------------------------------------------------------------------
// 模板
// ---------------------------------------------------------------------------

#[test]
fn all_templates_are_valid_and_have_assets() {
    assert_eq!(templates::TEMPLATES.len(), 4);
    for t in templates::TEMPLATES {
        let (project, assets) = templates::instantiate(t.id, "测试项目").expect("模板应能实例化");
        assert_eq!(project.name, "测试项目");
        assert_eq!(project.format_version, FORMAT_VERSION);
        assert!(project.pages.iter().any(|p| p.is_home));
        let report = validate::validate(&project);
        assert!(
            report.errors.is_empty(),
            "模板 {} 存在校验错误：{:?}",
            t.id,
            report.errors
        );
        if t.id == "blank" {
            // 空白模板：只有一个空白首页，纯白背景、无装饰，不带素材
            assert_eq!(project.pages.len(), 1);
            assert!(project.pages[0].blocks.is_empty());
            assert!(assets.is_empty());
            assert_eq!(project.settings.theme.preset, "aqua");
            assert_eq!(project.settings.theme.primary, DEFAULT_PRIMARY);
            assert_eq!(project.settings.theme.background, "#ffffff");
            assert_eq!(project.settings.decorations, "none");
            assert!(!project.settings.show_header);
            assert!(!project.settings.show_footer);
            // 空页面会产生一条「还没有任何区块」的提示，这是预期行为
            assert_eq!(report.warnings.len(), 1);
            assert!(report.warnings[0].message.contains("还没有任何区块"));
        } else {
            assert!(
                report.warnings.is_empty(),
                "内置模板 {} 不应该有提示：{:?}",
                t.id,
                report.warnings
            );
            assert!(!assets.is_empty(), "模板 {} 应自带图片素材", t.id);
            for asset in assets {
                assert!(asset.name.ends_with(".svg"));
                assert!(!asset.bytes.is_empty());
            }
            // 模板里引用的 assets/ 图片都应能在模板素材中找到
            for page in &project.pages {
                for block in &page.blocks {
                    for key in ["src", "image"] {
                        let value = block.prop_str_or(key, "");
                        if let Some(name) = value.strip_prefix("assets/") {
                            assert!(
                                assets.iter().any(|a| a.name == name),
                                "模板 {} 缺少素材 {}",
                                t.id,
                                name
                            );
                        }
                    }
                }
            }
        }
    }
}

#[test]
fn template_summaries_are_complete() {
    let list = templates::list_templates();
    assert_eq!(list.len(), 4);
    for item in &list {
        assert!(!item.name.is_empty());
        assert!(!item.tagline.is_empty());
        assert!(item.page_count >= 1);
        if item.id == "blank" {
            assert_eq!(item.page_count, 1);
            assert_eq!(item.block_count, 0);
            assert_eq!(item.mode, "light");
        } else {
            assert!(item.block_count >= 5);
        }
        assert!(item.highlights.len() >= 2);
        assert!(render::normalize_hex(&item.theme.primary).is_some());
    }
    assert!(templates::instantiate("not-exists", "x").is_err());
}

#[test]
fn blank_template_creates_empty_aqua_project_and_exports() {
    let root = temp_dir("blank");
    let handle = project::create_project(&root, "空白小站", "blank").unwrap();
    let dir = PathBuf::from(&handle.dir);
    assert!(dir.join("project.json").is_file());
    assert!(dir.join("assets").is_dir());
    assert!(dir.join("export").is_dir());
    // 空白模板不带任何图片素材
    assert_eq!(fs::read_dir(dir.join("assets")).unwrap().count(), 0);
    assert_eq!(handle.project.pages.len(), 1);
    assert!(handle.project.pages[0].blocks.is_empty());
    assert_eq!(handle.project.settings.theme.preset, "aqua");
    assert_eq!(handle.project.settings.theme.primary, "#4fb8dc");

    // 渲染：初始状态就是一张纯白空白页（没有页头/页脚/装饰/占位内容）
    let html = render::render_page_html(&handle.project, &handle.project.pages[0]);
    assert!(html.contains("<title>我的小站</title>"));
    assert!(html.contains("class=\"page-blank\""));
    assert!(!html.contains("site-header"));
    assert!(!html.contains("site-footer"));
    assert!(!html.contains("bg-deco"));
    assert!(!html.contains("fx-layer"));
    assert!(!html.contains("empty-page"));
    let css = render::render_css(&handle.project);
    assert!(css.contains("--primary: #4fb8dc"));
    assert!(css.contains("--bg: #ffffff"));
    assert!(css.contains("body.page-blank"));
    assert!(css.contains("body.fx-none"));

    // 添加第一个区块之后，恢复完整的页面框架（页头 + 页脚 + 内容）
    let mut with_block = handle.project.clone();
    with_block.pages[0].blocks.push(Block {
        id: "blk_first".into(),
        block_type: "heading".into(),
        props: serde_json::json!({ "text": "我的第一个标题", "level": 1, "align": "center" }),
    });
    let html2 = render::render_page_html(&with_block, &with_block.pages[0]);
    assert!(html2.contains("我的第一个标题"));
    assert!(html2.contains("data-block-id=\"blk_first\""));
    assert!(!html2.contains("page-blank"));
    // 空白模板关闭了页头/页脚并且「无动效」：添加区块后依然保持干净，
    // 不会突然冒出导航、页脚、光斑或花瓣层
    assert!(!html2.contains("site-header"));
    assert!(!html2.contains("site-footer"));
    assert!(!html2.contains("bg-deco"));
    assert!(!html2.contains("fx-layer"));

    // 在站点设置里手动打开页头/页脚后，才会渲染它们
    let mut with_chrome = with_block.clone();
    with_chrome.settings.show_header = true;
    with_chrome.settings.show_footer = true;
    let html3 = render::render_page_html(&with_chrome, &with_chrome.pages[0]);
    assert!(html3.contains("site-header"));
    assert!(html3.contains("site-footer"));

    // 保存 & 导出：空页面只产生提示，不阻止保存 / 导出
    let mut p = handle.project.clone();
    let saved = project::save_project(&dir, &mut p).unwrap();
    assert!(saved.report.errors.is_empty());
    assert!(saved
        .report
        .warnings
        .iter()
        .any(|w| w.message.contains("还没有任何区块")));

    let out = root.join("blank-export");
    let result = export::export_project(&dir, &handle.project, &out).unwrap();
    let names: Vec<&str> = result.files.iter().map(|f| f.path.as_str()).collect();
    assert!(names.contains(&"index.html"));
    assert!(names.contains(&"style.css"));
    assert!(names.contains(&"site.js"));
    assert!(names.contains(&"favicon.svg"));
    assert!(!names.iter().any(|n| n.starts_with("assets/")));
    let exported = fs::read_to_string(out.join("index.html")).unwrap();
    assert!(exported.contains("page-blank"));
    assert!(!exported.contains("empty-page"));
}

// ---------------------------------------------------------------------------
// 渲染
// ---------------------------------------------------------------------------

#[test]
fn render_sakura_home_and_about_pages() {
    let (project, _) = templates::instantiate("sakura", "樱花小站").unwrap();
    let home = render::home_page(&project).unwrap();
    let html = render::render_page_html(&project, home);

    assert!(html.contains("<!DOCTYPE html>"));
    assert!(html.contains("<title>小樱的小站</title>"));
    assert!(html.contains("你好呀，我是小樱"));
    assert!(html.contains("style.css"));
    assert!(html.contains("site.js"));
    assert!(html.contains("favicon.svg"));
    // 花瓣装饰主题会渲染背景光斑与动效层，并显示页头与页脚
    assert!(html.contains("bg-deco"));
    assert!(html.contains("fx-layer"));
    assert!(html.contains("site-header"));
    assert!(html.contains("site-footer"));
    // 多页面导航：首页 + 关于我
    assert!(html.contains("nav-link is-active"));
    assert!(html.contains("about.html"));
    // 页面间链接：page:about → about.html
    assert!(html.contains("href=\"about.html\""));
    assert!(html.contains("class=\"card-link\""));
    assert!(html.contains("reveal"));

    let about = project.pages.iter().find(|p| p.slug == "about").unwrap();
    let about_html = render::render_page_html(&project, about);
    assert!(about_html.contains("关于小樱"));
    assert!(about_html.contains("返回首页"));
    assert!(about_html.contains("href=\"index.html\""));
}

#[test]
fn render_css_contains_theme_variables() {
    let (project, _) = templates::instantiate("starry", "星夜").unwrap();
    let css = render::render_css(&project);
    assert!(!css.contains("{{THEME_VARS}}"));
    assert!(css.contains("--primary: #ff8ad8"));
    assert!(css.contains("--accent: #8f9bff"));
    assert!(css.contains("--bg: #151030"));
    assert!(css.contains("--primary-rgb: 255, 138, 216"));
    assert!(css.contains("--on-primary:"));
    assert!(css.contains("--font:"));
    // 无效颜色回退到默认值
    let mut broken = project.clone();
    broken.settings.theme.primary = "not-a-color".into();
    let css2 = render::render_css(&broken);
    assert!(css2.contains(&format!("--primary: {DEFAULT_PRIMARY}")));
}

#[test]
fn render_escapes_text_and_blocks_dangerous_links() {
    let (mut project, _) = templates::instantiate("mint", "安全测试").unwrap();
    {
        let page = &mut project.pages[0];
        page.blocks.clear();
        page.blocks.push(Block {
            id: "blk_h".into(),
            block_type: "heading".into(),
            props: serde_json::json!({ "text": "<script>alert('x')</script> & 你好", "level": 1, "align": "center" }),
        });
        page.blocks.push(Block {
            id: "blk_b".into(),
            block_type: "button".into(),
            props: serde_json::json!({ "label": "坏链接", "href": "javascript:alert(1)", "style": "primary", "align": "left" }),
        });
        page.blocks.push(Block {
            id: "blk_c".into(),
            block_type: "card".into(),
            props: serde_json::json!({ "title": "卡片", "text": "内容", "linkLabel": "去", "href": "page:missing", "layout": "vertical" }),
        });
    }
    let html = render::render_page_html(&project, &project.pages[0]);
    assert!(!html.contains("<script>alert"));
    assert!(html.contains("&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt; &amp; 你好"));
    assert!(!html.contains("javascript:alert"));
    assert!(html.contains("href=\"#\""));
    // 卡片链接指向不存在的页面 → 也回退为 #
    assert!(html.contains("class=\"card-link\" href=\"#\""));
}

#[test]
fn render_helpers_resolve_links_and_colors() {
    let (project, _) = templates::instantiate("sakura", "x").unwrap();
    assert_eq!(render::resolve_href("page:about", &project), "about.html");
    assert_eq!(render::resolve_href("page:index", &project), "index.html");
    assert_eq!(render::resolve_href("about", &project), "about.html");
    assert_eq!(render::resolve_href("https://example.com", &project), "https://example.com");
    assert_eq!(render::resolve_href("mailto:a@b.c", &project), "mailto:a@b.c");
    assert_eq!(render::resolve_href("#works", &project), "#works");
    assert_eq!(render::resolve_href("javascript:void(0)", &project), "#");
    assert_eq!(render::resolve_href("", &project), "#");
    assert_eq!(render::resolve_href("page:nope", &project), "#");

    assert_eq!(render::normalize_hex("#ABC").unwrap(), "#aabbcc");
    assert_eq!(render::normalize_hex("#ff6fa5ff").unwrap(), "#ff6fa5");
    assert!(render::normalize_hex("red").is_none());
    assert_eq!(render::html_escape("a<b>&\"'"), "a&lt;b&gt;&amp;&quot;&#39;");
    assert_eq!(render::hex_to_rgb("#ff6fa5"), (255, 111, 165));
    assert_eq!(render::page_file_name(&project.pages[0]), "index.html");
    assert_eq!(render::page_file_name(&project.pages[1]), "about.html");
    assert!(render::page_by_file(&project, "about.html").is_some());
    assert!(render::page_by_file(&project, "nope.html").is_none());
    assert!(render::render_favicon(&project).contains("<svg"));
    assert!(render::render_site_js().contains("moesite:scroll"));
}

// ---------------------------------------------------------------------------
// 校验
// ---------------------------------------------------------------------------

#[test]
fn validate_reports_structural_errors() {
    let (mut project, _) = templates::instantiate("sakura", "x").unwrap();

    // 未知区块类型
    project.pages[0].blocks.push(Block {
        id: "blk_bad".into(),
        block_type: "bogus_type".into(),
        props: serde_json::json!({}),
    });
    let report = validate::validate(&project);
    assert!(report.errors.iter().any(|e| e.message.contains("未知的区块类型")));

    // 去掉首页标记 → 错误
    let mut p2 = project.clone();
    p2.pages[0].blocks.retain(|b| b.block_type != "bogus_type");
    p2.pages[0].is_home = false;
    p2.pages[1].is_home = false;
    let report2 = validate::validate(&p2);
    assert!(!report2.is_ok());

    // 页面别名为保留字 → 错误
    let mut p3 = project.clone();
    p3.pages[0].blocks.retain(|b| b.block_type != "bogus_type");
    p3.pages[1].slug = "assets".into();
    let report3 = validate::validate(&p3);
    assert!(report3.errors.iter().any(|e| e.message.contains("保留名称")));

    // 空名称 / 空页面 → 错误
    let mut p4 = project.clone();
    p4.pages[0].blocks.retain(|b| b.block_type != "bogus_type");
    p4.name = "  ".into();
    p4.pages.clear();
    let report4 = validate::validate(&p4);
    assert!(report4.errors.iter().any(|e| e.message.contains("项目名称")));
    assert!(report4.errors.iter().any(|e| e.message.contains("至少需要一个页面")));
}

#[test]
fn validate_reports_block_warnings() {
    let (mut project, _) = templates::instantiate("mint", "x").unwrap();
    let page_id = project.pages[0].id.clone();
    let page = &mut project.pages[0];
    page.blocks.clear();
    page.blocks.push(Block {
        id: "blk_img".into(),
        block_type: "image".into(),
        props: serde_json::json!({ "src": "assets/missing.png", "width": "wide", "align": "center", "radius": 12 }),
    });
    page.blocks.push(Block {
        id: "blk_btn".into(),
        block_type: "button".into(),
        props: serde_json::json!({ "label": "空链接", "href": "", "style": "primary", "align": "left" }),
    });
    page.blocks.push(Block {
        id: "blk_txt".into(),
        block_type: "heading".into(),
        props: serde_json::json!({ "text": "", "level": 9, "color": "red" }),
    });

    let dir = temp_dir("validate");
    let report = validate::validate_with_dir(&project, Some(&dir));
    assert!(report.errors.is_empty());
    let msgs: Vec<String> = report.warnings.iter().map(|w| w.message.clone()).collect();
    assert!(msgs.iter().any(|m| m.contains("找不到图片文件")), "{msgs:?}");
    assert!(msgs.iter().any(|m| m.contains("还没有设置链接地址")), "{msgs:?}");
    assert!(msgs.iter().any(|m| m.contains("标题级别")), "{msgs:?}");
    assert!(msgs.iter().any(|m| m.contains("十六进制颜色")), "{msgs:?}");
    assert!(report.warnings.iter().any(|w| w.block_id.as_deref() == Some("blk_img")));
    assert!(report.warnings.iter().any(|w| w.page_id.as_deref() == Some(page_id.as_str())));

    // 空图片地址 → 提示「还没有选择图片」
    let mut empty_img = project.clone();
    empty_img.pages[0].blocks = vec![Block {
        id: "blk_empty".into(),
        block_type: "image".into(),
        props: serde_json::json!({ "src": "", "width": "wide", "align": "center", "radius": 12 }),
    }];
    let report2 = validate::validate_with_dir(&empty_img, Some(&dir));
    assert!(report2
        .warnings
        .iter()
        .any(|w| w.message.contains("还没有选择图片")));
}

// ---------------------------------------------------------------------------
// 项目读写 / 图片导入
// ---------------------------------------------------------------------------

#[test]
fn project_create_open_save_roundtrip() {
    let root = temp_dir("create");
    let handle = project::create_project(&root, "小樱的小站", "sakura").unwrap();
    let dir = PathBuf::from(&handle.dir);
    assert!(dir.join("project.json").is_file());
    assert!(dir.join("assets").join("sakura-avatar.svg").is_file());
    assert!(dir.join("export").is_dir());
    assert_eq!(handle.project.name, "小樱的小站");
    assert_eq!(handle.project.pages.len(), 2);

    // 同名文件夹已存在且非空 → 报错
    let again = project::create_project(&root, "小樱的小站", "sakura");
    assert!(matches!(again, Err(e) if e.code == "already_exists"));

    // 名称里的非法字符会被清理
    let h2 = project::create_project(&root, "A/B:C*?", "mint").unwrap();
    assert!(h2.dir.ends_with("ABC"), "实际目录：{}", h2.dir);

    // 打开
    let mut opened = project::open_project(&dir).unwrap();
    assert_eq!(opened.project.id, handle.project.id);
    assert_eq!(opened.project.pages.len(), 2);
    // 直接传入 project.json 也能打开
    let opened2 = project::open_project(&dir.join("project.json")).unwrap();
    assert_eq!(opened2.dir, opened.dir);

    // 修改并保存
    opened.project.pages[0].blocks[0].props["text"] = serde_json::json!("改写后的标题");
    let res = project::save_project(&dir, &mut opened.project).unwrap();
    assert!(res.report.errors.is_empty());
    assert_eq!(res.updated_at, opened.project.updated_at);
    let reloaded = project::read_project_file(&dir).unwrap();
    assert_eq!(reloaded.pages[0].blocks[0].prop_str_or("text", ""), "改写后的标题");

    // 保存时校验失败 → 拒绝写入
    let mut broken = reloaded.clone();
    broken.pages.clear();
    let err = project::save_project(&dir, &mut broken).unwrap_err();
    assert_eq!(err.code, "validation");
    let still = project::read_project_file(&dir).unwrap();
    assert_eq!(still.pages.len(), 2);

    // 打开不存在的目录
    assert!(project::open_project(&root.join("nope")).is_err());
}

#[test]
fn import_asset_dedupes_and_sanitizes_names() {
    let root = temp_dir("import");
    let handle = project::create_project(&root, "导入测试", "mint").unwrap();
    let dir = PathBuf::from(&handle.dir);
    let src_dir = temp_dir("import-src");

    let photo = src_dir.join("My Photo.PNG");
    fs::write(&photo, b"fake-png-bytes-1").unwrap();
    let a1 = project::import_asset(&dir, &photo).unwrap();
    assert_eq!(a1.path, "assets/my-photo.png");
    assert_eq!(a1.name, "my-photo.png");
    assert_eq!(a1.size, 16);
    assert!(dir.join("assets").join("my-photo.png").is_file());

    // 相同内容再次导入 → 复用同一个文件
    let a2 = project::import_asset(&dir, &photo).unwrap();
    assert_eq!(a2.path, "assets/my-photo.png");

    // 同名但内容不同 → 自动追加 -2
    let photo2 = src_dir.join("sub").join("My Photo.PNG");
    fs::create_dir_all(photo2.parent().unwrap()).unwrap();
    fs::write(&photo2, b"fake-png-bytes-2-different").unwrap();
    let a3 = project::import_asset(&dir, &photo2).unwrap();
    assert_eq!(a3.path, "assets/my-photo-2.png");

    // 不支持的格式
    let bad = src_dir.join("note.txt");
    fs::write(&bad, b"hello").unwrap();
    let err = project::import_asset(&dir, &bad).unwrap_err();
    assert_eq!(err.code, "invalid");
    // 源文件不存在
    assert!(project::import_asset(&dir, &src_dir.join("nope.png")).is_err());

    // 文件名清洗规则
    assert_eq!(project::sanitize_asset_stem("Hello World!!"), "hello-world");
    assert_eq!(project::sanitize_asset_stem("   "), "image");
    assert_eq!(project::sanitize_asset_stem("头像 01"), "头像-01");
    assert_eq!(project::sanitize_folder_name("  a/b:c  "), "abc");
    assert_eq!(project::sanitize_folder_name("CON"), "CON-site");
}

// ---------------------------------------------------------------------------
// 导出
// ---------------------------------------------------------------------------

#[test]
fn export_writes_static_site() {
    let root = temp_dir("export");
    let handle = project::create_project(&root, "导出测试", "sakura").unwrap();
    let dir = PathBuf::from(&handle.dir);
    let out = root.join("out-site");

    let result = export::export_project(&dir, &handle.project, &out).unwrap();
    assert!(result.report.errors.is_empty());
    let names: Vec<&str> = result.files.iter().map(|f| f.path.as_str()).collect();
    assert!(names.contains(&"index.html"));
    assert!(names.contains(&"about.html"));
    assert!(names.contains(&"style.css"));
    assert!(names.contains(&"site.js"));
    assert!(names.contains(&"favicon.svg"));
    assert!(names.contains(&"assets/sakura-avatar.svg"));
    assert!(names.contains(&"assets/sakura-painting.svg"));
    // 模板素材共 4 个，全部被页面引用 → 全部导出
    assert!(names.contains(&"assets/sakura-game.svg"));
    assert!(names.contains(&"assets/sakura-room.svg"));
    assert_eq!(
        names.iter().filter(|n| n.starts_with("assets/")).count(),
        4,
        "{names:?}"
    );
    assert!(result.total_bytes > 0);
    assert!(result.index_html.ends_with("index.html"));
    assert!(out.join("index.html").is_file());
    assert!(out.join("assets").join("sakura-avatar.svg").is_file());

    let html = fs::read_to_string(out.join("index.html")).unwrap();
    assert!(html.contains("你好呀，我是小樱"));
    assert!(html.contains("href=\"about.html\""));
    let css = fs::read_to_string(out.join("style.css")).unwrap();
    assert!(css.contains("--primary: #ff6fa5"));
    assert!(!css.contains("{{THEME_VARS}}"));

    // 不能导出到项目根目录
    let err = export::export_project(&dir, &handle.project, &dir).unwrap_err();
    assert_eq!(err.code, "invalid");

    // 缺少图片文件时导出仍然成功，但给出提示
    fs::remove_file(dir.join("assets").join("sakura-avatar.svg")).unwrap();
    let out2 = root.join("out-site-2");
    let result2 = export::export_project(&dir, &handle.project, &out2).unwrap();
    assert!(result2
        .report
        .warnings
        .iter()
        .any(|w| w.message.contains("sakura-avatar.svg")));

    // 引用到的资源排序去重
    let assets = export::collect_referenced_assets(&handle.project);
    let mut sorted = assets.clone();
    sorted.sort();
    sorted.dedup();
    assert_eq!(assets, sorted);
}

// ---------------------------------------------------------------------------
// 本地预览服务
// ---------------------------------------------------------------------------

#[test]
fn preview_server_serves_rendered_pages_and_assets() {
    let root = temp_dir("preview");
    let handle = project::create_project(&root, "预览测试", "sakura").unwrap();
    let dir = PathBuf::from(&handle.dir);

    let manager = PreviewManager::default();
    let info = manager.start(&dir, &handle.project).unwrap();
    assert!(info.base_url.starts_with("http://127.0.0.1:"));
    assert_eq!(info.revision, 1);

    let (status, html) = http_get(&info.base_url, "/");
    assert_eq!(status, 200);
    assert!(html.contains("你好呀，我是小樱"));

    let (status, html_index) = http_get(&info.base_url, "/index.html");
    assert_eq!(status, 200);
    assert!(html_index.contains("你好呀，我是小樱"));

    let (status, about) = http_get(&info.base_url, "/about.html");
    assert_eq!(status, 200);
    assert!(about.contains("关于小樱"));

    let (status, css) = http_get(&info.base_url, "/style.css");
    assert_eq!(status, 200);
    assert!(css.contains("--primary: #ff6fa5"));

    let (status, js) = http_get(&info.base_url, "/site.js");
    assert_eq!(status, 200);
    assert!(js.contains("moesite:scroll"));

    let (status, icon) = http_get(&info.base_url, "/favicon.svg");
    assert_eq!(status, 200);
    assert!(icon.contains("<svg"));

    let (status, svg) = http_get(&info.base_url, "/assets/sakura-avatar.svg");
    assert_eq!(status, 200);
    assert!(svg.contains("<svg"));

    // 不存在的资源与路径穿越尝试
    let (status, _) = http_get(&info.base_url, "/assets/nope.png");
    assert_eq!(status, 404);
    let (status, _) = http_get(&info.base_url, "/assets/..%2Fproject.json");
    assert!(status == 400 || status == 404, "status={status}");
    let (status, _) = http_get(&info.base_url, "/nope.html");
    assert_eq!(status, 404);

    // 更新草稿后版本号递增，内容随之变化
    let mut updated = handle.project.clone();
    updated.pages[0].blocks[0].props["text"] = serde_json::json!("实时更新后的标题");
    let up = manager.update(&dir, &updated).unwrap();
    assert_eq!(up.revision, 2);
    assert!(up.report.errors.is_empty());
    let (status, html2) = http_get(&info.base_url, "/");
    assert_eq!(status, 200);
    assert!(html2.contains("实时更新后的标题"));

    manager.stop();
    // 停止后端口不可再访问
    assert!(TcpStream::connect(info.base_url.trim_start_matches("http://")).is_err());
}

// ---------------------------------------------------------------------------
// 最近项目
// ---------------------------------------------------------------------------

#[test]
fn recent_list_add_remove_and_persist() {
    let root = temp_dir("recent");
    let file = root.join("config").join("recent.json");
    assert!(recent::load(&file).is_empty());

    let handle = project::create_project(&root, "最近项目", "mint").unwrap();
    let mut entries = Vec::new();
    recent::add(
        &mut entries,
        RecentEntry {
            path: handle.dir.clone(),
            name: "最近项目".into(),
            opened_at: project::now_iso(),
        },
    );
    recent::add(
        &mut entries,
        RecentEntry {
            path: "Z:/nope".into(),
            name: "不存在".into(),
            opened_at: project::now_iso(),
        },
    );
    // 重复加入会提到最前面
    recent::add(
        &mut entries,
        RecentEntry {
            path: handle.dir.clone(),
            name: "最近项目改名".into(),
            opened_at: project::now_iso(),
        },
    );
    assert_eq!(entries.len(), 2);
    assert_eq!(entries[0].name, "最近项目改名");

    recent::save(&file, &entries).unwrap();
    let loaded = recent::load(&file);
    assert_eq!(loaded.len(), 2);

    let views = recent::to_views(loaded.clone());
    assert!(views.iter().any(|v| v.name == "最近项目改名" && v.exists));
    assert!(views.iter().any(|v| v.name == "不存在" && !v.exists));

    recent::remove(&mut entries, &handle.dir);
    assert_eq!(entries.len(), 1);

    // 最多保留 10 条
    let mut many = Vec::new();
    for i in 0..15 {
        recent::add(
            &mut many,
            RecentEntry {
                path: format!("C:/p/{i}"),
                name: format!("p{i}"),
                opened_at: String::new(),
            },
        );
    }
    assert_eq!(many.len(), 10);
    assert_eq!(many[0].name, "p14");

    // 损坏的 json → 返回空列表
    fs::write(&file, b"not json").unwrap();
    assert!(recent::load(&file).is_empty());
}

// ---------------------------------------------------------------------------
// 高自由度：html 区块 / 自定义 class 与 style / 全局自定义 CSS & JS
// ---------------------------------------------------------------------------

#[test]
fn render_supports_html_block_custom_style_and_global_code() {
    let (mut project, _) = templates::instantiate("blank", "自由度测试").unwrap();
    project.settings.show_header = true;
    project.settings.show_footer = true;
    project.settings.custom_css = ".marquee-x { animation: none; }".into();
    project.settings.custom_js = "console.log('</script> & hi');".into();
    {
        let page = &mut project.pages[0];
        page.blocks.push(Block {
            id: "blk_html".into(),
            block_type: "html".into(),
            props: serde_json::json!({
                "html": "<marquee class=\"marquee-x\">老 IE 也会动的文字</marquee>",
                "customClass": "legacy",
                "customStyle": "border: 2px dotted #333;"
            }),
        });
        page.blocks.push(Block {
            id: "blk_h".into(),
            block_type: "heading".into(),
            props: serde_json::json!({
                "text": "标题", "level": 1, "align": "center",
                "customClass": "my-title", "customStyle": "letter-spacing: 2px;"
            }),
        });
    }
    let report = validate::validate(&project);
    assert!(report.errors.is_empty(), "{:?}", report.errors);

    let html = render::render_page_html(&project, &project.pages[0]);
    // html 区块原样输出（不转义）
    assert!(html.contains("<marquee class=\"marquee-x\">老 IE 也会动的文字</marquee>"));
    // 逐块自定义 class / style 生效
    assert!(html.contains("block-html reveal legacy"));
    assert!(html.contains("data-block-id=\"blk_html\" style=\"border: 2px dotted #333;\""));
    assert!(html.contains("block-heading align-center reveal my-title"));
    assert!(html.contains("data-block-id=\"blk_h\" style=\"letter-spacing: 2px;\""));
    // 自定义 CSS / JS 注入，且 js 中的 </script> 被安全转义
    assert!(html.contains("<style id=\"custom-css\">"));
    assert!(html.contains(".marquee-x { animation: none; }"));
    assert!(html.contains("<script id=\"custom-js\">"));
    assert!(html.contains("<\\/script> & hi"));
    assert!(!html.contains("console.log('</script>"));

    // 空内容的 html 区块 → 给出提示
    let mut warn_project = project.clone();
    warn_project.pages[0].blocks.push(Block {
        id: "blk_empty_html".into(),
        block_type: "html".into(),
        props: serde_json::json!({ "html": "" }),
    });
    let r2 = validate::validate(&warn_project);
    assert!(r2.warnings.iter().any(|w| w.message.contains("自定义 HTML")));
    assert!(r2.errors.is_empty());
}

#[test]
fn render_supports_extended_blocks_and_box_freedom() {
    let (mut project, _) = templates::instantiate("blank", "扩展区块测试").unwrap();
    project.pages[0].blocks = vec![
        Block {
            id: "blk_list".into(),
            block_type: "list".into(),
            props: serde_json::json!({ "items": "第一项\n第二项", "ordered": true }),
        },
        Block {
            id: "blk_quote".into(),
            block_type: "quote".into(),
            props: serde_json::json!({ "text": "引用一句话", "cite": "某人" }),
        },
        Block {
            id: "blk_code".into(),
            block_type: "code".into(),
            props: serde_json::json!({ "code": "<b>hi</b>\nconsole.log(1)", "language": "html" }),
        },
        Block {
            id: "blk_video".into(),
            block_type: "video".into(),
            props: serde_json::json!({ "src": "https://example.com/a.mp4", "caption": "演示视频", "loop": true }),
        },
        Block {
            id: "blk_links".into(),
            block_type: "links".into(),
            props: serde_json::json!({ "items": "外部 | https://example.com" }),
        },
        Block {
            id: "blk_gallery".into(),
            block_type: "gallery".into(),
            props: serde_json::json!({ "items": "assets/a.png | 图一\nassets/b.png" }),
        },
        Block {
            id: "blk_spacer".into(),
            block_type: "spacer".into(),
            props: serde_json::json!({ "height": 72 }),
        },
        Block {
            id: "blk_heading".into(),
            block_type: "heading".into(),
            props: serde_json::json!({
                "text": "自由样式",
                "boxBg": "#eef8ff",
                "boxPadding": 20,
                "boxRadius": 24,
                "boxMarginTop": 12,
                "boxMarginBottom": 18,
                "boxMaxWidth": 620,
                "boxMinHeight": 240,
                "boxShadow": true,
                "boxBorder": "2px dashed #4fb8dc",
                "customClass": "fancy",
                "customStyle": "letter-spacing:1px;"
            }),
        },
    ];
    let page = &project.pages[0];
    let report = validate::validate(&project);
    assert!(report.errors.is_empty(), "{:?}", report.errors);
    let html = render::render_page_html(&project, page);
    assert!(html.contains("<ol class=\"md-list\"><li>第一项</li><li>第二项</li></ol>"));
    assert!(html.contains("block-quote"));
    assert!(html.contains("引用一句话"));
    assert!(html.contains("— 某人"));
    // 代码块内容会被转义（只有 html 区块才是原样输出）
    assert!(html.contains("&lt;b&gt;hi&lt;/b&gt;"));
    assert!(html.contains("class=\"code-block\" data-lang=\"html\""));
    assert!(html.contains("<video class=\"video-el\" src=\"https://example.com/a.mp4\""));
    assert!(html.contains("loop"));
    assert!(html.contains("演示视频"));
    assert!(html.contains("<a class=\"link-pill\" href=\"https://example.com\">外部</a>"));
    assert!(html.contains("class=\"gallery-grid\""));
    assert!(html.contains("class=\"gallery-item\""));
    assert!(html.contains("图一"));
    assert!(html.contains("style=\"height:72px\""));
    // 通用「外观自由度」样式与自定义样式同时生效
    assert!(html.contains("style=\"background:#eef8ff;padding:20px;border-radius:24px;margin-top:12px;margin-bottom:18px;width:100%;max-width:620px;margin-left:auto;margin-right:auto;min-height:240px;box-shadow:0 12px 32px rgba(20,40,60,.16);border:2px dashed #4fb8dc;letter-spacing:1px;\""));
    assert!(html.contains("block-heading align-left reveal fancy"));
    assert!(html.contains("data-block-id=\"blk_heading\""));
}

#[test]
fn render_supports_card_corner_radius() {
    let (mut project, _) = templates::instantiate("blank", "demo").unwrap();
    let page = &mut project.pages[0];
    page.blocks.clear();
    page.blocks.push(Block {
        id: "blk_card0".into(),
        block_type: "card".into(),
        props: serde_json::json!({ "title": "卡片", "text": "正文", "cardRadius": 0 }),
    });
    page.blocks.push(Block {
        id: "blk_card1".into(),
        block_type: "card".into(),
        props: serde_json::json!({ "title": "卡片2", "text": "正文", "cardRadius": 18 }),
    });
    page.blocks.push(Block {
        id: "blk_card2".into(),
        block_type: "card".into(),
        props: serde_json::json!({ "title": "卡片3", "text": "正文" }),
    });
    let html = render::render_page_html(&project, &project.pages[0]);
    assert!(html.contains("<article class=\"card card-vertical\" style=\"border-radius:0px;\">"));
    assert!(html.contains("<article class=\"card card-vertical\" style=\"border-radius:18px;\">"));
    assert!(html.contains("<article class=\"card card-vertical\">"));
}

#[test]
fn render_supports_colorblock_effect_and_button_js() {
    let (mut project, _) = templates::instantiate("blank", "demo").unwrap();
    let page = &mut project.pages[0];
    page.blocks.clear();
    page.blocks.push(Block {
        id: "blk_color".into(),
        block_type: "colorblock".into(),
        props: serde_json::json!({ "color": "#ffd6e7", "height": 180, "radius": 12 }),
    });
    page.blocks.push(Block {
        id: "blk_fx1".into(),
        block_type: "effect".into(),
        props: serde_json::json!({ "effect": "typewriter", "text": "你好呀 <Moe>" }),
    });
    page.blocks.push(Block {
        id: "blk_fx2".into(),
        block_type: "effect".into(),
        props: serde_json::json!({ "effect": "petals" }),
    });
    page.blocks.push(Block {
        id: "blk_btn_js".into(),
        block_type: "button".into(),
        props: serde_json::json!({ "label": "点我", "href": "#", "js": "alert('hi & bye');" }),
    });
    page.blocks.push(Block {
        id: "blk_btn_link".into(),
        block_type: "button".into(),
        props: serde_json::json!({ "label": "下载", "href": "https://example.com", "js": "console.log(1)" }),
    });

    let report = validate::validate(&project);
    assert!(report.errors.is_empty(), "{:?}", report.errors);

    let html = render::render_page_html(&project, &project.pages[0]);
    assert!(html.contains(
        "<div class=\"solid-colorbox\" style=\"background:#ffd6e7;min-height:180px;border-radius:12px;\"></div>"
    ));
    assert!(html.contains("class=\"fx-typewriter\" data-fx-effect=\"typewriter\""));
    assert!(html.contains("你好呀 &lt;Moe&gt;"));
    assert!(html.contains("class=\"fx-preset fx-preset-petals\" data-fx-effect=\"petals\""));
    // 无真实跳转的按钮：JS 写在 onclick 中并阻止默认跳转
    assert!(html.contains("onclick=\"alert(&#39;hi &amp; bye&#39;);\n;return false;\""));
    // 有真实跳转目标的按钮：JS 只绑定点击事件，不阻止跳转
    assert!(html.contains("href=\"https://example.com\" onclick=\"console.log(1)\""));

    // 未知特效类型给出提示，但不会报错
    let mut warn_project = project.clone();
    warn_project.pages[0].blocks.push(Block {
        id: "blk_fx_bad".into(),
        block_type: "effect".into(),
        props: serde_json::json!({ "effect": "unknown-kind" }),
    });
    let r2 = validate::validate(&warn_project);
    assert!(r2.errors.is_empty());
    assert!(r2.warnings.iter().any(|w| w.message.contains("未知的特效类型")));
}

#[test]
fn render_supports_custom_effect_preset_block() {
    let (mut project, _) = templates::instantiate("blank", "demo").unwrap();
    let page = &mut project.pages[0];
    page.blocks.clear();
    page.blocks.push(Block {
        id: "blk_fx_custom".into(),
        block_type: "effect".into(),
        props: serde_json::json!({
            "effect": "custom",
            "fxPresetId": "fxp_demo",
            "fxName": "星雨",
            "fxConfig": "{\"position\":\"click\",\"intensity\":8,\"particles\":[{\"shape\":\"star\",\"count\":30}]}"
        }),
    });
    let report = validate::validate(&project);
    assert!(report.errors.is_empty(), "{:?}", report.errors);
    assert!(!report.warnings.iter().any(|w| w.message.contains("未知的特效类型")));
    let html = render::render_page_html(&project, &project.pages[0]);
    assert!(html.contains("block-effect effect-custom reveal"));
    assert!(html.contains("data-fx-effect=\"custom\""));
    assert!(html.contains("data-fx-config=\"{&quot;position&quot;:&quot;click&quot;"));
}

#[test]
fn render_supports_button_visual_actions_and_animations() {
    let (mut project, _) = templates::instantiate("blank", "demo").unwrap();
    let page = &mut project.pages[0];
    page.blocks.clear();
    page.blocks.push(Block {
        id: "blk_btn_alert".into(),
        block_type: "button".into(),
        props: serde_json::json!({ "label": "提示", "href": "#", "action": "alert", "actionText": "你好呀 <Moe>" }),
    });
    page.blocks.push(Block {
        id: "blk_btn_fx".into(),
        block_type: "button".into(),
        props: serde_json::json!({
            "label": "彩纸", "href": "#", "action": "scrollTo", "actionTarget": "#about",
            "anim": "confetti", "animColor": "#ff6fa5"
        }),
    });
    page.blocks.push(Block {
        id: "blk_btn_custom".into(),
        block_type: "button".into(),
        props: serde_json::json!({
            "label": "自定义", "href": "#", "action": "alert", "anim": "bounce", "js": "console.log(1);"
        }),
    });
    let report = validate::validate(&project);
    assert!(report.errors.is_empty(), "{:?}", report.errors);
    let html = render::render_page_html(&project, &project.pages[0]);
    // 可视化点击逻辑：输出 data 属性，由站点脚本统一处理（无需写代码）
    assert!(html.contains(
        "<a class=\"btn btn-primary\" href=\"#\" data-btn-action=\"alert\" data-btn-action-text=\"你好呀 &lt;Moe&gt;\">"
    ));
    assert!(html.contains(
        "<a class=\"btn btn-primary\" href=\"#\" data-btn-action=\"scrollTo\" data-btn-target=\"#about\" data-btn-anim=\"confetti\" data-btn-anim-color=\"#ff6fa5\">"
    ));
    // 完全自定义 JS 优先，覆盖可视化逻辑 / 动画
    assert!(html.contains("onclick=\"console.log(1);\n;return false;\""));
    assert!(!html.contains("data-btn-action=\"alert\" data-btn-anim=\"bounce\""));

    // 校验提示：缺少目标选择器、无效的动作 / 动画
    let mut warn_project = project.clone();
    warn_project.pages[0].blocks.push(Block {
        id: "blk_bad".into(),
        block_type: "button".into(),
        props: serde_json::json!({ "label": "坏按钮", "href": "#", "action": "toggleVisible", "anim": "unknown" }),
    });
    let r2 = validate::validate(&warn_project);
    assert!(r2.errors.is_empty());
    assert!(r2.warnings.iter().any(|w| w.message.contains("目标选择器")));
    assert!(r2.warnings.iter().any(|w| w.message.contains("点击动画设置无效")));

    // 本体运动（颜色 / 大小 / 位置）可组合输出 data-motion-* 属性
    let mut motion_project = project.clone();
    motion_project.pages[0].blocks.clear();
    motion_project.pages[0].blocks.push(Block {
        id: "blk_motion".into(),
        block_type: "button".into(),
        props: serde_json::json!({
            "label": "运动按钮", "href": "#",
            "motionColor": true, "motionColorValue": "#ff6fa5", "motionColorMs": 700,
            "motionSize": true, "motionScale": 125, "motionSizeMs": 450,
            "motionPos": true, "motionMove": "shake", "motionDistance": 16, "motionPosMs": 520
        }),
    });
    let motion_html = render::render_page_html(&motion_project, &motion_project.pages[0]);
    assert!(motion_html.contains(
        "data-motion-color=\"#ff6fa5\" data-motion-color-ms=\"700\" data-motion-scale=\"125\" data-motion-scale-ms=\"450\" data-motion-move=\"shake\" data-motion-distance=\"16\" data-motion-move-ms=\"520\""
    ));

    // 组件积木逻辑：所有组件都可以带 data-interaction / data-interaction-on
    let mut logic_project = project.clone();
    logic_project.pages[0].blocks.clear();
    logic_project.pages[0].blocks.push(Block {
        id: "blk_card_logic".into(),
        block_type: "card".into(),
        props: serde_json::json!({
            "title": "会动的卡片", "text": "点我试试",
            "interactionTrigger": "click",
            "interactionJs": "await MoeSite.toggleTheme();\nMoeSite.motionColor(el, \"#ffb703\", 650);"
        }),
    });
    logic_project.pages[0].blocks.push(Block {
        id: "blk_head_visible".into(),
        block_type: "heading".into(),
        props: serde_json::json!({
            "text": "加载后出现",
            "interactionTrigger": "visible",
            "interactionJs": "MoeSite.alert(\"hi\");"
        }),
    });
    let logic_html = render::render_page_html(&logic_project, &logic_project.pages[0]);
    assert!(logic_html.contains(
        "data-interaction=\"await MoeSite.toggleTheme();&#10;MoeSite.motionColor(el, &quot;#ffb703&quot;, 650);\""
    ) || logic_html.contains(
        "data-interaction=\"await MoeSite.toggleTheme();\nMoeSite.motionColor(el, &quot;#ffb703&quot;, 650);\""
    ));
    assert!(logic_html.contains("data-interaction-on=\"click\""));
    assert!(logic_html.contains("data-interaction-on=\"visible\""));
}

#[test]
fn render_supports_free_position_and_button_direct_style() {
    let (mut project, _) = templates::instantiate("blank", "demo").unwrap();
    let page = &mut project.pages[0];
    page.blocks.clear();
    page.blocks.push(Block {
        id: "blk_btn".into(),
        block_type: "button".into(),
        props: serde_json::json!({
            "label": "点我", "href": "#", "style": "primary", "align": "free",
            "freeX": 30, "freeY": -12,
            "boxBg": "#ff6699", "boxPadding": 18, "boxRadius": 16,
            "btnWidth": 220, "btnHeight": 56,
            "boxBorder": "2px dashed #4fb8dc", "boxShadow": true,
            "color": "#ffffff", "fontSize": 18,
            "boxMarginTop": 10, "boxMarginBottom": 14
        }),
    });
    page.blocks.push(Block {
        id: "blk_head".into(),
        block_type: "heading".into(),
        props: serde_json::json!({
            "text": "自由标题", "color": "#123456", "fontSize": 40,
            "align": "center", "freeX": 5, "freeY": 6
        }),
    });
    let html = render::render_page_html(&project, &project.pages[0]);
    // 按钮：section 只保留间距与自由位移，外观 / 宽高 / 文字样式直接作用在按钮上
    assert!(html.contains("class=\"block block-button align-left reveal\""));
    assert!(html.contains("style=\"margin-top:10px;margin-bottom:14px;transform:translate(30px,-12px);position:relative;z-index:2;\""));
    assert!(html.contains("<a class=\"btn btn-primary\" href=\"#\" style=\"background:#ff6699;padding:18px;border-radius:16px;width:220px;height:56px;box-shadow:0 12px 32px rgba(20,40,60,.16);border:2px dashed #4fb8dc;color:#ffffff;font-size:18px;\">"));
    // 普通区块：文字颜色 + 字号
    assert!(html.contains("<h2 class=\"heading\" style=\"color:#123456;font-size:40px\">自由标题</h2>"));
    // 非 free 的 align 不会输出 transform
    assert!(!html.contains("transform:translate(5px,6px)"));
    assert!(html.contains("data-block-type=\"button\""));
    assert!(html.contains("data-free=\"1\""));
}

// ---------------------------------------------------------------------------
// FFI（供 .NET WPF 前端调用）
// ---------------------------------------------------------------------------

fn ffi_call(method: &str, payload: &str) -> serde_json::Value {
    use std::ffi::{CStr, CString};
    let m = CString::new(method).unwrap();
    let p = CString::new(payload).unwrap();
    let ptr = moesite_core::ffi::moesite_call(m.as_ptr(), p.as_ptr());
    let text = unsafe { CStr::from_ptr(ptr) }.to_string_lossy().into_owned();
    moesite_core::ffi::moesite_free(ptr);
    serde_json::from_str(&text).unwrap()
}

#[test]
fn ffi_dispatches_core_methods() {
    let list = ffi_call("templates.list", "{}");
    assert_eq!(list["ok"], true);
    assert_eq!(list["data"].as_array().unwrap().len(), 4);

    let root = temp_dir("ffi");
    let create_payload = serde_json::json!({
        "parentDir": root.to_string_lossy(),
        "name": "FFI测试",
        "templateId": "blank"
    })
    .to_string();
    let created = ffi_call("project.create", &create_payload);
    assert_eq!(created["ok"], true);
    let dir = created["data"]["dir"].as_str().unwrap().to_string();
    let project = created["data"]["project"].clone();
    assert_eq!(project["settings"]["showHeader"], false);

    // 保存
    let save_payload = serde_json::json!({ "dir": dir, "project": project }).to_string();
    let saved = ffi_call("project.save", &save_payload);
    assert_eq!(saved["ok"], true);
    assert!(saved["data"]["updatedAt"].is_string());

    // 校验：空白首页只有提示，没有错误
    let val = ffi_call("project.validate", &save_payload);
    assert_eq!(val["ok"], true);
    assert_eq!(val["data"]["errors"].as_array().unwrap().len(), 0);
    assert!(!val["data"]["warnings"].as_array().unwrap().is_empty());

    // 预览：start → update（版本号递增）→ 实际 HTTP 获取 → stop
    let ps = ffi_call("preview.start", &save_payload);
    assert_eq!(ps["ok"], true);
    let base = ps["data"]["baseUrl"].as_str().unwrap().to_string();
    assert!(base.starts_with("http://127.0.0.1:"));
    let pu = ffi_call("preview.update", &save_payload);
    assert_eq!(pu["ok"], true);
    assert_eq!(pu["data"]["revision"], 2);
    let (status, html) = http_get(&base, "/index.html");
    assert_eq!(status, 200);
    assert!(html.contains("page-blank"));
    assert_eq!(ffi_call("preview.stop", "{}")["ok"], true);

    // 导出
    let out = root.join("ffi-export");
    let ex_payload = serde_json::json!({
        "dir": dir, "project": project, "targetDir": out.to_string_lossy()
    })
    .to_string();
    let ex = ffi_call("export.run", &ex_payload);
    assert_eq!(ex["ok"], true, "{}", ex);
    assert!(out.join("index.html").is_file());

    // 最近项目：add → list → remove
    let rf = root.join("recent.json");
    let ra = ffi_call(
        "recent.add",
        &serde_json::json!({ "file": rf.to_string_lossy(), "path": dir, "name": "FFI测试" }).to_string(),
    );
    assert_eq!(ra["data"].as_array().unwrap().len(), 1);
    assert_eq!(ra["data"][0]["exists"], true);
    let rl = ffi_call(
        "recent.list",
        &serde_json::json!({ "file": rf.to_string_lossy() }).to_string(),
    );
    assert_eq!(rl["data"].as_array().unwrap().len(), 1);
    let rr = ffi_call(
        "recent.remove",
        &serde_json::json!({ "file": rf.to_string_lossy(), "path": dir }).to_string(),
    );
    assert_eq!(rr["data"].as_array().unwrap().len(), 0);

    // 错误分支：未知方法 / 打开不存在的项目 / 缺参数
    let bad = ffi_call("unknown.method", "{}");
    assert_eq!(bad["ok"], false);
    assert_eq!(bad["error"]["code"], "unknown_method");
    let missing = ffi_call(
        "project.open",
        &serde_json::json!({ "path": root.join("nope").to_string_lossy() }).to_string(),
    );
    assert_eq!(missing["ok"], false);
    let noparam = ffi_call("project.create", "{}");
    assert_eq!(noparam["ok"], false);
    assert_eq!(noparam["error"]["code"], "bad_request");
}
