using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace MoeSiteStudio;

/// <summary>新建项目对话框：项目名称 + 模板（2×2 卡片）+ 保存位置。</summary>
public class NewProjectDialog : Window
{
    private readonly JsonArray _templates;
    private string _templateId = "aqua";
    private readonly TextBox _nameBox;
    private readonly TextBox _folderBox;
    private readonly TextBlock _error;
    private readonly List<(Border box, string id)> _optionBoxes = new();

    public string ResultDir { get; private set; }
    public JsonObject ResultProject { get; private set; }

    public NewProjectDialog(MainWindow win, string templateId)
    {
        Title = L.T("新建项目");
        Owner = win;
        Width = 780;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = Ui.BrBg;
        FontFamily = win.FontFamily;
        FontSize = 13.5;

        JsonArray templates = null;
        try { templates = Core.Call("templates.list", null) as JsonArray; } catch { }
        _templates = templates ?? new JsonArray();
        _templateId = "";
        foreach (var tn in _templates)
        {
            if (tn is JsonObject to)
            {
                _templateId = J.S(to, "id");
                break;
            }
        }
        if (!string.IsNullOrEmpty(templateId))
        {
            foreach (var tn in _templates)
            {
                if (tn is JsonObject to && J.S(to, "id") == templateId)
                {
                    _templateId = templateId;
                    break;
                }
            }
        }

        var root = new DockPanel { Margin = new Thickness(22, 16, 22, 16), LastChildFill = true };

        var head = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        head.Children.Add(Ui.Text("✦ 新建项目", 21, Ui.BrText, bold: true));
        var headSub = Ui.Text("起个名字、选个模板、挑个保存位置，就可以开始搭建了（所有文件都会保存在本地文件夹里）", 12.5, Ui.BrMuted, wrap: true);
        headSub.Margin = new Thickness(0, 4, 0, 0);
        head.Children.Add(headSub);
        DockPanel.SetDock(head, Dock.Top);
        root.Children.Add(head);

        var footer = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _error = Ui.Text("", 12, Ui.BrDanger, wrap: true);
        footer.Children.Add(_error);
        var btns = new StackPanel { Orientation = Orientation.Horizontal };
        btns.Children.Add(Ui.Btn("取消", false, () => Close()));
        var create = Ui.Btn("✦ 创建项目", true, Create);
        create.Margin = new Thickness(10, 0, 0, 0);
        btns.Children.Add(create);
        Grid.SetColumn(btns, 1);
        footer.Children.Add(btns);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var body = new StackPanel();
        _nameBox = Ui.Input("我的小站");
        body.Children.Add(Ui.Field("项目名称", _nameBox, "会作为项目文件夹名和默认站点标题；之后随时可以改"));
        _nameBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) Create(); };

        body.Children.Add(Ui.Field("选择起始模板", BuildOptions()));

        _folderBox = Ui.Input(MainWindow.DefaultProjectsRoot);
        var folderRow = new Grid();
        folderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        folderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        folderRow.Children.Add(_folderBox);
        var change = Ui.Btn("更改…", false, ChangeFolder, small: true);
        change.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(change, 1);
        folderRow.Children.Add(change);
        body.Children.Add(Ui.Field("保存位置", folderRow, "会在该位置下新建一个以项目名命名的文件夹"));

        root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = body });

        Content = root;
        Loaded += (s, e) => { _nameBox.Focus(); _nameBox.SelectAll(); };
    }

    private UIElement BuildOptions()
    {
        var grid = new UniformGrid { Columns = 2 };
        foreach (var tn in _templates)
        {
            if (tn is not JsonObject t) continue;
            var id = J.S(t, "id");
            var thumb = LandingView.BuildTemplateThumb(t);
            var thumbBox = new Border
            {
                Width = 98, Height = 76, CornerRadius = new CornerRadius(10), ClipToBounds = true,
                Child = new Viewbox { Stretch = Stretch.Uniform, Child = thumb },
            };
            var info = new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Width = 214 };
            info.Children.Add(Ui.Text($"{J.S(t, "emoji")} {J.S(t, "name")}", 13.5, Ui.BrText, bold: true));
            var tag = Ui.Text(J.S(t, "tagline"), 10.5, Ui.BrPrimaryStrong, bold: true);
            tag.Margin = new Thickness(0, 1, 0, 0);
            info.Children.Add(tag);
            var desc = Ui.Text(J.S(t, "description"), 10.5, Ui.BrMuted, wrap: true);
            desc.Margin = new Thickness(0, 3, 0, 0);
            desc.MaxHeight = 46;
            info.Children.Add(desc);

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(thumbBox);
            row.Children.Add(info);
            var box = new Border
            {
                BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(14), Padding = new Thickness(7), Margin = new Thickness(4),
                Background = Brushes.White, BorderBrush = Ui.BrBorder, Cursor = Cursors.Hand, Child = row,
            };
            box.MouseLeftButtonUp += (s, e) => { _templateId = id; PaintOptions(); };
            _optionBoxes.Add((box, id));
            grid.Children.Add(box);
        }
        PaintOptions();
        return grid;
    }

    private void PaintOptions()
    {
        foreach (var (box, id) in _optionBoxes)
        {
            var on = id == _templateId;
            box.BorderBrush = on ? Ui.BrPrimary : Ui.BrBorder;
            box.Background = on ? Ui.BrPrimarySoft : Brushes.White;
        }
    }

    private void ChangeFolder()
    {
        var start = Directory.Exists(_folderBox.Text) ? _folderBox.Text : MainWindow.DefaultProjectsRoot;
        var dlg = new OpenFolderDialog { Title = L.T("选择保存位置"), InitialDirectory = start };
        if (dlg.ShowDialog(this) == true) _folderBox.Text = dlg.FolderName;
    }

    private void Create()
    {
        var name = _nameBox.Text.Trim();
        if (string.IsNullOrEmpty(name)) { _error.Text = L.T("请先填写项目名称"); _nameBox.Focus(); return; }
        var parent = _folderBox.Text.Trim();
        if (string.IsNullOrEmpty(parent)) { _error.Text = L.T("请选择保存位置"); return; }
        try
        {
            var data = Core.Call("project.create", new { parentDir = parent, name, templateId = _templateId });
            ResultDir = J.S(data, "dir");
            ResultProject = J.Obj(data, "project");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            _error.Text = L.T("创建失败：") + ex.Message;
        }
    }
}
