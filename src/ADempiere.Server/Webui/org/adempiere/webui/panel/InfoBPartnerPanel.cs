using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.@event;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoBPartnerPanel</c> (Java 817 lines): the business-partner info window. It
/// filters partners by ID / value / name / contact / e-mail / phone / postal code (joined with AND or OR by the
/// SearchAND checkbox) plus the only-customers / only-vendors checkbox, shows the partner list (value, name, group,
/// open balance, available/used credit, revenue) and, in the collapsible south region, the Contact and Location tabs
/// of the selected partner.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>EventListener</c> and <c>WTableModelListener</c>; the port inherits the base
/// <see cref="InfoPanel"/> listener plumbing and registers private adapters for the table-model listeners and the
/// contact/address table action listeners (the port has no ZK event bus).</item>
/// <item><c>Textbox.setMaxlength</c> is the ported member; <c>text</c> is <see cref="Component.Textbox.setText"/>; the
/// list box's <c>getModel()</c> is the ported <c>ListModelTable&lt;object?&gt;</c>.</item>
/// <item><c>info.setVisible(true)</c> for the InvoiceHistory is the ported <c>Window.setVisible</c>; the history window
/// is created the same way as in Java.</item>
/// </list>
/// </remarks>
public class InfoBPartnerPanel : InfoPanel
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 5677624151607188344L;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>m_isSOTrx</c>: sales-order transaction (customer) flag.</summary>
    public bool m_isSOTrx { get; set; }

    /// <summary>Java <c>m_isSOMatch</c>: whether the only-customers/vendors checkbox starts selected.</summary>
    public bool m_isSOMatch { get; set; } = true;

    /// <summary>Java <c>m_AD_User_ID</c>.</summary>
    private int m_AD_User_ID = -1;

    /// <summary>Java <c>m_C_BPartner_Location_ID</c>.</summary>
    private int m_C_BPartner_Location_ID = -1;

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = "C_BPartner";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = "C_BPartner.Value";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
        new(" ", "C_BPartner.C_BPartner_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "Value"), "C_BPartner.Value", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Name"), "C_BPartner.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BP_Group_ID"),
            "(SELECT bpg.Name FROM C_BP_Group bpg WHERE bpg.C_BP_Group_ID = C_BPartner.C_BP_Group_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "TotalOpenBalance"), "C_BPartner.TotalOpenBalance", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "SO_CreditAvailable"),
            "C_BPartner.SO_CreditLimit-C_BPartner.SO_CreditUsed AS SO_CreditAvailable", typeof(decimal), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "SO_CreditUsed"), "C_BPartner.SO_CreditUsed", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "Revenue"), "C_BPartner.ActualLifetimeValue", typeof(decimal)),
    ];

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>labelValue</c>.</summary>
    private Component.Label labelValue = new();

    /// <summary>Java <c>fieldValue</c>.</summary>
    public Component.Textbox fieldValue { get; set; } = new();

    /// <summary>Java <c>labelName</c>.</summary>
    private Component.Label labelName = new();

    /// <summary>Java <c>fieldName</c>.</summary>
    public Component.Textbox fieldName { get; set; } = new();

    /// <summary>Java <c>labelContact</c>.</summary>
    private Component.Label labelContact = new();

    /// <summary>Java <c>fieldContact</c>.</summary>
    public Component.Textbox fieldContact { get; set; } = new();

    /// <summary>Java <c>labelEMail</c>.</summary>
    private Component.Label labelEMail = new();

    /// <summary>Java <c>fieldEMail</c>.</summary>
    public Component.Textbox fieldEMail { get; set; } = new();

    /// <summary>Java <c>labelPostal</c>.</summary>
    private Component.Label labelPostal = new();

    /// <summary>Java <c>fieldPostal</c>.</summary>
    public Component.Textbox fieldPostal { get; set; } = new();

    /// <summary>Java <c>labelPhone</c>.</summary>
    private Component.Label labelPhone = new();

    /// <summary>Java <c>fieldPhone</c>.</summary>
    public Component.Textbox fieldPhone { get; set; } = new();

    /// <summary>Java <c>checkAND</c> (SearchAND).</summary>
    public Component.Checkbox checkAND { get; set; } = new();

    /// <summary>Java <c>checkCustomer</c> (only customers/vendors).</summary>
    public Component.Checkbox checkCustomer { get; set; } = new();

    /// <summary>Java <c>detailTabBox</c> (Contact / Location tabs).</summary>
    public Component.Tabbox detailTabBox { get; private set; } = new();

    /// <summary>Java <c>contactTbl</c> (the Contact tab table).</summary>
    public Component.WListbox contactTbl { get; private set; } = Component.ListboxFactory.newDataTable();

    /// <summary>Java <c>m_sqlContact</c>.</summary>
    private string? m_sqlContact;

    /// <summary>Java <c>addressTbl</c> (the Location tab table).</summary>
    public Component.WListbox addressTbl { get; private set; } = Component.ListboxFactory.newDataTable();

    /// <summary>Java <c>m_sqlAddress</c>.</summary>
    private string? m_sqlAddress;

    /// <summary>Java <c>m_C_BPartner_ID</c>.</summary>
    private int m_C_BPartner_ID;

    /// <summary>Java <c>ADDRESS_INDEX</c>.</summary>
    private static int ADDRESS_INDEX;

    /// <summary>Java deprecated ctor <c>InfoBPartnerPanel(int record_id, String value, int windowNo, boolean isSOTrx,
    /// boolean isSOMatch, boolean multipleSelection, String whereClause)</c>.</summary>
    public InfoBPartnerPanel(int recordId, string? value, int windowNo, bool isSOTrx, bool isSOMatch,
        bool multipleSelection, string? whereClause)
        : this(windowNo, true, recordId, value, isSOTrx, isSOMatch, multipleSelection, false, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showBPartner"/>.</summary>
    public InfoBPartnerPanel(int recordId, string? value, int windowNo)
        : this(windowNo, true, recordId, value, true, false, false, false, "")
    {
    }

    /// <summary>Java <c>InfoBPartnerPanel(int windowNo, boolean modal, int record_id, String value, boolean isSOTrx,
    /// boolean isSOMatch, boolean multipleSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoBPartnerPanel(int windowNo, bool modal, int recordId, string? value, bool isSOTrx, bool isSOMatch,
        bool multipleSelection, bool saveResults, string? whereClause)
        : base(windowNo, modal, "C_BPartner", "C_BPartner_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        log.Info(value + ", WHERE=" + whereClause);
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoBPartner"));
        m_isSOTrx = isSOTrx;
        m_isSOMatch = isSOMatch;
        //
        var where = new System.Text.StringBuilder();
        where.Append("C_BPartner.IsSummary='N' AND C_BPartner.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(whereClause);
        }

        setWhereClause(where.ToString());
        setTableLayout(s_Layout);
        setFromClause(s_From);
        setOrderClause(s_Order);
        //
        setShowTotals(true);
        //
        statInit();
        initInfo(recordId, value, false);
        //
        if (autoQuery() || recordId != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }
        //
        p_loadedOK = true;
    }

    /// <summary>Java <c>initComponents()</c>: the six criteria labels + textboxes, the AND checkbox and the
    /// only-customers/vendors checkbox.</summary>
    private void initComponents()
    {
        labelValue = new Component.Label();
        labelValue.setValue(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Value")));
        labelName = new Component.Label();
        labelName.setValue(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Name")));
        labelContact = new Component.Label();
        labelContact.setValue(Msg.Translate(Env.GetCtx(), "Contact"));
        labelEMail = new Component.Label();
        labelEMail.setValue(Msg.GetMsg(Env.GetCtx(), "EMail"));
        labelPostal = new Component.Label();
        labelPostal.setValue(Msg.GetMsg(Env.GetCtx(), "Postal"));
        labelPhone = new Component.Label();
        labelPhone.setValue(Msg.Translate(Env.GetCtx(), "Phone"));

        fieldID = 0;  //  Record_ID
        //
        fieldValue = new Component.Textbox();
        fieldValue.setMaxlength(40);
        fieldValue.setAttribute("zk_component_ID", "Lookup_Criteria_fieldValue");
        fieldValue.addEventListener("onChange", this);
        //
        fieldName = new Component.Textbox();
        fieldName.setMaxlength(40);
        fieldName.setAttribute("zk_component_ID", "Lookup_Criteria_fieldName");
        fieldName.addEventListener("onChange", this);
        //
        fieldContact = new Component.Textbox();
        fieldContact.setMaxlength(40);
        fieldContact.setAttribute("zk_component_ID", "Lookup_Criteria_fieldContact");
        fieldContact.addEventListener("onChange", this);
        //
        fieldEMail = new Component.Textbox();
        fieldEMail.setMaxlength(40);
        fieldEMail.setAttribute("zk_component_ID", "Lookup_Criteria_fieldEMail");
        fieldEMail.addEventListener("onChange", this);
        //
        fieldPostal = new Component.Textbox();
        fieldPostal.setMaxlength(40);
        fieldPostal.setAttribute("zk_component_ID", "Lookup_Criteria_fieldPostal");
        fieldPostal.addEventListener("onChange", this);
        //
        fieldPhone = new Component.Textbox();
        fieldPhone.setMaxlength(40);
        fieldPhone.setAttribute("zk_component_ID", "Lookup_Criteria_fieldPhone");
        fieldPhone.addEventListener("onChange", this);
        //
        checkAND = new Component.Checkbox();
        checkAND.setText(Msg.GetMsg(Env.GetCtx(), "SearchAND"));
        checkAND.setName("SearchAND");
        checkAND.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "SearchANDInfo"));
        checkAND.setSelected(true);
        checkAND.addActionListener(this);
        checkAND.setAttribute("zk_component_ID", "Lookup_Criteria_checkAND");
        //
        checkCustomer = new Component.Checkbox();
        checkCustomer.addActionListener(this);
        checkCustomer.setAttribute("zk_component_ID", "Lookup_Criteria_checkCustomer");
        checkCustomer.setName("checkCustomer");
        if (m_isSOTrx)
        {
            checkCustomer.setLabel(Msg.GetMsg(Env.GetCtx(), "OnlyCustomers"));
        }
        else
        {
            checkCustomer.setLabel(Msg.GetMsg(Env.GetCtx(), "OnlyVendors"));
        }

        checkCustomer.setSelected(m_isSOMatch);
    }

    /// <summary>Java <c>statInit()</c>: the criteria rows, the Contact/Location tabs with their tables and the detail
    /// layout in the collapsible south region.</summary>
    private void statInit()
    {
        initComponents();

        fieldValue.setWidth("100%");
        fieldContact.setWidth("100%");
        fieldPhone.setWidth("100%");
        fieldName.setWidth("100%");
        fieldEMail.setWidth("100%");
        fieldPostal.setWidth("100%");

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(labelValue.rightAlign());
        row.appendChild(fieldValue);
        row.appendChild(labelContact.rightAlign());
        row.appendChild(fieldContact);
        row.appendChild(labelPhone.rightAlign());
        row.appendChild(fieldPhone);
        row.appendChild(checkCustomer);

        row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(labelName.rightAlign());
        row.appendChild(fieldName);
        row.appendChild(labelEMail.rightAlign());
        row.appendChild(fieldEMail);
        row.appendChild(labelPostal.rightAlign());
        row.appendChild(fieldPostal);
        row.appendChild(checkAND);

        statusBar.setEastVisibility(false);

        //  Contact tab.
        ColumnInfo[] s_layoutContact =
        [
            new(" ", "AD_User_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "C_Greeting_ID"),
                "(SELECT g.Greeting from C_Greeting g WHERE g.C_Greeting_ID = AD_User.C_Greeting_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Title"), "Title", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "C_Location_ID"),
                "(SELECT a.Name from C_BPartner_Location a WHERE AD_User.C_BPartner_Location_ID=a.C_BPartner_Location_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone"), "Phone", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone2"), "Phone2", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Fax"), "Fax", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "EMail"), "EMail", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "LastContact"), "LastContact", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "LastResult"), "LastResult", typeof(string)),
        ];
        //  From clause.
        const string s_sqlFrom = "AD_User";
        //  Where clause.
        const string s_sqlWhere = "C_BPartner_ID = ?  and IsActive = 'Y'";
        m_sqlContact = contactTbl.prepareTable(s_layoutContact, s_sqlFrom, s_sqlWhere, false, "AD_User");
        contactTbl.setMultiSelection(false);
        contactTbl.autoSize();
        (contactTbl.getModel() as Component.ListModelTable<object?>)
            ?.addTableModelListener(new TableModelAdapter(this));
        contactTbl.setAttribute("zk_component_ID", "Lookup_Data_Contact");

        //  Location tab.
        ColumnInfo[] s_layoutAddress =
        [
            new(" ", "l.C_BPartner_Location_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "l.Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone"), "l.Phone", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Phone2"), "l.Phone2", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Fax"), "l.Fax", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Address"), "a.Address1", typeof(string)),  //  Replaced with parsed value
            new(Msg.Translate(Env.GetCtx(), "IsShipTo"), "l.IsShipTo", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "IsBillTo"), "l.IsBillTo", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "IsRemitTo"), "l.IsRemitTo", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "IsPayFrom"), "l.IsPayFrom", typeof(bool)),
        ];
        ADDRESS_INDEX = 5;
        //  From clause.
        const string s_locationFrom = "C_BPartner_Location l"
            + " LEFT OUTER JOIN C_Location a ON (l.C_Location_ID=a.C_Location_ID)";
        //  Where clause.
        const string s_locationWhere = "l.C_BPartner_ID = ? and l.IsActive = 'Y'";
        m_sqlAddress = addressTbl.prepareTable(s_layoutAddress, s_locationFrom, s_locationWhere, false, "l");
        addressTbl.setMultiSelection(false);
        addressTbl.autoSize();
        (addressTbl.getModel() as Component.ListModelTable<object?>)
            ?.addTableModelListener(new TableModelAdapter(this));
        addressTbl.setAttribute("zk_component_ID", "Lookup_Data_Address");
        //
        detailTabBox.setHeight("100%");
        var tabPanels = new Component.Tabpanels();
        detailTabBox.appendChild(tabPanels);
        var tabs = new Component.Tabs();
        detailTabBox.appendChild(tabs);

        var tab = new Component.Tab(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Contact")) ?? string.Empty);
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        var desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(contactTbl);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Msg.Translate(Env.GetCtx(), "Location") ?? string.Empty);
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(addressTbl);
        tabPanels.appendChild(desktopTabPanel);

        tabs.setAttribute("zk_component_ID", "Subordinate_Tabs");

        var southSP = new Component.Borderlayout();
        var center = new Component.Center();
        var north = new Component.North();
        center.appendChild(detailTabBox);
        southSP.appendChild(north);
        southSP.appendChild(center);

        p_centerSouth.setTitle(Msg.Translate(Env.GetCtx(), "ContactAndAddress"));
        p_centerSouth.setTooltiptext(Msg.Translate(Env.GetCtx(), "ContactAndAddress"));
        p_centerSouth.appendChild(southSP);
        p_criteriaGrid.appendChild(rows);
        setSizes();

        contactTbl.addActionListener(new ContactSelectionAdapter(this));
        addressTbl.addActionListener(new AddressSelectionAdapter(this));
    }

    /// <summary>Java <c>initInfo()</c> - reset the criteria.</summary>
    public override void initInfo() => initInfo(0, "", true);

    /// <summary>Java <c>initInfo(int record_id, String value, boolean reset)</c>.</summary>
    private void initInfo(int recordId, string? value, bool reset)
    {
        if (recordId != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + recordId + " - " + value);
        }

        //  In case of reset, clear all parameters to ensure we are at a known starting point.
        if (reset)
        {
            clearParameters();
        }

        //
        if (recordId != 0)  //  A record is defined.
        {
            fieldID = recordId;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                //  Put query string in Name if not fully numeric.
                if (!System.Text.RegularExpressions.Regex.IsMatch(value, @".*\D+.*"))
                {
                    //  If value has no non-digit characters, use the Value.
                    fieldValue.setText(value);
                }
                else
                {
                    //  A few non-digit characters might be in the name. E.g. 451Group, 1st Choice, ...
                    fieldName.setText(value);
                }
            }
            else
            {
                //  Try to find the fieldID from the context.
                var bp = Env.GetContext(Env.GetCtx(), p_WindowNo, "C_BPartner_ID");
                if (!string.IsNullOrEmpty(bp) && int.TryParse(bp, out var bpartnerId))
                {
                    fieldID = bpartnerId;
                }
            }
        }
    }  //  initInfo

    /// <summary>Java <c>recordSelected(int key)</c>: stores the partner id, refreshes the detail and opens the south
    /// region.</summary>
    protected override void recordSelected(int key)
    {
        m_C_BPartner_ID = key;
        refresh();
        p_centerSouth.setOpen(true);
    }

    /// <summary>Java <c>noRecordSelected()</c>: nothing selected - clears the partner id and closes the south region.
    /// </summary>
    protected override void noRecordSelected()
    {
        //  Nothing was selected, or the query is empty - close the panel.
        m_C_BPartner_ID = 0;
        p_centerSouth.setOpen(false);
    }

    /// <summary>Java <c>onEvent(Event e)</c>: a subordinate-panel tab selection refreshes the detail tables, otherwise
    /// the event goes to the base panel.</summary>
    public override void onEvent(object? eventArg)
    {
        //  Handle panel specific actions and pass the event to the parent class.
        if (!p_loadedOK)
        {
            return;
        }

        var component = (eventArg as ZkEvent)?.getTarget() ?? eventArg;

        if (component is not null)
        {
            if (component is Component.Tab)  //  A tab in the subordinate panel is selected.
            {
                refresh();
                return;
            }
        }

        base.onEvent(eventArg);
    }

    /// <summary>Java <c>refresh()</c>: reloads the Contact or Location table of the selected partner (the Location
    /// tab's Address column is replaced with the parsed MLocation text) and auto-sizes the tables.</summary>
    protected override void refresh()
    {
        var leadRowKey = 0;

        if (p_table.getRowCount() > 0)
        {
            leadRowKey = p_table.getLeadRowKey();
        }

        if (m_C_BPartner_ID != leadRowKey)
        {
            m_C_BPartner_ID = leadRowKey;  //  From the main table.
        }

        if (detailTabBox.getSelectedIndex() == 0)
        {
            //  Contact tab.
            var sql = m_sqlContact ?? string.Empty;
            log.Finest(sql);
            try
            {
                var values = new object?[] { m_C_BPartner_ID };
                using var pstmt = DB.PrepareStatement(sql, values);
                using var rs = pstmt.ExecuteReader();
                contactTbl.loadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Warning, sql, e);
            }
        }
        else
        {
            //  Address tab.
            var sql = m_sqlAddress ?? string.Empty;
            log.Finest(sql);
            try
            {
                var values = new object?[] { m_C_BPartner_ID };
                using var pstmt = DB.PrepareStatement(sql, values);
                using var rs = pstmt.ExecuteReader();
                addressTbl.loadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Warning, m_sqlContact ?? string.Empty, e);
            }

            var trxName = Trx.CreateTrxName();
            for (var row = 0; row < addressTbl.getRowCount(); row++)
            {
                var loc_id = 0;
                var loc_data = addressTbl.getValueAt(row, addressTbl.getKeyColumnIndex());
                if (loc_data is IDColumn dataColumn)
                {
                    loc_id = dataColumn.GetRecord_ID() ?? 0;
                }

                var loc = MLocation.GetBPLocation(Env.GetCtx(), loc_id, trxName);
                addressTbl.setValueAt(loc?.ToString() ?? string.Empty, row, ADDRESS_INDEX);
            }

            Trx.Get(trxName, false)?.Close();
            addressTbl.autoSize();
        }
    }  //  refresh

    /// <inheritdoc />
    public override string getSQLWhere()
    {
        var list = new List<string>();
        //  => ID
        if (isResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            list.Add("C_BPartner.C_BPartner_ID = ?");
        }

        //  => Value
        if (isValidSQLText(fieldValue))
        {
            list.Add("UPPER(C_BPartner.Value) LIKE ?");
        }

        //  => Name
        if (isValidSQLText(fieldName))
        {
            list.Add("UPPER(C_BPartner.Name) LIKE ?");
        }

        //  => Contact
        if (isValidSQLText(fieldContact))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.Name) LIKE ?)");
        }

        //  => EMail
        if (isValidSQLText(fieldEMail))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.EMail) LIKE ?)");
        }

        //  => Phone
        if (isValidSQLText(fieldPhone))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.Phone) LIKE ?)");
        }

        //  => Postal
        if (isValidSQLText(fieldPostal))
        {
            list.Add("C_BPartner_ID IN (Select C_BPartner_ID FROM C_BPartner_Location bpl, "
                + "C_Location l where l.C_Location_ID = bpl.C_Location_ID AND UPPER(Postal) LIKE ?)");
        }

        var sql = new System.Text.StringBuilder();
        var size = list.Count;
        //  Just one.
        if (size == 1)
        {
            sql.Append(" AND ").Append(list[0]);
        }
        else if (size > 1)
        {
            var and = checkAND.isSelected();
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

        //  Static SQL.
        if (checkCustomer.isSelected())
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
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds ID / value / name / contact
    /// / e-mail / phone / postal through <see cref="SqlParameterBinder"/>.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        _ = forCount;
        if (pstmt is not SqlStatement statement)
        {
            return;
        }

        var values = new List<object?>();
        //  => ID
        if (fieldID != 0)
        {
            values.Add(fieldID);
            log.Fine("Record ID: " + fieldID);
        }

        //  => Value
        if (isValidSQLText(fieldValue))
        {
            values.Add(getSQLText(fieldValue));
            log.Fine("Value: " + fieldValue.getText());
        }

        //  => Name
        if (isValidSQLText(fieldName))
        {
            values.Add(getSQLText(fieldName));
            log.Fine("Name: " + fieldName.getText());
        }

        //  => Contact
        if (isValidSQLText(fieldContact))
        {
            values.Add(getSQLText(fieldContact));
            log.Fine("Contact: " + fieldContact.getText());
        }

        //  => EMail
        if (isValidSQLText(fieldEMail))
        {
            values.Add(getSQLText(fieldEMail));
            log.Fine("EMail: " + fieldEMail.getText());
        }

        //  => Phone
        if (isValidSQLText(fieldPhone))
        {
            values.Add(getSQLText(fieldPhone));
            log.Fine("Phone: " + fieldPhone.getText());
        }

        //  => Postal
        if (isValidSQLText(fieldPostal))
        {
            values.Add(getSQLText(fieldPostal));
            log.Fine("Postal: " + fieldPostal);
        }

        if (values.Count > 0)
        {
            var command = statement.Command;
            command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
        }
    }  //  setParameters

    /// <summary>Java <c>saveSelectionDetail()</c>: publishes C_BPartner_ID / AD_User_ID / C_BPartner_Location_ID into
    /// the info tab context for callouts.</summary>
    public override void saveSelectionDetail()
    {
        var row = p_table.getSelectedRow();
        if (row == -1)
        {
            return;
        }

        //  Elaine 2008/12/16
        if (m_AD_User_ID == -1)
        {
            var leadRowKey = -1;

            if (contactTbl.getRowCount() > 0)
            {
                leadRowKey = contactTbl.getLeadRowKey();
            }

            if (m_AD_User_ID != leadRowKey)
            {
                m_AD_User_ID = leadRowKey;  //  From the main table.
            }
        }

        //
        if (m_C_BPartner_Location_ID == -1)
        {
            var leadRowKey = -1;

            if (addressTbl.getRowCount() > 0)
            {
                leadRowKey = addressTbl.getLeadRowKey();
            }

            if (m_C_BPartner_Location_ID != leadRowKey)
            {
                m_C_BPartner_Location_ID = leadRowKey;  //  From the main table.
            }
        }

        //  Publish for Callout to read.
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_BPartner_ID", m_C_BPartner_ID.ToString());
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "AD_User_ID", m_AD_User_ID.ToString());
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_BPartner_Location_ID",
            m_C_BPartner_Location_ID.ToString());
    }  //  saveSelectionDetail

    /// <summary>Java <c>showHistory()</c>: opens the InvoiceHistory of the selected partner.</summary>
    protected override void showHistory()
    {
        log.Info("");
        var C_BPartner_ID = getSelectedRowKey();
        if (C_BPartner_ID is null)
        {
            return;
        }

        var ih = new InvoiceHistory(this, C_BPartner_ID.Value, 0, 0, 0);
        ih.setVisible(true);
    }  //  showHistory

    /// <summary>Java <c>hasHistory()</c> - true.</summary>
    protected override bool hasHistory() => true;

    /// <summary>Java <c>zoom()</c>: zooms to the C_BPartner window for the selected partner.</summary>
    public override void zoom()
    {
        log.Info("InfoBPartner.zoom");
        var C_BPartner_ID = getSelectedRowKey();
        if (C_BPartner_ID is null)
        {
            return;
        }

        var query = new MQuery("C_BPartner");
        query.AddRestriction("C_BPartner_ID", MQuery.EQUAL, C_BPartner_ID);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("C_BPartner", true);  //  SO
        AEnv.zoom(AD_WindowNo, query);
    }  //  zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any tracked filter field changed since the last query.
    /// </summary>
    protected override bool hasOutstandingChanges()
        => fieldValue.hasChanged()
           || fieldName.hasChanged()
           || fieldContact.hasChanged()
           || fieldEMail.hasChanged()
           || fieldPhone.hasChanged()
           || fieldPostal.hasChanged()
           || checkCustomer.hasChanged()
           || checkAND.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: copies the current value to the old value of every tracked field.
    /// </summary>
    protected override void setFieldOldValues()
    {
        fieldValue.set_oldValue();
        fieldName.set_oldValue();
        fieldContact.set_oldValue();
        fieldEMail.set_oldValue();
        fieldPhone.set_oldValue();
        fieldPostal.set_oldValue();
        checkCustomer.set_oldValue();
        checkAND.set_oldValue();
    }

    /// <summary>Java <c>clearParameters()</c>: clears all fields and sets the default checkbox values.</summary>
    private void clearParameters()
    {
        //  Clear fields and set defaults.
        fieldValue.setText("");
        fieldName.setText("");
        fieldContact.setText("");
        fieldEMail.setText("");
        fieldPhone.setText("");
        fieldPostal.setText("");
        checkCustomer.setSelected(m_isSOMatch);  //  Customers Only
        checkAND.setSelected(true);  //  Use AND
    }

    /// <summary>Java anonymous table-model listener (<c>contactTbl.getModel().addTableModelListener(this)</c>).
    /// </summary>
    private sealed class TableModelAdapter : WTableModelListener
    {
        private readonly InfoBPartnerPanel panel;

        public TableModelAdapter(InfoBPartnerPanel panel) => this.panel = panel;

        /// <summary>Java <c>tableChanged(WTableModelEvent)</c>.</summary>
        public void tableChanged(WTableModelEvent e) => panel.tableChanged(e);
    }

    /// <summary>Java anonymous contact-table action listener: remembers the selected lead row key as
    /// <c>m_AD_User_ID</c>.</summary>
    private sealed class ContactSelectionAdapter
    {
        private readonly InfoBPartnerPanel panel;

        public ContactSelectionAdapter(InfoBPartnerPanel panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            _ = eventArg;
            var leadRowKey = 0;

            //  Java: if (contactTbl != null || contactTbl.getRowCount() > 0) leadRowKey = contactTbl.getLeadRowKey();
            if (panel.contactTbl.getRowCount() > 0)
            {
                leadRowKey = panel.contactTbl.getLeadRowKey();
            }

            if (panel.m_AD_User_ID != leadRowKey)
            {
                panel.m_AD_User_ID = leadRowKey;  //  From the contact table.
            }
        }
    }

    /// <summary>Java anonymous address-table action listener: remembers the selected lead row key as
    /// <c>m_C_BPartner_Location_ID</c>.</summary>
    private sealed class AddressSelectionAdapter
    {
        private readonly InfoBPartnerPanel panel;

        public AddressSelectionAdapter(InfoBPartnerPanel panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            _ = eventArg;
            var leadRowKey = 0;

            if (panel.addressTbl.getRowCount() > 0)
            {
                leadRowKey = panel.addressTbl.getLeadRowKey();
            }

            if (panel.m_C_BPartner_Location_ID != leadRowKey)
            {
                panel.m_C_BPartner_Location_ID = leadRowKey;  //  From the main table.
            }
        }
    }
}
