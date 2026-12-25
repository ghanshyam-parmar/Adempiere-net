using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WPasswordEditor</c> (37 J).</summary>
public class WPasswordEditor : WStringEditor
{
    /// <summary>Java ctor: a password-type string editor.</summary>
    public WPasswordEditor(GridField gridField) : base(gridField) => setTypePassword(true);
}
