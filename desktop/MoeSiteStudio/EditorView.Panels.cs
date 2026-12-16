using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    private Border BuildTopBar()
    {
        var grid = new Grid { Margin = new Thickness(12, 8, 12, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(Ui.Btn("← 首页", false, LeaveEditor));
        var dot = new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(10), Background = Ui.BrGrad, Margin = new Thickness(10, 0, 8, 0),
            Child = new TextBlock { Text = "✦", Foreground = Brushes.White, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        left.Children.Add(dot);
        _nameBox = Ui.Input(J.S(_project, "name"), t =>
        {
            if (_suppressName) return;
            _project["name"] = t;
            MarkDirty();
        });
        _nameBox.Width = 190;
        _nameBox.FontWeight = FontWeights.SemiBold;
        _nameBox.ToolTip = "项目名称";
        left.Children.Add(_nameBox);
        grid.Children.Add(left);

        var mid = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 8, 0) };
        _pageTabsPanel = new StackPanel { Orientation = Orientation.Horizontal };
        mid.Children.Add(_pageTabsPanel);
        var addPage = Ui.Btn("＋ 页面", false, AddPage, small: true);
        addPage.Margin = new Thickness(4, 0, 0, 0);
        addPage.ToolTip = "新建一个页面（会自动出现在顶部导航里）";
        mid.Children.Add(addPage);
        var midScroll = new ScrollViewer
        {
            Content = mid, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalAlignment = VerticalAlignment.Center, Focusable = false, ClipToBounds = true,
        };
        Grid.SetColumn(midScroll, 1);
        grid.Children.Add(midScroll);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _saveState = Ui.Text("", 11.5, Ui.BrOk, bold: true);
        _saveState.Margin = new Thickness(0, 0, 10, 0);
        right.Children.Add(_saveState);
        _issuesBtn = Ui.Btn("", false, ShowIssues);
        _issuesBtn.Margin = new Thickness(0, 0, 8, 0);
        _issuesText = Ui.Text("✓ 检查通过", 12.5, Ui.BrOk, bold: true);
        _issuesBtn.Content = _issuesText;
        right.Children.Add(_issuesBtn);
        var settingsBtn = Ui.Btn("⚙ 设置", false, () => SettingsDialog.Show(_win), small: true);
        settingsBtn.Margin = new Thickness(0, 0, 8, 0);
        settingsBtn.ToolTip = L.T("编辑器设置：深浅色模式、界面字号、代码编辑器字号");
        right.Children.Add(settingsBtn);
        _saveBtn = Ui.Btn("💾 保存", false, () => SaveNow());
        _saveBtn.Margin = new Thickness(0, 0, 8, 0);
        right.Children.Add(_saveBtn);
        right.Children.Add(Ui.Btn("📦 导出网站", true, () => new ExportDialog(this, _win, _dir).ShowDialog()));
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);

        // 顶栏使用与页面一致的背景且不要底部分隔线，和窗口标题栏 / 内容区融合
        return new Border { Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(0), Child = grid };
    }

    private void RefreshPageTabs()
    {
        if (_pageTabsPanel == null) return;
        _pageTabsPanel.Children.Clear();
        var pages = Pages;
        if (pages == null) return;
        foreach (var pn in pages)
        {
            if (pn is not JsonObject p) continue;
            var pid = J.S(p, "id");
            var title = J.S(p, "title", "未命名页面");
            var active = pid == _pageId;
            var tabBtn = Ui.Btn((J.B(p, "isHome", false) ? "🏠 " : "📄 ") + title, active, () => SwitchPage(pid), small: true);
            tabBtn.Margin = new Thickness(0, 0, 4, 0);
            tabBtn.ToolTip = L.T("左键切换页面 · 右键重命名 / 删除");
            tabBtn.ContextMenu = BuildPageContextMenu(p);
            if (active)
            {
                tabBtn.Background = Ui.BrGrad;
                tabBtn.Foreground = Brushes.White;
                tabBtn.BorderBrush = Brushes.Transparent;
            }
            _pageTabsPanel.Children.Add(tabBtn);
            if (active && !J.B(p, "isHome", false))
            {
                var del = Ui.Btn("✕", false, () => DeletePage(p), small: true);
                del.Margin = new Thickness(0, 0, 6, 0);
                del.ToolTip = "删除当前页面";
                _pageTabsPanel.Children.Add(del);
            }
        }
    }

    /// <summary>页面标签的右键菜单：重命名（以及非首页的删除）。</summary>
    private ContextMenu BuildPageContextMenu(JsonObject page)
    {
        var menu = new ContextMenu();
        var rename = new MenuItem { Header = L.T("✎ 重命名页面") };
        rename.Click += (s, e) => RenamePage(page);
        menu.Items.Add(rename);
        if (!J.B(page, "isHome", false))
        {
            var del = new MenuItem { Header = L.T("🗑 删除页面") };
            del.Click += (s, e) => DeletePage(page);
            menu.Items.Add(del);
        }
        return menu;
    }

    private static string Slugify(string title)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in (title ?? "").ToLowerInvariant())
        {
            if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) sb.Append(ch);
            else if ((ch == ' ' || ch == '-' || ch == '_') && sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
        }
        var s = sb.ToString().Trim('-');
        if (s.Length == 0) s = "p" + Guid.NewGuid().ToString("N").Substring(0, 5);
        if (s == "index") s = "home-" + Guid.NewGuid().ToString("N").Substring(0, 4);
        if (s.Length > 32) s = s.Substring(0, 32).Trim('-');
        return s;
    }

    private string UniqueSlug(string slug)
    {
        var used = new HashSet<string>();
        var pages = Pages;
        if (pages != null)
            foreach (var pn in pages)
                if (pn is JsonObject p) used.Add(J.S(p, "slug"));
        var baseSlug = slug;
        var i = 2;
        while (used.Contains(slug)) slug = baseSlug + "-" + i++;
        return slug;
    }

    private void AddPage()
    {
        var title = Dlg.Prompt(_win, "新建页面", "页面标题（例如：关于我 / 我的作品）", "新页面");
        if (string.IsNullOrEmpty(title)) return;
        var pages = Pages;
        if (pages == null) return;
        var newId = "pg_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        var page = new JsonObject
        {
            ["id"] = newId, ["title"] = title, ["slug"] = UniqueSlug(Slugify(title)),
            ["isHome"] = false, ["blocks"] = new JsonArray(),
        };
        pages.Add(page);
        MarkDirty();
        RefreshPageTabs();
        SwitchPage(newId);
        _win.Toast($"已新建页面「{title}」");
    }

    private void RenamePage(JsonObject page)
    {
        var title = Dlg.Prompt(_win, "重命名页面", "新的页面标题", J.S(page, "title"));
        if (string.IsNullOrEmpty(title)) return;
        page["title"] = title;
        MarkDirty();
        RefreshPageTabs();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void DeletePage(JsonObject page)
    {
        var pages = Pages;
        if (pages == null || pages.Count <= 1) return;
        if (!Dlg.Confirm(_win, "删除页面", $"确定删除页面「{J.S(page, "title")}」吗？页面里的内容会一起删除。")) return;
        pages.Remove(page);
        MarkDirty();
        RefreshPageTabs();
        var first = pages.Count > 0 ? pages[0] as JsonObject : null;
        SwitchPage(J.S(first, "id"));
        _win.Toast("页面已删除");
    }

    private bool ConfirmLeave()
    {
        if (!_dirty) return true;
        var r = Dlg.AskUnsaved(_win, "还有未保存的修改", "当前项目还有未保存的修改，要先保存再返回首页吗？",
            "保存并返回", "不保存返回", "继续编辑");
        if (r == UnsavedChoice.Cancel) return false;
        if (r == UnsavedChoice.Save) return SaveNow();
        return true;
    }

    private void LeaveEditor()
    {
        if (!ConfirmLeave()) return;
        _previewStarted = false;
        _previewTimer.Stop();
        _silentTimer.Stop();
        try { Core.Call("preview.stop", null); } catch { }
        _win.ShowLanding();
    }

    private Grid BuildBody()
    {
        var body = new Grid { Margin = new Thickness(12) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(276) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(318) });

        var left = new Grid();
        left.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        left.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var lib = Ui.Panel(BuildLibrary(), 10, 16);
        lib.Margin = new Thickness(0, 0, 0, 10);
        left.Children.Add(lib);
        var list = Ui.Panel(BuildBlockList(), 10, 16);
        Grid.SetRow(list, 1);
        left.Children.Add(list);
        body.Children.Add(left);

        var center = BuildWorkspace();
        center.Margin = new Thickness(12, 0, 12, 0);
        Grid.SetColumn(center, 1);
        body.Children.Add(center);

        var right = BuildRightPanel();
        Grid.SetColumn(right, 2);
        body.Children.Add(right);
        return body;
    }

    private UIElement BuildLibrary()
    {
        var sp = new StackPanel();
        // 顶部标签页：组件库 / 效果库（点击切换）
        _libraryTabBar = new Grid { Margin = new Thickness(0, 0, 0, 7) };
        _libraryTabBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _libraryTabBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sp.Children.Add(_libraryTabBar);
        _libraryHint = Ui.Text("", 10.5, Ui.BrMuted);
        _libraryHint.Margin = new Thickness(2, 0, 0, 5);
        _libraryHint.TextTrimming = TextTrimming.CharacterEllipsis;
        sp.Children.Add(_libraryHint);
        _libraryTilesHost = new StackPanel();
        sp.Children.Add(_libraryTilesHost);
        RefreshLibrary();
        return sp;
    }

    private void RefreshLibrary()
    {
        if (_libraryTabBar == null || _libraryTilesHost == null) return;
        _libraryTabBar.Children.Clear();
        var compTab = Ui.Btn("🧩 组件库", _libraryTab != "effects", () => SwitchLibraryTab("components"), small: true);
        compTab.Margin = new Thickness(0, 0, 3, 0);
        compTab.HorizontalAlignment = HorizontalAlignment.Stretch;
        Grid.SetColumn(compTab, 0);
        _libraryTabBar.Children.Add(compTab);
        var fxTab = Ui.Btn("✨ 效果库", _libraryTab == "effects", () => SwitchLibraryTab("effects"), small: true);
        fxTab.Margin = new Thickness(3, 0, 0, 0);
        fxTab.HorizontalAlignment = HorizontalAlignment.Stretch;
        Grid.SetColumn(fxTab, 1);
        _libraryTabBar.Children.Add(fxTab);

        var wrap = new WrapPanel();
        if (_libraryTab == "effects")
        {
            _libraryHint.Text = L.T("单击添加特效 · 拖拽到结构或页面 · 支持自定义特效");
            wrap.Children.Add(BuildCreateEffectTile());
            foreach (var eff in Effects)
                wrap.Children.Add(BuildLibraryTile("effect:" + eff.Id, eff.Label, eff.Hint, eff.Glyph, eff.Tone, eff.ToneBg, true));
            foreach (var preset in FxPresetStore.All)
                wrap.Children.Add(BuildCustomPresetTile(preset));
        }
        else
        {
            _libraryHint.Text = L.T("单击添加 · 拖拽到结构或页面");
            foreach (var meta in Metas)
                wrap.Children.Add(BuildLibraryTile(meta.Type, meta.Label, meta.Hint, meta.Glyph, meta.Tone, meta.ToneBg, false));
        }
        _libraryTilesHost.Children.Clear();
        _libraryTilesHost.Children.Add(wrap);
    }

    private void SwitchLibraryTab(string tab)
    {
        if (_libraryTab == tab) return;
        _libraryTab = tab;
        RefreshLibrary();
        RefreshBlockList();
    }

    private void UpdateBlockListHeader()
    {
        if (_blockListTitle != null)
            _blockListTitle.Text = _libraryTab == "effects" ? "✨ 页面效果" : "📚 页面结构";
        if (_blockListHint != null)
            _blockListHint.Text = _libraryTab == "effects" ? "拖拽排序 · 双击编辑效果" : "拖拽排序 · 双击详细设置";
    }

    private Button BuildLibraryTile(string payload, string label, string hint, string glyph, string tone, string toneBg, bool isEffect)
    {
        var row = new Grid { VerticalAlignment = VerticalAlignment.Center };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8), Background = Ui.HexBrush(toneBg, Ui.BrSoftBg),
            Child = new TextBlock
            {
                Text = glyph, FontSize = glyph.Length > 2 ? 9.5 : 12.5, FontWeight = FontWeights.Bold,
                Foreground = Ui.HexBrush(tone, Ui.BrPrimaryStrong), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        });
        var lab = Ui.Text(label, 12, Ui.BrText, bold: true);
        lab.Margin = new Thickness(6, 0, 0, 0);
        lab.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(lab, 1);
        row.Children.Add(lab);
        var type = payload;
        var tile = Ui.TileButton(row, () =>
        {
            if (_suppressTileClick) return;
            AddBlock(type, InsertIndexAfterSelection());
        });
        tile.Width = 122;
        tile.Margin = new Thickness(2, 0, 2, 5);
        System.Windows.Automation.AutomationProperties.SetName(tile, L.T(label));
        tile.ToolTip = L.IsEn
            ? (isEffect
                ? $"Effect · {L.T(label)}: {L.T(hint)}\nClick to add after the selected block, or drag onto the structure list / page"
                : $"{L.T(label)}: {L.T(hint)}\nClick to add after the selected block, or drag onto the structure list / page")
            : (isEffect
                ? $"特效 · {label}：{hint}\n单击添加到选中区块之后，或按住拖到结构列表 / 页面上"
                : $"{label}：{hint}\n单击添加到选中区块之后，或按住拖到结构列表 / 页面上");
        // 记录按下位置与拖拽载荷；真正的拖拽由 EditorView 根部的 PreviewMouseMove 启动，
        // 普通单击由按钮的 Click 事件触发添加（这样即使鼠标快速移出方块也不会丢失事件）。
        tile.PreviewMouseLeftButtonDown += (s, e) =>
        {
            _dragStartPoint = e.GetPosition(this);
            _dragPayload = type;
            _dragTile = tile;
        };
        return tile;
    }

    private UIElement BuildBlockList()
    {
        var dock = new DockPanel();
        var head = new DockPanel { Margin = new Thickness(2, 0, 0, 6) };
        _blockListTitle = Ui.Text("📚 页面结构", 14.5, Ui.BrText, bold: true);
        DockPanel.SetDock(_blockListTitle, Dock.Left);
        head.Children.Add(_blockListTitle);
        _blockListHint = Ui.Text("拖拽排序 · 双击详细设置", 10.5, Ui.BrMuted);
        _blockListHint.Margin = new Thickness(8, 0, 0, 0);
        _blockListHint.TextTrimming = TextTrimming.CharacterEllipsis;
        head.Children.Add(_blockListHint);
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);
        UpdateBlockListHeader();

        _blockListPanel = new StackPanel { Background = Brushes.Transparent, MinHeight = 80 };
        _dropLine = new Border { Height = 3, CornerRadius = new CornerRadius(1.5), Background = Ui.BrPrimary, Margin = new Thickness(0, 2, 0, 2), Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        _blockListScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _blockListPanel, AllowDrop = true, Background = Brushes.Transparent, Padding = new Thickness(0, 0, 4, 0),
        };
        _blockListPanel.AllowDrop = true;
        _blockListScroll.DragOver += OnBlockListDragOver;
        _blockListScroll.DragLeave += (s, e) => HideDropLine();
        _blockListScroll.Drop += OnBlockListDrop;
        _blockListPanel.DragOver += OnBlockListDragOver;
        _blockListPanel.DragLeave += (s, e) => HideDropLine();
        _blockListPanel.Drop += OnBlockListDrop;
        dock.Children.Add(_blockListScroll);
        return dock;
    }

    private void OnBlockListDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("pwb/type") && !e.Data.GetDataPresent("pwb/index")) return;
        e.Effects = e.Data.GetDataPresent("pwb/index") ? DragDropEffects.Move : DragDropEffects.Copy;
        e.Handled = true;
        ShowDropLine(DropRowIndexFor(e.GetPosition(_blockListPanel).Y));
    }

    private void OnBlockListDrop(object sender, DragEventArgs e)
    {
        var idx = DropBlockIndexFor(e.GetPosition(_blockListPanel).Y);
        HideDropLine();
        e.Handled = true;
        if (e.Data.GetDataPresent("pwb/type"))
        {
            if (e.Data.GetData("pwb/type") is string type)
            {
                Diag.Log("drop blocklist: " + type + " idx=" + idx);
                AddBlock(type, idx);
            }
        }
        else if (e.Data.GetDataPresent("pwb/index"))
        {
            var raw = e.Data.GetData("pwb/index");
            if (raw is int from) MoveBlock(from, idx);
            else if (raw is string s && int.TryParse(s, out var parsed)) MoveBlock(parsed, idx);
        }
    }

    /// <summary>可见列表行之间的插入位置（用于绘制蓝色插入线）。</summary>
    private int DropRowIndexFor(double y)
    {
        for (int i = 0; i < _rowElements.Count; i++)
        {
            try
            {
                var row = _rowElements[i];
                var mid = row.TranslatePoint(new Point(0, row.ActualHeight / 2), _blockListPanel).Y;
                if (y < mid) return i;
            }
            catch { }
        }
        return _rowElements.Count;
    }

    /// <summary>可见列表插入位置换算成页面 blocks 的真实下标（效果库模式下列表只显示特效区块）。</summary>
    private int DropBlockIndexFor(double y)
    {
        int ri = DropRowIndexFor(y);
        if (!_effectsOnlyList) return ri;
        var blocks = Blocks();
        if (blocks == null) return 0;
        if (_rowBlockIndices.Count == 0) return blocks.Count;
        if (ri >= _rowBlockIndices.Count) return Math.Min(blocks.Count, _rowBlockIndices[_rowBlockIndices.Count - 1] + 1);
        return _rowBlockIndices[Math.Clamp(ri, 0, _rowBlockIndices.Count - 1)];
    }

    private void ShowDropLine(int idx)
    {
        if (_dropLine == null) return;
        if (_dropLine.Parent == _blockListPanel) _blockListPanel.Children.Remove(_dropLine);
        _dropLine.Visibility = Visibility.Visible;
        var pos = Math.Clamp(idx, 0, _blockListPanel.Children.Count);
        _blockListPanel.Children.Insert(pos, _dropLine);
    }

    private void HideDropLine()
    {
        if (_dropLine == null) return;
        if (_dropLine.Parent == _blockListPanel) _blockListPanel.Children.Remove(_dropLine);
        _dropLine.Visibility = Visibility.Collapsed;
    }

    private void RefreshBlockList()
    {
        if (_blockListPanel == null) return;
        _blockListPanel.Children.Clear();
        _rowElements.Clear();
        _rowBlockIndices.Clear();
        _rowSummaries.Clear();
        _effectsOnlyList = _libraryTab == "effects";
        UpdateBlockListHeader();
        var blocks = Blocks();
        if (blocks == null || blocks.Count == 0)
        {
            var empty = Ui.Text(_effectsOnlyList ? "还没有页面效果\n点击上方效果库，或创建自定义特效 ✨" : "还没有区块\n点击左侧组件，或把组件拖到这里 ✨", 12, Ui.BrMuted);
            empty.TextAlignment = TextAlignment.Center;
            empty.Margin = new Thickness(8, 20, 8, 20);
            _blockListPanel.Children.Add(empty);
            return;
        }
        var visible = new List<(JsonObject Block, int Index)>();
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] is not JsonObject block) continue;
            if (_effectsOnlyList && J.S(block, "type") != "effect") continue;
            visible.Add((block, i));
        }
        if (visible.Count == 0)
        {
            var empty = Ui.Text("还没有页面效果\n点击上方效果库，或创建自定义特效 ✨", 12, Ui.BrMuted);
            empty.TextAlignment = TextAlignment.Center;
            empty.Margin = new Thickness(8, 20, 8, 20);
            _blockListPanel.Children.Add(empty);
            return;
        }
        for (int i = 0; i < visible.Count; i++)
        {
            var row = BuildBlockRow(visible[i].Block, i, visible.Count, visible[i].Index);
            _rowElements.Add(row);
            _rowBlockIndices.Add(visible[i].Index);
            _blockListPanel.Children.Add(row);
        }
        PaintBlockListSelection();
    }

    private Border BuildBlockRow(JsonObject block, int index, int count, int globalIndex)
    {
        var id = J.S(block, "id");
        var meta = MetaOf(J.S(block, "type"));
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var num = Ui.Text((index + 1).ToString(), 11, Ui.BrFaint, bold: true);
        num.HorizontalAlignment = HorizontalAlignment.Center;
        grid.Children.Add(num);

        var glyph = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8), Background = Ui.HexBrush(meta.ToneBg, Ui.BrSoftBg),
            Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = meta.Glyph, FontSize = meta.Glyph.Length > 2 ? 9.5 : 12.5, FontWeight = FontWeights.Bold,
                Foreground = Ui.HexBrush(meta.Tone, Ui.BrPrimaryStrong), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
        Grid.SetColumn(glyph, 1);
        grid.Children.Add(glyph);

        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(Ui.Text(meta.Label, 12.5, Ui.BrText, bold: true));
        var sum = Ui.Text(Summarize(block), 10.5, Ui.BrMuted);
        sum.TextTrimming = TextTrimming.CharacterEllipsis;
        info.Children.Add(sum);
        _rowSummaries[id] = sum;
        Grid.SetColumn(info, 2);
        grid.Children.Add(info);

        var acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        Button Mini(string text, string tip, Action act)
        {
            var b = Ui.Btn(text, false, act, small: true);
            b.Padding = new Thickness(6, 2, 6, 2);
            b.MinWidth = 24;
            b.ToolTip = L.T(tip);
            b.Margin = new Thickness(2, 0, 0, 0);
            return b;
        }
        if (index > 0) acts.Children.Add(Mini("↑", "上移", () => MoveBlockBy(id, -1)));
        if (index < count - 1) acts.Children.Add(Mini("↓", "下移", () => MoveBlockBy(id, 1)));
        acts.Children.Add(Mini("⧉", "复制一份", () => DuplicateBlock(id)));
        acts.Children.Add(Mini("✕", "删除区块", () => DeleteBlock(id)));
        Grid.SetColumn(acts, 3);
        grid.Children.Add(acts);

        var rowIndex = globalIndex;
        var row = new Border
        {
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11),
            Padding = new Thickness(5), Margin = new Thickness(0, 0, 0, 5), Child = grid, Cursor = Cursors.Hand, Tag = id, Focusable = true,
        };
        row.MouseLeftButtonDown += (s, e) =>
        {
            _dragStartPoint = e.GetPosition(this);
            try { row.Focus(); } catch { }
            if (e.ClickCount == 2)
            {
                _dragPayload = null;
                _dragRow = null;
                SelectBlock(id, false);
                OpenDetailTabFor(id);
                e.Handled = true;
                return;
            }
            _dragPayload = rowIndex;
            _dragRow = row;
            SelectBlock(id, false);
            e.Handled = true;
        };
        row.MouseEnter += (s, e) =>
        {
            if ((row.Tag as string) != _blockId) { row.BorderBrush = Ui.BrPrimary; row.Background = Ui.BrHover; }
        };
        row.MouseLeave += (s, e) =>
        {
            if ((row.Tag as string) != _blockId) { row.BorderBrush = Ui.BrBorder; row.Background = Ui.BrPanelSoft; }
        };
        return row;
    }

    private void PaintBlockListSelection()
    {
        foreach (var row in _rowElements)
        {
            var id = row.Tag as string;
            var on = id != null && id == _blockId;
            row.Background = on ? Ui.BrPrimarySoft : Ui.BrPanelSoft;
            row.BorderBrush = on ? Ui.BrPrimary : Ui.BrBorder;
        }
    }

    private void UpdateRowSummary(string id)
    {
        if (id == null || !_rowSummaries.TryGetValue(id, out var tb)) return;
        var block = BlockById(id);
        if (block != null) tb.Text = Summarize(block);
    }

    private int InsertIndexAfterSelection()
    {
        var blocks = Blocks();
        if (blocks == null) return 0;
        var idx = BlockIndex(_blockId);
        return idx < 0 ? blocks.Count : idx + 1;
    }

    private void AddBlock(string type, int index)
    {
        var blocks = Blocks();
        if (blocks == null) return;
        var block = NewBlock(type);
        var actualType = J.S(block, "type");
        var isEffect = actualType == "effect";
        var effectId = J.S(PropsOf(block), "effect");
        var label = isEffect
            ? (effectId == "custom" ? J.S(PropsOf(block), "fxName", "自定义特效") : EffectLabelOf(effectId))
            : MetaOf(actualType).Label;
        index = Math.Clamp(index, 0, blocks.Count);
        blocks.Insert(index, block);
        _blockId = J.S(block, "id");
        _justAddedId = _blockId; // 下一次预览刷新时播放新组件入场动画
        AfterStructureChange();
        _win.Toast(isEffect
            ? $"已添加特效「{label}」：单击选中，双击打开详细设置"
            : $"已添加「{label}」：单击文字可直接修改，双击在中间打开详细设置标签页");
    }

    private void AfterStructureChange()
    {
        MarkDirty();
        RefreshBlockList();
        PruneDetailTabs();
        // 保持当前详细设置标签页的选中项（例如拖动排序 / 从预览缩放后不跳回第一个标签）
        RefreshDetailKeepTabIfOpen();
        RefreshBasicPanelSafe();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void MoveBlock(int from, int to)
    {
        var blocks = Blocks();
        if (blocks == null || from < 0 || from >= blocks.Count) return;
        if (to > from) to--;
        to = Math.Clamp(to, 0, blocks.Count - 1);
        if (to == from)
        {
            RefreshBlockList();
            return;
        }
        var node = blocks[from];
        blocks.RemoveAt(from);
        blocks.Insert(to, node);
        AfterStructureChange();
    }

    /// <summary>预览页直接拖动组件排序：finalIndex 是移除该组件后的最终插入下标（0..count-1）。</summary>
    private void MoveBlockTo(string id, int finalIndex)
    {
        var blocks = Blocks();
        if (blocks == null) return;
        var cur = BlockIndex(id);
        if (cur < 0) return;
        finalIndex = Math.Clamp(finalIndex, 0, blocks.Count - 1);
        if (finalIndex == cur)
        {
            RefreshBlockList();
            return;
        }
        var node = blocks[cur];
        blocks.RemoveAt(cur);
        blocks.Insert(finalIndex, node);
        _blockId = id;
        AfterStructureChange();
    }

    /// <summary>预览页拖动缩放：宽度写 boxMaxWidth（0 = 跟随容器），高度写 boxMinHeight（0 = 随内容自适应）。</summary>
    private void ApplyPreviewResize(string id, int maxWidth, int minHeight)
    {
        var block = BlockById(id);
        if (block == null) return;
        var props = PropsOf(block);
        var isButton = J.S(block, "type") == "button";
        if (maxWidth >= 0)
        {
            if (isButton)
            {
                if (maxWidth == 0) props.Remove("btnWidth");
                else props["btnWidth"] = Math.Clamp(maxWidth, 40, 1200);
            }
            else if (maxWidth == 0) props.Remove("boxMaxWidth");
            else props["boxMaxWidth"] = Math.Clamp(maxWidth, 200, 1600);
        }
        if (minHeight >= 0)
        {
            if (isButton)
            {
                if (minHeight == 0) props.Remove("btnHeight");
                else props["btnHeight"] = Math.Clamp(minHeight, 24, 400);
            }
            else if (minHeight == 0) props.Remove("boxMinHeight");
            else props["boxMinHeight"] = Math.Clamp(minHeight, 40, 2000);
        }
        MarkDirty();
        UpdateRowSummary(id);
        RefreshDetailKeepTabIfOpen();
        RefreshBasicPanelSafe();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    /// <summary>预览中直接拖动「不对齐」组件：写回 freeX / freeY（CSS transform translate）。</summary>
    private void ApplyPreviewFreeMove(string id, int x, int y)
    {
        var block = BlockById(id);
        if (block == null) return;
        var props = PropsOf(block);
        props["freeX"] = Math.Clamp(x, -2000, 2000);
        props["freeY"] = Math.Clamp(y, -2000, 2000);
        if (J.S(props, "align") != "free") props["align"] = "free";
        MarkDirty();
        UpdateRowSummary(id);
        RefreshDetailKeepTabIfOpen();
        RefreshBasicPanelSafe();
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void MoveBlockBy(string id, int delta)
    {
        var blocks = Blocks();
        var idx = BlockIndex(id);
        if (blocks == null || idx < 0) return;
        if (_effectsOnlyList)
        {
            // 效果库模式下列表只显示特效：上移 / 下移在特效之间交换位置
            var effectIds = new List<string>();
            foreach (var b in blocks)
                if (b is JsonObject bo && J.S(bo, "type") == "effect") effectIds.Add(J.S(bo, "id"));
            int pos = effectIds.IndexOf(id);
            int targetPos = pos + delta;
            if (pos < 0 || targetPos < 0 || targetPos >= effectIds.Count) return;
            int targetIdx = BlockIndex(effectIds[targetPos]);
            if (targetIdx < 0) return;
            var node = blocks[idx];
            blocks.RemoveAt(idx);
            if (targetIdx > idx) targetIdx--;
            int insertAt = delta > 0 ? targetIdx + 1 : targetIdx;
            insertAt = Math.Clamp(insertAt, 0, blocks.Count);
            blocks.Insert(insertAt, node);
            _blockId = id;
            AfterStructureChange();
            return;
        }
        var to = idx + delta;
        if (to < 0 || to >= blocks.Count) return;
        var moved = blocks[idx];
        blocks.RemoveAt(idx);
        blocks.Insert(to, moved);
        _blockId = id;
        AfterStructureChange();
    }

    private void DuplicateBlock(string id)
    {
        var blocks = Blocks();
        var idx = BlockIndex(id);
        if (blocks == null || idx < 0) return;
        var copy = blocks[idx].DeepClone() as JsonObject;
        if (copy == null) return;
        var newId = NewBlockId();
        copy["id"] = newId;
        blocks.Insert(idx + 1, copy);
        _blockId = newId;
        AfterStructureChange();
    }

    private void DeleteBlock(string id)
    {
        var blocks = Blocks();
        var idx = BlockIndex(id);
        if (blocks == null || idx < 0) return;
        blocks.RemoveAt(idx);
        if (_blockId == id)
            _blockId = blocks.Count == 0 ? "" : J.S(blocks[Math.Min(idx, blocks.Count - 1)] as JsonObject, "id");
        AfterStructureChange();
    }

    /// <summary>选中组件后按 Delete 键删除（正在输入文字 / 代码时不触发）。</summary>
    private void OnRootPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete) return;
        if (IsTypingTarget(Keyboard.FocusedElement as DependencyObject)) return;
        if (string.IsNullOrEmpty(_blockId) || BlockById(_blockId) == null) return;
        DeleteBlock(_blockId);
        e.Handled = true;
    }

    private static bool IsTypingTarget(DependencyObject d)
    {
        var cur = d;
        while (cur != null)
        {
            if (cur is TextBoxBase || cur is ComboBox || cur is CodeEditor) return true;
            var fullName = cur.GetType().FullName ?? "";
            if (fullName.StartsWith("ICSharpCode.AvalonEdit", StringComparison.Ordinal)) return true;
            DependencyObject parent = null;
            try { parent = VisualTreeHelper.GetParent(cur); } catch { }
            if (parent == null && cur is FrameworkElement fe)
            {
                try { parent = fe.Parent; } catch { }
            }
            if (parent == null)
            {
                try { parent = LogicalTreeHelper.GetParent(cur); } catch { }
            }
            cur = parent;
        }
        return false;
    }
}
