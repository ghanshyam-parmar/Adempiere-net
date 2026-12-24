using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

/// <summary>Port of <c>org.adempiere.webui.editor.IZoomableEditor</c> (24 J): the zoom contract.</summary>
public interface IZoomableEditor
{
    /// <summary>Java <c>actionZoom()</c>.</summary>
    void ActionZoom();
}

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WEditor</c> (752 J, first part): the abstract editor base - GridField, read-write flag,
/// the component handle. (WStringEditor is a further stub so the two small editors below compile.)
/// </summary>
public abstract class WEditor
{
    /// <summary>The grid field (Java getGridField).</summary>
    public GridField? GridField { get; }

    /// <summary>Java ctor.</summary>
    protected WEditor(GridField? gridField) => GridField = gridField;

    /// <summary>Java <c>getGridField()</c>.</summary>
    public GridField? GetGridField() => GridField;

    /// <summary>Java <c>isReadWrite()</c>.</summary>
    public virtual bool IsReadWrite() => true;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WStringEditor</c> (305 J, first part): the string editor base.</summary>
public class WStringEditor : WEditor
{
    /// <summary>Password type (Java setTypePassword).</summary>
    public bool TypePassword { get; private set; }

    /// <summary>Readonly (Java getComponent().setReadonly).</summary>
    public bool Readonly { get; private set; }

    /// <summary>Java ctor.</summary>
    public WStringEditor(GridField? gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>setTypePassword</c>.</summary>
    public void SetTypePassword(bool typePassword) => TypePassword = typePassword;

    /// <summary>Java <c>getComponent()</c> - the ZK component substitution.</summary>
    public object? GetComponent() => null;

    /// <summary>Sets the readonly state (Java getComponent().setReadonly).</summary>
    public void SetComponentReadonly(bool readOnly) => Readonly = readOnly;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WPasswordEditor</c> (37 J).</summary>
public class WPasswordEditor : WStringEditor
{
    /// <summary>Java ctor: a password-type string editor.</summary>
    public WPasswordEditor(GridField gridField) : base(gridField) => SetTypePassword(true);
}

/// <summary>Port of <c>org.adempiere.webui.editor.WUnknownEditor</c> (40 J): a readonly string editor.</summary>
public class WUnknownEditor : WStringEditor
{
    /// <summary>Java ctor: SetComponentReadonly(true).</summary>
    public WUnknownEditor(GridField gridField) : base(gridField) => SetComponentReadonly(true);
}
