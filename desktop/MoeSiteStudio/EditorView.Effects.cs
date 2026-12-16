using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    /// <summary>效果库里的「＋ 创建自定义特效」入口磁贴。</summary>
    private Button BuildCreateEffectTile()
    {
        var row = new Grid { VerticalAlignment = VerticalAlignment.Center };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8), Background = Ui.BrGrad,
            Child = new TextBlock
            {
                Text = "＋", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        });
        var lab = Ui.Text("创建特效", 12, Ui.BrPrimaryStrong, bold: true);
        lab.Margin = new Thickness(6, 0, 0, 0);
        lab.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(lab, 1);
        row.Children.Add(lab);
        var tile = Ui.TileButton(row, () => OpenEffectStudio(null));
        tile.Width = 122;
        tile.Margin = new Thickness(2, 0, 2, 5);
        tile.BorderBrush = Ui.BrPrimary;
        tile.Background = Ui.BrPrimarySoft;
        System.Windows.Automation.AutomationProperties.SetName(tile, L.T("创建自定义特效"));
        tile.ToolTip = L.IsEn
            ? "Create custom effect: build position / motion / intensity / speed / particles with blocks, save as a preset"
            : "创建自定义特效：用萌站积木设置位置 / 运动 / 强度 / 速度 / 粒子，保存为预设后可在效果库和组件交互的特效积木里调用";
        return tile;
    }

    /// <summary>效果库里已保存的自定义特效预设磁贴：单击 / 拖拽添加为自定义特效区块，右键可编辑或删除。</summary>
    private Button BuildCustomPresetTile(FxPreset preset)
    {
        var tile = BuildLibraryTile("effectcustom:" + preset.Id, preset.Name, "自定义特效预设", "✧", "#7a5af5", "#ece6ff", true);
        tile.ToolTip = L.IsEn
            ? $"Custom effect preset · {preset.Name}\nClick to add after the selected block, drag to the structure list / page; right-click to edit / delete"
            : $"自定义特效预设 · {preset.Name}\n单击添加到选中区块之后，或拖到结构列表 / 页面；右键可编辑 / 删除预设";
        var menu = new ContextMenu();
        var edit = new MenuItem { Header = L.T("✎ 编辑预设") };
        edit.Click += (s, e) => OpenEffectStudio(preset);
        menu.Items.Add(edit);
        var del = new MenuItem { Header = L.T("🗑 删除预设") };
        del.Click += (s, e) =>
        {
            if (!Dlg.Confirm(_win, "删除自定义特效", $"确定删除特效预设「{preset.Name}」吗？\n已经放在页面或组件交互里的特效仍然保留并正常工作。")) return;
            FxPresetStore.Delete(preset.Id);
            RefreshLibrary();
            RefreshDetailKeepTabIfOpen();
            _win.Toast($"已删除特效预设「{preset.Name}」");
        };
        menu.Items.Add(del);
        tile.ContextMenu = menu;
        return tile;
    }

    private void OpenEffectStudio(FxPreset existing)
    {
        var saved = EffectStudioDialog.Show(_win, existing);
        if (saved == null) return;
        RefreshLibrary();
        // 已打开的「可视化交互」标签页重建，让新预设立刻出现在「特效」积木分类里
        RefreshDetailKeepTabIfOpen();
        _win.Toast(existing == null ? $"已保存自定义特效预设「{saved.Name}」" : $"已更新自定义特效预设「{saved.Name}」");
    }
}
