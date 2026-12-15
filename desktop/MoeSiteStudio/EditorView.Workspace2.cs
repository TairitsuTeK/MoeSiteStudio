using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    private void SwitchWorkspace(string id)
    {
        if (!string.IsNullOrEmpty(id) && !_openTabs.Contains(id)) return;
        _activeTab = id ?? "";
        ApplyWorkspaceVisibility();
        if (_activeTab.Length > 0)
        {
            _blockId = _activeTab;
            PaintBlockListSelection();
            RebuildDetailTabs();
            // 中间已经是完整详细设置页，右侧自动切到站点设置，避免与基础设置重复显示
            if (_rightMode != "site")
            {
                _rightMode = "site";
                ApplyRightMode();
            }
        }
        else
        {
            if (_webviewReady && _webview?.CoreWebView2 != null && !string.IsNullOrEmpty(_blockId))
            {
                var esc = _blockId.Replace("\\", "\\\\").Replace("'", "\\'");
                _ = _webview.CoreWebView2.ExecuteScriptAsync($"window.__wbSelect && window.__wbSelect('{esc}')");
            }
            if (!string.IsNullOrEmpty(_blockId) && _rightMode != "block")
            {
                _rightMode = "block";
                ApplyRightMode();
                RefreshBasicPanel();
            }
        }
        RefreshWorkspaceTabs();
    }

    private void ApplyWorkspaceVisibility()
    {
        var preview = _activeTab.Length == 0;
        if (_previewPageHost != null) _previewPageHost.Visibility = preview ? Visibility.Visible : Visibility.Collapsed;
        if (_detailPageHost != null) _detailPageHost.Visibility = preview ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OpenDetailTabFor(string id)
    {
        if (BlockById(id) == null) return;
        if (!_openTabs.Contains(id)) _openTabs.Add(id);
        _blockId = id;
        PaintBlockListSelection();
        SwitchWorkspace(id);
    }

    private void CloseDetailTab(string id)
    {
        var idx = _openTabs.IndexOf(id);
        if (idx >= 0) _openTabs.RemoveAt(idx);
        if (_activeTab == id)
        {
            var next = _openTabs.Count == 0 ? "" : _openTabs[Math.Min(idx, _openTabs.Count - 1)];
            SwitchWorkspace(next);
        }
        else
        {
            RefreshWorkspaceTabs();
        }
    }

    /// <summary>删除区块 / 切换页面后清理已经失效的详细设置标签页。</summary>
    private void PruneDetailTabs()
    {
        _openTabs.RemoveAll(id => BlockById(id) == null);
        if (_activeTab.Length > 0 && !_openTabs.Contains(_activeTab)) _activeTab = "";
        ApplyWorkspaceVisibility();
        RefreshWorkspaceTabs();
    }

    private void CloseAllDetailTabs()
    {
        _openTabs.Clear();
        _activeTab = "";
        ApplyWorkspaceVisibility();
        RefreshWorkspaceTabs();
    }
}
