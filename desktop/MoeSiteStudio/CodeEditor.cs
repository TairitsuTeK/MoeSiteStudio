using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.CodeCompletion;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Editing;
using ICSharpCode.AvalonEdit.Indentation;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using ICSharpCode.AvalonEdit.Search;
using System.Xml;

namespace MoeSiteStudio;

/// <summary>
/// 现代代码编辑器（基于 AvalonEdit）：语法高亮、行号、自动缩进、括号/引号自动配对、撤销重做（Ctrl+Z / Ctrl+Y）、
/// 查找（Ctrl+F）、代码补全（Ctrl+空格 或自动弹出，方向键选择，回车/Tab 插入，Esc 关闭）。
/// </summary>
public sealed class CodeEditor : Grid
{
    public enum CodeLang { Plain, Html, Css, Js }

    private readonly TextEditor _editor;
    private CompletionWindow _completion;
    private readonly CodeLang _lang;
    private bool _pairing;

    public event Action<string> TextChanged;

    public CodeEditor(CodeLang lang, string text = "", double height = 220)
    {
        _lang = lang;
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Margin = new Thickness(0, 2, 0, 4);

        // 顶部小工具栏：语言 + 撤销 / 重做 / 补全
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 4), LastChildFill = false };
        var langLabel = Ui.Text(LangName(lang), 11, Ui.BrMuted, bold: true);
        DockPanel.SetDock(langLabel, Dock.Left);
        bar.Children.Add(langLabel);
        var hint = Ui.Text("Ctrl+空格 补全 · Ctrl+F 查找 · Tab 缩进", 10.5, Ui.BrFaint);
        DockPanel.SetDock(hint, Dock.Right);
        bar.Children.Add(hint);

        _editor = new TextEditor
        {
            ShowLineNumbers = true,
            FontFamily = new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI"),
            FontSize = Prefs.CodeFontSize,
            FontWeight = FontWeights.Normal,
            Background = Brushes.Transparent,
            Foreground = Ui.BrText,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            WordWrap = false,
            Padding = new Thickness(4, 6, 4, 6),
        };
        _editor.Options.ConvertTabsToSpaces = true;
        _editor.Options.IndentationSize = lang == CodeLang.Js ? 4 : 2;
        _editor.Options.EnableHyperlinks = false;
        _editor.Options.EnableEmailHyperlinks = false;
        _editor.Options.HighlightCurrentLine = false;
        _editor.Options.AllowScrollBelowDocument = true;
        _editor.TextArea.IndentationStrategy = new DefaultIndentationStrategy();
        try
        {
            _editor.TextArea.SelectionBrush = Ui.BrSelection;
            _editor.TextArea.SelectionBorder = null;
        }
        catch
        {
            // 老版本 AvalonEdit 属性差异时忽略外观细节
        }
        try { SearchPanel.Install(_editor.TextArea); } catch { }
        ApplyHighlighting();

        _editor.TextArea.TextEntering += OnTextEntering;
        _editor.TextArea.TextEntered += OnTextEntered;
        _editor.PreviewKeyDown += OnPreviewKeyDown;
        _editor.TextChanged += (s, e) => TextChanged?.Invoke(_editor.Text ?? "");

        var frame = new Border
        {
            Background = Ui.BrPanelSoft, BorderBrush = Ui.BrBorderStrong, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10), Padding = new Thickness(4), Child = _editor, Height = height,
        };
        SetRow(frame, 1);
        Children.Add(bar);
        Children.Add(frame);

        SetText(text);
    }

    public string Text
    {
        get => _editor.Text ?? "";
        set => SetText(value);
    }

    private void SetText(string value)
    {
        value ??= "";
        if ((_editor.Text ?? "") == value) return;
        _editor.Text = value;
        _editor.CaretOffset = 0;
    }

    /// <summary>在光标处（未聚焦时追加到末尾）插入一段代码片段，并触发 TextChanged。</summary>
    public void InsertText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        try
        {
            bool focused = _editor.IsKeyboardFocusWithin;
            int start = focused ? _editor.SelectionStart : _editor.Document.TextLength;
            int len = focused ? _editor.SelectionLength : 0;
            var insert = text;
            if (!focused && start > 0 && !(_editor.Text ?? "").EndsWith("\n")) insert = "\n" + insert;
            _editor.Document.Replace(start, len, insert);
            _editor.CaretOffset = start + insert.Length;
            _editor.Focus();
        }
        catch { }
    }

    private static string LangName(CodeLang lang) => lang switch
    {
        CodeLang.Html => "HTML · 支持标签 / 属性补全",
        CodeLang.Css => "CSS · 支持属性补全",
        CodeLang.Js => "JavaScript · 支持关键字 / 片段补全",
        _ => "纯文本",
    };

    private void ApplyHighlighting()
    {
        try
        {
            var name = _lang switch { CodeLang.Html => "html", CodeLang.Css => "css", CodeLang.Js => "js", _ => null };
            if (name == null) return;
            var xshd = name == "html" ? XshdHtml : name == "css" ? XshdCss : XshdJs;
            using var reader = XmlReader.Create(new System.IO.StringReader(xshd));
            _editor.SyntaxHighlighting = HighlightingLoader.Load(reader, HighlightingManager.Instance);
        }
        catch
        {
            _editor.SyntaxHighlighting = null;
        }
    }

    private const string Pairs = "([{'\"";

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '-';

    private string PrefixBeforeCaret()
    {
        int caret = _editor.CaretOffset;
        int start = caret;
        while (start > 0)
        {
            if (!IsWordChar(_editor.Document.GetCharAt(start - 1))) break;
            start--;
        }
        return start < caret ? _editor.Document.GetText(start, caret - start) : "";
    }

    private bool CharBeforePrefixIs(char want)
    {
        int start = _editor.CaretOffset;
        while (start > 0 && IsWordChar(_editor.Document.GetCharAt(start - 1))) start--;
        return start > 0 && _editor.Document.GetCharAt(start - 1) == want;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            OpenCompletion();
            e.Handled = true;
        }
    }

    private void OnTextEntering(object sender, TextCompositionEventArgs e)
    {
        if (_pairing) return;
        if (e.Text.Length == 1)
        {
            char ch = e.Text[0];
            int caret = _editor.CaretOffset;
            if (_editor.SelectionLength == 0 && caret < _editor.Document.TextLength && ")]}'\"".IndexOf(ch) >= 0 &&
                _editor.Document.GetCharAt(caret) == ch)
            {
                _editor.CaretOffset = caret + 1;
                e.Handled = true;
                return;
            }
            if (_editor.SelectionLength == 0 && Pairs.IndexOf(ch) >= 0)
            {
                char close = ch == '(' ? ')' : ch == '[' ? ']' : ch == '{' ? '}' : ch;
                _pairing = true;
                try
                {
                    _editor.Document.Insert(caret, e.Text);
                    _editor.Document.Insert(caret + 1, close.ToString());
                    _editor.CaretOffset = caret + 1;
                }
                finally
                {
                    _pairing = false;
                }
                e.Handled = true;
                return;
            }
        }
        // 补全窗口打开时输入分隔符：把当前选中的补全插入
        if (_completion != null && e.Text.Length > 0)
        {
            char ch = e.Text[0];
            if (!char.IsLetterOrDigit(ch) && ch != '-' && ch != '_' && " ;:>().{[".IndexOf(ch) >= 0)
                _completion.CompletionList.RequestInsertion(e);
        }
    }

    private void OnTextEntered(object sender, TextCompositionEventArgs e)
    {
        if (_lang == CodeLang.Plain || _pairing) return;
        string prefix = PrefixBeforeCaret();
        if (_completion != null)
        {
            if (prefix.Length == 0)
            {
                _completion.Close();
                return;
            }
            UpdateCompletion(prefix);
            return;
        }
        if (e.Text.Length == 0) return;
        char ch = e.Text[0];
        bool auto = _lang == CodeLang.Html
            ? (IsWordChar(ch) && CharBeforePrefixIs('<'))
            : IsWordChar(ch) && prefix.Length >= 1;
        if (auto && prefix.Length >= 1) OpenCompletion();
    }

    private void OpenCompletion()
    {
        if (_lang == CodeLang.Plain) return;
        string prefix = PrefixBeforeCaret();
        var items = CompletionFor(_lang, prefix);
        if (items.Count == 0) return;
        _completion = new CompletionWindow(_editor.TextArea) { CloseWhenCaretAtBeginning = true };
        try { _completion.CompletionList.IsFiltering = false; } catch { }
        _completion.StartOffset = _editor.CaretOffset - prefix.Length;
        _completion.EndOffset = _editor.CaretOffset;
        foreach (var it in items) _completion.CompletionList.CompletionData.Add(it);
        _completion.Closed += (s, e) => { _completion = null; };
        _completion.Show();
    }

    private void UpdateCompletion(string prefix)
    {
        if (_completion == null) return;
        var items = CompletionFor(_lang, prefix);
        if (items.Count == 0)
        {
            _completion.Close();
            return;
        }
        _completion.CompletionList.CompletionData.Clear();
        foreach (var it in items) _completion.CompletionList.CompletionData.Add(it);
        _completion.StartOffset = _editor.CaretOffset - prefix.Length;
        _completion.EndOffset = _editor.CaretOffset;
    }

    private static List<ICompletionData> CompletionFor(CodeLang lang, string prefix)
    {
        string[] source = lang == CodeLang.Html ? HtmlItems : lang == CodeLang.Css ? CssItems : lang == CodeLang.Js ? JsItems : Array.Empty<string>();
        var list = new List<ICompletionData>();
        foreach (var s in source)
        {
            if (prefix.Length == 0 || s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                list.Add(new CompletionItem(s));
        }
        return list;
    }

    private sealed class CompletionItem : ICompletionData
    {
        public CompletionItem(string text) { Text = text; }
        public ImageSource Image => null;
        public string Text { get; }
        public object Content => Text;
        public object Description => Text;
        public double Priority => 0;
        public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
        {
            textArea.Document.Replace(completionSegment, Text);
        }
    }

    private static readonly string[] HtmlItems =
    {
        "div", "span", "section", "header", "footer", "main", "nav", "article", "aside",
        "h1", "h2", "h3", "h4", "p", "a href=\"\"", "img src=\"\" alt=\"\"", "button", "strong", "em",
        "ul", "ol", "li", "table", "tr", "td", "th", "marquee", "font color=\"\"", "center",
        "iframe src=\"\"", "video src=\"\" controls", "audio src=\"\" controls", "style", "script",
        "link rel=\"stylesheet\" href=\"\"", "meta charset=\"utf-8\"", "br", "hr", "code", "pre",
        "blockquote", "figure", "figcaption", "form", "input type=\"text\"", "label", "details", "summary",
        "class=\"\"", "style=\"\"", "id=\"\"", "src=\"\"", "href=\"\"",
    };

    private static readonly string[] CssItems =
    {
        "color: ;", "background: ;", "background-color: ;", "background-image: linear-gradient(135deg, #4fb8dc, #6f8cff);",
        "border: 1px solid #ccc;", "border-radius: 12px;", "box-shadow: 0 8px 24px rgba(0,0,0,.12);",
        "padding: 16px;", "margin: 0 auto;", "display: flex;", "display: grid;", "justify-content: center;",
        "align-items: center;", "gap: 12px;", "font-size: 16px;", "font-weight: 700;", "font-family: \"Microsoft YaHei\", sans-serif;",
        "line-height: 1.7;", "text-align: center;", "text-shadow: 2px 2px 0 #000;", "transform: rotate(-2deg);",
        "transition: all .25s ease;", "opacity: .8;", "width: 100%;", "max-width: 960px;", "min-height: 100vh;",
        "position: relative;", "z-index: 2;", "overflow: hidden;", "flex-direction: column;",
        "grid-template-columns: repeat(2, 1fr);", "animation: none;", "cursor: pointer;",
    };

    private static readonly string[] JsItems =
    {
        "function ", "const ", "let ", "var ", "if () {\n  \n}", "else", "for (let i = 0; i < 10; i++) {\n  \n}",
        "while () {\n  \n}", "return ", "document.querySelector('')", "document.querySelectorAll('')",
        "document.addEventListener('click', function () {\n  \n})", "console.log()",
        "setTimeout(function () {\n  \n}, 300)", "setInterval(function () {\n  \n}, 1000)",
        "class ", "new ", "try {\n  \n} catch (e) {\n  \n}", "window.addEventListener('load', function () {\n  \n})",
        "localStorage.getItem('')", "localStorage.setItem('', '')", "Math.random()", "JSON.stringify()",
        "requestAnimationFrame", "true", "false", "null", "undefined",
    };

    private const string XshdHtml = @"<SyntaxDefinition name=""MoeHtml"" xmlns=""http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008"">
  <Color name=""Comment"" foreground=""#6FA06A"" />
  <Color name=""Tag"" foreground=""#2A9FD0"" />
  <Color name=""Attr"" foreground=""#B36AE2"" />
  <Color name=""String"" foreground=""#D08A4E"" />
  <RuleSet>
    <Span color=""Comment"" multiline=""true"" begin=""&lt;!--"" end=""--&gt;"" />
    <Span color=""String"" begin=""&quot;"" end=""&quot;"" />
    <Span color=""String"" begin=""'"" end=""'"" />
    <Rule color=""Tag"">&lt;/?[a-zA-Z][a-zA-Z0-9-]*|\/?&gt;</Rule>
    <Rule color=""Attr"">[a-zA-Z-]+(?==)</Rule>
  </RuleSet>
</SyntaxDefinition>";

    private const string XshdCss = @"<SyntaxDefinition name=""MoeCss"" xmlns=""http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008"">
  <Color name=""Comment"" foreground=""#6FA06A"" />
  <Color name=""Property"" foreground=""#2A9FD0"" />
  <Color name=""Value"" foreground=""#D08A4E"" />
  <RuleSet>
    <Span color=""Comment"" multiline=""true"" begin=""/\*"" end=""\*/"" />
    <Rule color=""Property"">[a-zA-Z-]+(?=\s*:)</Rule>
    <Rule color=""Value"">[#][0-9a-fA-F]{3,8}</Rule>
    <Rule color=""Value"">\b\d+(\.\d+)?(px|rem|em|%|s|ms|vh|vw|deg)?\b</Rule>
  </RuleSet>
</SyntaxDefinition>";

    private const string XshdJs = @"<SyntaxDefinition name=""MoeJs"" xmlns=""http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008"">
  <Color name=""Comment"" foreground=""#6FA06A"" />
  <Color name=""String"" foreground=""#D08A4E"" />
  <Color name=""Keyword"" foreground=""#4F8FF7"" />
  <Color name=""Number"" foreground=""#3AA675"" />
  <RuleSet>
    <Span color=""Comment"" multiline=""true"" begin=""/\*"" end=""\*/"" />
    <Span color=""Comment"" begin=""//"" />
    <Span color=""String"" begin=""&quot;"" end=""&quot;"" />
    <Span color=""String"" begin=""'"" end=""'"" />
    <Span color=""String"" begin=""`"" end=""`"" />
    <Keywords color=""Keyword"">
      <Word>function</Word><Word>const</Word><Word>let</Word><Word>var</Word><Word>if</Word><Word>else</Word>
      <Word>for</Word><Word>while</Word><Word>return</Word><Word>true</Word><Word>false</Word><Word>null</Word>
      <Word>new</Word><Word>class</Word><Word>try</Word><Word>catch</Word><Word>document</Word><Word>window</Word>
    </Keywords>
    <Rule color=""Number"">\b\d+(\.\d+)?\b</Rule>
  </RuleSet>
</SyntaxDefinition>";
}
