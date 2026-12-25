using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoGeneralPanel</c> (506 J, partial): the generic info panel.</summary>
public class InfoGeneralPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The query value.</summary>
    public string? QueryValue { get; }

    /// <summary>The table name.</summary>
    public string? TableName { get; }

    /// <summary>Java ctor.</summary>
    public InfoGeneralPanel(string? queryValue, int windowNo, string? tableName)
    {
        QueryValue = queryValue;
        WindowNo = windowNo;
        TableName = tableName;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}
