using Adempiere.Model;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application "Zoom Across" launcher: shows the popup of all targets the given record can be zoomed to and opens the chosen
/// window with the target's query. Port of <c>org.compiere.apps.AZoomAcross</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPopupMenu</c> â†’ <see cref="ContextMenuStrip"/>; <c>add(String)</c> â†’ a <see cref="CMenuItem"/> added to
/// <see cref="ToolStrip.Items"/>, and <c>addActionListener</c> â†’ the item's <c>Click</c> event. Java's chained
/// <c>m_popup.add(label).addActionListener(...)</c> is written as create/add/subscribe, with the same order of items.</item>
/// <item><c>invoker.isShowing()</c> â†’ <see cref="Control.Visible"/>; <c>m_popup.show(invoker, 0, invoker.getHeight())</c>
/// â†’ <see cref="ContextMenuStrip.Show(Control, Point)"/> below the invoker.</item>
/// <item><c>JComponent invoker</c> â†’ <see cref="Control"/> (the WinForms popup owner is a control).</item>
/// <item><c>ZoomInfoFactory.retrieveZoomInfos(PO, int)</c> is a documented gap of the ported
/// <see cref="ZoomInfoFactory"/> (its <c>MRelationType</c> half is unported). The private
/// <see cref="RetrieveZoomInfos"/> reproduces the factory's de-duplication half over the fully ported
/// <see cref="GenericZoomProvider.RetrieveZoomInfos"/>: relation-type targets cannot be produced, generic zoom targets can;
/// the <c>windowID</c> parameter is kept for parity because Java passes it to the omitted half only. When
/// <c>MRelationType.retrieveZoomInfos</c> and the factory method land, this helper collapses into the factory call.</item>
/// <item>The query-building constructor <c>AZoomAcross(JComponent, String, int, MQuery)</c> evaluated
/// <c>new Query(ctx, tableName, query.getWhereClause(), null).first()</c>. The ported
/// <c>Query.First&lt;T&gt;()</c> instantiates a concrete PO type, while Java's <c>first()</c> lets the table create it
/// (<c>MTable.getPO</c>); <see cref="FirstPO"/> therefore calls the ported <see cref="MTable.GetPO(string?, string?)"/>
/// directly (the same table-to-PO creation), and uses the tautology <c>"1=1"</c> for an empty WHERE clause because that
/// method requires a predicate (Java's <c>first()</c> then selected the first row of the table).</item>
/// <item><c>MS_LOG</c>/<c>LOGGER</c>: <c>CLogger.getCLogger(Class)</c> â†’ <see cref="CLogger.GetCLogger(Type)"/>;
/// <c>Level.FINE</c>/<c>INFO</c> â†’ <see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Info(string)"/>.
/// <c>Ini.isPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED)</c> â†’ <see cref="Ini.IsPropertyBool(string)"/> with
/// <see cref="Ini.P_OPEN_WINDOW_MAXIMIZED"/>.</item>
/// <item><c>new AWindow(null)</c> (no <c>GraphicsConfiguration</c>) â†’ <see cref="AWindow"/>'s parameterless constructor,
/// which is the port's only window constructor; <c>frame = null</c> at the end of <c>launchZoom</c> is a dead assignment
/// in Java and is omitted; <c>final</c> locals are not a C# concept.</item>
/// <item>The ported <see cref="ZoomInfoFactory.ZoomInfo"/> fields are nullable (<c>query</c>, <c>destinationDisplay</c>)
/// where Java always filled them; the record-count tests are written with <c>?.</c>/<c>?? 0</c> so a missing query counts
/// as "no target records" instead of throwing.</item>
/// <item>Java throws a <c>NullPointerException</c> when the popup constructor receives the <see langword="null"/> PO of a
/// query that matched nothing; the port reports "NoZoomTarget" for that case (the null PO has no zoom targets), which is
/// the documented deviation. The <c>AZoomAcross(Control, PO, int)</c> constructor remains public with the same
/// <see langword="null"/>-tolerant signature.</item>
/// </list>
/// <para>All Java members are ported: the two constructors, <c>mkZoomTargets</c>, <c>launchZoom</c> and the three
/// fields. The class has no constants or nested types.</para>
/// </remarks>
public class AZoomAcross
{
    /// <summary>The popup menu of zoom targets (Java <c>m_popup</c>).</summary>
    private readonly ContextMenuStrip m_popup = new() { Name = "ZoomMenu" };

    /// <summary>The number of zoom targets found (diagnostics).</summary>
    public int TargetCount => zoomInfos.Count;

    /// <summary>Logger (Java <c>logger</c>).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(AZoomAcross));

    /// <summary>Zoom targets that have at least one record (Java <c>zoomInfos</c>).</summary>
    private readonly List<ZoomInfoFactory.ZoomInfo> zoomInfos = [];

    /// <summary>
    /// Creates the launcher from a table name and a query and shows the popup (Java
    /// <c>AZoomAcross(JComponent, String, int, MQuery)</c>).
    /// </summary>
    /// <param name="invoker">the component the popup is shown from (optional).</param>
    /// <param name="tableName">the zoom source table.</param>
    /// <param name="windowID">the source window id.</param>
    /// <param name="query">the query that identifies the source record.</param>
    public AZoomAcross(Control invoker, string tableName, int windowID, MQuery query)
        : this(invoker, FirstPO(tableName, query), windowID)
    {
    }

    /// <summary>
    /// Creates the launcher from a persistent object and shows the popup (Java <c>AZoomAcross(JComponent, PO, int)</c>).
    /// </summary>
    /// <param name="invoker">the component the popup is shown from (optional).</param>
    /// <param name="po">the zoom source record, or <see langword="null"/> when the query matched nothing.</param>
    /// <param name="windowID">the source window id.</param>
    public AZoomAcross(Control invoker, PO? po, int windowID)
    {
        logger.Config("PO=" + po + ", WindowID=" + windowID);

        MkZoomTargets(po, windowID);

        foreach (var zoomInfo in zoomInfos)
        {
            var label = zoomInfo.destinationDisplay + " (#" + (zoomInfo.query?.GetRecordCount() ?? 0) + ")";
            var menuItem = new CMenuItem(label);
            menuItem.Click += (_, _) => LaunchZoom(zoomInfo);
            m_popup.Items.Add(menuItem);
        }

        if (zoomInfos.Count == 0)
        {
            //	Java: m_popup.add(Msg.getMsg(Env.getCtx(), "NoZoomTarget")) â€” a plain menu item with no listener.
            m_popup.Items.Add(new CMenuItem(Msg.GetMsg(Env.GetCtx(), "NoZoomTarget")));
        }

        if (invoker.Visible)
        {
            m_popup.Show(invoker, new Point(0, invoker.Height));
        }
    }

    /// <summary>
    /// Collects the zoom targets that have at least one record (Java <c>mkZoomTargets</c>).
    /// </summary>
    /// <param name="po">the source record, or <see langword="null"/>.</param>
    /// <param name="windowID">the source window id (consumed only by the omitted factory half; kept for parity).</param>
    private void MkZoomTargets(PO? po, int windowID)
    {
        if (po is null)
        {
            //	Documented deviation: Java would throw from the unported factory with a null PO.
            return;
        }

        foreach (var zoomInfo in RetrieveZoomInfos(po, windowID))
        {
            if ((zoomInfo.query?.GetRecordCount() ?? 0) == 0)
            {
                logger.Fine("No target records for destination " + zoomInfo.destinationDisplay);
                continue;
            }

            zoomInfos.Add(zoomInfo);
        }
    }

    /// <summary>
    /// Launches the zoom: opens the target window with the target query, maximized or centred as configured
    /// (Java <c>launchZoom</c>).
    /// </summary>
    /// <param name="zoomInfo">the chosen zoom target.</param>
    private static void LaunchZoom(ZoomInfoFactory.ZoomInfo zoomInfo)
    {
        var AD_Window_ID = zoomInfo.windowId;
        var query = zoomInfo.query;

        logger.Info("AD_Window_ID=" + AD_Window_ID
            + " - " + query);

        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, query))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(frame);
        }
        else
        {
            AEnv.ShowCenterScreen(frame);
        }
    }

    /// <summary>
    /// Substitute for the unported <c>ZoomInfoFactory.retrieveZoomInfos(PO, int)</c>: runs the ported
    /// <see cref="GenericZoomProvider"/> and applies the factory's destination de-duplication.
    /// </summary>
    /// <param name="po">the source record.</param>
    /// <param name="windowID">the source window id (see the type remarks).</param>
    /// <returns>the zoom targets, in provider order.</returns>
    private static List<ZoomInfoFactory.ZoomInfo> RetrieveZoomInfos(PO po, int windowID)
    {
        _ = windowID;

        var result = new List<ZoomInfoFactory.ZoomInfo>();
        var alreadySeen = new HashSet<string>(StringComparer.Ordinal);

        //	Gap: MRelationType.retrieveZoomInfos(po, windowID) is not ported (see MRelationType's remarks).
        foreach (var item in new GenericZoomProvider().RetrieveZoomInfos(po))
        {
            if (item is not ZoomInfoFactory.ZoomInfo zoomInfo)
            {
                continue;
            }

            //	Java's set also accepts a null destination; the empty string is the equivalent de-duplication key here.
            if (alreadySeen.Add(zoomInfo.destinationDisplay ?? string.Empty))
            {
                logger.Fine("Adding zoomInfo " + zoomInfo);
                result.Add(zoomInfo);
            }
        }

        return result;
    }

    /// <summary>
    /// Resolves the first persistent object of a table matching a query (substitute for
    /// <c>new Query(ctx, tableName, query.getWhereClause(), null).first()</c>).
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="query">the query.</param>
    /// <returns>the record, or <see langword="null"/> when nothing matches.</returns>
    private static PO? FirstPO(string tableName, MQuery query)
    {
        var table = MTable.Get(Env.GetCtx(), tableName);
        if (table is null)
        {
            logger.Warning("Table not found: " + tableName);
            return null;
        }

        var whereClause = query.GetWhereClause();
        return table.GetPO(string.IsNullOrEmpty(whereClause) ? "1=1" : whereClause, (string?)null);
    }
}
