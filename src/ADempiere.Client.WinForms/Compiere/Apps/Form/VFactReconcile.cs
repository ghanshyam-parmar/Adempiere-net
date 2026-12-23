using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Plaf;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Manual GL reconciliation of accounting facts: filters the unreconciled/reconciled <c>Fact_Acct</c> rows, lets the user
/// mark them and writes the <c>Fact_Reconciliation</c> match codes. Port of
/// <c>org.compiere.apps.form.VFactReconcile</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>FormPanel</c>, <c>ActionListener</c>, <c>TableModelListener</c> and
/// <c>ASyncProcess</c>. The port extends <see cref="CPanel"/>, implements <see cref="FormPanel"/>,
/// <see cref="ASyncProcess"/> and exposes the action/table callbacks as methods
/// (<see cref="ActionPerformed"/>, <see cref="TableChanged"/>), because C# uses delegates/events instead of listener
/// interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.dispose()</c> is implemented explicitly (<c>void FormPanel.Dispose()</c>): a
/// <see cref="Control"/> already has <see cref="Control.Dispose()"/>, so Java's public <c>dispose</c> cannot be
/// redeclared with the same name (see <see cref="FormPanel"/>).</item>
/// <item><c>MigLayout</c> (<c>"fillx, wrap 4, hidemode 0"</c> with column widths 150/250/100/200 and the
/// <c>growx</c>/<c>wmax</c>/<c>skip 1</c> cell hints) → a <see cref="TableLayoutPanel"/> with four columns of those minimum
/// widths and the cells placed where MigLayout's flow ("wrap 4", plus the one-cell skip before the reconciled check box)
/// put them; <c>growx</c> → <see cref="DockStyle.Fill"/>.</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: parameter panel top, data pane fill, status label bottom;
/// the <c>FlowLayout(RIGHT)</c> command panel becomes a right-docked <see cref="FlowLayoutPanel"/> with
/// <see cref="FlowDirection.RightToLeft"/>, which reproduces the Java button order.</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; the buttons are created with the Java factory methods
/// (<see cref="ConfirmPanel.CreateCancelButton(bool)"/>, <see cref="ConfirmPanel.CreateProcessButton(bool)"/>,
/// <see cref="ConfirmPanel.CreateResetButton(bool)"/>, <see cref="ConfirmPanel.CreateZoomButton(bool)"/>,
/// <see cref="ConfirmPanel.CreateRefreshButton(bool)"/>, <see cref="ConfirmPanel.CreateCustomizeButton(bool)"/>). Java's
/// <c>actionPerformed</c> dispatched on the event source; the port keeps a single
/// <see cref="ActionPerformed"/> entry point and passes an action command
/// (<c>Generate</c>/<c>Reset</c>/<c>Zoom</c>/<c>Cancel</c>/<c>Refresh</c>/<c>SelectAll</c>) from each button's click.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>CTextField</c> → <see cref="CTextField"/>;
/// <c>setBackground(AdempierePLAF.getFieldBackground_Inactive())</c> → <see cref="Control.BackColor"/>,
/// <c>setEditable(false)</c> → <see cref="CTextField.SetReadWrite(bool)"/>, <c>setHorizontalAlignment(RIGHT)</c> →
/// <see cref="TextBox.TextAlign"/>, <c>setColumns</c> → <see cref="CTextField.SetColumns"/>.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/> with the viewport's control collection.</item>
/// <item><c>DefaultTableModel</c>/<c>TableModelListener</c>/<c>TableModelEvent</c> have no port: the ported
/// <see cref="MiniTable"/> is a <see cref="CTable"/> without a table model. Cells are read with
/// <see cref="MiniTable.GetValueAt"/> at <see cref="MiniTable.ConvertColumnIndexToView"/> of the model index, rows are
/// removed with <see cref="DataGridViewRowCollection.RemoveAt"/>, and the change notification is the
/// <see cref="DataGridView.CellValueChanged"/> event wired to <see cref="TableChanged"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list; <c>miniTable.loadTable(rs)</c> → <see cref="MiniTable.LoadTable(System.Data.Common.DbDataReader)"/>
/// inside a <c>using</c> reader scope. Java catches <c>SQLException</c>; the ported statement reports SQL failures as
/// exceptions, so the block catches <see cref="Exception"/>.</item>
/// <item><c>MClient.get(ctx).getAcctSchema().getC_AcctSchema_ID()</c>: the ported <see cref="MClient"/> has no
/// <c>GetAcctSchema</c>; the equivalent ported accessor is
/// <see cref="MClientInfo.Get(IDictionary{string,object?})"/> + <see cref="MClientInfo.GetMAcctSchema1"/>, which reads the
/// same <c>C_AcctSchema1_ID</c> column (implemented locally — reported as a gap).</item>
/// <item><c>MLookupFactory.get(ctx, windowNo, columnId, displayType, language, columnName, 0, false, validationCode)</c> →
/// <see cref="MLookupFactory.Get(IDictionary{string,object?},int,int,int,Language,string,int,bool,string?)"/>.</item>
/// <item><c>AEnv.zoom(AD_Window_ID, record_ID)</c> is not declared by the ported <see cref="AEnv"/>; the private
/// <see cref="ZoomTo"/> builds the <c>MQuery</c> that AEnv.zoom builds internally and opens the window through
/// <see cref="AWindow.InitWindow(int,object?)"/> + <see cref="AEnv.ShowCenterScreen"/> (implemented locally — reported as a
/// gap).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>DecimalFormat.format</c> → <see cref="DecimalFormat.Format"/>;
/// <c>DisplayType.getDateFormat()</c> + <c>sdf.format(Calendar.getTime())</c> →
/// <see cref="DisplayType.GetDateFormat()"/> + <see cref="SimpleDateFormat.Format(DateTime)"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>Query(...).setParameters(new Object[]{factId}).first()</c> →
/// <see cref="Query.SetParameters(object?[])"/> + <see cref="Query.First{T}"/>; <c>MFactReconciliation.setMatchCode</c> is
/// the generated <c>MatchCode</c> property and <c>setFact_Acct_ID</c> becomes
/// <see cref="PO.Set_ValueOfColumn"/> because the generated row exposes the column read-only.</item>
/// <item><c>ASyncProcess</c> is the ported <see cref="ASyncProcess"/> interface
/// (<c>lockUI</c>/<c>unlockUI</c>/<c>isUILocked</c>/<c>executeASync</c> → <see cref="LockUI"/>,
/// <see cref="UnlockUI"/>, <see cref="IsUILocked"/>, <see cref="ExecuteASync"/>).</item>
/// </list>
/// <para><b>Constants:</b> <see cref="SerialVersionUid"/> (Java <c>serialVersionUID</c>). The column indexes
/// <c>idColIndex</c> (3) and <c>amtColIndex</c> (1) are private fields with their Java defaults. The class has no nested
/// type in Java.</para>
/// </remarks>
public class VFactReconcile : CPanel, FormPanel, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6908391117180005512L;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting form frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Amount format (Java <c>m_format</c>).</summary>
    private readonly DecimalFormat m_format = DisplayType.GetNumberFormat(DisplayType.Amount);

    /// <summary>SQL of the prepared table (Java <c>m_sql</c>).</summary>
    private string? m_sql;

    /// <summary>Number of selected rows (Java <c>m_noSelected</c>).</summary>
    private int m_noSelected;

    /// <summary>Client of the session (Java <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>Whether the UI is locked (Java <c>m_isLocked</c>).</summary>
    private bool m_isLocked;

    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VFactReconcile));

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>Accounting schema label (Java <c>labelAcctSchema</c>).</summary>
    private readonly CLabel m_labelAcctSchema = new();

    /// <summary>Accounting schema lookup (Java <c>fieldAcctSchema</c>).</summary>
    private VLookup? m_fieldAcctSchema;

    /// <summary>Organisation label (Java <c>labelOrg</c>).</summary>
    private readonly CLabel m_labelOrg = new();

    /// <summary>Organisation lookup (Java <c>fieldOrg</c>).</summary>
    private VLookup? m_fieldOrg;

    /// <summary>Reconciled check box (Java <c>isReconciled</c>).</summary>
    private readonly VCheckBox m_isReconciled = new();

    /// <summary>Account label (Java <c>labelAccount</c>).</summary>
    private readonly CLabel m_labelAccount = new();

    /// <summary>Account lookup (Java <c>fieldAccount</c>).</summary>
    private VLookup? m_fieldAccount;

    /// <summary>Business partner label (Java <c>labelBPartner</c>).</summary>
    private readonly CLabel m_labelBPartner = new();

    /// <summary>Business partner lookup (Java <c>fieldBPartner</c>).</summary>
    private VLookup? m_fieldBPartner;

    /// <summary>Data status label (Java <c>dataStatus</c>).</summary>
    private readonly CLabel m_dataStatus = new();

    /// <summary>Data scroll pane (Java <c>dataPane</c>).</summary>
    private readonly CScrollPane m_dataPane = new();

    /// <summary>Fact table (Java <c>miniTable</c>).</summary>
    private readonly MiniTable m_miniTable = new();

    /// <summary>Command panel (Java <c>commandPanel</c>).</summary>
    private readonly CPanel m_commandPanel = new();

    /// <summary>Cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton m_bCancel = ConfirmPanel.CreateCancelButton(true);

    /// <summary>Generate button (Java <c>bGenerate</c>).</summary>
    private readonly CButton m_bGenerate = ConfirmPanel.CreateProcessButton(true);

    /// <summary>Reset button (Java <c>bReset</c>).</summary>
    private readonly CButton m_bReset = ConfirmPanel.CreateResetButton(true);

    /// <summary>Zoom button (Java <c>bZoom</c>).</summary>
    private readonly CButton m_bZoom = ConfirmPanel.CreateZoomButton(true);

    /// <summary>Refresh button (Java <c>bRefresh</c>).</summary>
    private readonly CButton m_bRefresh = ConfirmPanel.CreateRefreshButton(true);

    /// <summary>Select-all button (Java <c>bSelectAll</c>).</summary>
    private readonly CButton m_bSelectAll = ConfirmPanel.CreateCustomizeButton(true);

    /// <summary>From-date label (Java <c>labelDateAcct</c>).</summary>
    private readonly CLabel m_labelDateAcct = new();

    /// <summary>From-date field (Java <c>fieldDateAcct</c>).</summary>
    private readonly VDate m_fieldDateAcct = new();

    /// <summary>To-date label (Java <c>labelDateAcct2</c>).</summary>
    private readonly CLabel m_labelDateAcct2 = new();

    /// <summary>To-date field (Java <c>fieldDateAcct2</c>).</summary>
    private readonly VDate m_fieldDateAcct2 = new();

    /// <summary>Product label (Java <c>labelProduct</c>).</summary>
    private readonly CLabel m_labelProduct = new();

    /// <summary>Product lookup (Java <c>fieldProduct</c>).</summary>
    private VLookup? m_fieldProduct;

    /// <summary>Whether the table is being (re)loaded (Java <c>loading</c>).</summary>
    private bool m_loading;

    /// <summary>Column index of the selection column (Java <c>idColIndex</c>).</summary>
    private int m_idColIndex = 3;

    /// <summary>Column index of the amount column (Java <c>amtColIndex</c>).</summary>
    private int m_amtColIndex = 1;

    /// <summary>Difference label (Java <c>differenceLabel</c>).</summary>
    private readonly CLabel m_differenceLabel = new();

    /// <summary>Difference field (Java <c>differenceField</c>).</summary>
    private readonly CTextField m_differenceField = new();

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        log.Info(string.Empty);
        m_WindowNo = windowNo;
        m_frame = frame;
        try
        {
            DynInit();
            JbInit();

            var contentPane = frame.GetContentPane();
            if (contentPane is not null)
            {
                contentPane.Controls.Add(m_commandPanel);
                contentPane.Controls.Add(m_mainPanel);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, string.Empty, e);
        }
    }   //	init

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(this);

        //
        m_mainPanel.Dock = DockStyle.Fill;
        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        m_bRefresh.Click += (_, _) => ActionPerformed("Refresh");
        m_bReset.Click += (_, _) => ActionPerformed("Reset");
        m_bZoom.Click += (_, _) => ActionPerformed("Zoom");
        m_bGenerate.Enabled = false;
        m_bReset.Enabled = false;
        m_bGenerate.Text = Msg.GetMsg(Env.GetCtx(), "Process");
        m_bReset.Text = Msg.GetMsg(Env.GetCtx(), "Reset");
        m_bZoom.Text = Msg.Translate(Env.GetCtx(), "Fact_Acct_ID");
        m_bSelectAll.Click += (_, _) => ActionPerformed("SelectAll");
        m_bSelectAll.Text = Msg.GetMsg(Env.GetCtx(), "SelectAll");

        //
        m_labelAcctSchema.Text = Msg.Translate(Env.GetCtx(), "C_AcctSchema_ID");
        m_labelAccount.Text = Msg.Translate(Env.GetCtx(), "Account_ID");
        m_labelBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_labelDateAcct.Text = Msg.Translate(Env.GetCtx(), "DateAcct");
        m_labelDateAcct2.Text = "-";
        m_labelProduct.Text = Msg.Translate(Env.GetCtx(), "M_Product_ID");
        //
        m_labelOrg.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_isReconciled.Text = Msg.Translate(Env.GetCtx(), "IsReconciled");
        m_dataStatus.Text = " ";

        m_differenceLabel.Text = Msg.GetMsg(Env.GetCtx(), "Difference");
        m_differenceField.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        m_differenceField.SetReadWrite(false);
        m_differenceField.Text = "0";
        m_differenceField.SetColumns(8);
        m_differenceField.TextAlign = HorizontalAlignment.Right;

        //
        m_bGenerate.Click += (_, _) => ActionPerformed("Generate");
        m_bCancel.Click += (_, _) => ActionPerformed("Cancel");
        //

        //	Main area: parameter panel top, data pane fill, status bottom.
        m_dataStatus.Dock = DockStyle.Bottom;
        m_dataPane.Dock = DockStyle.Fill;
        m_dataPane.GetViewport().Controls.Add(m_miniTable);
        m_mainPanel.Controls.Add(m_dataPane);
        m_mainPanel.Controls.Add(m_parameterPanel);
        m_mainPanel.Controls.Add(m_dataStatus);

        //	Java (VFactReconcile.java:181-242): MigLayout "fillx, wrap 4, hidemode 0" with the column widths 150/250/100/200 and the
        //	fields added with "growx". The port uses the ported MigLayout subset, so the Java constraints are used verbatim.
        var parameterLayout = new Compiere.Swing.Layout.MigLayout("fillx, wrap 4, hidemode 0", " [150:150][250:250][100:100][200:200]");
        m_parameterPanel.SetLayout(parameterLayout);

        parameterLayout.Add(m_parameterPanel, m_labelAcctSchema!);
        parameterLayout.Add(m_parameterPanel, m_fieldAcctSchema!, "growx");
        parameterLayout.Add(m_parameterPanel, m_labelOrg!);
        parameterLayout.Add(m_parameterPanel, m_fieldOrg!, "growx");

        parameterLayout.Add(m_parameterPanel, m_labelAccount!);
        parameterLayout.Add(m_parameterPanel, m_fieldAccount!, "growx");
        parameterLayout.Add(m_parameterPanel, m_isReconciled!, "skip 1");	//	Java: "skip 1"

        parameterLayout.Add(m_parameterPanel, m_labelBPartner!);
        parameterLayout.Add(m_parameterPanel, m_fieldBPartner!, "growx");
        parameterLayout.Add(m_parameterPanel, m_labelProduct!);
        parameterLayout.Add(m_parameterPanel, m_fieldProduct!, "growx");

        parameterLayout.Add(m_parameterPanel, m_labelDateAcct!);
        parameterLayout.Add(m_parameterPanel, m_fieldDateAcct!, "growx");
        parameterLayout.Add(m_parameterPanel, m_labelDateAcct2!);
        parameterLayout.Add(m_parameterPanel, m_fieldDateAcct2!, "growx");

        parameterLayout.Add(m_parameterPanel, m_bRefresh, "growx");
        //	Command panel: Java's FlowLayout(RIGHT) with hgap 10 (right-docked, right-to-left flow).
        m_commandPanel.Dock = DockStyle.Bottom;
        m_commandPanel.Height = 34;
        var commandLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
        };
        m_commandPanel.Controls.Add(commandLayout);
        commandLayout.Controls.Add(m_bSelectAll);
        commandLayout.Controls.Add(m_bZoom);
        commandLayout.Controls.Add(m_differenceLabel);
        commandLayout.Controls.Add(m_differenceField);
        commandLayout.Controls.Add(m_bGenerate);
        commandLayout.Controls.Add(m_bReset);
        commandLayout.Controls.Add(m_bCancel);
    }   //  jbInit

    /// <summary>
    /// Builds the lookups and the table layout (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        var ctx = Env.GetCtx();
        //
        m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());

        //  Fact_Acct.C_AcctSchema_ID
        m_fieldAcctSchema = new VLookup("C_AcctSchema_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_C_AcctSchema_ID),
                DisplayType.TableDir));
        m_fieldAcctSchema.AddActionListener((_, _) => ActionPerformed("Refresh"));
        //	Java: MClient.get(ctx).getAcctSchema().getC_AcctSchema_ID() — the ported equivalent is MClientInfo.
        m_fieldAcctSchema.SetValue(MClientInfo.Get(Env.GetCtx()).GetMAcctSchema1()?.C_AcctSchema_ID ?? 0);

        m_fieldAcctSchema.MinimumSize = new Size(300, 0);

        // Organization filter selection
        m_fieldOrg = new VLookup("AD_Org_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_AD_Org_ID),
                DisplayType.TableDir));
        if (m_fieldOrg.GetValue() is null
            || Convert.ToInt32(m_fieldOrg.GetValue(), CultureInfo.InvariantCulture) != 0)
        {
            m_fieldOrg.SetValue(Env.GetAD_Org_ID(Env.GetCtx()));
        }

        m_fieldOrg.MinimumSize = new Size(300, 0);

        //  BPartner
        m_fieldBPartner = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));

        // Product
        m_fieldProduct = new VLookup("M_Product_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_M_Product_ID),
                DisplayType.Search));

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
            // Juste alors!  Drop the validation and try again.
            lookup = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MFactAcct.Table_Name, MFactAcct.COLUMNNAME_Account_ID), DisplayType.TableDir);
        }

        m_fieldAccount = new VLookup("Account_ID", true, false, true, lookup);  // Mandatory true will select first entry with no null option.
        m_fieldAccount.MinimumSize = new Size(300, 0);

        m_sql = m_miniTable.PrepareTable([
            new ColumnInfo(Msg.Translate(ctx, "Amt"), "abs(fa.amtacctdr-fa.amtacctcr)", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "AmtAcct"), "(fa.amtacctdr-fa.amtacctcr)", typeof(decimal), true, true, null),
            new ColumnInfo("DR/CR", "(CASE WHEN (fa.amtacctdr-fa.amtacctcr) < 0 THEN 'CR' ELSE 'DR' END)", typeof(string)),
            new ColumnInfo(" ", "fa.Fact_Acct_ID", typeof(IDColumn), false, false, null),
            new ColumnInfo(Msg.Translate(ctx, "C_BPartner_ID"), "bp.Name", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "DateAcct"), "fa.DateAcct", typeof(DateTime)),
            new ColumnInfo(Msg.Translate(ctx, "GL_Category_ID"), "glc.Name", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "M_Product_ID"), "p.Value", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "Qty"), "Qty", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "Description"), "fa.Description", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "MatchCode"), "r.MatchCode", typeof(string)),
            new ColumnInfo(Msg.Translate(ctx, "DateTrx"), "fa.DateTrx", typeof(DateTime)),
            new ColumnInfo(Msg.Translate(ctx, "AD_Org_ID"), "o.Value", typeof(string)),
        ],
            //	FROM
            "Fact_Acct fa"
            + " LEFT OUTER JOIN Fact_Reconciliation r ON (fa.Fact_Acct_ID=r.Fact_Acct_ID)"
            + " LEFT OUTER JOIN C_BPartner bp ON (fa.C_BPartner_ID=bp.C_BPartner_ID)"
            + " LEFT OUTER JOIN AD_Org o ON (o.AD_Org_ID=fa.AD_Org_ID)"
            + " LEFT OUTER JOIN M_Product p ON (p.M_Product_ID=fa.M_Product_ID)"
            + " LEFT OUTER JOIN GL_Category glc ON (fa.GL_Category_ID=glc.GL_Category_ID)",
            //	WHERE
            " fa.AD_Client_ID=?",   //	additional where & order in loadTableInfo()
            true, "fa");
        //
        m_miniTable.CellValueChanged += (_, _) => TableChanged(EventArgs.Empty);
        m_miniTable.SetColumnVisibility(m_miniTable.Columns[1], false);
    }   //  dynInit

    /// <summary>
    /// Queries the facts and fills the table (Java <c>loadTableInfo</c>).
    /// </summary>
    private void LoadTableInfo()
    {
        log.Config(string.Empty);

        //  not yet initialized
        if (m_sql is null)
        {
            return;
        }

        m_loading = true;

        var sql = m_sql;
        var accountId = Convert.ToInt32(m_fieldAccount?.GetValue() ?? 0, CultureInfo.InvariantCulture);
        if (accountId != 0)
        {
            sql += " AND fa.Account_ID=?";
        }

        var acctSchemaId = Convert.ToInt32(m_fieldAcctSchema?.GetValue() ?? 0, CultureInfo.InvariantCulture);
        if (acctSchemaId > 0)
        {
            sql += " AND fa.C_AcctSchema_ID = ?";
        }

        sql += " AND ((SELECT SUM(f.amtacctdr-f.amtacctcr) FROM Fact_Reconciliation rec " +
                " INNER JOIN Fact_Acct f ON (f.Fact_Acct_ID = rec.Fact_Acct_ID) " +
                " WHERE r.MatchCode=rec.MatchCode) ";
        if (m_isReconciled.Checked)
        {
            sql += "= 0) ";
        }
        else
        {
            sql += "<> 0 OR r.MatchCode IS NULL) ";
        }

        if (m_fieldBPartner?.GetValue() is not null)
        {
            sql += " AND fa.C_BPartner_ID = ?";
        }

        if (m_fieldProduct?.GetValue() is not null)
        {
            sql += " AND fa.M_Product_ID = ?";
        }

        if (m_fieldDateAcct.GetValue() is not null)
        {
            sql += " AND fa.DateAcct >= ?";
        }

        if (m_fieldDateAcct2.GetValue() is not null)
        {
            sql += " AND fa.DateAcct <= ?";
        }

        sql += " ORDER BY 1,5,3,6";

        log.Finest(sql + "Account_ID =" + accountId);

        //  Get facts
        var parameters = new List<object?>
        {
            m_AD_Client_ID, //	Client
            accountId,      //	account
        };
        if (acctSchemaId > 0)
        {
            parameters.Add(acctSchemaId);
        }

        if (m_fieldBPartner?.GetValue() is not null)
        {
            parameters.Add(Convert.ToInt32(m_fieldBPartner.GetValue(), CultureInfo.InvariantCulture));
        }

        if (m_fieldProduct?.GetValue() is not null)
        {
            parameters.Add(Convert.ToInt32(m_fieldProduct.GetValue(), CultureInfo.InvariantCulture));
        }

        if (m_fieldDateAcct.GetValue() is not null)
        {
            parameters.Add(m_fieldDateAcct.GetTimestamp());
        }

        if (m_fieldDateAcct2.GetValue() is not null)
        {
            parameters.Add(m_fieldDateAcct2.GetTimestamp());
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            m_miniTable.LoadTable(rs);
            log.Fine(sql);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        m_loading = false;

        CalculateSelection();
    }   //  loadTableInfo

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>; explicit because <see cref="Control.Dispose()"/> already exists).
    /// </summary>
    void FormPanel.Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }   //	dispose

    /**************************************************************************
     *  ActionListener
     */

    /// <summary>
    /// Handles the panel's action commands (Java <c>actionPerformed</c>, which dispatched on the event source).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        //  Generate Reconciliation
        if (actionCommand == "Generate")
        {
            GenerateReconciliation();
        }
        else if (actionCommand == "Reset")
        {
            ResetReconciliation();
        }
        else if (actionCommand == "Zoom")
        {
            Zoom();
        }
        else if (actionCommand == "Cancel")
        {
            ((FormPanel)this).Dispose();
        }
        //  Update
        else if (actionCommand == "Refresh")
        {
            LoadTableInfo();
        }
        else if (actionCommand == "SelectAll")
        {
            var rows = m_miniTable.GetRowCount();
            for (var i = 0; i < rows; i++)
            {
                if (GetCell(i, m_idColIndex) is IDColumn id)
                {
                    id.SetSelected(true);
                }
            }

            m_miniTable.Repaint();
            CalculateSelection();
        }
    }   //  actionPerformed

    /// <summary>
    /// Zooms to the selected accounting fact (Java <c>zoom</c>).
    /// </summary>
    protected void Zoom()
    {
        log.Info(string.Empty);

        var selected = m_miniTable.GetSelectedRow();

        if (selected == -1)
        {
            return;
        }

        var factId = (GetCell(selected, m_idColIndex) as IDColumn)?.GetRecord_ID() ?? 0;

        ZoomTo(270, factId);
    }   //	zoom

    /// <summary>
    /// Clears the selected match codes and removes the reconciled rows (Java <c>resetReconciliation</c>).
    /// </summary>
    private void ResetReconciliation()
    {
        log.Info(string.Empty);
        //
        m_miniTable.StopEditor(true);
        if (m_miniTable.GetRowCount() == 0)
        {
            return;
        }

        SelectFirstRow();
        CalculateSelection();
        if (m_noSelected == 0)
        {
            return;
        }

        for (var r = 0; r < m_miniTable.GetRowCount(); r++)
        {
            if (GetCell(r, m_idColIndex) is IDColumn { } id && id.IsSelected())
            {
                var factId = id.GetRecord_ID() ?? 0;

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

                m_miniTable.Rows.RemoveAt(r--);
            }
        }
    }

    /// <summary>
    /// Table change notification (Java <c>tableChanged</c>).
    /// </summary>
    /// <param name="e">the event; unused (Java only tested the loading flag).</param>
    public void TableChanged(EventArgs e)
    {
        _ = e;
        if (!m_loading)
        {
            CalculateSelection();
        }
    }   //  valueChanged

    /// <summary>
    /// Sums the selected rows and updates the status, difference and buttons (Java <c>calculateSelection</c>).
    /// </summary>
    public void CalculateSelection()
    {
        m_noSelected = 0;
        var selectedAmt = 0m;

        var rows = m_miniTable.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            if (GetCell(i, m_idColIndex) is IDColumn { } id && id.IsSelected())
            {
                if (GetCell(i, m_amtColIndex) is { } value)
                {
                    selectedAmt += Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                }

                m_noSelected++;
            }
        }

        //  Information
        var info = new StringBuilder();
        info.Append(m_noSelected).Append(' ').Append(Msg.GetMsg(Env.GetCtx(), "Selected")).Append(" / ")
            .Append(m_miniTable.GetRowCount());

        m_differenceField.Text = m_format.Format(selectedAmt);
        m_dataStatus.Text = info.ToString();
        //
        m_bGenerate.Enabled = m_noSelected != 0 && selectedAmt == 0m && !m_isReconciled.Checked;
        m_bReset.Enabled = m_noSelected > 0 && m_isReconciled.Checked;
    }   //  calculateSelection

    /// <summary>
    /// Creates or updates the reconciliation records of the selected facts (Java <c>generateReconciliation</c>).
    /// </summary>
    private void GenerateReconciliation()
    {
        log.Info(string.Empty);
        //
        m_miniTable.StopEditor(true);
        if (m_miniTable.GetRowCount() == 0)
        {
            return;
        }

        SelectFirstRow();
        CalculateSelection();
        if (m_noSelected == 0)
        {
            return;
        }

        var time = DisplayType.GetDateFormat().Format(DateTime.Now);

        var matchcode = Msg.ParseTranslation(Env.GetCtx(),
            "@IsManual@: " + Env.GetContext(Env.GetCtx(), "#AD_User_Name") + " " + time);

        for (var r = 0; r < m_miniTable.GetRowCount(); r++)
        {
            if (GetCell(r, m_idColIndex) is IDColumn { } id && id.IsSelected())
            {
                var factId = id.GetRecord_ID() ?? 0;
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

                m_miniTable.Rows.RemoveAt(r--);
            }
        }
    }

    /// <summary>
    /// Locks the UI before the worker runs (Java <c>lockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi)
    {
        _ = pi;
        Enabled = false;
        m_isLocked = true;
    }   //  lockUI

    /// <summary>
    /// Unlocks the UI when the worker is done (Java <c>unlockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        _ = pi;
        Enabled = true;
        m_isLocked = false;
    }   //  unlockUI

    /// <summary>
    /// Whether the UI is locked (Java <c>isUILocked</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_isLocked;

    /// <summary>
    /// Method executed asynchronously by the worker (Java <c>executeASync</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi)
    {
        _ = pi;
        log.Config("-");
    }   //  executeASync

    /// <summary>
    /// Reads a cell of the fact table by model column index (Java's <c>getModel().getValueAt</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="modelColumn">the model column index.</param>
    /// <returns>the cell value.</returns>
    private object? GetCell(int row, int modelColumn)
        => m_miniTable.GetValueAt(row, m_miniTable.ConvertColumnIndexToView(modelColumn));

    /// <summary>
    /// Selects the first row, as Java's <c>setRowSelectionInterval(0, 0)</c> did.
    /// </summary>
    private void SelectFirstRow()
    {
        m_miniTable.ClearSelection();
        if (m_miniTable.GetRowCount() > 0 && m_miniTable.Columns.Count > 0)
        {
            m_miniTable.CurrentCell = m_miniTable.Rows[0].Cells[0];
            m_miniTable.Rows[0].Selected = true;
        }
    }

    /// <summary>
    /// Opens a window on a record (substitute for the unported <c>AEnv.zoom</c>).
    /// </summary>
    /// <param name="adWindowId">the window.</param>
    /// <param name="recordId">the record.</param>
    private static void ZoomTo(int adWindowId, int recordId)
    {
        var query = new MQuery("Fact_Acct");
        query.AddRestriction("Fact_Acct_ID", MQuery.EQUAL, recordId);

        var window = new AWindow();
        if (!window.InitWindow(adWindowId, query))
        {
            return;
        }

        AEnv.ShowCenterScreen(window);
    }
}
