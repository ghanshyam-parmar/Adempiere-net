using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WUnknownEditor</c> (40 J): a readonly string editor.</summary>
public class WUnknownEditor : WStringEditor
{
    /// <summary>Java ctor: setComponentReadonly(true).</summary>
    public WUnknownEditor(GridField GridField) : base(GridField) => setComponentReadonly(true);
}
