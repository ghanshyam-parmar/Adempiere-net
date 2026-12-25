using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>
/// Port of <c>org.adempiere.webui.IWebClient</c> (59 J). The ZK types of the Java signatures (<c>IDesktop</c>, <c>Page</c>,
/// <c>Keylistener</c>) have no .NET counterpart - the port uses object; the List is <see cref="System.Collections.IList"/>.
/// </summary>
public interface IWebClient
{
    /// <summary>Java <c>loginCompleted</c>.</summary>
    void loginCompleted();

    /// <summary>Java <c>logout</c>.</summary>
    void logout();

    /// <summary>Java <c>getApplicationDesktop</c>.</summary>
    object? getApplicationDesktop();

    /// <summary>Java <c>changeRole(MUser)</c>.</summary>
    void changeRole(MUser user);

    /// <summary>Java <c>getPage</c>.</summary>
    object? getPage();

    /// <summary>Java <c>getChildren</c>.</summary>
    System.Collections.IList getChildren();

    /// <summary>Java <c>detach</c>.</summary>
    void detach();

    /// <summary>Java <c>clearDesktop</c>.</summary>
    void clearDesktop();

    /// <summary>Java <c>getKeylistener</c>.</summary>
    object? getKeylistener();
}
