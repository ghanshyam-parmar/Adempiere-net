using Compiere.Model;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoInOutPanel</c> (479 J, partial).</summary>
public class InfoInOutPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoInOutPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoInOutPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoInOutPanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "i", "M_InOut_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    //	Filter fields (Java InfoInOutPanel fields; ZK widgets substituted by their values)
    /// <summary>Java fieldID.</summary>
    public int fieldID { get; set; }

    /// <summary>Java fDocumentNo.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java fDescription.</summary>
    public Component.Textbox fDescription { get; set; } = new();

    /// <summary>Java fPOReference.</summary>
    public Component.Textbox fPOReference { get; set; } = new();

    /// <summary>Java fBPartner_ID (WEditor display/value).</summary>
    public object? fBPartner_ID { get; set; }

    /// <summary>Java fShipper_ID (WEditor value).</summary>
    public object? fShipper_ID { get; set; }

    /// <summary>Java fDateFrom.</summary>
    public DateTime? fDateFrom { get; set; }

    /// <summary>Java fDateTo.</summary>
    public DateTime? fDateTo { get; set; }

    /// <summary>Java fIsSOTrx (Checkbox).</summary>
    public bool fIsSOTrx { get; set; } = true;

    /// <summary>Java <c>getSQLWhere()</c>: M_InOut filter clauses (ID / DocumentNo / Description / POReference / BPartner /
    /// Shipper / MovementDate from-to / IsSOTrx).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();

        //	=> ID
        if (fieldID != 0)
        {
            sql.Append(" AND i.M_InOut_ID = ?");
        }

        if ((fDocumentNo.getText() ?? string.Empty).Length > 0)
        {
            sql.Append(" AND UPPER(i.DocumentNo) LIKE ?");
        }

        if ((fDescription.getText() ?? string.Empty).Length > 0)
        {
            sql.Append(" AND UPPER(i.Description) LIKE ?");
        }

        if ((fPOReference.getText() ?? string.Empty).Length > 0)
        {
            sql.Append(" AND UPPER(i.POReference) LIKE ?");
        }

        if (fBPartner_ID is not null)
        {
            sql.Append(" AND i.C_BPartner_ID=?");
        }

        if (fShipper_ID is not null)
        {
            sql.Append(" AND i.M_Shipper_ID=?");
        }

        if (fDateFrom is not null || fDateTo is not null)
        {
            if (fDateFrom is null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(i.MovementDate, 'DD') <= ?");
            }
            else if (fDateFrom is not null && fDateTo is null)
            {
                sql.Append(" AND TRUNC(i.MovementDate, 'DD') >= ?");
            }
            else if (fDateFrom is not null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(i.MovementDate, 'DD') BETWEEN ? AND ?");
            }
        }

        sql.Append(" AND i.IsSOTrx=?");
        return sql.ToString();
    }

    /// <summary>Java <c>zoom()</c>: zoom to M_InOut for the selected key (SO or PO window per fIsSOTrx).</summary>
    public override void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var inOutId = Convert.ToInt32(key);
        var query = new MQuery("M_InOut");
        query.AddRestriction("M_InOut_ID", MQuery.EQUAL, inOutId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("M_InOut", fIsSOTrx);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>.</summary>
    protected override bool hasOutstandingChanges() => false;

    /// <summary>Java <c>setFieldOldValues()</c>: stores the current values of the filter fields for change detection.</summary>
    protected override void setFieldOldValues()
    {
        fDocumentNo.set_oldValue();
        fDescription.set_oldValue();
        fPOReference.set_oldValue();
    }

    /// <summary>Java <c>setParameters(PreparedStatement, boolean)</c>: the values are inlined in the WHERE clause (the
    /// PreparedStatement parameter binding is not ported).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }
}
