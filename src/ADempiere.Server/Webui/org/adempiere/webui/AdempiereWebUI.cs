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
    public void onCreate()
    {
    }

    /// <summary>Java <c>onOk()</c>.</summary>
    public void onOk()
    {
    }

    /// <summary>Java <c>onCancel()</c>.</summary>
    public void onCancel()
    {
    }

    /// <inheritdoc />
    public void loginCompleted()
    {
    }

    /// <inheritdoc />
    public void logout()
    {
    }

    /// <inheritdoc />
    public object? getApplicationDesktop() => null;

    /// <inheritdoc />
    public void changeRole(MUser user)
    {
    }

    /// <inheritdoc />
    public new object? getPage() => null;

    /// <inheritdoc />
    public new System.Collections.IList getChildren() => new System.Collections.ArrayList();

    /// <inheritdoc />
    public new void detach()
    {
    }

    /// <inheritdoc />
    public void clearDesktop()
    {
    }

    /// <inheritdoc />
    public object? getKeylistener() => null;

    /// <summary>Java <c>onEvent(Event)</c> (the ZK event type is not ported; the listener bodies are substituted by the
    /// component's public API).</summary>
    public void onEvent(object? eventArg)
    {
    }
}
