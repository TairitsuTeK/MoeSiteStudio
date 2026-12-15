using System.Runtime.InteropServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MoeSiteStudio;

public class CoreException : Exception
{
    public string Code { get; }
    public CoreException(string code, string message) : base(message) { Code = code; }
}

/// <summary>Rust 核心（moesite_core.dll）的 P/Invoke 封装：所有文件读写、校验、渲染、导出、预览服务都在 Rust 端。</summary>
public static class Core
{
    [DllImport("moesite_core", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr moesite_call(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string method,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string payload);

    [DllImport("moesite_core", CallingConvention = CallingConvention.Cdecl)]
    private static extern void moesite_free(IntPtr ptr);

    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false,
    };

    public static JsonNode Call(string method, object payload)
    {
        var payloadJson = payload == null ? "{}" : JsonSerializer.Serialize(payload, JsonOpts);
        var ptr = moesite_call(method, payloadJson);
        string text;
        try
        {
            text = ptr == IntPtr.Zero ? "" : (Marshal.PtrToStringUTF8(ptr) ?? "");
        }
        finally
        {
            if (ptr != IntPtr.Zero) moesite_free(ptr);
        }

        JsonNode node;
        try
        {
            node = JsonNode.Parse(text);
        }
        catch
        {
            throw new CoreException("ffi", "核心返回了无法解析的数据");
        }

        if (node == null) throw new CoreException("ffi", "核心返回了空响应");
        var ok = node["ok"]?.GetValue<bool>() ?? false;
        if (!ok)
        {
            var err = node["error"];
            throw new CoreException(
                err?["code"]?.GetValue<string>() ?? "error",
                err?["message"]?.GetValue<string>() ?? "未知错误");
        }
        return node["data"];
    }
}

/// <summary>轻量诊断日志：写入 %LOCALAPPDATA%\MoeSiteStudio\app.log，出错时便于排查。</summary>
public static class Diag
{
    private static readonly object Gate = new();

    public static string LogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoeSiteStudio", "app.log");

    public static void Log(string message)
    {
        try
        {
            lock (Gate)
            {
                var dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // 日志失败不影响主流程
        }
    }
}

/// <summary>JsonNode 读写小工具。</summary>
public static class J
{
    public static string S(JsonNode n, string key, string def = "")
    {
        if (n is JsonObject o && o.TryGetPropertyValue(key, out var v) && v is JsonValue jv)
        {
            if (jv.TryGetValue<string>(out var s)) return s;
            if (jv.TryGetValue<bool>(out var b)) return b ? "true" : "false";
            if (jv.TryGetValue<double>(out var d)) return d.ToString("0.###");
        }
        return def;
    }

    public static bool B(JsonNode n, string key, bool def = true)
    {
        if (n is JsonObject o && o.TryGetPropertyValue(key, out var v) && v is JsonValue jv && jv.TryGetValue<bool>(out var b))
            return b;
        return def;
    }

    public static int I(JsonNode n, string key, int def = 0)
    {
        if (n is JsonObject o && o.TryGetPropertyValue(key, out var v) && v is JsonValue jv)
        {
            if (jv.TryGetValue<int>(out var i)) return i;
            if (jv.TryGetValue<double>(out var d)) return (int)Math.Round(d);
        }
        return def;
    }

    public static JsonArray Arr(JsonNode n, string key)
    {
        if (n is JsonObject o && o.TryGetPropertyValue(key, out var v) && v is JsonArray a) return a;
        return null;
    }

    public static JsonObject Obj(JsonNode n, string key)
    {
        if (n is JsonObject o && o.TryGetPropertyValue(key, out var v) && v is JsonObject so) return so;
        return null;
    }

    public static JsonObject SetStr(JsonObject o, string key, string value)
    {
        o[key] = value;
        return o;
    }
}
