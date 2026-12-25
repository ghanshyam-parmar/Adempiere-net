using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WDocActionPanel</c> (386 J, partial): the document-action panel.</summary>
public class WDocActionPanel : Component.Window
{
    /// <summary>The grid tab (Java GridTab mgridTab).</summary>
    public Compiere.Model.GridTab? GridTab { get; }

    /// <summary>Start process (Java isStartProcess).</summary>
    public bool StartProcess { get; private set; }

    /// <summary>The selected index (Java getSelectedIndex).</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>Java ctor.</summary>
    public WDocActionPanel(Compiere.Model.GridTab mgridTab) => GridTab = mgridTab;

    /// <summary>Java <c>isStartProcess()</c>.</summary>
    public bool IsStartProcess() => StartProcess;

    /// <summary>Java <c>getSelectedIndex()</c>.</summary>
    public int GetSelectedIndex() => SelectedIndex;

    /// <summary>Java <c>getNumberOfOptions()</c>.</summary>
    public int GetNumberOfOptions() => 0;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
