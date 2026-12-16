using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace MoeSiteStudio;

/// <summary>编辑器自身的设置：深浅色模式、界面字号、代码编辑器字号（仅保存在本机）。</summary>
public static class SettingsDialog
{
    public static void Show(Window owner)
    {
        var dlg = Dlg.MakeWindow(owner, L.T("编辑器设置"), 480, 510);
        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(Ui.Text("编辑器设置（仅保存在本机，不影响导出网站）", 13.5, Ui.BrText, bold: true));
        var tip = Ui.Text("调整界面字号 / 代码字号 / 语言会重新加载当前界面，但不会丢失未保存的修改。", 11, Ui.BrMuted, wrap: true);
        tip.Margin = new Thickness(0, 4, 0, 12);
        root.Children.Add(tip);

        bool dark = Prefs.Dark;
        double scale = Prefs.UiScale;
        double codeFs = Prefs.CodeFontSize;
        string lang = Prefs.Lang;
        root.Children.Add(Ui.Field("界面语言",
            Ui.Seg(lang, new[] { ("zh", "简体中文"), ("en", "English") }, v => lang = v),
            "Switch between 简体中文 and English（界面会重新加载）"));
        root.Children.Add(Ui.Field("颜色模式",
            Ui.Seg(dark ? "dark" : "light", new[] { ("light", "☀ 浅色模式"), ("dark", "🌙 深色模式") }, v => dark = v == "dark")));
        var scaleOptions = new[] { ("0.9", "小"), ("1", "标准"), ("1.1", "大"), ("1.2", "特大") };
        var currentKey = scale <= 0.95 ? "0.9" : scale <= 1.05 ? "1" : scale <= 1.15 ? "1.1" : "1.2";
        root.Children.Add(Ui.Field("界面字号", Ui.Seg(currentKey, scaleOptions, v =>
        {
            if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) scale = parsed;
        }), "调整编辑器里文字与控件的整体大小"));
        root.Children.Add(Ui.Field("代码编辑器字号", Ui.SliderRow(11, 20, (int)Math.Round(Prefs.CodeFontSize), "px", v => codeFs = v),
            "HTML / CSS / JavaScript 代码编辑器的字体大小"));

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        row.Children.Add(Ui.Btn("取消", false, () => dlg.Close()));
        var ok = Ui.Btn("保存并应用", true, () => { });
        ok.Margin = new Thickness(8, 0, 0, 0);
        ok.Click += (s, e) =>
        {
            var oldDark = Prefs.Dark;
            var oldScale = Prefs.UiScale;
            var oldFs = Prefs.CodeFontSize;
            var oldLang = Prefs.Lang;
            Prefs.Dark = dark;
            Prefs.UiScale = scale;
            Prefs.CodeFontSize = codeFs;
            Prefs.Lang = lang;
            Prefs.Save();
            var changed = dark != oldDark || lang != oldLang || Math.Abs(scale - oldScale) > 0.001 || Math.Abs(codeFs - oldFs) > 0.01;
            if (owner is MainWindow mw)
            {
                if (changed) mw.ApplyPrefs(true);
            }
            else
            {
                Prefs.Apply();
            }
            dlg.Close();
        };
        row.Children.Add(ok);
        root.Children.Add(row);
        dlg.Content = root;
        dlg.ShowDialog();
    }
}
