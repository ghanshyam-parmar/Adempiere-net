using System.Data.Common;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoGeneralPanel</c> (Java 506 lines): the generic search panel for any table.
/// It finds the table's displayed String query columns (up to four) to show as criteria fields, builds the display
/// layout (<see cref="ColumnInfo"/>[]: key, displayed columns with their display-type classes, list columns resolved
/// through <c>AD_Ref_List</c>/<c>AD_Ref_List_Trl</c>), sets the from/where/order clauses and runs the query through
/// the <see cref="InfoPanel"/> base.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <see cref="SqlStatement"/> + <see cref="DbDataReader"/>;
/// <c>pstmt.setString/setInt</c> of <see cref="setParameters"/> binds the positional values through
/// <see cref="SqlParameterBinder.Bind"/> on the statement's command.</item>
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>Class&lt;?&gt;</c> → <see cref="Type"/>.</item>
/// <item>ZK's <c>Label.rightAlign()</c> is the ported <c>Label.rightAlign()</c>; the onChange listeners are registered in
/// the ported component listener lists (the port has no ZK event dispatch).</item>
/// </list>
/// </remarks>
public class InfoGeneralPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>The query value.</summary>
    public string? queryValue { get; private set; }

    /// <summary>The table name.</summary>
    public string? tableName { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>txt1</c>: the first query criterion.</summary>
    public Component.Textbox txt1 { get; set; } = new();

    /// <summary>Java <c>txt2</c>: the second query criterion.</summary>
    public Component.Textbox txt2 { get; set; } = new();

    /// <summary>Java <c>txt3</c>: the third query criterion.</summary>
    public Component.Textbox txt3 { get; set; } = new();

    /// <summary>Java <c>txt4</c>: the fourth query criterion.</summary>
    public Component.Textbox txt4 { get; set; } = new();

    /// <summary>Java <c>lbl1</c>.</summary>
    private Component.Label lbl1 = new();

    /// <summary>Java <c>lbl2</c>.</summary>
    private Component.Label lbl2 = new();

    /// <summary>Java <c>lbl3</c>.</summary>
    private Component.Label lbl3 = new();

    /// <summary>Java <c>lbl4</c>.</summary>
    private Component.Label lbl4 = new();

    /// <summary>Java <c>m_generalLayout</c>: the column layout of the result table.</summary>
    private ColumnInfo[]? m_generalLayout;

    /// <summary>Java <c>m_queryColumns</c>: the query column names.</summary>
    private readonly List<string> m_queryColumns = [];

    /// <summary>Java <c>m_queryColumnsSql</c>: the query column SQL expressions (ColumnSql or the column name).</summary>
    private readonly List<string> m_queryColumnsSql = [];

    /// <summary>Java deprecated ctor <c>InfoGeneralPanel(String queryValue, int windowNo, String tableName, String
    /// keyColumn, boolean multipleSelection, String whereClause)</c>.</summary>
    public InfoGeneralPanel(string? queryValue, int windowNo, string? tableName, string? keyColumn,
        bool multipleSelection, string? whereClause)
        : this(windowNo, true, 0, queryValue, tableName, keyColumn, false, false, whereClause)
    {
    }

    /// <summary>Java ctor <c>InfoGeneralPanel(int record_id, String value, int windowNo, String tableName, String
    /// keyColumn, boolean multipleSelection, String whereClause)</c>.</summary>
    public InfoGeneralPanel(int recordId, string? value, int windowNo, string? tableName, string? keyColumn,
        bool multipleSelection, string? whereClause)
        : this(windowNo, true, recordId, value, tableName, keyColumn, multipleSelection, false, whereClause)
    {
    }

    /// <summary>Java main ctor <c>InfoGeneralPanel(int windowNo, boolean modal, int record_id, String value, String
    /// tableName, String keyColumn, boolean multipleSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoGeneralPanel(int windowNo, bool modal, int recordId, string? value, string? tableName, string? keyColumn,
        bool multipleSelection, bool saveResults, string? whereClause)
        : base(windowNo, modal, tableName, keyColumn, multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        queryValue = value;
        this.tableName = tableName;
        log.Info(tableName + " - " + keyColumn + " - " + whereClause);
        setTitle(Msg.GetMsg(Env.GetCtx(), "Info"));
        //
        if (!initInfoTable())  //  Populates m_generalLayout.
        {
            return;
        }

        //
        setTableLayout(m_generalLayout);
        setFromClause(tableName);
        setOrderClause("2");
        var where = new System.Text.StringBuilder("IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(p_whereClause);
        }

        setWhereClause(where.ToString());
        //
        statInit();
        initInfo(recordId, value);
        //
        if (autoQuery() || recordId != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }

        //
        p_loadedOK = true;
    }

    /// <summary>Java <c>initComponents()</c>: the criteria row (four right-aligned labels and their textboxes) into
    /// the base criteria grid, then <c>setSizes()</c>.</summary>
    private void initComponents()
    {
        var rows = new Component.Rows();
        var row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(lbl1.rightAlign());
        row.appendChild(txt1);
        row.appendChild(lbl2.rightAlign());
        row.appendChild(txt2);
        row.appendChild(lbl3.rightAlign());
        row.appendChild(txt3);
        row.appendChild(lbl4.rightAlign());
        row.appendChild(txt4);

        p_criteriaGrid.appendChild(rows);
        setSizes();
    }

    /// <summary>Java <c>statInit()</c>: creates the four criteria textboxes and labels and builds the criteria row.
    /// </summary>
    private void statInit()
    {
        txt1 = new Component.Textbox();
        txt2 = new Component.Textbox();
        txt3 = new Component.Textbox();
        txt4 = new Component.Textbox();

        lbl1 = new Component.Label();
        lbl2 = new Component.Label();
        lbl3 = new Component.Label();
        lbl4 = new Component.Label();

        initComponents();
    }

    /// <summary>Java <c>initInfo()</c>: resets the criteria to record 0 / empty value.</summary>
    public override void initInfo() => initInfo(0, "");

    /// <summary>Java <c>initInfo(int record_id, String value)</c>: sets the criterion labels / component ids / onChange
    /// listeners for the query columns that exist, hides the unused ones, and applies the record id or the value.
    /// </summary>
    private void initInfo(int recordId, string? value)
    {
        //  Set & enable fields.
        lbl1.setValue(Util.CleanAmp(Msg.Translate(Env.GetCtx(), m_queryColumns[0])));
        txt1.setAttribute("zk_component_ID", "Lookup_txt1_" + m_queryColumns[0]);
        txt1.addEventListener("onChange", this);
        //
        if (m_queryColumns.Count > 1)
        {
            lbl2.setValue(Msg.Translate(Env.GetCtx(), m_queryColumns[1]));
            txt2.setAttribute("zk_component_ID", "Lookup_txt2_" + m_queryColumns[1]);
            txt2.addEventListener("onChange", this);
        }
        else
        {
            lbl2.setVisible(false);
            txt2.setVisible(false);
        }

        //
        if (m_queryColumns.Count > 2)
        {
            lbl3.setValue(Msg.Translate(Env.GetCtx(), m_queryColumns[2]));
            txt3.setAttribute("zk_component_ID", "Lookup_txt3_" + m_queryColumns[2]);
            txt3.addEventListener("onChange", this);
        }
        else
        {
            lbl3.setVisible(false);
            txt3.setVisible(false);
        }

        //
        if (m_queryColumns.Count > 3)
        {
            lbl4.setValue(Msg.Translate(Env.GetCtx(), m_queryColumns[3]));
            txt4.setAttribute("zk_component_ID", "Lookup_txt4_" + m_queryColumns[3]);
            txt4.addEventListener("onChange", this);
        }
        else
        {
            lbl4.setVisible(false);
            txt4.setVisible(false);
        }

        //  Set values.
        if (recordId != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + recordId + " - " + value);
        }

        if (recordId != 0)
        {
            fieldID = recordId;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                txt1.setValue(value);
            }
        }
    }

    /// <summary>Java <c>initInfoTable()</c>: reads the up-to-four displayed String query columns (AD_Reference_ID=10)
    /// of the table, sets the title (table _ID or table translation), builds the display <see cref="ColumnInfo"/>
    /// layout (key, YesNo/Amount/Number/Integer/String/Date/List classes; List resolved through AD_Ref_List / Trl) and
    /// stores it in <see cref="m_generalLayout"/>.</summary>
    private bool initInfoTable()
    {
        //  Get query columns.
        var sql = "SELECT c.ColumnName, t.AD_Table_ID, t.TableName, c.ColumnSql "
            + "FROM AD_Table t"
            + " INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID)"
            + "WHERE c.AD_Reference_ID=10"
            + " AND t.TableName=?"    //  #1
            //  Displayed in Window.
            + " AND EXISTS (SELECT * FROM AD_Field f "
                + "WHERE f.AD_Column_ID=c.AD_Column_ID"
                + " AND f.IsDisplayed='Y' AND f.IsEncrypted='N' AND f.ObscureType IS NULL) "
            + "ORDER BY c.IsIdentifier DESC, c.SeqNo";

        var adTableId = 0;
        string? tableName = null;

        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { p_tableName });
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                m_queryColumns.Add(GetString(rs, 0) ?? string.Empty);
                var columnSql = GetString(rs, 3);

                if (!string.IsNullOrEmpty(columnSql))
                {
                    m_queryColumnsSql.Add(columnSql!);
                }
                else
                {
                    m_queryColumnsSql.Add(GetString(rs, 0) ?? string.Empty);
                }

                if (adTableId == 0)
                {
                    adTableId = GetInt(rs, 1);
                    tableName = GetString(rs, 2);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
            return false;
        }

        //  Minimum check.
        if (m_queryColumns.Count == 0)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "No query columns found");
            return false;
        }

        log.Finest("Table " + tableName + ", ID=" + adTableId + ", QueryColumns #" + m_queryColumns.Count);

        //  Only 4 query columns.
        while (m_queryColumns.Count > 4)
        {
            m_queryColumns.RemoveAt(m_queryColumns.Count - 1);
            m_queryColumnsSql.RemoveAt(m_queryColumnsSql.Count - 1);
        }

        //  Set title.
        var title = Msg.Translate(Env.GetCtx(), tableName + "_ID");  //  best bet.
        if (title.EndsWith("_ID", StringComparison.Ordinal))
        {
            title = Msg.Translate(Env.GetCtx(), tableName);         //  second best bet.
        }

        setTitle(getTitle() + " " + title);

        //  Get display columns.
        var list = new List<ColumnInfo>();
        sql = "SELECT c.ColumnName, c.AD_Reference_ID, c.IsKey, f.IsDisplayed, c.AD_Reference_Value_ID, c.ColumnSql "
            + "FROM AD_Column c"
            + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID)"
            + " INNER JOIN AD_Tab tab ON (t.AD_Window_ID=tab.AD_Window_ID)"
            + " INNER JOIN AD_Field f ON (tab.AD_Tab_ID=f.AD_Tab_ID AND f.AD_Column_ID=c.AD_Column_ID) "
            + "WHERE t.AD_Table_ID=? "
            + " AND (c.IsKey='Y' OR "
                + " (f.IsEncrypted='N' AND f.ObscureType IS NULL)) "
            + "ORDER BY c.IsKey DESC, f.SeqNo";

        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { adTableId });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var columnName = GetString(rs, 0);
                var displayType = GetInt(rs, 1);
                var isKey = GetString(rs, 2) == "Y";
                var isDisplayed = GetString(rs, 3) == "Y";
                var adReferenceValueId = GetInt(rs, 4);
                var columnSql = GetString(rs, 5);

                if (string.IsNullOrEmpty(columnSql))
                {
                    columnSql = columnName;
                }

                //  Default.
                var colSql = new System.Text.StringBuilder(columnSql);
                Type? colClass = null;

                if (isKey)
                {
                    colClass = typeof(IDColumn);
                }
                else if (!isDisplayed)
                {
                    //  ignore the column
                }
                else if (displayType == DisplayType.YesNo)
                {
                    colClass = typeof(bool);
                }
                else if (displayType == DisplayType.Amount)
                {
                    colClass = typeof(decimal);
                }
                else if (displayType == DisplayType.Number || displayType == DisplayType.Quantity)
                {
                    colClass = typeof(double);
                }
                else if (displayType == DisplayType.Integer)
                {
                    colClass = typeof(int);
                }
                else if (displayType == DisplayType.StringType || displayType == DisplayType.Text
                    || displayType == DisplayType.Memo)
                {
                    colClass = typeof(string);
                }
                else if (DisplayType.IsDate(displayType))
                {
                    colClass = typeof(DateTime);
                }
                //  ignore Binary, Button, ID, RowID.
                else if (displayType == DisplayType.List)
                {
                    if (Env.IsBaseLanguage(Env.GetCtx(), "AD_Ref_List"))
                    {
                        colSql = new System.Text.StringBuilder("(SELECT l.Name FROM AD_Ref_List l WHERE l.AD_Reference_ID=")
                            .Append(adReferenceValueId).Append(" AND l.Value=").Append(columnSql)
                            .Append(") AS ").Append(columnName);
                    }
                    else
                    {
                        colSql = new System.Text.StringBuilder("(SELECT t.Name FROM AD_Ref_List l, AD_Ref_List_Trl t "
                            + "WHERE l.AD_Ref_List_ID=t.AD_Ref_List_ID AND l.AD_Reference_ID=")
                            .Append(adReferenceValueId).Append(" AND l.Value=").Append(columnSql)
                            .Append(" AND t.AD_Language='").Append(Env.GetAD_Language(Env.GetCtx()))
                            .Append("') AS ").Append(columnName);
                    }

                    colClass = typeof(string);
                }

                if (colClass is not null)
                {
                    list.Add(new ColumnInfo(Msg.Translate(Env.GetCtx(), columnName), colSql.ToString(), colClass));
                    log.Finest("Added Column=" + columnName);
                }
                else
                {
                    log.Finest("Not Added Column=" + columnName);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
            return false;
        }

        if (list.Count == 0)
        {
            FDialog.error(p_WindowNo, this, "Error", "No Info Columns");
            log.Log(Compiere.Util.LogLevel.Severe, "No Info for AD_Table_ID=" + adTableId + " - " + sql);
            return false;
        }

        log.Finest("InfoColumns #" + list.Count);

        //  Convert List to array.
        m_generalLayout = [.. list];
        return true;
    }

    /// <inheritdoc />
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        if (isResetRecordID())  //  Set in Info.java.
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            sql.Append(" AND ").Append(getTableName()).Append(".").Append(getKeyColumn()).Append(" = ?");
        }

        addSQLWhere(sql, 0, txt1);
        addSQLWhere(sql, 1, txt2);
        addSQLWhere(sql, 2, txt3);
        addSQLWhere(sql, 3, txt4);
        return sql.ToString();
    }

    /// <summary>Java <c>addSQLWhere(StringBuffer sql, int index, Textbox value)</c>: adds the UPPER LIKE condition of
    /// the criteria column when the textbox holds a valid search text.</summary>
    private void addSQLWhere(System.Text.StringBuilder sql, int index, Component.Textbox value)
    {
        if (isValidSQLText(value) && index < m_queryColumnsSql.Count)
        {
            //  Angelo Dabala' (genied) nectosoft: [2893220] avoid to append string parameters directly because of
            //  special chars like quote(s).
            sql.Append(" AND UPPER(").Append(m_queryColumnsSql[index]).Append(") LIKE ?");
        }
    }

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the fieldID and the four
    /// criterion texts as the positional parameters of the statement (the ported <see cref="SqlParameterBinder"/>
    /// rewrites the <c>?</c> placeholders to the database parameters).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        _ = forCount;
        if (pstmt is not SqlStatement statement)
        {
            return;
        }

        var values = new List<object?>();
        if (fieldID != 0)
        {
            values.Add(fieldID);
        }

        if (isValidSQLText(txt1))
        {
            values.Add(getSQLText(txt1));
        }

        if (isValidSQLText(txt2))
        {
            values.Add(getSQLText(txt2));
        }

        if (isValidSQLText(txt3))
        {
            values.Add(getSQLText(txt3));
        }

        if (isValidSQLText(txt4))
        {
            values.Add(getSQLText(txt4));
        }

        if (values.Count > 0)
        {
            var command = statement.Command;
            command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
        }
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

    /// <summary>Reads an integer reader column (null-safe).</summary>
    private static int GetInt(DbDataReader rs, int index)
        => rs.IsDBNull(index) ? 0 : Convert.ToInt32(rs.GetValue(index), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Reads a string reader column (null-safe).</summary>
    private static string? GetString(DbDataReader rs, int index)
        => rs.IsDBNull(index) ? null : rs.GetValue(index)?.ToString();
}
