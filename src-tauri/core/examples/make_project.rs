//! 测试/演示用：在指定父目录按模板创建一个项目文件夹，并输出项目路径。
//!
//! 用法：cargo run --example make_project -- <parentDir> <name> <templateId>

fn main() {
    let args: Vec<String> = std::env::args().collect();
    let parent = args.get(1).map(String::as_str).unwrap_or("D:/Code/tools/tmp");
    let name = args.get(2).map(String::as_str).unwrap_or("桌面版测试");
    let tpl = args.get(3).map(String::as_str).unwrap_or("blank");
    let handle = moesite_core::project::create_project(std::path::Path::new(parent), name, tpl)
        .expect("create_project failed");
    println!("{}", handle.dir);
}
