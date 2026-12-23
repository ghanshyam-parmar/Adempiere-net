using System.Text;
using Adempiere.Plaf;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Generic table search: finds the records of any table by its identifier columns, which are read from the application
/// dictionary. Port of <c>org.compiere.apps.search.InfoGeneral</c>.
/// </summary>
/// <remarks>
/// <para>Java's constructor calls <c>initInfoTable()</c>, which reads the table's string identifier columns (the "query
/// columns") and its display columns from <c>AD_Table</c>/<c>AD_Column</c>/<c>AD_Field</c>, builds the
/// <see cref="Info_Column"/> layout from that metadata, and gives the up-to-four query columns one criterion field each.
/// The port reads the dictionary with the same SQL and builds the same layout.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="Info"/> (a <see cref="Form"/>); <c>setTitle</c> →
/// <see cref="Form.Text"/>. <c>getTitle() + " " + title</c> → <see cref="Form.Text"/> concatenation.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>CTextField</c> → the ported
/// <see cref="CTextField"/>. <c>JLabel.LEADING</c> → <see cref="ContentAlignment.MiddleLeft"/>.
/// <c>p_criteriaGrid.setLayout(new ALayout())</c> has no counterpart on a constructed <see cref="Control"/>, so the class
/// installs the ported <see cref="ALayout"/> on a panel docked to fill <see cref="Info.p_criteriaGrid"/> and adds the
/// criteria there (<see cref="AddCriteria"/>), as the ported <see cref="InfoInvoice"/> does.</item>
/// <item><c>addActionListener(this)</c> on the text fields → <see cref="AddEnterAction"/> (a <see cref="Control.KeyDown"/>
/// handler), because a WinForms text field has no Swing action event.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/>; <c>DB.close(rs, pstmt)</c> becomes the
/// <c>using</c> scopes. <c>BigDecimal</c> → <see cref="decimal"/>, <c>Timestamp</c> → <see cref="DateTime"/>,
/// <c>Integer</c> → <see cref="int"/>, <c>Class&lt;?&gt;</c> → <see cref="Type"/>.</item>
/// <item><c>DisplayType.String</c> → <see cref="DisplayType.StringType"/> (the constant cannot be named
/// <c>String</c>). <c>Env.isBaseLanguage(ctx, "AD_Ref_List")</c>/<c>Env.getAD_Language(ctx)</c> are the ported
/// <see cref="Env.IsBaseLanguage(IDictionary{string,object?},string?)]"/> and <see cref="Env.GetAD_Language"/>.</item>
/// <item><c>ADialog.error(WindowNo, parent, "Error", "No Info Columns")</c>: the ported <see cref="ADialog"/> only takes
/// the message text, so the two Java arguments are composed with <see cref="ComposeError"/> exactly as the ported
/// <see cref="Info"/> composes its "message plus detail" texts.</item>
/// <item>Java's <c>protected</c> constructors widen to <see langword="protected internal"/> so that the same-namespace
/// <see cref="Info.Create"/> factory can construct the window — Java's <c>protected</c> also granted package access (the
/// same widening the ported <see cref="InfoInvoice"/> records).</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterWindow"/>, the ported
/// owner-relative centring (screen-centred when there is no owner).</item>
/// </list>
/// <para><b>Port gaps:</b></para>
/// <list type="bullet">
/// <item>Java's <c>hasOutstandingChanges</c>/<c>setFieldOldValues</c>/<c>clearParameters</c> call the same three members on
/// every text field; the ported <see cref="CTextField"/> exposes them (the ported <see cref="InfoInvoice"/> uses them).</item>
/// <item>The <c>AD_Reference_ID=10</c> query-column selection and the <c>AD_Field</c> display filter are kept verbatim; a
/// table whose columns are all virtual/undisplayed still produces "No Info Columns" and the constructor returns without
/// loading, exactly as Java does.</item>
/// </list>
/// </remarks>
public class InfoGeneral : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -7588425490485071820L;

    /// <summary>The criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout, docked to fill <c>p_criteriaGrid</c>.</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>String array of column info (Java <c>m_generalLayout</c>), built by <see cref="InitInfoTable"/>.</summary>
    private Info_Column[] m_generalLayout = null!;

    /// <summary>List of query columns (Java <c>m_queryColumns</c>).</summary>
    private readonly List<string> m_queryColumns = new();

    /// <summary>List of query columns (SQL) (Java <c>m_queryColumnsSql</c>).</summary>
    private readonly List<string> m_queryColumnsSql = new();

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>First criteria label (Java <c>label1</c>).</summary>
    private readonly CLabel label1 = new();

    /// <summary>First criteria field (Java <c>textField1</c>).</summary>
    private readonly CTextField textField1 = new(10);

    /// <summary>Second criteria label (Java <c>label2</c>).</summary>
    private readonly CLabel label2 = new();

    /// <summary>Second criteria field (Java <c>textField2</c>).</summary>
    private readonly CTextField textField2 = new(10);

    /// <summary>Third criteria label (Java <c>label3</c>).</summary>
    private readonly CLabel label3 = new();

    /// <summary>Third criteria field (Java <c>textField3</c>).</summary>
    private readonly CTextField textField3 = new(10);

    /// <summary>Fourth criteria label (Java <c>label4</c>).</summary>
    private readonly CLabel label4 = new();

    /// <summary>Fourth criteria field (Java <c>textField4</c>).</summary>
    private readonly CTextField textField4 = new(10);

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoGeneral(Frame, boolean, int, String, String, String, boolean,
    /// String)</c>, deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="keyColumn">key column name (ignored).</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    protected internal InfoGeneral(Form? frame, bool modal, int windowNo, string? value,
        string tableName, string keyColumn,
        bool multiSelection, string? whereClause)
        : this(frame, modal, windowNo, 0, value, tableName, keyColumn,
            multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoGeneral(Frame, boolean, int, int, String, String, String, boolean, boolean,
    /// String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="keyColumn">key column name (ignored).</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    protected internal InfoGeneral(Form? frame, bool modal, int windowNo, int record_id, string? value,
        string tableName, string keyColumn,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, tableName, keyColumn, multiSelection, saveResults, whereClause)
    {
        log.Info(tableName + " - " + keyColumn + " - " + whereClause);
        Text = Msg.GetMsg(Env.GetCtx(), "Info");
        //
        if (!InitInfoTable())  //  Populates m_generalLayout
        {
            return;
        }

        //
        SetTableLayout(m_generalLayout);
        SetFromClause(tableName);
        SetOrderClause("2");
        var where = new StringBuilder("IsActive='Y'");
        if (p_whereClause.Length > 0)
        {
            _ = where.Append(" AND ").Append(p_whereClause);
        }

        SetWhereClause(where.ToString());
        //
        StatInit();
        InitInfo(record_id, value);

        //  To get the focus after the table update
        m_heldLastFocus = textField1;

        //  AutoQuery
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoGeneral

    /// <summary>Static setup — adds the four criteria labels and fields (Java <c>statInit</c>).</summary>
    private void StatInit()
    {
        label1.SetLabelFor(textField1);
        label1.Text = "Label1";
        label1.TextAlign = ContentAlignment.MiddleLeft;
        textField1.BackColor = AdempierePLAF.GetInfoBackground();
        label2.SetLabelFor(textField2);
        label2.Text = "Label2";
        label2.TextAlign = ContentAlignment.MiddleLeft;
        textField2.BackColor = AdempierePLAF.GetInfoBackground();
        label3.SetLabelFor(textField3);
        label3.Text = "Label3";
        label3.TextAlign = ContentAlignment.MiddleLeft;
        textField3.BackColor = AdempierePLAF.GetInfoBackground();
        label4.SetLabelFor(textField4);
        label4.Text = "Label4";
        label4.TextAlign = ContentAlignment.MiddleLeft;
        textField4.BackColor = AdempierePLAF.GetInfoBackground();
        //
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //
        AddCriteria(label1, new ALayoutConstraint(0, 0));
        AddCriteria(label2, null);
        AddCriteria(label3, null);
        AddCriteria(label4, null);
        //
        AddCriteria(textField1, new ALayoutConstraint(1, 0));
        AddCriteria(textField2, null);
        AddCriteria(textField3, null);
        AddCriteria(textField4, null);
    }   //  statInit

    /// <summary>
    /// General init: labels the criteria fields after the query columns and pre-fills them (Java <c>initInfo</c>).
    /// </summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value to search for.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        //  Set & enable Fields
        label1.Text = Msg.Translate(Env.GetCtx(), m_queryColumns[0]);
        AddEnterAction(textField1);
        if (m_queryColumns.Count > 1)
        {
            label2.Text = Msg.Translate(Env.GetCtx(), m_queryColumns[1]);
            AddEnterAction(textField2);
        }
        else
        {
            label2.Visible = false;
            textField2.Visible = false;
        }

        if (m_queryColumns.Count > 2)
        {
            label3.Text = Msg.Translate(Env.GetCtx(), m_queryColumns[2]);
            AddEnterAction(textField3);
        }
        else
        {
            label3.Visible = false;
            textField3.Visible = false;
        }

        if (m_queryColumns.Count > 3)
        {
            label4.Text = Msg.Translate(Env.GetCtx(), m_queryColumns[3]);
            AddEnterAction(textField4);
        }
        else
        {
            label4.Visible = false;
            textField4.Visible = false;
        }

        //  Set values
        if (record_id != 0)
        {
            fieldID = record_id;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                textField1.SetValue(value);
            }
        }
    }   //  initInfo

    /// <summary>
    /// Initialises the info window from the table metadata: finds the query columns and builds the grid layout (Java
    /// <c>initInfoTable</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the layout could be built.</returns>
    private bool InitInfoTable()
    {
        //  Get Query Columns -------------------------------------------------
        var sql = "SELECT c.ColumnName, t.AD_Table_ID, t.TableName, c.ColumnSql "
            + "FROM AD_Table t"
            + " INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID)"
            + "WHERE c.AD_Reference_ID=10"
            + " AND t.TableName=?"   //  #1
            //  Displayed in Window
            + " AND EXISTS (SELECT * FROM AD_Field f "
            + "WHERE f.AD_Column_ID=c.AD_Column_ID"
            + " AND f.IsDisplayed='Y' AND f.IsEncrypted='N' AND f.ObscureType IS NULL) "
            //
            + "ORDER BY c.IsIdentifier DESC, c.SeqNo";
        var adTableId = 0;
        string? tableName = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [p_tableName], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                m_queryColumns.Add(JdbcRead.GetString(rs, 0) ?? string.Empty);
                var columnSql = JdbcRead.GetString(rs, 3);
                if (!string.IsNullOrEmpty(columnSql))
                {
                    m_queryColumnsSql.Add(columnSql);
                }
                else
                {
                    m_queryColumnsSql.Add(JdbcRead.GetString(rs, 0) ?? string.Empty);
                }

                if (adTableId == 0)
                {
                    adTableId = JdbcRead.GetInt(rs, 1);
                    tableName = JdbcRead.GetString(rs, 2);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return false;
        }

        //  Miminum check
        if (m_queryColumns.Count == 0)
        {
            log.Log(LogLevel.Severe, "No query columns found", null);
            return false;
        }

        log.Finest("Table " + tableName + ", ID=" + adTableId
            + ", QueryColumns #" + m_queryColumns.Count);
        //  Only 4 Query Columns
        while (m_queryColumns.Count > 4)
        {
            m_queryColumns.RemoveAt(m_queryColumns.Count - 1);
            m_queryColumnsSql.RemoveAt(m_queryColumnsSql.Count - 1);
        }

        //  Set Title
        var title = Msg.Translate(Env.GetCtx(), (tableName ?? p_tableName) + "_ID");   //  best bet
        if (title.EndsWith("_ID", StringComparison.Ordinal))
        {
            title = Msg.Translate(Env.GetCtx(), tableName ?? p_tableName);             //  second best bet
        }

        Text = Text + " " + title;

        //  Get Display Columns -----------------------------------------------
        var list = new List<Info_Column>();
        sql = "SELECT c.ColumnName, c.AD_Reference_ID, c.IsKey, f.IsDisplayed, c.AD_Reference_Value_ID, c.ColumnSql "
            + "FROM AD_Column c"
            + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID)"
            + " INNER JOIN AD_Tab tab ON (t.AD_Window_ID=tab.AD_Window_ID)"
            + " INNER JOIN AD_Field f ON (tab.AD_Tab_ID=f.AD_Tab_ID AND f.AD_Column_ID=c.AD_Column_ID) "
            + "WHERE t.AD_Table_ID=? "
            + " AND (c.IsKey='Y' OR "
            //  + " (f.IsDisplayed='Y' AND f.IsEncrypted='N' AND f.ObscureType IS NULL)) "
            + " (f.IsEncrypted='N' AND f.ObscureType IS NULL)) "
            + "ORDER BY c.IsKey DESC, f.SeqNo";

        try
        {
            using var pstmt = DB.PrepareStatement(sql, [adTableId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var columnName = JdbcRead.GetString(rs, 0) ?? string.Empty;
                var displayType = JdbcRead.GetInt(rs, 1);
                var isKey = string.Equals(JdbcRead.GetString(rs, 2), "Y", StringComparison.Ordinal);
                var isDisplayed = string.Equals(JdbcRead.GetString(rs, 3), "Y", StringComparison.Ordinal);
                var adReferenceValueId = JdbcRead.GetInt(rs, 4);
                //  teo_sarca
                var columnSql = JdbcRead.GetString(rs, 5);
                if (string.IsNullOrEmpty(columnSql))
                {
                    columnSql = columnName;
                }

                //  Default
                var colSql = new StringBuilder(columnSql);
                Type? colClass = null;
                //
                if (isKey)
                {
                    colClass = typeof(IDColumn);
                }
                else if (!isDisplayed)
                {
                    //  not displayed: no column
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
                //  ignore Binary, Button, ID, RowID
                else if (displayType == DisplayType.List)
                {
                    if (Env.IsBaseLanguage(Env.GetCtx(), "AD_Ref_List"))
                    {
                        colSql = new StringBuilder("(SELECT l.Name FROM AD_Ref_List l WHERE l.AD_Reference_ID=")
                            .Append(adReferenceValueId).Append(" AND l.Value=").Append(columnSql)
                            .Append(") AS ").Append(columnName);
                    }
                    else
                    {
                        colSql = new StringBuilder("(SELECT t.Name FROM AD_Ref_List l, AD_Ref_List_Trl t "
                            + "WHERE l.AD_Ref_List_ID=t.AD_Ref_List_ID AND l.AD_Reference_ID=")
                            .Append(adReferenceValueId).Append(" AND l.Value=").Append(columnSql)
                            .Append(" AND t.AD_Language='").Append(Env.GetAD_Language(Env.GetCtx()))
                            .Append("') AS ").Append(columnName);
                    }

                    colClass = typeof(string);
                }

                if (colClass is not null)
                {
                    list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), columnName), colSql.ToString(), colClass));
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
            log.Log(LogLevel.Severe, sql, e);
            return false;
        }

        if (list.Count == 0)
        {
            ADialog.Error(p_WindowNo, this, ComposeError("Error", "No Info Columns"));
            log.Log(LogLevel.Severe, "No Info for AD_Table_ID=" + adTableId + " - " + sql, null);
            return false;
        }

        log.Finest("InfoColumns #" + list.Count);

        //  Convert List to Array
        m_generalLayout = list.ToArray();

        SetTableLayout(m_generalLayout);
        return true;
    }   //  initInfoTable

    /**************************************************************************
     *  Construct SQL Where Clause and define parameters.
     *  (setParameters needs to set parameters)
     *  Includes first AND
     *  @return where clause
     *************************************************************************/

    /// <summary>
    /// Builds the dynamic where clause, including the leading AND (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <returns>the SQL where clause.</returns>
    protected override string GetSQLWhere()
    {
        var sql = new StringBuilder();
        if (IsResetRecordID())  //  Set in Info.cs.
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            _ = sql.Append(" AND ").Append(GetTableName()).Append('.').Append(GetKeyColumn()).Append(" = ?");
        }

        AddSQLWhere(sql, 0, textField1.Text);
        AddSQLWhere(sql, 1, textField2.Text);
        AddSQLWhere(sql, 2, textField3.Text);
        AddSQLWhere(sql, 3, textField4.Text);
        return sql.ToString();
    }   //  getSQLWhere

    /// <summary>
    /// Adds the query of one criterion field as an upper-case LIKE (Java <c>addSQLWhere</c>; Angelo Dabala' (genied)
    /// nectosoft: [2893220] avoid to append string parameters directly because of special chars like quote(s)).
    /// </summary>
    /// <param name="sql">the sql buffer.</param>
    /// <param name="index">the query-column index.</param>
    /// <param name="value">the value.</param>
    private void AddSQLWhere(StringBuilder sql, int index, string? value)
    {
        if (value is not null && IsValidSQLText(value) && index < m_queryColumns.Count)
        {
            _ = sql.Append(" AND UPPER(").Append(m_queryColumnsSql[index]).Append(") LIKE ?");
        }
    }   //  addSQLWhere

    /// <summary>
    /// Returns the positional parameters of <see cref="GetSQLWhere"/>, in placeholder order (Java <c>setParameters</c>).
    /// </summary>
    /// <param name="forCount">whether the count statement is being bound (unused, as in Java).</param>
    /// <returns>the parameter list.</returns>
    protected override IReadOnlyList<object?> SetParameters(bool forCount)
    {
        _ = forCount;   //  Java ignores the flag too
        var parameters = new List<object?>();
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
        }

        if (IsValidSQLText(textField1))
        {
            parameters.Add(GetSQLText(textField1));
        }

        if (IsValidSQLText(textField2))
        {
            parameters.Add(GetSQLText(textField2));
        }

        if (IsValidSQLText(textField3))
        {
            parameters.Add(GetSQLText(textField3));
        }

        if (IsValidSQLText(textField4))
        {
            parameters.Add(GetSQLText(textField4));
        }

        return parameters;
    }   //  setParameters

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => textField1.HasChanged()
            || textField2.HasChanged()
            || textField3.HasChanged()
            || textField4.HasChanged();

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        textField1.Set_oldValue();
        textField2.Set_oldValue();
        textField3.Set_oldValue();
        textField4.Set_oldValue();
    }

    /// <summary>Clears all fields (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        textField1.SetValue("");
        textField2.SetValue("");
        textField3.SetValue("");
        textField4.SetValue("");
    }

    /// <summary>
    /// Composes the two Java <c>ADialog.error</c> arguments into one message (the ported <see cref="ADialog"/> only takes
    /// the message text).
    /// </summary>
    /// <param name="adMessage">the message token.</param>
    /// <param name="detail">the detail text.</param>
    /// <returns>the composed message.</returns>
    private static string ComposeError(string adMessage, string detail)
        => Msg.GetMsg(Env.GetCtx(), adMessage) + "\n" + detail;

    /// <summary>
    /// Adds a criteria field to the criteria panel at a Java <c>ALayoutConstraint</c> position (Java
    /// <c>p_criteriaGrid.add(comp, constraint)</c>).
    /// </summary>
    /// <param name="control">the field or label.</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append to the last row (as in Java).</param>
    private void AddCriteria(Control control, ALayoutConstraint? constraint)
    {
        m_criteriaLayout.AddLayoutComponent(control, constraint);
        m_criteriaPanel.Controls.Add(control);
    }

    /// <summary>
    /// Installs the ENTER action on a criteria text field (Java <c>addActionListener(this)</c>): a WinForms text field has
    /// no action event, so the key is trapped instead.
    /// </summary>
    /// <param name="field">the text field.</param>
    private void AddEnterAction(CTextField field)
    {
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(string.Empty, field);
            }
        };
    }
}   //  InfoGeneral
