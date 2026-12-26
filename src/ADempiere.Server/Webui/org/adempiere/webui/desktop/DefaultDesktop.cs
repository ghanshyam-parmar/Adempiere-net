using org.adempiere.webui.part;
using org.adempiere.webui.util;

namespace org.adempiere.webui.desktop;

/// <summary>Port of <c>org.adempiere.webui.desktop.DefaultDesktop</c> (527 J, partial).</summary>
public class DefaultDesktop : TabbedDesktop
{
    /// <summary>Java ctor.</summary>
    public DefaultDesktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component)</c>.</summary>
    protected override object? doCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? getComponent() => this;

    /// <inheritdoc />
    public override void onMenuSelected(int menuId)
    {
    }

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    public override void onServerPush(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>logout()</c>.</summary>
    public override void logout()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java page (Page).</summary>
    private object? m_page;

    /// <summary>Java <c>setPage(Page page)</c>: stores the page (the ZK layout page binding is not ported).</summary>
    public override void setPage(object? page) => m_page = page;

    /// <summary>Java <c>preOpenNewTab()</c>: hides the menu (autoHideMenu is a ZK visual effect, not ported).</summary>
    protected new void preOpenNewTab()
    {
    }

    /// <summary>Java <c>updateUI()</c>: refreshes the Home tab title with the activity counts.</summary>
    public void updateUI()
    {
        var home = Compiere.Util.Msg.GetMsg(Compiere.Util.Env.GetCtx(), "Home").Replace("&", string.Empty);
        windowContainer?.setTabTitle(0, home, null);
    }
}


