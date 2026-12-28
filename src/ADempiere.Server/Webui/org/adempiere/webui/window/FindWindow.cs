using System.Globalization;
using System.Text;
using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.FindWindow</c> (2234 J, partial): the Find dialog constants + ctor state.</summary>
public class FindWindow : Component.Window
{
    /// <summary>TABNO.</summary>
    public const int TABNO = 99;

    /// <summary>FIELDLENGTH.</summary>
    public const int FIELDLENGTH = 20;

    /// <summary>AD_REFERENCE_ID_YESNO.</summary>
    public const int AD_REFERENCE_ID_YESNO = 319;

    /// <summary>INDEX_COLUMNNAME.</summary>
    public const int INDEX_COLUMNNAME = 0;

    /// <summary>INDEX_OPERATOR.</summary>
    public const int INDEX_OPERATOR = 1;

    /// <summary>INDEX_VALUE.</summary>
    public const int INDEX_VALUE = 2;

    /// <summary>INDEX_VALUE2.</summary>
    public const int INDEX_VALUE2 = 3;

    /// <summary>INDEX_ANDOR.</summary>
    public const int INDEX_ANDOR = 4;

    /// <summary>INDEX_LEFTBRACKET.</summary>
    public const int INDEX_LEFTBRACKET = 5;

    /// <summary>INDEX_RIGHTBRACKET.</summary>
    public const int INDEX_RIGHTBRACKET = 6;

    /// <summary>The target window number.</summary>
    public int targetWindowNo { get; }

    /// <summary>The target table name (Java m_tableName).</summary>
    private string? m_tableName;

    /// <summary>The extended where clause of the target tab (Java m_whereExtended).</summary>
    private string? m_whereExtended;

    /// <summary>The query built by the Find panel (Java m_query).</summary>
    private MQuery? m_query;

    /// <summary>The number of records of the last count (Java m_total).</summary>
    private int m_total;

    /// <summary>Cancel flag (Java m_isCancel).</summary>
    public bool isCancel { get; set; }

    /// <summary>The last parseValue validation error (Java FDialog.error(0, this, "ValidationError", errMsg)).</summary>
    public string? validationError { get; private set; }

    /// <summary>Java <c>setTableName</c> helpers used by the Razor Find panel (table / whereExtended of the target tab).</summary>
    public void setTableName(string? tableName) => m_tableName = tableName;

    /// <summary>Java <c>m_whereExtended</c>.</summary>
    public void setWhereExtended(string? whereExtended) => m_whereExtended = whereExtended;

    /// <summary>Java <c>m_query</c>.</summary>
    public void setQuery(MQuery? query) => m_query = query;

    /// <summary>Java <c>getQuery()</c>: the query; when the record count exceeds the role's query maximum it becomes the Java
    /// "no record" query (MQuery.getNoRecordQuery(tableName, false)) and the total is reset to 0.</summary>
    public MQuery? getQuery()
    {
        var role = MRole.GetDefault();
        if (role.IsQueryMax(getTotalRecords()) && !isCancel)
        {
            m_query = MQuery.GetNoRecordQuery(m_tableName, false);
            m_total = 0;
        }

        return m_query;
    }

    /// <summary>Java <c>getTotalRecords()</c>.</summary>
    public int getTotalRecords() => m_total;

    /// <summary>Java <c>getNoOfRecords(MQuery, boolean)</c>: SELECT COUNT(*) FROM table [WHERE whereExtended] [AND query where],
    /// with the role's access SQL, stored in the window context "_TabInfo_FindSQL"; when over the query maximum the total becomes 0.</summary>
    public int getNoOfRecords(MQuery? query, bool alertZeroRecords)
    {
        var sql = new StringBuilder("SELECT COUNT(*) FROM ");
        sql.Append(m_tableName);
        var hasWhere = false;
        if (!string.IsNullOrEmpty(m_whereExtended))
        {
            sql.Append(" WHERE ").Append(m_whereExtended);
            hasWhere = true;
        }

        if (query is not null && query.IsActive())
        {
            sql.Append(hasWhere ? " AND " : " WHERE ");
            sql.Append(query.GetWhereClause());
        }

        //	Add Access
        var finalSql = MRole.GetDefault().AddAccessSQL(sql.ToString(), m_tableName ?? string.Empty,
            MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        Env.SetContext(Env.GetCtx(), targetWindowNo, TABNO, GridTab.CTX_FindSQL, finalSql);

        m_total = 999999;
        try
        {
            m_total = DB.GetSQLValue(null, finalSql);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("[FindWindow] " + finalSql + " : " + exception.Message);
        }

        var role = MRole.GetDefault();
        if (query is not null && role.IsQueryMax(m_total))
        {
            m_total = 0; //	return 0 if more then allowed
        }

        return m_total;
    }

    /// <summary>Java <c>parseValue(GridField, Object)</c>: converts the Find field text by the field's display type
    /// (Integer / ID ending _ID -> int, numeric -> decimal, date -> DateTime, Boolean -> Y/N, else unchanged); a conversion
    /// error sets validationError like the Java FDialog.error(0, this, "ValidationError", ...).</summary>
    public object? parseValue(GridField? field, object? input)
    {
        validationError = null;
        if (input is null || field is null)
        {
            return input;
        }

        var dt = field.GetDisplayType();
        try
        {
            //	Return Integer
            if (dt == DisplayType.Integer || (DisplayType.IsID(dt) && (field.GetColumnName() ?? string.Empty).EndsWith("_ID", StringComparison.Ordinal)))
            {
                if (input is int intValue)
                {
                    return intValue;
                }

                var text = input.ToString();
                return string.IsNullOrWhiteSpace(text) ? input : int.Parse(text!, NumberStyles.Integer, CultureInfo.InvariantCulture);
            }

            //	Return BigDecimal
            if (DisplayType.IsNumeric(dt))
            {
                if (input is decimal decimalValue)
                {
                    return decimalValue;
                }

                var text = input.ToString();
                return string.IsNullOrWhiteSpace(text) ? input : decimal.Parse(text!, NumberStyles.Any, CultureInfo.InvariantCulture);
            }

            //	Return Timestamp
            if (DisplayType.IsDate(dt))
            {
                if (input is DateTime dateValue)
                {
                    return dateValue;
                }

                var text = input.ToString();
                if (string.IsNullOrWhiteSpace(text))
                {
                    return input;
                }

                return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                    ? parsed
                    : input;
            }

            //	Return Y/N for Boolean
            if (input is bool flag)
            {
                return flag ? "Y" : "N";
            }
        }
        catch (Exception exception)
        {
            var error = string.IsNullOrEmpty(exception.Message) ? exception.ToString() : exception.Message;
            validationError = field.GetColumnName() + " = " + input + " - " + error;
            return null;
        }

        return input;
    }

    /// <summary>Java <c>dispose()</c>: clears the target fields / statement state.</summary>
    public new void dispose()
    {
        m_query = null;
        m_total = 0;
    }

    /// <summary>Java ctor.</summary>
    public FindWindow(int targetWindowNo, string? title)
    {
        this.targetWindowNo = targetWindowNo;
        Title = title;
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void onClose()
    {
    }

    /// <summary>Java <c>addSelectionColumn(GridField)</c>.</summary>
    public void addSelectionColumn(GridField? mField)
    {
    }

    /// <summary>Java m_createNew.</summary>
    public bool m_createNew { get; set; }

    /// <summary>Java <c>isCreateNew()</c>.</summary>
    public bool isCreateNew() => m_createNew;

    /// <summary>Java <c>OnPostVisible()</c>: focuses the first field after the dialog is shown (ZK focus is not ported).</summary>
    public void OnPostVisible()
    {
    }

    /// <summary>Java <c>setVisible(boolean visible)</c>: shows the dialog; the post-visible focus event is a no-op in the port.</summary>
    public new bool setVisible(bool visible) => visible;

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: stores the editor value on its cell (the ZK list cell is not
    /// ported).</summary>
    public void valueChange(org.adempiere.webui.@event.ValueChangeEvent evt)
    {
    }

    /// <summary>Java m_findFields (the fields of the find window).</summary>
    private Compiere.Model.GridField[] m_findFields = [];

    /// <summary>Java <c>getTargetMField(String columnName)</c>: the find field with the given column name.</summary>
    public Compiere.Model.GridField? getTargetMField(string? columnName)
    {
        if (columnName is null)
        {
            return null;
        }

        foreach (var field in m_findFields)
        {
            if (columnName == field.GetColumnName())
            {
                return field;
            }
        }

        return null;
    }

    /// <summary>Java <c>getEditorComponent(ListItem row, boolean to)</c>: the editor for a find-row cell (the ZK Listitem
    /// row and editor factory are not ported; null).</summary>
    public object? getEditorComponent(object? row, bool to) => null;

    /// <summary>Java <c>onEvent(Event event)</c>: handles the find-row add/remove actions (the ZK Event type is not ported).</summary>
    public void onEvent(object? eventArg)
    {
    }

    /// <summary>Java private inner class <c>SimpleTreeNode</c>: simple tree node for the product category tree search
    /// (node id + parent id).</summary>
    private class SimpleTreeNode
    {
        private readonly int nodeId;

        private readonly int parentId;

        /// <summary>Java ctor <c>SimpleTreeNode(int nodeId, int parentId)</c>.</summary>
        public SimpleTreeNode(int nodeId, int parentId)
        {
            this.nodeId = nodeId;
            this.parentId = parentId;
        }

        /// <summary>Java <c>getNodeId()</c>: the category id.</summary>
        public int getNodeId() => nodeId;

        /// <summary>Java <c>getParentId()</c>: the parent category id.</summary>
        public int getParentId() => parentId;
    }
}
