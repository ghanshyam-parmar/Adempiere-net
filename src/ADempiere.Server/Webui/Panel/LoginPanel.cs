using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.LoginPanel</c> (574 J, partial): the login panel.</summary>
public class LoginPanel : Component.Window
{
    /// <summary>The typed password (Java getTypedPassword/setTypedPassword).</summary>
    public string? TypedPassword { get; private set; }

    /// <summary>Java ctor.</summary>
    public LoginPanel(IDictionary<string, object?> ctx, object? loginWindow)
    {
    }

    /// <summary>Java <c>validateLogin()</c>.</summary>
    public void ValidateLogin()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void SetTypedPassword(string? password) => TypedPassword = password;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
