using Component = org.adempiere.webui.component;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DashboardPanel</c> (41 J): the abstract dashboard panel.</summary>
public abstract class DashboardPanel : Component.Window, IDashboardPanel
{
    /// <inheritdoc />
    public virtual void refresh(ServerPushTemplate template)
    {
    }

    /// <inheritdoc />
    public virtual void updateUI()
    {
    }
}
