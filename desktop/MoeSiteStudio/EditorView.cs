using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace MoeSiteStudio;

/// <summary>
/// 编辑器主界面：左侧组件库 + 结构列表（拖拽添加/排序），中间是「预览页 + 组件详细设置」标签页工作区（标签栏在底部，中键关闭），
/// 右侧是「组件基础设置 / 站点设置」面板；单击组件在右侧预览基础设置，双击组件在中间打开详细设置标签页。
/// </summary>
public partial class EditorView : Grid
{
    private readonly MainWindow _win;
    private readonly string _dir;
    private readonly JsonObject _project;
    private readonly JsonObject _settings;
    private bool _dirty;
    private string _savedAt = "";
    private string _pageId = "";
    private string _blockId = "";
    private string _previewBase = "";
    private long _previewRev;
    private long _refreshKey;
    private string _justAddedId = "";
    private JsonObject _report;
    private string _device = "desktop";
    private bool _webviewReady;
    private bool _previewStarted;
    private bool _initialized;
    private bool _forceScrollReset;
    private bool _closed;
    private WebView2 _webview;
    private Border _webviewFrame;
    private TextBlock _urlText;
    private StackPanel _deviceHost;
    private ScrollViewer _blockListScroll;
    private StackPanel _blockListPanel;
    private TextBlock _blockListTitle;
    private TextBlock _blockListHint;
    private Border _dropLine;
    private readonly List<Border> _rowElements = new();
    private readonly List<int> _rowBlockIndices = new();
    private bool _effectsOnlyList;
    private readonly Dictionary<string, TextBlock> _rowSummaries = new();
    private StackPanel _pageTabsPanel;
    private StackPanel _siteHost;
    private StackPanel _basicHost;
    private ScrollViewer _siteScroll;
    private ScrollViewer _basicScroll;
    private StackPanel _rightTabHost;
    private string _rightMode = "block";
    private Grid _previewPageHost;
    private Border _detailPageHost;
    private StackPanel _workspaceTabsHost;
    private TextBlock _detailTitle;
    private WrapPanel _detailTabBar;
    private ContentControl _detailTabContent;
    private readonly List<TabItem> _detailTabItems = new();
    private int _detailTabIndex;
    private readonly List<string> _openTabs = new();
    private string _activeTab = "";
    private Button _issuesBtn;
    private TextBlock _issuesText;
    private TextBlock _saveState;
    private Button _saveBtn;
    private TextBox _nameBox;
    private bool _suppressName;
    private DispatcherTimer _previewTimer;
    private DispatcherTimer _silentTimer;
    private Point _dragStartPoint;
    private object _dragPayload;
    private FrameworkElement _dragTile;
    private Border _dragRow;
    private bool _suppressTileClick;
    private string _libraryTab = "components";
    private Grid _libraryTabBar;
    private StackPanel _libraryTilesHost;
    private TextBlock _libraryHint;

    public bool IsDirty => _dirty;

    public EditorView(MainWindow win, string dir, JsonNode projectNode)
        : this(win, dir, projectNode, false, "", "") { }

    public EditorView(MainWindow win, string dir, JsonNode projectNode, bool dirty, string savedAt, string pageId)
    {
        _win = win;
        _dir = dir;
        _project = projectNode?.DeepClone() as JsonObject ?? new JsonObject();
        _settings = _project["settings"] as JsonObject ?? new JsonObject();
        if (_project["settings"] == null) _project["settings"] = _settings;
        _savedAt = string.IsNullOrEmpty(savedAt) ? J.S(_project, "updatedAt") : savedAt;
        _dirty = dirty;
        _pageId = pageId ?? "";
        var pages = _project["pages"] as JsonArray;
        if (string.IsNullOrEmpty(_pageId) && pages != null)
            foreach (var p in pages)
                if (p is JsonObject po && J.B(po, "isHome", false)) { _pageId = J.S(po, "id"); break; }
        if (string.IsNullOrEmpty(_pageId) && pages != null && pages.Count > 0 && pages[0] is JsonObject first)
            _pageId = J.S(first, "id");

        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var top = BuildTopBar();
        SetRow(top, 0);
        Children.Add(top);
        var body = BuildBody();
        SetRow(body, 1);
        Children.Add(body);
        PreviewMouseMove += OnRootPreviewMouseMove;
        PreviewMouseLeftButtonUp += OnRootPreviewMouseLeftButtonUp;
        PreviewKeyDown += OnRootPreviewKeyDown;
        AllowDrop = true;
        DragOver += OnRootDragOver;
        Drop += OnRootDrop;

        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) };
        _previewTimer.Tick += async (s, e) => { _previewTimer.Stop(); await SyncPreviewAsync(true); };
        _silentTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(360) };
        _silentTimer.Tick += async (s, e) => { _silentTimer.Stop(); await SyncPreviewAsync(false); };

        RefreshPageTabs();
        RefreshBlockList();
        RefreshSitePanel();
        RefreshBasicPanel();
        RefreshWorkspaceTabs();
        ApplyRightMode();
        UpdateSaveState();
        UpdateIssuesUi();
        Loaded += OnLoaded;
    }

    /// <summary>界面设置（字号等）变更时用于重建编辑器：带回未保存的修改与当前页面。</summary>
    public (string Dir, JsonObject Project, bool Dirty, string SavedAt, string PageId) Snapshot()
        => (_dir, _project, _dirty, _savedAt, _pageId);

    /// <summary>界面设置重建前停用旧实例：停止定时器与预览服务。</summary>
    public void Deactivate()
    {
        _closed = true;
        _previewStarted = false;
        _previewTimer?.Stop();
        _silentTimer?.Stop();
        try { Core.Call("preview.stop", null); } catch { }
    }
}
