using Compiere.Model;

namespace org.adempiere.webui.editor;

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
    public object? getComponent() => null;

    /// <summary>Sets the readonly state (Java getComponent().setReadonly).</summary>
    public void SetComponentReadonly(bool readOnly) => Readonly = readOnly;
}

