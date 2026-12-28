using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoAssignmentPanel</c> (414 J, partial).</summary>
public class InfoAssignmentPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoAssignmentPanel(int windowNo, int recordId = 0, string? value = null) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoAssignmentPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoAssignmentPanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "ra", "S_ResourceAssignment_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>zoom()</c>: zooms to the selected resource assignment (window 236).</summary>
    public override void zoom()
    {
        var key = getSelectedRowKey();
        if (key is null || key.Value <= 0)
        {
            return;
        }

        var column = getKeyColumn() ?? string.Empty;
        var dot = column.IndexOf('.');
        if (dot > 0)
        {
            column = column[(dot + 1)..];
        }

        var zoomQuery = new Compiere.Model.MQuery();
        zoomQuery.AddRestriction(column, Compiere.Model.MQuery.EQUAL, key.Value);
        zoomQuery.SetRecordCount(1);
        zoomQuery.SetTableName(column[..^3]);
        org.adempiere.webui.apps.AEnv.zoom(236, zoomQuery);
    }

    /// <summary>Java fieldID (Record_ID filter).</summary>
    public int fieldID { get; set; }

    /// <summary>Java fieldResourceType (WEditor).</summary>
    public org.adempiere.webui.editor.WEditor? fieldResourceType { get; set; }

    /// <summary>Java fieldResource (WEditor).</summary>
    public org.adempiere.webui.editor.WEditor? fieldResource { get; set; }

    /// <summary>Java fieldFrom.</summary>
    public Component.Datebox fieldFrom { get; } = new();

    /// <summary>Java fieldTo.</summary>
    public Component.Datebox fieldTo { get; } = new();

    /// <summary>Java <c>getSQLWhere()</c>: S_ResourceAssignment filter clauses (ID / ResourceType / Resource / AssignDateFrom /
    /// AssignDateTo).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        if (fieldID != 0)
        {
            sql.Append(" AND ra.S_ResourceAssignment_ID=").Append(fieldID);
        }

        var S_ResourceType_ID = fieldResourceType?.getValue();
        if (S_ResourceType_ID is not null)
        {
            sql.Append(" AND rt.S_ResourceType_ID=").Append(Convert.ToInt32(S_ResourceType_ID));
        }

        var S_Resource_ID = fieldResource?.getValue();
        if (S_Resource_ID is not null)
        {
            sql.Append(" AND r.S_Resource_ID=").Append(Convert.ToInt32(S_Resource_ID));
        }

        if (fieldFrom.getValue() is DateTime f)
        {
            sql.Append(" AND TRUNC(ra.AssignDateFrom, 'DD')>=").Append(Compiere.Util.DB.To_Date(f, false));
        }

        if (fieldTo.getValue() is DateTime t)
        {
            sql.Append(" AND TRUNC(ra.AssignDateTo, 'DD')<=").Append(Compiere.Util.DB.To_Date(t, false));
        }

        return sql.ToString();
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>saveSelectionDetail()</c> - no context to save.</summary>
    public override void saveSelectionDetail()
    {
    }

    /// <summary>Java <c>hasOutstandingChanges()</c>: the resource type/resource editors or the date boxes changed.</summary>
    protected override bool hasOutstandingChanges()
        => (fieldResourceType is not null && fieldResourceType.hasChanged())
            || (fieldResource is not null && fieldResource.hasChanged())
            || fieldFrom.hasChanged()
            || fieldTo.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: stores the old values of the resource editors and date boxes.</summary>
    protected override void setFieldOldValues()
    {
        fieldResourceType?.set_oldValue();
        fieldResource?.set_oldValue();
        fieldFrom.set_oldValue();
        fieldTo.set_oldValue();
    }

    /// <summary>Java <c>setParameters(PreparedStatement, boolean)</c> - empty in Java (the values are inlined in the SQL).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }
}
