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

    /// <summary>Java <c>initInfo()</c>.</summary>
    public override void initInfo()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public override string? getSQLWhere() => null;
}
