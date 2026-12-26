using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WFactReconcile</c> (861 J): the ZK fact reconciliation form
/// (<c>extends CustomForm implements IFormController, EventListener, WTableModelListener, ASyncProcess</c>). It filters the
/// unreconciled/reconciled <c>Fact_Acct</c> rows, loads them into a <see cref="WListbox"/> and writes/clears the
/// <c>Fact_Reconciliation.MatchCode</c> of the selected facts.
/// </summary>
/// <remarks>
/// <para><b>Faithful port:</b> all Java fields, methods and bodies are kept (camelCase Java names included). The ported
/// base class is <see cref="CustomForm"/>; <see cref="getForm"/> / <see cref="GetForm"/> return <c>this</c> and the
/// ZK <c>EventListener</c> interface (not ported) is represented by <see cref="onEvent"/> accepting either a
/// <see cref="ZkEvent"/>, a <see cref="Button"/> or the button id string.</para>
/// <para><b>Documented substitutions / missing pieces:</b></para>
/// <list type="bullet">
/// <item><b>ZK widgets / layout:</b> the ported component stand-ins are used
/// (<see cref="Borderlayout"/>, <see cref="North"/>/<see cref="South"/>/<see cref="Center"/>, <see cref="Grid"/>,
/// <see cref="Rows"/>/<see cref="Row"/>, <see cref="Hbox"/>, <see cref="Panel"/>, <see cref="Label"/>,
/// <see cref="Checkbox"/>, <see cref="Textbox"/>, <see cref="Datebox"/>, <see cref="WListbox"/>,
/// <see cref="ConfirmPanel"/>, <see cref="StatusBarPanel"/>). The DOM is not rendered; the structure and state are kept.
/// ZK's <c>West</c> has no stand-in, so the button box is wrapped in a <see cref="Panel"/> and passed to
/// <see cref="Borderlayout.appendWest"/> (same convention as the bank-statement form); ZK's <c>Space</c> becomes a
/// <see cref="Separator"/>. The whole form is appended to the <see cref="ADForm"/> child list.</item>
/// <item><b>Field initialiser order:</b> Java initialises <c>bCancel</c>…<c>bRefresh</c> from <c>confirmPanel</c> and
/// <c>fieldProduct</c>/<c>fieldBPartner</c> from <c>m_WindowNo</c> at field-initialisation time. C# instance field
/// initialisers cannot reference other instance fields, so those objects are created at the top of
/// <see cref="initComponents"/> (which runs at the start of <see cref="initForm"/>, i.e. before any of them is used).</item>
/// <item><b>Anonymous miniTable listener:</b> ZK's anonymous <c>EventListener</c> for <c>onSelect</c> is ported as the
/// nested <see cref="MiniTableSelectionListener"/>, registered with <c>miniTable.addActionListener</c>; it calls
/// <see cref="calculateSelection"/> and enables Zoom only for a single selected row.</item>
/// <item><b>Selected rows:</b> the Java code reads ZK <c>Listbox.getSelectedIndices()</c>/<c>getSelectedCount()</c>. The
/// ported <see cref="WListbox"/> stand-in tracks the selection in its list items and in the key-column
/// <see cref="IDColumn"/> check marks; the port's list-item mirror is not refreshed on every check-mark click. The
/// private helper <see cref="getSelectedRowIndices"/> therefore unions <c>getSelectedIndices()</c> with the key-column
/// <see cref="IDColumn"/> selections (the ZK renderer keeps both in sync), and the listener's
/// <c>getSelectedCount() == 1</c> check uses the helper's length because <c>getSelectedCount()</c> is not ported on the
/// listbox. <see cref="loadTableInfo"/> resets the selection and calls the stand-in's <c>renderAll()</c> after a reload so
/// the list items exist for <c>setSelectedIndex</c>/<c>setSelectedIndices</c> callers; <see cref="zoom"/> falls back to
/// the selected row keys when the stand-in's selected-row index was not set by a check-mark click.</item>
/// <item><b>Model row removal:</b> <c>ListModelTable.remove(int)</c> is not ported; the private
/// <see cref="removeModelRow"/> removes the row from the ported <see cref="ListModelTable{T}"/> by shifting the
/// following rows and resizing it with <c>setNoRows</c> (same resulting model).</item>
/// <item><b>SQL / JDBC:</b> <c>DB.prepareStatement(sql, null)</c> plus <c>setInt</c>/<c>setTimestamp</c>/
/// <c>executeQuery</c>/<c>rs.close</c>/<c>pstmt.close</c> becomes
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with the same positional values and
/// a <c>using</c> <see cref="System.Data.Common.DbDataReader"/> passed to <c>miniTable.loadTable(rs)</c>. The
/// <c>SQLException</c> catch stays <see cref="Exception"/>; <c>log.log(Level.SEVERE, sql, e)</c> becomes
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><b>Models:</b> <c>MClient.get(ctx).getAcctSchema().getC_AcctSchema_ID()</c> — the ported <see cref="MClient"/>
/// has no <c>getAcctSchema()</c>; its equivalent is
/// <see cref="MClientInfo.GetMAcctSchema1"/> on <see cref="MClientInfo.Get(IDictionary{string, object?})"/>, which reads
/// the same <c>C_AcctSchema1_ID</c> column. <c>MColumn.getColumn_ID</c> is <see cref="MColumn.GetColumn_ID"/>.
/// <c>Query(...).setParameters(...).first()</c> is <see cref="Query.SetParameters(object?[])"/> +
/// <see cref="Query.First{T}"/>. <c>MFactReconciliation.setMatchCode</c> is the generated
/// <see cref="MFactReconciliation.MatchCode"/> property; <c>setFact_Acct_ID</c> (read-only generated property) becomes
/// <see cref="PO.Set_ValueOfColumn"/>. <c>Env.ZERO.compareTo(selectedAmt) == 0</c> becomes <c>selectedAmt == 0m</c>
/// (<c>Env.ZERO</c> is not ported). <c>Arrays.sort(rows)</c> is <see cref="Array.Sort(Array)"/>.</item>
/// <item><b>Formatting / dates:</b> <c>DisplayType.getNumberFormat(Amount).format</c> is
/// <see cref="DecimalFormat.Format"/>; <c>DisplayType.getDateFormat()</c> + <c>Calendar.getInstance().getTime()</c> is
/// <see cref="DisplayType.GetDateFormat()"/> + <see cref="DateTime.Now"/>; <c>Timestamp</c> values are the boxed
/// <see cref="DateTime"/> values returned by <see cref="Datebox.getValue"/>.</item>
/// <item><b>Events / async:</b> <c>event.stopPropagation()</c> has no stand-in in <see cref="ZkEvent"/> (the
/// <c>onOK</c> branch still returns without running an action). <see cref="Compiere.Util.ASyncProcess"/> uses the
/// PascalCase interface members; the Java camelCase methods <see cref="lockUI"/>, <see cref="unlockUI"/>,
/// <see cref="isUILocked"/>, <see cref="executeASync"/> are kept and the interface members forward to them
/// (the <c>WBrowser</c> convention). ZK's <c>Window.setAttribute</c> calls are kept on the ported components.</item>
/// <item><b>Small additive members/fixes in shared stand-ins:</b> <see cref="Combobox.setSelectedIndex"/> and
/// <see cref="Combobox.setAttribute"/>/<see cref="Combobox.getAttribute"/> (used for the lookup criteria attributes and
/// the account combo default selection); <see cref="Hbox.setPack"/>/<see cref="Hbox.getPack"/> (used by the command
/// bar); <c>WListbox.isRowChecked</c>/<c>setRowChecked</c> now handle the key-column <see cref="IDColumn"/> (as Java
/// does) and <c>WListbox.setValueAt</c> mirrors an <see cref="IDColumn"/> check mark onto the list item/selected index;
/// <see cref="Checkbox"/>'s <c>Selected</c> alias is now tied to <c>Checked</c> so <c>setSelected</c>/<c>isSelected</c>
/// agree (Java's <c>isSelected()</c> is an alias for <c>isChecked()</c>). Existing behaviour otherwise unchanged.</item>
/// </list>
/// </remarks>
public class WFactReconcile : CustomForm, IFormController, WTableModelListener, Compiere.Util.ASyncProcess
{
    /// <summary>Java <c>serialVersionUID</c>.</summary>
    private const long serialVersionUID = 5188910630217870819L;

    /// <summary>Java <c>initForm()</c>: logs and runs <see cref="initComponents"/> + <see cref="initLayout"/>; exceptions
    /// are logged as severe.</summary>
    protected override void initForm()
    {
        log.Info("");
        try
        {
            initComponents();
            initLayout();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }	//	initForm

    /// <summary>Window No (Java <c>m_WindowNo</c>).</summary>
    private new int m_WindowNo = 0;

    /// <summary>Format (Java <c>m_format</c>).</summary>
    private readonly DecimalFormat m_format = DisplayType.GetNumberFormat(DisplayType.Amount);

    /// <summary>SQL for Query (Java <c>m_sql</c>).</summary>
    private string? m_sql;

    /// <summary>Number of selected rows (Java <c>m_noSelected</c>).</summary>
    private int m_noSelected = 0;

    /// <summary>Client ID (Java <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID = 0;

    /// <summary>Lock flag (Java <c>m_isLocked</c>).</summary>
    private bool m_isLocked = false;

    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFactReconcile));

    /// <summary>Java <c>mainPanel</c>.</summary>
    private Borderlayout mainPanel = new Borderlayout();

    /// <summary>Java <c>parameterGrid</c>.</summary>
    private Grid parameterGrid = GridFactory.newGridLayout();

    /// <summary>Java <c>parameterPanel</c>.</summary>
    private Borderlayout parameterPanel = new Borderlayout();

    /// <summary>Java <c>commandPanel</c> (holds the buttons and the status bar).</summary>
    private Borderlayout commandPanel = new Borderlayout();

    /// <summary>Java <c>commandPane</c> (holds the buttons; created in <see cref="initLayout"/>).</summary>
    private Hbox commandPane = null!;

    /// <summary>Java <c>confirmPanel</c> (used to create the buttons).</summary>
    private ConfirmPanel confirmPanel = new ConfirmPanel();

    /// <summary>Java <c>hboxBtnLeft</c>.</summary>
    private Hbox hboxBtnLeft = null!;

    /// <summary>Java <c>hboxBtnRight</c>.</summary>
    private Hbox hboxBtnRight = null!;

    /// <summary>Java <c>hboxTextCenter</c>.</summary>
    private Hbox hboxTextCenter = null!;

    /// <summary>Java <c>pnlBtnRight</c>.</summary>
    private Panel pnlBtnRight = null!;

    /// <summary>Java <c>pnlBtnLeft</c>.</summary>
    private Panel pnlBtnLeft = null!;

    /// <summary>Java <c>pnlTextCenter</c>.</summary>
    private Panel pnlTextCenter = null!;

    /// <summary>Java <c>miniTable</c>.</summary>
    private WListbox miniTable = new WListbox();

    /// <summary>Java <c>labelAcctSchema</c>.</summary>
    private Label labelAcctSchema = new Label();

    /// <summary>Java <c>labelOrg</c>.</summary>
    private Label labelOrg = new Label();

    /// <summary>Java <c>labelBlank</c>.</summary>
    private Label labelBlank = new Label();

    /// <summary>Java <c>labelAccount</c>.</summary>
    private Label labelAccount = new Label();

    /// <summary>Java <c>labelBPartner</c>.</summary>
    private Label labelBPartner = new Label();

    /// <summary>Java <c>statusBar</c>.</summary>
    protected StatusBarPanel statusBar = new StatusBarPanel();

    /// <summary>Java <c>labelDateAcct</c>.</summary>
    private Label labelDateAcct = new Label();

    /// <summary>Java <c>labelDateAcct2</c>.</summary>
    private Label labelDateAcct2 = new Label();

    /// <summary>Java <c>labelProduct</c>.</summary>
    private Label labelProduct = new Label();

    /// <summary>Java <c>differenceLabel</c>.</summary>
    private Label differenceLabel = new Label();

    /// <summary>Java <c>fieldAcctSchema</c>.</summary>
    private WTableDirEditor fieldAcctSchema = null!;

    /// <summary>Java <c>fieldOrg</c>.</summary>
    private WTableDirEditor fieldOrg = null!;

    /// <summary>Java <c>fieldProduct</c> (Java field initialiser <c>WSearchEditor.createProduct(m_WindowNo)</c>; created at
    /// the top of <see cref="initComponents"/> because of C# field-initialiser ordering).</summary>
    private WSearchEditor fieldProduct = null!;

    /// <summary>Java <c>fieldBPartner</c> (Java field initialiser <c>WSearchEditor.createBPartner(m_WindowNo)</c>; created at
    /// the top of <see cref="initComponents"/>).</summary>
    private WSearchEditor fieldBPartner = null!;

    /// <summary>Java <c>isReconciled</c>.</summary>
    private Checkbox isReconciled = new Checkbox();

    /// <summary>Java <c>fieldAccount</c>.</summary>
    private WTableDirEditor fieldAccount = null!;

    /// <summary>Java <c>differenceField</c>.</summary>
    private Textbox differenceField = new Textbox();

    /// <summary>Java <c>fieldDateAcct</c>.</summary>
    private Datebox fieldDateAcct = new Datebox();

    /// <summary>Java <c>fieldDateAcct2</c>.</summary>
    private Datebox fieldDateAcct2 = new Datebox();

    /// <summary>Java <c>bCancel</c> (created in <see cref="initComponents"/>).</summary>
    private Button bCancel = null!;

    /// <summary>Java <c>bGenerate</c> (created in <see cref="initComponents"/>).</summary>
    private Button bGenerate = null!;

    /// <summary>Java <c>bReset</c> (created in <see cref="initComponents"/>).</summary>
    private Button bReset = null!;

    /// <summary>Java <c>bZoom</c> (created in <see cref="initComponents"/>).</summary>
    private Button bZoom = null!;

    /// <summary>Java <c>bRefresh</c> (created in <see cref="initComponents"/>).</summary>
    private Button bRefresh = null!;

    /// <summary>Java <c>loading</c>.</summary>
    private bool loading = false;

    /// <summary>Java <c>amtColIndex</c>.</summary>
    private int amtColIndex = 1;

    /// <summary>
    /// Static Init (Java <c>initComponents</c>).
    /// </summary>
    private void initComponents()
    {
        //	Java field initialisers that depend on instance fields (see the class remarks).
        fieldProduct = WSearchEditor.createProduct(m_WindowNo)!;
        fieldBPartner = WSearchEditor.createBPartner(m_WindowNo)!;
        bCancel = confirmPanel.createButton(ConfirmPanel.A_CANCEL);
        bGenerate = confirmPanel.createButton(ConfirmPanel.A_PROCESS);
        bReset = confirmPanel.createButton(ConfirmPanel.A_RESET);
        bZoom = confirmPanel.createButton(ConfirmPanel.A_ZOOM);
        bRefresh = confirmPanel.createButton(ConfirmPanel.A_REFRESH);

        //  Buttons
        bCancel.addActionListener(this);
        //
        bGenerate.setLabel(Msg.GetMsg(Env.GetCtx(), "Process"));
        bGenerate.addActionListener(this);
        bGenerate.setEnabled(false);
        //	
        bReset.setLabel(Msg.GetMsg(Env.GetCtx(), "Reset"));
        bReset.addActionListener(this);
        bReset.setEnabled(false);
        //
        bZoom.setLabel(Msg.Translate(Env.GetCtx(), "Fact_Acct_ID"));
        bZoom.setEnabled(false);
        bZoom.addActionListener(this);
        //
        bRefresh.addActionListener(this);

        //  Labels
        labelBlank.setValue(" ");
        labelAcctSchema.setText(Msg.Translate(Env.GetCtx(), "C_AcctSchema_ID"));
        labelAccount.setText(Msg.Translate(Env.GetCtx(), "Account_ID"));
        labelBPartner.setText(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        labelDateAcct.setText(Msg.Translate(Env.GetCtx(), "DateAcct"));
        labelDateAcct2.setText("-");
        labelProduct.setText(Msg.Translate(Env.GetCtx(), "M_Product_ID"));
        //
        labelOrg.setText(Msg.Translate(Env.GetCtx(), "AD_Org_ID"));
        isReconciled.setText(Msg.Translate(Env.GetCtx(), "IsReconciled"));
        //
        statusBar.setEastVisibility(false);
        statusBar.setAttribute("zk_component_ID", "info_statusBar");
        setStatusLine(Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        setStatusDB("0");
        //
        differenceLabel.setText(Msg.GetMsg(Env.GetCtx(), "Difference"));
        differenceField.setReadonly(true);
        differenceField.setValue("0");
        differenceField.setAttribute("zk_component_ID", "ConfirmPanel_differenceField");

        //  Find context and client
        var ctx = Env.GetCtx();
        m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());

        // Organization filter selection
        //  Fact_Acct.C_AcctSchema_ID AD_Column_ID = 2513
        fieldAcctSchema = new WTableDirEditor("C_AcctSchema_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_C_AcctSchema_ID),
                DisplayType.TableDir));
        fieldAcctSchema.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_AcctSchema_ID");
        fieldAcctSchema.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fieldAcctSchema.getComponent().setAttribute("IsDynamic", "False");
        fieldAcctSchema.getComponent().setAttribute("fieldName", "fieldAcctSchema");
        //	Java: MClient.get(Env.getCtx()).getAcctSchema().getC_AcctSchema_ID() — the ported MClient has no getAcctSchema();
        //	MClientInfo.GetMAcctSchema1() reads the same C_AcctSchema1_ID column (see the class remarks).
        fieldAcctSchema.setValue(MClientInfo.Get(Env.GetCtx()).GetMAcctSchema1()?.C_AcctSchema_ID ?? 0);
        //
        //Fact_Acct.AD_Org_ID (needed to allow org 0) AD_Column_ID = 839; 
        fieldOrg = new WTableDirEditor("AD_Org_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_AD_Org_ID),
                DisplayType.TableDir));
        fieldOrg.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_AD_Org_ID");
        fieldOrg.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fieldOrg.getComponent().setAttribute("IsDynamic", "False");
        fieldOrg.getComponent().setAttribute("fieldName", "fieldOrg");
        fieldOrg.setValue(0);  // Attempt to select "*" and fall back to context           
        if (fieldOrg.getValue() is not int orgValue || orgValue != 0)
        {
            fieldOrg.setValue(Env.GetAD_Org_ID(Env.GetCtx()));
        }
        //
        //  BPartner C_Invoice.C_BPartner_ID AD_Column_ID = 3499; 
        fieldBPartner.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fieldBPartner.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fieldBPartner.getComponent().setAttribute("IsDynamic", "False");
        fieldBPartner.getComponent().setAttribute("fieldName", "fieldBPartner");
        fieldBPartner.getComponent().setWidth("200px");
        //
        // Product Fact_Acct.M_Product_ID AD_Column_ID = 2527;        
        fieldProduct.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_Product_ID");
        fieldProduct.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fieldProduct.getComponent().setAttribute("IsDynamic", "False");
        fieldProduct.getComponent().setAttribute("fieldName", "fieldProduct");
        fieldProduct.getComponent().setWidth("200px");
        //
        // The Account combo.  A bit more involved if we try to filter out the summary accounts.
        MLookup lookup;
        try
        {
            lookup = MLookupFactory.Get(Env.GetCtx(), m_WindowNo,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_Account_ID),
                DisplayType.TableDir, Env.GetLanguage(Env.GetCtx()), MFactAcct.COLUMNNAME_Account_ID,
                0, false, "C_ElementValue.IsSummary = 'N'");
        }
        catch (Exception)
        {
            // Jut alors!  Drop the validation and try again.
            lookup = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_Account_ID), DisplayType.TableDir);
        }

        fieldAccount = new WTableDirEditor("AD_Org_ID", true, false, true, lookup);
        fieldAccount.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_Account_ID");
        fieldAccount.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fieldAccount.getComponent().setAttribute("IsDynamic", "False");
        fieldAccount.getComponent().setAttribute("fieldName", "fieldAccount");
        if (fieldAccount.getComponent().getItemCount() > 2)
        {
            fieldAccount.getComponent().setSelectedIndex(1);
        }

        //  Define the table
        m_sql = miniTable.prepareTable(new ColumnInfo[]
        {
            new ColumnInfo(" ", "fa.Fact_Acct_ID", typeof(IDColumn), false, false, null),
            new ColumnInfo(Msg.Translate(ctx, "AmtAcct"), "(fa.amtacctdr-fa.amtacctcr)", typeof(decimal), true, true, null),
            new ColumnInfo("DR/CR", "(CASE WHEN (fa.amtacctdr-fa.amtacctcr) < 0 THEN 'CR' ELSE 'DR' END)", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "C_BPartner_ID"), "bp.Name", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "DateAcct"), "fa.DateAcct", typeof(DateTime)),
            new ColumnInfo(Msg.Translate(ctx, "GL_Category_ID"), "glc.Name", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "M_Product_ID"), "p.Value", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "Qty"), "Qty", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "Description"), "fa.Description", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "MatchCode"), "r.MatchCode", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "DateTrx"), "fa.DateTrx", typeof(DateTime)),
            new ColumnInfo(Msg.Translate(ctx, "AD_Org_ID"), "o.Value", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "Amt"), "abs(fa.amtacctdr-fa.amtacctcr)", typeof(decimal), 0, true, false, null, false),
        },
            //	FROM
            "Fact_Acct fa"
            + " LEFT OUTER JOIN Fact_Reconciliation r ON (fa.Fact_Acct_ID=r.Fact_Acct_ID)"
            + " LEFT OUTER JOIN C_BPartner bp ON (fa.C_BPartner_ID=bp.C_BPartner_ID)"
            + " LEFT OUTER JOIN AD_Org o ON (o.AD_Org_ID=fa.AD_Org_ID)"
            + " LEFT OUTER JOIN M_Product p ON (p.M_Product_ID=fa.M_Product_ID)"
            + " LEFT OUTER JOIN GL_Category glc ON (fa.GL_Category_ID=glc.GL_Category_ID)",
            //	WHERE
            " fa.AD_Client_ID=?",	//	additional where & order in loadTableInfo()
            true, "fa");
        //
        miniTable.addActionListener(new MiniTableSelectionListener(this));
    }   //  initComponents

    /// <summary>
    /// Initialize the form structure (Java <c>initLayout</c>).
    /// </summary>
    private void initLayout()
    {
        setAttribute(Window.MODE_KEY, Window.MODE_EMBEDDED);
        setBorder("none");
        setWidth("100%");
        setHeight("100%");
        setStyle("position: absolute");

        miniTable.setAttribute("zk_component_ID", "Lookup_Data_SearchResults");
        miniTable.setVflex(true);

        //  Define the criteria rows and grid  
        var rows = new Rows();
        //
        var row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1");
        row.appendChild(labelAcctSchema.rightAlign());
        row.appendChild(fieldAcctSchema.getComponent());
        row.appendChild(labelBPartner.rightAlign());
        row.appendChild(fieldBPartner.getComponent());
        //
        row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1");
        row.appendChild(labelOrg.rightAlign());
        row.appendChild(fieldOrg.getComponent());
        row.appendChild(labelProduct.rightAlign());
        row.appendChild(fieldProduct.getComponent());
        //
        row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1");
        row.appendChild(labelAccount.rightAlign());
        row.appendChild(fieldAccount.getComponent());
        row.appendChild(new Separator());	//	Java: new Space()
        row.appendChild(isReconciled);
        //
        row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1");
        row.appendChild(labelDateAcct.rightAlign());
        var hbox = new Hbox();
        hbox.appendChild(fieldDateAcct);
        hbox.appendChild(labelDateAcct2);
        hbox.appendChild(fieldDateAcct2);
        row.appendChild(hbox);
        //
        parameterGrid.appendChild(rows);
        //
        var center = new Center();
        center.setBorder("0");
        center.appendChild(parameterGrid);
        var btnBox = new Hbox();
        btnBox.setStyle("border-top: 2px; border-bottom: 2px; padding: 4px");
        btnBox.appendChild(bRefresh);
        btnBox.setHeight("100%");
        //	Java: new West() with border "0"; the port has no West stand-in, so a Panel is routed through appendWest.
        var west = new Panel();
        west.setStyle("border: 0");
        west.appendChild(btnBox);
        parameterPanel.appendChild(center);
        parameterPanel.appendWest(west);
        parameterPanel.setHeight("100px");
        //
        var north = new North();
        north.appendChild(parameterPanel);
        mainPanel.appendChild(north);
        //
        center = new Center();
        center.appendChild(miniTable);
        mainPanel.appendChild(center);

        //  Setup the command buttons
        pnlBtnLeft = new Panel();
        pnlBtnLeft.setAlign("left");
        pnlBtnLeft.setStyle("border-top: 2px; border-bottom: 2px; padding: 4px");
        pnlBtnLeft.appendChild(bZoom);
        //
        pnlBtnRight = new Panel();
        pnlBtnRight.setAlign("right");
        pnlBtnRight.setStyle("border-top: 2px; border-bottom: 2px; padding: 4px");
        pnlBtnRight.appendChild(bGenerate);
        pnlBtnRight.appendChild(bReset);
        pnlBtnRight.appendChild(bCancel);
        //
        pnlTextCenter = new Panel();
        pnlTextCenter.setStyle("border-top: 2px; border-bottom: 2px; padding: 4px");
        pnlTextCenter.setAlign("center");
        pnlTextCenter.appendChild(differenceLabel);
        pnlTextCenter.appendChild(differenceField);
        //
        hboxBtnRight = new Hbox();
        hboxBtnRight.appendChild(pnlBtnRight);
        hboxBtnRight.setWidth("100%");
        hboxBtnRight.setStyle("text-align:right");
        //
        hboxBtnLeft = new Hbox();
        hboxBtnLeft.appendChild(pnlBtnLeft);
        hboxBtnLeft.setWidth("100%");
        hboxBtnLeft.setStyle("text-align:left");
        //
        hboxTextCenter = new Hbox();
        hboxTextCenter.appendChild(pnlTextCenter);
        hboxTextCenter.setWidth("100%");
        hboxTextCenter.setHeight("100%");
        hboxTextCenter.setPack("center");
        hboxTextCenter.setStyle("text-align:Center");
        //
        commandPane = new Hbox();
        commandPane.appendChild(hboxBtnLeft);
        commandPane.appendChild(hboxTextCenter);
        commandPane.appendChild(hboxBtnRight);
        commandPane.setWidth("100%");
        commandPane.setPack("center");
        //
        commandPanel.setHeight("70px");
        commandPanel.setStyle("border-top: 2px; border-bottom: 2px; padding: 4px");
        commandPanel.setWidth("100%");
        center = new Center();
        center.appendChild(commandPane);
        center.setBorder("0");
        commandPanel.appendChild(center);
        var south = new South();
        south.appendChild(statusBar);
        south.setBorder("0");
        commandPanel.appendChild(south);
        south = new South();
        south.appendChild(commandPanel);
        south.setBorder("0");
        mainPanel.appendChild(south);

        //  Add everything to the form 
        this.appendChild(mainPanel);
    }   //  initLayout

    /// <summary>
    /// Query and create TableInfo (Java <c>loadTableInfo</c>).
    /// </summary>
    private void loadTableInfo()
    {
        log.Config("");
        //  not yet initialized
        if (m_sql is null)
        {
            return;
        }

        loading = true;

        var sql = m_sql;
        var accountId = (int)fieldAccount.getValue()!;
        if (accountId != 0)
        {
            sql += " AND fa.Account_ID=?";
        }

        var acctSchemaId = (int)fieldAcctSchema.getValue()!;
        if (acctSchemaId > 0)
        {
            sql += " AND fa.C_AcctSchema_ID = ?";
        }

        sql += " AND ((SELECT SUM(f.amtacctdr-f.amtacctcr) FROM Fact_Reconciliation rec " +
                " INNER JOIN Fact_Acct f ON (f.Fact_Acct_ID = rec.Fact_Acct_ID) " +
                " WHERE r.MatchCode=rec.MatchCode) ";
        if (isReconciled.isSelected())
        {
            sql += "= 0) ";
        }
        else
        {
            sql += "<> 0 OR r.MatchCode IS NULL) ";
        }

        if (fieldBPartner.getValue() is not null)
        {
            sql += " AND fa.C_BPartner_ID = ?";
        }

        if (fieldProduct.getValue() is not null)
        {
            sql += " AND fa.M_Product_ID = ?";
        }

        if (fieldDateAcct.getValue() is not null)
        {
            sql += " AND fa.DateAcct >= ?";
        }

        if (fieldDateAcct2.getValue() is not null)
        {
            sql += " AND fa.DateAcct <= ?";
        }

        sql += " ORDER BY 13,4,3,5";

        log.Finest(sql + "Account_ID =" + accountId);
        //  Get facts
        try
        {
            var parameters = new List<object?> { m_AD_Client_ID, accountId };
            if (acctSchemaId > 0)
            {
                parameters.Add(acctSchemaId);
            }

            if (fieldBPartner.getValue() is not null)
            {
                parameters.Add((int)fieldBPartner.getValue()!);
            }

            if (fieldProduct.getValue() is not null)
            {
                parameters.Add((int)fieldProduct.getValue()!);
            }

            if (fieldDateAcct.getValue() is not null)
            {
                parameters.Add(fieldDateAcct.getValue());
            }

            if (fieldDateAcct2.getValue() is not null)
            {
                parameters.Add(fieldDateAcct2.getValue());
            }

            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            miniTable.loadTable(rs);
            log.Fine(sql);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        loading = false;

        miniTable.clearSelection();
        miniTable.renderAll();
        calculateSelection();
    }   //  loadTableInfo

    /// <summary>
    /// Dispose (Java <c>dispose</c>): clears the mini table and closes the active desktop window.
    /// </summary>
    public override void dispose()
    {
        miniTable.clear();
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }	//	dispose

    /// <summary>Java <c>onEvent(Event event)</c>: ignores the criteria-field onOK event; dispatches the command buttons
    /// (Generate / Reset / Zoom / Cancel / Refresh). The target may be a <see cref="ZkEvent"/>, a <see cref="Button"/> or
    /// the button id string.</summary>
    public override void onEvent(object? eventArg)
    {
        if (eventArg is not null)
        {
            var eventName = eventArg is ZkEvent zkEventName ? zkEventName.getName() : null;
            if (eventName == "onOK")
            {
                //  The enter key was pressed in a criteria field.  Ignore it.  The key click will trigger
                //  other events that will be trapped.
                //	ZK's event.stopPropagation() is not modelled.
                return;
            }

            var component = eventArg is ZkEvent zkEvent ? zkEvent.getTarget() : eventArg;
            if (component is string targetId)
            {
                component = targetId switch
                {
                    ConfirmPanel.A_PROCESS => bGenerate,
                    ConfirmPanel.A_RESET => bReset,
                    ConfirmPanel.A_ZOOM => bZoom,
                    ConfirmPanel.A_CANCEL => bCancel,
                    ConfirmPanel.A_REFRESH => bRefresh,
                    _ => component,
                };
            }

            if (component is not null)
            {
                //  Generate Reconciliation
                if (component is Button button && ReferenceEquals(button, bGenerate))
                {
                    generateReconciliation();
                }
                else if (component is Button resetButton && ReferenceEquals(resetButton, bReset))
                {
                    resetReconciliation();
                }
                else if (component is Button zoomButton && ReferenceEquals(zoomButton, bZoom))
                {
                    zoom();
                }
                else if (component is Button cancelButton && ReferenceEquals(cancelButton, bCancel))
                {
                    dispose();
                }
                else if (component is Button refreshButton && ReferenceEquals(refreshButton, bRefresh))
                {
                    loadTableInfo();
                }
            }
        }
    }

    /// <summary>
    /// Zoom to target (Java <c>zoom</c>): zooms to the selected fact (window 270).
    /// </summary>
    protected void zoom()
    {
        log.Info("");

        var factId = miniTable.getSelectedRowKey();
        if (factId is null)
        {
            //	The port's WListbox selected-key accessor only looks at the selected row index; when the single row was
            //	checked through the key-column IDColumn the index is not set, so fall back to the selected row's key.
            var selectedKeys = getSelectedRowKeys();
            if (selectedKeys.Count > 0)
            {
                factId = selectedKeys[0];
            }
        }

        if (factId is not null)
        {
            AEnv.zoom(270, factId.Value);
        }
    }	//	zoom

    /// <summary>
    /// Get the keys of selected row/s based on layout defined in prepareTable (Java <c>getSelectedRowKeys</c>).
    /// </summary>
    /// <returns>IDs if selection present.</returns>
    protected List<int> getSelectedRowKeys()
    {
        var selectedDataList = new List<int>();

        if (miniTable.getKeyColumnIndex() == -1)
        {
            return selectedDataList;
        }

        var rows = getSelectedRowIndices();
        for (var row = 0; row < rows.Length; row++)
        {
            var data = miniTable.getValueAt(rows[row], miniTable.getKeyColumnIndex());
            if (data is IDColumn dataColumn)
            {
                if (dataColumn.GetRecord_ID() is int recordId)
                {
                    selectedDataList.Add(recordId);
                }
            }
            else
            {
                log.Severe("For multiple selection, IDColumn should be key column for selection");
            }
        }

        if (selectedDataList.Count == 0)
        {
            var row = miniTable.getSelectedRow();
            if (row != -1 && miniTable.getKeyColumnIndex() != -1)
            {
                var data = miniTable.getValueAt(row, miniTable.getKeyColumnIndex());
                if (data is IDColumn idColumn && idColumn.GetRecord_ID() is int recordId)
                {
                    selectedDataList.Add(recordId);
                }

                if (data is int intValue)
                {
                    selectedDataList.Add(intValue);
                }
            }
        }

        return selectedDataList;
    }   //  getSelectedRowKeys

    /// <summary>
    /// Clears the selected match codes and removes the reconciled rows (Java <c>resetReconciliation</c>).
    /// </summary>
    private void resetReconciliation()
    {
        log.Info("");
        //
        if (miniTable.getRowCount() == 0)
        {
            return;
        }

        if (m_noSelected == 0)
        {
            return;
        }

        var rows = getSelectedRowIndices();
        if (rows.Length == 0)
        {
            return;
        }

        for (var row = rows.Length - 1; row >= 0; row--)  //work backwards and shrink the table as you go
        {
            var factId = miniTable.getRowKey(rows[row]);

            var rec = new Query(Env.GetCtx(), I_Fact_Reconciliation.Table_Name,
                    I_Fact_Reconciliation.COLUMNNAME_Fact_Acct_ID + " = ?", null)
                .SetParameters(new object?[] { factId }).First<MFactReconciliation>();
            //	
            if (rec is null)
            {
                continue;
            }

            rec.MatchCode = null;
            rec.SaveEx();

            removeModelRow(rows[row]);
        }

        miniTable.clearSelection();
        calculateSelection();
    }

    /// <summary>
    /// Calculate selected rows (Java <c>calculateSelection</c>): adds up selected rows and updates the difference,
    /// status line and Generate/Reset buttons.
    /// </summary>
    public void calculateSelection()
    {
        m_noSelected = 0;
        var selectedAmt = 0m;

        if (miniTable.getKeyColumnIndex() == -1)
        {
            return;
        }

        var rows = getSelectedRowIndices();
        for (var row = 0; row < rows.Length; row++)
        {
            var amt = miniTable.getValueAt(rows[row], amtColIndex);
            if (amt is decimal amount)
            {
                selectedAmt += amount;
            }

            m_noSelected++;
        }

        //  Information
        var info = new StringBuilder();
        info.Append(m_noSelected).Append(' ').Append(Msg.GetMsg(Env.GetCtx(), "Selected")).Append(" / ")
            .Append(miniTable.getRowCount());

        differenceField.setValue(m_format.Format(selectedAmt));
        setStatusLine(info.ToString() + " " + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        setStatusDB(miniTable.getRowCount().ToString());

        //
        bGenerate.setEnabled(m_noSelected != 0 && selectedAmt == 0m && !isReconciled.isSelected());
        bReset.setEnabled(m_noSelected > 0 && isReconciled.isSelected());
    }   //  calculateSelection

    /// <summary>
    /// Generate Reconciliation record (Java <c>generateReconciliation</c>).
    /// </summary>
    private void generateReconciliation()
    {
        log.Info("");
        //
        //miniTable.stopEditor(true);
        if (miniTable.getRowCount() == 0)
        {
            return;
        }

        if (m_noSelected == 0)
        {
            return;
        }

        var sdf = DisplayType.GetDateFormat();
        var time = sdf.Format(DateTime.Now);

        var matchcode = Msg.ParseTranslation(Env.GetCtx(),
            "@IsManual@: " + Env.GetContext(Env.GetCtx(), "#AD_User_Name") + " " + time);

        var rows = getSelectedRowIndices();
        Array.Sort(rows);
        var sortedRows = rows;
        if (rows.Length == 0)
        {
            return;
        }

        for (var row = sortedRows.Length - 1; row >= 0; row--)  //work backwards and shrink the table as you go
        {
            var factId = miniTable.getRowKey(sortedRows[row]);
            //	
            var rec = new Query(Env.GetCtx(), I_Fact_Reconciliation.Table_Name,
                    I_Fact_Reconciliation.COLUMNNAME_Fact_Acct_ID + " = ?", null)
                .SetParameters(new object?[] { factId }).First<MFactReconciliation>();
            //	
            if (rec is null)
            {
                rec = new MFactReconciliation(Env.GetCtx(), 0, null);
                rec.Set_ValueOfColumn(I_Fact_Reconciliation.COLUMNNAME_Fact_Acct_ID, factId);
            }

            rec.MatchCode = matchcode;
            rec.SaveEx();

            removeModelRow(rows[row]);
        }

        miniTable.clearSelection();
        calculateSelection();
    }

    /// <summary>
    /// Lock User Interface (Java <c>lockUI</c>). Called from the Worker before processing.
    /// </summary>
    /// <param name="pi">process info.</param>
    public void lockUI(ProcessInfo pi)
    {
        //this..setEnabled(false);  // Can't do this in ZK - create a modal dialog?
        m_isLocked = true;
    }   //  lockUI

    /// <summary>
    /// Unlock User Interface (Java <c>unlockUI</c>). Called from the Worker when processing is done.
    /// </summary>
    /// <param name="pi">process info.</param>
    public void unlockUI(ProcessInfo pi)
    {
        m_isLocked = false;
    }   //  unlockUI

    /// <summary>
    /// Is the UI locked (Java <c>isUILocked</c>).
    /// </summary>
    /// <returns>true, if UI is locked.</returns>
    public bool isUILocked()
    {
        return m_isLocked;
    }   //  isLoacked

    /// <summary>
    /// Method to be executed async (Java <c>executeASync</c>). Called from the ASyncProcess worker.
    /// </summary>
    /// <param name="pi">process info.</param>
    public void executeASync(ProcessInfo pi)
    {
        log.Config("-");
    }   //  executeASync

    /// <summary>Java <c>getForm()</c>: the form acts as the ADForm.</summary>
    public ADForm getForm() => this;

    /// <summary>IFormController (the port interface uses the PascalCase <c>GetForm</c>): the form acts as the ADForm.</summary>
    public ADForm GetForm() => this;

    /// <summary>Java <c>tableChanged(WTableModelEvent event)</c>: recalculates the selection unless loading.</summary>
    public void tableChanged(WTableModelEvent eventArg)
    {
        log.Info(" ");
        if (!loading)
        {
            calculateSelection();
        }
    }

    /// <summary>Java <c>setStatusLine(String text, boolean error)</c>.</summary>
    public void setStatusLine(string? text, bool error) => statusBar.setStatusLine(text, error);

    /// <summary>Java <c>setStatusDB(String text)</c>.</summary>
    public void setStatusDB(string? text) => statusBar.setStatusDB(text);

    /// <inheritdoc />
    void Compiere.Util.ASyncProcess.LockUI(ProcessInfo pi) => lockUI(pi);

    /// <inheritdoc />
    void Compiere.Util.ASyncProcess.UnlockUI(ProcessInfo pi) => unlockUI(pi);

    /// <inheritdoc />
    bool Compiere.Util.ASyncProcess.IsUILocked() => isUILocked();

    /// <inheritdoc />
    void Compiere.Util.ASyncProcess.ExecuteASync(ProcessInfo pi) => executeASync(pi);

    /// <summary>
    /// The selected row indexes: the ported <see cref="WListbox"/> selection plus the key-column
    /// <see cref="IDColumn"/> check marks (the ZK checkbox selection; see the class remarks). Sorted ascending.
    /// </summary>
    private int[] getSelectedRowIndices()
    {
        var selected = new HashSet<int>();
        foreach (var index in miniTable.getSelectedIndices())
        {
            if (index >= 0 && index < miniTable.getRowCount())
            {
                selected.Add(index);
            }
        }

        var keyColumn = miniTable.getKeyColumnIndex();
        if (keyColumn >= 0)
        {
            for (var row = 0; row < miniTable.getRowCount(); row++)
            {
                if (miniTable.getValueAt(row, keyColumn) is IDColumn idColumn && idColumn.IsSelected())
                {
                    selected.Add(row);
                }
            }
        }

        var rows = selected.ToArray();
        Array.Sort(rows);
        return rows;
    }

    /// <summary>
    /// Removes a model row the way Java's <c>ListModelTable.remove(int)</c> does (the stand-in has no remove yet):
    /// shifts the following rows up and shrinks the model.
    /// </summary>
    /// <param name="row">the model row index.</param>
    private void removeModelRow(int row)
    {
        if (miniTable.getModel() is not ListModelTable<object?> model)
        {
            return;
        }

        var rowCount = model.getRowCount();
        if (row < 0 || row >= rowCount)
        {
            return;
        }

        var columns = model.getNoColumns();
        for (var r = row; r < rowCount - 1; r++)
        {
            for (var c = 0; c < columns; c++)
            {
                model.setDataAt(model.getDataAt(r + 1, c), r, c);
            }
        }

        model.setNoRows(rowCount - 1);
    }

    /// <summary>
    /// Listener stand-in for the Java anonymous <c>new EventListener()</c> added to <c>miniTable</c> for
    /// <c>onSelect</c> in <see cref="initComponents"/>.
    /// </summary>
    private sealed class MiniTableSelectionListener
    {
        private readonly WFactReconcile form;

        /// <summary>Creates the listener for the form.</summary>
        public MiniTableSelectionListener(WFactReconcile form) => this.form = form;

        /// <summary>Java <c>onEvent(Event event)</c>: on <c>onSelect</c> recalculates the selection and enables Zoom only
        /// when exactly one row is selected.</summary>
        public void onEvent(object? eventArg)
        {
            var eventName = eventArg is ZkEvent zkEvent ? zkEvent.getName() : eventArg as string;
            if (eventName == "onSelect")
            {
                form.calculateSelection();
                var enable = form.getSelectedRowIndices().Length == 1;
                form.bZoom.setEnabled(enable);
            }
        }
    }
}
