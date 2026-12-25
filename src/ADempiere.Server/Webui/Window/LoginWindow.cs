using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.LoginWindow</c> (243 J, partial): the login window.</summary>
public class LoginWindow : Component.FWindow
{
    /// <summary>The typed password.</summary>
    public string? TypedPassword { get; set; }

    /// <summary>Java <c>LoginWindow()</c>.</summary>
    public LoginWindow()
    {
    }

    /// <summary>Java <c>loginOk(String, String)</c>.</summary>
    public void loginOk(string? userName, string? password)
    {
        TypedPassword = password;
    }

    /// <summary>Java <c>loginOk(MUser)</c>.</summary>
    public void loginOk(MUser user)
    {
    }

    /// <summary>Java <c>resetPassword()</c>.</summary>
    public void resetPassword()
    {
    }

    /// <summary>Java <c>newPassword()</c>.</summary>
    public void newPassword()
    {
    }

    /// <summary>Java <c>loginCompleted()</c>.</summary>
    public void loginCompleted()
    {
    }

    /// <summary>Java <c>loginCancelled()</c>.</summary>
    public void loginCancelled()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? getTypedPassword() => TypedPassword;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
