using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace MoeSiteStudio;

public partial class EditorView
{
    /// <summary>组件专属的「可视化交互」标签：原生 WPF 萌站积木编辑器 → 生成 MoeSite.* JS → 随组件导出。</summary>
    private TabItem BlockLogicTab(JsonObject block)
    {
        var props = PropsOf(block);
        var blockType = J.S(block, "type");
        var editor = new BlockEditor(J.S(props, "interactionTrigger", "click"), props["interactionBlocks"] as JsonArray, blockType);
        editor.Changed += (trigger, arr, js) =>
        {
            props["interactionTrigger"] = trigger;
            if (string.IsNullOrEmpty(js))
            {
                props.Remove("interactionBlocks");
                props.Remove("interactionJs");
            }
            else
            {
                props["interactionBlocks"] = arr;
                props["interactionJs"] = js;
            }
            MarkDirty();
            UpdateRowSummary(_blockId);
            _previewTimer.Stop();
            _previewTimer.Start();
        };
        var hint = Ui.Text("可视化交互会编译为 JS 随组件一起导出：积木按当前组件专属功能定制，「本组件」分类里的积木只对当前组件生效，「特效」分类里可直接调用你在效果库创建的自定义特效预设；需要跳转页面请用「跳转页面 / 网址」积木。", 11.5, Ui.BrMuted, wrap: true);
        hint.Margin = new Thickness(2, 2, 0, 4);
        return Tab("可视化交互", editor, hint);
    }
}
