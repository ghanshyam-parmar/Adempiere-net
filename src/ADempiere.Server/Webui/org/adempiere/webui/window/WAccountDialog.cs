using System.Data.Common;
using System.Globalization;
using System.Text;
using Component = org.adempiere.webui.component;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WAccountDialog</c> (1186 J): dialog to enter Account Info - account combination
/// grid with the parameter panel (Alias / Combination / accounting-schema elements), toolbar (Refresh / Ignore / Save),
/// account lookup, and the Query / Save / Ignore actions.
/// </summary>
/// <remarks>
/// <para><b>ZK / Swing substitutions (the port has no ZK runtime):</b></para>
/// <list type="bullet">
/// <item><description>The Java constructor's <c>AEnv.showCenterScreen(this)</c> only records the window as shown; the
/// ZK modal dialog is not rendered. <c>SessionManager.getAppDesktop().registerWindow(this)</c> is called through the
/// ported <c>IDesktop</c> interface when an application desktop is available.</description></item>
/// <item><description><c>org.zkoss.zul.Div</c> is substituted by the ported <c>Panel</c> (its documented stand-in for a
/// plain Div), and ZK <c>setParent(...)</c> calls become <c>parent.appendChild(child)</c>.</description></item>
/// <item><description>The ZK <c>Events.ON_CLICK</c> event name is the string <c>"onClick"</c>. <c>onEvent(Event)</c>
/// accepts a <c>ZkEvent</c> (the port's event stand-in), a ported <c>Button</c>, or the button id string
/// (<c>"Ok"</c> / <c>"Cancel"</c>), and also the toolbar buttons directly. The port's <c>ConfirmPanel(boolean)</c>
/// constructor does not add its Ok/Cancel buttons to the Left/Right/Center lists, so the action listener is also
/// attached directly to the created buttons (the same listener this dialog passes to
/// <c>ConfirmPanel.addActionListener</c>). Live ZK event delivery is not modelled: the UI layer must call
/// <see cref="onEvent"/> (or <see cref="dataStatusChanged"/>/<see cref="valueChange"/>) explicitly.</description></item>
/// <item><description><c>Executions.getCurrent() != null</c> in <c>dataStatusChanged</c> has no ZK Execution counterpart;
/// the port updates the description label whenever the status change arrives (there are no background ZK pushes in the
/// port).</description></item>
/// <item><description><c>m_adTabPanel.detach()</c> (ZK component teardown) is not modelled: the reference is dropped in
/// <see cref="dispose"/>; the underlying <c>GridTab</c>/<c>GridWindow</c> are disposed/cleared as in Java and the window
/// context is cleared. The Java ZK <c>this.onClose()</c> is mapped to <c>Window.dispose()</c> plus the port's
/// <c>closeActiveWindow()</c> dialog-closing convention.</description></item>
/// <item><description><c>WebEditorFactory.getEditor(GridField, false)</c> currently returns the generic
/// <c>WStringEditor</c> for every field. The Java dialog's lookup editors return boxed <c>Integer</c> values; the port
/// therefore converts field values through <see cref="getIntValue"/>/<see cref="getStringValue"/> (accepting either an
/// <c>int</c> or a numeric string) and treats an empty/whitespace string as <c>null</c>, matching the Java lookup
/// editors' null semantics. The same conversion keeps working unchanged if the editor factory later returns
/// <c>WTableDirEditor</c>/<c>WAccountEditor</c> instances.</description></item>
/// <item><description>The ported <c>WEditor(GridField)</c> constructor does not build the editor label; when
/// <c>editor.getLabel()</c> is <c>null</c>, <c>addLine</c> falls back to a <c>Label</c> built from
/// <c>GridField.GetHeader()</c>.</description></item>
/// <item><description>The two Java fields that are declared but never read in the Java class (<c>m_line</c>,
/// <c>panel</c>) are kept for parity; the unused <c>TabNo</c> local is dropped.</description></item>
/// <item><description>Java SQL built by string concatenation for the alias update is parameterized in the port
/// (same result for valid aliases, and a quote in the alias no longer breaks the statement). The duplicate check keeps
/// Java's concatenated element conditions (all element values are numeric ids) with the client/schema bound as
/// parameters. Java's <c>SQLException</c> handlers catch <see cref="Exception"/>.</description></item>
/// </list>
/// </remarks>
public class WAccountDialog : Component.Window, DataStatusListener, Adempiere.Exceptions.ValueChangeListener
{
    /// <summary>Java <c>serialVersionUID</c> (not carried over; .NET serialization is not used).</summary>
    private const long serialVersionUID = 7999516267209766287L;

    /// <summary>Window No (Java m_WindowNo).</summary>
    private int m_WindowNo;

    /// <summary>Selection changed (Java protected m_changed).</summary>
    protected bool m_changed = false;

    /// <summary>Accounting Schema (Java static s_AcctSchema).</summary>
    private static MAcctSchema? s_AcctSchema = null;

    /// <summary>MWindow for AccountCombination (Java m_mWindow).</summary>
    private GridWindow? m_mWindow = null;

    /// <summary>MTab for AccountCombination (Java m_mTab).</summary>
    private GridTab? m_mTab = null;

    /// <summary>GridController (Java m_adTabPanel).</summary>
    private ADTabPanel? m_adTabPanel = null;

    /// <summary>Account used (Java m_mAccount).</summary>
    private MAccountLookup m_mAccount;

    /// <summary>Result (Java m_C_ValidCombination_ID).</summary>
    private int m_C_ValidCombination_ID;

    /// <summary>Acct Schema (Java m_C_AcctSchema_ID).</summary>
    private int m_C_AcctSchema_ID = 0;

    /// <summary>Client (Java m_AD_Client_ID).</summary>
    private int m_AD_Client_ID;

    /// <summary>Where clause for combination search (Java m_query).</summary>
    private MQuery? m_query;

    /// <summary>Logger (Java static log).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WAccountDialog));

    //  Editors for Query
    private WEditor? f_Alias, f_Combination,
        f_AD_Org_ID, f_Account_ID, f_SubAcct_ID,
        f_M_Product_ID, f_C_BPartner_ID, f_C_Campaign_ID, f_C_LocFrom_ID, f_C_LocTo_ID,
        f_C_Project_ID, f_C_SalesRegion_ID, f_AD_OrgTrx_ID, f_C_Activity_ID,
        f_User1_ID, f_User2_ID, f_User3_ID, f_User4_ID;

    /// <summary>Description label (Java f_Description).</summary>
    private Component.Label f_Description = new Component.Label("");

    /// <summary>Current line (Java m_line; declared but unused in Java, kept for parity).</summary>
#pragma warning disable CS0414
    private int m_line = 0;
#pragma warning restore CS0414

    /// <summary>New row flag (Java m_newRow).</summary>
    private bool m_newRow = true;

    /// <summary>Panel (Java panel; declared but unused in Java, kept for parity).</summary>
#pragma warning disable CS0414
    private Component.Vbox panel = new Component.Vbox();
#pragma warning restore CS0414

    /// <summary>Confirm panel (Java confirmPanel).</summary>
    private Component.ConfirmPanel confirmPanel = new Component.ConfirmPanel(true);

    /// <summary>Status bar (Java statusBar).</summary>
    private StatusBarPanel statusBar = new StatusBarPanel();

    /// <summary>North panel (Java northPanel).</summary>
    private Component.Hbox northPanel = new Component.Hbox();

    /// <summary>Parameter panel (Java parameterPanel).</summary>
    private Component.Groupbox parameterPanel = new Component.Groupbox();

    /// <summary>Parameter layout (Java parameterLayout).</summary>
    private Component.Grid parameterLayout = new Component.Grid();

    /// <summary>Tool bar (Java toolBar).</summary>
    private Component.ToolBar toolBar = new Component.ToolBar();

    /// <summary>Refresh button (Java bRefresh).</summary>
    private Component.ToolBarButton bRefresh = new Component.ToolBarButton();

    /// <summary>Save button (Java bSave).</summary>
    private Component.ToolBarButton bSave = new Component.ToolBarButton();

    /// <summary>Ignore button (Java bIgnore).</summary>
    private Component.ToolBarButton bIgnore = new Component.ToolBarButton();

    /// <summary>Current row (Java m_row).</summary>
    private Component.Row? m_row;

    /// <summary>The rows (Java m_rows).</summary>
    private Component.Rows? m_rows;

    /// <summary>
    /// Java ctor <c>WAccountDialog(String title, MAccountLookup mAccount, int C_AcctSchema_ID)</c>: sets the title/size,
    /// registers the window, builds the UI (<see cref="init"/>) and the account model (<see cref="initAccount"/>); shows
    /// the dialog centred when the account model initialized, else disposes it.
    /// </summary>
    public WAccountDialog(string? title, MAccountLookup mAccount, int C_AcctSchema_ID)
    {
        setTitle(title);
        setHeight("500px");
        setWidth("700px");

        log.Config("C_AcctSchema_ID=" + C_AcctSchema_ID
            + ", C_ValidCombination_ID=" + mAccount.C_ValidCombination_ID);
        m_mAccount = mAccount;
        m_C_AcctSchema_ID = C_AcctSchema_ID;
        m_WindowNo = SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop
            ? desktop.registerWindow(this)
            : 0;
        try
        {
            init();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, ex.ToString());
        }

        if (initAccount())
        {
            AEnv.showCenterScreen(this);
        }
        else
        {
            dispose();
        }
    } //  WAccountDialog

    /// <summary>
    /// Java <c>init()</c>: static component init - north (parameterPanel, toolBar), center (ADTabPanel), south
    /// (confirmPanel, statusBar).
    /// </summary>
    private void init()
    {
        //
        var caption = new Component.Caption(Msg.GetMsg(Env.GetCtx(), "Parameter"));
        parameterPanel.appendChild(caption);
        parameterPanel.setStyle("background-color: transparent;");
        toolBar.setOrient("vertical");
        toolBar.setStyle("border: none; margin: 5px");

        bSave.setImage("images/dark/Save24.png");
        bSave.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "AccountNewUpdate"));
        bSave.addEventListener("onClick", this);
        bRefresh.setImage("images/dark/Refresh24.png");
        bRefresh.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Refresh"));
        bRefresh.addEventListener("onClick", this);
        bIgnore.setImage("images/dark/Ignore24.png");
        bIgnore.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Ignore"));
        bIgnore.addEventListener("onClick", this);
        //
        toolBar.appendChild(bRefresh);
        toolBar.appendChild(bIgnore);
        toolBar.appendChild(bSave);
        //

        northPanel.appendChild(parameterPanel);
        parameterPanel.setWidth("95%");
        northPanel.appendChild(toolBar);
        northPanel.setWidth("100%");

        m_adTabPanel = new ADTabPanel();
        //  BR [ 1063 ]
        var toolbar = new Component.CWindowToolbar(true);
        m_adTabPanel.setGlobalToolbar(toolbar);
        m_adTabPanel.setSwitchRowPresentation(false);

        var layout = new Component.Borderlayout();
        appendChild(layout);
        if (AEnv.isFirefox2())
        {
            layout.setHeight("93%");
            layout.setWidth("98%");
            layout.setStyle("background-color: transparent; position: absolute;");
            setStyle("position: relative;");
        }
        else
        {
            layout.setHeight("100%");
            layout.setWidth("100%");
            layout.setStyle("background-color: transparent;");
        }

        var nRegion = new Component.North();
        layout.appendChild(nRegion);
        nRegion.setFlex(false);
        nRegion.appendChild(northPanel);
        nRegion.setStyle("background-color: transparent; border: none");
        northPanel.setStyle("background-color: transparent;");

        var cRegion = new Component.Center();
        layout.appendChild(cRegion);
        cRegion.appendChild(m_adTabPanel);
        cRegion.setFlex(true);

        var sRegion = new Component.South();
        layout.appendChild(sRegion);
        //	Java: Div div = new Div() - the port's Panel is the documented Div stand-in.
        var div = new Component.Panel();
        div.appendChild(confirmPanel);
        confirmPanel.setStyle("margin-top: 5px; margin-bottom: 5px");
        div.appendChild(statusBar);
        sRegion.appendChild(div);
        sRegion.setStyle("background-color: transparent; border: none");

        confirmPanel.addActionListener("onClick", this);
        //	The port's ConfirmPanel(boolean) ctor does not register its created buttons in the Left/Right/Center lists;
        //	attach the same listener directly so the registered onClick listener reaches this dialog like in Java.
        foreach (var button in confirmPanel.Buttons)
        {
            button.addEventListener("onClick", this);
        }

        setBorder("normal");
        setClosable(false);
        setAttribute("modal", true);
        setSizable(true);
    } //  jbInit

    /// <summary>
    /// Java <c>initAccount()</c>: dynamic init - loads the accounting schema (static cache), the Maintain Account
    /// Combinations grid window (AD_Window_ID 153), restricts/creates the parameter editors in element order, sets the
    /// query and activates the tab panel with the account's combination; returns true when initialized.
    /// </summary>
    private bool initAccount()
    {
        m_AD_Client_ID = Env.GetContextAsInt(Env.GetCtx(), m_WindowNo, "AD_Client_ID");
        //  Get AcctSchema Info
        var acctSchema = s_AcctSchema;
        if (acctSchema == null || acctSchema.GetID() != m_C_AcctSchema_ID)
        {
            acctSchema = new MAcctSchema(Env.GetCtx(), m_C_AcctSchema_ID, null);
            s_AcctSchema = acctSchema;
        }

        log.Config(acctSchema.ToString()
            + ", #" + acctSchema.GetAcctSchemaElements().Length);
        Env.SetContext(Env.GetCtx(), m_WindowNo, "C_AcctSchema_ID", m_C_AcctSchema_ID);

        //  Model
        const int AD_Window_ID = 153;   //  Maintain Account Combinations
        GridWindowVO? wVO = AEnv.getMWindowVO(m_WindowNo, AD_Window_ID, 0);
        if (wVO == null)
        {
            return false;
        }

        m_mWindow = new GridWindow(wVO);
        GridTab? tab = m_mWindow.GetTab(0);
        if (tab == null)
        {
            return false;
        }

        m_mTab = tab;
        // Make sure is the tab is loaded - teo_sarca [ 1659124 ]
        if (!tab.IsLoadComplete())
        {
            m_mWindow.InitTab(0);
        }

        var adTabPanel = m_adTabPanel;
        if (adTabPanel == null)
        {
            return false;
        }

        //  ParameterPanel restrictions
        tab.GetField("Alias")?.SetDisplayLength(15);
        tab.GetField("Combination")?.SetDisplayLength(15);
        //  Grid restrictions
        tab.GetField("AD_Client_ID")?.SetDisplayed(false);
        tab.GetField("C_AcctSchema_ID")?.SetDisplayed(false);
        tab.GetField("IsActive")?.SetDisplayed(false);
        tab.GetField("IsFullyQualified")?.SetDisplayed(false);
        //  don't show fields not being displayed in this environment
        for (int i = 0; i < tab.GetFieldCount(); i++)
        {
            GridField? field = tab.GetField(i);
            if (field != null && !field.IsDisplayed(true))      //  check context
            {
                field.SetDisplayed(false);
            }
        }

        //  GridController
        adTabPanel.init(null, m_WindowNo, tab);

        //  Prepare Parameter
        parameterLayout.makeNoStrip();
        parameterLayout.setOddRowSclass("even");
        parameterPanel.appendChild(parameterLayout);
        parameterLayout.setStyle("background-color: transparent;");

        m_rows = new Component.Rows();
        parameterLayout.appendChild(m_rows);

        //  Alias
        if (isHasAlias(acctSchema))
        {
            GridField? alias = tab.GetField("Alias");
            if (alias != null)
            {
                f_Alias = WebEditorFactory.getEditor(alias, false);
                addLine(alias, f_Alias, false);
            }
        } //  Alias

        //  Combination
        GridField? combination = tab.GetField("Combination");
        if (combination != null)
        {
            f_Combination = WebEditorFactory.getEditor(combination, false);
            addLine(combination, f_Combination, false);
        }

        m_newRow = true;

        /**
         *  Create Fields in Element Order
         */
        MAcctSchemaElement[] elements = acctSchema.GetAcctSchemaElements();
        for (int i = 0; i < elements.Length; i++)
        {
            MAcctSchemaElement ase = elements[i];
            string? type = ase.ElementType;
            bool isMandatory = "Y".Equals(ase.IsMandatory, StringComparison.Ordinal);
            //
            if (type == MAcctSchemaElement.ELEMENTTYPE_Organization)
            {
                GridField? field = tab.GetField("AD_Org_ID");
                if (field != null)
                {
                    f_AD_Org_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_AD_Org_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Account)
            {
                GridField? field = tab.GetField("Account_ID");
                if (field != null)
                {
                    f_Account_ID = WebEditorFactory.getEditor(field, false);
                    //	((VLookup)f_Account_ID).setWidth(400);
                    addLine(field, f_Account_ID, isMandatory);
                    f_Account_ID.addValueChangeListener(this);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_SubAccount)
            {
                GridField? field = tab.GetField("C_SubAcct_ID");
                if (field != null)
                {
                    f_SubAcct_ID = WebEditorFactory.getEditor(field, false);
                    //	((VLookup)f_SubAcct_ID).setWidth(400);
                    addLine(field, f_SubAcct_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Product)
            {
                GridField? field = tab.GetField("M_Product_ID");
                if (field != null)
                {
                    f_M_Product_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_M_Product_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_BPartner)
            {
                GridField? field = tab.GetField("C_BPartner_ID");
                if (field != null)
                {
                    f_C_BPartner_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_BPartner_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Campaign)
            {
                GridField? field = tab.GetField("C_Campaign_ID");
                if (field != null)
                {
                    f_C_Campaign_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_Campaign_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_LocationFrom)
            {
                GridField? field = tab.GetField("C_LocFrom_ID");
                if (field != null)
                {
                    f_C_LocFrom_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_LocFrom_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_LocationTo)
            {
                GridField? field = tab.GetField("C_LocTo_ID");
                if (field != null)
                {
                    f_C_LocTo_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_LocTo_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Project)
            {
                GridField? field = tab.GetField("C_Project_ID");
                if (field != null)
                {
                    f_C_Project_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_Project_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_SalesRegion)
            {
                GridField? field = tab.GetField("C_SalesRegion_ID");
                if (field != null)
                {
                    f_C_SalesRegion_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_SalesRegion_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_OrgTrx)
            {
                GridField? field = tab.GetField("AD_OrgTrx_ID");
                if (field != null)
                {
                    f_AD_OrgTrx_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_AD_OrgTrx_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Activity)
            {
                GridField? field = tab.GetField("C_Activity_ID");
                if (field != null)
                {
                    f_C_Activity_ID = WebEditorFactory.getEditor(field, false);
                    addLine(field, f_C_Activity_ID, isMandatory);
                }
            }
            //  User1
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList1)
            {
                GridField? field = tab.GetField("User1_ID");
                if (field != null)
                {
                    f_User1_ID = WebEditorFactory.getEditor(field, false);
                    // Change the label from the default to the user defined name
                    //f_User1_ID.setLabel(ase.getName());
                    addLine(field, f_User1_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList2)
            {
                GridField? field = tab.GetField("User2_ID");
                if (field != null)
                {
                    f_User2_ID = WebEditorFactory.getEditor(field, false);
                    // Change the label from the default to the user defined name
                    //f_User2_ID.setLabel(ase.getName());
                    addLine(field, f_User2_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList3)
            {
                GridField? field = tab.GetField("User3_ID");
                if (field != null)
                {
                    f_User3_ID = WebEditorFactory.getEditor(field, false);
                    // Change the label from the default to the user defined name
                    //f_User3_ID.setLabel(ase.getName());
                    addLine(field, f_User3_ID, isMandatory);
                }
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList4)
            {
                GridField? field = tab.GetField("User4_ID");
                if (field != null)
                {
                    f_User4_ID = WebEditorFactory.getEditor(field, false);
                    // Change the label from the default to the user defined name
                    //f_User4_ID.setLabel(ase.getName());
                    addLine(field, f_User4_ID, isMandatory);
                }
            }
        } //  Create Fields in Element Order

        //  Add description
        m_newRow = true;
        var row = new Component.Row();
        f_Description.setStyle("font-decoration: italic;");
        row.appendChild(f_Description);
        row.setSpans("4");
        row.setStyle("background-color: transparent;");
        m_rows.insertBefore(row, null);

        //  Finish
        m_query = new MQuery();
        m_query.AddRestriction("C_AcctSchema_ID", MQuery.EQUAL, m_C_AcctSchema_ID);
        m_query.AddRestriction("IsFullyQualified", MQuery.EQUAL, "Y");
        if (m_mAccount.C_ValidCombination_ID == 0)
        {
            tab.SetQuery(MQuery.GetEqualQuery("1", "2"));
        }
        else
        {
            var query = new MQuery();
            query.AddRestriction("C_AcctSchema_ID", MQuery.EQUAL, m_C_AcctSchema_ID);
            query.AddRestriction("C_ValidCombination_ID", MQuery.EQUAL, m_mAccount.C_ValidCombination_ID);
            tab.SetQuery(query);
        }

        tab.Query(false);
        if (adTabPanel.getGridTab() is GridTab gridTab)
        {
            gridTab.AddDataStatusListener(this);
        }

        adTabPanel.activate(true);
        if (!adTabPanel.isGridView())
        {
            adTabPanel.switchRowPresentation();
        }

        statusBar.setStatusLine(acctSchema.ToString());
        statusBar.setStatusDB("?");

        //  Initial value
        if (m_mAccount.C_ValidCombination_ID != 0)
        {
            tab.Navigate(0);
        }

        log.Config("fini");
        return true;
    } //  initAccount

    /// <summary>
    /// Java <c>addLine(GridField field, WEditor editor, boolean mandatory)</c>: adds the editor to the parameter panel
    /// alternative right/left depending on <see cref="m_newRow"/>; field value changes update the editor.
    /// </summary>
    private void addLine(GridField field, WEditor editor, bool mandatory)
    {
        log.Fine("Field=" + field);
        //	Java: Label label = editor.getLabel(); the port's WEditor(GridField) ctor does not create the label yet,
        //	so fall back to the field header (the Java WEditor label value).
        Component.Label label = editor.getLabel() ?? new Component.Label(field.GetHeader());
        editor.setReadWrite(true);
        editor.setMandatory(mandatory);
        //  MField => VEditor
        field.AddPropertyChangeListener((_, e) => editor.propertyChange(e));

        //  label
        if (m_newRow || m_row is null)
        {
            m_row = new Component.Row();
            m_row.Style = "background-color: transparent";
            m_rows?.insertBefore(m_row, null);
        }

        //	Java: Div div = new Div() - Panel is the port's Div stand-in.
        var div = new Component.Panel();
        div.setStyle("text-align: right");
        div.appendChild(label);
        m_row.appendChild(div);

        m_row.appendChild(editor.getComponent());
        editor.dynamicDisplay();
        //
        m_newRow = !m_newRow;
    } //  addLine

    /// <summary>
    /// Java <c>loadInfo(int C_ValidCombination_ID, int C_AcctSchema_ID)</c>: reads the C_ValidCombination row and fills
    /// the parameter editors and the description label.
    /// </summary>
    private void loadInfo(int C_ValidCombination_ID, int C_AcctSchema_ID)
    {
        log.Fine("C_ValidCombination_ID=" + C_ValidCombination_ID);
        const string sql = "SELECT * FROM C_ValidCombination WHERE C_ValidCombination_ID=? AND C_AcctSchema_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { C_ValidCombination_ID, C_AcctSchema_ID });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                if (f_Alias != null)
                {
                    f_Alias.setValue(getString(rs, "Alias"));
                }

                f_Combination?.setValue(getString(rs, "Combination"));
                //
                loadInfoOf(rs, f_AD_Org_ID, "AD_Org_ID");
                loadInfoOf(rs, f_Account_ID, "Account_ID");
                loadInfoOf(rs, f_SubAcct_ID, "C_SubAcct_ID");
                //
                loadInfoOf(rs, f_M_Product_ID, "M_Product_ID");
                loadInfoOf(rs, f_C_BPartner_ID, "C_BPartner_ID");
                loadInfoOf(rs, f_C_Campaign_ID, "C_Campaign_ID");
                loadInfoOf(rs, f_C_LocFrom_ID, "C_LocFrom_ID");
                loadInfoOf(rs, f_C_LocTo_ID, "C_LocTo_ID");
                loadInfoOf(rs, f_C_Project_ID, "C_Project_ID");
                loadInfoOf(rs, f_C_SalesRegion_ID, "C_SalesRegion_ID");
                loadInfoOf(rs, f_AD_OrgTrx_ID, "AD_OrgTrx_ID");
                loadInfoOf(rs, f_C_Activity_ID, "C_Activity_ID");
                loadInfoOf(rs, f_User1_ID, "User1_ID");
                loadInfoOf(rs, f_User2_ID, "User2_ID");
                loadInfoOf(rs, f_User3_ID, "User3_ID");
                loadInfoOf(rs, f_User4_ID, "User4_ID");
                //
                f_Description.setValue(getString(rs, "Description"));
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }
    } //  loadInfo

    /// <summary>
    /// Java <c>loadInfoOf(ResultSet rs, WEditor editor, String name)</c>: sets the editor value to the integer column,
    /// or <c>null</c> when the column is SQL NULL (Java <c>rs.wasNull()</c>).
    /// </summary>
    private void loadInfoOf(DbDataReader rs, WEditor? editor, string name)
    {
        if (editor == null)
        {
            return;
        }

        int ordinal = rs.GetOrdinal(name);
        if (rs.IsDBNull(ordinal))
        {
            editor.setValue(null);
        }
        else
        {
            editor.setValue(rs.GetInt32(ordinal));
        }
    } //  loadInfoOf

    /// <summary>
    /// Java <c>dispose()</c>: saves the selection, clears the tab panel/model, disposes the account window, clears the
    /// window context and closes the window. The ZK <c>m_adTabPanel.detach()</c> is represented by dropping the reference.
    /// </summary>
    public new void dispose()
    {
        saveSelection();
        //  GridController
        if (m_adTabPanel != null)
        {
            //	Java: m_adTabPanel.detach() - ZK component teardown is not modelled.
            m_adTabPanel = null;
        }

        //  Model
        m_mTab = null;
        if (m_mWindow != null)
        {
            m_mWindow.Dispose();
        }

        m_mWindow = null;

        Env.ClearWinContext(Env.GetCtx(), m_WindowNo);
        onClose();
    } //  dispose

    /// <summary>
    /// Java <c>saveSelection()</c>: when the selection changed, stores the current row's C_ValidCombination_ID.
    /// </summary>
    private void saveSelection()
    {
        if (m_changed && m_adTabPanel != null)
        {
            int row = m_adTabPanel.getGridTab() is GridTab gridTab ? gridTab.GetCurrentRow() : -1;
            if (row >= 0)
            {
                m_C_ValidCombination_ID = toInt(m_mTab?.GetValue(row, "C_ValidCombination_ID"));
            }

            log.Config("(" + row + ") - " + m_C_ValidCombination_ID);
        }
    } //  saveSelection

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: Ok sets changed and disposes, Cancel clears changed and disposes, bSave saves,
    /// bIgnore clears the editors; all other targets (including bRefresh) run <c>action_Find(true)</c>. Accepts a
    /// <see cref="ZkEvent"/>, a <c>Button</c>, a button id string, or the toolbar button itself.
    /// </summary>
    public void onEvent(object? eventArg)
    {
        object? target = eventArg is ZkEvent zkEvent ? zkEvent.getTarget() : eventArg;
        string? targetId = target switch
        {
            string id => id,
            Component.Button button => button.getId(),
            _ => null,
        };

        if (Component.ConfirmPanel.A_OK.Equals(targetId, StringComparison.Ordinal))
        {
            m_changed = true;
            dispose();
        }
        else if (Component.ConfirmPanel.A_CANCEL.Equals(targetId, StringComparison.Ordinal))
        {
            m_changed = false;
            dispose();
        }
        //	all other
        else if (ReferenceEquals(target, bSave))
        {
            action_Save();
        }
        else if (ReferenceEquals(target, bIgnore))
        {
            action_Ignore();
        }
        else
        {
            action_Find(true);
        }
    }

    /// <summary>
    /// Java <c>dataStatusChanged(DataStatusEvent e)</c>: status change listener - copies the tab's Description value into
    /// the description label. (Java guards this with <c>Executions.getCurrent() != null</c>; the port has no ZK execution
    /// and applies the update whenever the event arrives.)
    /// </summary>
    public void dataStatusChanged(DataStatusEvent e)
    {
        log.Config(e.ToString());
        string? info = m_mTab?.GetValue("Description") as string;
        f_Description.setValue(info);
    } //  statusChanged

    /// <summary><see cref="DataStatusListener"/> explicit member (Java <c>dataStatusChanged(DataStatusEvent)</c>).</summary>
    void DataStatusListener.DataStatusChanged(DataStatusEvent e) => dataStatusChanged(e);

    /// <summary>
    /// Java <c>action_Find(boolean includeAliasCombination)</c>: builds the where clause from the parameter editors
    /// (Alias/Combination LIKE when included; every non-null element equal), sets it on the tab, queries and updates the
    /// status bar row count.
    /// </summary>
    private void action_Find(bool includeAliasCombination)
    {
        log.Info("");

        //  Create where Clause
        MQuery query = m_query != null ? m_query.DeepCopy() : new MQuery();
        //  Alias
        string aliasValue = getStringValue(f_Alias);
        if (includeAliasCombination && f_Alias != null && aliasValue.Length > 0)
        {
            string value = aliasValue.ToUpperInvariant();
            if (!value.EndsWith("%", StringComparison.Ordinal))
            {
                value += "%";
            }

            query.AddRestriction("UPPER(Alias)", MQuery.LIKE, value);
        }

        //  Combination (mandatory)
        string combinationValue = getStringValue(f_Combination);
        if (includeAliasCombination && combinationValue.Length > 0)
        {
            string value = combinationValue.ToUpperInvariant();
            if (!value.EndsWith("%", StringComparison.Ordinal))
            {
                value += "%";
            }

            query.AddRestriction("UPPER(Combination)", MQuery.LIKE, value);
        }

        //  Org (mandatory)
        int? intValue = getIntValue(f_AD_Org_ID);
        if (f_AD_Org_ID != null && intValue != null)
        {
            query.AddRestriction("AD_Org_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Account (mandatory)
        intValue = getIntValue(f_Account_ID);
        if (f_Account_ID != null && intValue != null)
        {
            query.AddRestriction("Account_ID", MQuery.EQUAL, intValue.Value);
        }

        intValue = getIntValue(f_SubAcct_ID);
        if (f_SubAcct_ID != null && intValue != null)
        {
            query.AddRestriction("C_SubAcct_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Product
        intValue = getIntValue(f_M_Product_ID);
        if (f_M_Product_ID != null && intValue != null)
        {
            query.AddRestriction("M_Product_ID", MQuery.EQUAL, intValue.Value);
        }

        //  BPartner
        intValue = getIntValue(f_C_BPartner_ID);
        if (f_C_BPartner_ID != null && intValue != null)
        {
            query.AddRestriction("C_BPartner_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Campaign
        intValue = getIntValue(f_C_Campaign_ID);
        if (f_C_Campaign_ID != null && intValue != null)
        {
            query.AddRestriction("C_Campaign_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Loc From
        intValue = getIntValue(f_C_LocFrom_ID);
        if (f_C_LocFrom_ID != null && intValue != null)
        {
            query.AddRestriction("C_LocFrom_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Loc To
        intValue = getIntValue(f_C_LocTo_ID);
        if (f_C_LocTo_ID != null && intValue != null)
        {
            query.AddRestriction("C_LocTo_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Project
        intValue = getIntValue(f_C_Project_ID);
        if (f_C_Project_ID != null && intValue != null)
        {
            query.AddRestriction("C_Project_ID", MQuery.EQUAL, intValue.Value);
        }

        //  SRegion
        intValue = getIntValue(f_C_SalesRegion_ID);
        if (f_C_SalesRegion_ID != null && intValue != null)
        {
            query.AddRestriction("C_SalesRegion_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Org Trx
        intValue = getIntValue(f_AD_OrgTrx_ID);
        if (f_AD_OrgTrx_ID != null && intValue != null)
        {
            query.AddRestriction("AD_OrgTrx_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Activity
        intValue = getIntValue(f_C_Activity_ID);
        if (f_C_Activity_ID != null && intValue != null)
        {
            query.AddRestriction("C_Activity_ID", MQuery.EQUAL, intValue.Value);
        }

        //  User 1
        intValue = getIntValue(f_User1_ID);
        if (f_User1_ID != null && intValue != null)
        {
            query.AddRestriction("User1_ID", MQuery.EQUAL, intValue.Value);
        }

        //  User 2
        intValue = getIntValue(f_User2_ID);
        if (f_User2_ID != null && intValue != null)
        {
            query.AddRestriction("User2_ID", MQuery.EQUAL, intValue.Value);
        }

        //  User 3
        intValue = getIntValue(f_User3_ID);
        if (f_User3_ID != null && intValue != null)
        {
            query.AddRestriction("User3_ID", MQuery.EQUAL, intValue.Value);
        }

        //  User 4
        intValue = getIntValue(f_User4_ID);
        if (f_User4_ID != null && intValue != null)
        {
            query.AddRestriction("User4_ID", MQuery.EQUAL, intValue.Value);
        }

        //  Query
        var tab = m_mTab;
        if (tab == null)
        {
            return;
        }

        tab.SetQuery(query);
        tab.Query(false);
        statusBar.setStatusDB(tab.GetRowCount().ToString(CultureInfo.InvariantCulture));
    } //  action_Find

    /// <summary>
    /// Java <c>action_Save()</c>: checks mandatory elements, looks up an existing combination (duplicate check), updates
    /// its alias when changed, otherwise creates the combination through <c>MAccount.Get</c> (saving it and its optional
    /// alias), loads the resulting row and re-runs the query without alias/combination filters.
    /// </summary>
    private void action_Save()
    {
        log.Info("");
        var acctSchema = s_AcctSchema;
        if (acctSchema == null)
        {
            return;
        }

        /**
         *  Check completeness (mandatory fields) ... and for duplicates
         */
        var sb = new StringBuilder();
        var sql = new StringBuilder("SELECT C_ValidCombination_ID, Alias FROM C_ValidCombination WHERE ");
        object? value = null;
        if (isHasAlias(acctSchema))
        {
            value = getStringValue(f_Alias);
            if (isEmpty(value) && f_Alias != null && f_Alias.isMandatory())
            {
                sb.Append(Msg.Translate(Env.GetCtx(), "Alias")).Append(", ");
            }
        }

        void appendValue(string column)
        {
            sql.Append(column);
            if (isEmpty(value))
            {
                sql.Append(" IS NULL AND ");
            }
            else
            {
                sql.Append('=').Append(value).Append(" AND ");
            }
        }

        MAcctSchemaElement[] elements = acctSchema.GetAcctSchemaElements();
        for (int i = 0; i < elements.Length; i++)
        {
            MAcctSchemaElement ase = elements[i];
            string? type = ase.ElementType;
            //
            if (type == MAcctSchemaElement.ELEMENTTYPE_Organization)
            {
                value = getIntValue(f_AD_Org_ID);
                appendValue("AD_Org_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Account)
            {
                value = getIntValue(f_Account_ID);
                appendValue("Account_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_SubAccount)
            {
                value = getIntValue(f_SubAcct_ID);
                appendValue("C_SubAcct_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Product)
            {
                value = getIntValue(f_M_Product_ID);
                appendValue("M_Product_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_BPartner)
            {
                value = getIntValue(f_C_BPartner_ID);
                appendValue("C_BPartner_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Campaign)
            {
                value = getIntValue(f_C_Campaign_ID);
                appendValue("C_Campaign_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_LocationFrom)
            {
                value = getIntValue(f_C_LocFrom_ID);
                appendValue("C_LocFrom_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_LocationTo)
            {
                value = getIntValue(f_C_LocTo_ID);
                appendValue("C_LocTo_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Project)
            {
                value = getIntValue(f_C_Project_ID);
                appendValue("C_Project_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_SalesRegion)
            {
                value = getIntValue(f_C_SalesRegion_ID);
                appendValue("C_SalesRegion_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_OrgTrx)
            {
                value = getIntValue(f_AD_OrgTrx_ID);
                appendValue("AD_OrgTrx_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_Activity)
            {
                value = getIntValue(f_C_Activity_ID);
                appendValue("C_Activity_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList1)
            {
                value = getIntValue(f_User1_ID);
                appendValue("User1_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList2)
            {
                value = getIntValue(f_User2_ID);
                appendValue("User2_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList3)
            {
                value = getIntValue(f_User3_ID);
                appendValue("User3_ID");
            }
            else if (type == MAcctSchemaElement.ELEMENTTYPE_UserList4)
            {
                value = getIntValue(f_User4_ID);
                appendValue("User4_ID");
            }

            //
            if ("Y".Equals(ase.IsMandatory, StringComparison.Ordinal) && isEmpty(value))
            {
                sb.Append(ase.Name).Append(", ");
            }
        } //  Fields in Element Order

        if (sb.Length != 0)
        {
            FDialog.error(m_WindowNo, this, "FillMandatory", sb.ToString(0, sb.Length - 2));
            return;
        }

        if (f_AD_Org_ID == null || getIntValue(f_AD_Org_ID) == null)
        {
            FDialog.error(m_WindowNo, this, "FillMandatory", Msg.GetElement(Env.GetCtx(), "AD_Org_ID"));
            return;
        }

        if (f_Account_ID == null || getIntValue(f_Account_ID) == null)
        {
            FDialog.error(m_WindowNo, this, "FillMandatory", Msg.GetElement(Env.GetCtx(), "Account_ID"));
            return;
        }

        /**
         *  Check if already exists
         */
        sql.Append("AD_Client_ID=? AND C_AcctSchema_ID=?");
        log.Fine("Check = " + sql);
        int IDvalue = 0;
        string? Alias = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { m_AD_Client_ID, acctSchema.GetID() });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                IDvalue = rs.GetInt32(0);
                Alias = rs.IsDBNull(1) ? null : rs.GetString(1);
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql.ToString(), e);
            IDvalue = 0;
        }

        log.Fine("ID=" + IDvalue + ", Alias=" + Alias);

        if (Alias == null)
        {
            Alias = "";
        }

        //  We have an account like this already - check alias
        if (IDvalue != 0 && isHasAlias(acctSchema)
            && !getStringValue(f_Alias).Equals(Alias, StringComparison.Ordinal))
        {
            var aliasValue = getStringValue(f_Alias);
            int i = 0;
            try
            {
                i = DB.ExecuteUpdateEx(
                    "UPDATE C_ValidCombination SET Alias=? WHERE C_ValidCombination_ID=?",
                    new object?[] { aliasValue.Length == 0 ? null : aliasValue, IDvalue }, null);
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe,
                    "UPDATE C_ValidCombination SET Alias=... WHERE C_ValidCombination_ID=" + IDvalue, e);
                i = 0;
            }

            if (i == 0)
            {
                FDialog.error(m_WindowNo, this, "AccountNotUpdated");
            }
        }

        //  load and display
        if (IDvalue != 0)
        {
            loadInfo(IDvalue, acctSchema.GetID());
            action_Find(false);
            return;
        }

        log.Config("New");
        Alias = null;
        if (f_Alias != null)
        {
            Alias = getStringValue(f_Alias);
        }

        int C_SubAcct_ID = getIntValue(f_SubAcct_ID) ?? 0;
        int M_Product_ID = getIntValue(f_M_Product_ID) ?? 0;
        int C_BPartner_ID = getIntValue(f_C_BPartner_ID) ?? 0;
        int AD_OrgTrx_ID = getIntValue(f_AD_OrgTrx_ID) ?? 0;
        int C_LocFrom_ID = getIntValue(f_C_LocFrom_ID) ?? 0;
        int C_LocTo_ID = getIntValue(f_C_LocTo_ID) ?? 0;
        int C_SRegion_ID = getIntValue(f_C_SalesRegion_ID) ?? 0;
        int C_Project_ID = getIntValue(f_C_Project_ID) ?? 0;
        int C_Campaign_ID = getIntValue(f_C_Campaign_ID) ?? 0;
        int C_Activity_ID = getIntValue(f_C_Activity_ID) ?? 0;
        int User1_ID = getIntValue(f_User1_ID) ?? 0;
        int User2_ID = getIntValue(f_User2_ID) ?? 0;
        int User3_ID = getIntValue(f_User3_ID) ?? 0;
        int User4_ID = getIntValue(f_User4_ID) ?? 0;

        MAccount? acct = MAccount.Get(Env.GetCtx(), m_AD_Client_ID,
            getIntValue(f_AD_Org_ID) ?? 0,
            acctSchema.GetID(),
            getIntValue(f_Account_ID) ?? 0, C_SubAcct_ID,
            M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID,
            C_LocFrom_ID, C_LocTo_ID, C_SRegion_ID,
            C_Project_ID, C_Campaign_ID, C_Activity_ID,
            User1_ID, User2_ID, User3_ID, User4_ID, 0, 0, null);
        if (acct != null && acct.GetID() == 0)
        {
            acct.SaveEx();
        }

        //  Show Info
        if (acct == null || acct.GetID() == 0)
        {
            loadInfo(0, 0);
        }
        else
        {
            //  Update Account with optional Alias
            if (Alias != null && Alias.Length > 0)
            {
                acct.Alias = Alias;
                acct.SaveEx();
            }

            loadInfo(acct.GetID(), acctSchema.GetID());
        }

        action_Find(false);
    } //  action_Save

    /// <summary>Java <c>isEmpty(Object value)</c>: null, or a string that is empty after trimming.</summary>
    private static bool isEmpty(object? value)
    {
        if (value == null)
        {
            return true;
        }

        if (value is string text)
        {
            return text.Trim().Length == 0;
        }

        return false;
    }

    /// <summary>
    /// Java <c>action_Ignore()</c>: clears the alias, combination, description and every element editor.
    /// </summary>
    private void action_Ignore()
    {
        if (f_Alias != null)
        {
            f_Alias.setValue("");
        }

        f_Combination?.setValue("");
        f_Description.setValue("");
        //
        //  Org (mandatory)
        f_AD_Org_ID?.setValue(null);
        //  Account (mandatory)
        f_Account_ID?.setValue(null);
        if (f_SubAcct_ID != null)
        {
            f_SubAcct_ID.setValue(null);
        }

        //  Product
        if (f_M_Product_ID != null)
        {
            f_M_Product_ID.setValue(null);
        }

        //  BPartner
        if (f_C_BPartner_ID != null)
        {
            f_C_BPartner_ID.setValue(null);
        }

        //  Campaign
        if (f_C_Campaign_ID != null)
        {
            f_C_Campaign_ID.setValue(null);
        }

        //  Loc From
        if (f_C_LocFrom_ID != null)
        {
            f_C_LocFrom_ID.setValue(null);
        }

        //  Loc To
        if (f_C_LocTo_ID != null)
        {
            f_C_LocTo_ID.setValue(null);
        }

        //  Project
        if (f_C_Project_ID != null)
        {
            f_C_Project_ID.setValue(null);
        }

        //  SRegion
        if (f_C_SalesRegion_ID != null)
        {
            f_C_SalesRegion_ID.setValue(null);
        }

        //  Org Trx
        if (f_AD_OrgTrx_ID != null)
        {
            f_AD_OrgTrx_ID.setValue(null);
        }

        //  Activity
        if (f_C_Activity_ID != null)
        {
            f_C_Activity_ID.setValue(null);
        }

        //  User 1
        if (f_User1_ID != null)
        {
            f_User1_ID.setValue(null);
        }

        //  User 2
        if (f_User2_ID != null)
        {
            f_User2_ID.setValue(null);
        }

        //  User 3
        if (f_User3_ID != null)
        {
            f_User3_ID.setValue(null);
        }

        //  User 4
        if (f_User4_ID != null)
        {
            f_User4_ID.setValue(null);
        }
    } //  action_Ignore

    /// <summary>
    /// Java <c>getValue()</c>: the selected C_ValidCombination_ID when the selection changed and is non-zero, else
    /// <c>null</c>.
    /// </summary>
    public int? getValue()
    {
        log.Config("C_ValidCombination_ID=" + m_C_ValidCombination_ID + ", Changed=" + m_changed);
        if (!m_changed || m_C_ValidCombination_ID == 0)
        {
            return null;
        }

        return m_C_ValidCombination_ID;
    }

    /// <summary>
    /// Java <c>valueChange(ValueChangeEvent evt)</c> - Account Changed: stores the new Account_ID in the window context
    /// when the new value is an Integer (the port also accepts a numeric string from the generic string editor).
    /// </summary>
    public void valueChange(Adempiere.Exceptions.ValueChangeEvent evt)
    {
        object? newValue = evt.NewValue;
        if (newValue is int intValue)
        {
            Env.SetContext(Env.GetCtx(), m_WindowNo, "Account_ID", intValue);
        }
        else if (newValue is string text
                 && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            Env.SetContext(Env.GetCtx(), m_WindowNo, "Account_ID", parsed);
        }
    }

    /// <summary><see cref="Adempiere.Exceptions.ValueChangeListener"/> explicit member (Java <c>valueChange</c>).</summary>
    void Adempiere.Exceptions.ValueChangeListener.ValueChange(Adempiere.Exceptions.ValueChangeEvent evt)
        => valueChange(evt);

    /// <summary>Java <c>isHasAlias()</c>: MAcctSchema.HasAlias == "Y" (the port's schema exposes the flag as a string).</summary>
    private static bool isHasAlias(MAcctSchema schema)
        => "Y".Equals(schema.HasAlias, StringComparison.Ordinal);

    /// <summary>
    /// Reads the integer value of an editor as Java's lookup editors return it: null/empty is <c>null</c>; an integer
    /// value or a numeric string is the id. Returns <c>null</c> for non-numeric text.
    /// </summary>
    private static int? getIntValue(WEditor? editor)
    {
        object? value = editor?.getValue();
        if (value == null)
        {
            return null;
        }

        if (value is int intValue)
        {
            return intValue;
        }

        if (value is string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }

            return int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : null;
        }

        try
        {
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is InvalidCastException or FormatException or OverflowException)
        {
            return null;
        }
    }

    /// <summary>Reads the text value of an editor for Java's <c>getValue().toString()</c> (empty when null).</summary>
    private static string getStringValue(WEditor? editor)
    {
        object? value = editor?.getValue();
        if (value == null)
        {
            return string.Empty;
        }

        return value as string ?? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    /// <summary>Converts a tab value to int (Java's <c>((Integer)value).intValue()</c>); 0 when null.</summary>
    private static int toInt(object? value)
    {
        if (value == null)
        {
            return 0;
        }

        if (value is int intValue)
        {
            return intValue;
        }

        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a nullable string column by name (Java <c>rs.getString(name)</c> returns null for SQL NULL).</summary>
    private static string? getString(DbDataReader rs, string columnName)
    {
        int ordinal = rs.GetOrdinal(columnName);
        return rs.IsDBNull(ordinal) ? null : rs.GetString(ordinal);
    }

    /// <summary>
    /// Java <c>onClose()</c> (ZK window close): closes this dialog window - the port marks the window disposed and asks
    /// the application desktop to close the active window (the dialog-closing convention of the ported dialogs).
    /// </summary>
    private void onClose()
    {
        base.dispose();
        if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }
} //  WAccountDialog
