using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.LoginPanel</c> (574 J, partial): the login panel.</summary>
public class LoginPanel : Component.Window
{
    /// <summary>The typed password (Java getTypedPassword/setTypedPassword).</summary>
    public string? typedPassword { get; private set; }

    /// <summary>Java ctor.</summary>
    public LoginPanel(IDictionary<string, object?> ctx, object? loginWindow)
    {
    }

    /// <summary>Java <c>validateLogin()</c>.</summary>
    public void validateLogin()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? getTypedPassword() => typedPassword;

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void setTypedPassword(string? password) => typedPassword = password;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
