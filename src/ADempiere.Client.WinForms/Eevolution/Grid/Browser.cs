using System.Diagnostics;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Grid;
using Adempiere.Exceptions;
using Adempiere.Model;
using Adempiere.Print.Export;
using Adempiere.Spin.Util;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Eevolution.Grid;

/// <summary>
/// Abstract Smart Browser (eEvolution browse grid): it resolves the browse model into query columns, builds the main/count
/// SQL from the browse parameters, loads/saves the selection and exports the result. Port of
/// <c>org.eevolution.grid.Browser</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is a controller, not a widget: the grid is only seen through the ported
/// <see cref="IBrowserTable"/> (implemented by a browse grid adapter over <c>MiniTable</c>/<c>VTable</c>, as the interface
/// remarks describe). The concrete browser forms supply the parameter editors (<see cref="GetPanelParameters"/>) and the
/// start-up work (<see cref="Init"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>org.adempiere.model.MBrowse.getAD_View()</c> returns the generated <see cref="X_AD_View"/> in the port, so the
/// <see cref="MView"/> model over the same row is loaded here (<c>new MView(ctx, AD_View_ID, trxName)</c>); the members
/// used below (<c>getFromClause</c>, <c>getParentEntityAliasName</c>, <c>Name</c>) exist only on <see cref="MView"/>.
/// </item>
/// <item><c>MBrowse.getFields()/getDisplayFields()/getIdentifierFields()/getOrderByFields()</c> and
/// <c>ASPUtil.getBrowse*</c> return the generated <see cref="X_AD_Browse_Field"/> rows in the port. The browser works with
/// the <see cref="MBrowseField"/> model (Java's type, needed by <see cref="IBrowserTable.PrepareTable"/> and for the
/// view-column/element helpers), so each row is converted by re-loading it as <see cref="MBrowseField"/> by id
/// (<see cref="ToBrowseField"/>). The instances are equivalent: <see cref="MBrowseField"/> derives from the generated row
/// and loads the very same record.</item>
/// <item><c>MViewColumn.getAD_View_Column()</c>/<c>getAD_View_Definition()</c>: the ported <see cref="MBrowseField"/>
/// returns the generated <see cref="X_AD_View_Column"/>; its <c>AD_View_Definition_ID</c> is resolved through
/// <see cref="MViewDefinition.Get"/> and the table through <see cref="MViewDefinition.GetAD_Table"/>. The
/// <c>MViewColumn.copyValues(from, to)</c> call is <see cref="PO.CopyValues(PO,PO)"/> and, because the generated
/// <c>AD_View_Column_ID</c> key property is read-only, the key is assigned directly on the new browse field
/// (<c>AD_View_Column_ID</c>) instead of through the copied column record.</item>
/// <item><c>Env.parseContext(ctx, WindowNo, value, onlyWindow, ignoreUnparsable)</c> is not declared by the ported
/// <see cref="Env"/>; a verbatim private copy (<see cref="ParseContext"/>) is used (the same copy that
/// <c>GenericZoomProvider</c>/<c>MRelationType</c> already carry ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â delete it once <see cref="Env"/> gains the method).
/// </item>
/// <item><c>java.math.BigDecimal</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="decimal"/>?/ <see cref="decimal"/>; <c>java.sql.Timestamp</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢
/// <see cref="DateTime"/>?; <c>java.util.LinkedHashMap</c>/<c>ArrayList</c>/<c>Vector</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢
/// <see cref="Dictionary{TKey,TValue}"/>/<see cref="List{T}"/>; <c>java.util.Optional</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ a null-checked LINQ
/// <see cref="Enumerable.FirstOrDefault{TSource}(IEnumerable{TSource})"/>.</item>
/// <item><c>PreparedStatement</c> + <c>ResultSet</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>,
/// <see cref="SqlStatement.ExecuteReader"/> and the JDBC accessors of <see cref="JdbcRead"/>; <c>DB.setParameters(stmt,
/// list)</c> is the positional parameter list passed to <c>PrepareStatement</c>; <c>DB.close(...)</c> collapses into
/// <c>using</c>.</item>
/// <item><c>IBrowserTable.getValueAt</c> exists on the ported contract, so the Java selection scans are kept verbatim;
/// <c>IDColumn.isSelected/getRecord_ID</c> are the ported <see cref="IDColumn"/> members.</item>
/// <item><c>BrowserRow</c> in the port works with the generated browse-field rows; the browser therefore reads the
/// selected cell through <see cref="BrowserRow.GetValue(int,int)"/> and the value of a column through
/// <see cref="BrowserRow.GetValueOfColumn(int,string)"/>, both of which exist on the ported model.</item>
/// <item><c>java.lang.Thread</c>-based <c>Exporter</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ a private class over <see cref="Thread"/> with the same
/// <c>Start</c>/<c>IsAlive</c> surface; <c>System.getProperty("java.io.tmpdir")</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="Path.GetTempPath"/> and
/// <c>File.createTempFile(prefix, ".xls", dir)</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="Path.Combine(string,string)"/> with
/// <see cref="Path.GetRandomFileName"/>.</item>
/// <item><c>ArrayExcelExporter(Env.getCtx(), rows, true)</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ the ported exporter whose rows are
/// <see cref="List{T}"/> of <see cref="List{T}"/> of <see cref="object"/>? and whose export is
/// <see cref="AbstractExcelExporter.Export(FileInfo?,Language?,bool)"/>.</item>
/// <item><c>java.util.logging.Level</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="LogLevel"/>; the Java <c>log.isLoggable(Level.FINE)</c> guard has no
/// ported equivalent and is dropped (the message is always built, which only costs string concatenation).</item>
/// <item><c>instanceof IDColumn/Integer/Double/Date</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <c>is</c> patterns; the Java <c>Double</c> branch
/// (<c>BigDecimal.valueOf((Double) value)</c>) becomes <see cref="Convert.ToDecimal(object, IFormatProvider)"/>.</item>
/// <item><b>Bug kept:</b> in Java's cell loader the first disjunct of the second <c>else if</c> compares a
/// <see cref="string"/> with a <see cref="bool"/> (<c>field.getName().equals(...)</c>) and is therefore always false; the
/// port keeps only the effective part of the condition and says so in a comment.</item>
/// </list>
/// </remarks>
public abstract class Browser
{
    /// <summary>Window width of the browser (Java <c>WINDOW_WIDTH</c>).</summary>
    public const int WINDOW_WIDTH = 1024; // width of the window

    /// <summary>Info width of the browser (Java <c>INFO_WIDTH</c>).</summary>
    public const int INFO_WIDTH = 800;

    /// <summary>
    /// Reads a browse selection value map from <c>T_Selection_Browse</c> (Java <c>getBrowseValues</c>).
    /// </summary>
    /// <param name="AD_PInstance_ID">the process instance.</param>
    /// <param name="alias">the optional column-name alias filter.</param>
    /// <param name="recordId">the <c>T_Selection_ID</c>.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>the values, keyed by column name.</returns>
    public static Dictionary<string, object?> GetBrowseValues(int AD_PInstance_ID, string? alias, int recordId,
        string? trxName)
    {
        var values = new Dictionary<string, object?>();
        var parameters = new List<object?>
        {
            AD_PInstance_ID,
            recordId,
        };
        try
        {
            var sql = new StringBuilder(
                "SELECT ColumnName , Value_String, Value_Date , Value_Number FROM T_Selection_Browse "
                + "WHERE  AD_PInstance_ID=? AND T_Selection_ID=? ");

            if (alias is not null)
            {
                sql.Append("AND ColumnName LIKE ?");
                parameters.Add(alias.ToUpperInvariant() + "_%");
            }

            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //	Java: rs.getString(1), getString(2), getTimestamp(3), getBigDecimal(4) — JDBC columns are 1-based, while
                //	JdbcRead takes the 0-based DbDataReader ordinal. Passing the Java numbers read the wrong columns and made the
                //	last one address a fifth column of a four-column SELECT (Browser.java getBrowseValues).
                var columnName = JdbcRead.GetString(rs, 0);
                var valueString = JdbcRead.GetString(rs, 1);
                var valueDate = JdbcRead.GetTimestamp(rs, 2);
                var valueBigDecimal = JdbcRead.GetDecimal(rs, 3);
                if (valueString is not null)
                {
                    values[columnName ?? ""] = valueString;
                }
                else if (valueDate is not null)
                {
                    values[columnName ?? ""] = valueDate;
                }
                else if (valueBigDecimal is not null)
                {
                    values[columnName ?? ""] = valueBigDecimal;
                }
                else
                {
                    values[columnName ?? ""] = valueString;
                }
            }
        }
        catch (Exception ex)
        {
            throw new DBException(ex);
        }

        return values;
    }

    /// <summary>The browse model (Java <c>browseModel</c>).</summary>
    private readonly MBrowse browseModel;

    /// <summary>The ASP accessor of the browse (Java <c>aspUtil</c>).</summary>
    private readonly ASPUtil aspUtil;

    /// <summary>The view of the browse (Java <c>view</c>).</summary>
    private readonly MView view;

    /// <summary>List of query column names (Java <c>m_queryColumns</c>).</summary>
    private readonly List<string> m_queryColumns = [];

    /// <summary>List of query column SQL (Java <c>m_queryColumnsSql</c>).</summary>
    private readonly List<string> m_queryColumnsSql = [];

    /// <summary>Parameters of the query (Java <c>parameters</c>).</summary>
    private List<object?>? parameters;

    /// <summary>Values of the query parameters (Java <c>parametersValues</c>).</summary>
    private List<object?>? parametersValues;

    /// <summary>Parameters of the axis query (Java <c>axisParameters</c>).</summary>
    private List<object?>? axisParameters;

    /// <summary>Values of the axis query parameters (Java <c>axisParametersValues</c>).</summary>
    private List<object?>? axisParametersValues;

    /// <summary>Parameter fields (Java <c>parametersField</c>).</summary>
    private List<GridFieldVO>? parametersField;

    /// <summary>Cache of the where clause (Java <c>whereClause</c>).</summary>
    private string whereClause = "";

    /// <summary>The process of the browse (Java <c>process</c>).</summary>
    private MProcess? process;

    /// <summary>The process info (Java <c>processInfo</c>).</summary>
    private ProcessInfo? processInfo;

    /// <summary>The browse process info (Java <c>browsePI</c>).</summary>
    private ProcessInfo? browsePI;

    /// <summary>Loading success indicator (Java <c>loadedOK</c>).</summary>
    public bool loadedOK;

    /// <summary>Model index of the key column (Java <c>keyColumnIndex</c>).</summary>
    public int keyColumnIndex = -1;

    /// <summary>Whether OK was pressed (Java <c>m_ok</c>).</summary>
    public bool m_ok;

    /// <summary>The result ids (Java <c>m_results</c>).</summary>
    private readonly List<int> m_results = [];

    /// <summary>The result values (Java <c>values</c>).</summary>
    private Dictionary<int, Dictionary<string, object?>> values = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    public CLogger log = CLogger.GetCLogger(typeof(Browser));

    /// <summary>The layout of the grid (Java <c>browserFields</c>).</summary>
    public List<MBrowseField>? browserFields;

    /// <summary>The main SQL statement (Java <c>m_sqlMain</c>).</summary>
    public string? m_sqlMain;

    /// <summary>The count SQL statement (Java <c>m_sqlCount</c>).</summary>
    public string? m_sqlCount;

    /// <summary>The order-by clause (Java <c>m_sqlOrderBy</c>).</summary>
    public string? m_sqlOrderBy;

    /// <summary>The master (owning) window number (Java <c>windowNo</c>).</summary>
    public int windowNo;

    /// <summary>The table name (Java <c>p_FromClause</c>).</summary>
    public string? p_FromClause;

    /// <summary>The key column name (Java <c>p_keyColumn</c>).</summary>
    public string? p_keyColumn;

    /// <summary>Whether more than one row can be selected (Java <c>isMultiSelection</c>).</summary>
    public bool isMultiSelection;

    /// <summary>The initial WHERE clause (Java <c>p_whereClause</c>).</summary>
    public string p_whereClause = "";

    /// <summary>Whether all rows are selected (Java <c>isAllSelected</c>).</summary>
    public bool isAllSelected;

    /// <summary>The exporter (Java <c>m_exporter</c>).</summary>
    private Exporter? m_exporter;

    /// <summary>The language (Java <c>m_language</c>).</summary>
    private readonly Language m_language;

    /// <summary>The exported rows (Java <c>m_rows</c>).</summary>
    protected List<List<object?>> m_rows = [];

    /// <summary>The window number of the parent window (Java <c>parentWindowNo</c>, BR [242]).</summary>
    private readonly int parentWindowNo;

    /// <summary>
    /// Standard constructor (Java <c>Browser(boolean, int, String, MBrowse, String, boolean, String)</c>).
    /// </summary>
    /// <param name="modal">ignored by the Java body (kept for the signature).</param>
    /// <param name="WindowNo">the parent window number.</param>
    /// <param name="value">ignored by the Java body (kept for the signature).</param>
    /// <param name="browse">the browse model.</param>
    /// <param name="keyColumn">the key column name.</param>
    /// <param name="multiSelection">whether more than one row can be selected.</param>
    /// <param name="where">ignored by the Java body; the subclass calls <see cref="SetContextWhere"/> with it.</param>
    public Browser(bool modal, int WindowNo, string? value, MBrowse browse,
        string? keyColumn, bool multiSelection, string? where)
    {
        browseModel = browse;
        aspUtil = ASPUtil.GetInstance(browseModel.GetCtx());
        view = new MView(browseModel.GetCtx(), browseModel.AD_View_ID, browseModel.Get_TrxName());
        p_keyColumn = keyColumn;
        isMultiSelection = multiSelection;
        m_language = Language.GetLanguage(Env.GetAD_Language(browseModel.GetCtx()));
        //
        parentWindowNo = WindowNo;

        log.Info(browseModel.Name + " - " + keyColumn + " - " + p_whereClause);
    }

    /// <summary>
    /// Resolves the context variables of the initial where clause (Java <c>setContextWhere</c>).
    /// </summary>
    /// <param name="where">the where clause, or <see langword="null"/>.</param>
    public void SetContextWhere(string? where)
    {
        p_whereClause = "";
        var currentWhere = where ?? "";

        if (browseModel.WhereClause is not null)
        {
            currentWhere += browseModel.WhereClause;
        }
        else
        {
            currentWhere = " 1=1 ";
        }

        if (currentWhere.IndexOf('@') == -1)
        {
            p_whereClause = currentWhere;
        }
        else
        {
            //	BR [ 242 ]
            p_whereClause = ParseContext(Env.GetCtx(), GetWindowNo(), currentWhere, false, false);
            if (p_whereClause.Length == 0)
            {
                log.Log(LogLevel.Severe, "Cannot parse context= " + currentWhere);
            }
        }

        log.Info(browseModel.Name + " - " + p_whereClause);
    }

    /// <summary>
    /// Copies the context of the parent window into the browser window (Java <c>copyWinContext</c>).
    /// </summary>
    public void CopyWinContext()
    {
        //
        foreach (var key in Env.GetCtx().Keys.ToArray())
        {
            var tag = key.ToString() ?? "";
            if (tag.StartsWith(GetParentWindowNo() + "|", StringComparison.Ordinal))
            {
                var context = tag[(tag.LastIndexOf('|') + 1)..];
                var value = Env.GetContext(Env.GetCtx(), GetParentWindowNo(), context);
                Env.SetContext(Env.GetCtx(), GetWindowNo(), context, value);
            }
        }
    }

    /// <summary>
    /// Initialises the browser data: the key field plus the display fields, and the query columns (Java
    /// <c>initBrowserData</c>).
    /// </summary>
    public void InitBrowserData()
    {
        browserFields = [];
        var fieldKey = ToBrowseField(aspUtil.GetBrowseFieldKey(browseModel.AD_Browse_ID));
        if (fieldKey is not null)
        {
            browserFields.Add(fieldKey);
        }
        else
        {
            var column = new MViewColumn(browseModel.GetCtx(), 0, browseModel.Get_TrxName());
            column.Name = "Row";
            column.ColumnSQL = "'Row' AS \"Row\"";

            var browseField = new MBrowseField(browseModel, column);
            browseField.AD_Reference_ID = DisplayType.ID;
            browseField.IsKey = "Y";
            browseField.IsReadOnly = "N";
        }

        //
        foreach (var row in aspUtil.GetBrowseDisplayFields(browseModel.AD_Browse_ID) ?? [])
        {
            var field = ToBrowseField(row);
            if (field is null)
            {
                continue;
            }

            if (field.IsQueryCriteria == "Y")
            {
                m_queryColumns.Add(field.GetName() ?? "");
            }

            m_queryColumnsSql.Add(field.getAD_View_Column().ColumnSQL ?? "");

            if (field.IsKey == "Y")
            {
                continue;
            }

            // Defines Field as  Y-Axis
            if (field.Axis_Column_ID > 0)
            {
                foreach (var fieldAxis in GetInfoColumnForAxisField(field))
                {
                    browserFields.Add(fieldAxis);
                }

                continue;
            }

            browserFields.Add(field);
        }
    }

    /// <summary>The axis parameters (Java <c>getAxisParameters</c>).</summary>
    /// <returns>the parameters, or <see langword="null"/>.</returns>
    public List<object?>? GetAxisParameters() => axisParameters;

    /// <summary>The axis parameter values (Java <c>getAxisParametersValues</c>).</summary>
    /// <returns>the values, or <see langword="null"/>.</returns>
    public List<object?>? GetAxisParametersValues() => axisParametersValues;

    /// <summary>The parameter names (SQL aliases) of the search (Java <c>getParameters</c>).</summary>
    /// <returns>the parameters, or <see langword="null"/>.</returns>
    public List<object?>? GetParameters() => parameters;

    /// <summary>The parameter values of the search (Java <c>getParametersValues</c>).</summary>
    /// <returns>the values, or <see langword="null"/>.</returns>
    public List<object?>? GetParametersValues() => parametersValues;

    /// <summary>Appends a query-column LIKE condition to the SQL (Java <c>addSQLWhere</c>).</summary>
    /// <param name="sql">the SQL builder.</param>
    /// <param name="index">the query column index.</param>
    /// <param name="value">the value.</param>
    public void AddSQLWhere(StringBuilder sql, int index, string value)
    {
        if (!(value.Equals("", StringComparison.Ordinal) || value.Equals("%", StringComparison.Ordinal))
            && index < m_queryColumns.Count)
        {
            sql.Append(" UPPER(")
                .Append(m_queryColumnsSql[index])
                .Append(") LIKE '");
            sql.Append(value);
            if (value.EndsWith('%'))
            {
                sql.Append('\'');
            }
            else
            {
                sql.Append("%'");
            }
        }
    }

    /// <summary>Tests the row count against the role's query limit (Java <c>testCount</c>).</summary>
    /// <returns>the count when it is within the limit, otherwise <c>-1</c>.</returns>
    public int TestCount()
    {
        var no = GetCount();
        var role = MRole.GetDefault();
        if (role.IsQueryMax(no))
        {
            return no;
        }

        //	Default
        return -1;
    }

    /// <summary>Returns the row count of the query (Java <c>getCount</c>).</summary>
    /// <returns>the count, <c>-1</c> before a successful query and <c>-2</c> on error.</returns>
    public int GetCount()
    {
        var start = Stopwatch.GetTimestamp();
        var dynWhere = GetSQLWhere(true);
        var sql = new StringBuilder(m_sqlCount);
        if (dynWhere.Length > 0)
        {
            sql.Append(dynWhere); // includes first AND
        }

        //	BR [ 318 ]
        var countSql = ParseContext(Env.GetCtx(), GetWindowNo(), sql.ToString(), true, true); // Variables
        //
        countSql = MRole.GetDefault().AddAccessSQL(countSql,
            view.getParentEntityAliasName() ?? "", MRole.SQL_FULLYQUALIFIED,
            MRole.SQL_RO);
        log.Finer(countSql);
        var no = -1;
        try
        {
            using var pstmt = DB.PrepareStatement(countSql, GetParametersValues(), null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                no = JdbcRead.GetInt(rs, 0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, countSql, e);
            no = -2;
        }

        log.Fine("#" + no + " - " + GetElapsedMilliseconds(start) + "ms");

        return no;
    }

    /// <summary>
    /// Whether the search panel has a mandatory parameter (Java <c>hasMandatoryParams</c>, BR [246]).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool HasMandatoryParams()
    {
        var panelParameters = GetPanelParameters();
        if (panelParameters is null)
        {
            return false;
        }

        foreach (var entry in panelParameters)
        {
            var editor = entry.Value;
            if (editor.IsMandatory(true))
            {
                return true;
            }
        }

        //	Default
        return false;
    }

    /// <summary>
    /// Initialises the process info of the browse (Java <c>initProcessInfo</c>, FR [245]).
    /// </summary>
    public void InitProcessInfo()
    {
        process = MProcess.Get(Env.GetCtx(), browseModel.AD_Process_ID);
        var newBrowseProcessInfo = new ProcessInfo(process!.Name, browseModel.AD_Process_ID);
        browsePI = newBrowseProcessInfo;
        newBrowseProcessInfo.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        newBrowseProcessInfo.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));
        newBrowseProcessInfo.SetWindowNo(GetWindowNo());
        newBrowseProcessInfo.SetIsSelection(true);
        //	Copy Values
        if (processInfo is not null)
        {
            newBrowseProcessInfo.SetTable_ID(processInfo.GetTable_ID());
            newBrowseProcessInfo.SetRecord_ID(processInfo.GetRecord_ID());
        }
    }

    /// <summary>The process id of the browse (Java <c>getAD_Process_ID</c>).</summary>
    /// <returns>the process id.</returns>
    public int GetAD_Process_ID() => browseModel.AD_Process_ID;

    /// <summary>The name of the view (Java <c>getViewName</c>).</summary>
    /// <returns>the view name.</returns>
    public string? GetViewName() => view.Name;

    /// <summary>The name of the browser (Java <c>getBrowserName</c>).</summary>
    /// <returns>the browser name.</returns>
    public string? GetBrowserName() => browseModel.Name;

    /// <summary>
    /// Builds the dynamic WHERE clause from the search panel (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <param name="refresh">whether the clause is rebuilt from the panel values.</param>
    /// <returns>the where clause (starting with <c>AND</c> when it adds conditions).</returns>
    public string GetSQLWhere(bool refresh)
    {
        if (!refresh)
        {
            return whereClause;
        }

        var sql = new StringBuilder(p_whereClause);

        //	Valid null
        var panelParameters = GetPanelParameters();
        if (panelParameters is null
            || panelParameters.Count == 0)
        {
            whereClause = sql.ToString();
            return whereClause;
        }

        //
        parametersValues = new List<object?>();
        parameters = new List<object?>();

        var onRange = false;

        foreach (var entry in panelParameters)
        {
            var editor = entry.Value;
            var field = editor.GetVO();
            if (!onRange)
            {
                if (editor.GetValue() is not null && !field.IsRange)
                {
                    sql.Append(" AND ");
                    if (DisplayType.StringType == field.displayType)
                    {
                        var value = (string)editor.GetValue()!;
                        if (value.Contains(','))
                        {
                            value = value.Replace(" ", "", StringComparison.Ordinal);
                            var inStr = value;
                            var outStr = new StringBuilder("(");
                            var i = inStr.IndexOf(',');
                            while (i != -1)
                            {
                                outStr.Append('\'').Append(inStr[..i]).Append("',");
                                inStr = inStr[(i + 1)..];
                                i = inStr.IndexOf(',');
                            }

                            outStr.Append('\'').Append(inStr).Append("')");
                            //	BR [ 342 ]
                            sql.Append(field.ColumnSQL).Append(" IN ")
                                .Append(outStr);
                        }
                        else if (value.Contains('%'))
                        {
                            sql.Append(" lower( ").Append(field.ColumnSQL).Append(") LIKE ? ");
                            parameters.Add(field.ColumnSQL);
                            parametersValues.Add(editor.GetValue()!.ToString()!.ToLowerInvariant());
                        }
                        else
                        {
                            sql.Append(" lower( ").Append(field.ColumnSQL).Append(") = ? ");
                            parameters.Add(field.ColumnSQL);
                            parametersValues.Add(editor.GetValue()!.ToString()!.ToLowerInvariant());
                        }
                    }
                    else
                    {
                        sql.Append(field.ColumnSQL).Append("=? ");
                        parameters.Add(field.ColumnSQL);
                        parametersValues.Add(editor.GetValue());
                    }
                }
                else if (editor.GetValue() is not null && field.IsRange)
                {
                    sql.Append(" AND ");
                    if (DisplayType.StringType == field.displayType)
                    {
                        sql.Append(" lower( ").Append(field.ColumnSQL).Append(") >= ? ");
                        parameters.Add(field.ColumnSQL);
                        parametersValues.Add(editor.GetValue()!.ToString()!.ToLowerInvariant());
                    }
                    else
                    {
                        sql.Append(field.ColumnSQL).Append(" >= ? ");
                        parameters.Add(field.ColumnSQL);
                        parametersValues.Add(editor.GetValue());
                    }

                    onRange = true;
                }
                else if (editor.GetValue() is null && field.IsRange)
                {
                    onRange = true;
                }
                else
                {
                    continue;
                }
            }
            else if (editor.GetValue() is not null)
            {
                sql.Append(" AND ");
                if (DisplayType.StringType == field.displayType)
                {
                    sql.Append(" lower( ").Append(field.ColumnSQL).Append(") <= ? ");
                    parameters.Add(field.ColumnSQL);
                    parametersValues.Add(editor.GetValue()!.ToString()!.ToLowerInvariant());
                }
                else
                {
                    sql.Append(field.ColumnSQL).Append(" <= ? ");
                    parameters.Add(field.ColumnSQL);
                    parametersValues.Add(editor.GetValue());
                }

                onRange = false;
            }
            else
            {
                onRange = false;
            }
        }

        whereClause = sql.ToString();
        return sql.ToString();
    }

    /// <summary>
    /// Collects the parameter names, values and value objects of the search panel (Java <c>setParameters</c>).
    /// </summary>
    public void SetParameters()
    {
        parametersValues = new List<object?>();
        parameters = new List<object?>();
        parametersField = new List<GridFieldVO>();
        var onRange = false;

        var panelParameters = GetPanelParameters();
        if (panelParameters is null)
        {
            return;
        }

        foreach (var entry in panelParameters)
        {
            var editor = entry.Value;
            var field = editor.GetVO();
            if (!onRange)
            {
                if (editor.GetValue() is not null
                    && editor.GetValue()!.ToString()!.Length > 0
                    && !field.IsRange)
                {
                    parameters.Add(field.ColumnNameAlias);
                    parametersValues.Add(editor.GetValue());
                    parametersField.Add(field);
                }
                else if (editor.GetValue() is not null
                         && editor.GetValue()!.ToString()!.Length > 0
                         && field.IsRange)
                {
                    parameters.Add(field.ColumnNameAlias);
                    parametersValues.Add(editor.GetValue());
                    parametersField.Add(field);
                    onRange = true;
                }
                else
                {
                    continue;
                }
            }
            else if (editor.GetValue() is not null
                     && editor.GetValue()!.ToString()!.Length > 0)
            {
                parameters.Add(field.ColumnNameAlias);
                parametersValues.Add(editor.GetValue());
                parametersField.Add(field);
                onRange = false;
            }
        }
    }

    /// <summary>
    /// Gets the current value of a panel parameter (Java <c>getParameterValue</c>).
    /// </summary>
    /// <param name="key">the parameter key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public object? GetParameterValue(object key)
    {
        var panelParameters = GetPanelParameters();
        if (panelParameters is null)
        {
            return null;
        }

        return panelParameters.TryGetValue(key.ToString() ?? "", out var field) ? field.GetValue() : null;
    }

    /// <summary>
    /// Saves the values of the selected rows (Java <c>saveResultSelection</c>, FR [245] / BR [257]).
    /// </summary>
    /// <param name="browseTable">the browse table.</param>
    protected void SaveResultSelection(IBrowserTable browseTable)
    {
        if (keyColumnIndex == -1)
        {
            return;
        }

        //	Verify if is Multi-Selection
        if (isMultiSelection)
        {
            var rows = browseTable.GetRowCount();
            var browserRows = browseTable.GetData();
            values = new();
            //	BR [ 257 ]
            var fields = browserFields ?? [];
            for (var row = 0; row < rows; row++)
            {
                //Find the IDColumn Key
                var selectedGridField = browserRows.GetValue(row, keyColumnIndex);
                //	Get Value
                var data = selectedGridField?.GetValue();
                //
                if (data is IDColumn dataColumn && dataColumn.IsSelected())
                {
                    var selectedValues = new Dictionary<string, object?>();
                    foreach (var field in fields)
                    {
                        if (field.IsReadOnly != "Y" || field.IsIdentifier == "Y" || field.IsKey == "Y")
                        {
                            var gridField = browserRows.GetValueOfColumn(row,
                                field.getAD_View_Column().ColumnName ?? "") as GridField;
                            if (gridField is not null)
                            {
                                var value = gridField.GetValue();
                                //	Parse value to standard values
                                if (value is IDColumn id)
                                {
                                    value = id.GetRecord_ID();
                                }
                                else if (value is double doubleValue)
                                {
                                    value = Convert.ToDecimal(doubleValue, CultureInfo.InvariantCulture);
                                }
                                else if (value is DateTime date)
                                {
                                    value = date;
                                }

                                //	Set
                                selectedValues[field.getColumnNameForSelection() ?? ""] = value;
                            }
                        }
                    }

                    //
                    if (selectedValues.Count > 0)
                    {
                        values[dataColumn.GetRecord_ID() ?? 0] = selectedValues;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Gets the data rows of the table, appending the totals row when the browse shows totals (Java
    /// <c>getDataRows</c>).
    /// </summary>
    /// <param name="browserTable">the browse table.</param>
    /// <returns>the rows.</returns>
    public List<List<object?>> GetDataRows(IBrowserTable browserTable)
    {
        var rows = m_rows;
        if (IsShowTotal())
        {
            var row = new List<object?>();
            var data = browserTable.GetData();
            var lastRow = browserTable.GetRowCount() - 1;
            for (var column = 0; column < data.GetColumnCount(); column++)
            {
                var gridField = data.GetValue(lastRow, column);
                var value = gridField?.GetValue();

                row.Add(value);
            }

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>
    /// Saves the selection of the browser, called by dispose (Java <c>saveSelection</c>, FR [245]).
    /// </summary>
    /// <param name="browserTable">the browse table.</param>
    protected void SaveSelection(IBrowserTable? browserTable)
    {
        // Already disposed
        if (browserTable is null)
        {
            return;
        }

        log.Config("OK=" + m_ok);
        if (!m_ok) // did not press OK
        {
            m_results.Clear();
            return;
        }

        // Multi Selection
        if (isMultiSelection)
        {
            m_results.Clear();
            m_results.AddRange(GetSelectedRowKeys(browserTable));
        }
        else // singleSelection
        {
            var data = GetSelectedRowKey(browserTable);
            if (data is not null)
            {
                m_results.Add(data.Value);
            }
        }
    }

    /// <summary>
    /// Selects or deselects all rows (Java <c>selectedRows</c>, FR [245]).
    /// </summary>
    /// <param name="browserTable">the browse table.</param>
    public void SelectedRows(IBrowserTable browserTable)
    {
        var topIndex = browserTable.IsShowTotals() ? 2 : 1;
        var rows = browserTable.GetRowCount();

        if (isAllSelected)
        {
            for (var row = 0; row <= rows - topIndex; row++)
            {
                var data = browserTable.GetValueAt(row, keyColumnIndex);
                if (data is IDColumn dataColumn)
                {
                    dataColumn.SetSelected(true);
                    browserTable.SetValueAt(dataColumn, row, keyColumnIndex);
                }
            }
        }
        else
        {
            for (var row = 0; row <= rows - topIndex; row++)
            {
                var data = browserTable.GetValueAt(row, keyColumnIndex);
                if (data is IDColumn dataColumn)
                {
                    dataColumn.SetSelected(false);
                    browserTable.SetValueAt(dataColumn, row, keyColumnIndex);
                }
            }
        }

        isAllSelected = !isAllSelected;
    }

    /// <summary>
    /// Gets the keys of the selected rows according to the layout defined in <c>prepareTable</c> (Java
    /// <c>getSelectedRowKeys</c>).
    /// </summary>
    /// <param name="browseTable">the browse table.</param>
    /// <returns>the selected ids.</returns>
    public List<int> GetSelectedRowKeys(IBrowserTable browseTable)
    {
        var selectedDataList = new List<int>();

        if (keyColumnIndex == -1)
        {
            return selectedDataList;
        }

        if (isMultiSelection)
        {
            var rows = browseTable.GetRowCount();
            for (var row = 0; row < rows; row++)
            {
                var data = browseTable.GetValueAt(row, keyColumnIndex);
                if (data is IDColumn dataColumn && dataColumn.IsSelected())
                {
                    if (dataColumn.GetRecord_ID() is int recordId)
                    {
                        selectedDataList.Add(recordId);
                    }
                }
            }
        }

        if (selectedDataList.Count == 0)
        {
            var row = browseTable.GetSelectedRow();
            if (row != -1 && keyColumnIndex != -1)
            {
                var data = browseTable.GetValueAt(row, keyColumnIndex);
                if (data is IDColumn column && column.GetRecord_ID() is int id)
                {
                    selectedDataList.Add(id);
                }

                if (data is int intValue)
                {
                    selectedDataList.Add(intValue);
                }
            }
        }

        return selectedDataList;
    }

    /// <summary>
    /// Initialises the info table, building the query columns and the grid (Java <c>initBrowserTable</c>).
    /// </summary>
    /// <param name="table">the table to initialise.</param>
    public void InitBrowserTable(IBrowserTable table)
    {
        // Clear Table
        table.SetRowCount(0);
        //
        if (browserFields is not null)
        {
            return;
        }

        //
        InitBrowserData();

        log.Finest("Browse Fields #" + (browserFields?.Count ?? 0));
        //
        PrepareTable(table);
    }

    /// <summary>
    /// Prepares the table and constructs the main/count/order SQL (Java <c>prepareTable</c>).
    /// </summary>
    /// <param name="table">the table to prepare.</param>
    private void PrepareTable(IBrowserTable table)
    {
        //	Get values
        SetContextWhere(null);
        var from = view.getFromClause();
        //
        var sql = new StringBuilder("SELECT DISTINCT ");
        sql.Append(table.PrepareTable(browserFields ?? [], isMultiSelection));
        // Table Selection (Invoked before setting column class so that row
        // selection is enabled)
        table.SetMultiSelection(isMultiSelection);
        table.SetShowTotals(browseModel.IsShowTotal == "Y");
        //
        sql.Append(" FROM ").Append(from);
        sql.Append(" WHERE ");
        m_sqlMain = sql.ToString();
        m_sqlCount = "SELECT COUNT(*) FROM " + from + " WHERE ";
        m_sqlOrderBy = GetSQLOrderBy();

        if (keyColumnIndex == -1)
        {
            log.Log(LogLevel.Warning, "No KeyColumn - " + sql);
        }
    }

    /// <summary>Sets the process info (Java <c>setProcessInfo</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void SetProcessInfo(ProcessInfo? pi)
    {
        processInfo = pi;
        if (processInfo is not null && browsePI is not null)
        {
            browsePI.SetRecord_ID(processInfo.GetRecord_ID());
            browsePI.SetTable_ID(processInfo.GetTable_ID());
        }
    }

    /// <summary>The process info (Java <c>getProcessInfo</c>).</summary>
    /// <returns>the process info, or <see langword="null"/>.</returns>
    public ProcessInfo? GetProcessInfo() => processInfo;

    /// <summary>Sets the browse process info (Java <c>setBrowseProcessInfo</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void SetBrowseProcessInfo(ProcessInfo? pi) => browsePI = pi;

    /// <summary>The browse process info (Java <c>getBrowseProcessInfo</c>).</summary>
    /// <returns>the process info, or <see langword="null"/>.</returns>
    public ProcessInfo? GetBrowseProcessInfo() => browsePI;

    /// <summary>The key column name of the browse (Java <c>getKeyColumn</c>).</summary>
    /// <returns>the column name.</returns>
    public string? GetKeyColumn()
    {
        if (string.IsNullOrEmpty(p_keyColumn))
        {
            var fieldKey = browseModel.getFieldKey();
            if (fieldKey is not null)
            {
                p_keyColumn = new X_AD_View_Column(browseModel.GetCtx(), fieldKey.AD_View_Column_ID,
                    browseModel.Get_TrxName()).ColumnName;
            }
        }

        return p_keyColumn;
    }

    /// <summary>
    /// Gets the selected key of a row (Java <c>getSelectedRowKey</c>).
    /// </summary>
    /// <param name="browseTable">the browse table.</param>
    /// <returns>the key, or <see langword="null"/>.</returns>
    public int? GetSelectedRowKey(IBrowserTable browseTable)
    {
        var selectedDataList = GetSelectedRowKeys(browseTable);
        if (selectedDataList.Count == 0)
        {
            return null;
        }

        return selectedDataList[0];
    }

    /// <summary>The selected keys when OK was pressed (Java <c>getSelectedKeys</c>).</summary>
    /// <returns>the keys, or <see langword="null"/>.</returns>
    public List<int>? GetSelectedKeys()
    {
        if (!m_ok || m_results.Count == 0)
        {
            return null;
        }

        return m_results;
    }

    /// <summary>The first selected key when OK was pressed (Java <c>getSelectedKey</c>).</summary>
    /// <returns>the key, or <see langword="null"/>.</returns>
    public object? GetSelectedKey()
    {
        if (!m_ok || m_results.Count == 0)
        {
            return null;
        }

        return m_results[0];
    }

    /// <summary>
    /// Deletes the selected records (Java <c>deleteSelection</c>).
    /// </summary>
    /// <param name="browseTable">the browse table.</param>
    /// <returns>the number of deleted records.</returns>
    protected int DeleteSelection(IBrowserTable browseTable)
    {
        var table = GetTable();
        //
        if (table is null
            || table.GetID() <= 0)
        {
            return 0;
        }

        var records = 0;
        foreach (var id in GetSelectedRowKeys(browseTable))
        {
            table.GetPO(id, null)?.DeleteEx(true, null);
            records++;
        }

        return records;
    }

    /// <summary>The table of the browse (Java <c>getTable</c>).</summary>
    /// <returns>the table, or <see langword="null"/>.</returns>
    private MTable? GetTable()
    {
        var table = MTable.Get(browseModel.GetCtx(), browseModel.AD_Table_ID);
        if (table is not null
            && table.GetID() > 0)
        {
            return table;
        }

        //
        var fieldKey = browseModel.getFieldKey();
        if (fieldKey is not null)
        {
            var viewColumn = new X_AD_View_Column(browseModel.GetCtx(), fieldKey.AD_View_Column_ID,
                browseModel.Get_TrxName());
            if (viewColumn.AD_Column_ID > 0)
            {
                var column = MColumn.Get(browseModel.GetCtx(), viewColumn.AD_Column_ID);
                table = MTable.Get(browseModel.GetCtx(), column.GetAD_Table_ID());
            }
        }

        //	Return
        return table;
    }

    /// <summary>
    /// Updates the selected records from the edited selection values (Java <c>updateSelection</c>).
    /// </summary>
    /// <param name="browseTable">the browse table.</param>
    /// <returns>the number of updated records.</returns>
    protected int UpdateSelection(IBrowserTable browseTable)
    {
        var table = GetTable();
        //
        if (table is null
            || table.GetID() <= 0)
        {
            return 0;
        }

        var records = 0;
        var columns = table.GetColumnsAsList();
        var converter = new List<ValueNamePair>();
        foreach (var field in browseModel.getDisplayFields())
        {
            var browseField = ToBrowseField(field);
            if (browseField is null
                || browseField.IsKey == "Y"
                || browseField.IsReadOnly == "Y")
            {
                continue;
            }

            if (browseField.AD_Element_ID == 0)
            {
                continue;
            }

            //
            foreach (var column in columns)
            {
                if (column.Get_ValueAsInt(column.GetColumnIndex("AD_Element_ID")) == browseField.AD_Element_ID)
                {
                    converter.Add(new ValueNamePair(
                        browseField.getAD_View_Column().ColumnName,
                        column.GetColumnName()));
                    break;
                }
            }
        }

        //	Validate if is for delete
        if (converter.Count == 0)
        {
            return 0;
        }

        SaveResultSelection(browseTable);
        foreach (var row in GetSelectedValues())
        {
            var model = table.GetPO(row.Key, null);
            if (model is null)
            {
                continue;
            }

            foreach (var columnName in converter)
            {
                row.Value.TryGetValue(columnName.Value, out var value);
                model.Set_ValueOfColumn(columnName.Name, value);
            }

            //
            model.SaveEx();
            records++;
        }

        return records;
    }

    /// <summary>Whether rows are selected by default (Java <c>isSelectedByDefault</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsSelectedByDefault() => browseModel.IsSelectedByDefault == "Y";

    /// <summary>Whether the query is executed by default (Java <c>isExecuteQueryByDefault</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsExecuteQueryByDefault() => browseModel.IsExecutedQueryByDefault == "Y";

    /// <summary>Whether the browser is collapsible by default (Java <c>isCollapsibleByDefault</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsCollapsibleByDefault() => browseModel.IsCollapsibleByDefault == "Y";

    /// <summary>Whether records can be deleted (Java <c>isDeleteable</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsDeleteable() => browseModel.IsDeleteable == "Y";

    /// <summary>Whether records can be updated (Java <c>isUpdateable</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsUpdateable() => browseModel.IsUpdateable == "Y";

    /// <summary>Whether the totals row is shown (Java <c>isShowTotal</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsShowTotal() => browseModel.IsShowTotal == "Y";

    /// <summary>The window id of the browse (Java <c>getAD_Window_ID</c>).</summary>
    /// <returns>the window id.</returns>
    protected int GetAD_Window_ID() => browseModel.AD_Window_ID;

    /// <summary>The browse id (Java <c>getAD_Browse_ID</c>).</summary>
    /// <returns>the browse id.</returns>
    public int GetAD_Browse_ID() => browseModel.AD_Browse_ID;

    /// <summary>
    /// Gets the info columns of an axis field (Java <c>getInfoColumnForAxisField</c>).
    /// </summary>
    /// <param name="field">the axis field.</param>
    /// <returns>the created browse fields.</returns>
    public List<MBrowseField> GetInfoColumnForAxisField(MBrowseField field)
    {
        var list = new List<MBrowseField>();
        axisParameters = [];
        axisParametersValues = [];

        try
        {
            var xColumn = field.getAD_View_Column();
            var parentAxisColumn = field.Axis_Parent_Column_ID > 0
                ? new X_AD_View_Column(field.GetCtx(), field.Axis_Parent_Column_ID, field.Get_TrxName())
                : null;
            var yColumn = field.Axis_Column_ID > 0
                ? new X_AD_View_Column(field.GetCtx(), field.Axis_Column_ID, field.Get_TrxName())
                : null;
            if (yColumn is null)
            {
                return list;
            }

            //	Validate Type
            var maybeField = browseModel.getFields()
                .FirstOrDefault(fieldToFind => fieldToFind.AD_View_Column_ID == yColumn.AD_View_Column_ID);
            //	Validate
            if (maybeField is not null)
            {
                var yField = ToBrowseField(maybeField);
                var fieldKey = GetFieldKey();
                string? columnName;
                string? tableName;
                var referenceId = 0;
                var referenceValueId = 0;
                var whereClause = "";
                if (xColumn.AD_Column_ID > 0)
                {
                    var column = MColumn.Get(field.GetCtx(), xColumn.AD_Column_ID);
                    columnName = column.GetColumnName();
                    tableName = MTable.GetTableName(field.GetCtx(), column.GetAD_Table_ID());
                }
                else
                {
                    columnName = field.getElement().ColumnName;
                    tableName = null;
                }

                referenceId = field.AD_Reference_ID;
                referenceValueId = field.AD_Reference_Value_ID;
                if (field.AD_Val_Rule_ID > 0)
                {
                    whereClause = ParseContext(Env.GetCtx(), GetWindowNo(),
                        MValRule.Get(Env.GetCtx(), field.AD_Val_Rule_ID).Code, false, false);
                }

                if (fieldKey is null)
                {
                    throw new AdempiereException("@NotFound@ @IsKey@");
                }

                var xViewDefinition = MViewDefinition.Get(field.GetCtx(), yColumn.AD_View_Definition_ID);
                var xTableName = xViewDefinition?.GetAD_Table()?.GetTableName();

                //	Get Lookup
                var lookup = MLookupFactory.Get(Env.GetCtx(), 0,
                    xColumn.AD_Column_ID, referenceId,
                    m_language, columnName ?? "", referenceValueId, false, whereClause);
                if (tableName is null)
                {
                    tableName = lookup.GetTableName();
                }

                if (parentAxisColumn is not null && parentAxisColumn.AD_View_Column_ID > 0)
                {
                    //	BR [ 242 ]
                    if (field.AD_Val_Rule_ID > 0)
                    {
                        whereClause = ParseContext(Env.GetCtx(), GetWindowNo(),
                            MValRule.Get(Env.GetCtx(), field.AD_Val_Rule_ID).Code, false, false);
                    }
                }

                //
                tableName = lookup.GetTableName();

                var axisColumnName = yColumn.ColumnSQL;
                if (global::Compiere.Util.Util.IsEmpty(axisColumnName))
                {
                    axisColumnName = columnName;
                }

                //	Replace alias
                var axisSql = new StringBuilder(axisColumnName);
                var isSQLAgregate = false;
                if (yField is not null && yField.AD_Val_Rule_ID > 0)
                {
                    whereClause = ParseContext(Env.GetCtx(), GetWindowNo(),
                        MValRule.Get(Env.GetCtx(), yField.AD_Val_Rule_ID).Code, false, false);
                }

                //	Overwrite reference
                if (yColumn.AD_Column_ID > 0)
                {
                    var column = MColumn.Get(field.GetCtx(), yColumn.AD_Column_ID);
                    columnName = column.GetColumnName();
                    tableName = MTable.GetTableName(field.GetCtx(), column.GetAD_Table_ID());
                }
                else
                {
                    columnName = yField?.getElement().ColumnName;
                }

                referenceId = yField?.AD_Reference_ID ?? 0;
                referenceValueId = yField?.AD_Reference_Value_ID ?? 0;
                string? parentcolumnName = null;
                //	For Parent column
                if (parentAxisColumn is not null && parentAxisColumn.AD_View_Column_ID > 0)
                {
                    //
                    parentcolumnName = parentAxisColumn.ColumnSQL;
                }

                //	Validate reference
                if (DisplayType.IsNumeric(referenceId))
                {
                    isSQLAgregate = !isSQLAgregate;
                    var alias = new MViewDefinition(field.GetCtx(), yColumn.AD_View_Definition_ID, field.Get_TrxName());
                    var yTable = alias.GetAD_Table();
                    axisColumnName = axisColumnName?.Replace(alias.TableAlias ?? "",
                        yTable?.GetTableName() ?? "", StringComparison.Ordinal);
                    axisSql = new StringBuilder("(SELECT ");
                    axisSql.Append("SUM(")
                        .Append(axisColumnName)
                        .Append(") FROM  ")
                        .Append(yTable?.GetTableName());
                    if (axisColumnName?.Equals(columnName, StringComparison.Ordinal) == true)
                    {
                        axisSql.Append(" WHERE ")
                            .Append(xTableName)
                            .Append('.')
                            .Append(fieldKey.getAD_View_Column().AD_Column_ID > 0
                                ? MColumn.Get(field.GetCtx(), fieldKey.getAD_View_Column().AD_Column_ID)
                                    .GetColumnName()
                                : "")
                            .Append('=')
                            .Append(fieldKey.getAD_View_Column().ColumnSQL)
                            .Append(')');
                    }
                    else if (!global::Compiere.Util.Util.IsEmpty(parentcolumnName))
                    {
                        var column = MColumn.Get(field.GetCtx(), xColumn.AD_Column_ID);
                        var valueToReplace = "@Axis_Record_ID@";
                        if (DisplayType.IsText(field.AD_Reference_ID)
                            || DisplayType.List == field.AD_Reference_ID)
                        {
                            valueToReplace = "'@Axis_Record_ID@'";
                        }

                        axisSql.Append(" WHERE ")
                            .Append(xTableName)
                            .Append('.')
                            .Append(parentcolumnName!.Substring(parentcolumnName.LastIndexOf('.') + 1))
                            .Append('=')
                            .Append(parentcolumnName)
                            .Append(" AND ")
                            .Append(xTableName)
                            .Append('.')
                            .Append(column.GetColumnName())
                            .Append(" = ").Append(valueToReplace)
                            .Append(')');
                    }
                    else
                    {
                        axisSql.Append(')');
                    }
                }

                //
                var dislayColumnName = Msg.Translate(m_language, columnName);
                //	For all
                foreach (var record in GetAxisRecordIds(lookup.GetLookupInfo()))
                {
                    var display = record.GetValue()?.Trim() ?? "";
                    string colName;
                    string sqlColName;
                    if (isSQLAgregate)
                    {
                        colName = display + "/" + dislayColumnName;
                        var joinColumn = dislayColumnName;
                        sqlColName = display + "/" + joinColumn;
                    }
                    else
                    {
                        colName = display;
                        sqlColName = display;
                    }

                    //
                    var viewColumn = new MViewColumn(field.GetCtx(), 0, field.Get_TrxName());
                    PO.CopyValues(yColumn, viewColumn);
                    //	The generated AD_Column_ID property of the view column has no setter, so the value is
                    //	written through the generic PO accessor (the column record is transient here).
                    if (yColumn.AD_Column_ID > 0)
                    {
                        viewColumn.Set_ValueOfColumn("AD_Column_ID", yColumn.AD_Column_ID);
                    }

                    //	Replace @Axis_Record_ID@ for record ID / Value
                    viewColumn.ColumnSQL = axisSql.ToString()
                        .Replace("@Axis_Record_ID@", record.GetKey()?.ToString() ?? "", StringComparison.Ordinal);
                    viewColumn.ColumnName = "\"" + sqlColName + "\"";
                    var browseField = new MBrowseField(browseModel, viewColumn);
                    //	Java sets AD_Browse_ID explicitly; the port's X_AD_Browse_Field exposes it read-only and the constructor
                    browseField.AD_Element_ID = field.AD_Element_ID;
                    browseField.Name = colName;
                    browseField.Description = viewColumn.Description;
                    browseField.Help = viewColumn.Help;
                    if (viewColumn.GetID() > 0)
                    {
                        browseField.AD_View_Column_ID = viewColumn.AD_View_Column_ID;
                    }

                    browseField.IsActive = "Y";
                    browseField.IsIdentifier = field.IsIdentifier;
                    browseField.IsRange = "N";
                    browseField.IsQueryCriteria = "N";
                    browseField.AD_Reference_ID = referenceId;
                    browseField.AD_Reference_Value_ID = referenceValueId;
                    browseField.IsKey = "N";
                    browseField.IsDisplayed = "Y";
                    browseField.Axis_Column_ID = field.Axis_Column_ID;
                    browseField.Axis_Parent_Column_ID = field.Axis_Parent_Column_ID;
                    browseField.IsReadOnly = field.IsReadOnly;
                    browseField.AD_Element_ID = field.AD_Element_ID;
                    browseField.setColumnNameForSelection(columnName + "_" + record.GetKey());
                    list.Add(browseField);
                    log.Finest("Added Column=" + sqlColName + " SQL = " + axisSql);
                }
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }

        return list;
    }

    /// <summary>
    /// Gets the values of the axis lookup (Java <c>getAxisRecordIds</c>).
    /// </summary>
    /// <param name="axisLookupInfo">the lookup info.</param>
    /// <returns>the axis values.</returns>
    private List<AxisValue> GetAxisRecordIds(MLookupInfo axisLookupInfo)
    {
        var values = new List<AxisValue>();
        var query = axisLookupInfo.Query;
        if (!global::Compiere.Util.Util.IsEmpty(axisLookupInfo.ValidationCode))
        {
            if (query.LastIndexOf("FROM " + axisLookupInfo.TableName + " WHERE ", StringComparison.Ordinal) > 0)
            {
                query = query.Replace("FROM " + axisLookupInfo.TableName + " WHERE ",
                    "FROM " + axisLookupInfo.TableName + " WHERE (" + axisLookupInfo.ValidationCode + ") AND ",
                    StringComparison.Ordinal);
            }
            else if (query.LastIndexOf(" ORDER BY", StringComparison.Ordinal) > 0)
            {
                query = query.Replace(" ORDER BY",
                    " AND (" + axisLookupInfo.ValidationCode + ")  ORDER BY", StringComparison.Ordinal);
            }
        }

        try
        {
            using var pstmt = DB.PrepareStatement(query, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //	Java: rs.getObject(keyColumnName) and rs.getString(3) (third JDBC column) → 0-based ordinal 2 in the port.
                values.Add(new AxisValue(rs.GetValue(0),
                    JdbcRead.GetString(rs, 2)));
            }
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }

        return values;
    }

    /// <summary>A value of an axis lookup (Java's private class <c>AxisValue</c>).</summary>
    private sealed class AxisValue
    {
        /// <summary>Creates the axis value.</summary>
        /// <param name="key">the key.</param>
        /// <param name="value">the display value.</param>
        public AxisValue(object? key, string? value)
        {
            Key = key;
            Value = value;
        }

        /// <summary>The key (Java <c>key</c>).</summary>
        public object? Key { get; }

        /// <summary>The display value (Java <c>value</c>).</summary>
        public string? Value { get; }

        /// <summary>The key.</summary>
        public object? GetKey() => Key;

        /// <summary>The display value.</summary>
        public string? GetValue() => Value;

        /// <inheritdoc />
        public override string ToString() => "AxisValue [key=" + Key + ", value=" + Value + "]";
    }

    /// <summary>The key field of the browse (Java <c>getFieldKey</c>).</summary>
    /// <returns>the key field, or <see langword="null"/>.</returns>
    public MBrowseField? GetFieldKey() => ToBrowseField(browseModel.getFieldKey());

    /// <summary>
    /// Whether a column is an identifier of the browse (Java <c>IsIdentifierSelection</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the flag.</returns>
    public bool IsIdentifierSelection(string columnName)
    {
        foreach (var row in browseModel.getIdentifierFields())
        {
            var field = ToBrowseField(row);
            if (field is not null
                && field.getAD_View_Column().ColumnName?.Equals(columnName, StringComparison.Ordinal) == true)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the query of the selected records (Java <c>getMQuery</c>).
    /// </summary>
    /// <param name="browseTable">the browse table.</param>
    /// <returns>the query, or <see langword="null"/>.</returns>
    public MQuery? GetMQuery(IBrowserTable browseTable)
    {
        var ids = GetSelectedRowKeys(browseTable);
        var inClause = " IN(" + string.Join(",", ids) + ")";
        var record_ID = GetSelectedRowKey(browseTable);

        if (record_ID is null)
        {
            return null;
        }

        var fieldKey = GetFieldKey();
        if (fieldKey is null)
        {
            return null;
        }

        var viewColumn = fieldKey.getAD_View_Column();
        var column = MColumn.Get(fieldKey.GetCtx(), viewColumn.AD_Column_ID);
        var keyColumn = MQuery.GetZoomColumnName(column.GetColumnName());
        var tableName = MTable.GetTableName(column.GetCtx(), column.GetAD_Table_ID());
        var query = new MQuery(tableName);
        query.AddRestriction(keyColumn + inClause);
        return query;
    }

    /// <summary>
    /// The parameter editors of the browse search panel (Java <c>getPanelParameters</c>).
    /// </summary>
    /// <returns>the parameters, keyed by column name.</returns>
    public abstract Dictionary<string, GridField>? GetPanelParameters();

    /// <summary>Initialises the Smart Browse (Java <c>init</c>).</summary>
    public abstract void Init();

    /// <summary>
    /// Builds the axis WHERE clause from the parameter editors (Java <c>getAxisSQLWhere</c>).
    /// </summary>
    /// <param name="viewColumn">the view column.</param>
    /// <returns>the where clause (starting with <c>AND</c>).</returns>
    public string GetAxisSQLWhere(I_AD_View_Column viewColumn)
    {
        var viewDefinition = MViewDefinition.Get(Env.GetCtx(), viewColumn.AD_View_Definition_ID);
        var tableBaseName = viewDefinition?.GetAD_Table();
        var whereAxis = new StringBuilder();
        var onRange = false;
        SetParameters();

        var parameterFields = parametersField ?? [];
        var parameterValues = parametersValues ?? [];
        for (var i = 0; i < parameterFields.Count; i++)
        {
            var column = tableBaseName?.GetColumn(parameterFields[i].ColumnName);
            if (column is null)
            {
                continue;
            }

            var fieldName = tableBaseName!.GetTableName() + "." + column.GetColumnName();

            if (!onRange)
            {
                if (parameterValues[i] is not null
                    && parameterValues[i]!.ToString()!.Length > 0
                    && !parameterFields[i].IsRange)
                {
                    whereAxis.Append(" AND ");
                    whereAxis.Append(fieldName).Append('=').Append(parameterValues[i]);
                }
                else if (parameterValues[i] is not null
                         && parameterValues[i]!.ToString()!.Length > 0
                         && parameterFields[i].IsRange)
                {
                    whereAxis.Append(" AND ");
                    whereAxis.Append(fieldName).Append(" >= ? ");
                    axisParameters?.Add(parameterFields[i]);
                    axisParametersValues?.Add(parameterValues[i]);
                    onRange = true;
                }
                else
                {
                    continue;
                }
            }
            else if (parameterValues[i] is not null
                     && parameterValues[i]!.ToString()!.Length > 0)
            {
                whereAxis.Append(" AND ");
                whereAxis.Append(fieldName).Append(" <= ? ");
                axisParameters?.Add(parameterFields[i]);
                axisParametersValues?.Add(parameterValues[i]);
                onRange = false;
            }
        }

        return whereAxis.ToString();
    }

    /// <summary>Builds the main SQL of the browser (Java <c>getSQL</c>).</summary>
    /// <returns>the SQL.</returns>
    protected string GetSQL()
    {
        var dynWhere = GetSQLWhere(false);
        var sql = new StringBuilder(m_sqlMain);
        if (dynWhere.Length > 0)
        {
            sql.Append(dynWhere); // includes first AND
        }

        //	BR [ 318 ]
        var dataSql = ParseContext(Env.GetCtx(), GetWindowNo(), sql.ToString(), true, true); // Variables
        //
        dataSql = MRole.GetDefault().AddAccessSQL(dataSql,
            view.getParentEntityAliasName() ?? "", MRole.SQL_FULLYQUALIFIED,
            MRole.SQL_RO);
        dataSql = dataSql + m_sqlOrderBy;
        log.Finer(dataSql);
        return dataSql;
    }

    /// <summary>Builds the ORDER BY clause of the browser (Java <c>getSQLOrderBy</c>).</summary>
    /// <returns>the clause (empty when there is no order-by field).</returns>
    public string GetSQLOrderBy()
    {
        var sqlOrderBy = new StringBuilder();
        foreach (var row in browseModel.getOrderByFields())
        {
            var field = ToBrowseField(row);
            if (field is not null && field.IsOrderBy == "Y")
            {
                var orderByPosition = GetOrderByPosition(field);
                if (orderByPosition <= 0)
                {
                    continue;
                }

                if (sqlOrderBy.Length > 0)
                {
                    sqlOrderBy.Append(',');
                }

                sqlOrderBy.Append(orderByPosition);
            }
        }

        return sqlOrderBy.Length > 0 ? " ORDER BY " + sqlOrderBy : "";
    }

    /// <summary>
    /// Gets the ORDER BY position of a browse field (Java <c>getOrderByPosition</c>).
    /// </summary>
    /// <param name="browserField">the browse field.</param>
    /// <returns>the 1-based position, or <c>-1</c>.</returns>
    private int GetOrderByPosition(MBrowseField browserField)
    {
        const int colOffset = 1; // columns start with 1
        var col = 0;
        foreach (var field in browserFields ?? [])
        {
            var sortBySqlNo = col + colOffset;
            if (browserField.AD_Browse_Field_ID == field.AD_Browse_Field_ID)
            {
                return sortBySqlNo;
            }

            col++;
        }

        return -1;
    }

    /// <summary>
    /// Builds the prepared statement of a SQL with the axis and search parameters (Java <c>getStatement</c>).
    /// </summary>
    /// <param name="sql">the SQL.</param>
    /// <returns>the statement, or <see langword="null"/> on error.</returns>
    protected SqlStatement? GetStatement(string sql)
    {
        var parametersValue = new List<object?>();
        if (GetAxisParametersValues() is { Count: > 0 } axisValues)
        {
            parametersValue.AddRange(axisValues);
        }

        if (GetParametersValues() is { Count: > 0 } values)
        {
            parametersValue.AddRange(values);
        }

        try
        {
            return DB.PrepareStatement(sql, parametersValue, null);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return null;
    }

    /// <summary>
    /// Exports the browser rows to an Excel file (Java <c>exportXLS</c>).
    /// </summary>
    /// <param name="browserTable">the browse table.</param>
    /// <returns>the exported file, or <see langword="null"/>.</returns>
    protected FileInfo? ExportXLS(IBrowserTable browserTable)
    {
        FileInfo? file = null;
        try
        {
            if (m_exporter is { IsAlive: true })
            {
                return file;
            }

            m_exporter = new Exporter(this);
            m_exporter.Start();
            while (m_exporter.IsAlive)
            {
            }

            var rows = GetDataRows(browserTable);
            if (rows.Count > 0)
            {
                var path = Path.GetTempPath();
                var prefix = MakePrefix(browseModel.Name ?? "");
                log.Fine("Path=" + path + " Prefix=" + prefix);
                file = new FileInfo(Path.Combine(path, prefix + Path.GetRandomFileName() + ".xls"));
                var exporter = new ArrayExcelExporter(Env.GetCtx(), rows, true);
                exporter.Export(file, m_language, false);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        return file;
    }

    /// <summary>Builds a file-name prefix from the browse name (Java <c>makePrefix</c>).</summary>
    /// <param name="name">the browse name.</param>
    /// <returns>the prefix.</returns>
    private static string MakePrefix(string name)
    {
        var prefix = new StringBuilder();
        foreach (var ch in name)
        {
            prefix.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }

        return prefix.ToString();
    }

    /// <summary>
    /// Loads the data of the browser in a background thread (Java's inner class <c>Exporter</c>).
    /// </summary>
    private sealed class Exporter
    {
        private readonly Browser m_browser;
        private Thread? m_thread;

        /// <summary>Creates the exporter for a browser.</summary>
        /// <param name="browser">the browser.</param>
        public Exporter(Browser browser) => m_browser = browser;

        /// <summary>Starts the loader thread.</summary>
        public void Start()
        {
            m_thread = new Thread(Run);
            m_thread.Start();
        }

        /// <summary>Whether the loader thread is still running.</summary>
        public bool IsAlive => m_thread?.IsAlive == true;

        /// <summary>Loads the rows from the main SQL (Java <c>run</c>).</summary>
        private void Run()
        {
            var start = Stopwatch.GetTimestamp();
            var no = 0;
            var dataSql = m_browser.GetSQL();
            var pstmt = m_browser.GetStatement(dataSql);
            m_browser.m_rows = [];
            try
            {
                m_browser.log.Fine("Start query - " + GetElapsedMilliseconds(start) + "ms");
                if (pstmt is null)
                {
                    return;
                }

                using var resultSet = pstmt.ExecuteReader();
                m_browser.log.Fine("End query - " + GetElapsedMilliseconds(start) + "ms");
                var isFirstRow = true;
                while (resultSet.Read())
                {
                    no++;
                    var header = isFirstRow ? new List<object?>() : null;
                    var row = new List<object?>();
                    //	Java uses `colOffset = 1` because JDBC columns start at 1; the ported JdbcRead takes the 0-based ADO.NET ordinal,
                    //	so the field index is used directly (otherwise every value came from the next column and the last one threw).
                    const int colOffset = 0;
                    var col = 0;
                    foreach (var field in m_browser.browserFields ?? [])
                    {
                        if (isFirstRow)
                        {
                            var columnName = field.GetName();
                            header!.Add(columnName);
                        }

                        object? data;
                        var colIndex = col + colOffset;
                        if (field.IsKey == "Y"
                            && (DisplayType.IsID(field.AD_Reference_ID)
                                || DisplayType.Integer == field.AD_Reference_ID))
                        {
                            data = new IDColumn(JdbcRead.GetInt(resultSet, colIndex));
                        }
                        //	Java's first disjunct compares a String with a Boolean and is always false; only the
                        //	effective second part of the condition is kept (see the type remarks).
                        else if (field.IsKey == "Y"
                                 && !DisplayType.IsID(field.AD_Reference_ID)
                                 && DisplayType.Integer != field.AD_Reference_ID)
                        {
                            data = new IDColumn(no);
                        }
                        else if (DisplayType.YesNo == field.AD_Reference_ID)
                        {
                            data = JdbcRead.GetString(resultSet, colIndex) == "Y";
                        }
                        else if (DisplayType.IsDate(field.AD_Reference_ID))
                        {
                            data = JdbcRead.GetTimestamp(resultSet, colIndex);
                        }
                        else if (DisplayType.IsID(field.AD_Reference_ID)
                                 || DisplayType.Integer == field.AD_Reference_ID)
                        {
                            data = JdbcRead.GetInt(resultSet, colIndex);
                        }
                        else if (DisplayType.IsNumeric(field.AD_Reference_ID))
                        {
                            data = JdbcRead.GetDecimal(resultSet, colIndex);
                        }
                        else
                        {
                            data = JdbcRead.GetString(resultSet, colIndex);
                        }

                        row.Add(data);
                        col++;
                    }

                    if (isFirstRow && header is not null)
                    {
                        m_browser.m_rows.Add(header);
                    }

                    m_browser.m_rows.Add(row);
                    isFirstRow = false;
                }
            }
            catch (Exception e)
            {
                m_browser.log.Log(LogLevel.Severe, dataSql, e);
            }
            finally
            {
                pstmt?.Dispose();
            }

            m_browser.log.Fine("#" + no + " - " + GetElapsedMilliseconds(start) + "ms");
            if (no == 0)
            {
                m_browser.log.Fine(dataSql);
            }
        }
    }

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => windowNo;

    /// <summary>The window number of the parent window (Java <c>getParentWindowNo</c>, BR [242]).</summary>
    /// <returns>the window number.</returns>
    public int GetParentWindowNo() => parentWindowNo;

    /// <summary>
    /// The selected values of the Smart Browse (Java <c>getSelectedValues</c>).
    /// </summary>
    /// <returns>the values, keyed by record id.</returns>
    public Dictionary<int, Dictionary<string, object?>> GetSelectedValues() => values;

    /// <summary>
    /// Converts a generated browse-field row to the ported <see cref="MBrowseField"/> model.
    /// </summary>
    /// <param name="field">the generated row, already an <see cref="MBrowseField"/> or <see langword="null"/>.</param>
    /// <returns>the browse field, or <see langword="null"/>.</returns>
    private static MBrowseField? ToBrowseField(X_AD_Browse_Field? field)
    {
        if (field is null)
        {
            return null;
        }

        return field as MBrowseField
               ?? new MBrowseField(field.GetCtx(), field.AD_Browse_Field_ID, field.Get_TrxName());
    }

    /// <summary>Elapsed milliseconds since <paramref name="start"/> (Java's <c>System.currentTimeMillis()</c> deltas).</summary>
    /// <param name="start">the start timestamp.</param>
    /// <returns>the elapsed milliseconds.</returns>
    private static long GetElapsedMilliseconds(long start)
        => (Stopwatch.GetTimestamp() - start) * 1000 / Stopwatch.Frequency;

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow, ignoreUnparsable)</c>,
    /// a verbatim copy of the behaviour already used by <c>GenericZoomProvider</c>/<c>MRelationType</c>. Delete it once
    /// <see cref="Env"/> gains <c>ParseContext</c>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="value">Value.</param>
    /// <param name="onlyWindow">Only window context.</param>
    /// <param name="ignoreUnparsable">Whether an unknown token is left in place instead of failing.</param>
    /// <returns>The parsed value.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value,
        bool onlyWindow, bool ignoreUnparsable)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant
        var instances = value.Length - value.Replace("@", "").Length;
        if (instances > 0 && instances % 2 != 0) // odd - could be an email address
        {
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                if (!ignoreUnparsable)
                {
                    return ""; // token not found
                }
            }
            else
            {
                outStr.Append(ctxInfo); // replace context with Context
            }

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }
}
