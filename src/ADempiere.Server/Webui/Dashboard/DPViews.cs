using Compiere.Model.Core;
using org.adempiere.webui.@event;
using org.adempiere.webui.acct;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.panel;
using org.adempiere.webui.util;
using org.adempiere.webui.window;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPViews</c> (210 J, partial): the views dashboard panel.</summary>
public class DPViews : DashboardPanel
{
    /// <summary>Java ctor.</summary>
    public DPViews()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>: a ToolBarButton click dispatches to the matching Info window.</summary>
    public void onEvent(object? e)
    {
        if (e is not ZkEvent evt || evt.getName() != "onClick" || evt.getTarget() is not ToolBarButton btn)
        {
            return;
        }

        var actionCommand = btn.Name;
        const int windowNo = 0;
        switch (actionCommand)
        {
            case "InfoProduct" when AEnv.canAccessInfo("PRODUCT"): InfoPanel.showProduct(windowNo); break;
            case "InfoBPartner" when AEnv.canAccessInfo("BPARTNER"): InfoPanel.showBPartner(windowNo); break;
            case "InfoAsset" when AEnv.canAccessInfo("ASSET"): InfoPanel.showAsset(windowNo); break;
            case "InfoAccount" when MRole.GetDefault().IsShowAcct == "Y" && AEnv.canAccessInfo("ACCOUNT"): new WAcctViewer(); break;
            case "InfoSchedule" when AEnv.canAccessInfo("SCHEDULE"): new InfoSchedule(null, false); break;
            case "InfoOrder" when AEnv.canAccessInfo("ORDER"): InfoPanel.showOrder(windowNo, ""); break;
            case "InfoInvoice" when AEnv.canAccessInfo("INVOICE"): InfoPanel.showInvoice(windowNo, ""); break;
            case "InfoInOut" when AEnv.canAccessInfo("INOUT"): InfoPanel.showInOut(windowNo, ""); break;
            case "InfoPayment" when AEnv.canAccessInfo("PAYMENT"): InfoPanel.showPayment(windowNo, ""); break;
            case "InfoCashLine" when AEnv.canAccessInfo("CASHJOURNAL"): InfoPanel.showCashLine(windowNo, ""); break;
            case "InfoAssignment" when AEnv.canAccessInfo("RESOURCE"): InfoPanel.showAssignment(windowNo, ""); break;
        }
    }
}
