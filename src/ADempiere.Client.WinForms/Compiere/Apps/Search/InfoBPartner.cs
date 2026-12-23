using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Search business partners and return the selection. Port of <c>org.compiere.apps.search.InfoBPartner</c>.
/// </summary>
/// <remarks>
/// <para>The window is the ported <see cref="Info"/> base (a <see cref="CDialog"/>) with a criteria grid on top, the
/// partner table in the middle and a collapsible detail group with two tabs (Contacts and Locations) below it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> â†’ the ported <see cref="CDialog"/> (a <see cref="Form"/>) through
/// <see cref="Info"/>; <c>setTitle</c> â†’ <see cref="Form.Text"/>; <c>getContentPane()</c> work disappears because a WinForms
/// form <i>is</i> its content pane. Java's <c>AEnv.positionCenterWindow(Frame, Window)</c> is the ported
/// <see cref="AEnv.PositionCenterWindow"/>, which the constructor calls at the end (the same call
/// <see cref="Info.Create"/> makes after construction).</item>
/// <item><c>JPanel</c> â†’ <see cref="CPanel"/>; <c>JLabel</c> â†’ <see cref="CLabel"/>; <c>JTextField</c> â†’
/// <see cref="CTextField"/>; <c>JCheckBox</c> editor â†’ <see cref="VCheckBox"/>; <c>JScrollPane</c> â†’
/// <see cref="CScrollPane"/>; <c>JTabbedPane</c> â†’ <see cref="CTabbedPane"/>; <c>JTable</c>/<c>MiniTable</c> â†’ the ported
/// <see cref="MiniTable"/>.</item>
/// <item><c>BorderLayout</c> has no WinForms value counterpart: what Java added with <c>add(comp, BorderLayout.X)</c> is
/// added with <see cref="Control.Dock"/> (<c>CENTER</c> â†’ <see cref="DockStyle.Fill"/>); the parent keeps no layout
/// object, exactly as Java's <c>setLayout</c> call would have.</item>
/// <item><c>p_criteriaGrid.add(field, new ALayoutConstraint(row, col))</c>: <see cref="Info"/> creates its
/// <c>p_criteriaGrid</c> as a plain <see cref="CPanel"/> and its own remarks record that Java's
/// <c>p_criteriaGrid.setLayout(new ALayout())</c> (done in <c>Info.jbInit</c>) has no port counterpart â€” a
/// <see cref="Control"/>'s layout engine cannot be replaced after construction. This class therefore installs the ported
/// <see cref="ALayout"/> on a <see cref="CPanel"/> that is docked to fill <c>p_criteriaGrid</c> and adds the criteria there
/// (<see cref="AddCriteria"/>): the same manager, the same <see cref="ALayoutConstraint"/> row/column values and the same
/// arrangement as Java.</item>
/// <item><c>JTabbedPane.addTab(title, new JScrollPane(table))</c> â†’ <see cref="CTabbedPane.InsertTab"/> with the content
/// wrapped in a <see cref="CScrollPane"/> (<see cref="AddTab"/>); the views are docked to fill their scroll panes, as the
/// ported <see cref="CScrollPane"/> does not do that itself.</item>
/// <item><c>ActionListener</c> â†’ the .NET events; Java's <c>addActionListener(this)</c> on a text field is the field's
/// <see cref="Control.KeyDown"/> handler (<see cref="AddEnterAction"/>), and a check-box click is the box's
/// <see cref="Control.Click"/> event calling <see cref="Info.ActionPerformed"/>(command, source) â€” the idioms the ported
/// <c>Find</c>/<c>Info</c> use. This class needs no override of <c>actionPerformed</c>: every criterion action is handled by
/// the base's own analysis of the same source.</item>
/// <item><c>PropertyChangeListener</c>/<c>ListSelectionListener</c>/<c>ActionListener</c> in the Java
/// <c>implements</c> clause are <b>vestigial</b>: the Java class defines neither <c>propertyChange</c> nor
/// <c>valueChanged</c>, and the behaviour comes from <see cref="Info"/>. The port therefore derives from
/// <see cref="Info"/> only and inherits those implementations.</item>
/// <item><c>MouseListener</c> (<c>addMouseListener(this)</c> on the detail tables) â†’ the same three mouse callbacks are
/// subscribed to <see cref="Control.MouseDown"/>/<see cref="Control.MouseUp"/>/<see cref="Control.MouseDoubleClick"/> and call
/// the inherited <see cref="Info.MousePressed"/>/<see cref="Info.MouseReleased"/>/<see cref="Info.MouseClicked"/>, as
/// <see cref="Info"/> does for its own table (Java's <c>mouseClicked</c> tests the main table, not the event source).</item>
/// <item><c>BigDecimal</c> â†’ <see cref="decimal"/>; <c>Integer</c> â†’ <see cref="int"/>; <c>StringBuffer</c> â†’
/// <see cref="StringBuilder"/>; <c>ArrayList&lt;String&gt;</c> â†’ <see cref="List{T}"/> of <see cref="string"/>;
/// <c>Class&lt;?&gt;</c> â†’ <see cref="Type"/>; <c>ColorUIResource(r,g,b)</c> â†’
/// <see cref="Color.FromArgb(int,int,int)"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> â†’ the ported <c>DB.PrepareStatement(sql, parameters, trxName)</c> plus a
/// <see cref="System.Data.Common.DbDataReader"/> (the tables load it through <see cref="MiniTable.LoadTable"/>);
/// <c>DB.close(rs, pstmt)</c> collapses into <c>using</c> declarations. <c>Trx.createTrxName</c>/<c>Trx.get(...).close()</c>
/// â†’ <see cref="Trx.CreateTrxName"/>/<see cref="Trx.Get"/> + <see cref="Trx.Close"/>.</item>
/// <item><c>SwingUtilities.invokeLater(Runnable)</c> â†’ <see cref="InvokeLater"/> (<see cref="Control.BeginInvoke(Delegate)"/>
/// once the form has a handle, the action run inline before that, because no other thread can observe the form yet).</item>
/// <item><c>setPreferredSize(new Dimension(â€¦))</c> â†’ <see cref="Control.MinimumSize"/>: a WinForms preferred size is
/// read-only (the ported <c>Chat</c>/<c>PAPanel</c> document the same mapping). <c>setRowSelectionAllowed(true/false)</c>
/// has no counterpart â€” the ported grid is always full-row selectable (the same gap <see cref="Info"/> documents for its own
/// table).</item>
/// <item><c>value.matches(".*\\D+.*")</c> â†’ <see cref="Regex.IsMatch(string,string)"/> with <c>\D</c> (the same
/// "contains a non-digit" test). <c>Env.setContext(ctx, WindowNo, Env.TAB_INFO, key, value)</c> is ported and used
/// directly, with <c>Env.TAB_INFO</c> as the tab number.</item>
/// <item><c>isValidSQLText</c>/<c>getSQLText</c>/<c>isResetRecordID</c>/<c>isMultipleResults</c>/<c>executeQuery</c>/
/// <c>autoQuery</c>/<c>prepareTable</c>/<c>setTableLayout</c>/<c>setFromClause</c>/<c>setOrderClause</c>/
/// <c>setShowTotals</c> are the ported <see cref="Info"/> members (same behaviour, PascalCase names). Java declares
/// <c>saveSelectionDetail</c> <c>public</c> and <see cref="Info"/> declares it <c>protected</c>; C# does not allow an override
/// to widen accessibility, so <see cref="SaveSelectionDetail"/> stays <c>protected</c> (documented, not a behaviour
/// change).</item>
/// <item><b>Faithfully kept Java defects:</b> Java logs <c>m_sqlContact</c> in the catch block of the address query (a
/// copy/paste slip) and its contact/address index detection compares the <c>IDcolSQL</c> of the main layout with
/// <c>AD_User_ID</c>/<c>C_BPartner_Location_ID</c>, which no entry of that layout carries â€” both are reproduced as they
/// are. Java's <c>value != "%"</c> compares <i>references</i>; the port compares the values, which is the evident
/// intent.</item>
/// <item><c>InvoiceHistory(this, C_BPartner_ID, 0, 0, 0)</c> â†’ the ported <see cref="InvoiceHistory"/> with the same arguments
/// and the same owner (<see cref="ShowHistory"/>); the history dialog is not a port gap.</item>
/// </list>
/// </remarks>
public class InfoBPartner : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 5550733934685665946L;

    /// <summary>
    /// Standard constructor (deprecated in Java): delegates to the <c>record_id</c> overload with record 0 and
    /// <c>saveResults</c> true (Java <c>InfoBPartner(Frame, boolean, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value (name, or value when it contains no letters).</param>
    /// <param name="isSOTrx">when false, only vendors are queried.</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java (ADEMPIERE-72): use the overload that takes record_id, isSOMatch and saveResults.")]
    public InfoBPartner(Form? frame, bool modal, int windowNo,
        string? value, bool isSOTrx, bool multiSelection, string? whereClause)
        : this(frame, modal, windowNo, 0, value, isSOTrx, true, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Standard constructor (Java <c>InfoBPartner(Frame, boolean, int, int, String, boolean, boolean, boolean, boolean,
    /// String)</c>): builds the criteria, prepares the table and runs the first query.
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id of the calling field (0 for none).</param>
    /// <param name="value">query value (name, or value when it contains no letters).</param>
    /// <param name="isSOTrx">when false, only vendors are queried.</param>
    /// <param name="isSOMatch">whether the record id status matches <paramref name="isSOTrx"/>.</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <param name="saveResults">whether the selection is saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    public InfoBPartner(Form? frame, bool modal, int windowNo, int record_id,
        string? value, bool isSOTrx, bool isSOMatch,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "C_BPartner", "C_BPartner_ID", multiSelection, saveResults, whereClause)
    {
        log.Info(value ?? "");
        Text = Msg.GetMsg(Env.GetCtx(), "InfoBPartner");
        m_isSOTrx = isSOTrx;
        m_isSOMatch = isSOMatch;
        //
        var where = new StringBuilder();
        where.Append("C_BPartner.IsSummary='N' AND C_BPartner.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(whereClause);
        }

        SetWhereClause(where.ToString());
        SetTableLayout(s_Layout);
        SetFromClause(s_From);
        SetOrderClause(s_Order);
        //
        SetShowTotals(true);
        //
        StatInit();
        InitInfo(record_id, value);

        //  AutoQuery. Java's second test compares the "%" literal by reference; the port compares the value (see the
        //  type remarks).
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoBPartner

    /// <summary>Whether the transaction is a sales one (Java <c>m_isSOTrx</c>).</summary>
    private bool m_isSOTrx;

    /// <summary>Whether the record id status matched <see cref="m_isSOTrx"/> (Java <c>m_isSOMatch</c>).</summary>
    private bool m_isSOMatch = true;

    /// <summary>Index of the contact (<c>AD_User_ID</c>) column; -1 when absent (Java
    /// <c>m_AD_User_ID_index</c>).</summary>
    private int m_AD_User_ID_index = -1;

    /// <summary>Index of the location (<c>C_BPartner_Location_ID</c>) column; -1 when absent (Java
    /// <c>m_C_BPartner_Location_ID_index</c>).</summary>
    private int m_C_BPartner_Location_ID_index = -1;

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static string s_From = "C_BPartner";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private static string s_Order = "C_BPartner.Value";

    /// <summary>The main layout (Java <c>s_Layout</c>).</summary>
    private static Info_Column[] s_Layout =
    {
        new(" ", "C_BPartner.C_BPartner_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "Value"), "C_BPartner.Value", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Name"), "C_BPartner.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BP_Group_ID"),
            "(SELECT bpg.Name FROM C_BP_Group bpg WHERE bpg.C_BP_Group_ID = C_BPartner.C_BP_Group_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "TotalOpenBalance"), "C_BPartner.TotalOpenBalance", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "SO_CreditAvailable"),
            "C_BPartner.SO_CreditLimit-C_BPartner.SO_CreditUsed AS SO_CreditAvailable", typeof(decimal), true, true,
            null),
        new(Msg.Translate(Env.GetCtx(), "SO_CreditUsed"), "C_BPartner.SO_CreditUsed", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "Revenue"), "C_BPartner.ActualLifetimeValue", typeof(decimal)),
    };

    /// <summary>The record id to find (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>The "Value" label (Java <c>labelValue</c>).</summary>
    private readonly CLabel labelValue = new();

    /// <summary>The "Value" criterion (Java <c>fieldValue</c>).</summary>
    private readonly CTextField fieldValue = new(10);

    /// <summary>The "Name" label (Java <c>labelName</c>).</summary>
    private readonly CLabel labelName = new();

    /// <summary>The "Name" criterion (Java <c>fieldName</c>).</summary>
    private readonly CTextField fieldName = new(10);

    /// <summary>The "Contact" label (Java <c>labelContact</c>).</summary>
    private readonly CLabel labelContact = new();

    /// <summary>The "Contact" criterion (Java <c>fieldContact</c>).</summary>
    private readonly CTextField fieldContact = new(10);

    /// <summary>The "EMail" label (Java <c>labelEMail</c>).</summary>
    private readonly CLabel labelEMail = new();

    /// <summary>The "EMail" criterion (Java <c>fieldEMail</c>).</summary>
    private readonly CTextField fieldEMail = new(10);

    /// <summary>The "Postal" label (Java <c>labelPostal</c>).</summary>
    private readonly CLabel labelPostal = new();

    /// <summary>The "Postal" criterion (Java <c>fieldPostal</c>).</summary>
    private readonly CTextField fieldPostal = new(10);

    /// <summary>The "Phone" label (Java <c>labelPhone</c>).</summary>
    private readonly CLabel labelPhone = new();

    /// <summary>The "Phone" criterion (Java <c>fieldPhone</c>).</summary>
    private readonly CTextField fieldPhone = new(10);

    /// <summary>The "search AND" check box (Java <c>checkAND</c>).</summary>
    private readonly VCheckBox checkAND = new();

    /// <summary>The "customers/vendors only" check box (Java <c>checkCustomer</c>).</summary>
    private readonly VCheckBox checkCustomer = new();

    /// <summary>The tooltip provider of the criteria check boxes (a WinForms control has no tooltip of its own; the ported
    /// <see cref="VCheckBox"/> keeps the Java tooltip text, which is shown through this provider â€” the same idiom
    /// <see cref="Info"/> uses for its auto-query check box).</summary>
    private readonly ToolTip m_criteriaToolTip = new();

    /// <summary>The "AND" criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout (docked to fill <c>p_criteriaGrid</c>; see the type
    /// remarks).</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>The panel that hosts the detail tabs (Java <c>tablePanel</c>).</summary>
    private readonly CPanel tablePanel = new();

    /// <summary>The detail tabbed pane (Java <c>jTab</c>).</summary>
    private readonly CTabbedPane jTab = new();

    /// <summary>The contact table (Java <c>contactTbl</c>).</summary>
    private readonly MiniTable contactTbl = new();

    /// <summary>The contact SQL (Java <c>m_sqlContact</c>).</summary>
    private string m_sqlContact = "";

    /// <summary>The location table (Java <c>addressTbl</c>).</summary>
    private readonly MiniTable addressTbl = new();

    /// <summary>The location SQL (Java <c>m_sqlAddress</c>).</summary>
    private string m_sqlAddress = "";

    /// <summary>The partner of the lead row the detail tabs were loaded for (Java <c>m_C_BPartner_ID</c>).</summary>
    private int m_C_BPartner_ID;

    /// <summary>Index of the parsed address column in the location layout (Java <c>ADDRESS_INDEX</c>).</summary>
    private static int s_addressIndex;

    /// <summary>
    /// Static setup: adds the criteria fields and builds the detail tabs (Java <c>statInit</c>).
    /// </summary>
    private void StatInit()
    {
        labelValue.Text = Msg.GetMsg(Env.GetCtx(), "Value");
        fieldValue.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldValue);

        labelName.Text = Msg.GetMsg(Env.GetCtx(), "Name");
        fieldName.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldName);

        labelContact.Text = Msg.GetMsg(Env.GetCtx(), "Contact");
        fieldContact.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldContact);

        labelEMail.Text = Msg.GetMsg(Env.GetCtx(), "EMail");
        fieldEMail.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldEMail);

        labelPostal.Text = Msg.GetMsg(Env.GetCtx(), "Postal");
        fieldPostal.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldPostal);

        labelPhone.Text = Msg.Translate(Env.GetCtx(), "Phone");
        fieldPhone.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldPhone);

        checkAND.Text = Msg.GetMsg(Env.GetCtx(), "SearchAND");
        m_criteriaToolTip.SetToolTip(checkAND, Msg.GetMsg(Env.GetCtx(), "SearchANDInfo"));
        checkAND.Checked = true;
        checkAND.Click += (_, _) => ActionPerformed(string.Empty, checkAND);
        checkCustomer.Text = m_isSOTrx ? Msg.GetMsg(Env.GetCtx(), "OnlyCustomers") : Msg.GetMsg(Env.GetCtx(), "OnlyVendors");
        checkCustomer.Checked = m_isSOMatch;
        checkCustomer.Click += (_, _) => ActionPerformed(string.Empty, checkCustomer);

        //  Setup the Grid (Java: p_criteriaGrid.setLayout(new ALayout()) â€” see the type remarks)
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //
        AddCriteria(labelValue, new ALayoutConstraint(0, 0));
        AddCriteria(fieldValue, null);
        AddCriteria(labelContact, null);
        AddCriteria(fieldContact, null);
        AddCriteria(labelPhone, null);
        AddCriteria(fieldPhone, null);
        AddCriteria(checkCustomer, null);
        //
        AddCriteria(labelName, new ALayoutConstraint(1, 0));
        AddCriteria(fieldName, null);
        AddCriteria(labelEMail, null);
        AddCriteria(fieldEMail, null);
        AddCriteria(labelPostal, null);
        AddCriteria(fieldPostal, null);
        AddCriteria(checkAND, null);

        //  Contact Tab
        var s_layoutContact = new ColumnInfo[]
        {
            new(" ", "AD_User_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "C_Greeting_ID"),
                "(SELECT g.Greeting from C_Greeting g WHERE g.C_Greeting_ID = AD_User.C_Greeting_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Title"), "Title", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "C_Location_ID"),
                "(SELECT a.Name from C_BPartner_Location a WHERE AD_User.C_BPartner_Location_ID=a.C_BPartner_Location_ID)",
                typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone"), "Phone", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone2"), "Phone2", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Fax"), "Fax", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "EMail"), "EMail", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "LastContact"), "LastContact", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "LastResult"), "LastResult", typeof(string)),
        };
        //  From Clause
        var s_sqlFrom = "AD_User";
        //  Where Clause
        var s_sqlWhere = "C_BPartner_ID = ?  and IsActive = 'Y'";
        m_sqlContact = contactTbl.PrepareTable(s_layoutContact, s_sqlFrom, s_sqlWhere, false, "AD_User") ?? "";
        contactTbl.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 255 : 110);
        contactTbl.SetMultiSelection(false);
        AddInfoMouseListener(contactTbl);
        contactTbl.SetShowTotals(false);
        contactTbl.AutoSize();
        contactTbl.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        contactTbl.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();

        //  Location Tab
        var s_layoutAddress = new ColumnInfo[]
        {
            new(" ", "l.C_BPartner_Location_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "l.Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone"), "l.Phone", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone2"), "l.Phone2", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Fax"), "l.Fax", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Address"), "a.Address1", typeof(string)),   //  Replaced with parsed value
            new(Msg.Translate(Env.GetCtx(), "IsShipTo"), "l.IsShipTo", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "IsBillTo"), "l.IsBillTo", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "IsRemitTo"), "l.IsRemitTo", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "IsPayFrom"), "l.IsPayFrom", typeof(bool)),
        };
        s_addressIndex = 5;
        //  From Clause
        var s_locationFrom = "C_BPartner_Location l"
            + " LEFT OUTER JOIN C_Location a ON (l.C_Location_ID=a.C_Location_ID)";
        //  Where Clause
        var s_locationWhere = "l.C_BPartner_ID = ? and l.IsActive = 'Y'";
        m_sqlAddress = addressTbl.PrepareTable(s_layoutAddress, s_locationFrom, s_locationWhere, false, "l") ?? "";
        addressTbl.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 255 : 110);
        addressTbl.SetMultiSelection(false);
        AddInfoMouseListener(addressTbl);
        addressTbl.SetShowTotals(false);
        addressTbl.AutoSize();
        addressTbl.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        addressTbl.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();

        AddTab(Msg.Translate(Env.GetCtx(), "Contact"), contactTbl);
        AddTab(Msg.Translate(Env.GetCtx(), "Location"), addressTbl);
        jTab.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 250 : 105);
        tablePanel.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 255 : 110);
        tablePanel.Controls.Add(jTab);
        jTab.Dock = DockStyle.Fill;

        //  Details Panel
        p_detailTaskPane.SetTitle(Msg.Translate(Env.GetCtx(), "ContactAndAddress"));
        p_detailTaskPane.Add(tablePanel);
        tablePanel.Dock = DockStyle.Fill;
        p_detailTaskPane.Visible = true;
        //	The ported CollapsiblePanel auto-sizes its rows, and its content panel hosts the tab pane with Dock.Fill (no preferred
        //	size), so the content row collapsed to a few pixels and the Contact/Location tabs were invisible. A minimum height taken
        //	from the Java jTab preferred size (250) plus the title row keeps the contact information visible.
        p_detailTaskPane.MinimumSize = new Size(0, jTab.MinimumSize.Height + 40);
    }   //  StatInit

    /// <summary>
    /// Dynamic initialisation: sets the criteria from the record id, the value or the context (Java
    /// <c>initInfo(int, String)</c>).
    /// </summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the query value, or <see langword="null"/>.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        //  Get indexes. No entry of the main layout carries a key-pair SQL, so both stay -1 (faithfully kept Java code).
        for (var i = 0; i < s_Layout.Length; i++)
        {
            if (s_Layout[i].GetIDcolSQL().IndexOf("AD_User_ID", StringComparison.Ordinal) != -1)
            {
                m_AD_User_ID_index = i;
            }

            if (s_Layout[i].GetIDcolSQL().IndexOf("C_BPartner_Location_ID", StringComparison.Ordinal) != -1)
            {
                m_C_BPartner_Location_ID_index = i;
            }
        }

        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        if (record_id != 0)     //  A record is defined
        {
            fieldID = record_id;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                //  Put the query string in Name if not fully numeric
                if (!Regex.IsMatch(value, "\\D"))   //  If value has no non-digit characters, use the Value
                {
                    fieldValue.Text = value;
                }
                else
                {
                    fieldName.Text = value;         //  A few non-digit characters might be in the name. E.g. 451Group, 1st Choice, ...
                }
            }
            else
            {
                //  Try to find the fieldID from the context
                var bp = Env.GetContext(Env.GetCtx(), p_WindowNo, "C_BPartner_ID");
                if (bp.Length != 0
                    && int.TryParse(bp, NumberStyles.Integer, CultureInfo.InvariantCulture, out var partnerId))
                {
                    fieldID = partnerId;
                }
            }
        }
    }   //  InitInfo

    /// <summary>
    /// Refreshes the contact and location tabs of the lead row (Java <c>refresh</c>, renamed because
    /// <see cref="Control.Refresh()"/> is the WinForms repaint). Java posts the work with
    /// <c>SwingUtilities.invokeLater</c>; the port posts it with <see cref="InvokeLater"/>.
    /// </summary>
    private void RefreshDetails()
    {
        //  Invoke later to not delay events.
        InvokeLater(() =>
        {
            //  Contact tab
            log.Finest(m_sqlContact);
            try
            {
                using var pstmt = DB.PrepareStatement(m_sqlContact, [m_C_BPartner_ID], null);
                using var rs = pstmt.ExecuteReader();
                contactTbl.LoadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, m_sqlContact, e);
            }

            //  Address tab
            log.Finest(m_sqlAddress);
            try
            {
                using var pstmt = DB.PrepareStatement(m_sqlAddress, [m_C_BPartner_ID], null);
                using var rs = pstmt.ExecuteReader();
                addressTbl.LoadTable(rs);
            }
            catch (Exception e)
            {
                //  Java logs m_sqlContact in this catch block (copy/paste); kept as it is.
                log.Log(LogLevel.Warning, m_sqlContact, e);
            }

            var trxName = Trx.CreateTrxName();
            for (var row = 0; row < addressTbl.GetRowCount(); row++)
            {
                var locId = 0;
                var locData = addressTbl.GetValueAt(row,
                    addressTbl.ConvertColumnIndexToView(addressTbl.GetKeyColumnIndex()));
                if (locData is IDColumn dataColumn)
                {
                    locId = dataColumn.GetRecord_ID() ?? 0;
                }

                var loc = MLocation.GetBPLocation(Env.GetCtx(), locId, trxName);
                addressTbl.SetValueAt(loc?.ToString() ?? "", row, addressTbl.ConvertColumnIndexToView(s_addressIndex));
            }

            Trx.Get(trxName, false)?.Close();
            addressTbl.AutoSize();
        });
    }   //  RefreshDetails

    /// <summary>
    /// A record was selected: refresh the detail tabs and expand them (Java <c>recordSelected</c>).
    /// </summary>
    /// <param name="key">the key of the selected record.</param>
    protected override void RecordSelected(int key)
    {
        m_C_BPartner_ID = GetSelectedRowKey() ?? 0;
        RefreshDetails();
        p_detailTaskPane.SetCollapsed(false);
    }

    /// <summary>
    /// No record was selected: collapse the detail tabs (Java <c>noRecordSelected</c>).
    /// </summary>
    protected override void NoRecordSelected()
    {
        //  Nothing was selected, or the query is empty - close the panel
        m_C_BPartner_ID = 0;
        p_detailTaskPane.SetCollapsed(true);
    }

    /// <summary>
    /// Constructs the dynamic SQL WHERE clause, including the first AND (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <returns>the SQL WHERE clause.</returns>
    protected override string GetSQLWhere()
    {
        var list = new List<string>();
        //  => ID
        if (IsResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            list.Add("C_BPartner.C_BPartner_ID = ?");
        }

        //  => Value
        if (IsValidSQLText(fieldValue))
        {
            list.Add("UPPER(C_BPartner.Value) LIKE ?");
        }

        //  => Name
        if (IsValidSQLText(fieldName))
        {
            list.Add("UPPER(C_BPartner.Name) LIKE ?");
        }

        //  => Contact
        if (IsValidSQLText(fieldContact))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.Name) LIKE ?)");
        }

        //  => EMail
        if (IsValidSQLText(fieldEMail))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.EMail) LIKE ?)");
        }

        //  => Phone
        if (IsValidSQLText(fieldPhone))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.Phone) LIKE ?)");
        }

        //  => Postal
        if (IsValidSQLText(fieldPostal))
        {
            list.Add("C_BPartner_ID IN (Select C_BPartner_ID FROM C_BPartner_Location bpl, "
                + "C_Location l where l.C_Location_ID = bpl.C_Location_ID AND UPPER(Postal) LIKE ?)");
        }

        var sql = new StringBuilder();
        var size = list.Count;
        //  Just one
        if (size == 1)
        {
            sql.Append(" AND ").Append(list[0]);
        }
        else if (size > 1)
        {
            var and = checkAND.Checked;
            sql.Append(" AND ");
            if (!and)
            {
                sql.Append('(');
            }

            for (var i = 0; i < size; i++)
            {
                if (i > 0)
                {
                    sql.Append(and ? " AND " : " OR ");
                }

                sql.Append(list[i]);
            }

            if (!and)
            {
                sql.Append(')');
            }
        }

        //  Static SQL
        if (checkCustomer.Checked)
        {
            sql.Append(" AND ");
            if (m_isSOTrx)
            {
                sql.Append("C_BPartner.IsCustomer='Y'");
            }
            else
            {
                sql.Append("C_BPartner.IsVendor='Y'");
            }
        }

        return sql.ToString();
    }   //  GetSQLWhere

    /// <summary>
    /// Returns the positional parameters of <see cref="GetSQLWhere"/>, in the Java binding order (Java
    /// <c>setParameters(PreparedStatement, boolean)</c>; see the type remarks).
    /// </summary>
    /// <param name="forCount">whether the values are for the count statement.</param>
    /// <returns>the positional parameter list.</returns>
    protected override IReadOnlyList<object?> SetParameters(bool forCount)
    {
        //  Java binds the same values for the count statement: this window has no select-list placeholders.
        var parameters = new List<object?>();
        //  => ID
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
            log.Fine("Record ID: " + fieldID);
        }

        //  => Value
        if (IsValidSQLText(fieldValue))
        {
            parameters.Add(GetSQLText(fieldValue));
            log.Fine("Value: " + fieldValue.Text);
        }

        //  => Name
        if (IsValidSQLText(fieldName))
        {
            parameters.Add(GetSQLText(fieldName));
            log.Fine("Name: " + fieldName.Text);
        }

        //  => Contact
        if (IsValidSQLText(fieldContact))
        {
            parameters.Add(GetSQLText(fieldContact));
            log.Fine("Contact: " + fieldContact.Text);
        }

        //  => EMail
        if (IsValidSQLText(fieldEMail))
        {
            parameters.Add(GetSQLText(fieldEMail));
            log.Fine("EMail: " + fieldEMail.Text);
        }

        //  => Phone
        if (IsValidSQLText(fieldPhone))
        {
            parameters.Add(GetSQLText(fieldPhone));
            log.Fine("Phone: " + fieldPhone.Text);
        }

        //  => Postal
        if (IsValidSQLText(fieldPostal))
        {
            parameters.Add(GetSQLText(fieldPostal));
            log.Fine("Postal: " + fieldPostal.Text);
        }

        return parameters;
    }   //  SetParameters

    /// <summary>
    /// Saves the selection details (partner, contact and location) for the callouts to read (Java
    /// <c>saveSelectionDetail</c>).
    /// </summary>
    /// <remarks>Java declares the method <c>public</c>; C# does not allow an override to widen accessibility, so the
    /// override stays <c>protected</c> as in <see cref="Info"/> (see the type remarks).</remarks>
    protected override void SaveSelectionDetail()
    {
        var table = p_table;
        if (table is null)
        {
            return;
        }

        var row = table.GetSelectedRow();
        if (row == -1)
        {
            return;
        }

        var adUserId = 0;
        var cbPartnerLocationId = 0;

        if (m_AD_User_ID_index != -1)
        {
            var data = table.GetValueAt(row, table.ConvertColumnIndexToView(m_AD_User_ID_index));
            if (data is KeyNamePair pair)
            {
                adUserId = pair.Key;
            }
        }

        if (m_C_BPartner_Location_ID_index != -1)
        {
            var data = table.GetValueAt(row, table.ConvertColumnIndexToView(m_C_BPartner_Location_ID_index));
            if (data is KeyNamePair pair)
            {
                cbPartnerLocationId = pair.Key;
            }
        }

        //  publish for the Callout to read
        var id = GetSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_BPartner_ID",
            id?.ToString(CultureInfo.InvariantCulture) ?? "0");
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "AD_User_ID",
            adUserId.ToString(CultureInfo.InvariantCulture));
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_BPartner_Location_ID",
            cbPartnerLocationId.ToString(CultureInfo.InvariantCulture));
    }   //  SaveSelectionDetail

    /// <summary>
    /// Shows the invoice history of a partner (Java <c>showHistory</c>).
    /// </summary>
    /// <param name="record_id">the partner id.</param>
    protected override void ShowHistory(int record_id)
    {
        log.Info("");
        var cBPartnerId = record_id;
        if (cBPartnerId <= 0)
        {
            return;
        }

        using var history = new InvoiceHistory(this, cBPartnerId, 0, 0, 0);
        history.ShowDialog();
    }   //  ShowHistory

    /// <summary>Whether the partner window has a history (Java <c>hasHistory</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasHistory() => true;   //  hasHistory

    /// <summary>
    /// Zooms to the partner window of a record (Java <c>zoom</c>).
    /// </summary>
    /// <param name="record_ID">the partner id.</param>
    protected override void Zoom(int record_ID)
    {
        log.Info("InfoBPartner.zoom");
        //  Java boxes the id into an Integer and tests it for null; a boxed int is never null, so no test is carried.
        var cBPartnerId = record_ID;

        var query = new MQuery("C_BPartner");
        query.AddRestriction("C_BPartner_ID", MQuery.EQUAL, cBPartnerId);
        query.SetRecordCount(1);
        var adWindowNo = GetAD_Window_ID("C_BPartner", true);   //  SO
        Zoom(adWindowNo, query);
    }   //  Zoom

    /// <summary>Whether the partner window has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;  //  hasZoom

    /// <summary>
    /// Overrides the transaction flag used by the "customers/vendors only" filter (Java <c>set_isSOTrx</c>).
    /// </summary>
    /// <param name="trx">whether the window searches sales partners.</param>
    protected void Set_isSOTrx(bool trx) => m_isSOTrx = trx;

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
    {
        //  All the tracked fields
        return fieldValue.HasChanged()
               || fieldName.HasChanged()
               || fieldContact.HasChanged()
               || fieldEMail.HasChanged()
               || fieldPostal.HasChanged()
               || fieldPhone.HasChanged()
               || checkAND.HasChanged()
               || checkCustomer.HasChanged();
    }

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fieldValue.Set_oldValue();
        fieldName.Set_oldValue();
        fieldContact.Set_oldValue();
        fieldEMail.Set_oldValue();
        fieldPostal.Set_oldValue();
        fieldPhone.Set_oldValue();
        checkAND.Set_oldValue();
        checkCustomer.Set_oldValue();
    }

    /// <summary>
    /// Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).
    /// </summary>
    protected override void ClearParameters()
    {
        fieldValue.SetValue("");
        fieldName.SetValue("");
        fieldContact.SetValue("");
        fieldEMail.SetValue("");
        fieldPostal.SetValue("");
        fieldPhone.SetValue("");
        checkCustomer.Checked = m_isSOMatch;    //  Customers Only
        checkAND.Checked = true;                //  Use AND
    }

    /// <summary>
    /// Adds a criterion control to the criteria panel and registers it with the <see cref="ALayout"/> (the port
    /// substitute for <c>p_criteriaGrid.add(comp, constraint)</c>; see the type remarks).
    /// </summary>
    /// <param name="control">the criterion control.</param>
    /// <param name="constraint">the row/column constraint, or <see langword="null"/> to append to the last row.</param>
    private void AddCriteria(Control control, ALayoutConstraint? constraint)
    {
        //  Register the constraint before the child is added: adding a child triggers a layout pass, and the engine would
        //  otherwise register it a second time under a null constraint (ALayout.CheckComponents only skips known children).
        m_criteriaLayout.AddLayoutComponent(control, constraint);
        m_criteriaPanel.Controls.Add(control);
    }

    /// <summary>
    /// Adds a tab whose content is wrapped in a scroll pane (Java <c>jTab.addTab(title, new JScrollPane(view))</c>).
    /// </summary>
    /// <param name="title">the tab title.</param>
    /// <param name="content">the tab content.</param>
    private void AddTab(string title, Control content)
    {
        content.Dock = DockStyle.Fill;
        var scroll = new CScrollPane(content);
        jTab.InsertTab(title, null, scroll, null, jTab.TabPages.Count);
    }

    /// <summary>
    /// Installs the ENTER action on a text field (Java's <c>addActionListener</c> on a <c>JTextField</c>): the same idiom
    /// the ported <c>Find</c> uses.
    /// </summary>
    /// <param name="field">the field.</param>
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

    /// <summary>
    /// Subscribes the three mouse callbacks Java's <c>addMouseListener(this)</c> installed on a detail table.
    /// </summary>
    /// <param name="table">the detail table.</param>
    private void AddInfoMouseListener(MiniTable table)
    {
        table.MouseDoubleClick += (_, e) => MouseClicked(e);
        table.MouseDown += (_, e) => MousePressed(e);
        table.MouseUp += (_, e) => MouseReleased(e);
    }

    /// <summary>
    /// Runs an action on the UI thread, as Java's <c>SwingUtilities.invokeLater</c> did: the action is posted with
    /// <see cref="Control.BeginInvoke(Delegate)"/> once the form has a handle and run inline before that, because no other
    /// thread can observe the form yet.
    /// </summary>
    /// <param name="action">the action.</param>
    private void InvokeLater(Action action)
    {
        //	Java's invokeLater posts to the EDT unconditionally; a disposed WinForms control cannot queue work and the
        //	control it would touch is gone, so the post is dropped (the same re-entrancy guard the base worker uses).
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (IsHandleCreated)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    /// <summary>Disposes the criteria tooltip provider the port created outside the control tree (see
    /// <see cref="Info.DisposePortComponents"/>).</summary>
    protected override void DisposePortComponents() => m_criteriaToolTip.Dispose();
}   //  InfoBPartner