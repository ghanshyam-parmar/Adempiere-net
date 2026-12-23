using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Window Model: owns the window's tabs and drives their loading, querying and event wiring.
/// Port of <c>org.compiere.model.GridWindow</c> (<c>org.compiere.model</c> → <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Swing / AWT / HTML substitutions (no Swing, AWT or ECX type is referenced):</b></para>
/// <list type="bullet">
/// <item><description><c>getImage()</c> (returns <c>java.awt.Image</c>), <c>getIcon()</c> (returns
/// <c>javax.swing.Icon</c>) and <c>getWindowSize()</c> (returns <c>java.awt.Dimension</c>) are omitted: the port has no
/// raster/icon/dimension type, and the ported <see cref="MImage"/> already omits <c>getImage</c>/<c>getIcon</c> in favour
/// of <see cref="MImage.GetData"/> (the bytes). Callers that need the image read
/// <c>MImage.Get(ctx, GetAD_Window_ID()-image).GetData()</c>; the window size is available from the value object's
/// <c>WinWidth</c>/<c>WinHeight</c> fields.</description></item>
/// <item><description><c>getHelpDoc(boolean javaClient)</c> builds a <c>WebDoc</c> out of <c>org.adempiere.legacy.apache.ecs</c>
/// HTML elements; neither <c>WebDoc</c> nor the ECX tag library is ported, so the method is omitted (it is a browser help
/// page generator with no model logic).</description></item>
/// <item><description><c>implements java.io.Serializable</c> and <c>serialVersionUID</c> are not carried over (same rule as
/// <c>MLookup</c>/<c>GridTab</c>).</description></item>
/// </list>
/// <para><b>Other mechanical mappings:</b> Java <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>HashSet</c> →
/// <see cref="HashSet{T}"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>PreparedStatement</c>/<c>ResultSet</c>
/// → <c>DB.PrepareStatement</c> plus a <see cref="System.Data.Common.DbDataReader"/> released by <c>using</c>, read with
/// the <see cref="JdbcRead"/> accessors; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</para>
/// <para><b>Peer assumptions (same Stage4 batch):</b> <see cref="GridWindowVO"/>/<see cref="GridTabVO"/> keep Java's public
/// field names (<c>ctx</c>, <c>WindowNo</c>, <c>AD_Window_ID</c>, <c>Name</c>, <c>Description</c>, <c>Help</c>,
/// <c>WindowType</c>, <c>AD_Image_ID</c>, <c>AD_Color_ID</c>, <c>WinWidth</c>/<c>WinHeight</c>, <c>IsSOTrx</c>,
/// <c>Tabs</c>) plus the static factory <see cref="GridWindowVO.Create(IDictionary{string,object?},int,int)"/>, and
/// <see cref="GridTab"/> exposes the Java members as PascalCase methods with <see cref="GridTab.Dispose"/>,
/// <see cref="GridTab.GetMTable"/>, <see cref="GridTab.GetParentColumnNames"/>, <see cref="GridTab.SetLinkColumnName"/>,
/// <see cref="GridTab.GetKeyColumnName"/>, <see cref="GridTab.GetLinkColumnName"/>, <see cref="GridTab.InitTab"/>,
/// <see cref="GridTab.EnableEvents"/>, <see cref="GridTab.Query(bool,int,int)"/>, <see cref="GridTab.GetRowCount"/>,
/// <see cref="GridTab.Navigate"/>.</para>
/// <para><b>Kept Java detail:</b> the <c>ctx</c> argument of the static <c>get</c> factories is unused in Java too (the
/// value object is created from <c>Env.getCtx()</c>); it is kept for API compatibility and documented here.</para>
/// <para><b>Documented deviation:</b> <see cref="GetModelUpdated"/> null-guards each <c>MAX(Updated)</c> value; Java would
/// throw a <c>NullPointerException</c> when the first <c>MAX()</c> is SQL NULL. The SQL text and the "maximum of the five
/// timestamps" logic are unchanged.</para>
/// </remarks>
public class GridWindow
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridWindow));

    /// <summary>Value object (Java <c>m_vo</c>).</summary>
    private GridWindowVO m_vo = null!;

    /// <summary>Use a virtual table (Java <c>m_virtual</c>).</summary>
    private readonly bool m_virtual;

    /// <summary>Tabs (Java <c>m_tabs</c>).</summary>
    private List<GridTab> m_tabs = [];

    /// <summary>Model last updated (Java <c>m_modelUpdated</c>).</summary>
    private DateTime? m_modelUpdated;

    /// <summary>Initialized tabs (Java <c>initTabs</c>).</summary>
    private readonly HashSet<GridTab> initTabs = [];

    /// <summary>Gets the grid window for a window id (Java <c>get(ctx, WindowNo, AD_Window_ID)</c>).</summary>
    /// <param name="ctx">Context (unused, exactly as in Java - the value object uses <see cref="Env.GetCtx"/>).</param>
    /// <param name="WindowNo">Window number for the context.</param>
    /// <param name="AD_Window_ID">Window id.</param>
    /// <returns>The window, or <see langword="null"/> when not found.</returns>
    public static GridWindow? Get(IDictionary<string, object?> ctx, int WindowNo, int AD_Window_ID)
        => Get(ctx, WindowNo, AD_Window_ID, false);

    /// <summary>Gets the grid window for a window id (Java <c>get(ctx, WindowNo, AD_Window_ID, virtual)</c>).</summary>
    /// <param name="ctx">Context (unused, exactly as in Java - the value object uses <see cref="Env.GetCtx"/>).</param>
    /// <param name="WindowNo">Window number for the context.</param>
    /// <param name="AD_Window_ID">Window id.</param>
    /// <param name="virtual">Use a virtual table.</param>
    /// <returns>The window, or <see langword="null"/> when not found.</returns>
    public static GridWindow? Get(IDictionary<string, object?> ctx, int WindowNo, int AD_Window_ID, bool @virtual)
    {
        Log.Config("Window=" + WindowNo + ", AD_Window_ID=" + AD_Window_ID);
        var mWindowVO = GridWindowVO.Create(Env.GetCtx(), WindowNo, AD_Window_ID);
        if (mWindowVO is null)
        {
            return null;
        }

        return new GridWindow(mWindowVO, @virtual);
    } // Get

    /// <summary>Creates the window model from a value object (Java <c>GridWindow(GridWindowVO)</c>).</summary>
    /// <param name="vo">Value object.</param>
    public GridWindow(GridWindowVO vo)
        : this(vo, false)
    {
    }

    /// <summary>Creates the window model from a value object (Java <c>GridWindow(GridWindowVO, boolean)</c>).</summary>
    /// <param name="vo">Value object.</param>
    /// <param name="virtual">Use a virtual table.</param>
    public GridWindow(GridWindowVO vo, bool @virtual)
    {
        m_vo = vo;
        m_virtual = @virtual;
        if (LoadTabData())
        {
            EnableEvents();
        }
    } // GridWindow

    /// <summary>Disposes the window and all its tabs (Java <c>dispose</c>).</summary>
    public void Dispose()
    {
        Log.Info("AD_Window_ID=" + m_vo.AD_Window_ID);
        for (var i = 0; i < GetTabCount(); i++)
        {
            // Java dereferences the tab unconditionally (getTab is in range here).
            GetTab(i)!.Dispose();
        }

        m_tabs.Clear();
        m_tabs = null!;
    } // Dispose

    /// <summary>
    /// Load is complete; returns when the async load of every tab is complete. Used for performance tests (Java
    /// <c>loadCompete</c>).
    /// </summary>
    public void LoadCompete()
    {
        // For all tabs.
        for (var i = 0; i < GetTabCount(); i++)
        {
            GetTab(i)!.GetMTable().LoadComplete();
        }
    } // LoadCompete

    /// <summary>
    /// Gets the tab data and creates the tab models (Java <c>loadTabData</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the tabs were loaded.</returns>
    private bool LoadTabData()
    {
        Log.Config("");

        var tabVOs = m_vo.Tabs;
        if (tabVOs is null)
        {
            return false;
        }

        foreach (var mTabVO in tabVOs)
        {
            if (mTabVO is not null)
            {
                var mTab = new GridTab(mTabVO, this, m_virtual);
                m_tabs.Add(mTab);
            }
        } // for all tabs

        return true;
    } // LoadTabData

    /// <summary>Whether a tab is initialized (Java <c>isTabInitialized</c>).</summary>
    /// <param name="index">Tab index.</param>
    /// <returns><see langword="true"/> when initialized.</returns>
    public bool IsTabInitialized(int index)
    {
        var mTab = m_tabs[index];
        return initTabs.Contains(mTab);
    }

    /// <summary>
    /// Initializes a tab and resolves its link column (Java <c>initTab(int)</c>).
    /// </summary>
    /// <param name="index">Tab index.</param>
    public void InitTab(int index)
    {
        var mTab = m_tabs[index];
        if (initTabs.Contains(mTab))
        {
            return;
        }

        mTab.InitTab(false);
        // Set link column.
        if (mTab.GetLinkColumnName().Length == 0)
        {
            var parents = mTab.GetParentColumnNames();
            // No parent - no link.
            if (parents.Count == 0)
            {
                // Nothing to do (Java's empty statement).
            }
            // Standard case.
            else if (parents.Count == 1)
            {
                mTab.SetLinkColumnName(parents[0]);
            }
            else
            {
                // More than one parent: search prior tabs for the "right parent".
                for (var i = 0; i < index; i++)
                {
                    // We have a tab.
                    var tab = m_tabs[i];
                    var tabKey = tab.GetKeyColumnName(); // may be ""
                    // Look, if one of our parents is the key of that tab.
                    foreach (var parent in parents)
                    {
                        if (parent == tabKey)
                        {
                            mTab.SetLinkColumnName(parent);
                            break;
                        }

                        // The tab could have more than one key, look into their parents.
                        if (tabKey.Length == 0)
                        {
                            foreach (var tabParent in tab.GetParentColumnNames())
                            {
                                if (parent == tabParent)
                                {
                                    mTab.SetLinkColumnName(parent);
                                    break;
                                }
                            }
                        }
                    } // for all parents
                } // for all previous tabs
            } // parents.Count > 1
        } // set link column

        mTab.SetLinkColumnName(null); // overwrites, if AD_Column_ID exists
        //
        initTabs.Add(mTab);
    } // InitTab

    /// <summary>The color id of the window (Java <c>getColorId</c>).</summary>
    public int GetColorId() => m_vo.AD_Color_ID;

    /// <summary>Whether this is a sales-order transaction window (Java <c>isSOTrx</c>).</summary>
    public bool IsSOTrx() => m_vo.IsSOTrx;

    /// <summary>
    /// Opens and queries the first tab (events should be enabled) and gets the first row (Java <c>query</c>).
    /// </summary>
    public void Query()
    {
        Log.Info("");
        var tab = GetTab(0)!;
        tab.Query(false, 0, 0);
        if (tab.GetRowCount() > 0)
        {
            tab.Navigate(0);
        }
    } // Query

    /// <summary>Enables the data events of all tabs (Java <c>enableEvents</c>).</summary>
    private void EnableEvents()
    {
        for (var i = 0; i < GetTabCount(); i++)
        {
            GetTab(i)!.EnableEvents();
        }
    } // EnableEvents

    /// <summary>The number of tabs (Java <c>getTabCount</c>).</summary>
    public int GetTabCount() => m_tabs.Count;

    /// <summary>The i-th tab, or <see langword="null"/> when not valid (Java <c>getTab</c>).</summary>
    /// <param name="i">Index.</param>
    /// <returns>The tab, or <see langword="null"/>.</returns>
    public GridTab? GetTab(int i)
    {
        if (i < 0 || i + 1 > m_tabs.Count)
        {
            return null;
        }

        return m_tabs[i];
    } // GetTab

    /// <summary>The index of a tab (Java <c>getTabIndex</c>).</summary>
    /// <param name="tab">Tab.</param>
    /// <returns>The index, or -1.</returns>
    public int GetTabIndex(GridTab tab) => m_tabs.IndexOf(tab);

    /// <summary>The window id (Java <c>getAD_Window_ID</c>).</summary>
    public int GetAD_Window_ID() => m_vo.AD_Window_ID;

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    public int GetWindowNo() => m_vo.WindowNo;

    /// <summary>The name (Java <c>getName</c>).</summary>
    public string GetName() => m_vo.Name;

    /// <summary>The description (Java <c>getDescription</c>).</summary>
    public string GetDescription() => m_vo.Description;

    /// <summary>The help text (Java <c>getHelp</c>).</summary>
    public string GetHelp() => m_vo.Help;

    /// <summary>The window type (Java <c>getWindowType</c>).</summary>
    public string GetWindowType() => m_vo.WindowType;

    /// <summary>Whether this is a transaction window (Java <c>isTransaction</c>).</summary>
    public bool IsTransaction() => m_vo.WindowType == GridWindowVO.WINDOWTYPE_TRX;

    /// <inheritdoc />
    public override string ToString()
        => "MWindow[" + m_vo.WindowNo + "," + m_vo.Name + " (" + m_vo.AD_Window_ID + ")]";

    /// <summary>
    /// The last-updated timestamp of the window model (window, tab, table, field and column rows) (Java
    /// <c>getModelUpdated</c>).
    /// </summary>
    /// <param name="recalc">Recalculate again.</param>
    /// <returns>The maximum update timestamp, or <see langword="null"/>.</returns>
    public DateTime? GetModelUpdated(bool recalc)
    {
        if (recalc || m_modelUpdated is null)
        {
            const string Sql = "SELECT MAX(w.Updated), MAX(t.Updated), MAX(tt.Updated), MAX(f.Updated), MAX(c.Updated) "
                               + "FROM AD_Window w"
                               + " INNER JOIN AD_Tab t ON (w.AD_Window_ID=t.AD_Window_ID)"
                               + " INNER JOIN AD_Table tt ON (t.AD_Table_ID=tt.AD_Table_ID)"
                               + " INNER JOIN AD_Field f ON (t.AD_Tab_ID=f.AD_Tab_ID)"
                               + " INNER JOIN AD_Column c ON (f.AD_Column_ID=c.AD_Column_ID) "
                               + "WHERE w.AD_Window_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(Sql, [GetAD_Window_ID()], null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    m_modelUpdated = JdbcRead.GetTimestamp(rs, 0); // Window
                    var ts = JdbcRead.GetTimestamp(rs, 1); // Tab
                    if (ts is not null && m_modelUpdated is not null && ts > m_modelUpdated)
                    {
                        m_modelUpdated = ts;
                    }

                    ts = JdbcRead.GetTimestamp(rs, 2); // Table
                    if (ts is not null && m_modelUpdated is not null && ts > m_modelUpdated)
                    {
                        m_modelUpdated = ts;
                    }

                    ts = JdbcRead.GetTimestamp(rs, 3); // Field
                    if (ts is not null && m_modelUpdated is not null && ts > m_modelUpdated)
                    {
                        m_modelUpdated = ts;
                    }

                    ts = JdbcRead.GetTimestamp(rs, 4); // Column
                    if (ts is not null && m_modelUpdated is not null && ts > m_modelUpdated)
                    {
                        m_modelUpdated = ts;
                    }
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, Sql, e);
            }
        }

        return m_modelUpdated;
    } // GetModelUpdated
} // GridWindow
