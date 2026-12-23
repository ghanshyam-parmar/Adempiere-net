using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.MiniGrid;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using System.Globalization;

namespace Compiere.Model;

/// <summary>
/// Tab Model: a combination of AD_Tab (display attributes) and AD_Table information. The tab owns its table model and
/// listens to data changes to update the field values. Maintains the bound property <c>CurrentRow</c>.
/// Port of <c>org.compiere.model.GridTab</c> (<c>org.compiere.model</c> → <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para>Event hierarchies kept exactly as in Java:</para>
/// <code>
/// dataChanged (from GridTable)
///     setCurrentRow
///         Update all Field Values
/// setValue
///     Update Field Value
///     Callout
/// </code>
/// <para><b>Swing / java.beans substitutions (no Swing or AWT type is referenced):</b></para>
/// <list type="bullet">
/// <item><description><c>java.beans.PropertyChangeSupport</c> + <c>PropertyChangeListener</c> (the bound
/// <c>CurrentRow</c> property) → the <see cref="PropertyChange"/> .NET event with
/// <see cref="PropertyChangeEventArgs"/>, subscribed through the Java-named
/// <see cref="AddPropertyChangeListener"/>/<see cref="RemovePropertyChangeListener"/>. Java listeners receive a
/// <c>PropertyChangeEvent</c> naming the property; the port's payload carries the same property name and old/new row
/// values. The only Java producer of this property, the grid UI (<c>VTable</c>/<c>APanel</c>), is not ported, so no
/// caller is affected.</description></item>
/// <item><description><c>javax.swing.event.EventListenerList</c> (holding <c>DataStatusListener</c> and
/// <c>StateChangeListener</c>) → two typed <see cref="List{T}"/> fields guarded by <c>lock</c> (Java's
/// <c>synchronized</c> listener methods). The Java listener interfaces survive because they are project types
/// (<see cref="Compiere.MiniGrid.DataStatusListener"/> is ported; <see cref="StateChangeListener"/> is carried in
/// <c>GridTab.PartC.cs</c> with <see cref="StateChangeEvent"/> because neither has a port yet).</description></item>
/// <item><description><c>javax.swing.Icon getIcon()</c> is omitted: <c>MImage.getIcon()</c> is itself omitted in the
/// port (AWT <c>Image</c>/<c>Icon</c> have no headless equivalent), so the method could not return anything. Use
/// <c>MImage.GetData()</c> for the bytes.</description></item>
/// <item><description><c>implements java.io.Serializable</c> and <c>serialVersionUID</c> are not carried over: the port
/// has no serialized form of a grid model (same decision as <c>MLookup</c>).</description></item>
/// </list>
/// <para><b>Absent helpers replaced by private, behaviour-verbatim helpers (documented at each helper):</b></para>
/// <list type="bullet">
/// <item><description><c>Env.getContext</c>/<c>getContextAsInt</c> with the <c>TabNo</c> overloads and
/// <see cref="Env.TAB_INFO"/> are ported and used directly. The <c>setContext</c>/<c>clearTabContext</c> <c>TabNo</c>
/// overloads are not part of the ported <see cref="Env"/> slice → <c>SetTabContext</c>/<c>SetWindowContext</c>/
/// <c>ClearTabContext</c> read and write the very same <c>"WindowNo|TabNo|key"</c> and <c>"WindowNo|key"</c> context
/// entries, exactly like Java.</description></item>
/// <item><description><c>Env.parseContext(ctx, WindowNo, value, onlyWindow=false, ignoreUnparsable=false)</c> → the
/// private <c>ParseContext</c> copy (the same temporary substitute already used by <c>MLookup</c>/
/// <c>MLookupFactory</c>/<c>ReportEngine</c>).</description></item>
/// <item><description><c>Env.isAutoCommit(ctx, WindowNo)</c> → the private <c>IsAutoCommit</c>. </description></item>
/// <item><description><c>DB.TO_NUMBER(BigDecimal, DisplayType.ID)</c> → the private <c>ToNumber</c>: for an ID Java
/// returns the plain number (no quotes, no decimals), so the port parses the context value as <see cref="decimal"/>
/// (Java's <c>BigDecimal</c> → <see cref="decimal"/>) and formats it invariantly.</description></item>
/// <item><description><c>DB.getSQLValueString</c> is not part of the ported <see cref="DB"/> slice (only the throwing
/// <c>GetSQLValueStringEx</c> is) → the private <c>GetSQLValueString</c> keeps Java's behaviour (log severe, return
/// <see langword="null"/>).</description></item>
/// <item><description><c>MQuery.setColumnName(int, String)</c> is package-visible in Java (GridTab is in the same
/// package) but <c>protected</c> in the ported <see cref="MQuery"/>, which C# does not allow across classes → the
/// private <c>SetQueryColumnName</c> invokes that exact setter through reflection on the supplied instance, so the
/// caller's query object is mutated as in Java.</description></item>
/// <item><description><c>org.spin.util.ContextInfo</c> (SPIN library) is not ported → <c>getTrxInfo()</c>/
/// <c>getFieldTrxInfo()</c> and the <c>fieldContextInfoValues</c> field are omitted. No ported caller uses them.</description></item>
/// <item><description><c>org.compiere.model.Callout</c> and <c>javax.script</c> are not ported → see
/// <see cref="ProcessCallout"/>: Java class-name callouts are instantiated and their <c>start</c> method is invoked via
/// reflection (assumed C# surface <c>Start(IDictionary&lt;string,object?&gt; ctx, string method, int windowNo, GridTab
/// tab, GridField field, object? value, object? oldValue)</c>, PascalCase as everywhere else); <c>@script:</c> callouts
/// keep the Java rule/type validation but cannot be evaluated and return the documented error.</description></item>
/// </list>
/// <para><b>Other mechanical mappings:</b> <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/> → <see cref="object"/>?; <c>ArrayList</c> → <see cref="List{T}"/>; <c>HashMap</c> →
/// <see cref="Dictionary{TKey,TValue}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Timestamp</c> →
/// <see cref="DateTime"/>; <c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>;
/// <c>Arrays.stream(...).forEach</c> → <c>foreach</c>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>CLogMgt.isLevelFiner()</c> → <see cref="CLogMgt.IsEnabled(LogLevel.Finer)"/>; <c>StringTokenizer</c> →
/// <see cref="JavaStringTokenizer"/>; JDBC <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> with
/// <see cref="JdbcRead"/> accessors (JDBC <c>getInt</c>/<c>getString</c> NULL coercion preserved).
/// </para>
/// <para><b>Threading:</b> the Java inner <c>Loader extends Thread</c> becomes the nested <see cref="Loader"/> wrapping a
/// <see cref="Thread"/> (same pattern as <c>MLookup.MLoader</c>); <c>Thread.sleep</c> → <see cref="Thread.Sleep(int)"/>,
/// <c>setPriority(Thread.NORM_PRIORITY)</c> is a no-op because normal priority is the .NET default.</para>
/// <para><b>Peer assumptions (Stage4 files are written in parallel):</b> <c>GridTabVO</c> keeps Java's public field names
/// (the <c>MLookupInfo</c> precedent) plus <c>GetFields()</c>/<c>IsInitFields()</c>; <c>GridFieldVO.CreateStdField</c>
/// takes the Java 8 arguments; <c>GridWindow.GetTab(int)</c>/<c>GetTabIndex(GridTab)</c>/<c>GetTabCount()</c> and
/// <c>GridTable</c>/<c>GridField</c> expose the Java members as PascalCase methods. Members Java only exposes because
/// GridTab shares its package (<c>GridTable.getField</c>, <c>fireDataStatusEEvent</c>, <c>setFieldVFormat</c>,
/// <c>setCurrentRow</c>) are public (or internal, which works inside this assembly) in the port.</para>
/// <para><b>Deliberately omitted dead code:</b> <c>dataDelete()</c> builds a remapped <c>tmp</c> selection list and never
/// assigns it back (no observable effect); the commented-out blocks (processed check in <c>dataNew</c>, field reset in
/// <c>setCurrentRow</c>, <c>isNeedToSaveParent</c>) stay unported. Null guards are added only where a peer method is
/// documented to return <see langword="null"/> (Java would NPE); elsewhere the null-forgiving operator reproduces the
/// Java dereference.</para>
/// </remarks>
public partial class GridTab : DataStatusListener, Evaluatee
{
    /// <summary>Default status message (Java <c>DEFAULT_STATUS_MESSAGE</c>).</summary>
    public const string DEFAULT_STATUS_MESSAGE = "NavigateOrUpdate";

    /// <summary>Bound property name (Java <c>PROPERTY</c>).</summary>
    public const string PROPERTY = "CurrentRow";

    /// <summary>Context key <c>_TabInfo_KeyColumnName</c>.</summary>
    public const string CTX_KeyColumnName = "_TabInfo_KeyColumnName";

    /// <summary>Context key <c>_TabInfo_LinkColumnName</c>.</summary>
    public const string CTX_LinkColumnName = "_TabInfo_LinkColumnName";

    /// <summary>Context key <c>_TabInfo_TabLevel</c>.</summary>
    public const string CTX_TabLevel = "_TabInfo_TabLevel";

    /// <summary>Context key <c>_TabInfo_AccessLevel</c>.</summary>
    public const string CTX_AccessLevel = "_TabInfo_AccessLevel";

    /// <summary>Context key <c>_TabInfo_AD_Tab_ID</c>.</summary>
    public const string CTX_AD_Tab_ID = "_TabInfo_AD_Tab_ID";

    /// <summary>Context key <c>_TabInfo_Name</c>.</summary>
    public const string CTX_Name = "_TabInfo_Name";

    /// <summary>Context key <c>_TabInfo_AD_Table_ID</c>.</summary>
    public const string CTX_AD_Table_ID = "_TabInfo_AD_Table_ID";

    /// <summary>Context key <c>_TabInfo_FindSQL</c>.</summary>
    public const string CTX_FindSQL = "_TabInfo_FindSQL";

    /// <summary>Context key <c>_TabInfo_SQL</c>.</summary>
    public const string CTX_SQL = "_TabInfo_SQL";

    /// <summary>Selected rows (Java <c>selection</c>).</summary>
    private readonly List<int> selection = [];

    /// <summary>Value object (Java <c>m_vo</c>).</summary>
    private GridTabVO m_vo = null!;

    /// <summary>The window of this tab (Java <c>m_window</c>).</summary>
    private GridWindow m_window = null!;

    /// <summary>The table model for the query (Java <c>m_mTable</c>; visible for testing).</summary>
    private GridTable m_mTable = null!;

    private string m_keyColumnName = "";
    private string m_linkColumnName = "";
    private string m_parentColumnName = "";
    private string? m_extendedWhere;

    /// <summary>Attachments: Record_ID → AD_Attachment_ID (Java <c>m_Attachments</c>).</summary>
    private Dictionary<int, int>? m_Attachments;

    /// <summary>Chats: Record_ID → CM_Chat_ID (Java <c>m_Chats</c>).</summary>
    private Dictionary<int, int>? m_Chats;

    /// <summary>Locked record IDs (Java <c>m_Lock</c>).</summary>
    private List<int>? m_Lock;

    /// <summary>Current row (Java <c>m_currentRow</c>; visible for testing).</summary>
    private int m_currentRow = -1;

    /// <summary>Data-status listeners (Java's swing <c>EventListenerList</c>).</summary>
    private readonly List<DataStatusListener> m_dataStatusListeners = [];

    /// <summary>State-change listeners (Java's swing <c>EventListenerList</c>).</summary>
    private readonly List<StateChangeListener> m_stateChangeListeners = [];

    /// <summary>Current data status event (Java <c>m_DataStatusEvent</c>).</summary>
    private DataStatusEvent? m_DataStatusEvent;

    /// <summary>Query (Java <c>m_query</c>).</summary>
    private MQuery m_query = new();

    private string m_oldQuery = "0=9";
    private string m_linkValue = "999999";

    /// <summary>Order-by array if SortNo 1..3 (Java <c>m_OrderBys</c>).</summary>
    private string?[] m_OrderBys = new string?[3];

    /// <summary>List of key parents (Java <c>m_parents</c>).</summary>
    private List<string> m_parents = new(2);

    /// <summary>Column name of the source field → dependent fields (Java <c>m_depOnField</c>).</summary>
    private MultiMap<string, GridField?> m_depOnField = new();

    /// <summary>Async loader (Java <c>m_loader</c>).</summary>
    private Loader? m_loader;

    /// <summary>Async loading complete (Java <c>m_loadComplete</c>).</summary>
    private volatile bool m_loadComplete;

    /// <summary>Is the tab included in another tab (Java <c>m_included</c>).</summary>
    private bool m_included;

    /// <summary>Was the include flag calculated (Java <c>m_includedAlreadyCalc</c>).</summary>
    private bool m_includedAlreadyCalc;

    /// <summary>Quick-entry flag (Java <c>IsQuickEntry</c>; renamed to avoid clashing with the
    /// <c>IsQuickEntry()</c> accessor that C# cannot keep at the same name).</summary>
    private bool m_isQuickEntry;

    /// <summary>Current column (Java <c>m_currentCol</c>).</summary>
    private int m_currentCol;

    /// <summary>Parent record must be saved first (Java <c>m_parentNeedSave</c>).</summary>
    private bool m_parentNeedSave;

    /// <summary>Milliseconds of the last data-status event (Java <c>m_lastDataStatusEventTime</c>).</summary>
    private long m_lastDataStatusEventTime;

    /// <summary>Last data-status event (Java <c>m_lastDataStatusEvent</c>).</summary>
    private DataStatusEvent? m_lastDataStatusEvent;

    /// <summary>Logger (Java <c>log</c>).</summary>
    protected readonly CLogger Log = CLogger.GetCLogger(typeof(GridTab));

    /// <summary>
    /// Creates a tab (model) from a value object.
    /// <para>Java's <c>MTab</c> provides a property listener for changed rows and a <see cref="DataStatusListener"/> for
    /// communicating changes of the underlying data.</para>
    /// </summary>
    /// <param name="vo">Value object.</param>
    /// <param name="w">The window that owns this tab.</param>
    public GridTab(GridTabVO vo, GridWindow w)
        : this(vo, w, false)
    {
    }

    /// <summary>Creates a tab (model) from a value object.</summary>
    /// <param name="vo">Value object.</param>
    /// <param name="w">The window that owns this tab.</param>
    /// <param name="virtual">Use a virtual table.</param>
    public GridTab(GridTabVO vo, GridWindow w, bool @virtual)
    {
        m_window = w;
        m_vo = vo;
        // Create the table model.
        m_mTable = new GridTable(m_vo.ctx, m_vo.AD_Table_ID, m_vo.TableName, m_vo.WindowNo, m_vo.TabNo, true, @virtual);
        m_mTable.SetReadOnly(m_vo.IsReadOnly || m_vo.IsView);
        m_mTable.SetDeleteable(m_vo.IsDeleteable);
        // Load Tab: Java has initTab(false) commented out.
    } // GridTab

    /// <summary>
    /// Tab loader for tabs &gt; 0 (Java inner <c>Loader extends Thread</c>; the port wraps a <see cref="Thread"/>).
    /// </summary>
    private sealed class Loader
    {
        private readonly GridTab m_tab;
        private readonly Thread m_thread;

        /// <summary>Creates the loader for <paramref name="tab"/>.</summary>
        public Loader(GridTab tab)
        {
            m_tab = tab;
            m_thread = new Thread(Run) { Name = "GridTab.Loader" };
        }

        /// <summary>Async loading of a tab &gt; 0 (Java <c>run</c>).</summary>
        public void Run() => m_tab.LoadTab();

        /// <summary>Starts the thread (Java <c>start</c>).</summary>
        public void Start() => m_thread.Start();

        /// <summary>Whether the thread is alive (Java <c>isAlive</c>).</summary>
        public bool IsAlive() => m_thread.IsAlive;

        /// <summary>Interrupts the thread (Java <c>interrupt</c>).</summary>
        public void Interrupt() => m_thread.Interrupt();
    } // Loader

    /// <summary>
    /// Waits until the load is complete (Java <c>waitLoadCompete</c>).
    /// </summary>
    private void WaitLoadComplete()
    {
        if (m_loadComplete)
        {
            return;
        }

        // Java: m_loader.setPriority(Thread.NORM_PRIORITY) — normal priority is the .NET default, so it is a no-op.
        Log.Config("");
        while (m_loader!.IsAlive())
        {
            try
            {
                Thread.Sleep(100); // 1/10 sec
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "", e);
            }
        }

        Log.Config("fini");
    } // WaitLoadComplete

    /// <summary>Whether loading is complete (Java <c>isLoadComplete</c>).</summary>
    public bool IsLoadComplete() => m_loadComplete;

    /// <summary>
    /// Initializes the tab with the record from AD_Tab_v.
    /// </summary>
    /// <param name="async">Load asynchronously.</param>
    /// <returns><see langword="true"/> when correctly initialized (ignored).</returns>
    public bool InitTab(bool async)
    {
        Log.Fine("#" + m_vo.TabNo + " - Async=" + async + " - Where=" + m_vo.WhereClause);
        if (IsLoadComplete())
        {
            return true;
        }

        if (m_loader is not null && m_loader.IsAlive())
        {
            WaitLoadComplete();
            if (IsLoadComplete())
            {
                return true;
            }
        }

        if (async)
        {
            m_loader = new Loader(this);
            m_loader.Start();
            return false;
        }

        return LoadTab();
    } // InitTab

    /// <summary>Loads the tab (Java <c>loadTab</c>).</summary>
    /// <returns><see langword="true"/> when the tab was loaded.</returns>
    private bool LoadTab()
    {
        m_extendedWhere = m_vo.WhereClause;

        // Get field data.
        if (!LoadFields())
        {
            m_loadComplete = true;
            return false;
        }

        // Order by.
        m_mTable.SetOrderClause(GetOrderByClause(m_vo.onlyCurrentRows));

        m_loadComplete = true;
        return true;
    }

    /// <summary>
    /// Disposes the tab and cleans up resources (Java package-visible <c>dispose</c>; <c>internal</c> so the peer
    /// <c>GridWindow</c> can call it, which C# <c>protected</c> would not allow across classes).
    /// </summary>
    internal void Dispose()
    {
        Log.Fine("#" + m_vo.TabNo);
        m_OrderBys = null!;
        //
        m_parents.Clear();
        m_parents = null!;
        //
        m_mTable.Close(true); // also disposes fields
        m_mTable = null!;
        //
        m_depOnField.Clear();
        m_depOnField = null!;
        m_Attachments?.Clear();
        m_Attachments = null;
        m_Chats?.Clear();
        m_Chats = null;
        //
        if (m_vo.IsInitFields())
        {
            m_vo.GetFields()?.Clear();
        }

        // Java: m_vo.Fields = null (the port clears the list above, as Java does when initialized).
        m_vo = null!;
        if (m_loader is not null)
        {
            if (m_loader.IsAlive())
            {
                m_loader.Interrupt();
            }

            m_loader = null;
        }
    } // Dispose

    /// <summary>
    /// Gets the field data and adds it to the table model when required or displayed. Required fields are keys, parents
    /// or standard columns.
    /// </summary>
    /// <returns><see langword="true"/> when the fields were loaded.</returns>
    private bool LoadFields()
    {
        Log.Fine("#" + m_vo.TabNo);

        var voFields = m_vo.GetFields();
        if (voFields is null)
        {
            return false;
        }

        // Add fields.
        for (var f = 0; f < voFields.Count; f++)
        {
            var voF = voFields[f];
            // Add fields to the table.
            if (voF is not null)
            {
                var field = new GridField(voF);
                field.SetGridTab(this);
                var columnName = field.GetColumnName() ?? "";
                // FR [ 1757088 ] - setting the read-only flag here created bug [ 1866793 ].
                // Record info.
                if (field.IsKey())
                {
                    SetKeyColumnName(columnName);
                }

                // Parent column(s).
                if (field.IsParentColumn())
                {
                    m_parents.Add(columnName);
                }

                // Order by.
                var sortNo = field.GetSortNo();
                if (sortNo == 0)
                {
                    // Nothing to do (Java's empty statement).
                }
                else if (Math.Abs(sortNo) == 1)
                {
                    m_OrderBys[0] = columnName;
                    if (sortNo < 0)
                    {
                        m_OrderBys[0] += " DESC";
                    }
                }
                else if (Math.Abs(sortNo) == 2)
                {
                    m_OrderBys[1] = columnName;
                    if (sortNo < 0)
                    {
                        m_OrderBys[1] += " DESC";
                    }
                }
                else if (Math.Abs(sortNo) == 3)
                {
                    m_OrderBys[2] = columnName;
                    if (sortNo < 0)
                    {
                        m_OrderBys[2] += " DESC";
                    }
                }

                // Add field.
                m_mTable.AddField(field);

                // List of column names this field depends on.
                var list = field.GetDependentOn();
                foreach (var column in list)
                {
                    m_depOnField.Put(column, field); // ColumnName, Field
                }

                // Add fields all fields are dependent on.
                if (columnName == "IsActive" || columnName == "Processed" || columnName == "Processing")
                {
                    m_depOnField.Put(columnName, null);
                }
            }
        } // for all fields

        if (m_mTable.GetTableName() != X_AD_PInstance_Log.Table_Name) // globalqss, bug 1662433
        {
            // Add standard fields.
            if (m_mTable.GetField("Created") is null)
            {
                var created = new GridField(GridFieldVO.CreateStdField(m_vo.ctx,
                    m_vo.WindowNo, m_vo.TabNo,
                    m_vo.AD_Window_ID, m_vo.AD_Tab_ID, false, true, true));
                m_mTable.AddField(created);
            }

            if (m_mTable.GetField("CreatedBy") is null)
            {
                var createdBy = new GridField(GridFieldVO.CreateStdField(m_vo.ctx,
                    m_vo.WindowNo, m_vo.TabNo,
                    m_vo.AD_Window_ID, m_vo.AD_Tab_ID, false, true, false));
                m_mTable.AddField(createdBy);
            }

            if (m_mTable.GetField("Updated") is null)
            {
                var updated = new GridField(GridFieldVO.CreateStdField(m_vo.ctx,
                    m_vo.WindowNo, m_vo.TabNo,
                    m_vo.AD_Window_ID, m_vo.AD_Tab_ID, false, false, true));
                m_mTable.AddField(updated);
            }

            if (m_mTable.GetField("UpdatedBy") is null)
            {
                var updatedBy = new GridField(GridFieldVO.CreateStdField(m_vo.ctx,
                    m_vo.WindowNo, m_vo.TabNo,
                    m_vo.AD_Window_ID, m_vo.AD_Tab_ID, false, false, false));
                m_mTable.AddField(updatedBy);
            }
        }

        return true;
    } // LoadFields

    /// <summary>
    /// Gets the list of variables this tab depends on (for display purposes).
    /// </summary>
    /// <returns>The dependent variable names.</returns>
    public List<string> GetDependentOn()
    {
        var list = new List<string>();
        // Display.
        Evaluator.ParseDepends(list, m_vo.DisplayLogic);
        //
        if (list.Count > 0 && CLogMgt.IsEnabled(LogLevel.Finer))
        {
            var sb = new StringBuilder();
            foreach (var depend in list)
            {
                sb.Append(depend).Append(' ');
            }

            Log.Finer("(" + m_vo.Name + ") " + sb);
        }

        return list;
    } // GetDependentOn

    /// <summary>The display logic (Java <c>getDisplayLogic</c>).</summary>
    public string? GetDisplayLogic() => m_vo.DisplayLogic;

    /// <summary>
    /// The table model. Do not communicate with the table model directly but through the methods of this class.
    /// </summary>
    /// <returns>The table model.</returns>
    public GridTable GetTableModel()
    {
        if (!m_loadComplete)
        {
            InitTab(false);
        }

        return m_mTable;
    } // GetTableModel

    /// <summary>Whether the field has dependents (Java <c>hasDependants</c>).</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns><see langword="true"/> when the column has dependents.</returns>
    public bool HasDependants(string? columnName) => m_depOnField.ContainsKey(columnName);

    /// <summary>The fields dependent on <paramref name="columnName"/> (Java <c>getDependantFields</c>).</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The dependent fields.</returns>
    public List<GridField?> GetDependantFields(string? columnName) => m_depOnField.GetValues(columnName);

    /// <summary>Sets the query (Java <c>setQuery</c>).</summary>
    /// <param name="query">Query, or <see langword="null"/> for an empty one.</param>
    public void SetQuery(MQuery? query) => m_query = query ?? new MQuery();

    /// <summary>The query (Java <c>getQuery</c>).</summary>
    public MQuery GetQuery() => m_query;

    /// <summary>Whether the query is active (Java <c>isQueryActive</c>).</summary>
    public bool IsQueryActive() => m_query?.IsActive() ?? false;

    /// <summary>Whether the query is a new-record query (Java <c>isQueryNewRecord</c>).</summary>
    public bool IsQueryNewRecord() => m_query?.IsNewRecordQuery() ?? false;

    /// <summary>Enables data events of the tab: adds the data-status listener (Java <c>enableEvents</c>).</summary>
    public void EnableEvents()
    {
        // Setup events (Java's addTableModelListener call is commented out).
        m_mTable.AddDataStatusListener(this);
    } // EnableEvents

    /// <summary>Assembles the where clause, queries the table model and positions to row 0.</summary>
    /// <param name="onlyCurrentRows">Only current rows (1 day).</param>
    public void Query(bool onlyCurrentRows) => Query(onlyCurrentRows, 0, 0);

    /// <summary>
    /// Assembles the where clause, queries the table model and positions to row 0.
    /// <para>Scenarios: never opened (full query), query changed (full query), detail link value changed (full query),
    /// otherwise refresh-all.</para>
    /// </summary>
    /// <param name="onlyCurrentRows">Only current rows.</param>
    /// <param name="onlyCurrentDays">If only current rows, how many days back.</param>
    /// <param name="maxRows">Maximum rows, or 0 for all.</param>
    public void Query(bool onlyCurrentRows, int onlyCurrentDays, int maxRows)
    {
        if (!m_loadComplete)
        {
            InitTab(false);
        }

        ClearTabContext(m_vo.WindowNo, m_vo.TabNo);

        Log.Fine("#" + m_vo.TabNo
                 + " - Only Current Rows=" + onlyCurrentRows
                 + ", Days=" + onlyCurrentDays + ", Detail=" + IsDetail());
        // Is it the same query?
        var refresh = m_oldQuery == m_query.GetWhereClause()
                      && m_vo.onlyCurrentRows == onlyCurrentRows && m_vo.onlyCurrentDays == onlyCurrentDays;
        m_oldQuery = m_query.GetWhereClause();
        m_vo.onlyCurrentRows = onlyCurrentRows;
        m_vo.onlyCurrentDays = onlyCurrentDays;

        // Set where clause.
        // Tab where clause.
        var where = new StringBuilder(m_vo.WhereClause ?? "");
        if (m_vo.onlyCurrentDays > 0)
        {
            if (where.Length > 0)
            {
                where.Append(" AND ");
            }

            where.Append("Created >= ");
            where.Append("SysDate-").Append(m_vo.onlyCurrentDays);
        }

        // Detail query.
        if (IsDetail())
        {
            m_parentNeedSave = false;
            var lc = GetLinkColumnName();
            if (lc.Length == 0)
            {
                Log.Warning("No link column");
                where.Append(" 2=3");
            }
            else
            {
                string value;
                if (m_parentColumnName.Length > 0)
                {
                    // Explicit parent link defined.
                    value = Env.GetContext(m_vo.ctx, m_vo.WindowNo, GetParentTabNo(), m_parentColumnName, true);
                    if (value.Length == 0)
                    {
                        value = Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_parentColumnName, true); // back compatibility
                    }
                }
                else
                {
                    value = Env.GetContext(m_vo.ctx, m_vo.WindowNo, GetParentTabNo(), lc, true);
                    if (value.Length == 0)
                    {
                        value = Env.GetContext(m_vo.ctx, m_vo.WindowNo, lc, true); // back compatibility
                    }
                }

                // Same link value?
                if (m_linkValue != value)
                {
                    // We have a new parent tab. Wipe the query.
                    m_query = new MQuery();
                }

                if (refresh)
                {
                    refresh = m_linkValue == value;
                }

                m_linkValue = value;
                // Check validity.
                if (value.Length == 0)
                {
                    // Parent is new, can't retrieve detail.
                    m_parentNeedSave = true;
                    if (where.Length != 0)
                    {
                        where.Append(" AND ");
                    }

                    // As opened by fix [ 1881480 ]: it is safer to avoid retrieving details at all if there is no
                    // parent value.
                    where.Append(" 2=3");
                }
                else
                {
                    // We have column and value.
                    if (where.Length != 0)
                    {
                        where.Append(" AND ");
                    }

                    where.Append(GetTableName()).Append('.').Append(lc).Append('=');
                    if (lc.EndsWith("_ID", StringComparison.Ordinal))
                    {
                        where.Append(ToNumber(value));
                    }
                    else
                    {
                        where.Append(DB.To_String(value));
                    }
                }
            }
        } // isDetail

        m_extendedWhere = where.ToString();

        // Final query.
        if (m_query.IsActive())
        {
            var q = ValidateQuery(m_query);
            if (q is not null)
            {
                if (where.Length > 0)
                {
                    where.Append(" AND ");
                }

                where.Append(" (").Append(q).Append(')');
            }
        }

        // Query.
        Log.Fine("#" + m_vo.TabNo + " - " + where);
        if (m_mTable.IsOpen())
        {
            if (refresh)
            {
                m_mTable.DataRefreshAll();
            }
            else
            {
                m_mTable.DataRequery(where.ToString(), m_vo.onlyCurrentRows && !IsDetail(), onlyCurrentDays);
            }
        }
        else
        {
            m_mTable.SetSelectWhereClause(where.ToString(), m_vo.onlyCurrentRows && !IsDetail(),
                onlyCurrentDays);
            m_mTable.Open(maxRows);
        }

        // Go to record 0.
        SetCurrentRow(0, true);
    } // Query

    /// <summary>
    /// Validates the query: if the query column is not a tab column, an EXISTS/IN query is created.
    /// </summary>
    /// <param name="query">Query.</param>
    /// <returns>The where clause, or <see langword="null"/>.</returns>
    private string? ValidateQuery(MQuery query)
    {
        if (query is null || query.GetRestrictionCount() == 0)
        {
            return null;
        }

        // Check: only one restriction.
        if (query.GetRestrictionCount() != 1)
        {
            Log.Fine("Ignored(More than 1 Restriction): " + query);
            return query.GetWhereClause();
        }

        var colName = query.GetColumnName(0);
        if (colName is null)
        {
            Log.Fine("Ignored(No Column): " + query);
            return query.GetWhereClause();
        }

        // A '(' in the name = function - don't try to resolve.
        if (colName.IndexOf('(') != -1)
        {
            Log.Fine("Ignored(Function): " + colName);
            return query.GetWhereClause();
        }

        // OK - query is valid.

        // Zooms to the same window (Parents, ...).
        string? refColName = null;
        if (colName == "R_RequestRelated_ID")
        {
            refColName = "R_Request_ID";
        }
        else if (colName.StartsWith("C_DocType", StringComparison.Ordinal))
        {
            refColName = "C_DocType_ID";
        }

        if (refColName is not null)
        {
            SetQueryColumnName(query, 0, refColName);
            if (GetField(refColName) is not null)
            {
                Log.Fine("Column " + colName + " replaced with synonym " + refColName);
                return query.GetWhereClause();
            }

            refColName = null;
        }

        // Simple query.
        if (GetField(colName) is not null)
        {
            Log.Fine("Field Found: " + colName);
            return query.GetWhereClause();
        }

        // Find reference column, e.g. BillTo_ID -> C_BPartner_Location_ID.
        const string Sql = "SELECT cc.ColumnName "
                           + "FROM AD_Column c"
                           + " INNER JOIN AD_Ref_Table r ON (c.AD_Reference_Value_ID=r.AD_Reference_ID)"
                           + " INNER JOIN AD_Column cc ON (r.AD_Key=cc.AD_Column_ID) "
                           + "WHERE c.AD_Reference_ID IN (18,30)" // Table/Search
                           + " AND c.ColumnName=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [colName], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                refColName = JdbcRead.GetString(reader, 0);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "(ref) - Column=" + colName, e);
            return query.GetWhereClause();
        }

        // Reference column found.
        if (refColName is not null)
        {
            SetQueryColumnName(query, 0, refColName);
            if (GetField(refColName) is not null)
            {
                Log.Fine("Column " + colName + " replaced with " + refColName);
                return query.GetWhereClause();
            }

            colName = refColName;
        }

        // Column NOT in tab - create a subquery.
        string? tableName = null;
        var tabKeyColumn = GetKeyColumnName();
        // Column=SalesRep_ID, Key=AD_User_ID, Query=SalesRep_ID=101.

        const string sqlTable = "SELECT t.TableName "
                                + "FROM AD_Column c"
                                + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID) "
                                + "WHERE c.ColumnName=? AND IsKey='Y'" // #1 Link Column
                                + " AND EXISTS (SELECT * FROM AD_Column cc"
                                + " WHERE cc.AD_Table_ID=t.AD_Table_ID AND cc.ColumnName=?)"; // #2 Tab Key Column
        try
        {
            using var statement = DB.PrepareStatement(sqlTable, [colName, tabKeyColumn], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                tableName = JdbcRead.GetString(reader, 0);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "Column=" + colName + ", Key=" + tabKeyColumn, e);
            return null;
        }

        // Special reference handling.
        if (tabKeyColumn == "AD_Reference_ID")
        {
            // Column=AccessLevel, Key=AD_Reference_ID, Query=AccessLevel='6'.
            const string sqlReference = "SELECT AD_Reference_ID FROM AD_Column WHERE ColumnName=?";
            var AD_Reference_ID = DB.GetSQLValue(null, sqlReference, colName);
            return "AD_Reference_ID=" + AD_Reference_ID;
        }

        // Causes could be functions in the query, e.g.
        // Column=UPPER(Name), Key=AD_Element_ID, Query=UPPER(AD_Element.Name) LIKE '%CUSTOMER%'.
        if (tableName is null)
        {
            Log.Info("Not successfull - Column="
                     + colName + ", Key=" + tabKeyColumn
                     + ", Query=" + query);
            return query.GetWhereClause();
        }

        query.SetTableName("xx");
        // Use IN instead of EXISTS as the subquery should be highly selective.
        var result = new StringBuilder(GetTableName()).Append('.').Append(tabKeyColumn)
            .Append(" IN (SELECT xx.").Append(tabKeyColumn)
            .Append(" FROM ")
            .Append(tableName).Append(" xx WHERE ")
            .Append(query.GetWhereClause(true))
            .Append(')');
        Log.Fine(result.ToString());
        return result.ToString();
    } // ValidateQuery

    /// <summary>Refreshes all data (Java <c>dataRefreshAll()</c>).</summary>
    public void DataRefreshAll() => DataRefreshAll(true, false);

    /// <summary>Refreshes all data (Java <c>dataRefreshAll(boolean, boolean)</c>).</summary>
    /// <param name="fireEvent">Fire the state-change event.</param>
    /// <param name="retainedCurrentRow">Try to keep the current row.</param>
    public void DataRefreshAll(bool fireEvent, bool retainedCurrentRow)
    {
        Log.Fine("#" + m_vo.TabNo);
        /** @todo does not work with alpha key */
        var keyNo = m_mTable.GetKeyID(m_currentRow);
        m_mTable.DataRefreshAll(fireEvent, retainedCurrentRow ? m_currentRow : -1);

        // Should use RowID - not working for tables with multiple keys.
        if (keyNo != -1)
        {
            if (keyNo != m_mTable.GetKeyID(m_currentRow)) // something changed
            {
                var size = GetRowCount();
                for (var i = 0; i < size; i++)
                {
                    if (keyNo == m_mTable.GetKeyID(i))
                    {
                        m_currentRow = i;
                        break;
                    }
                }
            }
        }

        SetCurrentRow(m_currentRow, fireEvent);
        if (fireEvent)
        {
            FireStateChangeEvent(new StateChangeEvent(this, StateChangeEvent.DATA_REFRESH_ALL));
        }
    } // DataRefreshAll

    /// <summary>Refreshes the current row data (Java <c>dataRefresh()</c>).</summary>
    public void DataRefresh() => DataRefresh(true);

    /// <summary>Refreshes the current row data (Java <c>dataRefresh(boolean)</c>).</summary>
    /// <param name="fireEvent">Fire the state-change event.</param>
    public void DataRefresh(bool fireEvent) => DataRefresh(m_currentRow, fireEvent);

    /// <summary>Refreshes row data (Java <c>dataRefresh(int)</c>).</summary>
    /// <param name="row">Row index.</param>
    public void DataRefresh(int row) => DataRefresh(row, true);

    /// <summary>Refreshes row data (Java <c>dataRefresh(int, boolean)</c>).</summary>
    /// <param name="row">Row index.</param>
    /// <param name="fireEvent">Fire the state-change event.</param>
    public void DataRefresh(int row, bool fireEvent)
    {
        Log.Fine("#" + m_vo.TabNo + " - row=" + row);
        m_mTable.DataRefresh(row, fireEvent);
        SetCurrentRow(row, fireEvent);
        if (fireEvent)
        {
            FireStateChangeEvent(new StateChangeEvent(this, StateChangeEvent.DATA_REFRESH));
        }
    } // DataRefresh

    /// <summary>
    /// Unconditionally saves the data.
    /// </summary>
    /// <param name="manualCmd">If <see langword="true"/>, no vetoable property change is fired for the save
    /// confirmation from the table model.</param>
    /// <returns><see langword="true"/> when the save is complete (or not required).</returns>
    public bool DataSave(bool manualCmd)
    {
        Log.Fine("#" + m_vo.TabNo + " - row=" + m_currentRow);
        try
        {
            if (HasChangedCurrentTabAndParents())
            {
                // Fail only if it's a true change - teo_sarca [ 3017560 ].
                if (manualCmd || m_mTable.HasChanged(m_currentRow))
                {
                    return false;
                }
            }

            var retValue = m_mTable.DataSave(manualCmd) == GridTable.SAVE_OK;
            if (manualCmd)
            {
                SetCurrentRow(m_currentRow, false);
                if (m_lastDataStatusEvent is not null && m_lastDataStatusEvent.GetCurrentRow() == m_currentRow
                    && ((m_lastDataStatusEvent.Record_ID is not null
                         && m_lastDataStatusEvent.Record_ID is int recordId
                         && recordId == 0)
                        || m_lastDataStatusEvent.Record_ID is null))
                {
                    UpdateDataStatusEventProperties(m_lastDataStatusEvent);
                }
            }

            FireStateChangeEvent(new StateChangeEvent(this, StateChangeEvent.DATA_SAVE));

            if (retValue)
            {
                // Refresh parent tabs.
                RefreshParents();
            }

            return retValue;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "#" + m_vo.TabNo + " - row=" + m_currentRow, e);
        }

        return false;
    } // DataSave

    /// <summary>
    /// Validates whether the current tab record has changed in the database or whether any parent record has changed.
    /// </summary>
    /// <returns><see langword="true"/> when there are changes.</returns>
    public bool HasChangedCurrentTabAndParents()
    {
        // Carlos Ruiz / globalqss - [ adempiere-Bugs-1985481 ] Processed documents can be edited.
        // Validate that the current record has not changed and that every parent above has not changed.
        if (m_mTable.HasChanged(m_currentRow))
        {
            // Return error stating that the current record has changed and it cannot be saved.
            var currentMsg = Msg.GetMsg(Env.GetCtx(), "CurrentRecordModified");
            Log.SaveError("CurrentRecordModified", currentMsg, false);
            return true;
        }

        if (!IsDetail())
        {
            return false;
        }

        // Get parent tab: the parent tab is the first tab above with level = this_tab_level-1.
        var level = m_vo.TabLevel;
        for (var i = m_window.GetTabIndex(this) - 1; i >= 0; i--)
        {
            var parentTab = m_window.GetTab(i);
            if (parentTab is not null && parentTab.m_vo.TabLevel == level - 1)
            {
                // This is the parent tab.
                if (parentTab.m_mTable.HasChanged(parentTab.m_currentRow))
                {
                    // Return error stating that the parent record has changed and it cannot be saved.
                    var msg = Msg.GetMsg(Env.GetCtx(), "ParentRecordModified") + ": " + parentTab.GetName();
                    Log.SaveError("ParentRecordModified", msg, false);
                    return true;
                }

                // Search for the next parent.
                if (parentTab.IsDetail())
                {
                    level = parentTab.m_vo.TabLevel;
                }
                else
                {
                    break;
                }
            }
        }

        return false;
    }

    /// <summary>Refreshes the parent tabs and this tab (Java <c>refreshParents</c>).</summary>
    private void RefreshParents()
    {
        if (!IsDetail())
        {
            return;
        }

        // Get parent tab: the parent tab is the first tab above with level = this_tab_level-1.
        var level = m_vo.TabLevel;
        for (var i = m_window.GetTabIndex(this) - 1; i >= 0; i--)
        {
            var parentTab = m_window.GetTab(i);
            if (parentTab is not null && parentTab.m_vo.TabLevel == level - 1)
            {
                parentTab.DataRefresh(false);
                // Search for the next parent.
                if (parentTab.IsDetail())
                {
                    level = parentTab.m_vo.TabLevel;
                }
                else
                {
                    break;
                }
            }
        }

        // Refresh this tab.
        DataRefresh(false);
    }

    /// <summary>
    /// Do we need to save?
    /// </summary>
    /// <param name="rowChange">Row change.</param>
    /// <param name="onlyRealChange">If <see langword="true"/>, the value of a field was actually changed (e.g. for new
    /// records, which have not been changed) - default false.</param>
    /// <returns><see langword="true"/> when it needs to be saved.</returns>
    public bool NeedSave(bool rowChange, bool onlyRealChange)
    {
        if (rowChange)
        {
            return m_mTable.NeedSave(-2, onlyRealChange);
        }

        return onlyRealChange ? m_mTable.NeedSave() : m_mTable.NeedSave(onlyRealChange);
    } // NeedSave

    /// <summary>Ignores data changes (Java <c>dataIgnore</c>).</summary>
    public void DataIgnore()
    {
        Log.Fine("#" + m_vo.TabNo);
        m_mTable.DataIgnore();
        SetCurrentRow(m_currentRow, false); // re-load data

        FireStateChangeEvent(new StateChangeEvent(this, StateChangeEvent.DATA_IGNORE));
        Log.Fine("#" + m_vo.TabNo + "- fini");
    } // DataIgnore

    /// <summary>
    /// Creates (copies) a new row and processes the callouts.
    /// </summary>
    /// <param name="copy">Copy the current record.</param>
    /// <returns><see langword="true"/> when copied/new.</returns>
    public bool DataNew(bool copy)
    {
        Log.Fine("#" + m_vo.TabNo);
        if (!IsInsertRecord())
        {
            Log.Warning("Inset Not allowed in TabNo=" + m_vo.TabNo);
            return false;
        }

        // Heng Sin: don't create a new row when the parent is empty.
        if (IsDetail() && m_parentNeedSave)
        {
            return false;
        }

        // Temporarily set the current row to point to the new row to ensure that even the events caused by
        // m_mTable.DataNew are handled properly.
        var oldCurrentRow = m_currentRow;
        m_currentRow = m_currentRow + 1;
        var retValue = m_mTable.DataNew(oldCurrentRow, copy);
        m_currentRow = oldCurrentRow;
        if (!retValue)
        {
            return retValue;
        }

        SetCurrentRow(m_currentRow + 1, true);

        // Check validity of defaults (Java: Arrays.stream(getFields()).forEach(...)).
        foreach (var field in GetFields())
        {
            field.RefreshLookup();
            field.ValidateValue();
        }

        // Process all callouts (no dependency check - assumed that settings are valid).
        foreach (var field in GetFields())
        {
            ProcessCallout(field);
        }

        m_mTable.SetChanged(false);

        FireStateChangeEvent(new StateChangeEvent(this, StateChangeEvent.DATA_NEW));
        return retValue;
    } // DataNew

    /// <summary>Deletes the current row (Java <c>dataDelete</c>).</summary>
    /// <returns><see langword="true"/> when deleted.</returns>
    public bool DataDelete()
    {
        Log.Fine("#" + m_vo.TabNo + " - row=" + m_currentRow);
        var retValue = m_mTable.DataDelete(m_currentRow);
        SetCurrentRow(m_currentRow, true);
        // Java builds a remapped tmp selection list here and never assigns it back: dead code, not ported.
        FireStateChangeEvent(new StateChangeEvent(this, StateChangeEvent.DATA_DELETE));
        return retValue;
    } // DataDelete
}

/// <summary>
/// Tab Model — part B: identity and accessors, visibility predicates, key/link columns, dependent information,
/// attachments/chats/locks, data-status distribution and callout processing.
/// </summary>
/// <remarks>
/// Continuation of <c>GridTab.cs</c>; see the type remarks there for the complete substitution list. Additional
/// substitutions local to this part:
/// <list type="bullet">
/// <item><description><c>org.compiere.model.Callout</c> is not ported. Java's <c>call.start(ctx, method, WindowNo,
/// this, field, value, oldValue)</c> becomes a reflective invocation of the instance's <c>Start</c> method with the
/// same arguments (see <see cref="InvokeCallout"/>); the instance is kept in the active-callout list exactly as Java
/// keeps it in <c>activeCalloutInstance</c>, so <see cref="GetActiveCalloutInstance"/> returns <see cref="object"/>[]
/// instead of <c>Callout[]</c>.</description></item>
/// <item><description><c>JC_Processed</c>/<c>callout</c> script branch (<c>MRule.getScriptEngine</c>,
/// <c>MRule.setContext</c>, <c>javax.script.ScriptEngine</c>) is omitted: those members are documented gaps of the
/// ported <see cref="MRule"/>. The Java rule and type validation is kept; evaluation returns the documented error
/// string.</description></item>
/// <item><description><c>MColumn.getVFormat()</c> is not ported; the port reads the same <c>AD_Column.VFormat</c>
/// column through <c>Get_ValueAsString</c> (see <see cref="LoadDependentInfo"/>).</description></item>
/// <item><description><c>Env.setContext(ctx, WindowNo, "OrderType", value)</c> is not in the ported <see cref="Env"/>
/// slice; <see cref="SetWindowContext"/> writes the same <c>"WindowNo|key"</c> entry.</description></item>
/// </list>
/// </remarks>
public partial class GridTab
{
    /// <summary>Callouts currently running on this tab (Java <c>activeCallouts</c>; loop protection).</summary>
    private readonly List<string> activeCallouts = [];

    /// <summary>Callout instances currently running (Java <c>activeCalloutInstance</c>).</summary>
    private readonly List<object> activeCalloutInstance = [];

    /// <summary>Property-change subscribers (Java's <c>PropertyChangeSupport</c>).</summary>
    private EventHandler<PropertyChangeEventArgs>? m_propertyChangeHandlers;

    /// <summary>
    /// Raised when the bound <c>CurrentRow</c> property changes (substitute for Java's
    /// <c>PropertyChangeSupport.firePropertyChange("CurrentRow", old, new)</c>).
    /// </summary>
    /// <remarks>
    /// <c>java.beans.PropertyChangeSupport</c>/<c>PropertyChangeListener</c> do not exist in .NET; the port raises a
    /// typed event carrying the property name and the old/new row. Subscribe with <see cref="AddPropertyChangeListener"/>
    /// (Java name) or with <c>PropertyChange +=</c>. Also fired when both row values are equal, exactly like Java's
    /// unconditional call.
    /// </remarks>
    public event EventHandler<PropertyChangeEventArgs>? PropertyChange
    {
        add => m_propertyChangeHandlers += value;
        remove => m_propertyChangeHandlers -= value;
    }

    /// <summary>Adds a property-change listener (Java <c>addPropertyChangeListener</c>; <c>synchronized</c> in Java,
    /// delegate subscription is atomic in .NET).</summary>
    /// <param name="listener">Listener.</param>
    public void AddPropertyChangeListener(EventHandler<PropertyChangeEventArgs> listener)
        => m_propertyChangeHandlers += listener;

    /// <summary>Removes a property-change listener (Java <c>removePropertyChangeListener</c>).</summary>
    /// <param name="listener">Listener.</param>
    public void RemovePropertyChangeListener(EventHandler<PropertyChangeEventArgs> listener)
        => m_propertyChangeHandlers -= listener;

    /// <summary>Fires the bound <c>CurrentRow</c> property change (Java <c>firePropertyChange</c>).</summary>
    /// <param name="oldCurrentRow">Previous row.</param>
    /// <param name="newCurrentRow">New row.</param>
    private void FirePropertyChange(int oldCurrentRow, int newCurrentRow)
    {
        //	Java: PropertyChangeSupport.firePropertyChange(String, int, int) fires nothing when the two values are equal, so a listener
        //	must not react to an unchanged row. The port fired unconditionally.
        if (oldCurrentRow == newCurrentRow)
        {
            return;
        }

        m_propertyChangeHandlers?.Invoke(this, new PropertyChangeEventArgs(PROPERTY, oldCurrentRow, newCurrentRow));
    }

    /// <summary>Adds a data-status listener (Java <c>addDataStatusListener</c>; <c>synchronized</c> in Java).</summary>
    /// <param name="listener">Listener.</param>
    public void AddDataStatusListener(DataStatusListener listener)
    {
        lock (m_dataStatusListeners)
        {
            m_dataStatusListeners.Add(listener);
        }
    }

    /// <summary>Removes a data-status listener (Java <c>removeDataStatusListener</c>).</summary>
    /// <param name="listener">Listener.</param>
    public void RemoveDataStatusListener(DataStatusListener listener)
    {
        lock (m_dataStatusListeners)
        {
            m_dataStatusListeners.Remove(listener);
        }
    }

    /// <summary>Adds a state-change listener (Java <c>addStateChangeListener</c>).</summary>
    /// <param name="listener">Listener.</param>
    public void AddStateChangeListener(StateChangeListener listener)
    {
        lock (m_stateChangeListeners)
        {
            m_stateChangeListeners.Add(listener);
        }
    }

    /// <summary>Removes a state-change listener (Java <c>removeStateChangeListener</c>).</summary>
    /// <param name="listener">Listener.</param>
    public void RemoveStateChangeListener(StateChangeListener listener)
    {
        lock (m_stateChangeListeners)
        {
            m_stateChangeListeners.Remove(listener);
        }
    }

    /// <summary>Sets the format of a field at runtime (Java <c>setFieldVFormat</c>).</summary>
    /// <param name="identifier">Field identifier.</param>
    /// <param name="strNewFormat">New mask.</param>
    public void SetFieldVFormat(string identifier, string? strNewFormat)
        => m_mTable.SetFieldVFormat(identifier, strNewFormat);

    /// <summary>The name of the tab (Java <c>getName</c>).</summary>
    public string? GetName() => m_vo.Name;

    /// <summary>The description of the tab (Java <c>getDescription</c>).</summary>
    public string? GetDescription() => m_vo.Description;

    /// <summary>The help of the tab (Java <c>getHelp</c>).</summary>
    public string? GetHelp() => m_vo.Help;

    /// <summary>The tab level (Java <c>getTabLevel</c>).</summary>
    public int GetTabLevel() => m_vo.TabLevel;

    /// <summary>The commit warning (Java <c>getCommitWarning</c>).</summary>
    public string? GetCommitWarning() => m_vo.CommitWarning;

    /// <summary>The table model (Java <c>getMTable</c>).</summary>
    public GridTable GetMTable() => m_mTable;

    /// <summary>The name of the key column - may be <c>""</c> (Java <c>getKeyColumnName</c>).</summary>
    public string GetKeyColumnName() => m_keyColumnName;

    /// <summary>Sets the name of the key column and publishes it in the tab context (Java <c>setKeyColumnName</c>).</summary>
    /// <param name="keyColumnName">Key column name.</param>
    private void SetKeyColumnName(string keyColumnName)
    {
        m_keyColumnName = keyColumnName;
        SetTabContext(m_vo.WindowNo, m_vo.TabNo, CTX_KeyColumnName, m_keyColumnName);
    }

    /// <summary>The name of the link column (Java <c>getLinkColumnName</c>).</summary>
    public string GetLinkColumnName() => m_linkColumnName;

    /// <summary>
    /// Sets the name of the link column. Set from the window's tab loading; used by the current-row query and by field
    /// editability through the context.
    /// </summary>
    /// <param name="linkColumnName">Name of the column, or <see langword="null"/> to resolve it from
    /// <c>AD_Tab.AD_Column_ID</c>.</param>
    public void SetLinkColumnName(string? linkColumnName)
    {
        // Set parent column name.
        const string Sql = "SELECT ColumnName FROM AD_Column WHERE AD_Column_ID=?";
        if (m_vo.Parent_Column_ID > 0)
        {
            m_parentColumnName = GetSQLValueString(Sql, m_vo.Parent_Column_ID) ?? "";
        }

        if (linkColumnName is not null)
        {
            m_linkColumnName = linkColumnName;
        }
        else
        {
            if (m_vo.AD_Column_ID == 0)
            {
                return;
            }

            // We have a link column identified (primary parent column).
            try
            {
                using var statement = DB.PrepareStatement(Sql, [m_vo.AD_Column_ID], null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    m_linkColumnName = JdbcRead.GetString(reader, 0) ?? "";
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "", e);
            }

            Log.Fine("AD_Column_ID=" + m_vo.AD_Column_ID + " - " + m_linkColumnName);
        }

        SetTabContext(m_vo.WindowNo, m_vo.TabNo, CTX_LinkColumnName, m_linkColumnName);
    } // SetLinkColumnName

    /// <summary>
    /// Is the tab current? <c>true</c> when the table is open, the query string is the same, it is not a detail tab and
    /// the old link-column value equals the current one.
    /// </summary>
    /// <returns><see langword="true"/> when current.</returns>
    public bool IsCurrent()
    {
        // Open?
        if (!m_mTable.IsOpen())
        {
            return false;
        }

        // Same query?
        if (m_oldQuery != m_query.GetWhereClause())
        {
            return false;
        }

        // Detail?
        if (!IsDetail())
        {
            return true;
        }

        // Same link column value?
        var value = Env.GetContext(m_vo.ctx, m_vo.WindowNo, GetLinkColumnName());
        return m_linkValue == value;
    } // IsCurrent

    /// <summary>Whether the tab/table is currently open (Java <c>isOpen</c>).</summary>
    public bool IsOpen() => m_mTable is not null && m_mTable.IsOpen();

    /// <summary>Whether the tab is included in another tab (Java <c>isIncluded</c>).</summary>
    public bool IsIncluded()
    {
        if (!m_includedAlreadyCalc)
        {
            m_included = false;
            var parentTab = GetParentTab();
            if (parentTab is not null)
            {
                foreach (var tab in parentTab.GetIncludedTabs())
                {
                    if (ReferenceEquals(tab, this))
                    {
                        m_included = true;
                        break;
                    }
                }
            }

            m_includedAlreadyCalc = true;
        }

        return m_included;
    } // IsIncluded

    /// <summary>Sets the included flag (Java <c>setIncluded</c>; deprecated in Java - the structure is validated by
    /// <see cref="IsIncluded"/> instead).</summary>
    /// <param name="isIncluded">Included.</param>
    public void SetIncluded(bool isIncluded) => m_included = isIncluded;

    /// <summary>Whether only current rows are displayed (Java <c>isOnlyCurrentRows</c>).</summary>
    public bool IsOnlyCurrentRows() => m_vo.onlyCurrentRows;

    /// <summary>The parent column names (Java <c>getParentColumnNames</c>).</summary>
    public List<string> GetParentColumnNames() => m_parents;

    /// <summary>Whether this is a detail record (Java <c>isDetail</c>).</summary>
    public bool IsDetail()
    {
        // The first tab level is not a detail.
        if (m_vo.TabLevel == 0)
        {
            return false;
        }

        // We have IsParent columns and/or a link column.
        return m_parents.Count > 0 || m_vo.AD_Column_ID != 0;
    } // IsDetail

    /// <summary>Whether the document can be printed (Java <c>isPrinted</c>).</summary>
    public bool IsPrinted() => m_vo.AD_Process_ID != 0;

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    public int GetWindowNo() => m_vo.WindowNo;

    /// <summary>The tab number (Java <c>getTabNo</c>).</summary>
    public int GetTabNo() => m_vo.TabNo;

    /// <summary>The process id (Java <c>getAD_Process_ID</c>).</summary>
    public int GetAD_Process_ID() => m_vo.AD_Process_ID;

    /// <summary>Whether the table is high volume (Java <c>isHighVolume</c>).</summary>
    public bool IsHighVolume() => m_vo.IsHighVolume;

    /// <summary>Whether the tab is read only (Java <c>isReadOnly</c>).</summary>
    public bool IsReadOnly()
    {
        if (m_vo.IsReadOnly)
        {
            return true;
        }

        // Heng Sin: make the detail read-only when the parent is empty.
        if (m_parentNeedSave)
        {
            return true;
        }

        // No restrictions.
        if (string.IsNullOrEmpty(m_vo.ReadOnlyLogic))
        {
            return m_vo.IsReadOnly;
        }

        // Dynamic content: uses Get_ValueAsString.
        var retValue = Evaluator.EvaluateLogic(this, m_vo.ReadOnlyLogic);
        Log.Finest(m_vo.Name + " (" + m_vo.ReadOnlyLogic + ") => " + retValue);
        return retValue;
    } // IsReadOnly

    /// <summary>Validates the read-only flag from the tab context (Java <c>isReadOnlyFromContext</c>).</summary>
    /// <returns><see langword="true"/> when the role cannot update the table.</returns>
    public bool IsReadOnlyFromContext()
    {
        var clientId = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, "AD_Client_ID");
        if (clientId <= 0)
        {
            return false;
        }

        var orgId = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, "AD_Org_ID");
        var keyColumn = Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, CTX_KeyColumnName);
        if (keyColumn == "EntityType")
        {
            keyColumn = "AD_EntityType_ID";
        }

        if (!keyColumn.EndsWith("_ID", StringComparison.Ordinal))
        {
            keyColumn += "_ID"; // AD_Language_ID
        }

        var tableId = m_vo.AD_Table_ID;
        if (MRole.GetDefault(m_vo.ctx, false).CanUpdate(clientId, orgId, tableId, 0, false))
        {
            return false;
        }

        // Default.
        return true;
    }

    /// <summary>Whether the tab contains an always-updatable field (Java <c>isAlwaysUpdateField</c>).</summary>
    public bool IsAlwaysUpdateField()
    {
        for (var i = 0; i < m_mTable.GetColumnCount(); i++)
        {
            var field = m_mTable.GetField(i)!;
            if (field.IsAlwaysUpdateable())
            {
                return true;
            }
        }

        return false;
    } // IsAlwaysUpdateField

    /// <summary>Can we insert records? (Java <c>isInsertRecord</c>).</summary>
    public bool IsInsertRecord()
    {
        if (IsReadOnly())
        {
            return false;
        }

        return m_vo.IsInsertRecord;
    } // IsInsertRecord

    /// <summary>
    /// Whether the tab is visible; called when constructing the window (Java <c>isDisplayed</c>).
    /// </summary>
    public bool IsDisplayed()
    {
        // No restrictions.
        var dl = m_vo.DisplayLogic;
        if (string.IsNullOrEmpty(dl))
        {
            return true;
        }

        // Dynamic content.
        var parsed = ParseContext(m_vo.ctx, GetWindowNo(), dl, false).Trim();
        if (parsed.Length == 0)
        {
            return true;
        }

        var retValue = Evaluator.EvaluateLogic(this, dl);
        Log.Config(m_vo.Name + " (" + dl + ") => " + retValue);
        return retValue;
    } // IsDisplayed

    /// <summary>Gets a variable value (Java <c>get_ValueAsString</c>, <see cref="Evaluatee"/>).</summary>
    /// <param name="variableName">Variable name.</param>
    /// <returns>The value; Java throws <c>IllegalArgumentException</c> for a <see langword="null"/> name, reproduced
    /// here with <see cref="ArgumentException"/>.</returns>
    public string? Get_ValueAsString(string? variableName)
    {
        if (variableName is null)
        {
            throw new ArgumentException("Require Context");
        }

        return Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, variableName, false, true);
    } // Get_ValueAsString

    /// <summary>Whether the tab shows a single row (Java <c>isSingleRow</c>).</summary>
    public bool IsSingleRow() => m_vo.IsSingleRow;

    /// <summary>Sets the single-row flag, a temporary store of the current value (Java <c>setSingleRow</c>).</summary>
    /// <param name="isSingleRow">Single row.</param>
    public void SetSingleRow(bool isSingleRow) => m_vo.IsSingleRow = isSingleRow;

    /// <summary>Whether the tab has a tree (Java <c>isTreeTab</c>).</summary>
    public bool IsTreeTab() => m_vo.HasTree;

    /// <summary>The tab id (Java <c>getAD_Tab_ID</c>).</summary>
    public int GetAD_Tab_ID() => m_vo.AD_Tab_ID;

    /// <summary>The table id (Java <c>getAD_Table_ID</c>).</summary>
    public int GetAD_Table_ID() => m_vo.AD_Table_ID;

    /// <summary>The window id (Java <c>getAD_Window_ID</c>).</summary>
    public int GetAD_Window_ID() => m_vo.AD_Window_ID;

    /// <summary>The included tab id (Java <c>getIncluded_Tab_ID</c>; the functionality was never developed in Java
    /// either).</summary>
    public int GetIncluded_Tab_ID() => m_vo.Included_Tab_ID;

    /// <summary>The table name (Java <c>getTableName</c>).</summary>
    public string? GetTableName() => m_vo.TableName;

    /// <summary>The tab where clause (Java <c>getWhereClause</c>).</summary>
    public string? GetWhereClause() => m_vo.WhereClause;

    /// <summary>Whether this is a sort tab (Java <c>isSortTab</c>).</summary>
    public bool IsSortTab() => m_vo.IsSortTab;

    /// <summary>The order column of a sort tab (Java <c>getAD_ColumnSortOrder_ID</c>).</summary>
    public int GetAD_ColumnSortOrder_ID() => m_vo.AD_ColumnSortOrder_ID;

    /// <summary>The yes/no column of a sort tab (Java <c>getAD_ColumnSortYesNo_ID</c>).</summary>
    public int GetAD_ColumnSortYesNo_ID() => m_vo.AD_ColumnSortYesNo_ID;

    /// <summary>The extended where clause (parent link) (Java <c>getWhereExtended</c>).</summary>
    public string? GetWhereExtended() => m_extendedWhere;

    /// <summary>
    /// The order-by clause (Java <c>getOrderByClause</c>). First priority: the tab order-by; second: the fields
    /// (saved back into the value object); third: <c>Created</c>.
    /// </summary>
    /// <param name="onlyCurrentRows">Only current rows.</param>
    /// <returns>The order-by clause.</returns>
    /// <remarks>
    /// The Java code accumulates the clause in <c>m_vo.OrderByClause</c>; the port accumulates in a local and stores it
    /// back at exactly the same points, which keeps the value object's observable state identical.
    /// </remarks>
    private string GetOrderByClause(bool onlyCurrentRows)
    {
        // First priority: tab order-by.
        if (!string.IsNullOrEmpty(m_vo.OrderByClause))
        {
            return ParseContext(m_vo.ctx, m_vo.WindowNo, m_vo.OrderByClause, false);
        }

        // Second priority: fields (save it).
        var clause = "";
        for (var i = 0; i < 3; i++)
        {
            var order = m_OrderBys[i];
            if (!string.IsNullOrEmpty(order))
            {
                if (clause.Length > 0)
                {
                    clause += ",";
                }

                clause += order;
            }
        }

        if (clause.Length > 0)
        {
            m_vo.OrderByClause = clause;
            return clause;
        }

        // Third priority: onlyCurrentRows.
        clause = "Created";
        if (onlyCurrentRows && !IsDetail()) // first tab only
        {
            clause += " DESC";
        }

        m_vo.OrderByClause = clause;
        return clause;
    } // GetOrderByClause

    /// <summary>
    /// Loads the dependent information (Java <c>loadDependentInfo</c>; package-visible and "visible for testing", hence
    /// <c>internal</c> here).
    /// </summary>
    internal void LoadDependentInfo()
    {
        // Load the order type from C_DocTypeTarget_ID.
        if (m_vo.TableName == "C_Order")
        {
            var C_DocTyp_ID = GetValue("C_DocTypeTarget_ID") as int? ?? 0;
            if (C_DocTyp_ID == 0)
            {
                return;
            }

            const string Sql = "SELECT DocSubTypeSO FROM C_DocType WHERE C_DocType_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(Sql, [C_DocTyp_ID], null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    SetWindowContext(m_vo.WindowNo, "OrderType", JdbcRead.GetString(reader, 0));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, Sql, e);
            }
        } // loadOrderInfo

        // Set the phone format on C_BPartner_Location based on the country.
        if (m_vo.TableName == "C_BPartner_Location")
        {
            var location_int = GetValue(X_C_BPartner_Location.COLUMNNAME_C_Location_ID) as int? ?? 0;
            string? phone_frm = null;
            if (location_int != 0)
            {
                // Take the phone format from the country.
                phone_frm = GetSQLValueString(
                    "SELECT ExpressionPhone FROM C_Country c, C_Location l WHERE c.C_Country_ID = l.C_Country_ID AND l.C_location_ID = ?",
                    location_int);
            }

            var fPhone = GetField(X_C_BPartner_Location.COLUMNNAME_Phone);
            MColumn? colPhone = null;
            if (fPhone is not null)
            {
                colPhone = MColumn.Get(Env.GetCtx(), fPhone.GetAD_Column_ID());
            }

            var fPhone2 = GetField(X_C_BPartner_Location.COLUMNNAME_Phone2);
            MColumn? colPhone2 = null;
            if (fPhone2 is not null)
            {
                colPhone2 = MColumn.Get(Env.GetCtx(), fPhone2.GetAD_Column_ID());
            }

            var fFax = GetField(X_C_BPartner_Location.COLUMNNAME_Fax);
            MColumn? colFax = null;
            if (fFax is not null)
            {
                colFax = MColumn.Get(Env.GetCtx(), fFax.GetAD_Column_ID());
            }

            // Apply the country format if the column doesn't have a format.
            // MColumn.getVFormat() is not ported; read the same column value.
            if (colPhone is not null
                && !HasVFormat(colPhone))
            {
                fPhone?.SetVFormat(phone_frm);
            }

            if (colPhone2 is not null
                && !HasVFormat(colPhone2))
            {
                fPhone2?.SetVFormat(phone_frm);
            }

            if (colFax is not null
                && !HasVFormat(colFax))
            {
                fFax?.SetVFormat(phone_frm);
            }
        }
    } // LoadDependentInfo

    /// <summary>Whether the column defines a format (substitute for the unported <c>MColumn.getVFormat()</c>).</summary>
    /// <param name="column">Column.</param>
    /// <returns><see langword="true"/> when <c>AD_Column.VFormat</c> is set.</returns>
    private static bool HasVFormat(MColumn column)
        => !string.IsNullOrEmpty(column.Get_ValueAsString(X_AD_Column.COLUMNNAME_VFormat));

    /// <summary>Loads the attachments for this table (Java <c>loadAttachments</c>).</summary>
    public void LoadAttachments()
    {
        Log.Fine("#" + m_vo.TabNo);
        if (!CanHaveAttachment())
        {
            return;
        }

        const string Sql = "SELECT AD_Attachment_ID, Record_ID FROM AD_Attachment "
                           + "WHERE AD_Table_ID=?";
        try
        {
            var attachments = m_Attachments ?? new Dictionary<int, int>();
            m_Attachments = attachments;
            attachments.Clear();
            using var statement = DB.PrepareStatement(Sql, [m_vo.AD_Table_ID], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var key = JdbcRead.GetInt(reader, 1);
                var value = JdbcRead.GetInt(reader, 0);
                attachments[key] = value;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "loadAttachments", e);
        }

        Log.Config("#" + (m_Attachments?.Count ?? 0));
    } // LoadAttachments

    /// <summary>
    /// Can this tab have attachments? It can when it has a key column ending with <c>_ID</c>.
    /// </summary>
    /// <returns><see langword="true"/> when the record can have attachments.</returns>
    public bool CanHaveAttachment() => GetKeyColumnName().EndsWith("_ID", StringComparison.Ordinal);

    /// <summary>Whether the current row has an attachment (Java <c>hasAttachment</c>).</summary>
    public bool HasAttachment()
    {
        if (m_Attachments is null)
        {
            LoadAttachments();
        }

        if (m_Attachments is null || m_Attachments.Count == 0)
        {
            return false;
        }

        return m_Attachments.ContainsKey(m_mTable.GetKeyID(m_currentRow));
    } // HasAttachment

    /// <summary>The AD_Attachment_ID of the current record, or 0 (Java <c>getAD_AttachmentID</c>).</summary>
    public int GetAD_AttachmentID()
    {
        if (m_Attachments is null)
        {
            LoadAttachments();
        }

        var attachments = m_Attachments;
        if (attachments is null || attachments.Count == 0)
        {
            return 0;
        }

        return attachments.GetValueOrDefault(m_mTable.GetKeyID(m_currentRow));
    } // GetAD_AttachmentID

    /// <summary>Loads the chats for this table (Java <c>loadChats</c>).</summary>
    public void LoadChats()
    {
        Log.Fine("#" + m_vo.TabNo);
        if (!CanHaveAttachment())
        {
            return;
        }

        const string Sql = "SELECT CM_Chat_ID, Record_ID FROM CM_Chat "
                           + "WHERE AD_Table_ID=?";
        try
        {
            var chats = m_Chats ?? new Dictionary<int, int>();
            m_Chats = chats;
            chats.Clear();
            using var statement = DB.PrepareStatement(Sql, [m_vo.AD_Table_ID], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var key = JdbcRead.GetInt(reader, 1); // Record_ID
                var value = JdbcRead.GetInt(reader, 0); // CM_Chat_ID
                chats[key] = value;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        Log.Config("#" + (m_Chats?.Count ?? 0));
    } // LoadChats

    /// <summary>Whether the current row has a chat (Java <c>hasChat</c>).</summary>
    public bool HasChat()
    {
        if (m_Chats is null)
        {
            LoadChats();
        }

        if (m_Chats is null || m_Chats.Count == 0)
        {
            return false;
        }

        return m_Chats.ContainsKey(m_mTable.GetKeyID(m_currentRow));
    } // HasChat

    /// <summary>The CM_Chat_ID of the current record, or 0 (Java <c>getCM_ChatID</c>).</summary>
    public int GetCM_ChatID()
    {
        if (m_Chats is null)
        {
            LoadChats();
        }

        var chats = m_Chats;
        if (chats is null || chats.Count == 0)
        {
            return 0;
        }

        return chats.GetValueOrDefault(m_mTable.GetKeyID(m_currentRow));
    } // GetCM_ChatID

    /// <summary>Loads the locks for the table and user (Java <c>loadLocks</c>).</summary>
    public void LoadLocks()
    {
        var AD_User_ID = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        Log.Fine("#" + m_vo.TabNo + " - AD_User_ID=" + AD_User_ID);
        if (!CanHaveAttachment())
        {
            return;
        }

        const string Sql = "SELECT Record_ID "
                           + "FROM AD_Private_Access "
                           + "WHERE AD_User_ID=? AND AD_Table_ID=? AND IsActive='Y' "
                           + "ORDER BY Record_ID";
        try
        {
            var locks = m_Lock ?? [];
            m_Lock = locks;
            locks.Clear();
            using var statement = DB.PrepareStatement(Sql, [AD_User_ID, m_vo.AD_Table_ID], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                locks.Add(JdbcRead.GetInt(reader, 0));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        Log.Fine("#" + (m_Lock?.Count ?? 0));
    } // LoadLocks

    /// <summary>Whether the current record is locked (Java <c>isLocked</c>).</summary>
    public bool IsLocked()
    {
        if (MRole.GetDefault(m_vo.ctx, false).IsPersonalLock != "Y")
        {
            return false;
        }

        if (m_Lock is null)
        {
            LoadLocks();
        }

        if (m_Lock is null || m_Lock.Count == 0)
        {
            return false;
        }

        return m_Lock.Contains(m_mTable.GetKeyID(m_currentRow));
    } // IsLocked

    /// <summary>Locks or unlocks a record (Java <c>lock</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="Record_ID">Record id.</param>
    /// <param name="doLock"><see langword="true"/> to lock, otherwise unlock.</param>
    public void Lock(IDictionary<string, object?> ctx, int Record_ID, bool doLock)
    {
        var AD_User_ID = Env.GetContextAsInt(ctx, "#AD_User_ID");
        Log.Fine("Lock=" + doLock + ", AD_User_ID=" + AD_User_ID
                 + ", AD_Table_ID=" + m_vo.AD_Table_ID + ", Record_ID=" + Record_ID);
        var access = MPrivateAccess.Get(ctx, AD_User_ID, m_vo.AD_Table_ID, Record_ID);
        access ??= new MPrivateAccess(ctx, AD_User_ID, m_vo.AD_Table_ID, Record_ID);
        access.SetIsActive(doLock);
        access.SaveEx();
        //
        LoadLocks();
    } // Lock

    /// <summary>
    /// Data-status listener from the table model: gets the raw info, adds the current row information, updates the
    /// current row and redistributes (fires) the data-status event (Java <c>dataStatusChanged</c>).
    /// </summary>
    /// <param name="e">Event.</param>
    public void DataStatusChanged(DataStatusEvent e)
    {
        Log.Fine("#" + m_vo.TabNo + " - " + e);
        var oldCurrentRow = e.GetCurrentRow();
        m_DataStatusEvent = e; // save it
        // When sorted, set the current row.
        var msg = e.GetAD_Message();
        if (msg is not null && msg == "Sorted")
        {
            oldCurrentRow = m_currentRow;
            if (e.GetCurrentRow() >= 0)
            {
                SetCurrentRow(e.GetCurrentRow());
            }
            else
            {
                SetCurrentRow(0, true);
            }
        }

        // Set the current row.
        m_DataStatusEvent = e; // SetCurrentRow clears it, so save it again.
        e.SetCurrentRow(m_currentRow);
        // Same row - update the value.
        if (oldCurrentRow == m_currentRow)
        {
            var field = m_mTable.GetField(e.GetChangedColumn());
            if (field is not null)
            {
                var value = m_mTable.GetValueAt(m_currentRow, e.GetChangedColumn());
                field.SetValue(value, m_mTable.IsInserting());
            }
        }
        else // Redistribute info with the current row info.
        {
            FireDataStatusChanged(e);
        }

        // Reset.
        m_lastDataStatusEventTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        m_lastDataStatusEvent = e;
        m_DataStatusEvent = null;
    } // DataStatusChanged

    /// <summary>Informs the listeners and builds the WHO info (Java <c>fireDataStatusChanged</c>).</summary>
    /// <param name="e">Event.</param>
    private void FireDataStatusChanged(DataStatusEvent e)
    {
        DataStatusListener[] listeners;
        lock (m_dataStatusListeners)
        {
            listeners = [.. m_dataStatusListeners];
        }

        if (listeners.Length == 0)
        {
            return;
        }

        Log.Fine(e.ToString());
        // WHO info.
        if (e.GetCurrentRow() >= 0)
        {
            UpdateDataStatusEventProperties(e);
        }

        e.SetInserting(m_mTable.IsInserting());
        // Distribute/fire it.
        foreach (var listener in listeners)
        {
            listener.DataStatusChanged(e);
        }
    } // FireDataStatusChanged

    /// <summary>Fills the WHO info of a data-status event (Java <c>updateDataStatusEventProperties</c>).</summary>
    /// <param name="e">Event.</param>
    private void UpdateDataStatusEventProperties(DataStatusEvent e)
    {
        e.Created = GetValue("Created") as DateTime?;
        e.CreatedBy = GetValue("CreatedBy") as int?;
        e.Updated = GetValue("Updated") as DateTime?;
        e.UpdatedBy = GetValue("UpdatedBy") as int?;
        e.Record_ID = GetValue(m_keyColumnName);
        // Info.
        var info = new StringBuilder();
        var tableInfo = new StringBuilder("SELECT * FROM " + GetTableName());
        tableInfo.Append(" WHERE ");
        // We have a key column.
        if (m_keyColumnName.Length > 0)
        {
            info.Append(tableInfo);
            info.Append(m_keyColumnName).Append('=').Append(e.Record_ID);
            info.Append(";\n");

            var UUID = GetUUID();
            if (UUID is not null)
            {
                info.Append(tableInfo);
                info.Append("UUID='").Append(UUID).Append("';");
            }
        }
        else // We have multiple parents.
        {
            foreach (var keyCol in m_parents)
            {
                info.Append(" - ")
                    .Append(keyCol).Append('=').Append(GetValue(keyCol));
            }
        }

        e.Info = info.ToString();
    }

    /// <summary>Creates and fires a data-status error event (Java <c>fireDataStatusEEvent</c>).</summary>
    /// <param name="AD_Message">Message code.</param>
    /// <param name="info">Info.</param>
    /// <param name="isError">When <see langword="false"/> it is a warning.</param>
    public void FireDataStatusEEvent(string AD_Message, string info, bool isError)
        => m_mTable.FireDataStatusEEvent(AD_Message, info, isError);

    /// <summary>Creates and fires a data-status error event from an error log (Java
    /// <c>fireDataStatusEEvent(ValueNamePair)</c>).</summary>
    /// <param name="errorLog">Error log.</param>
    public void FireDataStatusEEvent(ValueNamePair? errorLog)
    {
        if (errorLog is not null)
        {
            m_mTable.FireDataStatusEEvent(errorLog);
        }
    }

    /// <summary>The list of active callouts of this tab (Java <c>getActiveCallouts</c>).</summary>
    public string[] GetActiveCallouts() => [.. activeCallouts];

    /// <summary>The list of active callout instances of this tab (Java <c>getActiveCalloutInstance</c>).</summary>
    /// <returns>The instances. Java returns <c>Callout[]</c>; the <c>Callout</c> interface is not ported, so the same
    /// instances are returned as <see cref="object"/>[].</returns>
    public object[] GetActiveCalloutInstance() => [.. activeCalloutInstance];

    /// <summary>
    /// Processes a field change: evaluates the dependencies and processes the callouts (Java
    /// <c>processFieldChange</c>; called from the tab's set-value or the grid controller).
    /// </summary>
    /// <param name="changedField">Changed field.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string ProcessFieldChange(GridField changedField)
    {
        ProcessDependencies(changedField);
        return ProcessCallout(changedField);
    } // ProcessFieldChange

    /// <summary>Evaluates the dependencies of a changed field (Java <c>processDependencies</c>).</summary>
    /// <param name="changedField">Changed field.</param>
    private void ProcessDependencies(GridField changedField)
    {
        var columnName = changedField.GetColumnName() ?? "";

        // When the column name is not in the list of DependentOn fields - fini.
        if (!HasDependants(columnName))
        {
            return;
        }

        // Get dependent fields (may be because of display or dynamic lookup).
        var list = GetDependantFields(columnName);
        foreach (var dependentField in list)
        {
            // FR [ 305 ].
            if (dependentField is null)
            {
                continue;
            }

            // If the field has a lookup and the lookup is dynamic (i.e. contains this column name as a variable).
            if (dependentField.GetLookup() is MLookup mLookup
                && mLookup.GetValidation().Contains("@" + columnName + "@", StringComparison.Ordinal))
            {
                Log.Fine(columnName + " changed - "
                         + dependentField.GetColumnName() + " set to null");
                // Invalidate the current selection.
                SetValue(dependentField, null);
            }

            // FR [ 305 ].
            var value = GetValue(dependentField);
            var defaultValue = dependentField.GetDefault();
            if ((value is null || string.IsNullOrEmpty(value.ToString()))
                && defaultValue is not null)
            {
                SetValue(dependentField, defaultValue);
            }
        } // for all dependent fields
    } // ProcessDependencies

    /// <summary>
    /// Processes the callout(s) of a field.
    /// <para>The callout is a string of <c>"class.method;class.method;"</c>. If there is no class name (only a method
    /// name), the class used to be regarded as <c>CalloutSystem</c>. The class must comply with the interface
    /// <c>Callout</c>.</para>
    /// </summary>
    /// <param name="field">Field.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <remarks>
    /// Documented substitutions: <c>org.compiere.model.Callout</c> is not ported, so the instance's <c>Start</c> method is
    /// located by reflection and invoked with the Java arguments; the JSR-223 (<c>@script:</c>) branch keeps Java's rule
    /// and type validation but cannot evaluate the script because <c>MRule.getScriptEngine</c>/<c>setContext</c> are
    /// documented gaps of the ported <see cref="MRule"/>.
    /// </remarks>
    public string ProcessCallout(GridField field)
    {
        var callout = field.GetCallout() ?? "";
        if (callout.Length == 0)
        {
            return "";
        }

        if (IsProcessed() && !field.IsAlwaysUpdateable()) // only active records
        {
            return ""; // "DocProcessed"
        }

        var value = field.GetValue();
        var oldValue = field.GetOldValue();
        Log.Fine(field.GetColumnName() + "=" + value
                 + " (" + callout + ") - old=" + oldValue);

        var st = new JavaStringTokenizer(callout, ";,", false);
        while (st.HasMoreTokens()) // for each callout
        {
            var cmd = st.NextToken().Trim();

            // Detect infinite loop.
            if (activeCallouts.Contains(cmd))
            {
                continue;
            }

            string retValue;
            // FR [1877902]: JSR 223 scripting callouts.
            if (cmd.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
            {
                var rule = MRule.Get(m_vo.ctx, cmd[MRule.SCRIPT_PREFIX.Length..]);
                if (rule is null)
                {
                    retValue = "Callout " + cmd + " not found";
                    Log.Log(LogLevel.Severe, retValue);
                    return retValue;
                }

                if (!(rule.EventType == MRule.EVENTTYPE_Callout
                      && rule.RuleType == MRule.RULETYPE_JSR223ScriptingAPIs))
                {
                    retValue = "Callout " + cmd
                                          + " must be of type JSR 223 and event Callout";
                    Log.Log(LogLevel.Severe, retValue);
                    return retValue;
                }

                // Documented gap: the script engine (javax.script) and MRule.getScriptEngine/setContext are not ported.
                retValue = "Callout Invalid: " + cmd + " (JSR 223 scripting engine not available in the port)";
                Log.Log(LogLevel.Severe, retValue);
                return retValue;
            }

            object? call = null;
            string? method = null;
            var methodStart = cmd.LastIndexOf('.');
            try
            {
                if (methodStart != -1) // no class
                {
                    var className = cmd[..methodStart];
                    var cClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
                                 ?? typeof(GridTab).Assembly.GetType(className, throwOnError: false);
                    if (cClass is not null)
                    {
                        call = Activator.CreateInstance(cClass);
                    }

                    method = cmd[(methodStart + 1)..];
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "class", e);
                return "Callout Invalid: " + cmd + " (" + e + ")";
            }

            if (call is null || method is null || method.Length == 0)
            {
                return "Callout Invalid: " + method;
            }

            try
            {
                activeCallouts.Add(cmd);
                activeCalloutInstance.Add(call);
                retValue = InvokeCallout(call, method, field, value, oldValue);
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "start", e);
                retValue = "Callout Invalid: " + e;
                return retValue;
            }
            finally
            {
                activeCallouts.Remove(cmd);
                activeCalloutInstance.Remove(call);
            }

            if (!global::Compiere.Util.Util.IsEmpty(retValue)) // interrupt on first error
            {
                Log.Severe(retValue);
                return retValue;
            }
        } // for each callout

        return "";
    } // ProcessCallout

    /// <summary>
    /// Invokes the callout's <c>Start</c> method (substitute for <c>((Callout)call).start(...)</c>).
    /// </summary>
    /// <param name="call">Callout instance.</param>
    /// <param name="method">Method name the callout should dispatch to (Java's second argument).</param>
    /// <param name="field">Field.</param>
    /// <param name="value">New value.</param>
    /// <param name="oldValue">Old value.</param>
    /// <returns>The callout's return value.</returns>
    /// <remarks>
    /// The <c>Callout</c> interface is not ported; the port locates the Java-named <c>start</c> method (PascalCase
    /// <c>Start</c> first, since every ported member is PascalCase) with the assumed signature
    /// <c>(IDictionary&lt;string,object?&gt;, string, int, GridTab, GridField, object?, object?)</c>.
    /// </remarks>
    private string InvokeCallout(object call, string method, GridField field, object? value, object? oldValue)
    {
        Type[] signature =
        [
            typeof(IDictionary<string, object?>),
            typeof(string),
            typeof(int),
            typeof(GridTab),
            typeof(GridField),
            typeof(object),
            typeof(object)
        ];
        var target = call.GetType().GetMethod("Start", signature)
                     ?? call.GetType().GetMethod("start", signature);
        if (target is null)
        {
            return "Callout Invalid: " + method;
        }

        var result = target.Invoke(call, new object?[] { m_vo.ctx, method, m_vo.WindowNo, this, field, value, oldValue });
        return result as string ?? "";
    } // InvokeCallout

    /// <summary>Gets the value of the field with <paramref name="columnName"/> (Java <c>getValue(String)</c>).</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetValue(string? columnName)
    {
        if (columnName is null)
        {
            return null;
        }

        var field = m_mTable.GetField(columnName);
        return GetValue(field);
    } // GetValue

    /// <summary>
    /// Gets the boolean value of the field with <paramref name="columnName"/>. When there is no such column, the context
    /// of the current window is checked.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The boolean value, or <see langword="false"/> when the field was not found.</returns>
    public bool GetValueAsBoolean(string? columnName)
    {
        var index = m_mTable.FindColumn(columnName ?? "");
        if (index != -1)
        {
            var oo = m_mTable.GetValueAt(m_currentRow, index);
            if (oo is string stringValue)
            {
                return stringValue == "Y";
            }

            if (oo is bool boolValue)
            {
                return boolValue;
            }
        }

        return Env.GetContext(m_vo.ctx, m_vo.WindowNo, columnName ?? "") == "Y";
    } // GetValueAsBoolean

    /// <summary>Gets the value of a field (Java <c>getValue(GridField)</c>).</summary>
    /// <param name="field">Field.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetValue(GridField? field) => field?.GetValue();

    /// <summary>Gets the value of a field in a row (Java <c>getValue(int, String)</c>).</summary>
    /// <param name="row">Row.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetValue(int row, string columnName)
    {
        var col = m_mTable.FindColumn(columnName);
        if (col == -1)
        {
            return null;
        }

        return m_mTable.GetValueAt(row, col);
    } // GetValue

    /// <summary>Whether the current record is processed (Java <c>isProcessed</c>).</summary>
    public bool IsProcessed() => GetValueAsBoolean("Processed");

    /// <summary>Whether the current record is active (Java <c>isActive</c>).</summary>
    public bool IsActive() => GetValueAsBoolean("IsActive");

    /// <summary>Sets a new value and calls the callout (Java <c>setValue(String, Object)</c>).</summary>
    /// <param name="columnName">Database column name.</param>
    /// <param name="value">Value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string SetValue(string? columnName, object? value)
    {
        if (columnName is null)
        {
            return "NoColumn";
        }

        return SetValue(m_mTable.GetField(columnName), value);
    } // SetValue

    /// <summary>Sets a new value and calls the callout (Java <c>setValue(GridField, Object)</c>).</summary>
    /// <param name="field">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string SetValue(GridField? field, object? value)
    {
        if (field is null)
        {
            return "NoField";
        }

        Log.Fine(field.GetColumnName() + "=" + value + " - Row=" + m_currentRow);

        if (DisplayType.IsID(field.GetDisplayType()) && value is int intValue && intValue < 0)
        {
            value = null;
        }

        var col = m_mTable.FindColumn(field.GetColumnName() ?? "");
        m_mTable.SetValueAt(value, m_currentRow, col, false);
        //
        // ProcessFieldChange is not called here: it is called from GridController.dataStatusChanged.
        return "";
    } // SetValue

    /// <inheritdoc />
    public override string ToString()
    {
        var retValue = "MTab #";
        if (m_vo is not null)
        {
            retValue += m_vo.TabNo + " " + m_vo.Name + " (" + m_vo.AD_Tab_ID + ")";
        }
        else
        {
            retValue += "???";
        }

        return retValue;
    } // ToString
}

/// <summary>
/// Tab Model — part C: navigation and row positioning, table/field access, selection, state-change firing and the
/// private substitutes for the unported <see cref="Env"/>/<see cref="MQuery"/> helpers.
/// </summary>
/// <remarks>
/// Continuation of <c>GridTab.cs</c> (see the type remarks there for the full substitution list). This part also
/// carries two companion types of the Java package that have no port yet and whose only producer is this class:
/// <see cref="StateChangeEvent"/> and <see cref="StateChangeListener"/> (both are plain project types, not Swing).
/// Their signatures are Java's; Java extends <c>java.util.EventObject</c>, the port extends <see cref="EventArgs"/>.
/// </remarks>
public partial class GridTab
{
    /// <summary>The current row (Java <c>getCurrentRow</c>).</summary>
    public int GetCurrentRow()
    {
        if (m_currentRow != VerifyRow(m_currentRow))
        {
            SetCurrentRow(m_mTable.GetRowCount() - 1, true);
        }

        return m_currentRow;
    } // GetCurrentRow

    /// <summary>The current table key id (Java <c>getRecord_ID</c>).</summary>
    public int GetRecord_ID() => m_mTable.GetKeyID(m_currentRow);

    /// <summary>The UUID of the current row (Java <c>getUUID</c>).</summary>
    public string? GetUUID() => m_mTable.GetUUID(m_currentRow);

    /// <summary>The key id of a row (Java <c>getKeyID</c>).</summary>
    /// <param name="row">Row number.</param>
    /// <returns>The key id of the row, or -1 when not found.</returns>
    public int GetKeyID(int row) => m_mTable.GetKeyID(row);

    /// <summary>
    /// Navigates absolutely - go to row (zero based). Does nothing when already on the current row; saves the old row
    /// when required (Java <c>navigate</c>).
    /// </summary>
    /// <param name="targetRow">Target row.</param>
    /// <returns>The current row.</returns>
    public int Navigate(int targetRow)
    {
        // Nothing to do.
        if (targetRow == m_currentRow)
        {
            return m_currentRow;
        }

        Log.Info("Row=" + targetRow);

        // Row range check.
        var newRow = VerifyRow(targetRow);

        // Check if we have old uncommitted data.
        if (!m_mTable.DataSave(newRow, false))
        {
            return m_currentRow;
        }

        // Remove/ignore the new and unchanged row.
        if (m_mTable.IsInserting())
        {
            if (newRow > m_currentRow)
            {
                newRow--;
            }

            DataIgnore();
        }

        // New position.
        return SetCurrentRow(newRow, true);
    } // Navigate

    /// <summary>Navigates relatively - i.e. plus/minus from the current position (Java <c>navigateRelative</c>).</summary>
    /// <param name="rowChange">Row change.</param>
    /// <returns>The current row.</returns>
    public int NavigateRelative(int rowChange) => Navigate(m_currentRow + rowChange);

    /// <summary>Navigates to the current row now (reload) (Java <c>navigateCurrent</c>).</summary>
    /// <returns>The current row.</returns>
    public int NavigateCurrent()
    {
        Log.Info("Row=" + m_currentRow);
        return SetCurrentRow(m_currentRow, true);
    } // NavigateCurrent

    /// <summary>
    /// Row range check (Java package-visible <c>verifyRow</c>; <c>internal</c> here).
    /// </summary>
    /// <param name="targetRow">Target row.</param>
    /// <returns>The checked row, or -1 when the table is closed or empty.</returns>
    internal int VerifyRow(int targetRow)
    {
        var newRow = targetRow;
        // Table open?
        if (!m_mTable.IsOpen())
        {
            return -1;
        }

        // Row count.
        var rows = GetRowCount();
        if (rows == 0)
        {
            Log.Fine("No Rows");
            return -1;
        }

        if (newRow >= rows)
        {
            newRow = rows - 1;
            Log.Fine("Set to max Row: " + newRow);
        }
        else if (newRow < 0)
        {
            newRow = 0;
            Log.Fine("Set to first Row");
        }

        return newRow;
    } // VerifyRow

    /// <summary>
    /// Sets the current row and loads the data into the fields; loads nulls when there is no row (Java private
    /// <c>setCurrentRow(int, boolean)</c>).
    /// </summary>
    /// <param name="newCurrentRow">New current row in the table, not the page.</param>
    /// <param name="fireEvents">Fire events.</param>
    /// <returns>The current row.</returns>
    private int SetCurrentRow(int newCurrentRow, bool fireEvents)
    {
        var oldCurrentRow = m_currentRow;
        m_currentRow = VerifyRow(newCurrentRow);
        Log.Fine("Row=" + m_currentRow + " - fire=" + fireEvents);

        // Update field values.
        var size = m_mTable.GetColumnCount();
        for (var i = 0; i < size; i++)
        {
            var mField = m_mTable.GetField(i)!;
            // Get the value from the table.
            if (m_currentRow >= 0)
            {
                var value = m_mTable.GetValueAt(m_currentRow, i);
                mField.SetValue(value, m_mTable.IsInserting());

                // ADEMPIERE-120 - Reset of default values on new records.
                // The state of the context can be undefined when setCurrentRow is called which can result in
                // unpredictable behaviour. On record insertion, the call to mField.validateValue() happens later in
                // dataNew(). Thanks to Angelo Dabalà for catching and diagnosing the issue.
                // Java has mField.validateValue() commented out here.
            }
            else
            {
                // No rows - set to a reasonable value - not updateable.
                // CarlosRuiz - globalqss [ 1881480 ] Navigation problem between tabs: the implementation of linking
                // with window context variables is very weak; be careful when defining a column in a detail tab with
                // a field with the same column name as some of the links of the tabs above, as this can cause bad
                // behaviour of linking. Keys set their value and update the context.
                if (mField.IsKey())
                {
                    mField.SetValueAndUpdateContext();
                }
                else
                {
                    mField.SetValue();
                }
            }
        }

        LoadDependentInfo();

        m_mTable.SetCurrentRow(m_currentRow);

        if (!fireEvents) // prevents informing twice
        {
            return m_currentRow;
        }

        // Inform VTable/.. -> rowChanged.
        FirePropertyChange(oldCurrentRow, m_currentRow);

        // Check the last data-status event.
        var since = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - m_lastDataStatusEventTime;
        if (since <= 500 && m_lastDataStatusEvent is not null)
        {
            m_DataStatusEvent = m_lastDataStatusEvent;
        }

        // Inform APanel/.. -> data status with row updated.
        var dataStatusEvent = m_DataStatusEvent;
        if (dataStatusEvent is null)
        {
            dataStatusEvent = new DataStatusEvent(this, GetRowCount(),
                m_mTable.IsInserting(), // changed
                IsAutoCommit(Env.GetCtx(), m_vo.WindowNo), m_mTable.IsInserting());
            dataStatusEvent.AD_Table_ID = m_vo.AD_Table_ID;
            m_DataStatusEvent = dataStatusEvent;
        }

        //
        dataStatusEvent.SetCurrentRow(m_currentRow);
        var status = dataStatusEvent.GetAD_Message();
        if (string.IsNullOrEmpty(status))
        {
            dataStatusEvent.SetInfo(DEFAULT_STATUS_MESSAGE, null, false, false);
        }

        FireDataStatusChanged(dataStatusEvent);

        // Reset.
        m_DataStatusEvent = null;

        return m_currentRow;
    } // SetCurrentRow

    /// <summary>Sets the current row - used for deleteSelection (Java public <c>setCurrentRow(int)</c>).</summary>
    /// <param name="row">Row.</param>
    public void SetCurrentRow(int row) => SetCurrentRow(row, true);

    /// <summary>The row count (Java <c>getRowCount</c>); waits briefly while the table model is loading.</summary>
    public int GetRowCount()
    {
        var count = m_mTable.GetRowCount();
        // Wait a bit if currently loading.
        if (count == 0 && m_mTable.IsLoading())
        {
            try
            {
                Thread.Sleep(100); // .1 sec
            }
            catch (Exception)
            {
                // Java ignores the interruption here as well.
            }

            count = m_mTable.GetRowCount();
        }

        return count;
    } // GetRowCount

    /// <summary>The column/field count (Java <c>getFieldCount</c>).</summary>
    public int GetFieldCount() => m_mTable.GetColumnCount();

    /// <summary>The field by index (Java <c>getField(int)</c>).</summary>
    /// <param name="index">Index.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public GridField? GetField(int index) => index >= 0 ? m_mTable.GetField(index) : null;

    /// <summary>The field by database column name (Java <c>getField(String)</c>).</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public GridField? GetField(string? columnName) => columnName is null ? null : m_mTable.GetField(columnName);

    /// <summary>All fields (Java <c>getFields</c>).</summary>
    public GridField[] GetFields() => m_mTable.GetFields();

    /// <summary>
    /// Switches the line/seqNo of two rows (Java <c>switchRows</c>).
    /// </summary>
    /// <param name="from">Row index.</param>
    /// <param name="to">Row index.</param>
    /// <param name="sortColumn">Column index of the sort column.</param>
    /// <param name="ascending">Sorting mode.</param>
    public void SwitchRows(int from, int to, int sortColumn, bool ascending)
    {
        Log.Fine(from + " - " + to + " - " + sortColumn + " - " + ascending);
        // Nothing to do.
        if (from == to)
        {
            Log.Finest("nothing to do - from == to");
            return;
        }

        // Check if the lines are editable.
        if (!(m_mTable.IsRowEditable(from) && m_mTable.IsRowEditable(to)))
        {
            Log.Finest("row not editable - return");
            return;
        }

        // Row range check.
        to = VerifyRow(to);
        if (to == -1)
        {
            Log.Finest("Row range check - return");
            return;
        }

        // Check if we have old uncommitted data.
        m_mTable.DataSave(to, false);

        // Find the line column.
        var lineCol = m_mTable.FindColumn("Line");
        if (lineCol == -1)
        {
            lineCol = m_mTable.FindColumn("SeqNo");
        }

        if (lineCol == -1)
        {
            // No Line, no SeqNo.
            return;
        }

        // Get the line/seq numbers.
        int lineNoCurrentRow;
        int lineNoNextRow;
        var fromValue = m_mTable.GetValueAt(from, lineCol);
        var toValue = m_mTable.GetValueAt(to, lineCol);
        if (fromValue is int fromInt && toValue is int toInt)
        {
            lineNoCurrentRow = fromInt;
            lineNoNextRow = toInt;
        }
        else if (fromValue is decimal fromDecimal && toValue is decimal toDecimal)
        {
            lineNoCurrentRow = (int)fromDecimal;
            lineNoNextRow = (int)toDecimal;
        }
        else
        {
            Log.Fine("unknown value format - return");
            return;
        }

        // Don't sort special lines like taxes.
        if (lineNoCurrentRow >= 9900 || lineNoNextRow >= 9900)
        {
            Log.Fine("don't sort - might be special lines");
            return;
        }

        // Switch the line numbers and save the new values.
        m_mTable.SetValueAt(lineNoCurrentRow, to, lineCol);
        SetCurrentRow(to, false);
        m_mTable.DataSave(true);
        m_mTable.SetValueAt(lineNoNextRow, from, lineCol);
        SetCurrentRow(from, false);
        m_mTable.DataSave(true);

        // Resort.
        if (sortColumn != -1)
        {
            m_mTable.Sort(sortColumn, ascending);
        }
        else
        {
            m_mTable.Sort(lineCol, true);
        }

        Navigate(to);
    } // SwitchRows

    /// <summary>Fires a state-change event (Java <c>fireStateChangeEvent</c>).</summary>
    /// <param name="e">Event.</param>
    private void FireStateChangeEvent(StateChangeEvent e)
    {
        StateChangeListener[] listeners;
        lock (m_stateChangeListeners)
        {
            listeners = [.. m_stateChangeListeners];
        }

        if (listeners.Length == 0)
        {
            return;
        }

        foreach (var listener in listeners)
        {
            listener.StateChange(e);
        }
    } // FireStateChangeEvent

    /// <summary>The list of all tabs included in this tab (Java <c>getIncludedTabs</c>).</summary>
    public List<GridTab> GetIncludedTabs()
    {
        var list = new List<GridTab>(1);
        foreach (var field in GetFields())
        {
            var includedTabId = field.GetIncluded_Tab_ID();
            if (includedTabId > 0)
            {
                for (var i = 0; i < m_window.GetTabCount(); i++)
                {
                    // Java dereferences the tab unconditionally; the peer method is documented to return null for an
                    // out-of-range index, so the null-forgiving operator keeps the Java dereference semantics.
                    var detailTab = m_window.GetTab(i)!;
                    if (detailTab.GetAD_Tab_ID() == includedTabId)
                    {
                        list.Add(detailTab);
                        break;
                    }
                }
            }
        }

        return list;
    } // GetIncludedTabs

    /// <summary>
    /// The tab number of the parent tab (Java <c>getParentTabNo</c>; BF [ 2910358 ], BF [ADEMPIERE-369]).
    /// </summary>
    /// <returns>The parent tab number.</returns>
    private int GetParentTabNo()
    {
        var tabNo = m_vo.TabNo;
        var currentLevel = m_vo.TabLevel;
        // The parent level should be at least one level below. Consider that the level of the current tab could be set
        // to anything.
        var parentLevel = currentLevel - 1;

        if (parentLevel < 0)
        {
            return tabNo;
        }

        // The parent is the first currentLevel tab with a level equal to or below the parentLevel. Also can't go lower
        // than tab number 0.
        while (parentLevel < currentLevel && tabNo > 0)
        {
            tabNo--;
            currentLevel = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, tabNo, CTX_TabLevel);
        }

        return tabNo;
    } // GetParentTabNo

    /// <summary>The table name, for PO conventions (Java <c>get_TableName</c>).</summary>
    public string? Get_TableName() => GetTableName();

    /// <summary>The parent tab, or <see langword="null"/> (Java <c>getParentTab</c>).</summary>
    public GridTab? GetParentTab()
    {
        var parentTabNo = GetParentTabNo();
        if (parentTabNo < 0 || parentTabNo == m_vo.TabNo)
        {
            return null;
        }

        return m_window.GetTab(parentTabNo);
    }

    /// <summary>Adds a row to the selection (Java <c>addToSelection</c>).</summary>
    /// <param name="rowIndex">Row index.</param>
    public void AddToSelection(int rowIndex)
    {
        if (!selection.Contains(rowIndex))
        {
            selection.Add(rowIndex);
        }
    }

    /// <summary>The value object of this tab (Java <c>getM_vo</c>).</summary>
    public GridTabVO GetM_vo() => m_vo;

    /// <summary>Removes a row from the selection (Java <c>removeFromSelection</c>).</summary>
    /// <param name="rowIndex">Row index.</param>
    /// <returns><see langword="true"/> when the row was selected.</returns>
    public bool RemoveFromSelection(int rowIndex) => selection.Remove(rowIndex);

    /// <summary>The selected rows (Java <c>getSelection</c>).</summary>
    public int[] GetSelection() => [.. selection];

    /// <summary>Whether a row is selected (Java <c>isSelected</c>).</summary>
    /// <param name="rowIndex">Row index.</param>
    public bool IsSelected(int rowIndex) => selection.Contains(rowIndex);

    /// <summary>Clears the selection (Java <c>clearSelection</c>).</summary>
    public void ClearSelection() => selection.Clear();

    /// <summary>Whether the current row is a new row (Java <c>isNew</c>).</summary>
    public bool IsNew() => IsOpen() && GetCurrentRow() >= 0 && GetCurrentRow() == m_mTable.GetNewRow();

    /// <summary>Sets the quick-entry flag (Java <c>setQuickEntry</c>).</summary>
    /// <param name="isQuickEntry">Quick entry.</param>
    public void SetQuickEntry(bool isQuickEntry) => m_isQuickEntry = isQuickEntry;

    /// <summary>Whether quick entry is active (Java <c>isQuickEntry</c>).</summary>
    public bool IsQuickEntry() => m_isQuickEntry;

    /// <summary>Sets the current column - used for deleteSelection (Java <c>setCurrentCol</c>).</summary>
    /// <param name="col">Column.</param>
    public void SetCurrentCol(int col) => m_currentCol = col;

    /// <summary>The current column (Java <c>getCurrentCol</c>).</summary>
    public int GetCurrentCol() => m_currentCol;

    /// <summary>The parent column id (Java <c>getParent_Column_ID</c>).</summary>
    public int GetParent_Column_ID() => m_vo.Parent_Column_ID;

    /// <summary>
    /// Writes a tab-context value (substitute for the unported <c>Env.setContext(ctx, WindowNo, TabNo, context, value)</c>).
    /// </summary>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; a <see langword="null"/> is stored as <c>"0"</c> for an <c>_ID</c> key, else <c>""</c>
    /// (Java behaviour).</param>
    private void SetTabContext(int windowNo, int tabNo, string context, string? value)
    {
        value ??= context.EndsWith("_ID", StringComparison.Ordinal) ? "0" : "";
        m_vo.ctx[windowNo + "|" + tabNo + "|" + context] = value;
    } // SetTabContext

    /// <summary>
    /// Writes a window-context value (substitute for the unported <c>Env.setContext(ctx, WindowNo, context, value)</c>).
    /// </summary>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; a <see langword="null"/> is stored as <c>"0"</c> for an <c>_ID</c> key, else <c>""</c>.</param>
    private void SetWindowContext(int windowNo, string context, string? value)
    {
        value ??= context.EndsWith("_ID", StringComparison.Ordinal) ? "0" : "";
        m_vo.ctx[windowNo + "|" + context] = value;
    } // SetWindowContext

    /// <summary>
    /// Clears the tab context (substitute for the unported <c>Env.clearTabContext(ctx, WindowNo, TabNo)</c>).
    /// </summary>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    private void ClearTabContext(int windowNo, int tabNo)
    {
        var ctx = m_vo.ctx;
        var prefix = windowNo + "|" + tabNo + "|";
        var keep = prefix + "_TabInfo";
        var keys = new List<string>();
        foreach (var key in ctx.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal)
                && !key.StartsWith(keep, StringComparison.Ordinal))
            {
                keys.Add(key);
            }
        }

        foreach (var key in keys)
        {
            ctx.Remove(key);
        }
    } // ClearTabContext

    /// <summary>Whether the context's auto-commit flag is set (substitute for the unported
    /// <c>Env.isAutoCommit(ctx, WindowNo)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    private static bool IsAutoCommit(IDictionary<string, object?> ctx, int windowNo)
        => Env.GetContext(ctx, windowNo, "AutoCommit", false) == "Y";

    /// <summary>
    /// Formats a context value as an SQL number literal (substitute for the unported
    /// <c>DB.TO_NUMBER(BigDecimal, DisplayType.ID)</c>).
    /// </summary>
    /// <param name="value">Value.</param>
    /// <returns>The plain invariant number, which is what Java's <c>TO_NUMBER</c> returns for
    /// <c>DisplayType.ID</c>.</returns>
    private static string ToNumber(string value)
        => decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture)
            .ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads a single string value (substitute for the unported <c>DB.getSQLValueString</c>).
    /// </summary>
    /// <param name="sql">SQL statement.</param>
    /// <param name="parameters">Positional parameters.</param>
    /// <returns>The value, or <see langword="null"/> (Java logs the error and returns null).</returns>
    /// <remarks>
    /// The ported <see cref="DB"/> slice exposes only <see cref="DB.GetSQLValueStringEx"/>, which throws on error; this
    /// wrapper adds Java's <c>getSQLValueString</c> behaviour (log <see cref="LogLevel.Severe"/>, return
    /// <see langword="null"/>). It should be deleted once <see cref="DB"/> gains the non-throwing overload.
    /// </remarks>
    private string? GetSQLValueString(string sql, params object?[] parameters)
    {
        try
        {
            return DB.GetSQLValueStringEx(null, sql, parameters);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            return null;
        }
    }

    /// <summary>The <c>MQuery.SetColumnName(int, String)</c> setter, resolved once by reflection.</summary>
    /// <remarks>
    /// Java's <c>MQuery.setColumnName(int, String)</c> is package-visible and <c>GridTab</c> lives in the same package;
    /// the ported <see cref="MQuery"/> declares it <c>protected</c>, which C# does not allow across classes, so the exact
    /// setter is invoked reflectively on the caller's instance (no copy, same observable mutation).
    /// </remarks>
    private static readonly MethodInfo SetColumnNameMethod =
        typeof(MQuery).GetMethod("SetColumnName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new MissingMethodException("MQuery", "SetColumnName");

    /// <summary>Sets the column name of a query restriction (see <see cref="SetColumnNameMethod"/>).</summary>
    /// <param name="query">Query to mutate.</param>
    /// <param name="index">Restriction index.</param>
    /// <param name="columnName">Column name.</param>
    private static void SetQueryColumnName(MQuery query, int index, string columnName)
        => SetColumnNameMethod.Invoke(query, new object?[] { index, columnName });

    /// <summary>
    /// Replaces global or window context <c>@tag@</c> tokens with their actual values. Substitute for the unported
    /// <c>Env.parseContext(ctx, WindowNo, value, onlyWindow, ignoreUnparsable=false)</c>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window.</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="onlyWindow">When <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a token cannot be parsed.</returns>
    /// <remarks>The exact body of the Java method (it only needs <see cref="Env.GetContext"/>); the same temporary
    /// substitute is already carried by <c>MLookup</c>, <c>MLookupFactory</c> and <c>ReportEngine</c>. It should be
    /// deleted once <see cref="Env"/> gains <c>ParseContext</c>.</remarks>
    private string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant: an odd number of @ could be an email address.
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            return value;
        }

        var inStr = value;
        var outStr = new System.Text.StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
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
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; // token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with context

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    } // ParseContext
}


/// <summary>
/// Payload of the bound-property change (substitute for <c>java.beans.PropertyChangeEvent</c>).
/// </summary>
/// <remarks>
/// Java raises <c>PropertyChangeEvent("CurrentRow", oldRow, newRow)</c> through <c>PropertyChangeSupport</c>; the port
/// raises <see cref="GridTab.PropertyChange"/> with this payload. Java's <c>PropertyChangeEvent</c> also carries a
/// <c>propagationId</c>, which no ADempiere listener reads, so it is not modelled.
/// </remarks>
public sealed class PropertyChangeEventArgs : EventArgs
{
    /// <summary>Creates the payload.</summary>
    /// <param name="propertyName">Property name (e.g. <see cref="GridTab.PROPERTY"/>).</param>
    /// <param name="oldValue">Old value.</param>
    /// <param name="newValue">New value.</param>
    public PropertyChangeEventArgs(string propertyName, object? oldValue, object? newValue)
    {
        PropertyName = propertyName;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>The name of the changed property.</summary>
    public string PropertyName { get; }

    /// <summary>The old value.</summary>
    public object? OldValue { get; }

    /// <summary>The new value.</summary>
    public object? NewValue { get; }
}
