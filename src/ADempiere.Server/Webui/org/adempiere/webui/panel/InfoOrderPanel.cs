using Compiere.Model;
using Compiere.MiniGrid;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoOrderPanel</c> (575 J, partial): the order info panel.</summary>
public class InfoOrderPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoOrderPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoOrderPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoOrderPanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "o", "C_Order_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>initComponents()</c>.</summary>
    public void initComponents()
    {
    }

    /// <summary>Java <c>statInit()</c>.</summary>
    public void statInit()
    {
    }

    //	Filter fields (Java InfoOrderPanel fields; ZK widgets substituted by their values)
    /// <summary>Java fieldID.</summary>
    public int fieldID { get; set; }

    /// <summary>Java fDocumentNo.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();
    /// <summary>Java fDescription.</summary>
    public Component.Textbox fDescription { get; set; } = new();
    /// <summary>Java fPOReference.</summary>
    public Component.Textbox fPOReference { get; set; } = new();
    /// <summary>Java fBPartner_ID (WEditor value).</summary>
    public object? fBPartner_ID { get; set; }
    /// <summary>Java fDateFrom.</summary>
    public DateTime? fDateFrom { get; set; }
    /// <summary>Java fDateTo.</summary>
    public DateTime? fDateTo { get; set; }
    /// <summary>Java fAmtFrom.</summary>
    public decimal? fAmtFrom { get; set; }
    /// <summary>Java fAmtTo.</summary>
    public decimal? fAmtTo { get; set; }

    /// <summary>Java fIsSOTrx (Checkbox).</summary>
    public bool fIsSOTrx { get; set; } = true;

    /// <summary>Java fIsDelivered (Checkbox).</summary>
    public bool fIsDelivered { get; set; }

    /// <summary>Java <c>getSQLWhere()</c>: C_Order filter clauses (ID / DocumentNo / Description / POReference / BPartner /
    /// DateOrdered from-to / GrandTotal from-to / IsSOTrx / IsDelivered).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        //	=> ID
        if (fieldID != 0)
        {
            sql.Append(" AND o.C_Order_ID = ?");
        }

        if (InfoPanel.isValidSQLText(fDocumentNo))
        {
            sql.Append(" AND UPPER(o.DocumentNo) LIKE ?");
        }

        if (InfoPanel.isValidSQLText(fDescription))
        {
            sql.Append(" AND UPPER(o.Description) LIKE ?");
        }

        if (InfoPanel.isValidSQLText(fPOReference))
        {
            sql.Append(" AND UPPER(o.POReference) LIKE ?");
        }

        if (fBPartner_ID is not null)
        {
            sql.Append(" AND o.C_BPartner_ID=?");
        }

        if (fDateFrom is not null || fDateTo is not null)
        {
            if (fDateFrom is null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(o.DateOrdered, 'DD') <= ?");
            }
            else if (fDateFrom is not null && fDateTo is null)
            {
                sql.Append(" AND TRUNC(o.DateOrdered, 'DD') >= ?");
            }
            else if (fDateFrom is not null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(o.DateOrdered, 'DD') BETWEEN ? AND ?");
            }
        }

        if (fAmtFrom is not null || fAmtTo is not null)
        {
            if (fAmtFrom is null && fAmtTo is not null)
            {
                sql.Append(" AND o.GrandTotal <= ?");
            }
            else if (fAmtFrom is not null && fAmtTo is null)
            {
                sql.Append(" AND o.GrandTotal >= ?");
            }
            else if (fAmtFrom is not null && fAmtTo is not null)
            {
                sql.Append(" AND o.GrandTotal BETWEEN ? AND ?");
            }
        }

        sql.Append(" AND o.IsSOTrx=?");
        sql.Append(" AND o.IsDelivered=?");
        return sql.ToString();
    }

    /// <summary>Java <c>zoom()</c>: zoom to C_Order for the selected key (SO or PO window per fIsSOTrx).</summary>
    public override void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var orderId = Convert.ToInt32(key);
        var query = new MQuery("C_Order");
        query.AddRestriction("C_Order_ID", MQuery.EQUAL, orderId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("C_Order", fIsSOTrx);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>.</summary>
    protected override bool hasOutstandingChanges() => false;

    /// <summary>Java <c>setFieldOldValues()</c>: stores the old values of the filter text fields for change detection.</summary>
    protected override void setFieldOldValues()
    {
        fDescription.set_oldValue();
        fDocumentNo.set_oldValue();
        fPOReference.set_oldValue();
    }

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: the values are inlined in the WHERE
    /// clause (the PreparedStatement binding is not ported).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }

    /// <summary>Java <c>onEvent(Event e)</c>: refreshes the filter labels (the ZK Event target is not ported).</summary>
    public override void onEvent(object? e)
    {
    }

    /// <summary>Java <c>getTableLayout()</c>: the order info columns (key, partner, date ordered, document no, currency,
    /// grand total, converted amount, SO flag, description, PO reference, delivered/received and doc status).</summary>
    protected override ColumnInfo[]? getTableLayout()
    {
        var ctx = Compiere.Util.Env.GetCtx();
        var list = new List<ColumnInfo>
        {
            new(" ", "o.C_Order_ID", typeof(Compiere.Util.IDColumn)),
            new(Compiere.Util.Msg.Translate(ctx, "C_BPartner_ID"),
                "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=o.C_BPartner_ID)", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "DateOrdered"), "o.DateOrdered", typeof(DateTime)),
            new(Compiere.Util.Msg.Translate(ctx, "DocumentNo"), "o.DocumentNo", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "C_Currency_ID"),
                "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=o.C_Currency_ID)", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "GrandTotal"), "o.GrandTotal", typeof(decimal)),
            new(Compiere.Util.Msg.Translate(ctx, "ConvertedAmount"),
                "currencyBase(o.GrandTotal,o.C_Currency_ID,o.DateAcct, o.AD_Client_ID,o.AD_Org_ID)", typeof(decimal)),
            new(Compiere.Util.Msg.Translate(ctx, "IsSOTrx"), "o.IsSOTrx", typeof(bool)),
            new(Compiere.Util.Msg.Translate(ctx, "Description"), "o.Description", typeof(string)),
            new(Compiere.Util.Msg.Translate(ctx, "POReference"), "o.POReference", typeof(string)),
        };
        if (fIsSOTrx)
        {
            list.Add(new ColumnInfo(Compiere.Util.Msg.Translate(ctx, "IsDelivered"), "o.IsDelivered", typeof(bool)));
        }
        else
        {
            list.Add(new ColumnInfo(Compiere.Util.Msg.Translate(ctx, "Received"), "o.IsDelivered", typeof(bool)));
        }

        list.Add(new ColumnInfo(Compiere.Util.Msg.Translate(ctx, "DocStatus"), "o.docstatus", typeof(string)));
        return list.ToArray();
    }
}
