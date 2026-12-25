using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps.graph;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPDocumentStatus</c> (51 J).</summary>
public class DPDocumentStatus : DashboardPanel
{
    private readonly WDocumentStatusPanel? statusPanel;

    /// <summary>Java ctor: appends the singleton WDocumentStatusPanel.get().</summary>
    public DPDocumentStatus()
    {
        statusPanel = WDocumentStatusPanel.get();
    }

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
        statusPanel?.refresh();
        template.execute(this);
    }

    /// <inheritdoc />
    public override void updateUI()
    {
        statusPanel?.updateUI();
    }
}
