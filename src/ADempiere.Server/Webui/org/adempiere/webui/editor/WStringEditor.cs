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
    public WStringEditor(GridField? GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>setTypePassword</c>.</summary>
    public void setTypePassword(bool typePassword) => TypePassword = typePassword;

    /// <summary>Java <c>getComponent()</c> - the ZK component substitution.</summary>
    public object? getComponent() => null;

    /// <summary>Sets the readonly state (Java getComponent().setReadonly).</summary>
    public void setComponentReadonly(bool readOnly) => Readonly = readOnly;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;
}

