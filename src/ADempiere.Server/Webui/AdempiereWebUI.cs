using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>
/// Port of <c>org.adempiere.webui.AdempiereWebUI</c> (475 J, partial): the ZK web application / main window.
/// </summary>
public class AdempiereWebUI : Component.Window, IWebClient
{
    /// <summary>APP_NAME.</summary>
    public const string APP_NAME = "ADempiere";

    /// <summary>UID.</summary>
    public const string UID = "3.5";

    /// <summary>Java ctor.</summary>
    public AdempiereWebUI()
    {
    }

    /// <summary>Java <c>onCreate()</c>.</summary>
    public void OnCreate()
    {
    }

    /// <summary>Java <c>onOk()</c>.</summary>
    public void OnOk()
    {
    }

    /// <summary>Java <c>onCancel()</c>.</summary>
    public void OnCancel()
    {
    }

    /// <inheritdoc />
    public void LoginCompleted()
    {
    }

    /// <inheritdoc />
    public void Logout()
    {
    }

    /// <inheritdoc />
    public object? GetApplicationDesktop() => null;

    /// <inheritdoc />
    public void ChangeRole(MUser user)
    {
    }

    /// <inheritdoc />
    public object? GetPage() => null;

    /// <inheritdoc />
    public System.Collections.IList GetChildren() => new System.Collections.ArrayList();

    /// <inheritdoc />
    public void Detach()
    {
    }

    /// <inheritdoc />
    public void ClearDesktop()
    {
    }

    /// <inheritdoc />
    public object? GetKeylistener() => null;
}
