using System.Text;
using System.Text.Json.Nodes;

namespace MoeSiteStudio;

/// <summary>用户通过「萌站积木 · 自定义特效」创建并保存的特效预设。</summary>
public sealed class FxPreset
{
    public string Id = "";
    public string Name = "";
    public JsonArray Blocks;
    public JsonObject Config;
}

/// <summary>
/// 自定义特效预设仓库：保存在本机 %LOCALAPPDATA%\MoeSiteStudio\fx-presets.json，
/// 可在左侧「效果库」和任意组件的「可视化交互 → 特效」积木里直接调用。
/// </summary>
public static class FxPresetStore
{
    private static List<FxPreset> _items;
    private static bool _loaded;

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoeSiteStudio", "fx-presets.json");

    public static IReadOnlyList<FxPreset> All
    {
        get
        {
            EnsureLoaded();
            return _items;
        }
    }

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        _items = new List<FxPreset>();
        try
        {
            if (!File.Exists(FilePath)) return;
            if (JsonNode.Parse(File.ReadAllText(FilePath, Encoding.UTF8)) is not JsonArray arr) return;
            foreach (var node in arr)
            {
                if (node is not JsonObject o) continue;
                var preset = Parse(o);
                if (preset != null) _items.Add(preset);
            }
        }
        catch
        {
            // 预设文件损坏时忽略，避免影响编辑器启动
        }
    }

    public static void Reload()
    {
        _loaded = false;
        _items = null;
    }

    private static FxPreset Parse(JsonObject o)
    {
        var id = J.S(o, "id").Trim();
        var name = J.S(o, "name").Trim();
        if (id.Length == 0 || name.Length == 0) return null;
        var preset = new FxPreset
        {
            Id = id,
            Name = name,
            Blocks = (o["blocks"] as JsonArray)?.DeepClone() as JsonArray,
            Config = (o["config"] as JsonObject)?.DeepClone() as JsonObject ?? new JsonObject(),
        };
        return preset;
    }

    public static FxPreset Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var p in All) if (p.Id == id) return p;
        return null;
    }

    /// <summary>保存（id 为空时新建；已有 id 时更新名称 / 积木 / 配置）。</summary>
    public static FxPreset Save(string id, string name, JsonArray blocks, JsonObject config)
    {
        EnsureLoaded();
        var cleanName = (name ?? "").Trim();
        if (cleanName.Length == 0) cleanName = "我的特效";
        var existing = Find(id);
        if (existing == null)
        {
            existing = new FxPreset { Id = "fxp_" + Guid.NewGuid().ToString("N").Substring(0, 8) };
            _items.Add(existing);
        }
        existing.Name = cleanName;
        existing.Blocks = blocks?.DeepClone() as JsonArray ?? new JsonArray();
        existing.Config = config?.DeepClone() as JsonObject ?? new JsonObject();
        WriteAll();
        return existing;
    }

    public static void Delete(string id)
    {
        EnsureLoaded();
        var p = Find(id);
        if (p == null) return;
        _items.Remove(p);
        WriteAll();
    }

    private static void WriteAll()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var arr = new JsonArray();
            foreach (var p in _items)
            {
                var o = new JsonObject
                {
                    ["id"] = p.Id,
                    ["name"] = p.Name,
                    ["blocks"] = p.Blocks?.DeepClone() ?? new JsonArray(),
                    ["config"] = p.Config?.DeepClone() ?? new JsonObject(),
                };
                arr.Add(o);
            }
            File.WriteAllText(FilePath, arr.ToJsonString(new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }), Encoding.UTF8);
        }
        catch
        {
            // 写入失败不影响当前会话使用
        }
    }

    /// <summary>把预设配置序列化为可嵌入 JS 的紧凑 JSON。</summary>
    public static string CompactConfig(JsonNode config)
        => config == null ? "{}" : config.ToJsonString(Core.JsonOpts);
}
