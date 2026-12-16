using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoeSiteStudio;

public partial class EditorView
{
    private UIElement LinkField(string value, Action<string> onChange)
    {
        var sp = new StackPanel();
        var box = Ui.Input(value ?? "", t => onChange(t.Trim()));
        box.ToolTip = L.T("站内页面：page:页面slug；锚点：#about；外部网址：https://…");
        var opts = new List<(string, string)> { ("", "— 快捷选择链接 —") };
        var pages = Pages;
        if (pages != null)
        {
            foreach (var pn in pages)
            {
                if (pn is not System.Text.Json.Nodes.JsonObject p) continue;
                var slug = J.S(p, "slug");
                if (slug.Length > 0) opts.Add(("page:" + slug, "站内页面：" + J.S(p, "title", "未命名")));
            }
        }
        opts.Add(("#", "回到页面顶部 #"));
        opts.Add(("https://", "外部网址 https://…"));
        var cb = Ui.Combo("", opts.ToArray(), v =>
        {
            if (string.IsNullOrEmpty(v)) return;
            box.Text = v;
        });
        cb.Margin = new Thickness(0, 5, 0, 0);
        sp.Children.Add(box);
        sp.Children.Add(cb);
        return sp;
    }

    private UIElement ImageField(string value, Action<string> onChange)
    {
        var sp = new StackPanel();
        var preview = new Border { Height = 104, CornerRadius = new CornerRadius(10), Background = Ui.BrSoftBg, BorderBrush = Ui.BrBorder, BorderThickness = new Thickness(1), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 6) };
        TextBox box = null;
        void Paint(string src)
        {
            if (string.IsNullOrWhiteSpace(src))
            {
                var t = Ui.Text("（还没有图片）", 12, Ui.BrFaint);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                preview.Child = t;
                return;
            }
            try
            {
                string url;
                if (src.StartsWith("http://") || src.StartsWith("https://") || src.StartsWith("data:")) url = src;
                else url = _previewBase + "/" + src.TrimStart('/');
                var img = new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(url)), Stretch = Stretch.Uniform };
                preview.Child = img;
            }
            catch
            {
                var t = Ui.Text("图片预览不可用", 12, Ui.BrFaint);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                preview.Child = t;
            }
        }
        box = Ui.Input(value ?? "", t => { onChange(t.Trim()); Paint(t.Trim()); });
        box.ToolTip = L.T("图片路径：assets/图片名、站内路径，或 https:// 图片地址");
        var btns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        btns.Children.Add(Ui.Btn("📁 从电脑导入图片", false, () =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("选择图片"), Filter = L.T("图片文件|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.svg;*.bmp;*.ico") };
            if (dlg.ShowDialog(_win) != true) return;
            try
            {
                var asset = Core.Call("asset.import", new { dir = _dir, sourcePath = dlg.FileName });
                var rel = J.S(asset, "path");
                if (box.Text == rel) onChange(rel);
                else box.Text = rel;
                _win.Toast("图片已导入：" + J.S(asset, "name"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(_win, "导入图片失败：" + ex.Message, "萌站工坊", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }, small: true));
        var clear = Ui.Btn("清除", false, () => { box.Text = ""; }, small: true);
        clear.Margin = new Thickness(6, 0, 0, 0);
        btns.Children.Add(clear);
        sp.Children.Add(preview);
        sp.Children.Add(box);
        sp.Children.Add(btns);
        Paint(value);
        return sp;
    }
}
