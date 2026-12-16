using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace MoeSiteStudio;

public partial class MainWindow : Window
{
    private const string AppTitle = "萌站工坊 · 个人网站制造器";
    private Grid _root;
    private readonly Border _toast;
    private readonly TextBlock _toastText;
    private readonly DispatcherTimer _toastTimer;
    private TextBlock _maxGlyph;
    private bool _allowClose;
    private bool _closePromptOpen;

    public static string RecentFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MoeSiteStudio", "recent.json");

    public static string DefaultProjectsRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MoeSiteProjects");

    public MainWindow()
    {
        Title = L.T(AppTitle);
        Width = 1380;
        Height = 840;
        MinWidth = 1120;
        MinHeight = 680;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.BrBg;
        // AllowsTransparency 必须为 false：这样窗口才是标准 DWM 窗口，Windows 11 的打开 / 关闭 / 最小化 / 最大化原生动画才能生效
        AllowsTransparency = false;
        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI, sans-serif");
        FontSize = 13.5 * Ui.FontScale;
        try { Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute)); } catch { }
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });

        BuildShell();

        _toastText = new TextBlock
        {
            Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, FontSize = 13 * Ui.FontScale,
        };
        _toast = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x1F, 0x42, 0x52)),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18, 10, 18, 10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 26),
            Visibility = Visibility.Collapsed,
            Child = _toastText,
            Effect = Ui.Shadow(18, 2, 0.25),
        };
        Panel.SetZIndex(_toast, 999);
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
        _toastTimer.Tick += (s, e) =>
        {
            _toastTimer.Stop();
            _toast.Visibility = Visibility.Collapsed;
        };

        ShowLanding();
        PrepareOpenAnimation();
        Loaded += (s, e) => PlayOpenAnimation();
        Closing += OnWindowClosing;
        SourceInitialized += (s, e) => HookMaximize();
    }

    /// <summary>重建窗口外壳（标题栏 + 内容区）：切换深浅色 / 字号时用新主题画刷重新构建。</summary>
    private void BuildShell()
    {
        var shell = new Grid();
        shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
        shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        shell.Children.Add(BuildTitleBar());
        _root = new Grid();
        Grid.SetRow(_root, 1);
        shell.Children.Add(_root);
        Content = shell;
    }
}
