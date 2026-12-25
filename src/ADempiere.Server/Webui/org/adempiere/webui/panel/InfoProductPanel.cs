using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoProductPanel</c> (2126 J, partial): the product info panel.</summary>
public class InfoProductPanel : InfoPanel
{
    /// <summary>M_ATP_M_Warehouse_ID.</summary>
    protected int m_ATP_M_Warehouse_ID;

    /// <summary>M_Product_Category_ID.</summary>
    public int M_Product_Category_ID { get; private set; }

    /// <summary>M_AttributeSet_ID.</summary>
    public int M_AttributeSet_ID { get; private set; }

    /// <summary>Java ctor.</summary>
    public InfoProductPanel(int windowNo, int recordId = 0, string? value = null)
    {
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void initInfo()
    {
    }

    /// <summary>Java <c>getFromClause()</c>: M_Product with the attribute set / current vendor / category / bpartner / UOM joins
    /// (the Java price-list join is omitted: the port has no fPriceList_ID field).</summary>
    public new string getFromClause()
    {
        var from = "M_Product p";
        from += " LEFT OUTER JOIN M_AttributeSet pa ON (p.M_AttributeSet_ID=pa.M_AttributeSet_ID)"
            + " LEFT OUTER JOIN M_Product_PO ppo ON (p.M_Product_ID=ppo.M_Product_ID and ppo.IsCurrentVendor='Y' and ppo.IsActive='Y')"
            + " LEFT OUTER JOIN M_Product_Category pc ON (p.M_Product_Category_ID=pc.M_Product_Category_ID)"
            + " LEFT OUTER JOIN C_BPartner bp ON (ppo.C_BPartner_ID=bp.C_BPartner_ID)"
            + " LEFT OUTER JOIN C_UOM u ON (p.C_UOM_ID=u.C_UOM_ID)";
        return from;
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? getSQLWhere() => null;

    /// <summary>Java <c>zoom()</c>: zoom to M_Product for the selected row key (AEnv.zoom with the SO window of M_Product).</summary>
    public void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var productId = Convert.ToInt32(key);
        var query = new MQuery("M_Product");
        query.AddRestriction("M_Product_ID", MQuery.EQUAL, productId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("M_Product", true);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasHistory()</c> - true (the product info panel has the invoice history).</summary>
    protected override bool hasHistory() => true;

    /// <summary>Java <c>showHistory()</c>: opens the InvoiceHistory window for the selected product.</summary>
    protected override void showHistory()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        _ = new InvoiceHistory(this);
    }

    /// <summary>Java <c>getM_Product_Category_ID()</c>.</summary>
    public int getM_Product_Category_ID() => M_Product_Category_ID;

    /// <summary>Java <c>getM_AttributeSet_ID()</c>.</summary>
    public int getM_AttributeSet_ID() => M_AttributeSet_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
