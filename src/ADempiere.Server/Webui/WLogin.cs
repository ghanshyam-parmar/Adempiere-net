using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.WLogin</c> (222 J, partial): the login UI part.</summary>
public class WLogin : AbstractUIPart
{
    /// <summary>The typed password (Java getTypedPassword).</summary>
    public string? TypedPassword { get; private set; }

    /// <summary>Java <c>WLogin()</c>.</summary>
    public WLogin()
    {
    }

    /// <inheritdoc />
    protected override object? doCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? getComponent() => this;

    /// <summary>Java <c>changeRole(Locale, Properties)</c>.</summary>
    public void ChangeRole(object? locale, IDictionary<string, object?>? properties)
    {
    }

    /// <summary>Java <c>externalAuthentication(Locale, Properties, MUser)</c>.</summary>
    public void ExternalAuthentication(object? locale, IDictionary<string, object?>? properties, MUser? user)
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void SetTypedPassword(string? password) => TypedPassword = password;

    /// <summary>Java <c>cleanup()</c>.</summary>
    public void Cleanup()
    {
    }
}


