using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace MoeSiteStudio;

public partial class EditorView
{
    private Grid BuildPreviewArea()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var bar = new Border
        {
            Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(10, 6, 10, 6), Effect = Ui.Shadow(10, 2, 0.06),
        };
        var barGrid = new Grid();
        barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _deviceHost = new StackPanel { Orientation = Orientation.Horizontal };
        RebuildDeviceSeg();
        barGrid.Children.Add(_deviceHost);
        _urlText = Ui.Text("正在准备预览…", 11.5, Ui.BrMuted);
        _urlText.Margin = new Thickness(10, 0, 0, 0);
        _urlText.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(_urlText, 1);
        barGrid.Children.Add(_urlText);
        bar.Child = barGrid;
        grid.Children.Add(bar);

        var previewWrap = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        previewWrap.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        previewWrap.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var tipBorder = new Border { Background = Ui.BrPrimarySoft, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 0, 0, 8) };
        tipBorder.Child = Ui.Text("💡 单击文字直接修改 · 单击组件看右侧基础设置 · 双击组件打开详细设置 · 直接拖动预览里的组件可移动位置，拖左右边 / 底边 / 右下角可缩放 · 左侧组件可拖到结构列表或页面上", 11.5, Ui.BrPrimaryStrong, bold: true, wrap: true);
        previewWrap.Children.Add(tipBorder);

        _webview = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.White };
        // 注意：WebView2 是 HwndHost（原生子窗口），外层不要加 Effect/Opacity/Clip 等合成效果，
        // 否则 WPF 会把内容渲染到离屏位图，导致原生窗口区域显示为空白。
        _webviewFrame = new Border
        {
            Background = Brushes.White, BorderBrush = Ui.BrBorderStrong, BorderThickness = new Thickness(1),
            Child = _webview, HorizontalAlignment = HorizontalAlignment.Stretch, MaxWidth = 1040,
        };
        Grid.SetRow(_webviewFrame, 1);
        previewWrap.Children.Add(_webviewFrame);
        Grid.SetRow(previewWrap, 1);
        grid.Children.Add(previewWrap);
        return grid;
    }

    private void RebuildDeviceSeg()
    {
        if (_deviceHost == null) return;
        _deviceHost.Children.Clear();
        _deviceHost.Children.Add(Ui.Seg(_device, new[] { ("desktop", "🖥 桌面"), ("mobile", "📱 手机") }, v =>
        {
            _device = v;
            ApplyDevice();
            RebuildDeviceSeg();
        }));
    }

    private void ApplyDevice()
    {
        if (_webviewFrame == null) return;
        if (_device == "mobile")
        {
            _webviewFrame.Width = 392;
            _webviewFrame.MaxWidth = 392;
            _webviewFrame.HorizontalAlignment = HorizontalAlignment.Center;
        }
        else
        {
            _webviewFrame.Width = double.NaN;
            _webviewFrame.MaxWidth = 1040;
            _webviewFrame.HorizontalAlignment = HorizontalAlignment.Stretch;
        }
    }

    private void UpdateUrlText()
    {
        if (_urlText == null) return;
        if (string.IsNullOrEmpty(_previewBase))
        {
            _urlText.Text = "正在准备预览…";
            return;
        }
        _urlText.Text = (L.IsEn ? "Local preview · " : "本地预览 · ") + $"{_previewBase.Replace("http://", "")}/{PageFile(Page())}";
    }

    private async void RefreshPreview()
    {
        _previewTimer.Stop();
        await SyncPreviewAsync(true);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_initialized || _closed) return;
        _initialized = true;
        try
        {
            var udf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoeSiteStudio", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, udf);
            await _webview.EnsureCoreWebView2Async(env);
            var core = _webview.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            await core.AddScriptToExecuteOnDocumentCreatedAsync(Prefs.Lang == "en" ? "window.__wbEn = true;" : "window.__wbEn = false;");
            await core.AddScriptToExecuteOnDocumentCreatedAsync(Bridge.Js);
            await core.AddScriptToExecuteOnDocumentCreatedAsync(BridgeDrag.Js);
            core.WebMessageReceived += OnWebMessage;
            core.NavigationCompleted += OnNavCompleted;
            if (!_previewStarted)
            {
                var info = Core.Call("preview.start", new { dir = _dir, project = _project });
                _previewBase = J.S(info, "baseUrl");
                _previewRev = Number(info["revision"]);
                _previewStarted = true;
            }
            _webviewReady = true;
            Diag.Log($"webview ready, browser={core.Environment.BrowserVersionString}, preview={_previewBase}");
            UpdateUrlText();
            await NavigatePreviewAsync(0);
        }
        catch (Exception ex)
        {
            Diag.Log("preview init failed: " + ex);
            _win.Toast("预览初始化失败：" + ex.Message);
        }
    }

    private static long Number(JsonNode n)
    {
        if (n is JsonValue v)
        {
            if (v.TryGetValue<long>(out var l)) return l;
            if (v.TryGetValue<double>(out var d)) return (long)d;
            if (v.TryGetValue<int>(out var i)) return i;
        }
        return 0;
    }

    private async Task SyncPreviewAsync(bool reload)
    {
        if (!_previewStarted) return;
        try
        {
            var res = Core.Call("preview.update", new { dir = _dir, project = _project });
            var report = J.Obj(res, "report");
            if (report != null)
            {
                _report = report;
                UpdateIssuesUi();
            }
            if (!reload) return; // 静默同步：只刷新服务器内容与校验结果，不刷新页面（避免打断内联输入）
            _previewRev = Number(res["revision"]);
            if (_webviewReady)
            {
                double? scroll = _forceScrollReset ? 0 : null;
                _forceScrollReset = false;
                await NavigatePreviewAsync(scroll);
            }
        }
        catch (Exception ex)
        {
            _win.Toast("同步预览失败：" + ex.Message);
        }
    }

    private async Task NavigatePreviewAsync(double? scroll)
    {
        if (!_webviewReady || string.IsNullOrEmpty(_previewBase)) return;
        double useScroll = scroll ?? 0;
        if (scroll == null)
        {
            try
            {
                var r = await _webview.CoreWebView2.ExecuteScriptAsync("window.__wbScrollY ? window.__wbScrollY() : 0");
                if (double.TryParse(r, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)) useScroll = y;
            }
            catch { }
        }
        var url = $"{_previewBase}/{PageFile(Page())}?v={_previewRev}";
        if (_refreshKey > 0) url += $"&r={_refreshKey}";
        if (useScroll > 4) url += $"&_scroll={Math.Floor(useScroll)}";
        if (_justAddedId.Length > 0)
        {
            url += $"&added={Uri.EscapeDataString(_justAddedId)}";
            _justAddedId = "";
        }
        UpdateUrlText();
        try { _webview.CoreWebView2.Navigate(url); } catch { }
    }

    private string PageFile(JsonObject page)
    {
        if (page == null) return "index.html";
        if (J.B(page, "isHome", false)) return "index.html";
        var slug = J.S(page, "slug").Trim();
        var ok = slug.Length > 0 && slug != "index";
        if (ok)
        {
            foreach (var ch in slug)
            {
                if (!((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '-')) { ok = false; break; }
            }
        }
        if (ok && slug.EndsWith("-")) ok = false;
        if (ok) return slug + ".html";
        var sb = new System.Text.StringBuilder();
        foreach (var ch in J.S(page, "id"))
            if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '-') sb.Append(char.ToLowerInvariant(ch));
        var cleaned = sb.ToString().Trim('-');
        return (cleaned.Length == 0 ? "page-extra" : cleaned) + ".html";
    }

    private void OnNavCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
        {
            Diag.Log("navigation failed: " + e.WebErrorStatus);
            _win.Toast("预览加载失败：" + e.WebErrorStatus);
        }
        else if (e.IsSuccess)
        {
            Diag.Log("navigation ok, source=" + (_webview.CoreWebView2?.Source ?? ""));
        }
    }

    private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string raw;
        try { raw = e.TryGetWebMessageAsString(); } catch { return; }
        JsonNode msg;
        try { msg = JsonNode.Parse(raw); } catch { return; }
        if (msg == null) return;
        var type = J.S(msg, "type");
        var id = J.S(msg, "id");
        if (type == "select")
        {
            SelectBlock(string.IsNullOrEmpty(id) ? null : id, true);
        }
        else if (type == "open")
        {
            if (!string.IsNullOrEmpty(id))
            {
                SelectBlock(id, true);
                OpenDetailTabFor(id);
            }
        }
        else if (type == "addblock")
        {
            // 从组件库直接拖到预览页面上：由编辑桥 JS 捕获 drop 后发来
            var blockType = J.S(msg, "value");
            Diag.Log("drop webview: " + blockType);
            if (IsKnownBlockType(blockType))
            {
                var blocks = Blocks();
                if (blocks != null) AddBlock(blockType, blocks.Count);
            }
        }
        else if (type == "moveblock")
        {
            // 在预览页中直接拖动组件：由 BridgeDrag 脚本计算最终插入位置后发来
            var index = J.I(msg, "index", -1);
            Diag.Log($"preview moveblock: {id} -> {index}");
            if (!string.IsNullOrEmpty(id)) MoveBlockTo(id, index);
        }
        else if (type == "resizeblock")
        {
            // 在预览页中拖动边线 / 边角缩放组件：普通区块 → boxMaxWidth / boxMinHeight，按钮区块 → btnWidth / btnHeight
            var mw = J.I(msg, "maxWidth", -1);
            var mh = J.I(msg, "minHeight", -1);
            Diag.Log($"preview resizeblock: {id} w={mw} h={mh}");
            if (!string.IsNullOrEmpty(id)) ApplyPreviewResize(id, mw, mh);
        }
        else if (type == "freeblock")
        {
            // 「不对齐」自由位置组件直接拖动：写回 freeX / freeY
            var fx = J.I(msg, "x", 0);
            var fy = J.I(msg, "y", 0);
            Diag.Log($"preview freeblock: {id} x={fx} y={fy}");
            if (!string.IsNullOrEmpty(id)) ApplyPreviewFreeMove(id, fx, fy);
        }
        else if (type == "deleteblock")
        {
            // 在预览中选中组件后按 Delete 键：由编辑桥通知宿主删除
            if (!string.IsNullOrEmpty(id) && BlockById(id) != null)
            {
                Diag.Log("preview deleteblock: " + id);
                DeleteBlock(id);
            }
        }
        else if (type == "text" || type == "text-cancel")
        {
            var block = BlockById(id);
            if (block != null && type == "text")
            {
                var prop = J.S(msg, "prop");
                var value = J.S(msg, "value");
                if (prop != "text") value = value.Trim();
                var props = PropsOf(block);
                if (J.S(props, prop) != value)
                {
                    props[prop] = value;
                    MarkDirty();
                    UpdateRowSummary(id);
                    _silentTimer.Stop();
                    _silentTimer.Start();
                }
            }
            if (J.B(msg, "done", false))
            {
                _silentTimer.Stop();
                _ = SyncPreviewAsync(false);
                if (_activeTab.Length > 0) RebuildDetailTabs();
                RefreshBasicPanelSafe();
            }
        }
    }

    private void SelectBlock(string id, bool fromPreview)
    {
        var same = id == _blockId;
        _blockId = id;
        PaintBlockListSelection();
        if (!fromPreview && _webviewReady && _webview.CoreWebView2 != null && !string.IsNullOrEmpty(id))
        {
            var esc = id.Replace("\\", "\\\\").Replace("'", "\\'");
            _ = _webview.CoreWebView2.ExecuteScriptAsync($"window.__wbSelect && window.__wbSelect('{esc}')");
        }
        if (!string.IsNullOrEmpty(id) && (!same || _rightMode != "block"))
        {
            _rightMode = "block";
            ApplyRightMode();
        }
        if (!same || fromPreview) RefreshBasicPanel();
        if (!same && _activeTab.Length > 0 && _activeTab == id) RebuildDetailTabs();
    }

    private void SwitchPage(string pageId, string blockId = null)
    {
        if (pageId == _pageId)
        {
            if (blockId != null) SelectBlock(blockId, false);
            return;
        }
        _pageId = pageId;
        _blockId = blockId ?? "";
        CloseAllDetailTabs();
        RefreshPageTabs();
        RefreshBlockList();
        RefreshBasicPanelSafe();
        _forceScrollReset = true;
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void MarkDirty()
    {
        if (!_dirty)
        {
            var caller = new System.Diagnostics.StackTrace(1, false).GetFrame(0)?.GetMethod()?.Name ?? "?";
            Diag.Log("first dirty from: " + caller);
        }
        _dirty = true;
        UpdateSaveState();
    }

    private void UpdateSaveState()
    {
        if (_saveState == null) return;
        _saveState.Text = _dirty ? "● 未保存" : (_savedAt.Length > 0 ? "✓ 已保存" : "");
        _saveState.Foreground = _dirty ? Ui.BrWarn : Ui.BrOk;
        if (_saveBtn != null) _saveBtn.Content = _dirty ? "💾 保存 *" : "💾 保存";
    }

    private void UpdateIssuesUi()
    {
        if (_issuesText == null) return;
        var errors = (_report != null && J.Arr(_report, "errors") is JsonArray ea) ? ea.Count : 0;
        var warns = (_report != null && J.Arr(_report, "warnings") is JsonArray wa) ? wa.Count : 0;
        if (errors > 0)
        {
            _issuesText.Text = $"⚠ {errors} 个错误" + (warns > 0 ? $" · {warns} 提示" : "");
            _issuesText.Foreground = Ui.BrDanger;
        }
        else if (warns > 0)
        {
            _issuesText.Text = $"💡 {warns} 条提示";
            _issuesText.Foreground = Ui.BrWarn;
        }
        else
        {
            _issuesText.Text = "✓ 检查通过";
            _issuesText.Foreground = Ui.BrOk;
        }
    }

    private void ShowIssues()
    {
        var panel = new StackPanel { Width = 400 };
        var title = new TextBlock { Text = "校验结果", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Ui.BrText, Margin = new Thickness(12, 10, 12, 4) };
        panel.Children.Add(title);
        var list = new StackPanel();
        System.Windows.Controls.Primitives.Popup popup = null;
        int total = 0;
        void AddGroup(string key, string label, Brush fg, Brush bg)
        {
            var arr = _report != null ? J.Arr(_report, key) : null;
            if (arr == null) return;
            foreach (var it in arr)
            {
                if (it is not JsonObject issue) continue;
                total++;
                var captured = issue;
                var btn = new Button
                {
                    Content = $"{label}：{J.S(captured, "message")}", Background = bg, Foreground = fg, BorderThickness = new Thickness(0),
                    Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 4), HorizontalContentAlignment = HorizontalAlignment.Left,
                    FontSize = 12, Cursor = System.Windows.Input.Cursors.Hand, FontWeight = FontWeights.SemiBold,
                };
                btn.Click += (s, e) =>
                {
                    if (popup != null) popup.IsOpen = false;
                    JumpIssue(captured);
                };
                list.Children.Add(btn);
            }
        }
        AddGroup("errors", "❌ 错误", Ui.BrDanger, Ui.BrDangerBg);
        AddGroup("warnings", "💡 提示", Ui.BrWarn, Ui.BrWarnBg);
        if (total == 0)
        {
            var ok = Ui.Text("✓ 检查通过，没有发现问题～", 12.5, Ui.BrOk);
            ok.Margin = new Thickness(12, 4, 12, 10);
            list.Children.Add(ok);
        }
        else
        {
            var tip = Ui.Text("点任意一条可跳转到对应的页面 / 区块", 10.5, Ui.BrFaint);
            tip.Margin = new Thickness(12, 2, 12, 8);
            list.Children.Add(tip);
        }
        panel.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 340, Content = list, Margin = new Thickness(4, 0, 4, 6) });
        popup = new System.Windows.Controls.Primitives.Popup
        {
            Child = new Border
            {
                Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
                Child = panel, Effect = Ui.Shadow(16, 2, 0.18), Margin = new Thickness(0, 4, 0, 0),
            },
            StaysOpen = false,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
            PlacementTarget = _issuesBtn,
            AllowsTransparency = true,
            IsOpen = true,
        };
    }

    private void JumpIssue(JsonObject issue)
    {
        var pageId = J.S(issue, "pageId");
        var blockId = J.S(issue, "blockId");
        if (!string.IsNullOrEmpty(pageId) && pageId != _pageId)
        {
            SwitchPage(pageId, string.IsNullOrEmpty(blockId) ? null : blockId);
            return;
        }
        SelectBlock(string.IsNullOrEmpty(blockId) ? null : blockId, false);
    }

    public bool SaveNow()
    {
        try
        {
            var res = Core.Call("project.save", new { dir = _dir, project = _project });
            var updatedAt = J.S(res, "updatedAt");
            if (updatedAt.Length > 0)
            {
                _savedAt = updatedAt;
                _project["updatedAt"] = updatedAt;
            }
            var report = J.Obj(res, "report");
            if (report != null)
            {
                _report = report;
                UpdateIssuesUi();
            }
            _dirty = false;
            UpdateSaveState();
            _win.Toast("✓ 已保存");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(_win, "保存失败：" + ex.Message, "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    public JsonNode ExportTo(string targetDir)
    {
        if (_dirty && !SaveNow()) throw new CoreException("save", "保存失败，已取消导出");
        var res = Core.Call("export.run", new { dir = _dir, project = _project, targetDir });
        var report = J.Obj(res, "report");
        if (report != null)
        {
            _report = report;
            UpdateIssuesUi();
        }
        return res;
    }
}
