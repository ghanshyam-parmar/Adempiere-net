using Component = org.adempiere.webui.component;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.IDashboardPanel</c> (34 J).</summary>
public interface IDashboardPanel : IServerPushCallback
{
    /// <summary>Java <c>refresh(ServerPushTemplate)</c>.</summary>
    void Refresh(ServerPushTemplate template);
}
