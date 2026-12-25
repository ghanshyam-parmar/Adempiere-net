using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WDeleteSelection</c> (139 J, partial): the delete-selection dialog.</summary>
public class WDeleteSelection
{
    /// <summary>The grid tab.</summary>
    public Compiere.Model.GridTab? Tab { get; }

    /// <summary>Java ctor.</summary>
    public WDeleteSelection(Compiere.Model.GridTab tab) => Tab = tab;

    /// <summary>Java <c>showDialog()</c>.</summary>
    public void ShowDialog()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
