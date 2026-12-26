using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.LoginWindow</c> (243 J, partial): the login window.</summary>
public class LoginWindow : Component.FWindow
{
    /// <summary>The typed password.</summary>
    public string? typedPassword { get; set; }

    /// <summary>Java boolean isPassReset.</summary>
    private bool m_isPassReset;

    /// <summary>Java <c>LoginWindow()</c>.</summary>
    public LoginWindow()
    {
    }

    /// <summary>Java <c>loginOk(String, String)</c>.</summary>
    public void loginOk(string? userName, string? password)
    {
        typedPassword = password;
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
    public string? getTypedPassword() => typedPassword;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>setTypedPassword(String password)</c>.</summary>
    public void setTypedPassword(string? password) => typedPassword = password;

    /// <summary>Java <c>setPassReset(boolean isPassReset)</c>.</summary>
    public void setPassReset(bool isPassReset) => m_isPassReset = isPassReset;

    /// <summary>Java <c>isPassReset()</c>.</summary>
    public bool isPassReset() => m_isPassReset;

    /// <summary>Java <c>cleanup()</c>: detaches the login panels (the panels are not modelled by the port).</summary>
    public void cleanup()
    {
    }

    /// <summary>Java <c>changeRole(Locale locale, Properties ctx)</c>: switches the context, signs the user in and shows the
    /// role panel (the role panel is not modelled; the user loginOk is called).</summary>
    public void changeRole(object? locale, IDictionary<string, object?>? ctx)
    {
        if (ctx is not null)
        {
            Compiere.Util.Env.SetCtx(ctx);
        }

        var user = MUser.Get(Compiere.Util.Env.GetCtx(), Compiere.Util.Env.GetAD_User_ID(Compiere.Util.Env.GetCtx()));
        loginOk(user);
    }

    /// <summary>Java <c>externalAuthentication(Locale locale, Properties ctx, MUser user)</c>: signs the external user in.</summary>
    public void externalAuthentication(object? locale, IDictionary<string, object?>? ctx, MUser user)
    {
        if (ctx is not null)
        {
            Compiere.Util.Env.SetCtx(ctx);
        }

        loginOk(user);
    }
}
