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
    public void showDialog()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    private bool m_isOkPressed;

    private int[] m_selection = [];

    /// <summary>Java <c>isOkPressed()</c>.</summary>
    public bool isOkPressed() => m_isOkPressed;

    /// <summary>Java <c>setIsOkPressed(boolean)</c>.</summary>
    public void setIsOkPressed(bool ok) => m_isOkPressed = ok;

    /// <summary>Java <c>getSelection()</c>: the selected row indices.</summary>
    public int[] getSelection() => m_selection;

    /// <summary>Java <c>setSelection(int[])</c>.</summary>
    public void setSelection(int[] selection) => m_selection = selection;
}
