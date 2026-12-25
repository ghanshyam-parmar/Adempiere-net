using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WEditor</c> (752 J, first part): the abstract editor base - GridField, read-write flag,
/// the component handle. (WStringEditor is a further stub so the two small editors below compile.)
/// </summary>
public abstract class WEditor
{
    /// <summary>The grid field (Java getGridField).</summary>
    public GridField? gridField { get; }

    /// <summary>Java ctor.</summary>
    protected WEditor(GridField? gridField) => this.gridField = gridField;

    /// <summary>Java <c>getGridField()</c>.</summary>
    public GridField? getGridField() => gridField;

    /// <summary>Java <c>isReadWrite()</c>.</summary>
    public virtual bool isReadWrite() => true;
}
