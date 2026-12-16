using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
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

        return new Border { Background = Ui.BrPanel, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(0, 0, 0, 1), Child = grid };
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
            if (active)
            {
                tabBtn.Background = Ui.BrGrad;
                tabBtn.Foreground = Brushes.White;
                tabBtn.BorderBrush = Brushes.Transparent;
            }
            _pageTabsPanel.Children.Add(tabBtn);
            if (active)
            {
                var rename = Ui.Btn("✎", false, () => RenamePage(p), small: true);
                rename.Margin = new Thickness(0, 0, 2, 0);
                rename.ToolTip = "重命名当前页面";
                _pageTabsPanel.Children.Add(rename);
                if (!J.B(p, "isHome", false))
                {
                    var del = Ui.Btn("✕", false, () => DeletePage(p), small: true);
                    del.Margin = new Thickness(0, 0, 6, 0);
                    del.ToolTip = "删除当前页面";
                    _pageTabsPanel.Children.Add(del);
                }
            }
        }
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
        var r = MessageBox.Show(_win, "当前项目还有未保存的修改，要先保存再返回首页吗？\n\n是：保存并返回　否：不保存返回　取消：留在编辑器",
            "萌站工坊", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (r == MessageBoxResult.Cancel) return false;
        if (r == MessageBoxResult.Yes) return SaveNow();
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
        var head = new DockPanel { Margin = new Thickness(2, 0, 0, 6) };
        var headTitle = Ui.Text("🧩 组件库", 14.5, Ui.BrText, bold: true);
        DockPanel.SetDock(headTitle, Dock.Left);
        head.Children.Add(headTitle);
        var hint = Ui.Text("单击添加 · 拖拽到结构或页面", 10.5, Ui.BrMuted);
        hint.Margin = new Thickness(8, 0, 0, 0);
        hint.TextTrimming = TextTrimming.CharacterEllipsis;
        head.Children.Add(hint);
        sp.Children.Add(head);
        var wrap = new WrapPanel();
        foreach (var meta in Metas) wrap.Children.Add(BuildLibraryTile(meta));
        sp.Children.Add(wrap);
        return sp;
    }

    private Border BuildLibraryTile(BlockMeta meta)
    {
        var row = new Grid { VerticalAlignment = VerticalAlignment.Center };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8), Background = Ui.HexBrush(meta.ToneBg, Ui.BrSoftBg),
            Child = new TextBlock
            {
                Text = meta.Glyph, FontSize = meta.Glyph.Length > 2 ? 9.5 : 12.5, FontWeight = FontWeights.Bold,
                Foreground = Ui.HexBrush(meta.Tone, Ui.BrPrimaryStrong), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        });
        var lab = Ui.Text(meta.Label, 12, Ui.BrText, bold: true);
        lab.Margin = new Thickness(6, 0, 0, 0);
        lab.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(lab, 1);
        row.Children.Add(lab);
        var type = meta.Type;
        var tile = new Border
        {
            Width = 122, Margin = new Thickness(2, 0, 2, 5), Padding = new Thickness(6), CornerRadius = new CornerRadius(11),
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), Cursor = Cursors.Hand,
            Child = row,
            ToolTip = L.IsEn
                ? $"{L.T(meta.Label)}: {L.T(meta.Hint)}\nClick to add after the selected block, or drag onto the structure list / page"
                : $"{meta.Label}：{meta.Hint}\n单击添加到选中区块之后，或按住拖到结构列表 / 页面上",
        };
        // 记录按下位置与拖拽载荷；真正的拖拽由 EditorView 根部的 PreviewMouseMove 启动，
        // 单击则由根部 PreviewMouseLeftButtonUp 处理（这样即使鼠标快速移出方块也不会丢失事件）。
        tile.PreviewMouseLeftButtonDown += (s, e) =>
        {
            _dragStartPoint = e.GetPosition(this);
            _dragPayload = type;
            _dragTile = tile;
        };
        tile.MouseEnter += (s, e) => tile.BorderBrush = Ui.BrPrimary;
        tile.MouseLeave += (s, e) => tile.BorderBrush = Ui.BrBorder;
        Ui.AddHoverScale(tile, 1.035, 130);
        return tile;
    }

    private UIElement BuildBlockList()
    {
        var dock = new DockPanel();
        var head = new DockPanel { Margin = new Thickness(2, 0, 0, 6) };
        var headTitle = Ui.Text("📚 页面结构", 14.5, Ui.BrText, bold: true);
        DockPanel.SetDock(headTitle, Dock.Left);
        head.Children.Add(headTitle);
        var hint = Ui.Text("拖拽排序 · 双击详细设置", 10.5, Ui.BrMuted);
        hint.Margin = new Thickness(8, 0, 0, 0);
        hint.TextTrimming = TextTrimming.CharacterEllipsis;
        head.Children.Add(hint);
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);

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
        ShowDropLine(DropIndexFor(e.GetPosition(_blockListPanel).Y));
    }

    private void OnBlockListDrop(object sender, DragEventArgs e)
    {
        var idx = DropIndexFor(e.GetPosition(_blockListPanel).Y);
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

    private int DropIndexFor(double y)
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
        _rowSummaries.Clear();
        var blocks = Blocks();
        if (blocks == null || blocks.Count == 0)
        {
            var empty = Ui.Text("还没有区块\n点击左侧组件，或把组件拖到这里 ✨", 12, Ui.BrMuted);
            empty.TextAlignment = TextAlignment.Center;
            empty.Margin = new Thickness(8, 20, 8, 20);
            _blockListPanel.Children.Add(empty);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] is not JsonObject block) continue;
            var row = BuildBlockRow(block, i, blocks.Count);
            _rowElements.Add(row);
            _blockListPanel.Children.Add(row);
        }
        PaintBlockListSelection();
    }

    private Border BuildBlockRow(JsonObject block, int index, int count)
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

        var rowIndex = index;
        var row = new Border
        {
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11),
            Padding = new Thickness(5), Margin = new Thickness(0, 0, 0, 5), Child = grid, Cursor = Cursors.Hand, Tag = id,
        };
        row.MouseLeftButtonDown += (s, e) =>
        {
            _dragStartPoint = e.GetPosition(this);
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
        index = Math.Clamp(index, 0, blocks.Count);
        blocks.Insert(index, block);
        _blockId = J.S(block, "id");
        _justAddedId = _blockId; // 下一次预览刷新时播放新组件入场动画
        AfterStructureChange();
        _win.Toast($"已添加「{MetaOf(type).Label}」：单击文字可直接修改，双击在中间打开详细设置标签页");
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
        var to = idx + delta;
        if (to < 0 || to >= blocks.Count) return;
        var node = blocks[idx];
        blocks.RemoveAt(idx);
        blocks.Insert(to, node);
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
}
