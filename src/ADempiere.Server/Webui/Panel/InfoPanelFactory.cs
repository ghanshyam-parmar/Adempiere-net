using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoPanelFactory</c> (26 J).</summary>
public interface InfoPanelFactory
{
    /// <summary>Java <c>create(windowNo, modal, tableName, keyColumn, record_id, value, multipleSelection, saveResults, whereClause)</c>.</summary>
    InfoPanel? create(int windowNo, bool modal, string? tableName, string? keyColumn, int recordId, string? value,
        bool multipleSelection, bool saveResults, string? whereClause);
}
