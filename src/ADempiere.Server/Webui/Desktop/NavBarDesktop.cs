using org.adempiere.webui.part;
using org.adempiere.webui.util;

namespace org.adempiere.webui.desktop;

/// <summary>Port of <c>org.adempiere.webui.desktop.NavBarDesktop</c> (519 J, partial).</summary>
public class NavBarDesktop : TabbedDesktop
{
    /// <summary>Java ctor.</summary>
    public NavBarDesktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component)</c>.</summary>
    protected override object? doCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? getComponent() => this;

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    public override void onServerPush(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>logout()</c>.</summary>
    public override void logout()
    {
    }

    /// <summary>Java <c>updateUI()</c>.</summary>
    public void updateUI()
    {
    }
}



