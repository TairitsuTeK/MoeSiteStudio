using System.Collections.Generic;

namespace MoeSiteStudio;

/// <summary>界面多语言：中文（默认）/ English。所有界面文字通过 L.T 查字典，未命中时回退中文。</summary>
public static partial class L
{
    public static string Lang { get; private set; } = "zh";
    public static bool IsEn => Lang == "en";

    private static readonly Dictionary<string, string> En = BuildEn();

    private static Dictionary<string, string> BuildEn()
    {
        var d = new Dictionary<string, string>();
        AddEn1(d);
        AddEn2(d);
        AddEn3(d);
        AddEn4(d);
        return d;
    }

    public static void SetLang(string lang)
    {
        Lang = string.Equals(lang, "en", System.StringComparison.OrdinalIgnoreCase) ? "en" : "zh";
    }

    public static string T(string zh)
    {
        if (string.IsNullOrEmpty(zh) || Lang != "en") return zh ?? "";
        return En.TryGetValue(zh, out var en) ? en : zh;
    }

    /// <summary>直接指定中英文（用于动态拼接文本）。</summary>
    public static string T(string zh, string en) => Lang == "en" ? en : zh;
}
