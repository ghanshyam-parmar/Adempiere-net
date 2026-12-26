using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.RolePanel</c> (555 J, partial): the role-selection panel.</summary>
public class RolePanel : Component.Window
{
    /// <summary>The user name.</summary>
    public string? userName { get; }

    /// <summary>Java ctor (ctx, loginWindow, userName, password).</summary>
    public RolePanel(IDictionary<string, object?> ctx, object? loginWindow, string? userName, string? password)
    {
        this.userName = userName;
    }

    /// <summary>Java <c>validateRoles()</c>.</summary>
    public void validateRoles()
    {
    }

    /// <summary>Java <c>changeRole(Properties ctx)</c>.</summary>
    public void changeRole(IDictionary<string, object?> ctx)
    {
    }

    /// <summary>Java <c>cleanup()</c>.</summary>
    public void cleanup()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>isDeferrable()</c> - false.</summary>
    public bool isDeferrable() => false;
}
