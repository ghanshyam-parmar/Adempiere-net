using System.Text;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Swing;
using Compiere.Util;
using Adempiere.Core.Domains.Models;

namespace Compiere.Apps;

/// <summary>
/// Request button action: shows the popup with "new request", the active/all request filters and every related request, and
/// opens the Request window with the chosen query. Port of <c>org.compiere.apps.ARequest</c>.
/// </summary>
/// <remarks>
/// <para><b>Base class gap — <c>org.compiere.request.apps.Request</c> is not ported.</b> Java's <c>ARequest extends
/// Request</c> and this port has no base type: the base members the class uses (<c>whereClause</c>, <c>tableId</c>,
/// <c>recordId</c>, <c>partnerId</c>, <c>requestList</c>, the <c>REQUEST_PROCESSED</c>/<c>REQUEST_UNPROCESSED</c>/
/// <c>REQUEST_ALL</c> values and the <c>buildWhereClause</c>/<c>defineGridTab</c>/<c>getRequestList</c>/<c>getCount</c>/
/// <c>getProcessingCount</c>/<c>getUnprocessingCount</c> methods) are reproduced verbatim in this file from
/// <c>org.adempiere.request/src/main/java/org/compiere/request/apps/Request.java</c>; they become private members because
/// there is no subclass left to expose them to. When the base class is ported, ARequest can derive from it and these
/// members move back unchanged. None of them is omitted or simplified.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>popupMenu.add(item).addActionListener(this)</c> →
/// <see cref="ToolStrip.Items"/> plus the item's <c>Click</c> event wired to <see cref="ActionPerformed"/> (the private
/// <see cref="AddMenuItem"/> helper is the single place that does both, exactly where Java chained them).</item>
/// <item><c>implements ActionListener</c>/<c>actionPerformed(ActionEvent)</c> → the public
/// <see cref="ActionPerformed"/> method that receives the popup item (<see cref="ToolStripItem?>) in place of
/// <c>actionEvent.getSource()</c>. <c>actionEvent.getSource() == x</c> → reference equality
/// (<see cref="object.ReferenceEquals"/>); <c>menuItems.contains(source)</c> → <see cref="List{T}.Contains"/>.</item>
/// <item><c>JComponent invoker</c> → <see cref="Control"/>; <c>invoker.getGraphicsConfiguration()</c> →
/// <see cref="Screen.FromControl"/> (the closest WinForms notion of the graphics device a window opens on).
/// <c>new AWindow(GraphicsConfiguration)</c> → <see cref="AWindow"/>'s parameterless constructor (the port has no
/// per-device window constructor); <see cref="CreateWindow"/> uses the stored screen for the window's initial centred
/// position and <see cref="AEnv.ShowCenterScreen"/> then centres it on its own screen, as Java did.</item>
/// <item><c>invoker.isShowing()</c> → <see cref="Control.Visible"/>; <c>popupMenu.show(invoker, 0,
/// invoker.getHeight())</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/> below the invoker.</item>
/// <item><c>Env.getImageIcon("New16.gif")</c> → the private <see cref="GetImageIcon"/> helper resolving the same name to
/// the client's Font Awesome glyphs (the GIF assets are not part of the port; this is the same substitution the ported
/// <c>VButton</c>/<c>VBinary</c> make). A missing glyph yields <see langword="null"/>, exactly like a missing Java image
/// file.</item>
/// <item><c>Properties</c> → the ported <see cref="Env.GetCtx"/> dictionary; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,string?)"/> and <see cref="System.Data.Common.DbDataReader"/> with
/// <see cref="JdbcRead"/> for the 1-based JDBC ordinals (0-based here); <c>DB.close(rs, pstmt)</c> → <c>using</c>
/// declarations. <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>;
/// <c>ArrayList</c> → <see cref="List{T}"/>.</item>
/// <item><c>MUser.Table_ID</c> (the base's <c>buildWhereClause</c>) is not declared by the ported <c>MUser</c>; the port
/// uses <see cref="I_AD_User.Table_ID"/>, the same dictionary table (<c>114</c>). <c>MRequest.COLUMNNAME_R_RequestRelated_ID</c>
/// → <see cref="I_R_Request.COLUMNNAME_R_RequestRelated_ID"/> (same value, declared on the generated interface).
/// <c>MOrderLine.get_C_Order_ID()</c> → the generated <see cref="X_C_OrderLine.C_Order_ID"/> property.</item>
/// <item><c>CLogger.getCLogger(ARequest.class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>Level.SEVERE</c> →
/// <see cref="LogLevel.Severe"/>. Java declares the logger <c>protected static</c> for subclasses; the port has no base
/// class, so it is private.</item>
/// <item><c>APanel.getCurrentTab()</c> is not declared by the ported partial <see cref="APanel"/>; the private
/// <see cref="GetCurrentTab"/> resolves the panel's <see cref="Compiere.Grid.VTabbedPane"/> child and asks it for the
/// selected tab, which is what Java's accessor returns.</item>
/// </list>
/// </remarks>
public class ARequest
{
    /// <summary>Where clause of the related requests (Java <c>Request.whereClause</c>).</summary>
    private string? m_whereClause;

    /// <summary>The table of the source record (Java <c>Request.tableId</c>, constructor argument <c>tableId</c>).</summary>
    private int m_tableId;

    /// <summary>The source record (Java <c>Request.recordId</c>).</summary>
    private int m_recordId;

    /// <summary>The optional business partner (Java <c>Request.partnerId</c>).</summary>
    private int m_partnerId;

    /// <summary>The request list by request id (Java <c>Request.requestList</c>).</summary>
    private readonly Dictionary<string, ValueNamePair> m_requestList = new(StringComparer.Ordinal);

    /// <summary>Processed value (Java <c>Request.REQUEST_PROCESSED</c>).</summary>
    private const string REQUEST_PROCESSED = "Y";

    /// <summary>Unprocessed value (Java <c>Request.REQUEST_UNPROCESSED</c>).</summary>
    private const string REQUEST_UNPROCESSED = "N";

    /// <summary>All value (Java <c>Request.REQUEST_ALL</c>).</summary>
    private const string REQUEST_ALL = "";

    /// <summary>The popup (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new() { Name = "RequestMenu" };

    /// <summary>The "new request" item (Java <c>newMenuItem</c>).</summary>
    private CMenuItem? m_newMenuItem;

    /// <summary>The "active requests" item (Java <c>activeMenuItem</c>).</summary>
    private CMenuItem? m_activeMenuItem;

    /// <summary>The "all requests" item (Java <c>allMenuItem</c>).</summary>
    private CMenuItem? m_allMenuItem;

    /// <summary>The invoker's screen (Java <c>graphicsConfiguration</c>).</summary>
    private Screen? m_graphicsConfiguration;

    /// <summary>The per-request items (Java <c>menuItems</c>).</summary>
    private readonly List<CMenuItem> m_menuItems = [];

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ARequest));

    /// <summary>
    /// Creates the request button action, builds the popup and shows it (Java
    /// <c>ARequest(JComponent, int, int, int)</c>).
    /// </summary>
    /// <param name="invoker">the invoker button/component.</param>
    /// <param name="tableId">the table of the source record.</param>
    /// <param name="recordId">the source record.</param>
    /// <param name="partnerId">an optional business partner, or 0.</param>
    public ARequest(Control invoker, int tableId, int recordId, int partnerId)
    {
        ArgumentNullException.ThrowIfNull(invoker);

        log.Config("AD_Table_ID=" + tableId + ", Record_ID=" + recordId);
        m_tableId = tableId;
        m_recordId = recordId;
        m_partnerId = partnerId;
        GetRequests(invoker);
    }

    /// <summary>
    /// Displays the request options (Java <c>getRequests</c>): builds the new/active/all items, the per-request items and
    /// shows the popup.
    /// </summary>
    /// <param name="invoker">the invoker button.</param>
    private void GetRequests(Control invoker)
    {
        m_newMenuItem = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "RequestNew"));
        m_newMenuItem.Image = GetImageIcon("New16.gif");
        AddMenuItem(m_newMenuItem);
        m_graphicsConfiguration = Screen.FromControl(invoker);

        BuildWhereClause();

        var processingCount = GetProcessingCount();
        if (processingCount > 0)
        {
            m_activeMenuItem = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "RequestActive")
                + " (" + processingCount + ")");
            AddMenuItem(m_activeMenuItem);
        }

        var unprocessingCount = GetUnprocessingCount();
        if (unprocessingCount > 0)
        {
            m_allMenuItem = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "RequestAll")
                + " (" + (processingCount + unprocessingCount) + ")");
            AddMenuItem(m_allMenuItem);
        }

        FillRequestList();

        //
        if (invoker.Visible)
        {
            m_popupMenu.Show(invoker, new Point(0, invoker.Height));	//	below button
        }
    }

    /// <summary>
    /// Adds one menu item of the related requests to the popup (Java <c>fillRequestList</c>).
    /// </summary>
    private void FillRequestList()
    {
        if (GetCount() == 0)
        {
            return;
        }

        m_popupMenu.Items.Add(new ToolStripSeparator());
        foreach (var requestEntry in GetRequestList())
        {
            var requestInfo = requestEntry.Value;
            var requestInfoMenu = new CMenuItem(requestInfo.Name);
            requestInfoMenu.Name = requestEntry.Key;
            m_menuItems.Add(requestInfoMenu);
            AddMenuItem(requestInfoMenu);
        }

        m_popupMenu.Items.Add(new ToolStripSeparator());
    }

    /// <summary>
    /// Handles a popup item (Java <c>actionPerformed</c>): builds the query for the chosen filter/request and opens the
    /// Request window.
    /// </summary>
    /// <param name="source">the popup item that was clicked.</param>
    public void ActionPerformed(ToolStripItem? source)
    {
        MQuery? query = null;
        if (ReferenceEquals(source, m_activeMenuItem))
        {
            query = new MQuery("");
            var where = "(" + m_whereClause + ") AND Processed='N'";
            query.AddRestriction(where);
            query.SetRecordCount(0);
        }
        else if (ReferenceEquals(source, m_allMenuItem))
        {
            query = new MQuery("");
            query.AddRestriction(m_whereClause);
            query.SetRecordCount(0);
        }
        else if (ReferenceEquals(source, m_newMenuItem))
        {
            query = new MQuery("");
            query.AddRestriction("1=2");
            query.SetRecordCount(0);
        }
        else if (source is CMenuItem menuItem && m_menuItems.Contains(menuItem))
        {
            query = new MQuery("");
            var where = "(" + m_whereClause + ") AND R_Request_ID=" + menuItem.Name;
            query.AddRestriction(where);
            query.SetRecordCount(0);
        }

        //
        var windowId = 232;	//	232=all - 201=my
        var window = CreateWindow();
        if (!window.InitWindow(windowId, query))
        {
            return;
        }

        AEnv.AddToWindowManager(window);
        //	New - set Table/Record.
        if (ReferenceEquals(source, m_newMenuItem) && GetCurrentTab(window.GetAPanel()) is { } tab)
        {
            DefineGridTab(tab);
        }

        AEnv.ShowCenterScreen(window);
    }

    /// <summary>
    /// Builds the where clause of the related requests (Java <c>Request.buildWhereClause</c>).
    /// </summary>
    private void BuildWhereClause()
    {
        var where = new StringBuilder();
        where.Append("(AD_Table_ID=").Append(m_tableId).Append(" AND Record_ID=").Append(m_recordId).Append(')');

        if (m_tableId == I_AD_User.Table_ID)
        {
            where.Append(" OR AD_User_ID=").Append(m_recordId)
                .Append(" OR SalesRep_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_C_BPartner.Table_ID)
        {
            where.Append(" OR C_BPartner_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_C_Order.Table_ID)
        {
            where.Append(" OR C_Order_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_C_Invoice.Table_ID)
        {
            where.Append(" OR C_Invoice_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_C_Payment.Table_ID)
        {
            where.Append(" OR C_Payment_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_M_Product.Table_ID)
        {
            where.Append(" OR M_Product_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_C_Project.Table_ID)
        {
            where.Append(" OR C_Project_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_C_Campaign.Table_ID)
        {
            where.Append(" OR C_Campaign_ID=").Append(m_recordId);
        }
        else if (m_tableId == I_A_Asset.Table_ID)
        {
            where.Append(" OR A_Asset_ID=").Append(m_recordId);
        }

        m_whereClause = where.ToString();
    }

    /// <summary>
    /// Fills the new Request tab with table/record (and the specific reference) of the source record (Java
    /// <c>Request.defineGridTab</c>).
    /// </summary>
    /// <param name="gridTab">the new Request tab.</param>
    private void DefineGridTab(GridTab gridTab)
    {
        gridTab.DataNew(false);
        gridTab.SetValue("AD_Table_ID", m_tableId);
        gridTab.SetValue("Record_ID", m_recordId);
        if (m_partnerId != 0)
        {
            gridTab.SetValue("C_BPartner_ID", m_partnerId);
        }

        if (m_tableId == I_C_BPartner.Table_ID)
        {
            gridTab.SetValue("C_BPartner_ID", m_recordId);
        }
        else if (m_tableId == I_AD_User.Table_ID)
        {
            gridTab.SetValue("AD_User_ID", m_recordId);
        }
        else if (m_tableId == I_C_Project.Table_ID)
        {
            gridTab.SetValue("C_Project_ID", m_recordId);
        }
        else if (m_tableId == I_A_Asset.Table_ID)
        {
            gridTab.SetValue("A_Asset_ID", m_recordId);
        }
        else if (m_tableId == I_C_Order.Table_ID)
        {
            gridTab.SetValue("C_Order_ID", m_recordId);
        }
        else if (m_tableId == I_C_Invoice.Table_ID)
        {
            gridTab.SetValue("C_Invoice_ID", m_recordId);
        }
        else if (m_tableId == I_M_Product.Table_ID)
        {
            gridTab.SetValue("M_Product_ID", m_recordId);
        }
        else if (m_tableId == I_C_Payment.Table_ID)
        {
            gridTab.SetValue("C_Payment_ID", m_recordId);
        }
        else if (m_tableId == I_M_InOut.Table_ID)
        {
            gridTab.SetValue("M_InOut_ID", m_recordId);
        }
        else if (m_tableId == I_M_RMA.Table_ID)
        {
            gridTab.SetValue("M_RMA_ID", m_recordId);
        }
        else if (m_tableId == I_C_Campaign.Table_ID)
        {
            gridTab.SetValue("C_Campaign_ID", m_recordId);
        }
        else if (m_tableId == I_R_Request.Table_ID)
        {
            gridTab.SetValue(I_R_Request.COLUMNNAME_R_RequestRelated_ID, m_recordId);
        }
        else if (m_tableId == I_C_OrderLine.Table_ID)
        {
            var orderLine = new MOrderLine(Env.GetCtx(), m_recordId);
            gridTab.SetValue(MOrderLine.COLUMNNAME_C_Order_ID, orderLine.C_Order_ID);
        }
    }

    /// <summary>
    /// Loads the related requests into the menu map (Java <c>Request.getRequestList</c>).
    /// </summary>
    /// <returns>the requests by request id.</returns>
    private Dictionary<string, ValueNamePair> GetRequestList()
    {
        if (m_requestList.Count > 0)
        {
            return m_requestList;
        }

        var sql = "SELECT r.R_Request_ID,r.DocumentNo,coalesce  (r.Summary,''),"
            + "COALESCE(rt.Name,' '),COALESCE(rg.Name,' '),COALESCE(rc.Name,' '), COALESCE(rs.Name,' '),"
            + "COALESCE(rrep.Name,' ') , r.Processed , r.DateNextAction "
            + "FROM R_Request r "
            + "JOIN R_RequestType rt ON (r.R_RequestType_ID = rt.R_RequestType_ID) "
            + "LEFT JOIN R_Group rg ON (r.R_Group_ID = rg.R_Group_ID) "
            + "LEFT JOIN R_Category rc ON (r.R_Category_ID = rc.R_Category_ID) "
            + "LEFT JOIN R_Status rs ON (r.R_Status_ID = rs.R_Status_ID) "
            + "LEFT JOIN AD_User rrep ON (r.SalesRep_ID = rrep.AD_User_ID) "
            + "WHERE " + m_whereClause + " ORDER BY R_Request_ID";

        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var requestId = JdbcRead.GetString(rs, 0);
                var documentNo = JdbcRead.GetString(rs, 1);
                var requestSummary = JdbcRead.GetString(rs, 2);
                var requestType = JdbcRead.GetString(rs, 3);
                var requestGroup = JdbcRead.GetString(rs, 4);
                var requestCategory = JdbcRead.GetString(rs, 5);
                var requestStatus = JdbcRead.GetString(rs, 6);
                var requestResponsible = JdbcRead.GetString(rs, 7);
                var processed = JdbcRead.GetString(rs, 8);
                var nextAction = JdbcRead.GetString(rs, 9);

                var requestInfo = new StringBuilder();
                requestInfo.Append(documentNo).Append('_');
                requestInfo.Append(nextAction).Append('_');
                requestInfo.Append(requestResponsible).Append('_');
                requestInfo.Append(requestSummary).Append('_');
                requestInfo.Append(requestType).Append('_');
                requestInfo.Append(requestGroup).Append('_');
                requestInfo.Append(requestCategory).Append('_');
                requestInfo.Append(requestStatus);

                var valueNamePair = new ValueNamePair(processed, requestInfo.ToString());
                m_requestList[requestId ?? ""] = valueNamePair;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return m_requestList;
    }

    /// <summary>The number of related requests (Java <c>Request.getCount</c>).</summary>
    /// <returns>the count.</returns>
    private int GetCount() => GetRequestList().Count;

    /// <summary>The number of processed related requests (Java <c>Request.getProcessingCount</c>).</summary>
    /// <returns>the count.</returns>
    private long GetProcessingCount()
        => GetRequestList().LongCount(entry => string.Equals(entry.Value.GetID(), REQUEST_PROCESSED, StringComparison.Ordinal));

    /// <summary>The number of unprocessed related requests (Java <c>Request.getUnprocessingCount</c>).</summary>
    /// <returns>the count.</returns>
    private long GetUnprocessingCount()
        => GetRequestList().LongCount(entry => string.Equals(entry.Value.GetID(), REQUEST_UNPROCESSED, StringComparison.Ordinal));

    /// <summary>
    /// Adds an item to the popup and routes its click to <see cref="ActionPerformed"/> (Java's
    /// <c>popupMenu.add(item).addActionListener(this)</c>).
    /// </summary>
    /// <param name="item">the item.</param>
    private void AddMenuItem(CMenuItem item)
    {
        m_popupMenu.Items.Add(item);
        item.Click += (sender, _) => ActionPerformed(sender as ToolStripItem);
    }

    /// <summary>
    /// Creates the Request window for the invoker's screen (Java <c>new AWindow(graphicsConfiguration)</c>).
    /// </summary>
    /// <returns>the window.</returns>
    private AWindow CreateWindow()
    {
        var window = new AWindow();
        if (m_graphicsConfiguration is not null)
        {
            //	AWindow has no per-device constructor in the port; open the window on the invoker's screen.
            var area = m_graphicsConfiguration.WorkingArea;
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(
                area.X + ((area.Width - window.Width) / 2),
                area.Y + ((area.Height - window.Height) / 2));
        }

        return window;
    }

    /// <summary>
    /// Returns the selected tab of the panel (substitute for the unported <c>APanel.getCurrentTab</c>).
    /// </summary>
    /// <param name="panel">the window panel.</param>
    /// <returns>the selected tab, or <see langword="null"/>.</returns>
    private static GridTab? GetCurrentTab(APanel panel)
        => panel.Controls.OfType<Compiere.Grid.VTabbedPane>().FirstOrDefault()?.GetSelectedTab();

    /// <summary>
    /// Resolves a Java image name to a client glyph (substitute for the unported <c>Env.getImageIcon</c>).
    /// </summary>
    /// <param name="name">the Java image name.</param>
    /// <returns>the image, or <see langword="null"/> when the name has no glyph.</returns>
    private static Image? GetImageIcon(string name) => name switch
    {
        "New16.gif" => AIcon.GetIcon(AIcon.New),
        _ => null,
    };
}
