using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    private void RebuildDetailTabs()
    {
        if (_detailTabBar == null) return;
        var block = BlockById(_activeTab.Length > 0 ? _activeTab : _blockId);
        if (block == null) return;
        var meta = MetaOf(J.S(block, "type"));
        if (_detailTitle != null)
            _detailTitle.Text = L.IsEn
                ? $"🧩 {L.T(meta.Label)} · Details ({L.T(meta.Hint)})"
                : $"🧩 {meta.Label} · 详细设置（{meta.Hint}）";
        _detailTabItems.Clear();
        _detailTabItems.AddRange(BuildBlockTabs(block));
        RenderDetailTabs(0);
    }

    /// <summary>渲染自定义详细设置标签胶囊（自动换行不重叠）并切换内容区域。</summary>
    private void RenderDetailTabs(int index)
    {
        if (_detailTabBar == null || _detailTabContent == null) return;
        if (_detailTabItems.Count == 0)
        {
            _detailTabBar.Children.Clear();
            _detailTabContent.Content = null;
            return;
        }
        _detailTabIndex = Math.Clamp(index, 0, _detailTabItems.Count - 1);
        _detailTabBar.Children.Clear();
        for (int i = 0; i < _detailTabItems.Count; i++)
        {
            var idx = i;
            var active = i == _detailTabIndex;
            var rawHeader = _detailTabItems[i].Header?.ToString() ?? "";
            var tb = new TextBlock
            {
                Text = L.T(rawHeader), FontSize = 12.5 * Ui.FontScale,
                FontWeight = active ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = active ? Ui.BrPrimaryStrong : Ui.BrText, VerticalAlignment = VerticalAlignment.Center,
            };
            var pill = new Border
            {
                Child = tb, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(9),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = active ? Ui.BrPrimarySoft : Brushes.Transparent,
                BorderBrush = active ? Ui.BrPrimary : Brushes.Transparent, BorderThickness = new Thickness(1),
            };
            pill.MouseLeftButtonDown += (s, e) => { e.Handled = true; RenderDetailTabs(idx); };
            pill.MouseEnter += (s, e) => { if (!active) pill.Background = Ui.BrHover; };
            pill.MouseLeave += (s, e) => { if (!active) pill.Background = Brushes.Transparent; };
            Ui.AddHoverScale(pill, 1.04, 120);
            _detailTabBar.Children.Add(pill);
        }
        _detailTabContent.Content = _detailTabItems[_detailTabIndex].Content;
    }

    /// <summary>预览里直接拖动缩放后同步详细设置里的数值，同时保持当前选中的标签页不跳回第一个。</summary>
    private void RefreshDetailKeepTabIfOpen()
    {
        if (_detailTabBar == null || _activeTab.Length == 0) return;
        if (BlockById(_activeTab) == null) return;
        var idx = _detailTabIndex;
        RebuildDetailTabs();
        if (idx > 0) RenderDetailTabs(idx);
    }

    private static TabItem Tab(string header, params UIElement[] fields)
    {
        var sp = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
        foreach (var f in fields) sp.Children.Add(f);
        return new TabItem
        {
            Header = header,
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = sp, Padding = new Thickness(0, 0, 6, 0),
            },
        };
    }

    private void PatchProp(string key, object value)
    {
        var block = BlockById(_blockId);
        if (block == null) return;
        SetProp(PropsOf(block), key, value);
        MarkDirty();
        UpdateRowSummary(_blockId);
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void PatchSetting(string key, object value)
    {
        if (_settings == null) return;
        SetProp(_settings, key, value);
        MarkDirty();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private static void SetProp(JsonObject obj, string key, object value)
    {
        switch (value)
        {
            case string s: obj[key] = s; break;
            case bool b: obj[key] = b; break;
            case int i: obj[key] = i; break;
            case long l: obj[key] = l; break;
            case double d: obj[key] = d; break;
            default: obj[key] = value?.ToString() ?? ""; break;
        }
    }

    private JsonObject ThemeObj()
    {
        if (_settings["theme"] is JsonObject th) return th;
        var nt = new JsonObject
        {
            ["preset"] = "aqua", ["mode"] = "light", ["primary"] = "#4fb8dc", ["accent"] = "#6f8cff",
            ["background"] = "#f2fbfe", ["surface"] = "#ffffff", ["text"] = "#1f4252", ["muted"] = "#6c93a4", ["font"] = "rounded",
        };
        _settings["theme"] = nt;
        return nt;
    }

    private string ThemePrimary() => J.S(ThemeObj(), "primary", "#4fb8dc");

    private static (string, string)[] AlignOptions() => new[] { ("left", "左对齐"), ("center", "居中"), ("right", "右对齐"), ("free", "不对齐") };
}
