using Compiere.Model;
using Compiere.MiniGrid;
using Component = org.adempiere.webui.component;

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

    /// <summary>Java <c>InfoProductPanel(int windowNo, boolean modal, int M_Warehouse_ID, int M_PriceList_ID, int
    /// record_id, String value, boolean multipleSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoProductPanel(int windowNo, bool modal, int M_Warehouse_ID, int M_PriceList_ID, int recordId,
        string? value, bool multipleSelection, bool saveResults, string? whereClause)
        : base(windowNo, modal, "p", "M_Product_ID", multipleSelection, saveResults, whereClause)
    {
        _ = M_Warehouse_ID;
        _ = M_PriceList_ID;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public override void initInfo()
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
    public override string? getSQLWhere() => null;

    /// <summary>Java <c>zoom()</c>: zoom to M_Product for the selected row key (AEnv.zoom with the SO window of M_Product).</summary>
    public override void zoom()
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
    public override void onEvent(object? e)
    {
    }

    /// <summary>Java m_M_Product_ID.</summary>
    private int m_M_Product_ID;

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>getOrderClause()</c>: ", pc.Name" when no category filter, then ", Value", plus
    /// ", QtyAvailable DESC" when a warehouse filter is active (the price list margin ordering is omitted: no price list field
    /// in the port).</summary>
    protected new string getOrderClause()
    {
        var orderClause = string.Empty;
        if (M_Product_Category_ID <= 0)
        {
            orderClause += ", pc.Name";
        }

        orderClause += ", Value";
        if (m_ATP_M_Warehouse_ID != 0)
        {
            orderClause += ", QtyAvailable DESC";
        }

        if (orderClause.StartsWith(", ", StringComparison.Ordinal))
        {
            orderClause = orderClause[2..];
        }

        return orderClause;
    }

    /// <summary>Java <c>recordSelected(int key)</c>: refreshes when the selected product changed.</summary>
    protected override void recordSelected(int key)
    {
        if (m_M_Product_ID != key)
        {
            refresh();
        }
    }

    /// <summary>Java <c>noRecordSelected()</c>: nothing selected - clears the product id.</summary>
    protected override void noRecordSelected()
    {
        m_M_Product_ID = 0;
    }

    /// <summary>Java <c>refresh()</c>: adopts the lead row key of the main table as m_M_Product_ID.</summary>
    protected override void refresh()
    {
        var leadRowKey = p_table.getLeadRowKey();
        if (m_M_Product_ID != leadRowKey)
        {
            m_M_Product_ID = leadRowKey;
        }
    }

    /// <summary>Java <c>saveSelectionDetail()</c>: publishes M_Product_ID and the attribute/locator defaults into the info
    /// tab context for callouts.</summary>
    public override void saveSelectionDetail()
    {
        var ID = getSelectedRowKey();
        Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), p_WindowNo, Compiere.Util.Env.TAB_INFO, "M_Product_ID",
            ID is null ? "0" : ID.Value.ToString());
        Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), p_WindowNo, Compiere.Util.Env.TAB_INFO, "M_AttributeSetInstance_ID", "0");
        Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), p_WindowNo, Compiere.Util.Env.TAB_INFO, "M_Locator_ID", "0");
    }

    /// <summary>Java <c>setParameters(PreparedStatement, boolean)</c>: the filter values are inlined in the WHERE clause.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }

    /// <summary>Java INDEX_PATTRIBUTE: index of the IsInstanceAttribute column (the last layout column).</summary>
    private int INDEX_PATTRIBUTE;

    /// <summary>Java m_PAttributeButton: the "Product Attribute" button (created by the ZK UI; null in the port).</summary>
    private Component.Button? m_PAttributeButton { get; set; }

    /// <summary>Java <c>getTableLayout()</c>: the product info columns (key, discontinued, category, value, name, UPC, SKU,
    /// UOM, vendor and the attribute-instance flag). The price-list and warehouse quantity columns are omitted because the
    /// port has no fPriceList_ID/fWarehouse_ID/fProductCategory_ID filter fields.</summary>
    protected override ColumnInfo[]? getTableLayout()
    {
        var ctx = Compiere.Util.Env.GetCtx();
        var list = new List<ColumnInfo>
        {
            new(" ", "p.M_Product_ID", typeof(Compiere.Util.IDColumn), false),
            new(Compiere.Util.Msg.Translate(ctx, "Discontinued")[..1], "p.Discontinued", typeof(bool)),
            new(Compiere.Util.Msg.Translate(ctx, "M_Product_Category_ID"), "pc.Name", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "Value"), "p.Value", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "Name"), "p.Name", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "UPC"), "p.UPC", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "SKU"), "p.SKU", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "C_UOM_ID"), "u.name", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "Vendor"), "bp.Name", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "IsInstanceAttribute"), "pa.IsInstanceAttribute", typeof(bool)),
        };

        INDEX_PATTRIBUTE = list.Count - 1; //	last item
        return list.ToArray();
    }

    /// <summary>Java <c>enableButtons()</c>: the attribute button is enabled when the lead row's product has instance
    /// attributes and (for multi selection) only one record is checked; then the base button logic runs.</summary>
    protected override void enableButtons()
    {
        if (m_PAttributeButton is not null)
        {
            if (p_table is null)
            {
                return;
            }

            var row = p_table.getSelectedIndex();
            var rows = p_table.getRowCount();
            if (p_table.getShowTotals())
            {
                rows -= 1;
            }

            if (row < 0 || row > rows)
            {
                m_PAttributeButton.setEnabled(false);
                base.enableButtons();
                return;
            }

            var enabled = false;
            try
            {
                enabled = p_table.getValueAt(row, INDEX_PATTRIBUTE) is bool value && value;
            }
            catch (Exception)
            {
                enabled = false;
            }

            if (enabled && p_table.isMultiSelection())
            {
                var checkedRows = getNumRecordsSelected();
                if (checkedRows > 1)
                {
                    enabled = false;
                }
            }

            m_PAttributeButton.setEnabled(enabled);
        }

        base.enableButtons();
    }

    /// <summary>Java <c>hasOutstandingChanges()</c>: no tracked filter editors exist in the port (the filter fields are
    /// not modelled), so there are never outstanding changes.</summary>
    protected override bool hasOutstandingChanges() => false;

    /// <summary>Java <c>setFieldOldValues()</c>: records the filter editor old values (no filter editors in the port).</summary>
    protected override void setFieldOldValues()
    {
    }
}
