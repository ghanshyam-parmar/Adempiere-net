using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.@event;
using org.adempiere.webui.util;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.dashboard;

/// <summary>
/// Port of <c>org.adempiere.webui.dashboard.DynamicDashBoard</c> (Java 553 lines): the SQL-driven dashboard. The
/// constructor reads the dashboard configuration from the context (#AD_Browse_ID, #PageSize, #Zoom_Window_ID,
/// #Zoom_Tab_ID, #Zoom_Field_ID, #OnEvent) and builds the view: a paged ZK grid whose columns come from the displayed
/// fields of the smart browse and whose rows come from the browse view's select/join/where clause (with @...@ context
/// substitution and the zoom record-id column when a zoom window/tab is configured). Result rows are rendered as label
/// rows (varchar/numeric/bpchar/timestamptz), get the record id and the zoom event listener; a row event zooms to the
/// zoom window. Refresh/updateUI rebuild the rows (server push).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Label/StringBuffer/Grid/Vbox/Column/Columns/Rows/Row</c> → the ported component stand-ins
/// (<see cref="Component.Label"/>, <see cref="StringBuilder"/>, <see cref="Component.Grid"/>,
/// <see cref="Component.Vbox"/>, <see cref="Component.Column"/>, <see cref="Component.Columns"/>,
/// <see cref="Component.Rows"/>, <see cref="Component.Row"/>); the grid's mold/paging/visibility and cols' sizable
/// state, the row id/listeners and the rows/grid parent links are kept on those stand-ins.</item>
/// <item><c>Query(...)</c> → the ported <see cref="Query"/> with <c>SetOnlyActiveRecords</c>/<c>SetOrderBy</c>/
/// <c>List&lt;T&gt;</c>/<c>First&lt;T&gt;</c> and the ported models <see cref="MBrowseField"/>,
/// <see cref="MViewColumn"/>, <see cref="MBrowse"/>, <see cref="MViewDefinition"/>, <see cref="MTab"/>,
/// <see cref="MTable"/>; the table names come from <c>I_AD_Browse_Field.Table_Name</c> etc., the column constants from
/// the generated <c>X_*</c> classes (<c>X_AD_Browse_Field.COLUMNNAME_SeqNo</c>, ...). Generated properties replace the
/// Java getters: <c>field.getName()</c> → <c>Name</c>, <c>field.getAD_View_Column_ID()</c> →
/// <c>AD_View_Column_ID</c>, <c>viewColumn.getColumnSQL()</c>/<c>getColumnName()</c> → <c>ColumnSQL</c>/<c>ColumnName</c>,
/// <c>zoomField.getAD_View_Column_ID()</c>, <c>zoomTab.getAD_Table_ID()</c>, <c>zoomTable.getTableName()</c> →
/// <c>GetTableName()</c>, <c>zoomTable.isView()</c> → <c>IsView()</c>, <c>browse.getAD_View_ID()</c> →
/// <c>AD_View_ID</c>, <c>browse.getWhereClause()</c> → <c>WhereClause</c>, <c>viewDefinition.getJoinClause()</c>/
/// <c>getTableAlias()</c>/<c>getAD_Table_ID()</c> → <c>JoinClause</c>/<c>TableAlias</c>/<c>AD_Table_ID</c>,
/// <c>table.getTableName()</c> → <c>GetTableName()</c>.</item>
/// <item><c>table = new Query(... I_AD_Table.Table_Name ...).first()</c> was ambiguous in Java (both <c>org.compiere.model.MTable</c>
/// and <c>org.zkoss.zul.Table</c> are imported; the Java type of the field is <c>MTable</c>): the port assigns the
/// <see cref="MTable"/> query result to the field.</item>
/// <item><c>rs = pstmt.executeQuery()</c> → <see cref="DB.PrepareStatement(string, string?)"/> and a
/// <see cref="DbDataReader"/>; <c>rsm.getColumnTypeName(i)</c> → <see cref="DbDataReader.GetDataTypeName"/> (1-based
/// Java column indexes become 0-based). The Java checks only "varchar"/"numeric"/"bpchar"/"timestamptz"; the port also
/// accepts the Npgsql spellings ("character varying", "timestamp with time zone", "timestamp without time zone") as the
/// previous partial port did, since Npgsql reports those names on PostgreSQL.</item>
/// <item><c>rs.getInt(zoomTableColumnName)</c> → reading the ordinal <c>rs.GetOrdinal(zoomTableColumnName)</c> and
/// <see cref="DbDataReader.GetInt32"/> (null/absent column guarded).</item>
/// <item>The Java <c>createRows</c> clears the existing <c>rows.getChildren()</c> by removing elements while iterating
/// (a concurrent-modification hazard); the port iterates a copy.</item>
/// <item><c>event.getTarget()</c> → the <see cref="ZkEvent"/> target (the Row) or the Row itself; the zoom query is the
/// ported <see cref="MQuery"/> (<c>SetZoomValue</c>/<c>SetZoomTableName</c>/<c>SetZoomColumnName</c>/<c>SetRecordCount</c>/
/// <c>AddRestriction</c>) and <c>AEnv.zoom</c> → <see cref="org.adempiere.webui.apps.AEnv.zoom(int, MQuery?)"/>.</item>
/// <item><c>updateUI</c>: <c>updateView</c> detaches the grid's rows (<c>grid.getRows().setParent(null)</c>) and appends
/// the fresh rows; when the panel has a previous sibling, it is detached (<c>setParent(null)</c>), as in Java (the ZK
/// listener re-render is substituted by the model refresh).</item>
/// <item><c>event</c> field renamed <c>eventName</c> (<c>event</c> is a C# keyword); <c>lable</c> is kept as
/// <c>lable</c> (Java field name) with <c>column</c>, <c>sqlQuery</c>, <c>grid</c>, <c>vbox</c>, <c>table</c>,
/// <c>zoomTab</c>, <c>zoomTable</c>, <c>displayZoomCol</c>.</item>
/// </list>
/// </remarks>
public class DynamicDashBoard : DashboardPanel
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(DynamicDashBoard));

    private readonly IDictionary<string, object?> ctx = Env.GetCtx();

    private int pageSize;

    private int zoomWindowId;

    private int zoomTabId;

    private int zoomFieldId;

    /// <summary>Java <c>String event</c> (renamed: <c>event</c> is a C# keyword).</summary>
    private string? eventName;

    private int browseId;

    private MTable? table;

    private MTab? zoomTab;

    private MTable? zoomTable;

    private string zoomTableName = string.Empty;

    private string zoomTableColumnName = string.Empty;

    /// <summary>Java <c>Label lable[]</c> (the Java field name is kept).</summary>
    private Component.Label[]? lable;

    /// <summary>Java <c>Column column[]</c>.</summary>
    private Component.Column[]? column;

    /// <summary>Java <c>StringBuffer sqlQuery</c>.</summary>
    private readonly StringBuilder sqlQuery = new();

    /// <summary>Java <c>Grid grid</c>.</summary>
    private readonly Component.Grid grid = new();

    /// <summary>Java <c>Vbox vbox</c>.</summary>
    private readonly Component.Vbox vbox = new();

    /// <summary>Java <c>Boolean displayZoomCol = Boolean.FALSE</c> (port-compatibility property).</summary>
    public bool displayZoomCol { get; private set; }

    /// <summary>Java <c>DynamicDashBoard()</c>: reads the context configuration values and builds the view.</summary>
    public DynamicDashBoard()
    {
        //  initialize the context values
        browseId = Env.GetContextAsInt(ctx, "#AD_Browse_ID");
        pageSize = Env.GetContextAsInt(ctx, "#PageSize");
        zoomWindowId = Env.GetContextAsInt(ctx, "#Zoom_Window_ID");
        zoomTabId = Env.GetContextAsInt(ctx, "#Zoom_Tab_ID");
        zoomFieldId = Env.GetContextAsInt(ctx, "#Zoom_Field_ID");
        eventName = Env.GetContext(ctx, "#OnEvent");
        createView();
    }

    /// <summary>Java private <c>createView()</c>: builds the columns from <see cref="prepareSelectQuery"/>'s column
    /// array (sort "auto"), appends the columns to the grid (sizable), the grid to the vbox (visible) and the vbox to
    /// the panel, appends the rows, sets the paging mold and the page size (configured or MSysConfig
    /// DASHBOARD_PAGE_SIZE default 5).</summary>
    private void createView()
    {
        var columns = new Component.Columns();
        _ = prepareSelectQuery();  //  prepares a select query.

        var columnsSize = column?.Length ?? 0;
        for (var i1 = 0; i1 < columnsSize; i1++)
        {
            if (column![i1] != null)
            {
                column[i1].setSort("auto");
                columns.appendChild(column[i1]);
            }
        }

        grid.appendChild(columns);
        columns.setSizable(true);
        vbox.appendChild(grid);

        //  vbox.setStyle("overflow:auto");

        grid.appendChild(createRows());
        grid.setMold("paging");
        vbox.setVisible(true);
        this.appendChild(vbox);

        if (pageSize <= 0)
        {
            grid.setPageSize(MSysConfig.GetIntValue("DASHBOARD_PAGE_SIZE", 5));  //  default size
        }
        else
        {
            grid.setPageSize(pageSize);
        }
        //  grid.renderAll();
    }

    /// <summary>
    /// Java <c>prepareSelectQuery()</c>: builds the SELECT query of the dashboard from the displayed browse fields
    /// (their view columns, first '_' replaced by '.'), optional zoom record-id column (when the zoom field is not in
    /// the displayed list, its view column SQL; else the displayZoomCol flag; for a view table the column is the table
    /// name with _vt/_v replaced by _ID, for a table the table name + _ID), FROM the view's base table plus the view
    /// definitions' join clauses/aliases, and the browse where clause with @...@ context substitutions.
    /// </summary>
    public string? prepareSelectQuery()
    {
        //  Getting isDisplayed fields based on the Browse ID
        var whereClause = new StringBuilder(X_AD_Browse.COLUMNNAME_AD_Browse_ID + " = " + browseId
            + " AND isDisplayed = 'Y'");

        var fieldList = new Query(Env.GetCtx(), I_AD_Browse_Field.Table_Name,
                whereClause.ToString(), null)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SeqNo)
            .List<MBrowseField>();

        if (fieldList != null && fieldList.Count > 0)
        {
            lable = new Component.Label[fieldList.Count];
            column = new Component.Column[fieldList.Count];
            sqlQuery.Append(" SELECT ");

            //  evaluating whether event is enabled

            if (zoomWindowId > 0 && zoomTabId > 0)
            {
                var zoomField = new MBrowseField(Env.GetCtx(), zoomFieldId, null);

                if (!fieldList.Contains(zoomField))
                {
                    var columnWhereClause = new StringBuilder("AD_View_Column_ID = " +
                        zoomField.AD_View_Column_ID);
                    var viewColumn = new Query(Env.GetCtx(),
                            I_AD_View_Column.Table_Name,
                            columnWhereClause.ToString(),
                            null)
                        .SetOnlyActiveRecords(true)
                        .First<MViewColumn>();
                    sqlQuery.Append(viewColumn?.ColumnSQL + ", ");
                }
                else
                {
                    displayZoomCol = true;
                }

                whereClause = new StringBuilder("AD_Tab_ID= " + zoomTabId);
                zoomTab = new Query(Env.GetCtx(), I_AD_Tab.Table_Name, whereClause.ToString(), null)
                    .SetOnlyActiveRecords(true)
                    .First<MTab>();

                if (zoomTab != null)
                {
                    //  Getting Zoom table based on the zoom tab
                    whereClause = new StringBuilder("AD_Table_ID= " + zoomTab.AD_Table_ID);
                    zoomTable = new Query(Env.GetCtx(), I_AD_Table.Table_Name, whereClause.ToString(), null)
                        .SetOnlyActiveRecords(true)
                        .First<MTable>();

                    if (zoomTable != null)
                    {
                        //  table or view? based on suffix "_v". It assumed that created view is having this suffix
                        //  @The View Name must be Actual Table Name and It must ends with one of above suffixes @
                        //  If this view combination of multiple tables, the view name must be prefix with any one of
                        //  Joining Tables. And That table should have primary key::: Eg: AD_USer_v, here AD_User_ID is
                        //  Primary key of AD_User

                        zoomTableName = zoomTable.GetTableName() ?? string.Empty;
                        if (zoomTable.IsView())
                        {
                            if (zoomTableName.EndsWith("_vt", StringComparison.Ordinal))
                            {
                                zoomTableColumnName = zoomTableName.Replace("_vt", "_ID");
                                sqlQuery.Append(zoomTableColumnName + ", ");
                            }
                            //  if view ends with _v only
                            else if (zoomTableName.EndsWith("_v", StringComparison.Ordinal))
                            {
                                zoomTableColumnName = zoomTableName.Replace("_v", "_ID");
                                sqlQuery.Append(zoomTableColumnName + ", ");
                            }
                        }
                        else
                        {
                            zoomTableColumnName = zoomTableName + "_ID";
                        }
                    }
                }
            }

            var i = 0;
            foreach (var field in fieldList)
            {
                if (i != 0)
                {
                    sqlQuery.Append(", ");
                }

                //  creating column and preparing sql query with db column names
                column[i] = new Component.Column(field.Name, null, null);
                var columnWhereClause = new StringBuilder(
                    "AD_View_Column_ID = " + field.AD_View_Column_ID);
                var viewColumn = new Query(Env.GetCtx(),
                        I_AD_View_Column.Table_Name,
                        columnWhereClause.ToString(),
                        null)
                    .SetOnlyActiveRecords(true)
                    .First<MViewColumn>();

                sqlQuery.Append(ReplaceFirst(viewColumn?.ColumnName ?? string.Empty, "_", "."));
                i = i + 1;
            }
        }

        whereClause = new StringBuilder("AD_Browse_ID= " + browseId);
        var browse = new Query(Env.GetCtx(), I_AD_Browse.Table_Name, whereClause.ToString(), null)
            .SetOnlyActiveRecords(true)
            .First<MBrowse>();

        if (browse != null)
        {
            whereClause = new StringBuilder("AD_View_ID= " + browse.AD_View_ID);

            var list = new Query(Env.GetCtx(),
                    I_AD_View_Definition.Table_Name,
                    whereClause.ToString(), null)
                .SetOnlyActiveRecords(true)
                .List<MViewDefinition>();

            whereClause = new StringBuilder(X_AD_View_Definition.COLUMNNAME_AD_Table_ID + " = " + list[0].AD_Table_ID);
            table = new Query(Env.GetCtx(), I_AD_Table.Table_Name, whereClause.ToString(), null)
                .SetOnlyActiveRecords(true)
                .First<MTable>();

            var joinClause = new StringBuilder();

            foreach (var viewDefinition in list)
            {
                if (viewDefinition.JoinClause == null)
                {
                    joinClause.Append(" " + viewDefinition.TableAlias);
                }
                else
                {
                    joinClause.Append(" " + viewDefinition.JoinClause);
                }
            }

            //  Associating sql query with table name
            sqlQuery.Append(" FROM " + table?.GetTableName()).Append(joinClause.ToString());

            var where = browse.WhereClause;  //  get where clause of this Smart Browse

            if (where != null)
            {
                var success = true;

                do
                {
                    var index = where.IndexOf('@');
                    var index2 = index < 0 ? -1 : where.IndexOf('@', index + 1);
                    var integerValue = false;
                    var replacedValue = 0;
                    string? replacedString = null;

                    if (index > 0 || index2 > 0)
                    {
                        if (index < 0 || index2 < 0)
                        {
                            //  Java would throw StringIndexOutOfBoundsException here; malformed where clauses stop
                            //  the substitution loop instead (documented guard).
                            success = false;
                            break;
                        }

                        var subString1 = where.Substring(index + 1, index2 - index - 1);
                        if (subString1.Contains('#'))
                        {
                            if (subString1.EndsWith("_ID", StringComparison.Ordinal))
                            {
                                replacedValue = Env.GetContextAsInt(ctx, subString1);
                                integerValue = true;
                            }
                            else
                            {
                                replacedString = Env.GetContext(ctx, subString1);
                            }

                            if (integerValue)
                            {
                                where = where.Replace(where.Substring(index, index2 + 1 - index),
                                    Convert.ToString(replacedValue, System.Globalization.CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                where = where.Replace(where.Substring(index, index2 + 1 - index), "'"
                                    + replacedString + "'");
                            }
                        }
                        else
                        {
                            where = where.Replace(
                                where.Substring(index, index2 + 1 - index),
                                where.Substring(index + 1, index2 - index - 1));
                        }

                        success = true;
                    }
                    else
                    {
                        success = false;
                    }
                }
                while (success);

                sqlQuery.Append(" Where " + where);
            }
        }

        return sqlQuery.ToString();
    }

    /// <summary>Java helper for <c>String.replaceFirst("_", ".")</c>: replaces the first occurrence of the literal
    /// text.</summary>
    private static string ReplaceFirst(string value, string search, string replacement)
    {
        var index = value.IndexOf(search, StringComparison.Ordinal);
        if (index < 0)
        {
            return value;
        }

        return value.Substring(0, index) + replacement + value.Substring(index + search.Length);
    }

    /// <summary>
    /// Java <c>createRows()</c>: clears the rows, runs the prepared select query, and for a first row shows the grid
    /// (hiding the message box) and prepares every row via <see cref="prepareRow"/>; when no rows exist hides the grid
    /// and shows the "NO_DATA" message in a Vbox; SQL errors are logged. Returns the rows.
    /// </summary>
    public Component.Rows createRows()
    {
        var msgbox = new Component.Vbox();
        Component.Label? rowItem = null;
        var rows = new Component.Rows();

        if (rows.getChildren() != null)
        {
            var childs = new List<object?>();
            foreach (var cmp in rows.getChildren())
            {
                childs.Add(cmp);
            }

            foreach (var cmp in childs)
            {
                rows.removeChild(cmp);
            }
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sqlQuery.ToString(), (string?)null);
            using var rs = pstmt.ExecuteReader();

            try
            {
                if (rs.Read())
                {
                    grid.setVisible(true);
                    msgbox.setVisible(false);
                    prepareRow(rs, lable!, rows);
                    while (rs.Read())
                    {
                        prepareRow(rs, lable!, rows);
                    }
                }
                else
                {
                    vbox.removeChild(msgbox);
                    grid.setVisible(false);
                    msgbox.setVisible(true);

                    if (msgbox.getChildren().Count > 0)
                    {
                        msgbox.removeChild(rowItem);
                    }

                    grid.setVisible(false);
                    msgbox.setVisible(true);
                    var msg = Msg.GetMsg(Env.GetCtx(), "NO_DATA");
                    rowItem = new Component.Label(msg);

                    rowItem.setParent(msgbox);
                    msgbox.setParent(vbox);
                }
            }
            catch (Exception)
            {
                logger.Log(Compiere.Util.LogLevel.Severe, "SQL  faile");
            }
        }
        catch (Exception e)
        {
            logger.Log(
                Compiere.Util.LogLevel.Severe,
                e.ToString()
                + "  Check for configured Zoom Tab having Primary key of Table:"
                + (table?.GetTableName() ?? string.Empty));
        }

        return rows;
    }

    /// <summary>
    /// Java <c>prepareRow(ResultSet rs, Label labelList[], Rows rows)</c>: reads one result row into the label list by
    /// column type (varchar/character varying, numeric, bpchar/character, timestamptz/timestamp), appends the labels to
    /// a new Row, sets its id to the zoom record id and attaches the zoom event (double click by default) when a zoom
    /// window/tab is configured, then attaches the row to rows. The 1-based JDBC column indexes become 0-based reader
    /// indexes; JDBC getInt(columnName) uses the reader ordinals.
    /// </summary>
    public void prepareRow(DbDataReader rs, Component.Label[] labelList, Component.Rows rows)
    {
        try
        {
            var count = rs.FieldCount;

            var i = 0;
            var a = 0;
            if (zoomWindowId > 0 && zoomTabId > 0)
            {
                if (displayZoomCol)
                {
                    i = 1;
                    a = 1;
                }
                else
                {
                    i = 2;  //  Event enabled
                    a = 2;  //  To start creating labels from second column as first column is record ID.
                }
            }
            else
            {
                i = 1;
                a = 1;
            }

            var row = new Component.Row();
            //  create rows with data
            while (i <= count)
            {
                var name = rs.GetDataTypeName(i - 1);
                if (name.Equals("varchar", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("character varying", StringComparison.OrdinalIgnoreCase))
                {
                    if (!rs.IsDBNull(i - 1))
                    {
                        labelList[i - a] = new Component.Label(rs.GetString(i - 1));
                    }
                    else
                    {
                        labelList[i - a] = new Component.Label(" ");
                    }
                }
                else if (name.Equals("numeric", StringComparison.OrdinalIgnoreCase))
                {
                    if (!rs.IsDBNull(i - 1))
                    {
                        labelList[i - a] = new Component.Label(Convert.ToInt32(rs.GetValue(i - 1)).ToString());
                    }
                    else
                    {
                        labelList[i - a] = new Component.Label(" ");
                    }
                }
                else if (name.Equals("bpchar", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("character", StringComparison.OrdinalIgnoreCase))
                {
                    if (!rs.IsDBNull(i - 1))
                    {
                        labelList[i - a] = new Component.Label(rs.GetString(i - 1));
                    }
                    else
                    {
                        labelList[i - a] = new Component.Label(" ");
                    }
                }
                else if (name.Equals("timestamptz", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("timestamp with time zone", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("timestamp without time zone", StringComparison.OrdinalIgnoreCase))
                {
                    if (!rs.IsDBNull(i - 1))
                    {
                        labelList[i - a] = new Component.Label(rs.GetDateTime(i - 1).ToString());
                    }
                    else
                    {
                        labelList[i - a] = new Component.Label(" ");
                    }
                }

                i = i + 1;
            }

            for (var j = 0; j < labelList.Length; j++)
            {
                row.appendChild(labelList[j]);
            }

            if (zoomWindowId > 0 && zoomTabId > 0)
            {
                var ordinal = rs.GetOrdinal(zoomTableColumnName);
                row.setId(rs.IsDBNull(ordinal) ? "0" : rs.GetInt32(ordinal).ToString());
                if (eventName == null || eventName.Length == 0)
                {
                    eventName = "onDoubleClick";  //  default event
                }

                row.addEventListener(eventName, this);
            }

            row.setParent(rows);
        }
        catch (Exception e)
        {
            logger.Log(Compiere.Util.LogLevel.Warning, "Result set execution failed" + e);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: a row event zooms to <c>zoomWindowId</c> with the row's record id as
    /// the zoom value/restriction. The ZK Event target is substituted by the Row (or its id as a string).</summary>
    public void onEvent(object? e)
    {
        var id = e switch
        {
            Component.Row row => row.getId(),
            ZkEvent zk => (zk.getTarget() as Component.Row)?.getId(),
            string s => s,
            int n => n.ToString(),
            _ => null,
        };
        if (id is null || !int.TryParse(id, out var recordId))
        {
            return;
        }

        var query = new MQuery();
        query.SetZoomValue(recordId);
        query.SetZoomTableName(zoomTableName);
        query.SetZoomColumnName(zoomTableColumnName);
        query.SetRecordCount(1);
        query.AddRestriction(zoomTableColumnName, MQuery.EQUAL, recordId);
        org.adempiere.webui.apps.AEnv.zoom(zoomWindowId, query);
    }

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
        if (true)
        {
            template.execute(this);
        }
    }

    /// <summary>Java <c>updateUI()</c>: rebuilds the rows (updateView) and detaches the previous sibling when present.
    /// </summary>
    public override void updateUI()
    {
        if (this.getParent() is Component.HtmlBasedComponent)
        {
            //  Component c = (Component) this.getParent();
        }

        updateView();
        var previousSibling = this.getPreviousSibling();
        if (previousSibling is Component.HtmlBasedComponent sibling)
        {
            sibling.setParent(null);
        }
        else if (previousSibling is Component.Window siblingWindow)
        {
            _ = siblingWindow;
        }
    }

    /// <summary>Java private <c>updateView()</c>: detaches the grid's rows and appends the freshly created rows.</summary>
    private void updateView()
    {
        grid.getRows()?.setParent(null);
        grid.appendChild(createRows());
    }
}
