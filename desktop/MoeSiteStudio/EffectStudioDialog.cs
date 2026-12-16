using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

/// <summary>
/// 「创建 / 编辑自定义特效」窗口：内嵌萌站积木自定义特效工作台（位置 / 运动 / 强度 / 速度 / 粒子），
/// 保存后写入本机特效预设仓库，可在效果库和组件「可视化交互 → 特效」积木中调用。
/// </summary>
public static class EffectStudioDialog
{
    public static FxPreset Show(Window owner, FxPreset existing)
    {
        FxPreset result = null;
        var dlg = Dlg.MakeWindow(owner, existing == null ? "创建自定义特效" : "编辑自定义特效", 1050, 680);
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Background = Ui.BrGrad,
            Child = new TextBlock { Text = "✨", Foreground = Brushes.White, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var title = Ui.Text(existing == null ? "创建自定义特效" : "编辑自定义特效", 15, Ui.BrText, bold: true);
        title.Margin = new Thickness(9, 0, 0, 0);
        titleRow.Children.Add(title);
        DockPanel.SetDock(titleRow, Dock.Left);
        head.Children.Add(titleRow);
        var namePanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var nameLabel = Ui.Text("预设名称", 11.5, Ui.BrMuted, bold: true);
        nameLabel.VerticalAlignment = VerticalAlignment.Center;
        nameLabel.Margin = new Thickness(0, 0, 6, 0);
        namePanel.Children.Add(nameLabel);
        var nameBox = Ui.Input(existing?.Name ?? "我的自定义特效");
        nameBox.Width = 240;
        nameBox.ToolTip = "保存后显示在左侧效果库和组件交互的特效积木里";
        System.Windows.Automation.AutomationProperties.SetName(nameBox, "预设名称");
        namePanel.Children.Add(nameBox);
        DockPanel.SetDock(namePanel, Dock.Right);
        head.Children.Add(namePanel);
        root.Children.Add(head);

        var editor = new BlockEditor("", existing?.Blocks, "effect", true);
        Grid.SetRow(editor, 1);
        root.Children.Add(editor);

        var hint = Ui.Text("保存后会出现在左侧「效果库 → 我的特效预设」，并在每个组件的「可视化交互 → 特效」积木里可直接调用。", 11, Ui.BrMuted, wrap: true);
        hint.Margin = new Thickness(2, 6, 0, 0);
        Grid.SetRow(hint, 2);
        root.Children.Add(hint);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(Ui.Btn("取消", false, () => dlg.Close()));
        var save = Ui.Btn(existing == null ? "💾 保存为预设" : "💾 保存修改", true, () => { });
        save.Margin = new Thickness(8, 0, 0, 0);
        save.Click += (s, e) =>
        {
            var name = (nameBox.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show(dlg, "请先给特效预设起个名字，方便在其他地方调用。", "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Information);
                nameBox.Focus();
                return;
            }
            var config = editor.ExportEffectConfig();
            var blocks = editor.ExportBlocks();
            result = FxPresetStore.Save(existing?.Id, name, blocks, config);
            dlg.DialogResult = true;
        };
        buttons.Children.Add(save);
        Grid.SetRow(buttons, 3);
        root.Children.Add(buttons);

        dlg.Content = root;
        dlg.Loaded += (s, e) => { try { nameBox.Focus(); nameBox.SelectAll(); } catch { } };
        dlg.ShowDialog();
        return result;
    }
}
