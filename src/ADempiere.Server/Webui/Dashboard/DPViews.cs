using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.theme;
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

    /// <summary>Java <c>createViewPanel()</c>: the info-window buttons allowed for the role (Vbox substituted by a List).</summary>
    public List<ToolBarButton> createViewPanel()
    {
        var buttons = new List<ToolBarButton>();
        void Add(string name, string message, string image)
        {
            buttons.Add(new ToolBarButton(name)
            {
                Label = Msg.GetMsg(Env.GetCtx(), message).Replace("&", string.Empty),
                Image = ITheme.IMAGE_FOLDER_DARK + image,
            });
        }

        if (AEnv.canAccessInfo("PRODUCT")) Add("InfoProduct", "InfoProduct", "InfoProduct16.png");
        if (AEnv.canAccessInfo("BPARTNER")) Add("InfoBPartner", "InfoBPartner", "InfoBPartner16.png");
        if (MRole.GetDefault().IsShowAcct == "Y" && AEnv.canAccessInfo("ACCOUNT")) Add("InfoAccount", "InfoAccount", "InfoAccount16.png");
        if (AEnv.canAccessInfo("SCHEDULE")) Add("InfoSchedule", "InfoSchedule", "InfoSchedule16.png");
        if (AEnv.canAccessInfo("ORDER")) Add("InfoOrder", "InfoOrder", "Info16.png");
        if (AEnv.canAccessInfo("INVOICE")) Add("InfoInvoice", "InfoInvoice", "Info16.png");
        if (AEnv.canAccessInfo("INOUT")) Add("InfoInOut", "InfoInOut", "Info16.png");
        if (AEnv.canAccessInfo("PAYMENT")) Add("InfoPayment", "InfoPayment", "Info16.png");
        if (AEnv.canAccessInfo("CASHJOURNAL")) Add("InfoCashLine", "InfoCashLine", "Info16.png");
        if (AEnv.canAccessInfo("RESOURCE")) Add("InfoAssignment", "InfoAssignment", "Info16.png");
        if (AEnv.canAccessInfo("ASSET")) Add("InfoAsset", "InfoAsset", "Info16.png");
        return buttons;
    }
}
