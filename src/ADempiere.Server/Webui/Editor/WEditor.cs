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

    /// <summary>Visible state (Java isVisible/setVisible; the ZK label follows the component).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>Java <c>setVisible(boolean)</c>.</summary>
    public virtual void setVisible(bool visible) => Visible = visible;

    /// <summary>Java <c>isReadWrite()</c>.</summary>
    public virtual bool isReadWrite() => true;

    /// <summary>The mandatory flag (Java mandatory).</summary>
    private bool editorMandatory;

    /// <summary>Java <c>isMandatory()</c>.</summary>
    public virtual bool isMandatory() => editorMandatory;

    /// <summary>Java <c>setMandatory(boolean)</c>.</summary>
    public virtual void setMandatory(bool mandatory) => editorMandatory = mandatory;

    /// <summary>Java <c>fillHorizontal()</c>: stretch the component to fill the grid cell (ZK only).</summary>
    public virtual void fillHorizontal()
    {
    }

    /// <summary>Java <c>getPopupMenu()</c>: the editor context menu (null in the base).</summary>
    public virtual WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>dynamicDisplay()</c>: reload the component's display (no-op in the base).</summary>
    public virtual void dynamicDisplay()
    {
    }
}
