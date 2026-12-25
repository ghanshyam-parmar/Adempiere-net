using Compiere.Model;

namespace org.adempiere.webui.util;

/// <summary>
/// Substitute for <c>org.adempiere.webui.editor.WEditor</c> (the editor package is a later zkwebui package): the two members the binder reads.
/// </summary>
public interface IWEditor
{
    /// <summary>Java <c>WEditor.getGridField()</c>.</summary>
    GridField? GetGridField();

    /// <summary>Java <c>WEditor.isReadWrite()</c>.</summary>
    bool IsReadWrite();
}
