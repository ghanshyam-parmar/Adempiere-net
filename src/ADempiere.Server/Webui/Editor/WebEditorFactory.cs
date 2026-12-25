using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WebEditorFactory</c> (236 J, partial): the editor factory. The Java factory switches on the
/// field display type / reference and builds the matching W*Editor; the port currently returns the generic string editor for every field
/// (documented reduction) until all the W*Editor classes are ported.
/// </summary>
public static class WebEditorFactory
{
    /// <summary>Java <c>getEditor(GridField, boolean tableEditor)</c>.</summary>
    public static WEditor GetEditor(GridField gridField, bool tableEditor) => new WStringEditor(gridField);

    /// <summary>Java <c>getEditor(GridTab, GridField, boolean tableEditor)</c>.</summary>
    public static WEditor GetEditor(GridTab gridTab, GridField gridField, bool tableEditor) => new WStringEditor(gridField);
}
