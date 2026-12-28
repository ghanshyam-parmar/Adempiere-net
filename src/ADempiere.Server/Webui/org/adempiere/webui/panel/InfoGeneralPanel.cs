using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoGeneralPanel</c> (506 J, partial): the generic info panel.</summary>
public class InfoGeneralPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The query value.</summary>
    public string? queryValue { get; }

    /// <summary>The table name.</summary>
    public string? tableName { get; }

    /// <summary>Java ctor.</summary>
    public InfoGeneralPanel(string? queryValue, int windowNo, string? tableName)
    {
        this.queryValue = queryValue;
        this.windowNo = windowNo;
        this.tableName = tableName;
    }

    /// <summary>Java <c>InfoGeneralPanel(int windowNo, boolean modal, int record_id, String value, String tableName,
    /// String keyColumn, boolean multipleSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoGeneralPanel(int windowNo, bool modal, int recordId, string? value, string? tableName, string? keyColumn,
        bool multipleSelection, bool saveResults, string? whereClause)
        : base(windowNo, modal, tableName, keyColumn, multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        this.queryValue = value;
        this.tableName = tableName;
        _ = recordId;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public override void initInfo()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public override string? getSQLWhere() => null;

    /// <summary>Java fieldID: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java Textbox txt1: the first query criterion.</summary>
    public Component.Textbox txt1 { get; set; } = new();

    /// <summary>Java Textbox txt2: the second query criterion.</summary>
    public Component.Textbox txt2 { get; set; } = new();

    /// <summary>Java Textbox txt3: the third query criterion.</summary>
    public Component.Textbox txt3 { get; set; } = new();

    /// <summary>Java Textbox txt4: the fourth query criterion.</summary>
    public Component.Textbox txt4 { get; set; } = new();

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds fieldID and the four text
    /// criteria (the PreparedStatement binding is not ported, as in the other info panels).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when one of the four criterion text fields changed.</summary>
    protected override bool hasOutstandingChanges()
        => txt1.hasChanged() || txt2.hasChanged() || txt3.hasChanged() || txt4.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: stores the old values of the four criterion text fields.</summary>
    protected override void setFieldOldValues()
    {
        txt1.set_oldValue();
        txt2.set_oldValue();
        txt3.set_oldValue();
        txt4.set_oldValue();
    }
}
