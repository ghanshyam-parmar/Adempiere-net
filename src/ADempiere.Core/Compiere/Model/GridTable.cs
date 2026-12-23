using System.Globalization;
using System.Text;
using Compiere.MiniGrid;
using Compiere.Model.Core;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;
using Adempiere.Exceptions;

namespace Compiere.Model;

/// <summary>
/// Grid table model for JDBC access including buffering.
/// Port of <c>org.compiere.model.GridTable</c> (Java package <c>org.compiere.model</c>, 3,854 lines) — the
/// namespace therefore is <see cref="Compiere.Model"/> and not <c>Compiere.Grid</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>What is preserved.</b> All business logic is ported one-to-one: the SELECT/COUNT/access-control SQL assembly,
/// the read-only JDBC buffer (<c>m_buffer</c>) with its sort pointers (<c>m_sort</c>) and the "virtual table" cache
/// (<c>m_virtualBuffer</c>), the sortable row order, key/color/Processed/IsActive/Client/Org column indices, value
/// get/set with row-level veto, the four <c>needSave</c> checks, both save paths (<c>dataSavePO</c> through
/// <c>PO.save</c> and the manual dynamic INSERT/UPDATE path), mandatory checks, LOB handling, row insert/delete,
/// ignore, single-row and full refresh, requery, the row/column editable checks and the incremental loader.
/// </para>
/// <para>
/// <b>Swing substitution (precise).</b> Java <c>GridTable extends javax.swing.table.AbstractTableModel implements
/// Serializable</c>. Nothing Swing is referenced here; the class is a plain .NET class that keeps the complete
/// table-model contract as public methods (<see cref="GetRowCount"/>, <see cref="GetColumnCount"/>,
/// <see cref="GetValueAt"/>, <see cref="SetValueAt(object?, int, int)"/>, <see cref="IsCellEditable"/>,
/// <see cref="GetColumnName(int)"/>, <see cref="GetColumnClass"/>, <see cref="FindColumn"/>) so that any UI layer can
/// still be written against it. The <c>EventListenerList</c> that <c>AbstractTableModel</c> supplies is replaced by
/// .NET events, the same convention the port already uses for <c>Lookup.ContentsChanged</c>:
/// </para>
/// <list type="bullet">
/// <item><description><c>fireTableDataChanged()</c> → <see cref="TableDataChanged"/>.</description></item>
/// <item><description><c>fireTableRowsInserted(first,last)</c> → <see cref="TableRowsInserted"/>.</description></item>
/// <item><description><c>fireTableRowsUpdated(first,last)</c> → <see cref="TableRowsUpdated"/>.</description></item>
/// <item><description><c>fireTableRowsDeleted(first,last)</c> → <see cref="TableRowsDeleted"/>.</description></item>
/// <item><description><c>fireTableCellUpdated(row,col)</c> → <see cref="TableCellUpdated"/>.</description></item>
/// </list>
/// <para>
/// Java's <c>TableModelEvent</c> payload (first row, last row, column, event type) has no port type; the events above
/// carry exactly the two integers the fired Java call passes, as value tuples, so no new event class is invented.
/// <c>addTableModelListener</c>/<c>removeTableModelListener</c> collapse to <c>+=</c>/<c>-=</c>; this is safe because
/// the only Java caller (<c>GridTab.java</c> line 596) has that registration commented out.
/// </para>
/// <para>
/// The <c>DataStatusListener</c> half of Java's <c>EventListenerList</c> keeps its Java shape: the ported
/// <c>Compiere.MiniGrid.DataStatusListener</c> interface (the Java type lives in <c>org.compiere.model</c> but was
/// ported next to <c>MiniGrid</c>) is registered through <see cref="AddDataStatusListener"/> /
/// <see cref="RemoveDataStatusListener"/> and notified through <see cref="DataStatusChanged"/>; the payload is the
/// already ported <see cref="DataStatusEvent"/>.
/// </para>
/// <para>
/// Java's <c>java.beans.VetoableChangeSupport</c> (used only for the <c>"MTable-RowSave"</c> property that lets a tab
/// confirm/cancel a save) is replaced by a listener list of the ported <c>Compiere.Util.IVetoableChangeListener</c>
/// and the ported <c>PropertyChangeEvent</c>/<c>PropertyVetoException</c> — the same substitution <c>CCache</c>
/// already uses. <see cref="FireVetoableChange"/> therefore throws <c>PropertyVetoException</c> through the listener,
/// exactly where Java did (mapped to <see cref="SAVE_ABORT"/>).
/// </para>
/// <para>
/// <b>Data-access substitutions (no JDBC in the port).</b> The port's <c>Compiere.Util.DB</c> exposes
/// <c>SqlStatement</c>/<c>DbDataReader</c> instead of <c>PreparedStatement</c>/<c>ResultSet</c>, so:
/// </para>
/// <list type="bullet">
/// <item><description><b>No updatable result set.</b> Java first tries a <c>TYPE_SCROLL_SENSITIVE/CONCUR_UPDATABLE</c>
/// result set and falls back to dynamically built SQL when the driver is read-only (<c>manualUpdate</c>). ADO.NET has
/// no updatable result set at all, so the manual path is unconditional: the <c>rs.updateInt/updateString/
/// updateTimestamp/updateBigDecimal/updateNull/updateRow/insertRow/cancelRowUpdates/moveToInsertRow</c> and
/// <c>rs.getConcurrency()</c> branches are absent, and <c>DB.executeUpdateEx(createUpdateSql(...))</c> is the only
/// writer. Java's manual path is byte-for-byte the same code, so behaviour is Java's "manual update" mode.</description></item>
/// <item><description><b>No <c>setMaxRows</c>/<c>setFetchSize</c>.</b> The loader stops reading after
/// <c>maxRows</c> rows; the fetch-size hint is dropped (it is only a memory hint).</description></item>
/// <item><description><b>interrupt().</b> Java's <c>Thread.interrupted()</c> flag has no .NET counterpart, so the
/// loader stops on a <c>volatile</c> flag that <see cref="Close"/> sets before calling <c>Thread.Interrupt()</c>.</description></item>
/// <item><description><b>Resources.</b> Java's <c>DB.close(rs, stmt)</c> in <c>finally</c> blocks becomes
/// <c>using</c> scopes.</description></item>
/// </list>
/// <para>
/// <b>Unported helpers — documented, not invented.</b>
/// </para>
/// <list type="bullet">
/// <item><description>The <c>WindowNo/TabNo</c> context reads use the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, key, onlyTab)</c>/<c>Env.GetContextAsInt(ctx, WindowNo, TabNo, key)</c>; the
/// private <c>GetTabContext</c>/<c>GetTabContextAsInt</c> copies (and their port-only <c>TAB_INFO = 99</c>) were removed
/// because Java's only such constant is <c>Env.TAB_INFO = 1113</c>. <c>SetContext</c>/<c>ParseContext</c> remain local
/// where <c>Env</c> still has no equivalent.</description></item>
/// <item><description><c>DB.getDocumentNo</c> is not ported (it delegates to <c>MSequence.getDocumentNo</c>, also
/// absent). The private <c>GetDocumentNo</c> helper keeps Java's context resolution and returns
/// <see langword="null"/> with a warning, so Java's "no automatic document number" fallback applies instead of
/// silently producing a wrong number.</description></item>
/// <item><description><c>M_Element.isReservedColumnName</c> is not ported; the private
/// <c>IsReservedColumnName</c> helper carries Java's hard-coded list.</description></item>
/// <item><description><c>MSort</c> is already compiled with <c>readonly</c> <c>index</c>/<c>data</c> members while
/// Java mutates both. Every Java mutation is therefore expressed by replacing the list entry with a new
/// <see cref="MSort"/>; because <c>index</c> is unique per entry (buffer position, or record id in virtual mode) the
/// two Java reference comparisons that rely on entry identity are expressed as <c>index</c> comparisons.</description></item>
/// <item><description><c>DB.getSQLValueString</c> (error-swallowing) is not ported; <c>DB.GetSQLValueStringEx</c> is
/// used in <see cref="GetUUID"/> and may throw <c>DBException</c> instead of returning <see langword="null"/>.</description></item>
/// <item><description>Java <c>ClassNotFoundException</c> (thrown when a row has no persistent object) has no .NET
/// counterpart; <see cref="TypeLoadException"/> is used and is the only type the save path recognises as
/// "no model for this table".</description></item>
/// </list>
/// <para>
/// <b>Peers written in parallel</b> (assumed Java-faithful PascalCase, namespace <see cref="Compiere.Model"/>,
/// folder <c>Compiere\Model\Stage4</c>): <c>GridField</c> — <c>GetColumnName()</c>, <c>GetColumnSQL(bool)</c>,
/// <c>GetDisplayType()</c>, <c>GetAD_Column_ID()</c>, <c>IsKey()</c>, <c>IsParentColumn()</c>,
/// <c>IsVirtualColumn()</c>, <c>IsMandatory(bool)</c>, <c>IsEditable(bool)</c>, <c>IsReadOnly()</c>,
/// <c>IsAllowCopy()</c>, <c>IsEncryptedColumn()</c>, <c>SetInserting(bool)</c>, <c>SetError(bool)</c>,
/// <c>SetValue(object?, bool)</c>, <c>SetVFormat(string?)</c>, <c>GetDefault()</c>, <c>GetHeader()</c>,
/// <c>GetLookup()</c>, <c>LookupLoadComplete()</c>, <c>GetGridTab()</c>, <c>Dispose()</c> (Java's
/// <c>protected dispose()</c> must be reachable from here, so the port must widen it to public/internal);
/// <c>GridTab</c> — <c>IsIncluded()</c> and the constants <c>CTX_KeyColumnName</c>, <c>CTX_SQL</c>,
/// <c>CTX_TabLevel</c>; <c>GridFieldVO</c>/<c>GridWindow</c> are not referenced by this class.
/// </para>
/// <para>
/// Deviation: <see cref="Dispose"/> clears the collections instead of assigning <see langword="null"/> to them (the
/// Java <c>dispose()</c> nulls every field); the memory is released just the same, and the class stays usable for
/// inspection after <c>close(true)</c>, which Java would answer with a <c>NullPointerException</c>.
/// </para>
/// </remarks>
public partial class GridTable
{
    /// <summary>Message code of a refresh (Java's <c>DATA_REFRESH_MESSAGE</c>).</summary>
    public const string DATA_REFRESH_MESSAGE = "Refreshed";

    /// <summary>Context key holding the key column name (Java's <c>CTX_KeyColumnName</c>).</summary>
    public const string CTX_KeyColumnName = "KeyColumnName";

    /// <summary>Vetoable-property name of the row-save confirmation (Java's <c>PROPERTY</c>).</summary>
    public const string PROPERTY = "MTable-RowSave";

    /// <summary>Save OK — the only OK condition (Java's <c>SAVE_OK</c>).</summary>
    public const char SAVE_OK = 'O';

    /// <summary>Save error (Java's <c>SAVE_ERROR</c>).</summary>
    public const char SAVE_ERROR = 'E';

    /// <summary>Save access error (Java's <c>SAVE_ACCESS</c>).</summary>
    public const char SAVE_ACCESS = 'A';

    /// <summary>Save mandatory error (Java's <c>SAVE_MANDATORY</c>).</summary>
    public const char SAVE_MANDATORY = 'M';

    /// <summary>Save abort error (Java's <c>SAVE_ABORT</c>).</summary>
    public const char SAVE_ABORT = 'U';

    /// <summary>Java <c>Env.TAB_INFO</c> — the tab number of the info window (only its own context is visible).</summary>
    // Port-only constant removed: Java declares no GridTable.TAB_INFO (only Env.TAB_INFO = 1113); the tab-context
    // helpers now call Env.GetContext/Env.GetContextAsInt with the real tab number.

    /// <summary>Java's <c>Integer.valueOf(-1)</c> key of the not-yet-inserted row in the virtual buffer.</summary>
    private const int NEW_ROW_ID = -1;

    /// <summary>Rows fetched per virtual-table round trip (Java's <c>DEFAULT_FETCH_SIZE</c>).</summary>
    private const int DEFAULT_FETCH_SIZE = 200;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridTable));

    private readonly IDictionary<string, object?> m_ctx;
    private readonly int m_AD_Table_ID;
    private string m_tableName = "";
    private readonly int m_WindowNo;

    /// <summary>Tab No 0..</summary>
    private readonly int m_TabNo;
    private readonly bool m_withAccessControl;
    private bool m_readOnly = true;
    private bool m_deleteable = true;

    // Virtual table state variables.
    private bool m_virtual;

    /// <summary>Row count.</summary>
    private int m_rowCount;

    /// <summary>Has data changed?</summary>
    private bool m_changed;

    /// <summary>Index of the changed row via SetValueAt.</summary>
    private int m_rowChanged = -1;

    /// <summary>Insert mode active.</summary>
    private bool m_inserting;

    /// <summary>Inserted row number.</summary>
    private int m_newRow = -1;

    /// <summary>Is the result set open?</summary>
    private bool m_open;

    /// <summary>Compare to DB before save.</summary>
    private bool m_compareDB = true;

    // The buffer for all data.
    private List<object?[]> m_buffer = new(100);
    private List<MSort> m_sort = new(100);
    private Dictionary<int, object?[]> m_virtualBuffer = new(100);

    /// <summary>Original row data.</summary>
    private object?[]? m_rowData;

    /// <summary>Original data <c>[row, col, data]</c>.</summary>
    private object?[]? m_oldValue;

    private Loader? m_loader;

    /// <summary>Columns.</summary>
    private List<GridField> m_fields = new(30);
    private readonly List<object?> m_parameterSELECT = new(5);
    private readonly List<object?> m_parameterWHERE = new(5);

    /// <summary>Complete SQL statement.</summary>
    private string m_SQL = "";

    /// <summary>SQL statement for the row count.</summary>
    private string m_SQL_Count = "";

    /// <summary>The SELECT clause with FROM.</summary>
    private string m_SQL_Select = "";

    /// <summary>The static where clause.</summary>
    private string m_whereClause = "";

    /// <summary>Show only Processed='N' and last 24h records.</summary>
    private bool m_onlyCurrentRows;

    /// <summary>Show only not processed and x days.</summary>
    private int m_onlyCurrentDays = 1;

    /// <summary>Static ORDER BY clause.</summary>
    private string m_orderClause = "";

    /// <summary>Max rows to query or 0 for all.</summary>
    private int m_maxRows;

    /// <summary>Index of key column.</summary>
    private int m_indexKeyColumn = -1;

    /// <summary>Index of color column.</summary>
    private int m_indexColorColumn = -1;

    /// <summary>Index of Processed column.</summary>
    private int m_indexProcessedColumn = -1;

    /// <summary>Index of IsActive column.</summary>
    private int m_indexActiveColumn = -1;

    /// <summary>Index of AD_Client_ID column.</summary>
    private int m_indexClientColumn = -1;

    /// <summary>Index of AD_Org_ID column.</summary>
    private int m_indexOrgColumn = -1;

    /// <summary>Vetoable change listeners (Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeSupport = new();

    /// <summary>Data status listeners (Java's <c>listenerList</c> half).</summary>
    private readonly List<DataStatusListener> m_dataStatusListeners = new();

    private Thread? m_loaderThread;

    /// <summary>Current row, set by the container (Java's <c>m_currentRow</c>).</summary>
    private int m_currentRow = -1;

    /// <summary>Set by <see cref="Close"/> so the loader can stop (substitute for <c>Thread.interrupted()</c>).</summary>
    private volatile bool m_interruptLoader;

    /// <summary>The rows whose values changed (Java's public <c>rowChanged</c> list).</summary>
    public List<int> RowChanged { get; } = new();

    /// <summary>Original values of the changed rows, by row index (Java's <c>rowChangedData</c>).</summary>
    private readonly Dictionary<int, object?[]> rowChangedData = new();

    private string? m_trxName;

    /// <summary>Creates a JDBC based buffered table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adTableID">AD_Table_ID.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="withAccessControl">If true adds AD_Client/Org restrictions.</param>
    public GridTable(IDictionary<string, object?> ctx, int adTableID, string? tableName, int windowNo, int tabNo,
        bool withAccessControl)
        : this(ctx, adTableID, tableName, windowNo, tabNo, withAccessControl, false)
    {
    }

    /// <summary>Creates a JDBC based buffered table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adTableID">AD_Table_ID.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="withAccessControl">If true adds AD_Client/Org restrictions.</param>
    /// <param name="virtual">Use virtual-table mode when the table is marked as high volume.</param>
    public GridTable(IDictionary<string, object?> ctx, int adTableID, string? tableName, int windowNo, int tabNo,
        bool withAccessControl, bool @virtual)
    {
        Log.Info(tableName ?? "");
        m_ctx = ctx;
        m_AD_Table_ID = adTableID;
        SetTableName(tableName);
        m_WindowNo = windowNo;
        m_TabNo = tabNo;
        m_withAccessControl = withAccessControl;
        m_virtual = @virtual;
    }

    /// <summary>The transaction name (Java's public field <c>m_trxName</c>).</summary>
    public string? GetTrxName() => m_trxName;

    /// <summary>Sets the transaction name.</summary>
    public void SetTrxName(string? trxName) => m_trxName = trxName;

    /// <summary>Sets the table name.</summary>
    /// <param name="newTableName">Table name.</param>
    public void SetTableName(string? newTableName)
    {
        if (m_open)
        {
            Log.Log(LogLevel.Severe, "Table already open - ignored");
            return;
        }

        if (string.IsNullOrEmpty(newTableName))
        {
            return;
        }

        m_tableName = newTableName!;
    }

    /// <summary>Returns the table name.</summary>
    public string GetTableName() => m_tableName;

    /// <summary>Sets the where clause (without WHERE and without History).</summary>
    /// <param name="newWhereClause">SQL where clause.</param>
    /// <param name="onlyCurrentRows">Only current rows.</param>
    /// <param name="onlyCurrentDays">How many days back for current.</param>
    /// <returns>True if the where clause was set.</returns>
    public bool SetSelectWhereClause(string? newWhereClause, bool onlyCurrentRows, int onlyCurrentDays)
    {
        if (m_open)
        {
            Log.Log(LogLevel.Severe, "Table already open - ignored");
            return false;
        }

        m_whereClause = newWhereClause ?? "";
        m_onlyCurrentRows = onlyCurrentRows;
        m_onlyCurrentDays = onlyCurrentDays;
        return true;
    }

    /// <summary>Returns the record set where clause (without WHERE and without History).</summary>
    public string GetSelectWhereClause() => m_whereClause;

    /// <summary>Is History displayed?</summary>
    public bool IsOnlyCurrentRowsDisplayed() => !m_onlyCurrentRows;

    /// <summary>Sets the order clause (without ORDER BY).</summary>
    /// <param name="newOrderClause">SQL order by clause.</param>
    public void SetOrderClause(string? newOrderClause)
    {
        m_orderClause = newOrderClause ?? "";
    }

    /// <summary>Returns the order clause (without ORDER BY).</summary>
    public string GetOrderClause() => m_orderClause;

    /// <summary>Assembles and stores <c>m_SQL</c> and <c>m_SQL_Count</c>.</summary>
    /// <returns><c>m_SQL</c>.</returns>
    private string CreateSelectSql()
    {
        if (m_fields.Count == 0 || m_tableName.Length == 0)
        {
            return "";
        }

        // Create SELECT part.
        var select = new StringBuilder("SELECT ");
        for (var i = 0; i < m_fields.Count; i++)
        {
            if (i > 0)
            {
                select.Append(',');
            }

            select.Append(m_fields[i].GetColumnSQL(true)); // ColumnName or Virtual Column
        }

        select.Append(" FROM ").Append(m_tableName);
        m_SQL_Select = select.ToString();
        m_SQL_Count = "SELECT COUNT(*) FROM " + m_tableName;

        // BF [ 2910358 ] restore the original value for the Key Column Name based on the tab context value.
        var parentTabNo = GetParentTabNo();
        var parentKey = Env.GetContext(m_ctx, m_WindowNo, parentTabNo, GridTab.CTX_KeyColumnName, true);
        if (!string.IsNullOrEmpty(parentKey))
        {
            var valueKey = Env.GetContext(m_ctx, m_WindowNo, parentTabNo, parentKey, true);
            var currKey = Env.GetContext(m_ctx, m_WindowNo, parentKey);
            if (!string.IsNullOrEmpty(valueKey) && !currKey.Equals(valueKey))
            {
                SetContext(m_WindowNo, parentKey, valueKey);
            }
        }

        var where = new StringBuilder("");
        // WHERE.
        if (m_whereClause.Length > 0)
        {
            where.Append(" WHERE ");
            if (m_whereClause.IndexOf('@') == -1)
            {
                where.Append(m_whereClause);
            }
            else // replace variables
            {
                var context = ParseContext(m_WindowNo, m_whereClause, false);
                if (context.Trim().Length > 0)
                {
                    where.Append(context);
                }
                else
                {
                    Log.Log(LogLevel.Warning, "Failed to parse where clause. whereClause=" + m_whereClause);
                    where.Append(" 1 = 2 ");
                }
            }
        }

        if (m_onlyCurrentRows && m_TabNo == 0)
        {
            if (where.ToString().IndexOf(" WHERE ", StringComparison.Ordinal) == -1)
            {
                where.Append(" WHERE ");
            }
            else
            {
                where.Append(" AND ");
            }

            // Show only unprocessed or the one updated within x days.
            where.Append("(Processed='N' OR Updated>");
            where.Append("SysDate-1");
            where.Append(')');
        }

        // RO/RW access.
        m_SQL = m_SQL_Select + where;
        m_SQL_Count += where;
        if (m_withAccessControl)
        {
            // Java declares an unused `ro` local here; omitted (no unused members).
            m_SQL = MRole.GetDefault(m_ctx, false).AddAccessSQL(
                m_SQL, m_tableName, MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
            m_SQL_Count = MRole.GetDefault(m_ctx, false).AddAccessSQL(
                m_SQL_Count, m_tableName, MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        }

        // ORDER BY.
        if (m_orderClause.Length != 0)
        {
            m_SQL += " ORDER BY " + m_orderClause;
        }

        Log.Fine(m_SQL_Count);
        SetContext(m_WindowNo, m_TabNo, GridTab.CTX_SQL, m_SQL);
        return m_SQL;
    }

    /// <summary>Adds a field to the table.</summary>
    /// <param name="field">Field.</param>
    public void AddField(GridField field)
    {
        Log.Fine("(" + m_tableName + ") - " + field.GetColumnName());
        if (m_open)
        {
            Log.Log(LogLevel.Severe, "Table already open - ignored: " + field.GetColumnName());
            return;
        }

        if (!MRole.GetDefault(m_ctx, false).IsColumnAccess(m_AD_Table_ID, field.GetAD_Column_ID(), true))
        {
            Log.Fine("No Column Access " + field.GetColumnName());
            return;
        }

        // Set index for the key column.
        if (field.IsKey())
        {
            m_indexKeyColumn = m_fields.Count;
        }

        // Set index of other standard columns.
        if (field.GetColumnName() == "IsActive")
        {
            m_indexActiveColumn = m_fields.Count;
        }
        else if (field.GetColumnName() == "Processed")
        {
            m_indexProcessedColumn = m_fields.Count;
        }
        else if (field.GetColumnName() == "AD_Client_ID")
        {
            m_indexClientColumn = m_fields.Count;
        }
        else if (field.GetColumnName() == "AD_Org_ID")
        {
            m_indexOrgColumn = m_fields.Count;
        }

        m_fields.Add(field);
    }

    /// <summary>Returns the database column name.</summary>
    /// <param name="index">The column being queried.</param>
    /// <returns>Column name.</returns>
    public string GetColumnName(int index)
    {
        // Java checks `index > size` (not >=); kept as is.
        if (index < 0 || index > m_fields.Count)
        {
            Log.Log(LogLevel.Severe, "Invalid index=" + index);
            return "";
        }

        return m_fields[index].GetColumnName() ?? "";
    }

    /// <summary>Returns a column index given its name.</summary>
    /// <param name="columnName">Name of the column to be located.</param>
    /// <returns>The column index, or -1 if not found.</returns>
    public int FindColumn(string? columnName)
    {
        for (var i = 0; i < m_fields.Count; i++)
        {
            if (m_fields[i].GetColumnName() == columnName)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Returns the class of a database column/field.</summary>
    /// <param name="index">The column being queried.</param>
    /// <returns>The class, or <see langword="null"/> for an invalid index.</returns>
    public Type? GetColumnClass(int index)
    {
        if (index < 0 || index >= m_fields.Count)
        {
            Log.Log(LogLevel.Severe, "Invalid index=" + index);
            return null;
        }

        return DisplayType.GetClass(m_fields[index].GetDisplayType(), false);
    }

    /// <summary>Sets a SELECT clause parameter (assumes indexes start at zero).</summary>
    /// <param name="index">Index.</param>
    /// <param name="parameter">Parameter.</param>
    public void SetParameterSELECT(int index, object? parameter)
    {
        if (index >= m_parameterSELECT.Count)
        {
            m_parameterSELECT.Add(parameter);
        }
        else
        {
            m_parameterSELECT[index] = parameter;
        }
    }

    /// <summary>Sets a WHERE clause parameter (assumes indexes start at zero).</summary>
    /// <param name="index">Index.</param>
    /// <param name="parameter">Parameter.</param>
    public void SetParameterWHERE(int index, object? parameter)
    {
        if (index >= m_parameterWHERE.Count)
        {
            m_parameterWHERE.Add(parameter);
        }
        else
        {
            m_parameterWHERE[index] = parameter;
        }
    }

    /// <summary>Returns the column at an index.</summary>
    /// <param name="index">Index.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public GridField? GetField(int index)
    {
        if (index < 0 || index >= m_fields.Count)
        {
            return null;
        }

        return m_fields[index];
    }

    /// <summary>Returns the column with a given identifier (column name, case insensitive).</summary>
    /// <param name="identifier">Column name.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public GridField? GetField(string? identifier)
    {
        if (string.IsNullOrEmpty(identifier))
        {
            return null;
        }

        for (var i = 0; i < m_fields.Count; i++)
        {
            if (string.Equals(m_fields[i].GetColumnName(), identifier, StringComparison.OrdinalIgnoreCase))
            {
                return m_fields[i];
            }
        }

        return null;
    }

    /// <summary>Returns all fields.</summary>
    public GridField[] GetFields() => [.. m_fields];

    /// <summary>Opens the database. If already open, the data is refreshed.</summary>
    /// <param name="maxRows">Maximum number of rows or 0 for all.</param>
    /// <returns>True if successful.</returns>
    public bool Open(int maxRows)
    {
        Log.Info("MaxRows=" + maxRows);
        m_maxRows = maxRows;
        if (m_open)
        {
            Log.Fine("already open");
            DataRefreshAll();
            return true;
        }

        if (m_virtual)
        {
            VerifyVirtual();
        }

        // Create m_SQL and m_countSQL.
        CreateSelectSql();
        if (m_SQL.Length == 0)
        {
            Log.Log(LogLevel.Severe, "No SQL");
            return false;
        }

        // Start loading.
        m_interruptLoader = false;
        var loader = new Loader(this);
        m_loader = loader;
        m_rowCount = loader.Open(maxRows);
        m_buffer.Clear();
        m_virtualBuffer.Clear();
        m_sort.Clear();
        if (m_rowCount > 0)
        {
            if (m_rowCount < 1000)
            {
                loader.Run();
            }
            else
            {
                m_loaderThread = new Thread(loader.Run) { Name = "TLoader" };
                m_loaderThread.Start();
            }
        }
        else
        {
            loader.Close();
        }

        m_open = true;

        m_changed = false;
        m_newRow = -1;
        m_rowChanged = -1;
        m_inserting = false;
        return true;
    }

    /// <summary>Turns virtual mode off when the table has no unique key column.</summary>
    private void VerifyVirtual()
    {
        if (m_indexKeyColumn == -1)
        {
            m_virtual = false;
            return;
        }

        var fields = GetFields();
        for (var i = 0; i < fields.Length; i++)
        {
            if (fields[i].IsKey() && i != m_indexKeyColumn)
            {
                m_virtual = false;
                return;
            }
        }
    }

    /// <summary>Waits until the asynchronous loader of the table and lookup fields is complete.</summary>
    public void LoadComplete()
    {
        // Wait for the loader.
        if (m_loaderThread is not null && m_loaderThread.IsAlive)
        {
            try
            {
                m_loaderThread.Join();
            }
            catch (ThreadInterruptedException ie)
            {
                Log.Log(LogLevel.Severe, "Join interrupted", ie);
            }
        }

        // Wait for the field lookup loaders.
        for (var i = 0; i < m_fields.Count; i++)
        {
            m_fields[i].LookupLoadComplete();
        }
    }

    /// <summary>Is the loader still running?</summary>
    public bool IsLoading() => m_loaderThread is not null && m_loaderThread.IsAlive;

    /// <summary>Is the table open?</summary>
    public bool IsOpen() => m_open;

    /// <summary>Closes the result set.</summary>
    /// <param name="finalCall">Final call.</param>
    public void Close(bool finalCall)
    {
        if (!m_open)
        {
            return;
        }

        Log.Fine("final=" + finalCall);

        // Remove listeners (Java's EventListenerList / VetoableChangeSupport).
        if (finalCall)
        {
            m_dataStatusListeners.Clear();
            TableDataChanged = null;
            TableRowsInserted = null;
            TableRowsUpdated = null;
            TableRowsDeleted = null;
            TableCellUpdated = null;
            m_vetoableChangeSupport.Clear();
        }

        // Stop the loader.
        while (m_loaderThread is not null && m_loaderThread.IsAlive)
        {
            Log.Fine("Interrupting Loader ...");
            m_interruptLoader = true;
            m_loaderThread.Interrupt();
            try
            {
                Thread.Sleep(200); // .2 second
            }
            catch (ThreadInterruptedException)
            {
                // ignored, as in Java
            }
        }

        if (!m_inserting)
        {
            DataSave(false); // not manual
        }

        m_buffer.Clear();
        m_sort.Clear();
        m_virtualBuffer.Clear();

        if (finalCall)
        {
            Dispose();
        }

        // Fields are disposed from the tab.
        Log.Fine("");
        m_open = false;
    }

    /// <summary>Disposes the table. Called by <c>close(true)</c>.</summary>
    private void Dispose()
    {
        // Fields.
        for (var i = 0; i < m_fields.Count; i++)
        {
            m_fields[i].Dispose();
        }

        m_fields.Clear();

        m_vetoableChangeSupport.Clear();

        m_parameterSELECT.Clear();
        m_parameterWHERE.Clear();

        // Clear the data arrays (Java nulls them; the port clears them, see the type remarks).
        m_buffer.Clear();
        m_virtualBuffer.Clear();
        m_sort.Clear();
        m_rowData = null;
        m_oldValue = null;
        m_loader = null;
        m_loaderThread = null;
    }

    /// <summary>Returns the total database column count (displayed and not displayed).</summary>
    public int GetColumnCount() => m_fields.Count;

    /// <summary>Returns the (displayed) field count.</summary>
    public int GetFieldCount() => m_fields.Count;

    /// <summary>Returns the number of rows.</summary>
    /// <returns>Number of rows or 0 if not open.</returns>
    public int GetRowCount() => m_rowCount;

    /// <summary>Sets the column used to determine the color of a row.</summary>
    /// <param name="columnName">Column name.</param>
    public void SetColorColumn(string? columnName)
    {
        m_indexColorColumn = FindColumn(columnName);
    }

    /// <summary>
    /// Returns the color code of a row. A negative value in the compare column is -1, a positive one is 1,
    /// otherwise 0.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <returns>Color code.</returns>
    public int GetColorCode(int row)
    {
        if (m_indexColorColumn == -1)
        {
            return 0;
        }

        var data = GetValueAt(row, m_indexColorColumn);
        // We need to have a Number (BigDecimal → decimal).
        if (data is not decimal bd)
        {
            return 0;
        }

        return Math.Sign(bd);
    }

    /// <summary>
    /// Sorts the entries by a column. The rows are not sorted, only the access pointers (<c>m_sort</c>) of the same
    /// size as <c>m_buffer</c>.
    /// </summary>
    /// <param name="col">Column.</param>
    /// <param name="ascending">Ascending.</param>
    public void Sort(int col, bool ascending)
    {
        Log.Info("#" + col + " " + ascending);
        if (col < 0)
        {
            return;
        }

        if (GetRowCount() == 0)
        {
            return;
        }

        // Cache the changed row.
        var changedRow = m_rowChanged >= 0 ? GetDataAtRow(m_rowChanged) : null;

        var field = GetField(col)!;

        var currentRow = m_currentRow >= 0 && m_currentRow < m_sort.Count ? m_sort[m_currentRow] : null;

        // RowIDs are not sorted.
        if (field.GetDisplayType() == DisplayType.RowID)
        {
            return;
        }

        var isLookup = DisplayType.IsLookup(field.GetDisplayType());
        var isASI = DisplayType.PAttribute == field.GetDisplayType();

        // Fill the sort entities with the data entity.
        for (var i = 0; i < m_sort.Count; i++)
        {
            var sortEntry = m_sort[i];
            var rowData = GetDataAtRow(i)!;
            object? data;
            if (rowData[col] is null)
            {
                data = null;
            }
            else if (isLookup || isASI)
            {
                data = field.GetLookup()!.GetDisplay(rowData[col]); // lookup
            }
            else
            {
                data = rowData[col]; // data
            }

            // MSort.index/data are readonly in the compiled port: replace the entry (see the type remarks).
            m_sort[i] = new MSort(sortEntry.index, data);
        }

        Log.Info(field.ToString() + " #" + m_sort.Count);

        // Sort it. Java's Collections.sort is stable; List.Sort is not, LINQ OrderBy is.
        var sort = new MSort(0, null);
        sort.SetSortAsc(ascending);
        var comparer = Comparer<MSort>.Create((x, y) => sort.Compare(x, y));
        m_sort = [.. m_sort.OrderBy(x => x, comparer)];
        if (m_virtual)
        {
            m_virtualBuffer.TryGetValue(NEW_ROW_ID, out var newRow);
            m_virtualBuffer.Clear();
            if (newRow is not null && newRow.Length > 0)
            {
                m_virtualBuffer[NEW_ROW_ID] = newRow;
            }

            if (changedRow is not null && changedRow.Length > 0
                && changedRow[m_indexKeyColumn] is int changedId && changedId > 0)
            {
                m_virtualBuffer[changedId] = changedRow;
                for (var i = 0; i < m_sort.Count; i++)
                {
                    if (m_sort[i].index == changedId)
                    {
                        m_rowChanged = i;
                        break;
                    }
                }
            }

            // Release sort memory.
            for (var i = 0; i < m_sort.Count; i++)
            {
                var entry = m_sort[i];
                m_sort[i] = new MSort(entry.index, null);

                if (currentRow is not null && entry.index == currentRow.index)
                {
                    m_currentRow = i;
                }
            }
        }

        // Info detected by the tab's dataStatusChanged.
        FireDataStatusIEvent("Sorted", "#" + m_sort.Count);
        // Update UI.
        FireTableDataChanged();
    }

    /// <summary>Returns the key ID, or -1 if there is none.</summary>
    /// <param name="row">Row.</param>
    /// <returns>ID or -1.</returns>
    public int GetKeyID(int row)
    {
        if (m_indexKeyColumn != -1)
        {
            try
            {
                var ii = GetValueAt(row, m_indexKeyColumn);
                if (ii is null)
                {
                    return -1;
                }

                return Convert.ToInt32(ii, CultureInfo.InvariantCulture);
            }
            catch (Exception) // Alpha Key
            {
                return -1;
            }
        }

        return -1;
    }

    /// <summary>Returns the UUID of a row (Java's <c>DB.getSQLValueString</c> call).</summary>
    /// <param name="row">Row.</param>
    /// <returns>The UUID, or <see langword="null"/>.</returns>
    public string? GetUUID(int row)
        => DB.GetSQLValueStringEx(null,
            "SELECT UUID FROM " + GetTableName() + " WHERE " + GetKeyColumnName() + " = " + GetKeyID(row));

    /// <summary>Returns the key column name.</summary>
    public string GetKeyColumnName() => m_indexKeyColumn != -1 ? GetColumnName(m_indexKeyColumn) : "";

    /// <summary>Returns the value in the result set.</summary>
    /// <param name="row">Row.</param>
    /// <param name="col">Column.</param>
    /// <returns>The object of that row/column, or <see langword="null"/>.</returns>
    public object? GetValueAt(int row, int col)
    {
        if (!m_open || row < 0 || col < 0 || row >= m_rowCount)
        {
            return null;
        }

        // Need to wait for the data read into the buffer.
        var loops = 0;
        while (row >= m_sort.Count && m_loaderThread is not null && m_loaderThread.IsAlive && loops < 15)
        {
            Log.Fine("Waiting for loader row=" + row + ", size=" + m_sort.Count);
            try
            {
                Thread.Sleep(500); // 1/2 second
            }
            catch (ThreadInterruptedException)
            {
                // ignored, as in Java
            }

            loops++;
        }

        // Empty buffer.
        if (row >= m_sort.Count)
        {
            return null;
        }

        // Return the data item.
        var rowData = GetDataAtRow(row);
        // Out of bounds.
        if (rowData is null || col > rowData.Length)
        {
            return null;
        }

        return rowData[col];
    }

    /// <summary>Returns the row data of a row, fetching it when needed.</summary>
    private object?[]? GetDataAtRow(int row) => GetDataAtRow(row, true);

    /// <summary>Returns the row data of a row.</summary>
    /// <param name="row">Row.</param>
    /// <param name="fetchIfNotFound">Fetch it from the database when it is not cached.</param>
    private object?[]? GetDataAtRow(int row, bool fetchIfNotFound)
    {
        var sort = m_sort[row];
        object?[]? rowData;
        if (m_virtual)
        {
            if (sort.index != NEW_ROW_ID && !m_virtualBuffer.ContainsKey(sort.index) && fetchIfNotFound)
            {
                FillBuffer(row, DEFAULT_FETCH_SIZE);
            }

            m_virtualBuffer.TryGetValue(sort.index, out rowData);
        }
        else
        {
            rowData = m_buffer[sort.index];
        }

        return rowData;
    }

    /// <summary>Sets the row data of a row.</summary>
    private void SetDataAtRow(int row, object?[]? rowData)
    {
        var sort = m_sort[row];
        if (m_virtual)
        {
            if (sort.index != NEW_ROW_ID && !m_virtualBuffer.ContainsKey(sort.index))
            {
                FillBuffer(row, DEFAULT_FETCH_SIZE);
            }

            m_virtualBuffer[sort.index] = rowData!;
        }
        else
        {
            m_buffer[sort.index] = rowData!;
        }
    }

    /// <summary>Fills the virtual-table buffer around a row.</summary>
    /// <param name="start">Start row.</param>
    /// <param name="fetchSize">Number of rows to fetch.</param>
    private void FillBuffer(int start, int fetchSize)
    {
        // Adjust start if needed.
        if (start > 0)
        {
            if (start + fetchSize >= m_sort.Count)
            {
                start -= fetchSize - (m_sort.Count - start);
                if (start < 0)
                {
                    start = 0;
                }
            }
        }

        var sql = new StringBuilder();
        sql.Append(m_SQL_Select)
            .Append(" WHERE ")
            .Append(GetKeyColumnName())
            .Append(" IN (");
        // Java uses a LinkedHashMap<Integer,Integer> because the row positions are removed in descending order.
        var rowmap = new List<(int Key, int Row)>(DEFAULT_FETCH_SIZE);
        for (var i = start; i < start + fetchSize && i < m_sort.Count; i++)
        {
            if (i > start)
            {
                sql.Append(',');
            }

            sql.Append(m_sort[i].index);
            rowmap.Add((m_sort[i].index, i));
        }

        sql.Append(')');

        m_virtualBuffer.TryGetValue(NEW_ROW_ID, out var newRow);
        // Cache the changed row.
        var changedRow = m_rowChanged >= 0 ? GetDataAtRow(m_rowChanged, false) : null;
        m_virtualBuffer.Clear();
        if (newRow is not null && newRow.Length > 0)
        {
            m_virtualBuffer[NEW_ROW_ID] = newRow;
        }

        if (changedRow is not null && changedRow.Length > 0
            && changedRow[m_indexKeyColumn] is int changedId && changedId > 0)
        {
            m_virtualBuffer[changedId] = changedRow;
        }

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var data = ReadData(reader);
                if (data[m_indexKeyColumn] is int key)
                {
                    rowmap.RemoveAll(entry => entry.Key == key);
                    m_virtualBuffer[key] = data;
                }
            }

            if (rowmap.Count != 0)
            {
                var toremove = rowmap.ConvertAll(entry => entry.Row);
                toremove.Reverse();
                foreach (var row in toremove)
                {
                    m_sort.RemoveAt(row);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.Message, e);
        }
    }

    /// <summary>Indicates that there will be a change.</summary>
    /// <param name="changed">Changed.</param>
    public void SetChanged(bool changed)
    {
        // Can we edit?
        if (!m_open || m_readOnly)
        {
            return;
        }

        // Indicate change.
        m_changed = changed;
        if (!changed)
        {
            m_rowChanged = -1;
        }
    }

    /// <summary>Raised when the whole table changed (Java's <c>fireTableDataChanged</c>).</summary>
    public event EventHandler? TableDataChanged;

    /// <summary>Raised after rows were inserted (Java's <c>fireTableRowsInserted(first,last)</c>).</summary>
    public event EventHandler<(int FirstRow, int LastRow)>? TableRowsInserted;

    /// <summary>Raised after rows were updated (Java's <c>fireTableRowsUpdated(first,last)</c>).</summary>
    public event EventHandler<(int FirstRow, int LastRow)>? TableRowsUpdated;

    /// <summary>Raised after rows were deleted (Java's <c>fireTableRowsDeleted(first,last)</c>).</summary>
    public event EventHandler<(int FirstRow, int LastRow)>? TableRowsDeleted;

    /// <summary>Raised after one cell was updated (Java's <c>fireTableCellUpdated(row,col)</c>).</summary>
    public event EventHandler<(int Row, int Column)>? TableCellUpdated;

    /// <summary>Raised for every data-status notification (Java's <c>DataStatusListener</c> list).</summary>
    public event EventHandler<DataStatusEvent>? DataStatusChanged;

    /// <summary>Raises <see cref="TableDataChanged"/>.</summary>
    private void FireTableDataChanged() => TableDataChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Raises <see cref="TableRowsInserted"/>.</summary>
    private void FireTableRowsInserted(int firstRow, int lastRow)
        => TableRowsInserted?.Invoke(this, (firstRow, lastRow));

    /// <summary>Raises <see cref="TableRowsUpdated"/>.</summary>
    private void FireTableRowsUpdated(int firstRow, int lastRow)
        => TableRowsUpdated?.Invoke(this, (firstRow, lastRow));

    /// <summary>Raises <see cref="TableRowsDeleted"/>.</summary>
    private void FireTableRowsDeleted(int firstRow, int lastRow)
        => TableRowsDeleted?.Invoke(this, (firstRow, lastRow));

    /// <summary>Raises <see cref="TableCellUpdated"/>.</summary>
    private void FireTableCellUpdated(int row, int column)
        => TableCellUpdated?.Invoke(this, (row, column));
}

/// <summary>
/// Value setting and saving half of <c>org.compiere.model.GridTable</c>.
/// </summary>
/// <remarks>
/// See <see cref="GridTable"/> for the Swing/event/data-access substitutions. This part covers Java lines
/// 1202–2345: <c>setValueAt</c>, <c>getOldValue</c>, the four <c>needSave</c> checks, both <c>dataSave</c> entry
/// points, <c>dataSavePO</c>, <c>getWhereClause</c>, the dynamic INSERT/UPDATE SQL builder, the mandatory check and
/// the LOB queue.
/// <para>
/// The Java method that writes through an updatable <c>ResultSet</c> is absent by design: the port's DB layer has no
/// updatable result set, so every write goes through the dynamic SQL branch (<c>manualUpdate</c>) — the branch Java
/// itself uses whenever the driver reports a read-only result set or migration-script logging is enabled.
/// </para>
/// </remarks>
public partial class GridTable
{
    /// <summary>Sets a value in the data and updates the field (called directly or when editing stops).</summary>
    /// <param name="value">Value to assign to the cell.</param>
    /// <param name="row">Row index of the cell.</param>
    /// <param name="col">Column index of the cell.</param>
    public void SetValueAt(object? value, int row, int col) => SetValueAt(value, row, col, false);

    /// <summary>Sets a value in the data and updates the field.</summary>
    /// <param name="value">Value to assign to the cell.</param>
    /// <param name="row">Row index of the cell.</param>
    /// <param name="col">Column index of the cell.</param>
    /// <param name="force">Force setting the new value.</param>
    public void SetValueAt(object? value, int row, int col, bool force)
    {
        // Can we edit?
        if (!m_open || m_readOnly // not accessible
            || row < 0 || col < 0 // invalid index
            || m_rowCount == 0 // no rows
            || row >= m_rowCount) // invalid row
        {
            Log.Finest("r=" + row + " c=" + col + " - R/O=" + m_readOnly + ", Rows=" + m_rowCount + " - Ignored");
            return;
        }

        if (!RowChanged.Contains(row))
        {
            RowChanged.Add(row);
        }

        if (!m_fields[0].GetGridTab()!.IsIncluded())
        {
            DataSave(row, false);
        }

        // Has anything changed?
        var oldValue = GetValueAt(row, col);
        if (!force && !IsValueChanged(oldValue, value))
        {
            Log.Finest("r=" + row + " c=" + col + " - New=" + value + "==Old=" + oldValue + " - Ignored");
            return;
        }

        Log.Fine("r=" + row + " c=" + col + " = " + value + " (" + oldValue + ")");

        // Save the old value.
        m_oldValue = [row, col, oldValue];

        // Set the data item.
        var rowData = GetDataAtRow(row)!;
        m_rowChanged = row;

        // Save the original value - shallow copy.
        if (m_rowData is null)
        {
            var size = m_fields.Count;
            m_rowData = new object?[size];
            for (var i = 0; i < size; i++)
            {
                m_rowData[i] = rowData[i];
            }
        }

        if (rowChangedData.TryGetValue(row, out var changedData))
        {
            changedData[col] = oldValue;
        }
        else
        {
            var o = new object?[rowData.Length];
            Array.Copy(rowData, o, rowData.Length);
            rowChangedData[row] = o;
        }

        // Save and update.
        rowData[col] = value;
        SetDataAtRow(row, rowData);
        // Update the table. QuickEntry: the drop-down list is populated but focus is lost when a LEFT/RIGHT key fires.
        if (!m_fields[0].GetGridTab()!.IsIncluded()
            && DisplayType.List != m_fields[col].GetDisplayType())
        {
            FireTableCellUpdated(row, col);
        }

        // Update the field.
        var field = GetField(col)!;
        field.SetValue(value, m_inserting);
        // Inform.
        var evt = CreateDSE();
        evt.SetChangedColumn(col, field.GetColumnName());
        FireDataStatusChanged(evt);
    }

    /// <summary>Returns the old value of a cell.</summary>
    /// <param name="row">Row.</param>
    /// <param name="col">Column.</param>
    /// <returns>Old value.</returns>
    public object? GetOldValue(int row, int col)
    {
        if (m_oldValue is null)
        {
            return null;
        }

        if (m_oldValue[0] is int oldRow && oldRow == row
            && m_oldValue[1] is int oldCol && oldCol == col)
        {
            return m_oldValue[2];
        }

        return null;
    }

    /// <summary>Checks whether the current row needs to be saved.</summary>
    /// <param name="onlyRealChange">If true, the value of a field was actually changed.</param>
    /// <returns>True if it needs to be saved.</returns>
    public bool NeedSave(bool onlyRealChange) => NeedSave(m_rowChanged, onlyRealChange);

    /// <summary>Checks whether the row needs to be saved.</summary>
    /// <returns>True if it needs to be saved.</returns>
    public bool NeedSave() => NeedSave(m_rowChanged, false);

    /// <summary>Checks whether a row needs to be saved.</summary>
    /// <param name="newRow">Row to check.</param>
    /// <returns>True if it needs to be saved.</returns>
    public bool NeedSave(int newRow) => NeedSave(newRow, false);

    /// <summary>Checks whether a row needs to be saved.</summary>
    /// <param name="newRow">Row to check.</param>
    /// <param name="onlyRealChange">If true, the value of a field was actually changed.</param>
    /// <returns>True if it needs to be saved.</returns>
    public bool NeedSave(int newRow, bool onlyRealChange)
    {
        Log.Fine("Row=" + newRow + ", Changed=" + m_rowChanged + "/" + m_changed); // m_rowChanged set in SetValueAt
        // Nothing done.
        if (!m_changed && m_rowChanged == -1)
        {
            return false;
        }

        // E.g. new unchanged records.
        if (m_changed && m_rowChanged == -1 && onlyRealChange)
        {
            return false;
        }

        // Same row.
        if (newRow == m_rowChanged)
        {
            return false;
        }

        return true;
    }

    /// <summary>Checks whether a row needs to be saved and saves it.</summary>
    /// <param name="newRow">Row.</param>
    /// <param name="manualCmd">Manual command to save.</param>
    /// <returns>True if it did not need to be saved or was saved successfully.</returns>
    public bool DataSave(int newRow, bool manualCmd)
    {
        Log.Fine("Row=" + newRow + ", Changed=" + m_rowChanged + "/" + m_changed); // m_rowChanged set in SetValueAt
        // Nothing done.
        if (!m_changed && m_rowChanged == -1)
        {
            return true;
        }

        // Same row, do not save yet.
        if (newRow == m_rowChanged)
        {
            return true;
        }

        return DataSave(manualCmd) == SAVE_OK;
    }

    /// <summary>Saves unconditionally.</summary>
    /// <param name="manualCmd">If true, no vetoable change is fired for the save confirmation.</param>
    /// <returns>OK or error condition.</returns>
    public char DataSave(bool manualCmd)
    {
        // Cannot save.
        if (!m_open)
        {
            Log.Warning("Error - Open=" + m_open);
            return SAVE_ERROR;
        }

        // No need - not changed - row not positioned - no value changed.
        if (m_rowChanged == -1)
        {
            Log.Config("NoNeed - Changed=" + m_changed + ", Row=" + m_rowChanged);
            if (!manualCmd)
            {
                return SAVE_OK;
            }
        }

        // Value not changed.
        if (m_rowData is null)
        {
            // Reset the out-of-sync variable.
            m_rowChanged = -1;
            Log.Fine("No Changes");
            return SAVE_ERROR;
        }

        if (m_readOnly)
        {
            // If Processed - not editable (Find always editable) -> ok for changing payment terms, etc.
            Log.Warning("IsReadOnly - ignored");
            DataIgnore();
            return SAVE_ACCESS;
        }

        // Row not positioned - no value changed.
        if (m_rowChanged == -1)
        {
            if (m_newRow != -1) // new row and nothing changed - might be OK
            {
                m_rowChanged = m_newRow;
            }
            else
            {
                FireDataStatusEEvent("SaveErrorNoChange", "", true);
                return SAVE_ERROR;
            }
        }

        // Can we change?
        var co = GetClientOrg(m_rowChanged);
        var adClientId = co[0];
        var adOrgId = co[1];
        if (!MRole.GetDefault(m_ctx, false).CanUpdate(adClientId, adOrgId, m_AD_Table_ID, 0, true))
        {
            FireDataStatusEEvent(CLogger.RetrieveError());
            DataIgnore();
            return SAVE_ACCESS;
        }

        Log.Info("Row=" + m_rowChanged);

        // Inform about the data save action, if not manually initiated.
        try
        {
            if (!manualCmd)
            {
                FireVetoableChange(new PropertyChangeEvent(this, PROPERTY, -1, m_rowChanged));
            }
        }
        catch (PropertyVetoException pve)
        {
            Log.Warning(pve.Message);
            // [ 2696732 ] the save-changes dialog's cancel button should not reset the status.
            return SAVE_ABORT;
        }

        // Get the updated row data.
        var rowData = GetDataAtRow(m_rowChanged)!;

        // CarlosRuiz - globalqss - fix [1722226] - Usability - Record_ID = 0 on 9 tables cannot be modified.
        var specialZeroUpdate = false;
        if (!m_inserting // not inserting, updating a record
            && manualCmd // in a manual way (pushing the save button)
            && Env.GetAD_User_ID(m_ctx) is 0 or 100 // just allowed to System or SuperUser (hardcoded)
            && GetKeyID(m_rowChanged) == 0) // the record being changed has ID = 0
        {
            var tablename = GetTableName(); // just the allowed tables (hardcoded)
            if (tablename is "AD_Org" or "AD_ReportView" or "AD_Role" or "AD_System" or "AD_User" or "C_DocType"
                or "GL_Category" or "M_AttributeSet" or "M_AttributeSetInstance")
            {
                specialZeroUpdate = true;
            }
        }

        // Check mandatory.
        var missingColumns = GetMandatory(rowData);
        if (missingColumns.Length != 0)
        {
            FireDataStatusEEvent("FillMandatory", missingColumns + "\n", true);
            return SAVE_MANDATORY;
        }

        // Update row.
        var recordId = 0;
        if (!m_inserting)
        {
            recordId = GetKeyID(m_rowChanged);
        }

        try
        {
            // FR [ 392 ]: translation tables have no model.
            if (!specialZeroUpdate)
            {
                return DataSavePO(recordId);
            }
        }
        catch (Exception e)
        {
            FireDataStatusEEvent("SaveErrorNoChange", e.Message, true);

            if (e is TypeLoadException)
            {
                Log.Warning(m_tableName + " - " + e.Message);
            }
            else
            {
                Log.Log(LogLevel.Severe, "Persistency Issue - " + m_tableName + ": " + e.Message, e);
                return SAVE_ERROR;
            }
        }

        // Manual update of the row (i.e. not via the PO class).
        Log.Info("NonPO");

        var error = false;
        LobReset();

        var isInfo = "";
        const string ERROR = "ERROR: ";
        const string INFO = "Info: ";

        // Update SQL with a specific where clause.
        var select = new StringBuilder("SELECT ");
        for (int i = 0, addedColumns = 0; i < m_fields.Count; i++)
        {
            var field = m_fields[i];
            if (m_inserting && field.IsVirtualColumn())
            {
                continue;
            }

            // Add "," if it is not the first added column - teo_sarca [ 1735618 ].
            if (addedColumns++ > 0)
            {
                select.Append(',');
            }

            select.Append(field.GetColumnSQL(true)); // ColumnName or Virtual Column
        }

        select.Append(" FROM ").Append(m_tableName);
        var singleRowWHERE = new StringBuilder();
        var multiRowWHERE = new StringBuilder();
        // Create the SQL and the row where clause.
        if (m_inserting)
        {
            select.Append(" WHERE 1=2");
        }
        else // FOR UPDATE causes ORA-01002 fetch out of sequence
        {
            select.Append(" WHERE ").Append(GetWhereClause(rowData));
        }

        try
        {
            using var pstmt = DB.PrepareStatement(select.ToString());
            using var rs = pstmt.ExecuteReader();
            // Only one row.
            if (!(m_inserting || rs.Read()))
            {
                FireDataStatusEEvent("SaveErrorRowNotFound", "", true);
                DataRefresh(m_rowChanged);
                return SAVE_ERROR;
            }

            object?[]? rowDataDB = null;
            // Java derives manualUpdate from ResultSet.getConcurrency(); ADO.NET has no updatable result set, so the
            // manual (dynamic SQL) path is unconditional.
            const bool manualUpdate = true;
            // Manual update as well when migration scripts are logged - teo_sarca BF [ 1901192 ].
            if (manualUpdate)
            {
                CreateUpdateSqlReset();
            }

            if (m_inserting)
            {
                Log.Fine("Prepare inserting ... manual");
            }
            else
            {
                Log.Fine("Prepare updating ... manual=" + manualUpdate);
                // Get the current data in the database.
                rowDataDB = ReadData(rs);
            }

            // Data:
            //   m_rowData = original data
            //   rowData   = updated data
            //   rowDataDB = current data in the database
            // 1) Difference between original and updated data? N: next
            // 2) Difference between original and current data? Y: do not update
            // 3) Update current data
            // 4) Refresh to get the last data (changed by a trigger, ...)

            // Constants for Created/Updated(By).
            var now = DateTime.Now;
            var user = Env.GetContextAsInt(m_ctx, "#AD_User_ID");

            // For every column.
            var size = m_fields.Count;
            for (var col = 0; col < size; col++)
            {
                var field = m_fields[col];
                if (field.IsVirtualColumn())
                {
                    continue;
                }

                var columnName = field.GetColumnName() ?? "";

                // RowID, Virtual Column.
                if (field.GetDisplayType() == DisplayType.RowID)
                {
                    // ignore
                }

                // New key.
                else if (field.IsKey() && m_inserting)
                {
                    if (columnName.EndsWith("_ID", StringComparison.Ordinal)
                        || columnName.ToUpperInvariant().EndsWith("_ID", StringComparison.Ordinal))
                    {
                        var insertID = DB.GetNextID(m_ctx, m_tableName, null); // no trx
                        CreateUpdateSql(columnName, insertID.ToString(CultureInfo.InvariantCulture));
                        singleRowWHERE.Append(columnName).Append('=').Append(insertID);
                        //
                        isInfo = INFO + columnName + " -> " + insertID + " (Key)";
                    }
                    else // Key with String value
                    {
                        var str = rowData[col]!.ToString()!;
                        CreateUpdateSql(columnName, DB.To_String(str));
                        singleRowWHERE = new StringBuilder(); // overwrite
                        singleRowWHERE.Append(columnName).Append('=').Append(DB.To_String(str));
                        //
                        isInfo = INFO + columnName + " -> " + str + " (StringKey)";
                    }

                    Log.Fine(isInfo);
                } // New key

                // New DocumentNo.
                else if (columnName == "DocumentNo")
                {
                    var newDocNo = false;
                    var docNo = (string?)rowData[col];
                    // We need to have a document number.
                    if (string.IsNullOrEmpty(docNo))
                    {
                        newDocNo = true;
                    }
                    // Preliminary ID from CalloutSystem.
                    else if (docNo!.StartsWith('<') && docNo.EndsWith('>'))
                    {
                        newDocNo = true;
                    }

                    if (newDocNo || m_inserting)
                    {
                        string? insertDoc = null;
                        // Always overwrite when inserting with a mandatory DocType DocNo.
                        if (m_inserting)
                        {
                            insertDoc = GetDocumentNo(m_WindowNo, m_tableName, true); // only doc type - no trx
                        }

                        Log.Fine("DocumentNo entered=" + docNo + ", DocTypeInsert=" + insertDoc + ", newDocNo=" + newDocNo);
                        // Can we use the entered DocNo?
                        if (string.IsNullOrEmpty(insertDoc))
                        {
                            if (!newDocNo && !string.IsNullOrEmpty(docNo))
                            {
                                insertDoc = docNo;
                            }
                            else // get a number from the DocType or the table
                            {
                                insertDoc = GetDocumentNo(m_WindowNo, m_tableName, false); // no trx
                            }
                        }

                        // There might not be an automatic document number for this document.
                        if (string.IsNullOrEmpty(insertDoc))
                        {
                            // In case the DB function did not return a value.
                            if (!string.IsNullOrEmpty(docNo))
                            {
                                insertDoc = (string?)rowData[col];
                            }
                            else
                            {
                                error = true;
                                isInfo = ERROR + field.GetColumnName() + "= " + rowData[col] + " NO DocumentNo";
                                Log.Fine(isInfo);
                                break;
                            }
                        }

                        CreateUpdateSql(columnName, DB.To_String(insertDoc));
                        //
                        isInfo = INFO + columnName + " -> " + insertDoc + " (DocNo)";
                        Log.Fine(isInfo);
                    }
                } // New DocumentNo

                // New Value (key).
                else if (columnName == "Value" && m_inserting)
                {
                    var value = (string?)rowData[col];
                    // Get it from the sequence, if not entered.
                    if (string.IsNullOrEmpty(value))
                    {
                        value = GetDocumentNo(m_WindowNo, m_tableName, false);
                        // No value.
                        if (string.IsNullOrEmpty(value))
                        {
                            error = true;
                            isInfo = ERROR + field.GetColumnName() + "= " + rowData[col] + " No Value";
                            Log.Fine(isInfo);
                            break;
                        }
                    }

                    CreateUpdateSql(columnName, DB.To_String(value));
                    //
                    isInfo = INFO + columnName + " -> " + value + " (Value)";
                    Log.Fine(isInfo);
                } // New Value (key)

                // Updated - check the database.
                else if (columnName == "Updated")
                {
                    if (m_compareDB && !m_inserting && !Equals(m_rowData[col], rowDataDB![col])) // changed
                    {
                        error = true;
                        isInfo = ERROR + field.GetColumnName() + "= " + m_rowData[col]
                                 + " != DB: " + rowDataDB![col];
                        Log.Fine(isInfo);
                        break;
                    }

                    CreateUpdateSql(columnName, DB.To_Date(now, false));
                    //
                    isInfo = INFO + "Updated/By -> " + now + " - " + user;
                    Log.Fine(isInfo);
                } // Updated

                // UpdatedBy - update.
                else if (columnName == "UpdatedBy")
                {
                    CreateUpdateSql(columnName, user.ToString(CultureInfo.InvariantCulture));
                } // UpdatedBy

                // Created.
                else if (m_inserting && columnName == "Created")
                {
                    CreateUpdateSql(columnName, DB.To_Date(now, false));
                } // Created

                // CreatedBy.
                else if (m_inserting && columnName == "CreatedBy")
                {
                    CreateUpdateSql(columnName, user.ToString(CultureInfo.InvariantCulture));
                } // CreatedBy

                // Nothing changed and null.
                else if (m_rowData[col] is null && rowData[col] is null)
                {
                    if (m_inserting)
                    {
                        CreateUpdateSql(columnName, "NULL");
                        isInfo = INFO + columnName + "= NULL";
                        Log.Fine(isInfo);
                    }
                }

                // *** Data changed ***
                else if (m_inserting
                         || (m_rowData[col] is null && rowData[col] is not null)
                         || (m_rowData[col] is not null && rowData[col] is null)
                         || !Equals(m_rowData[col], rowData[col])) // changed
                {
                    // Original == DB.
                    if (m_inserting || !m_compareDB
                        || (m_rowData[col] is null && rowDataDB![col] is null)
                        || (m_rowData[col] is not null && m_rowData[col]!.Equals(rowDataDB![col])))
                    {
                        if (CLogMgt.IsLevelFinest())
                        {
                            Log.Fine(columnName + "=" + rowData[col]
                                     + " " + (rowData[col] is null ? "" : rowData[col]!.GetType().FullName));
                        }

                        var encrypted = field.IsEncryptedColumn();
                        //
                        var type = "String";
                        if (rowData[col] is null)
                        {
                            CreateUpdateSql(columnName, "NULL");
                        }

                        // ID - int.
                        else if (DisplayType.IsID(field.GetDisplayType())
                                 || field.GetDisplayType() == DisplayType.Integer)
                        {
                            try
                            {
                                var dd = rowData[col]!;
                                int iii;
                                if (dd is int value)
                                {
                                    iii = value;
                                }
                                else
                                {
                                    iii = Convert.ToInt32(dd.ToString(), CultureInfo.InvariantCulture);
                                }

                                if (encrypted)
                                {
                                    iii = (int)Encrypt(iii)!;
                                }

                                CreateUpdateSql(columnName, iii.ToString(CultureInfo.InvariantCulture));
                            }
                            catch (Exception) // could also be a String (AD_Language, AD_Message)
                            {
                                CreateUpdateSql(columnName, DB.To_String(rowData[col]!.ToString()));
                            }

                            type = "Int";
                        }

                        // Numeric - BigDecimal.
                        else if (DisplayType.IsNumeric(field.GetDisplayType()))
                        {
                            var bd = (decimal)rowData[col]!;
                            if (encrypted)
                            {
                                bd = (decimal)Encrypt(bd)!;
                            }

                            CreateUpdateSql(columnName, bd.ToString(CultureInfo.InvariantCulture));
                            type = "Number";
                        }

                        // Date - Timestamp.
                        else if (DisplayType.IsDate(field.GetDisplayType()))
                        {
                            var ts = (DateTime)rowData[col]!;
                            if (encrypted)
                            {
                                ts = (DateTime)Encrypt(ts)!;
                            }

                            CreateUpdateSql(columnName, DB.To_Date(ts, false));
                            type = "Date";
                        }

                        // LOB.
                        else if (field.GetDisplayType() == DisplayType.TextLong)
                        {
                            var lob = new PO_LOB(GetTableName(), columnName,
                                null!, field.GetDisplayType(), rowData[col]);
                            LobAdd(lob);
                            type = "CLOB";
                        }

                        // Boolean.
                        else if (field.GetDisplayType() == DisplayType.YesNo)
                        {
                            string yn;
                            if (rowData[col] is bool bb)
                            {
                                yn = bb ? "Y" : "N";
                            }
                            else
                            {
                                yn = "Y".Equals(rowData[col]) ? "Y" : "N";
                            }

                            // Java casts yn to String here (a no-op); omitted.
                            CreateUpdateSql(columnName, DB.To_String(yn));
                        }

                        // String and others.
                        else
                        {
                            var str = rowData[col]!.ToString()!;
                            if (encrypted)
                            {
                                str = (string)Encrypt(str)!;
                            }

                            CreateUpdateSql(columnName, DB.To_String(str));
                        }

                        //
                        isInfo = INFO + columnName + "= " + m_rowData[col]
                                 + " -> " + rowData[col] + " (" + type + ")";
                        if (encrypted)
                        {
                            isInfo += " encrypted";
                        }

                        Log.Fine(isInfo);
                    }

                    // Original != DB.
                    else
                    {
                        error = true;
                        isInfo = ERROR + field.GetColumnName() + "= " + m_rowData[col]
                                 + " != DB: " + rowDataDB![col] + " -> " + rowData[col];
                        Log.Fine(isInfo);
                    }
                } // Data changed

                // Single key - retrieval SQL.
                if (field.IsKey() && !m_inserting)
                {
                    if (rowData[col] is null)
                    {
                        throw new InvalidOperationException("Key is NULL - " + columnName);
                    }

                    if (columnName.EndsWith("_ID", StringComparison.Ordinal))
                    {
                        singleRowWHERE.Append(columnName).Append('=').Append(rowData[col]);
                    }
                    else
                    {
                        singleRowWHERE = new StringBuilder(); // overwrite
                        singleRowWHERE.Append(columnName).Append('=')
                            .Append(DB.To_String(rowData[col]!.ToString()));
                    }
                }

                // Multi-key inserting - retrieval SQL.
                if (field.IsParentColumn())
                {
                    if (rowData[col] is null)
                    {
                        throw new InvalidOperationException("MultiKey Parent is NULL - " + columnName);
                    }

                    if (multiRowWHERE.Length != 0)
                    {
                        multiRowWHERE.Append(" AND ");
                    }

                    if (columnName.EndsWith("_ID", StringComparison.Ordinal))
                    {
                        multiRowWHERE.Append(columnName).Append('=').Append(rowData[col]);
                    }
                    else
                    {
                        multiRowWHERE.Append(columnName).Append('=')
                            .Append(DB.To_String(rowData[col]!.ToString()));
                    }
                }
            } // For every column

            if (error)
            {
                CreateUpdateSqlReset();
                FireDataStatusEEvent("SaveErrorDataChanged", "", true);
                DataRefresh(m_rowChanged);
                return SAVE_ERROR;
            }

            // Save to the database.
            var whereClause = singleRowWHERE.ToString();
            if (whereClause.Length == 0)
            {
                whereClause = multiRowWHERE.ToString();
            }

            if (m_inserting)
            {
                Log.Fine("Inserting ...");
                var sql = CreateUpdateSql(true, null);
                var no = DB.ExecuteUpdateEx(sql); // no trx
                if (no != 1)
                {
                    Log.Log(LogLevel.Severe, "Insert #=" + no + " - " + sql);
                }
            }
            else
            {
                Log.Fine("Updating ... " + whereClause);
                var sql = CreateUpdateSql(false, whereClause);
                var no = DB.ExecuteUpdateEx(sql); // no trx
                if (no != 1)
                {
                    Log.Log(LogLevel.Severe, "Update #=" + no + " - " + sql);
                }
            }

            Log.Fine("Committing ...");
            DB.Commit(true, null); // no trx
            //
            LobSave(whereClause);

            // Need to re-read the row to get ROWID, Key, DocumentNo, Trigger, virtual columns.
            Log.Fine("Reading ... " + whereClause);
            var refreshSQL = new StringBuilder(m_SQL_Select).Append(" WHERE ").Append(whereClause);
            using (var pstmtRefresh = DB.PrepareStatement(refreshSQL.ToString()))
            using (var rsRefresh = pstmtRefresh.ExecuteReader())
            {
                if (rsRefresh.Read())
                {
                    rowDataDB = ReadData(rsRefresh);
                    // Update the buffer.
                    SetDataAtRow(m_rowChanged, rowDataDB);
                    if (m_virtual)
                    {
                        var sort = m_sort[m_rowChanged];
                        var oldId = sort.index;
                        var newId = GetKeyID(m_rowChanged);
                        if (newId != oldId)
                        {
                            m_sort[m_rowChanged] = new MSort(newId, sort.data);
                            if (m_virtualBuffer.Remove(oldId, out var data))
                            {
                                m_virtualBuffer[newId] = data;
                            }
                        }
                    }

                    FireTableRowsUpdated(m_rowChanged, m_rowChanged);
                }
                else
                {
                    Log.Log(LogLevel.Severe, "Inserted row not found");
                }
            }
        }
        catch (Exception e)
        {
            var msg = "SaveError";
            if (DBException.IsUniqueContraintError(e)) // unique constraint
            {
                Log.Log(LogLevel.Severe, "Key Not Unique", e);
                msg = "SaveErrorNotUnique";
            }
            else
            {
                Log.Log(LogLevel.Severe, select.ToString(), e);
            }

            FireDataStatusEEvent(msg, e.Message, true);
            return SAVE_ERROR;
        }

        // Everything ok.
        m_rowData = null;
        m_changed = false;
        m_compareDB = true;
        m_rowChanged = -1;
        m_newRow = -1;
        m_inserting = false;
        FireDataStatusIEvent("Saved", "");
        //
        Log.Info("fini");
        return SAVE_OK;
    }

    /// <summary>Saves via PO.</summary>
    /// <param name="recordId">Record_ID.</param>
    /// <returns>SAVE_ERROR or SAVE_OK.</returns>
    private char DataSavePO(int recordId)
    {
        Log.Fine("ID=" + recordId);
        //
        var rowData = GetDataAtRow(m_rowChanged)!;
        //
        var table = MTable.Get(m_ctx, m_AD_Table_ID)!;
        PO? po;
        if (recordId != -1)
        {
            po = table.GetPO(recordId, null);
        }
        else // Multi-key
        {
            po = table.GetPO(GetWhereClause(rowData), null);
        }

        // No persistent object.
        if (po is null)
        {
            throw new TypeLoadException("No Persistent Object");
        }

        var size = m_fields.Count;
        for (var col = 0; col < size; col++)
        {
            var field = m_fields[col];
            if (field.IsVirtualColumn())
            {
                continue;
            }

            var columnName = field.GetColumnName() ?? "";
            var value = rowData[col];
            var oldValue = m_rowData![col];
            // RowID.
            if (field.GetDisplayType() == DisplayType.RowID)
            {
                // ignore
            }

            // Nothing changed and null.
            else if (oldValue is null && value is null)
            {
                // ignore
            }

            // *** Data changed ***
            else if (m_inserting || IsValueChanged(oldValue, value))
            {
                // Check existence.
                var poIndex = po.GetColumnIndex(columnName);
                if (poIndex < 0)
                {
                    // Custom fields not in the PO.
                    po.Set_CustomColumn(columnName, value);
                    continue;
                }

                var dbValue = po.Get_Value(poIndex);
                if (m_inserting
                    || !m_compareDB

                    // Original == DB.
                    || (oldValue is null && dbValue is null)
                    || (oldValue is not null && oldValue.Equals(dbValue))
                    // #1944 special case: the field is boolean and not initialized, false equals null.
                    || (oldValue is bool oldBool && !oldBool && dbValue is null)

                    // Target == DB (already changed by a trigger).
                    || (value is null && dbValue is null)
                    || (value is not null && value.Equals(dbValue))
                    // #1944 special case: the field is boolean and not initialized, false equals null.
                    || (value is bool newBool && !newBool && dbValue is null)

                    // GridTable.dataSave(boolean) has a bug when comparing new, old and DB value.
                    || (oldValue is byte[] oldBytes && dbValue is byte[] dbBytes
                        && oldValue.GetType() == typeof(byte[]) && dbValue.GetType() == typeof(byte[])
                        && oldBytes.SequenceEqual(dbBytes))
                    || (value is byte[] && dbValue is byte[] && oldValue is byte[] oldBytes2
                        && value.GetType() == typeof(byte[]) && dbValue.GetType() == typeof(byte[])
                        && oldBytes2.SequenceEqual((byte[])dbValue)))
                {
                    // Java's set_ValueNoCheck is protected in the port; Set_ValueOfColumnReturningBoolean is its
                    // public equivalent (same semantics: no updateable check, returns success).
                    if (!po.Set_ValueOfColumnReturningBoolean(columnName, value))
                    {
                        var error = CLogger.RetrieveError();
                        if (error is not null)
                        {
                            FireDataStatusEEvent(error.Value, field.GetHeader() + " - " + error.Name, true);
                        }
                        else
                        {
                            FireDataStatusEEvent(Msg.ParseTranslation(po.GetCtx(), "@Value@ @NotValid@ "),
                                field.GetHeader(), true);
                        }

                        return SAVE_ERROR;
                    }
                }

                // Original != DB.
                else
                {
                    var msg = columnName
                              + "= " + oldValue
                              + (oldValue is null ? "" : "(" + oldValue.GetType().FullName + ")")
                              + " != DB: " + dbValue
                              + (dbValue is null ? "" : "(" + dbValue.GetType().FullName + ")")
                              + " -> New: " + value
                              + (value is null ? "" : "(" + value.GetType().FullName + ")");
                    FireDataStatusEEvent("SaveErrorDataChanged", msg, true);
                    DataRefresh(m_rowChanged);
                    return SAVE_ERROR;
                }
            } // Data changed
        } // For every column

        if (!po.Save())
        {
            var msg = "SaveError";
            var info = "";
            var ppE = CLogger.RetrieveError();
            if (ppE is not null)
            {
                msg = ppE.Value;
                info = ppE.Name;
                // Unique constraint.
                var lastException = CLogger.RetrieveException();
                if (lastException is not null && DBException.IsUniqueContraintError(lastException))
                {
                    msg = "SaveErrorNotUnique";
                }
            }

            FireDataStatusEEvent(msg, info, true);
            return SAVE_ERROR;
        }

        if (m_virtual && po.GetID() > 0)
        {
            // Update the ID.
            var sort = m_sort[m_rowChanged];
            var oldid = sort.index;
            if (oldid != po.GetID())
            {
                m_sort[m_rowChanged] = new MSort(po.GetID(), sort.data);
                if (m_virtualBuffer.Remove(oldid, out var data))
                {
                    data[m_indexKeyColumn] = m_sort[m_rowChanged].index;
                    m_virtualBuffer[m_sort[m_rowChanged].index] = data;
                }
            }
        }

        // Refresh - update the buffer.
        var whereClause = po.Get_WhereClause(true);
        Log.Fine("Reading ... " + whereClause);
        var refreshSQL = new StringBuilder(m_SQL_Select).Append(" WHERE ").Append(whereClause);
        try
        {
            using var pstmt = DB.PrepareStatement(refreshSQL.ToString());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                var rowDataDB = ReadData(rs);
                // Update the buffer.
                SetDataAtRow(m_rowChanged, rowDataDB);
                FireTableRowsUpdated(m_rowChanged, m_rowChanged);
            }
        }
        catch (Exception e)
        {
            var msg = "SaveError";
            Log.Log(LogLevel.Severe, refreshSQL.ToString(), e);
            FireDataStatusEEvent(msg, e.Message, true);
            return SAVE_ERROR;
        }

        // Everything ok.
        m_rowData = null;
        m_changed = false;
        m_compareDB = true;
        m_rowChanged = -1;
        m_newRow = -1;
        m_inserting = false;
        //
        var pp = CLogger.RetrieveWarning();
        if (pp is not null)
        {
            var msg = pp.Value;
            var info = pp.Name;
            FireDataStatusEEvent(msg, info, false);
        }
        else
        {
            pp = CLogger.RetrieveInfo();
            var msg = "Saved";
            var info = "";
            if (pp is not null)
            {
                msg = pp.Value;
                info = pp.Name;
            }

            FireDataStatusIEvent(msg, info);
        }

        //
        Log.Config("fini");
        return SAVE_OK;
    }

    /// <summary>Returns the record where clause from the data (single key or multi-parent).</summary>
    /// <param name="rowData">Data.</param>
    /// <returns>Where clause or <see langword="null"/>.</returns>
    private string? GetWhereClause(object?[] rowData)
    {
        var size = m_fields.Count;
        StringBuilder? singleRowWHERE = null;
        StringBuilder? multiRowWHERE = null;
        for (var col = 0; col < size; col++)
        {
            var field = m_fields[col];
            if (field.IsKey())
            {
                var columnName = field.GetColumnName() ?? "";
                var value = rowData[col];
                if (value is null)
                {
                    Log.Log(LogLevel.Warning, "PK data is null - " + columnName);
                    return null;
                }

                if (columnName.EndsWith("_ID", StringComparison.Ordinal))
                {
                    singleRowWHERE = new StringBuilder(columnName).Append('=').Append(value);
                }
                else
                {
                    singleRowWHERE = new StringBuilder(columnName)
                        .Append('=').Append(DB.To_String(value.ToString()));
                }
            }
            else if (field.IsParentColumn())
            {
                var columnName = field.GetColumnName() ?? "";
                var value = rowData[col];
                if (value is null)
                {
                    Log.Log(LogLevel.Info, "FK data is null - " + columnName);
                    continue;
                }

                if (multiRowWHERE is null)
                {
                    multiRowWHERE = new StringBuilder();
                }
                else
                {
                    multiRowWHERE.Append(" AND ");
                }

                if (columnName.EndsWith("_ID", StringComparison.Ordinal))
                {
                    multiRowWHERE.Append(columnName).Append('=').Append(value);
                }
                else
                {
                    multiRowWHERE.Append(columnName).Append('=').Append(DB.To_String(value.ToString()));
                }
            }
        } // For all columns

        if (singleRowWHERE is not null)
        {
            return singleRowWHERE.ToString();
        }

        if (multiRowWHERE is not null)
        {
            return multiRowWHERE.ToString();
        }

        Log.Log(LogLevel.Warning, "No key Found");
        return null;
    }

    private List<string> m_createSqlColumn = [];

    private List<string> m_createSqlValue = [];

    /// <summary>Prepares the dynamic SQL creation.</summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="value">Value.</param>
    private void CreateUpdateSql(string columnName, string value)
    {
        m_createSqlColumn.Add(columnName);
        m_createSqlValue.Add(value);
        Log.Finest("#" + m_createSqlColumn.Count + " - " + columnName + "=" + value);
    }

    /// <summary>Creates the INSERT/UPDATE SQL.</summary>
    /// <param name="insert">True if insert - update otherwise.</param>
    /// <param name="whereClause">Where clause for the update.</param>
    /// <returns>The SQL statement.</returns>
    private string CreateUpdateSql(bool insert, string? whereClause)
    {
        var sb = new StringBuilder();
        if (insert)
        {
            sb.Append("INSERT INTO ").Append(m_tableName).Append(" (");
            for (var i = 0; i < m_createSqlColumn.Count; i++)
            {
                if (i != 0)
                {
                    sb.Append(',');
                }

                sb.Append(m_createSqlColumn[i]);
            }

            sb.Append(") VALUES ( ");
            for (var i = 0; i < m_createSqlValue.Count; i++)
            {
                if (i != 0)
                {
                    sb.Append(',');
                }

                sb.Append(m_createSqlValue[i]);
            }

            sb.Append(')');
        }
        else
        {
            sb.Append("UPDATE ").Append(m_tableName).Append(" SET ");
            for (var i = 0; i < m_createSqlColumn.Count; i++)
            {
                if (i != 0)
                {
                    sb.Append(',');
                }

                sb.Append(m_createSqlColumn[i]).Append('=').Append(m_createSqlValue[i]);
            }

            sb.Append(" WHERE ").Append(whereClause);
        }

        Log.Fine(sb.ToString());
        // Reset.
        CreateUpdateSqlReset();
        return sb.ToString();
    }

    /// <summary>Resets the update data.</summary>
    private void CreateUpdateSqlReset()
    {
        m_createSqlColumn = [];
        m_createSqlValue = [];
    }

    /// <summary>Returns the mandatory columns that are empty.</summary>
    /// <param name="rowData">Row data.</param>
    /// <returns>String with the missing column headers/labels.</returns>
    private string GetMandatory(object?[] rowData)
    {
        // See also => ProcessParameter.saveParameter.
        var sb = new StringBuilder();

        // Check all columns.
        var size = m_fields.Count;
        for (var i = 0; i < size; i++)
        {
            var field = m_fields[i];
            if (field.IsMandatory(true)) // check the context
            {
                if (rowData[i] is null || rowData[i]!.ToString()!.Length == 0)
                {
                    field.SetInserting(true); // set editable, otherwise deadlock
                    field.SetError(true);
                    if (sb.Length > 0)
                    {
                        sb.Append(", ");
                    }

                    sb.Append(field.GetHeader());
                }
                else
                {
                    field.SetError(false);
                }
            }
        }

        if (sb.Length == 0)
        {
            return "";
        }

        return sb.ToString();
    }

    /// <summary>LOB information.</summary>
    private List<PO_LOB>? m_lobInfo;

    /// <summary>Resets the LOB information.</summary>
    private void LobReset() => m_lobInfo = null;

    /// <summary>Prepares a LOB save.</summary>
    /// <param name="lob">Value.</param>
    private void LobAdd(PO_LOB lob)
    {
        Log.Fine("LOB=" + lob);
        m_lobInfo ??= [];
        m_lobInfo.Add(lob);
    }

    /// <summary>Saves the LOBs.</summary>
    /// <param name="whereClause">Where clause.</param>
    private void LobSave(string whereClause)
    {
        if (m_lobInfo is null)
        {
            return;
        }

        for (var i = 0; i < m_lobInfo.Count; i++)
        {
            m_lobInfo[i].Save(whereClause, null); // no trx
        }

        LobReset();
    }
}

/// <summary>
/// Row life-cycle, data-status plumbing and context-helper half of <c>org.compiere.model.GridTable</c>.
/// </summary>
/// <remarks>
/// See <see cref="GridTable"/> for the Swing/event and data-access substitutions. This part covers Java lines
/// 2356–3854: LOB reset is in Part B, so here are <c>dataNew</c>, <c>dataDelete</c>, <c>dataIgnore</c>,
/// <c>dataRefresh</c>, <c>dataRefreshAll</c>, <c>dataRequery</c>, the editable checks, <c>readData</c>,
/// encryption, the data-status/vetoable listener plumbing, <c>toString</c>, the asynchronous <c>Loader</c>,
/// <c>setFieldVFormat</c>, <c>hasChanged</c>, <c>getParentTabNo</c>, the value-comparison helpers, and the private
/// substitutes for the unported <c>Env</c> context overloads and <c>DB.getDocumentNo</c>.
/// </remarks>
public partial class GridTable
{
    /// <summary>Creates a new record after the current row.</summary>
    /// <param name="currentRow">Row.</param>
    /// <param name="copyCurrent">Copy the current row.</param>
    /// <returns>True if successful.</returns>
    public bool DataNew(int currentRow, bool copyCurrent)
    {
        Log.Info("Current=" + currentRow + ", Copy=" + copyCurrent);
        // Read only.
        if (m_readOnly)
        {
            FireDataStatusEEvent("AccessCannotInsert", "", true);
            return false;
        }

        // @todo No TableLevel - see Java.
        // See if we need to save.
        DataSave(-2, false);

        m_inserting = true;

        // Set up the buffer first so that the event is handled properly; create default data.
        var size = m_fields.Count;
        m_rowData = new object?[size]; // "original" data
        var rowData = new object?[size];

        m_changed = true;
        m_compareDB = true;
        m_newRow = currentRow + 1;
        // If there is no record, the current row could be 0 (and not -1).
        if (m_sort.Count < m_newRow)
        {
            m_newRow = m_sort.Count;
        }

        // Add data at the end of the buffer.
        var newSort = m_virtual
            ? new MSort(NEW_ROW_ID, null)
            : new MSort(m_sort.Count, null); // index
        if (m_virtual)
        {
            m_virtualBuffer[NEW_ROW_ID] = rowData;
        }
        else
        {
            m_buffer.Add(rowData);
        }

        // Add the sort pointer.
        m_sort.Insert(m_newRow, newSort);
        m_rowCount++;

        // Fill data.
        if (copyCurrent)
        {
            var origData = GetDataAtRow(currentRow)!;
            for (var i = 0; i < size; i++)
            {
                var field = m_fields[i];
                var columnName = field.GetColumnName() ?? "";
                if (field.IsVirtualColumn())
                {
                    // ignore
                }
                else if (field.IsKey()
                         // FR [ 9223372036854775807 ]
                         || IsReservedColumnName(columnName)
                         // Bug [ 1807947 ]
                         || field.IsReadOnly()
                         || !field.IsAllowCopy())
                {
                    rowData[i] = field.GetDefault();
                    field.SetValue(rowData[i], m_inserting);
                }
                else
                {
                    rowData[i] = origData[i];
                }
            }
        }
        else // new
        {
            for (var i = 0; i < size; i++)
            {
                var field = m_fields[i];
                rowData[i] = field.GetDefault();
                field.SetValue(rowData[i], m_inserting);
            }
        }

        var o = new object?[rowData.Length];
        Array.Copy(rowData, o, rowData.Length);
        rowChangedData[m_newRow] = o;
        if (!RowChanged.Contains(m_newRow))
        {
            RowChanged.Add(m_newRow);
        }

        m_rowChanged = -1; // only changed in SetValueAt

        // Inform.
        Log.Fine("Current=" + currentRow + ", New=" + m_newRow);
        FireTableRowsInserted(m_newRow, m_newRow);
        FireDataStatusIEvent(copyCurrent ? "UpdateCopied" : "Inserted", "");
        Log.Fine("Current=" + currentRow + ", New=" + m_newRow + " - complete");
        return true;
    }

    /// <summary>Deletes a row.</summary>
    /// <param name="row">Row.</param>
    /// <returns>True if successful.</returns>
    public bool DataDelete(int row)
    {
        Log.Info("Row=" + row);
        if (row < 0)
        {
            return false;
        }

        // Tab read-only.
        if (m_readOnly)
        {
            FireDataStatusEEvent("AccessCannotDelete", "", true); // privileges
            return false;
        }

        // Is this record deletable?
        if (!m_deleteable)
        {
            FireDataStatusEEvent("AccessNotDeleteable", "", true); // audit
            return false;
        }

        // Processed column and not an import table.
        if (m_indexProcessedColumn > 0 && !m_tableName.StartsWith("I_", StringComparison.Ordinal))
        {
            var processed = GetValueAt(row, m_indexProcessedColumn) as bool?;
            if (processed == true)
            {
                FireDataStatusEEvent("CannotDeleteTrx", "", true);
                return false;
            }
        }

        // @todo check Access - see Java.
        var sort = m_sort[row];
        var rowData = GetDataAtRow(row)!;
        //
        var table = MTable.Get(m_ctx, m_AD_Table_ID)!;
        PO? po;
        var recordId = GetKeyID(m_rowChanged);
        if (recordId != -1)
        {
            po = table.GetPO(recordId, null);
        }
        else // Multi-key
        {
            po = table.GetPO(GetWhereClause(rowData), null);
        }

        // Delete via PO.
        if (po is not null)
        {
            var ok = false;
            try
            {
                ok = po.Delete(false);
            }
            catch (Exception t)
            {
                Log.Log(LogLevel.Severe, "Delete", t);
            }

            if (!ok)
            {
                var vp = CLogger.RetrieveError();
                if (vp is not null)
                {
                    FireDataStatusEEvent(vp);
                }
                else
                {
                    FireDataStatusEEvent("DeleteError", "", true);
                }

                return false;
            }
        }
        else // Delete via SQL
        {
            var sql = new StringBuilder("DELETE ");
            sql.Append(m_tableName).Append(" WHERE ").Append(GetWhereClause(rowData));
            var no = 0;
            try
            {
                using var pstmt = DB.PrepareStatement(sql.ToString());
                no = pstmt.ExecuteUpdate();
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql.ToString(), e);
                var msg = "DeleteError";
                if (DBException.IsChildRecordFoundError(e))
                {
                    msg = "DeleteErrorDependent";
                }

                FireDataStatusEEvent(msg, e.Message, true);
                return false;
            }

            // Check the result.
            if (no != 1)
            {
                Log.Log(LogLevel.Severe, "Number of deleted rows = " + no);
                return false;
            }
        }

        // Get the sort pointer.
        if (m_virtual)
        {
            m_virtualBuffer.Remove(sort.index);
        }
        else
        {
            // Delete the row in the buffer; all rows below shift up.
            m_buffer.RemoveAt(sort.index);
        }

        m_rowCount--;

        // Delete the row in the sort list.
        m_sort.RemoveAt(row);
        if (!m_virtual)
        {
            // Correct the pointer in the sort list.
            for (var i = 0; i < m_sort.Count; i++)
            {
                var ptr = m_sort[i];
                if (ptr.index > sort.index)
                {
                    m_sort[i] = new MSort(ptr.index - 1, ptr.data); // move up
                }
            }
        }

        if (RowChanged.Contains(row))
        {
            rowChangedData.Remove(row);
            // RowChanged.Remove(row) would pass the element index instead of the key - jobriant; therefore by index.
            for (var i = 0; i < RowChanged.Count; i++)
            {
                if (RowChanged[i] == row)
                {
                    RowChanged.RemoveAt(i);
                    break;
                }
            }
        }

        // Inform.
        m_changed = false;
        m_rowChanged = -1;
        FireTableRowsDeleted(row, row);
        FireDataStatusIEvent("Deleted", "");
        Log.Fine("Row=" + row + " complete");
        return true;
    }

    /// <summary>Ignores the changes.</summary>
    public void DataIgnore()
    {
        if (!m_inserting && !m_changed && m_rowChanged < 0)
        {
            Log.Fine("Nothing to ignore");
            return;
        }

        Log.Info("Inserting=" + m_inserting);

        // Inserting - delete the new row.
        if (m_inserting)
        {
            // Get the sort pointer.
            var sort = m_sort[m_newRow];
            if (m_virtual)
            {
                m_virtualBuffer.Remove(NEW_ROW_ID);
            }
            else
            {
                // Delete the row in the buffer; all rows below shift up.
                m_buffer.RemoveAt(sort.index);
            }

            m_rowCount--;
            // Delete the row in the sort list; it points to the last column, so no adjustment is needed.
            m_sort.RemoveAt(m_newRow);
            //
            m_changed = false;
            m_rowData = null;

            // Java keeps this block although m_inserting is still true here (dead code); ported as is.
            if (!m_inserting && RowChanged.Count > 0)
            {
                for (var i = 0; i < RowChanged.Count; i++)
                {
                    if (rowChangedData.TryGetValue(RowChanged[i], out var data))
                    {
                        SetDataAtRow(RowChanged[i], data);
                    }
                }
            }

            rowChangedData.Clear();
            RowChanged.Clear();

            m_rowChanged = -1;
            m_inserting = false;

            // Inform.
            FireTableRowsDeleted(m_newRow, m_newRow);
        }
        else
        {
            // Update the buffer.
            if (m_rowData is not null)
            {
                SetDataAtRow(m_rowChanged, m_rowData);
            }

            m_changed = false;
            m_rowData = null;
            m_rowChanged = -1;
            m_inserting = false;
            // Inform - no fireTableRowsUpdated: it messes up the display (clearSelection).
        }

        m_newRow = -1;
        FireDataStatusIEvent("Ignored", "");
    }

    /// <summary>Refreshes a row, ignoring the changes.</summary>
    /// <param name="row">Row.</param>
    public void DataRefresh(int row) => DataRefresh(row, true);

    /// <summary>Refreshes a row, ignoring the changes.</summary>
    /// <param name="row">Row.</param>
    /// <param name="fireStatusEvent">Fire the data-status event.</param>
    public void DataRefresh(int row, bool fireStatusEvent)
    {
        Log.Info("Row=" + row);

        if (row < 0 || m_sort.Count == 0 || m_inserting)
        {
            return;
        }

        var rowData = GetDataAtRow(row)!;

        // Ignore the pending changes.
        DataIgnore();

        // Create the SQL.
        var where = GetWhereClause(rowData);
        if (string.IsNullOrEmpty(where))
        {
            where = "1=2";
        }

        var sql = m_SQL_Select + " WHERE " + where;
        object?[]? rowDataDB = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            // Only one row.
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                rowDataDB = ReadData(rs);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            FireTableRowsUpdated(row, row);
            FireDataStatusEEvent("RefreshError", sql, true);
            return;
        }

        // Update the buffer.
        SetDataAtRow(row, rowDataDB);
        // Info.
        m_rowData = null;
        m_changed = false;
        m_rowChanged = -1;
        m_inserting = false;
        FireTableRowsUpdated(row, row);
        if (fireStatusEvent)
        {
            FireDataStatusIEvent(DATA_REFRESH_MESSAGE, "");
        }
    }

    /// <summary>Refreshes all rows, ignoring the changes.</summary>
    public void DataRefreshAll() => DataRefreshAll(true, -1);

    /// <summary>Refreshes all rows, ignoring the changes.</summary>
    /// <param name="fireStatusEvent">Fire the data-status event.</param>
    /// <param name="rowToRetained">Row that must stay visible.</param>
    public void DataRefreshAll(bool fireStatusEvent, int rowToRetained)
    {
        Log.Info("");
        m_inserting = false; // should not happen
        DataIgnore();
        string? retainedWhere = null;
        if (rowToRetained >= 0)
        {
            retainedWhere = GetWhereClause(rowToRetained);
        }

        Close(false);

        if (retainedWhere is not null)
        {
            if (m_whereClause.Trim().Length > 0)
            {
                m_whereClause = "((" + m_whereClause + ") OR (" + retainedWhere + ")) ";
            }

            Open(m_maxRows);
        }
        else
        {
            Open(m_maxRows);
        }

        // Info.
        m_rowData = null;
        m_changed = false;
        m_rowChanged = -1;
        m_inserting = false;
        FireTableDataChanged();
        if (fireStatusEvent)
        {
            FireDataStatusIEvent(DATA_REFRESH_MESSAGE, "");
        }
    }

    /// <summary>Requeries with a new where clause.</summary>
    /// <param name="whereClause">SQL where clause.</param>
    /// <param name="onlyCurrentRows">Only current rows.</param>
    /// <param name="onlyCurrentDays">How many days back.</param>
    /// <returns>True if successful.</returns>
    public bool DataRequery(string? whereClause, bool onlyCurrentRows, int onlyCurrentDays)
    {
        Log.Info(whereClause + "; OnlyCurrent=" + onlyCurrentRows);
        Close(false);
        m_onlyCurrentDays = onlyCurrentDays;
        SetSelectWhereClause(whereClause, onlyCurrentRows, m_onlyCurrentDays);
        Open(m_maxRows);
        // Info.
        m_rowData = null;
        m_changed = false;
        m_rowChanged = -1;
        m_inserting = false;
        FireTableDataChanged();
        FireDataStatusIEvent(DATA_REFRESH_MESSAGE, "");
        return true;
    }

    /// <summary>Is the cell editable? Queried before checking the cell editor.</summary>
    /// <param name="row">The row index being queried.</param>
    /// <param name="col">The column index being queried.</param>
    /// <returns>True if editable.</returns>
    public bool IsCellEditable(int row, int col)
    {
        // Entire table not editable.
        if (m_readOnly)
        {
            return false;
        }

        // Key not editable.
        if (col == m_indexKeyColumn)
        {
            return false;
        }

        // @todo check link columns - see Java.
        // Check the column range (Java uses `&&`, kept as is).
        if (col < 0 && col >= m_fields.Count)
        {
            return false;
        }

        // IsActive column is always editable when no Processed column exists.
        if (col == m_indexActiveColumn && m_indexProcessedColumn == -1)
        {
            return true;
        }

        // Row.
        if (!IsRowEditable(row))
        {
            return false;
        }

        // Column.
        return m_fields[col].IsEditable(false);
    }

    /// <summary>Is the current row editable?</summary>
    /// <param name="row">Row.</param>
    /// <returns>True if editable.</returns>
    public bool IsRowEditable(int row)
    {
        // Entire table not editable or no row.
        if (m_readOnly || row < 0)
        {
            return false;
        }

        // If not active - not editable.
        if (m_indexActiveColumn > 0)
        {
            var value = GetValueAt(row, m_indexActiveColumn);
            if (value is bool active)
            {
                if (!active)
                {
                    return false;
                }
            }
            else if ("N".Equals(value))
            {
                return false;
            }
        }

        // If processed - not editable (Find is always editable).
        if (m_indexProcessedColumn > 0)
        {
            var processed = GetValueAt(row, m_indexProcessedColumn);
            if (processed is bool isProcessed)
            {
                if (isProcessed)
                {
                    return false;
                }
            }
            else if ("Y".Equals(processed))
            {
                return false;
            }
        }

        //
        var co = GetClientOrg(row);
        var adClientId = co[0];
        var adOrgId = co[1];
        var recordId = GetKeyID(row);
        return MRole.GetDefault(m_ctx, false).CanUpdate(adClientId, adOrgId, m_AD_Table_ID, recordId, false);
    }

    /// <summary>Returns the client and organization of a row.</summary>
    /// <param name="row">Row.</param>
    /// <returns>Array <c>[0] = Client</c>, <c>[1] = Org</c>; -1 means not defined/found.</returns>
    private int[] GetClientOrg(int row)
    {
        var adClientId = -1;
        if (m_indexClientColumn != -1)
        {
            var ii = GetValueAt(row, m_indexClientColumn);
            if (ii is int clientId)
            {
                adClientId = clientId;
            }
        }

        var adOrgId = 0;
        if (m_indexOrgColumn != -1)
        {
            var ii = GetValueAt(row, m_indexOrgColumn);
            if (ii is int orgId)
            {
                adOrgId = orgId;
            }
        }

        return [adClientId, adOrgId];
    }

    /// <summary>Sets the entire table read-only.</summary>
    /// <param name="value">New read-only value.</param>
    public void SetReadOnly(bool value)
    {
        Log.Fine("ReadOnly=" + value);
        m_readOnly = value;
    }

    /// <summary>Is the entire table read-only?</summary>
    public bool IsReadOnly() => m_readOnly;

    /// <summary>Is the table inserting?</summary>
    public bool IsInserting() => m_inserting;

    /// <summary>Sets the compare-DB flag. False forces the overwrite of the record regardless of DB changes.</summary>
    /// <param name="compareDB">Compare DB.</param>
    public void SetCompareDB(bool compareDB) => m_compareDB = compareDB;

    /// <summary>Returns the compare-DB flag.</summary>
    public bool GetCompareDB() => m_compareDB;

    /// <summary>Can table rows be deleted?</summary>
    /// <param name="value">New deleteable value.</param>
    public void SetDeleteable(bool value)
    {
        Log.Fine("Deleteable=" + value);
        m_deleteable = value;
    }

    /// <summary>Reads data from the result set.</summary>
    /// <param name="reader">Result set.</param>
    /// <returns>Data array.</returns>
    private object?[] ReadData(DbDataReader reader)
    {
        var size = m_fields.Count;
        var rowData = new object?[size];
        var columnName = "";
        var displayType = 0;

        // Types see also MField.createDefault.
        try
        {
            // Get the row data.
            for (var j = 0; j < size; j++)
            {
                // Column info.
                var field = m_fields[j];
                columnName = field.GetColumnName() ?? "";
                displayType = field.GetDisplayType();
                // Integer, ID, Lookup (UpdatedBy is a numeric column).
                if (displayType == DisplayType.Integer
                    || (DisplayType.IsID(displayType)
                        && (columnName.EndsWith("_ID", StringComparison.Ordinal)
                            || columnName.EndsWith("_ID_To", StringComparison.Ordinal)
                            || columnName.EndsWith("_Acct", StringComparison.Ordinal)
                            || columnName == "AD_Key" || columnName == "AD_Display"))
                    || columnName.EndsWith("atedBy", StringComparison.Ordinal))
                {
                    rowData[j] = reader.IsDBNull(j) ? null : (object?)reader.GetInt32(j); // Integer
                }
                // Number.
                else if (DisplayType.IsNumeric(displayType))
                {
                    rowData[j] = reader.IsDBNull(j) ? null : (object?)reader.GetDecimal(j); // BigDecimal
                }
                // Date.
                else if (DisplayType.IsDate(displayType))
                {
                    rowData[j] = reader.IsDBNull(j) ? null : (object?)reader.GetDateTime(j); // Timestamp
                }
                // RowID or Key (and Selection).
                else if (displayType == DisplayType.RowID)
                {
                    rowData[j] = null;
                }
                // YesNo.
                else if (displayType == DisplayType.YesNo)
                {
                    //	Same provider-neutral read as the string branch below (a Yes/No column may be CHAR or BOOLEAN).
                var str = reader.IsDBNull(j) ? null : Convert.ToString(reader.GetValue(j), CultureInfo.InvariantCulture);
                    if (field.IsEncryptedColumn())
                    {
                        str = (string?)Decrypt(str);
                    }

                    rowData[j] = "Y".Equals(str); // Boolean
                }
                // LOB.
                else if (DisplayType.IsLOB(displayType))
                {
                    var value = reader.IsDBNull(j) ? null : reader.GetValue(j);
                    if (value is null)
                    {
                        rowData[j] = null;
                    }
                    // Java's java.sql.Clob branch: the provider returns the text directly.
                    else if (value is string || value is byte[])
                    {
                        rowData[j] = value;
                    }
                }
                // String.
                else
                {
                    //	Java read these columns with `rs.getString(...)`, which the JDBC driver converts from whatever the physical
                    //	column holds. This provider does not convert — a Button column such as AD_OrgBP_ID is NUMERIC in the database
                    //	and `GetString` throws InvalidCastException — so the value is read as an object and converted.
                    rowData[j] = reader.IsDBNull(j)
                        ? null
                        : Convert.ToString(reader.GetValue(j), CultureInfo.InvariantCulture);
                }

                // Encrypted.
                if (field.IsEncryptedColumn() && displayType != DisplayType.YesNo)
                {
                    rowData[j] = Decrypt(rowData[j]);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, columnName + ", DT=" + displayType, e);
        }

        return rowData;
    }

    /// <summary>Encrypts clear data.</summary>
    /// <param name="xx">Clear data.</param>
    /// <returns>Encrypted value.</returns>
    private static object? Encrypt(object? xx) => xx is null ? null : SecureEngine.Encrypt(xx);

    /// <summary>Decrypts encrypted data.</summary>
    /// <param name="yy">Encrypted data.</param>
    /// <returns>Clear data.</returns>
    private static object? Decrypt(object? yy) => yy is null ? null : SecureEngine.Decrypt(yy);

    /// <summary>Removes a data-status listener.</summary>
    /// <param name="l">Listener.</param>
    public void RemoveDataStatusListener(DataStatusListener l)
    {
        lock (m_dataStatusListeners)
        {
            m_dataStatusListeners.Remove(l);
        }
    }

    /// <summary>Adds a data-status listener.</summary>
    /// <param name="l">Listener.</param>
    public void AddDataStatusListener(DataStatusListener l)
    {
        lock (m_dataStatusListeners)
        {
            m_dataStatusListeners.Add(l);
        }
    }

    /// <summary>Informs the listeners.</summary>
    /// <param name="e">Event.</param>
    private void FireDataStatusChanged(DataStatusEvent e)
    {
        DataStatusChanged?.Invoke(this, e);
        DataStatusListener[] listeners;
        lock (m_dataStatusListeners)
        {
            listeners = [.. m_dataStatusListeners];
        }

        for (var i = 0; i < listeners.Length; i++)
        {
            listeners[i].DataStatusChanged(e);
        }
    }

    /// <summary>Creates a data-status event.</summary>
    private DataStatusEvent CreateDSE()
    {
        var changed = m_changed;
        if (m_rowChanged != -1)
        {
            changed = true;
        }

        var dse = new DataStatusEvent(this, m_rowCount, changed, IsAutoCommit(m_WindowNo), m_inserting);
        dse.AD_Table_ID = m_AD_Table_ID;
        dse.Record_ID = null;
        return dse;
    }

    /// <summary>Creates and fires a data-status info event.</summary>
    /// <param name="AD_Message">Message.</param>
    /// <param name="info">Additional info.</param>
    protected void FireDataStatusIEvent(string AD_Message, string info)
    {
        var e = CreateDSE();
        e.SetInfo(AD_Message, info, false, false);
        if (AD_Message == "Sorted")
        {
            e.SetCurrentRow(m_currentRow);
        }

        FireDataStatusChanged(e);
    }

    /// <summary>Creates and fires a data-status error event.</summary>
    /// <param name="AD_Message">Message.</param>
    /// <param name="info">Info.</param>
    /// <param name="isError">Error.</param>
    public void FireDataStatusEEvent(string AD_Message, string? info, bool isError)
    {
        var e = CreateDSE();
        e.SetInfo(AD_Message, info, isError, !isError);
        if (isError)
        {
            Log.SaveWarning(AD_Message, info ?? "");
        }

        FireDataStatusChanged(e);
    }

    /// <summary>Creates and fires a data-status error event from an error log entry.</summary>
    /// <param name="errorLog">Error log info.</param>
    public void FireDataStatusEEvent(ValueNamePair? errorLog)
    {
        if (errorLog is not null)
        {
            FireDataStatusEEvent(errorLog.Value, errorLog.Name, true);
        }
    }

    /// <summary>Removes the vetoable change listener for row changes.</summary>
    /// <param name="l">Listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener l)
    {
        lock (m_vetoableChangeSupport)
        {
            m_vetoableChangeSupport.Remove(l);
        }
    }

    /// <summary>Adds the vetoable change listener for row changes.</summary>
    /// <param name="l">Listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener l)
    {
        lock (m_vetoableChangeSupport)
        {
            m_vetoableChangeSupport.Add(l);
        }
    }

    /// <summary>Fires the vetoable change listener for row changes.</summary>
    /// <param name="e">Event.</param>
    /// <exception cref="PropertyVetoException">Thrown by a listener to veto the save.</exception>
    protected void FireVetoableChange(PropertyChangeEvent e)
    {
        IVetoableChangeListener[] listeners;
        lock (m_vetoableChangeSupport)
        {
            listeners = [.. m_vetoableChangeSupport];
        }

        foreach (var listener in listeners)
        {
            listener.VetoableChange(e);
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => new StringBuilder("MTable[").Append(m_tableName)
            .Append(",WindowNo=").Append(m_WindowNo)
            .Append(",Tab=").Append(m_TabNo).Append(']').ToString();

    /// <summary>Returns the number of the inserted row.</summary>
    public int GetNewRow() => m_newRow;

    /// <summary>
    /// Asynchronous loader. Java implements it as an inner class of the table (which gives it the outer instance);
    /// the C# nested class has no implicit outer reference, so it holds <c>m_owner</c> explicitly.
    /// </summary>
    private sealed class Loader
    {
        private readonly GridTable m_owner;
        private SqlStatement? m_pstmt;
        private DbDataReader? m_rs;
        private Trx? m_trx;
        private int m_maxRows;

        /// <summary>Creates the loader for a table.</summary>
        public Loader(GridTable owner) => m_owner = owner;

        /// <summary>Opens the result set.</summary>
        /// <param name="maxRows">Maximum number of rows or 0 for all.</param>
        /// <returns>Number of records.</returns>
        internal int Open(int maxRows)
        {
            // Get the number of rows.
            var rows = 0;
            try
            {
                using var pstmt = DB.PrepareStatement(m_owner.m_SQL_Count, BuildParameters(true));
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    rows = Convert.ToInt32(rs.GetValue(0), CultureInfo.InvariantCulture);
                }
            }
            catch (Exception e0)
            {
                // The zoom query may have an invalid where clause.
                if (DBException.IsInvalidIdentifierError(e0))
                {
                    Log.Warning("Count - " + e0.Message + "\nSQL=" + m_owner.m_SQL_Count);
                }
                else
                {
                    Log.Log(LogLevel.Severe, "Count SQL=" + m_owner.m_SQL_Count, e0);
                }

                return 0;
            }

            var info = new StringBuilder("Rows=");
            info.Append(rows);
            if (rows == 0)
            {
                info.Append(" - ").Append(m_owner.m_SQL_Count);
            }

            // PostgreSQL needs a transaction to use a cursor based result set.
            var trxName = m_owner.m_virtual ? Trx.CreateTrxName("Loader") : null;
            m_trx = trxName is not null ? Trx.Get(trxName, true) : null;
            // Open the statement (closed by Close).
            try
            {
                m_pstmt = DB.PrepareStatement(m_owner.m_SQL, BuildParameters(false), trxName);
                if (maxRows > 0 && rows > maxRows)
                {
                    // Java: m_pstmt.setMaxRows(maxRows). ADO.NET has no such setting, so Run stops reading instead.
                    m_maxRows = maxRows;
                    info.Append(" - MaxRows=").Append(maxRows);
                    rows = maxRows;
                }

                // Java: m_pstmt.setFetchSize(100) for virtual tables - only a memory hint, not ported.
                m_rs = m_pstmt.ExecuteReader();
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, m_owner.m_SQL, e);
                return 0;
            }

            Log.Fine(info.ToString());
            return rows;
        }

        /// <summary>Closes the reader and the statement.</summary>
        internal void Close()
        {
            m_rs?.Dispose();
            m_rs = null;
            m_pstmt?.Dispose();
            m_pstmt = null;
            m_trx?.Close();
            m_trx = null;
        }

        /// <summary>Fills the buffer row by row.</summary>
        public void Run()
        {
            Log.Info("");
            var rs = m_rs;
            if (rs is null)
            {
                return;
            }

            try
            {
                var loaded = 0;
                while (rs.Read())
                {
                    if (m_owner.m_interruptLoader)
                    {
                        Log.Fine("Interrupted");
                        Close();
                        return;
                    }

                    // Get data.
                    var recordId = 0;
                    object?[]? rowData = null;
                    if (m_owner.m_virtual)
                    {
                        recordId = rs.GetInt32(rs.GetOrdinal(m_owner.GetKeyColumnName()));
                    }
                    else
                    {
                        rowData = m_owner.ReadData(rs);
                    }

                    // Add data.
                    var sort = m_owner.m_virtual
                        ? new MSort(recordId, null)
                        : new MSort(m_owner.m_buffer.Count, null); // index
                    if (!m_owner.m_virtual)
                    {
                        m_owner.m_buffer.Add(rowData!);
                    }

                    m_owner.m_sort.Add(sort);
                    loaded++;

                    // Java's setMaxRows replacement: stop after the requested number of rows.
                    if (m_maxRows > 0 && loaded >= m_maxRows)
                    {
                        break;
                    }

                    // Every 1000 rows give the other processes a chance and report the progress.
                    if (m_owner.m_sort.Count % 1000 == 0)
                    {
                        try
                        {
                            Thread.Yield();
                            Thread.Sleep(10); // .01 second
                        }
                        catch (ThreadInterruptedException)
                        {
                            Log.Fine("Interrupted while sleeping");
                            Close();
                            return;
                        }

                        var evt = m_owner.CreateDSE();
                        evt.SetLoading(m_owner.m_sort.Count);
                        m_owner.FireDataStatusChanged(evt);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "run", e);
            }
            finally
            {
                Close();
            }

            m_owner.FireDataStatusIEvent("", "");
        }

        /// <summary>Builds the query parameters (elements must be integers, decimals or strings).</summary>
        /// <param name="countSQL">Count statement.</param>
        /// <returns>The positional parameters, or <see langword="null"/> when there are none.</returns>
        /// <remarks>
        /// Java binds the parameters onto the prepared statement and silently skips <see langword="null"/> elements
        /// without advancing the position, which shifts every later parameter. The port binds all elements
        /// positionally (as <c>NULL</c>), which is what the Java code intends and what the ADO.NET parameter binder
        /// requires.
        /// </remarks>
        private IReadOnlyList<object?>? BuildParameters(bool countSQL)
        {
            if (m_owner.m_parameterSELECT.Count == 0 && m_owner.m_parameterWHERE.Count == 0)
            {
                return null;
            }

            var parameters = new List<object?>();
            // Select clause parameters.
            for (var i = 0; !countSQL && i < m_owner.m_parameterSELECT.Count; i++)
            {
                var para = m_owner.m_parameterSELECT[i];
                if (para is not null)
                {
                    Log.Fine("Select " + i + "=" + para);
                }

                parameters.Add(para);
            }

            // Where clause parameters.
            for (var i = 0; i < m_owner.m_parameterWHERE.Count; i++)
            {
                var para = m_owner.m_parameterWHERE[i];
                if (para is not null)
                {
                    Log.Fine("Where " + i + "=" + para);
                }

                parameters.Add(para);
            }

            return parameters;
        }
    }

    /// <summary>Enables runtime change of the value format.</summary>
    /// <param name="identifier">Field identifier.</param>
    /// <param name="strNewFormat">New mask.</param>
    public void SetFieldVFormat(string identifier, string? strNewFormat)
    {
        for (var i = 0; i < m_fields.Count; i++)
        {
            var field = m_fields[i];
            if (string.Equals(identifier, field.GetColumnName(), StringComparison.OrdinalIgnoreCase))
            {
                field.SetVFormat(strNewFormat);
                m_fields[i] = field;
                break;
            }
        }
    }

    /// <summary>Verifies whether the current record changed.</summary>
    /// <param name="row">Row.</param>
    /// <returns>True if it changed.</returns>
    public bool HasChanged(int row)
    {
        // Not so aggressive (it can still have concurrency problems): compare Updated, Processed.
        if (GetKeyID(row) > 0)
        {
            var colUpdated = FindColumn("Updated");
            var colProcessed = FindColumn("Processed");

            var hasUpdated = colUpdated > 0;
            var hasProcessed = colProcessed > 0;

            string? columns = null;
            if (hasUpdated && hasProcessed)
            {
                columns = "Updated, Processed";
            }
            else if (hasUpdated)
            {
                columns = "Updated";
            }
            else if (hasProcessed)
            {
                columns = "Processed";
            }
            else
            {
                // No columns updated or processed to compare.
                return false;
            }

            // todo: temporary fix for carlos' assumption that all windows have an _id column
            if (FindColumn(m_tableName + "_ID") == -1)
            {
                return false;
            }

            DateTime? dbUpdated = null;
            string? dbProcessedS = null;
            var sql = "SELECT " + columns + " FROM " + m_tableName + " WHERE " + m_tableName + "_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, new object?[] { GetKeyID(row) });
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    var idx = 0;
                    if (hasUpdated)
                    {
                        dbUpdated = rs.IsDBNull(idx) ? null : rs.GetDateTime(idx);
                        idx++;
                    }

                    if (hasProcessed)
                    {
                        dbProcessedS = rs.IsDBNull(idx) ? null : rs.GetString(idx);
                    }
                }
                else
                {
                    Log.Info("No Value " + sql);
                }
            }
            catch (Exception e)
            {
                throw new DBException(e, sql);
            }

            if (hasUpdated)
            {
                var memUpdated = GetOldValue(row, colUpdated) as DateTime?;
                memUpdated ??= GetValueAt(row, colUpdated) as DateTime?;

                if (memUpdated is not null && memUpdated != dbUpdated)
                {
                    return true;
                }
            }

            if (hasProcessed)
            {
                var memProcessed = GetOldValue(row, colProcessed) as bool?;
                memProcessed ??= GetValueAt(row, colProcessed) as bool?;

                var dbProcessed = true;
                if (string.IsNullOrEmpty(dbProcessedS) || dbProcessedS != "Y")
                {
                    dbProcessed = false;
                }

                if (memProcessed is not null && memProcessed != dbProcessed)
                {
                    return true;
                }
            }
        }

        // @TODO: configurable aggressive - compare each column with the DB.
        return false;
    }

    /// <summary>Returns the parent tab number (BF [ADEMPIERE-369]).</summary>
    private int GetParentTabNo()
    {
        var tabNo = m_TabNo;
        var currentLevel = Env.GetContextAsInt(m_ctx, m_WindowNo, tabNo, GridTab.CTX_TabLevel);
        // The parent level should be at least one level below; the level of the current tab could be set to anything.
        var parentLevel = currentLevel - 1;

        if (parentLevel < 0)
        {
            return tabNo;
        }

        // The parent is the first currentLevel tab with a level equal to or below the parentLevel; tab 0 is the limit.
        while (parentLevel < currentLevel && tabNo > 0)
        {
            tabNo--;
        currentLevel = Env.GetContextAsInt(m_ctx, m_WindowNo, tabNo, GridTab.CTX_TabLevel);
        }

        return tabNo;
    }

    /// <summary>True when the value is a non-null but empty string.</summary>
    private static bool IsNotNullAndIsEmpty(object? value)
        => value is string text && text.Length == 0;

    /// <summary>Compares an old and a new value with Java's empty-string normalisation.</summary>
    private static bool IsValueChanged(object? oldValue, object? value)
    {
        if (IsNotNullAndIsEmpty(oldValue))
        {
            oldValue = null;
        }

        if (IsNotNullAndIsEmpty(value))
        {
            value = null;
        }

        var bChanged = (oldValue is null && value is not null)
                       || (oldValue is not null && value is null);

        if (!bChanged && oldValue is not null && value is not null)
        {
            if (oldValue.GetType() == value.GetType())
            {
                if (oldValue is IComparable comparable)
                {
                    bChanged = comparable.CompareTo(value) != 0;
                }
                else
                {
                    bChanged = !oldValue.Equals(value);
                }
            }
            else
            {
                bChanged = !oldValue.ToString()!.Equals(value.ToString());
            }
        }

        return bChanged;
    }

    /// <summary>Returns the where clause of a row.</summary>
    /// <param name="row">Row.</param>
    /// <returns>Where clause, or <see langword="null"/>.</returns>
    public string? GetWhereClause(int row)
    {
        if (row < 0 || m_sort.Count == 0 || m_inserting)
        {
            return null;
        }

        var rowData = GetDataAtRow(row);
        if (rowData is null)
        {
            return null;
        }

        return GetWhereClause(rowData);
    }

    /// <summary>Returns the list of changed rows.</summary>
    public List<int> GetRowChanged() => RowChanged;

    /// <summary>Checks the mandatory columns of a row.</summary>
    /// <param name="m_row">Row.</param>
    /// <returns>True if all mandatory columns are filled.</returns>
    public bool CheckField(int m_row)
    {
        // Get the updated row data.
        if (m_row != -1)
        {
            var rowData = GetDataAtRow(m_row)!;
            // Check mandatory.
            var missingColumns = GetMandatory(rowData);
            if (missingColumns.Length != 0)
            {
                FireDataStatusEEvent("FillMandatory", missingColumns + "\n", true);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Sets the current row of the grid-table container. Used by sort to create a data-status event with the data of
    /// the new current row (after sorting).
    /// </summary>
    /// <param name="currentRow">Current row.</param>
    public void SetCurrentRow(int currentRow) => m_currentRow = currentRow;

    /// <summary>
    /// Sets a window context variable.
    /// </summary>
    /// <remarks>Substitute for the unported <c>Env.setContext(ctx, WindowNo, context, value)</c>.</remarks>
    private void SetContext(int windowNo, string? context, string? value)
    {
        if (context is null)
        {
            return;
        }

        // A null value for an _ID column is "0", for everything else the empty string.
        value ??= context.EndsWith("_ID", StringComparison.Ordinal) ? "0" : "";
        m_ctx[windowNo + "|" + context] = value;
    }

    /// <summary>
    /// Sets a window/tab context variable.
    /// </summary>
    /// <remarks>Substitute for the unported <c>Env.setContext(ctx, WindowNo, TabNo, context, value)</c>.</remarks>
    private void SetContext(int windowNo, int tabNo, string? context, string? value)
    {
        if (context is null)
        {
            return;
        }

        // A null value for an _ID column is "0", for everything else the empty string.
        value ??= context.EndsWith("_ID", StringComparison.Ordinal) ? "0" : "";
        m_ctx[windowNo + "|" + tabNo + "|" + context] = value;
    }

    /// <summary>
    /// Parses <c>@token@</c> variables of a string against the window (and global) context.
    /// </summary>
    /// <remarks>
    /// Copy of the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow, ignoreUnparsable)</c> with
    /// <c>ignoreUnparsable = false</c>, the overload GridTable uses. Same precedent as
    /// <c>MLookupFactory.ParseContext</c>: replace with <c>Env.ParseContext</c> once <c>Env</c> gains the member.
    /// </remarks>
    private string ParseContext(int windowNo, string? value, bool onlyWindow)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        // jobriant: an odd number of @ is probably an email address.
        var instances = value!.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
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
                Log.Log(LogLevel.Severe, "No second tag: " + inStr);
                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(m_ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(m_ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; // token not found
            }

            outStr.Append(ctxInfo); // replace context with context

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }

    /// <summary>Is the window auto-commit?</summary>
    /// <remarks>
    /// Java's <c>isAutoCommit(ctx, WindowNo)</c> checks the window value first; because <c>getContext</c> never
    /// returns null it then always returns, so the global fallback is unreachable and is not ported.
    /// </remarks>
    private bool IsAutoCommit(int windowNo) => Env.GetContext(m_ctx, windowNo, "AutoCommit", false) == "Y";

    /// <summary>
    /// Substitute for the unported <c>DB.getDocumentNo(ctx, WindowNo, TableName, onlyDocType, trxName)</c>.
    /// </summary>
    /// <remarks>
    /// Java resolves the document type from the window context (target first, then actual, without defaults) and then
    /// asks <c>MSequence.getDocumentNo</c>, which is not ported either. The resolution is reproduced (and logged) and
    /// <see langword="null"/> is returned, so Java's "no automatic document number for this document" fallback runs
    /// instead of writing a wrong number. Delete this helper and call <c>DB.GetDocumentNo</c> once that member is
    /// ported.
    /// </remarks>
    private string? GetDocumentNo(int windowNo, string tableName, bool onlyDocType)
    {
        var docTypeTarget = Env.GetContext(m_ctx, windowNo + "|C_DocTypeTarget_ID");
        var docType = Env.GetContext(m_ctx, windowNo + "|C_DocType_ID");
        Log.Warning("DB.getDocumentNo/MSequence.getDocumentNo are not ported - no document number for table "
                    + tableName + " (WindowNo=" + windowNo + ", C_DocTypeTarget_ID=" + docTypeTarget
                    + ", C_DocType_ID=" + docType + ", onlyDocType=" + onlyDocType + ")");
        return null;
    }

    /// <summary>
    /// Substitute for the unported <c>M_Element.isReservedColumnName(columnName)</c>.
    /// </summary>
    /// <remarks>Java hard-codes this list "for support of old implementations"; it is copied verbatim.</remarks>
    private static bool IsReservedColumnName(string? columnName)
    {
        if (columnName is null)
        {
            return false;
        }

        return columnName == "AD_Client_ID"
               || columnName.StartsWith("Created", StringComparison.Ordinal)
               || columnName.StartsWith("Updated", StringComparison.Ordinal)
               || columnName == "EntityType"
               || columnName == "DocumentNo"
               || columnName == "Processed"
               || columnName == "IsSelfService"
               || columnName == "DocAction"
               || columnName == "DocStatus"
               || columnName == "Posted"
               || columnName == "IsReconciled"
               || columnName == "IsApproved" // BF [ 1943682 ]
               || columnName == "IsGenerated" // BF [ 1943682 ]
               || columnName.StartsWith("Ref_", StringComparison.Ordinal)
               // Order/Invoice.
               || columnName == "GrandTotal"
               || columnName == "TotalLines"
               || columnName == "C_CashLine_ID"
               || columnName == "C_Payment_ID"
               || columnName == "IsPaid"
               || columnName == "IsAllocated"
               // Bug [ 1807947 ]
               || columnName == "C_DocType_ID"
               || columnName == "Line"
               || columnName == "UUID"
               || columnName == "Reversal_ID"
               || columnName == "ReversalLine_ID"
               || columnName == "ProcessedOn"
               || columnName == "Processing"
               || columnName == "Related_ID"
               || columnName == "SeqNo"
               || columnName == "IsActive"
               || columnName == "RelatedPayment_ID"
               || columnName == "RelatedProduct_ID"
               || columnName == "Ref_BPartner_ID"
               || columnName == "Ref_DefinitionPeriod_ID"
               || columnName == "Ref_InOut_ID"
               || columnName == "Ref_InOutLine_ID"
               || columnName == "Ref_Invoice_ID"
               || columnName == "Ref_InvoiceLine_ID"
               || columnName == "Ref_Order_ID"
               || columnName == "Ref_OrderLine_ID"
               || columnName == "Ref_Payment_ID"
               || columnName == "Ref_RMA_ID"
               || columnName == "Ref_RMALine_ID"
               || columnName == "IsReversal"
               || columnName == "DatePrinted"
               || columnName == "IsPrinted"
               || columnName == "IsOverUnderPayment"
               || (columnName.StartsWith("Ref_", StringComparison.Ordinal)
                   && columnName.EndsWith("_ID", StringComparison.Ordinal));
    }
}
