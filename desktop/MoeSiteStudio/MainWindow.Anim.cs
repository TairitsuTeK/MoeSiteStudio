using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MoeSiteStudio;

/// <summary>
/// 主窗口打开 / 关闭过渡动画：整个窗口内容（标题栏 + 页面）轻微缩放、上滑并淡入 / 下沉并淡出。
/// 最小化 / 最大化 / 还原动画由 Windows 11 DWM 原生负责（见 Win11.cs 保留的 WS_CAPTION 等样式位）。
/// </summary>
public partial class MainWindow
{
    private bool _openAnimReady;
    private bool _openAnimStarted;
    private bool _closeAnimating;
    private bool _closeAnimDone;

    /// <summary>在窗口显示前设置初始透明度和缩放 / 位移（只做一次，主题切换重建外壳时不重复）。</summary>
    private void PrepareOpenAnimation()
    {
        if (Content is not FrameworkElement shell) return;
        shell.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = new ScaleTransform(0.965, 0.965);
        var trans = new TranslateTransform(0, 16);
        var group = new TransformGroup();
        group.Children.Add(scale);
        group.Children.Add(trans);
        shell.RenderTransform = group;
        shell.Opacity = 0;
        _openAnimReady = true;
    }

    private void PlayOpenAnimation()
    {
        if (!_openAnimReady || _openAnimStarted) return;
        _openAnimStarted = true;
        if (Content is not FrameworkElement shell || shell.RenderTransform is not TransformGroup group) return;
        var scale = group.Children.Count > 0 ? group.Children[0] as ScaleTransform : null;
        var trans = group.Children.Count > 1 ? group.Children[1] as TranslateTransform : null;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        shell.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
        var dur = TimeSpan.FromMilliseconds(300);
        scale?.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.965, 1, dur) { EasingFunction = ease });
        scale?.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.965, 1, dur) { EasingFunction = ease });
        trans?.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, dur) { EasingFunction = ease });
    }

    /// <summary>播放主窗口关闭动画；动画完成后才真正关闭窗口，避免「直接瞬移」消失。</summary>
    private void PlayCloseAnimation()
    {
        if (_closeAnimating) return;
        _closeAnimating = true;
        if (Content is not FrameworkElement shell || !IsLoaded)
        {
            _closeAnimDone = true;
            Close();
            return;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        var dur = TimeSpan.FromMilliseconds(180);
        var scale = new ScaleTransform(1, 1);
        var trans = new TranslateTransform(0, 0);
        var group = new TransformGroup();
        group.Children.Add(scale);
        group.Children.Add(trans);
        shell.RenderTransformOrigin = new Point(0.5, 0.5);
        shell.RenderTransform = group;
        var fade = new DoubleAnimation(1, 0, dur) { EasingFunction = ease };
        fade.Completed += (s, e) =>
        {
            _closeAnimDone = true;
            Close();
        };
        shell.BeginAnimation(UIElement.OpacityProperty, fade);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 0.95, dur) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 0.95, dur) { EasingFunction = ease });
        trans.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 14, dur) { EasingFunction = ease });
    }
}
