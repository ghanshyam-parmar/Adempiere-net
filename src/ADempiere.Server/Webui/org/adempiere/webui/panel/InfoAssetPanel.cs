using Compiere.Model;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of the <c>Info*Panel</c> family initial parts: <c>InfoAssetPanel</c> 365, <c>InfoAssignmentPanel</c> 414, <c>InfoInOutPanel</c> 479.</summary>
public class InfoAssetPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoAssetPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoAssetPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoAssetPanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "a", "A_Asset_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>saveSelectionDetail()</c>.</summary>
    public new void saveSelectionDetail()
    {
    }

    //	Filter fields (Java InfoAssetPanel fields; ZK widgets substituted by their values)
    /// <summary>Java fieldID.</summary>
    public int fieldID { get; set; }

    /// <summary>Java fieldValue.</summary>
    public Component.Textbox fieldValue { get; set; } = new();

    /// <summary>Java fieldName.</summary>
    public Component.Textbox fieldName { get; set; } = new();

    /// <summary>Java fBPartner_ID (WEditor value).</summary>
    public object? fBPartner_ID { get; set; }

    /// <summary>Java fProduct_ID (WEditor value).</summary>
    public object? fProduct_ID { get; set; }

    /// <summary>Java <c>getSQLWhere()</c>: A_Asset filter clauses (ID / Value / Name LIKE, C_BPartner_ID, M_Product_ID).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        if (fieldID != 0)
        {
            sql.Append(" AND a.A_Asset_ID = ?");
        }

        if (InfoPanel.isValidSQLText(fieldValue))
        {
            sql.Append(" AND UPPER(a.Value) LIKE ?");
        }

        if (InfoPanel.isValidSQLText(fieldName))
        {
            sql.Append(" AND UPPER(a.Name) LIKE ?");
        }

        //	C_BPartner_ID
        if (fBPartner_ID is not null)
        {
            sql.Append(" AND a.C_BPartner_ID=").Append(Convert.ToInt32(fBPartner_ID));
        }

        //	M_Product_ID
        if (fProduct_ID is not null)
        {
            sql.Append(" AND a.M_Product_ID=").Append(Convert.ToInt32(fProduct_ID));
        }

        return sql.ToString();
    }

    /// <summary>Java <c>zoom(int record_id)</c>: zoom to A_Asset for the record id (SO window of A_Asset).</summary>
    public void zoom(int recordId)
    {
        var assetId = recordId;
        var query = new MQuery("A_Asset");
        query.AddRestriction("A_Asset_ID", MQuery.EQUAL, assetId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("A_Asset", true);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public override void onEvent(object? e)
    {
    }

    /// <summary>Java <c>setParameters(PreparedStatement, boolean)</c>: the filter values are inlined in the WHERE clause.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }
}
