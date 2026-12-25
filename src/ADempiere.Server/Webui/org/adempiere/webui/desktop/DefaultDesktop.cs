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
}


