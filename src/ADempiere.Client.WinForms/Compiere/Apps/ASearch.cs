using Compiere.Grid;
using Compiere.Model;
using Compiere.Print;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application search: shows the popup of the user queries stored for a tab (or the last one), opens the Find dialog or applies a
/// stored query to the grid/report. Port of <c>org.compiere.apps.ASearch</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>add(String)</c> → a <see cref="CMenuItem"/> added to
/// <see cref="ToolStrip.Items"/>, <c>addActionListener</c> → the item's <see cref="ToolStripItem.Click"/> event.
/// <c>m_popup.show(invoker, 0, invoker.getHeight())</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/> below the
/// invoker; <c>isShowing()</c> → <see cref="Control.Visible"/>; <c>setCursor</c> → <see cref="Control.Cursor"/>.</item>
/// <item><c>JComponent</c> → <see cref="Control"/> (the ported popup owner is a control); <c>Frame</c> → <see cref="Form"/>;
/// <c>Viewer</c>/<c>ReportEngine</c>/<c>GridController</c>/<c>GridTab</c>/<c>GridField</c>/<c>MUserQuery</c>/<c>MQuery</c> →
/// the ported classes of the same names.</item>
/// <item><c>AppsAction</c> → the ported <see cref="AppsAction"/>; <c>getButton()</c> → <see cref="AppsAction.GetButton"/> (which
/// is nullable in the port), <c>setPressed</c> → <see cref="AppsAction.SetPressed"/>.</item>
/// <item><c>Env.getFrame(m_owner)</c> (not ported) → the owner form itself: the Java call only asks a container for its owning
/// frame and <c>m_owner</c> already is that frame.</item>
/// <item><c>ArrayList&lt;KeyNamePair&gt;</c> → <see cref="List{T}"/>; <c>KeyNamePair.toString()</c> →
/// <see cref="NamePair.ToString()"/> (the name); <c>getName()</c>/<c>getKey()</c> → <see cref="NamePair.Name"/>/
/// <see cref="KeyNamePair.Key"/>.</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed"/><c>(string, Control?)</c>; <c>e.getActionCommand()</c> is the menu
/// item's text, which is what Java's action command was for an item created from a string.</item>
/// <item><b>Java quirks kept</b>: the second constructor does not assign <c>m_title</c> (the <c>title</c> parameter is unused
/// there), so a Find opened from it has no title — the port keeps that; and when stored queries exist but the invoker is not
/// showing, Java launches the <b>last</b> stored query (the <c>pp</c> left over from the loop) instead of the search dialog —
/// the port keeps that behaviour too.</item>
/// <item>Two Java fields are only read when their collaborators exist (<c>m_gt</c>/<c>m_gc</c> are <c>null</c> in the second
/// constructor, <c>m_reportEngine</c> in the first); the port keeps the same <see langword="null"/> tests.</item>
/// </list>
/// <para>All Java members are ported: both constructors, <c>m_popup</c>, <c>m_list</c>, every field, <c>getSearchTargets</c>,
/// <c>actionPerformed</c>, <c>launchSearch</c>, <c>find</c>, <c>filter</c> and <c>getQuery</c>. The class has no constant and no
/// nested type.</para>
/// </remarks>
public class ASearch
{
    /// <summary>The popup (Java <c>m_popup</c>).</summary>
    private readonly ContextMenuStrip m_popup = new() { Name = "SearchMenu" };

    /// <summary>The option list (Java <c>m_list</c>).</summary>
    private readonly List<KeyNamePair> m_list = [];

    /// <summary>Only-current-days filter (Java <c>m_onlycurrentdays</c>).</summary>
    private readonly int m_onlycurrentdays;

    /// <summary>The pressed action (Java <c>m_appsaction</c>).</summary>
    private readonly AppsAction? m_appsaction;

    /// <summary>The invoker (Java <c>m_invoker</c>).</summary>
    private readonly Control? m_invoker;

    /// <summary>The owner frame (Java <c>m_owner</c>).</summary>
    private readonly Form? m_owner;

    /// <summary>The target window number (Java <c>m_targetWindowNo</c>).</summary>
    private readonly int m_targetWindowNo;

    /// <summary>The grid tab (Java <c>m_gt</c>), or <see langword="null"/>.</summary>
    private readonly GridTab? m_gt;

    /// <summary>The grid controller (Java <c>m_gc</c>), or <see langword="null"/>.</summary>
    private readonly GridController? m_gc;

    /// <summary>The tab id (Java <c>m_AD_Tab_ID</c>).</summary>
    private readonly int m_AD_Tab_ID;

    /// <summary>The table id (Java <c>m_AD_Table_ID</c>).</summary>
    private readonly int m_AD_Table_ID;

    /// <summary>The table name (Java <c>m_tableName</c>).</summary>
    private readonly string? m_tableName;

    /// <summary>The title (Java <c>m_title</c>; only the first constructor assigns it, exactly as in Java).</summary>
    private readonly string? m_title;

    /// <summary>The extended where clause (Java <c>m_where</c>).</summary>
    private readonly string? m_where;

    /// <summary>The last query (Java <c>m_query</c>).</summary>
    private MQuery? m_query;

    /// <summary>The viewer (Java <c>m_viewer</c>), or <see langword="null"/>.</summary>
    private readonly Viewer? m_viewer;

    /// <summary>The report engine (Java <c>m_reportEngine</c>), or <see langword="null"/>.</summary>
    private readonly ReportEngine? m_reportEngine;

    /// <summary>The fields searched (Java <c>m_findFields</c>).</summary>
    private readonly GridField[] m_findFields;

    /// <summary>
    /// Creates the search for a grid tab (Java <c>ASearch(AppsAction, Frame, int, GridController, GridTab, int)</c>).
    /// </summary>
    /// <param name="appsAction">the pressed action.</param>
    /// <param name="owner">the owner frame.</param>
    /// <param name="targetWindowNo">the target window number.</param>
    /// <param name="gc">the grid controller.</param>
    /// <param name="gridTab">the grid tab.</param>
    /// <param name="m_onlyCurrentDays">the only-current-days filter.</param>
    public ASearch(AppsAction appsAction, Form? owner, int targetWindowNo, GridController gc, GridTab gridTab,
        int m_onlyCurrentDays)
    {
        m_onlycurrentdays = m_onlyCurrentDays;
        m_appsaction = appsAction;
        m_invoker = appsAction.GetButton();
        m_owner = owner;
        m_viewer = null;
        m_targetWindowNo = targetWindowNo;
        m_AD_Tab_ID = gridTab.GetAD_Tab_ID();
        m_AD_Table_ID = gridTab.GetAD_Table_ID();
        m_tableName = gridTab.GetTableName();
        m_title = gridTab.GetName();
        m_where = gridTab.GetWhereExtended();
        m_gt = gridTab;
        m_gc = gc;
        m_findFields = GridField.CreateFields(Env.GetCtx(), m_targetWindowNo, 0, m_gt.GetAD_Tab_ID());
        //	See what is there.
        GetSearchTargets();
    }

    /// <summary>
    /// Creates the search for a report (Java <c>ASearch(JComponent, Viewer, String, int, int, String, ReportEngine,
    /// GridField[], int)</c>).
    /// </summary>
    /// <param name="invoker">the invoker component.</param>
    /// <param name="viewer">the viewer.</param>
    /// <param name="title">the title (unused in Java too; the field stays <see langword="null"/>).</param>
    /// <param name="AD_Tab_ID">the tab id.</param>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="tableName">the table name.</param>
    /// <param name="reportEngine">the report engine.</param>
    /// <param name="findFields">the fields searched.</param>
    /// <param name="m_onlyCurrentDays">the only-current-days filter.</param>
    public ASearch(Control? invoker, Viewer viewer, string? title, int AD_Tab_ID, int AD_Table_ID, string? tableName,
        ReportEngine reportEngine, GridField[] findFields, int m_onlyCurrentDays)
    {
        m_onlycurrentdays = m_onlyCurrentDays;
        m_owner = viewer;	//	Java: (Frame)viewer
        m_viewer = viewer;
        m_targetWindowNo = reportEngine.GetWindowNo();
        m_AD_Tab_ID = AD_Tab_ID;
        m_AD_Table_ID = AD_Table_ID;
        m_tableName = tableName;
        m_where = reportEngine.GetWhereExtended();
        m_gt = null;
        m_gc = null;
        m_findFields = findFields;
        m_invoker = invoker;
        m_reportEngine = reportEngine;
        //	Java does not assign m_title here (the title parameter is unused) — kept.
        _ = title;
        //	See what is there.
        GetSearchTargets();
    }

    /// <summary>
    /// Gets the user queries of the table, fills the list and the popup menu (Java <c>getSearchTargets</c>).
    /// </summary>
    private void GetSearchTargets()
    {
        var search = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID);
        KeyNamePair? pp;

        if (search.Length == 0)
        {
            Find();
            return;
        }
        else
        {
            pp = new KeyNamePair(0, Msg.GetMsg(Env.GetCtx(), "Search"));
            m_list.Add(pp);
            AddPopupItem(pp);
        }

        foreach (var query in search)
        {
            pp = new KeyNamePair(query.AD_UserQuery_ID, query.Name);
            m_list.Add(pp);
            AddPopupItem(pp);
        }

        if (m_invoker is { Visible: true } && m_list.Count > 1)
        {
            m_popup.Show(m_invoker, new Point(0, m_invoker.Height));
        }
        else
        {
            //	Java launches the (left over) last pair here; kept verbatim.
            LaunchSearch(pp);
        }
    }

    /// <summary>Adds one menu item for a pair and wires its click (Java <c>m_popup.add(pp.toString()).addActionListener(this)</c>).</summary>
    /// <param name="pp">the pair.</param>
    private void AddPopupItem(KeyNamePair pp)
    {
        var text = pp.ToString() ?? string.Empty;
        var item = new CMenuItem(text);
        //	Java's ActionEvent source was the JMenuItem (a Component); a ToolStripItem is no Control in WinForms and the
        //	listener uses the action command only, so the source is not passed.
        item.Click += (_, _) => ActionPerformed(text, null);
        m_popup.Items.Add(item);
    }

    /// <summary>Handles a popup menu selection (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the item text.</param>
    /// <param name="source">the menu item.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        m_popup.Cursor = Cursors.WaitCursor;
        foreach (var pp in m_list)
        {
            if (string.Equals(actionCommand, pp.Name, StringComparison.Ordinal))
            {
                LaunchSearch(pp);
                return;
            }
        }
    }

    /// <summary>
    /// Launches the search: the Find dialog for the "Search" entry, the stored query otherwise (Java <c>launchSearch</c>).
    /// </summary>
    /// <param name="pp">the selected pair.</param>
    private void LaunchSearch(KeyNamePair? pp)
    {
        if (pp is null)
        {
            Find();
            return;
        }

        if (string.Equals(pp.Name, Msg.GetMsg(Env.GetCtx(), "Search"), StringComparison.Ordinal))
        {
            Find();
        }
        else
        {
            Filter(pp.Key);
        }
    }

    /// <summary>
    /// Opens the Find window and applies the confirmed query (Java <c>find</c>).
    /// </summary>
    private void Find()
    {
        var findFields = GridField.CreateFields(Env.GetCtx(), m_targetWindowNo, 0, m_AD_Tab_ID);
        //	Java: new Find(Env.getFrame(m_owner), …) — m_owner already is the frame.
        var find = new Compiere.Apps.Search.Find(m_owner, m_targetWindowNo, m_title, m_AD_Tab_ID, m_AD_Table_ID,
            m_tableName ?? string.Empty, m_where ?? string.Empty, findFields, 1);

        m_query = find.GetQuery();
        find.Dispose();

        if (m_gt is not null && m_gc is not null)
        {
            //	Confirmed query
            if (m_query is not null)
            {
                //	m_onlyCurrentRows = false;	//	search history too
                m_gt.SetQuery(m_query);
                m_gc.Query(false, m_onlycurrentdays, 0);	//	autoSize
            }

            m_appsaction?.SetPressed(m_gt.IsQueryActive());
        }

        if (m_reportEngine is not null)
        {
            m_reportEngine.SetQuery(m_query);
            m_viewer?.Revalidate();
        }
    }

    /// <summary>
    /// Applies a stored user query to the window (Java <c>filter</c>).
    /// </summary>
    /// <param name="AD_UserQuery_ID">the user-query id.</param>
    private void Filter(int AD_UserQuery_ID)
    {
        if (AD_UserQuery_ID > 0)
        {
            var userQuery = new MUserQuery(Env.GetCtx(), AD_UserQuery_ID, null);
            m_query = userQuery.GetQuery(m_AD_Table_ID, m_targetWindowNo, m_findFields);

            //	Confirmed query
            if (m_gt is not null && m_gc is not null)
            {
                if (m_query is not null)
                {
                    //	m_onlyCurrentRows = false;	//	search history too
                    m_gt.SetQuery(m_query);
                    m_gc.Query(false, m_onlycurrentdays, 0);	//	autoSize
                }

                m_appsaction?.SetPressed(m_gt.IsQueryActive());
            }

            if (m_reportEngine is not null && m_viewer is not null)
            {
                m_reportEngine.SetQuery(m_query);
                m_viewer.Revalidate();
            }
        }
    }

    /// <summary>
    /// Gets the query (Java <c>getQuery</c>).
    /// </summary>
    /// <returns>the last query, or <see langword="null"/>.</returns>
    public MQuery? GetQuery() => m_query;
}
