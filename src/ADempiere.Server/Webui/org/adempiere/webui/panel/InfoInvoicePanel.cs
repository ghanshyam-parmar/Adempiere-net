using Compiere.Model;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoInvoicePanel</c> (652 J, partial): the invoice info panel.</summary>
public class InfoInvoicePanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoInvoicePanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoInvoicePanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoInvoicePanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "i", "C_Invoice_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public override void initInfo()
    {
    }

    //	Filter fields (Java InfoInvoicePanel fields; ZK widgets substituted by their values)
    /// <summary>Java fieldID.</summary>
    public int fieldID { get; set; }

    /// <summary>Java fDocumentNo.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java fDescription.</summary>
    public Component.Textbox fDescription { get; set; } = new();

    /// <summary>Java fBPartner_ID (WSearchEditor value).</summary>
    public object? fBPartner_ID { get; set; }

    /// <summary>Java fOrder_ID (WSearchEditor value).</summary>
    public object? fOrder_ID { get; set; }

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

    /// <summary>Java fIsPaid (Checkbox).</summary>
    public bool fIsPaid { get; set; }

    /// <summary>Java <c>getSQLWhere()</c>: C_Invoice filter clauses (ID / DocumentNo / Description / BPartner / Order /
    /// DateInvoiced from-to / GrandTotal from-to / IsPaid / IsSOTrx).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        //	=> ID
        if (fieldID != 0)
        {
            sql.Append(" AND i.C_Invoice_ID = ?");
        }

        if (InfoPanel.isValidSQLText(fDocumentNo))
        {
            sql.Append(" AND UPPER(i.DocumentNo) LIKE ?");
        }

        if (InfoPanel.isValidSQLText(fDescription))
        {
            sql.Append(" AND UPPER(i.Description) LIKE ?");
        }

        if (fBPartner_ID is not null)
        {
            sql.Append(" AND i.C_BPartner_ID=?");
        }

        if (fOrder_ID is not null)
        {
            sql.Append(" AND i.C_Order_ID=?");
        }

        if (fDateFrom is not null || fDateTo is not null)
        {
            if (fDateFrom is null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') <= ?");
            }
            else if (fDateFrom is not null && fDateTo is null)
            {
                sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') >= ?");
            }
            else if (fDateFrom is not null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') BETWEEN ? AND ?");
            }
        }

        if (fAmtFrom is not null || fAmtTo is not null)
        {
            if (fAmtFrom is null && fAmtTo is not null)
            {
                sql.Append(" AND i.GrandTotal <= ?");
            }
            else if (fAmtFrom is not null && fAmtTo is null)
            {
                sql.Append(" AND i.GrandTotal >= ?");
            }
            else if (fAmtFrom is not null && fAmtTo is not null)
            {
                sql.Append(" AND i.GrandTotal BETWEEN ? AND ?");
            }
        }

        sql.Append(" AND i.IsPaid=? AND i.IsSOTrx=?");
        return sql.ToString();
    }

    /// <summary>Java <c>zoom()</c>: zoom to C_Invoice for the selected key (SO or PO window per fIsSOTrx).</summary>
    public override void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var invoiceId = Convert.ToInt32(key);
        var query = new MQuery("C_Invoice");
        query.AddRestriction("C_Invoice_ID", MQuery.EQUAL, invoiceId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("C_Invoice", fIsSOTrx);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java m_C_Invoice_ID (the selected invoice of the detail panel).</summary>
    private int m_C_Invoice_ID;

    /// <summary>Java scheduleTbl (WListbox of the payment schedule).</summary>
    public Component.WListbox scheduleTbl { get; } = new();

    /// <summary>Java <c>recordSelected(int key)</c>: refreshes the detail when the selected invoice changed.</summary>
    protected override void recordSelected(int key)
    {
        if (m_C_Invoice_ID != key)
        {
            refresh();
        }
    }

    /// <summary>Java <c>noRecordSelected()</c>: nothing selected - clears the invoice id.</summary>
    protected override void noRecordSelected()
    {
        m_C_Invoice_ID = 0;
    }

    /// <summary>Java <c>refresh()</c>: tracks the lead row key of the main table as m_C_Invoice_ID (the payment schedule
    /// query is not ported).</summary>
    protected override void refresh()
    {
        var leadRowKey = p_table.getLeadRowKey();
        if (m_C_Invoice_ID != leadRowKey)
        {
            m_C_Invoice_ID = leadRowKey;
        }
    }

    /// <summary>Java <c>saveSelectionDetail()</c>: publishes C_Invoice_ID and C_InvoicePaySchedule_ID into the info tab
    /// context for callouts.</summary>
    public override void saveSelectionDetail()
    {
        var ID = getSelectedRowKey();
        Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), p_WindowNo, Compiere.Util.Env.TAB_INFO, "C_Invoice_ID",
            ID is null ? "0" : ID.Value.ToString());
        var C_InvoicePaySchedule_ID = scheduleTbl.getSelectedRowKey();
        Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), p_WindowNo, Compiere.Util.Env.TAB_INFO, "C_InvoicePaySchedule_ID",
            C_InvoicePaySchedule_ID is null || C_InvoicePaySchedule_ID.Value <= 0 ? "0" : C_InvoicePaySchedule_ID.Value.ToString());
    }

    /// <summary>Java <c>setParameters(PreparedStatement, boolean)</c>: the filter values are inlined in the WHERE clause.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }
}
