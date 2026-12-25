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
    public void LoginOk(string? userName, string? password)
    {
        TypedPassword = password;
    }

    /// <summary>Java <c>loginOk(MUser)</c>.</summary>
    public void LoginOk(MUser user)
    {
    }

    /// <summary>Java <c>resetPassword()</c>.</summary>
    public void ResetPassword()
    {
    }

    /// <summary>Java <c>newPassword()</c>.</summary>
    public void NewPassword()
    {
    }

    /// <summary>Java <c>loginCompleted()</c>.</summary>
    public void LoginCompleted()
    {
    }

    /// <summary>Java <c>loginCancelled()</c>.</summary>
    public void LoginCancelled()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
