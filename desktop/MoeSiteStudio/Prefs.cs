using System.Globalization;
using System.Text.Json.Nodes;

namespace MoeSiteStudio;

/// <summary>应用自身的界面偏好设置（深浅色、界面字号、代码编辑器字号），保存在本机，不写入项目文件。</summary>
public static class Prefs
{
    public static bool Dark { get; set; }
    public static double UiScale { get; set; } = 1.0;
    public static double CodeFontSize { get; set; } = 13.0;
    public static string Lang { get; set; } = "zh";

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoeSiteStudio", "prefs.json");

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            if (JsonNode.Parse(File.ReadAllText(FilePath)) is not JsonObject node) return;
            Dark = J.B(node, "dark", false);
            double.TryParse(J.S(node, "uiScale", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out var scale);
            double.TryParse(J.S(node, "codeFontSize", "13"), NumberStyles.Float, CultureInfo.InvariantCulture, out var fs);
            UiScale = Math.Clamp(scale <= 0 ? 1.0 : scale, 0.85, 1.3);
            CodeFontSize = Math.Clamp(fs <= 0 ? 13.0 : fs, 10, 22);
            Lang = J.S(node, "lang", "zh") == "en" ? "en" : "zh";
        }
        catch
        {
            // 配置损坏时使用默认值
        }
    }

    public static void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var node = new JsonObject { ["dark"] = Dark, ["uiScale"] = UiScale, ["codeFontSize"] = CodeFontSize, ["lang"] = Lang };
            File.WriteAllText(FilePath, node.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // 保存失败不影响使用
        }
    }

    public static void Apply()
    {
        L.SetLang(Lang);
        Ui.ApplyTheme(Dark);
        Ui.SetFontScale(UiScale);
    }
}
