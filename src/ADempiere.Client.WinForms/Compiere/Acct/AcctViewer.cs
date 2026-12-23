using System.Globalization;
using System.Text;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Report.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Account viewer: selects the accounting schema, posting type, document or date/organization/account/segment criteria and
/// display options, then shows the matching <c>Fact_Acct</c> rows in a report table; supports zoom to the source document,
/// re-posting and export. Port of <c>org.compiere.acct.AcctViewer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CFrame</c> (a <c>JFrame</c>) and keeps its state in <see cref="AcctViewerData"/>; the port does the
/// same on the ported <see cref="CFrame"/> and <see cref="AcctViewerData"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFrame</c> → the ported <see cref="CFrame"/>; <c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> →
/// <see cref="CLabel"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JComboBox</c> → <see cref="CComboBox"/>;
/// <c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>JTabbedPane</c> → <see cref="CTabbedPane"/>; <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>VDate</c> → the ported <see cref="Compiere.Grid.Ed.VDate"/>.</item>
/// <item><c>BorderLayout</c>/<c>FlowLayout</c> → <see cref="Control.Dock"/> (NORTH → <see cref="DockStyle.Top"/>,
/// CENTER → <see cref="DockStyle.Fill"/>, SOUTH → <see cref="DockStyle.Bottom"/>, WEST/EAST →
/// <see cref="DockStyle.Left"/>/<see cref="DockStyle.Right"/>). The <c>setHgap/setVgap</c> spacing has no counterpart and is
/// not carried.</item>
/// <item><c>GridBagLayout</c> → the ported <see cref="ALayout"/> with the same grid coordinates
/// (<see cref="ALayoutConstraint"/>(row = Java <c>gridy</c>, column = Java <c>gridx</c>)); Java's column spans (the
/// two-column combo boxes) are not reproduced because <see cref="ALayout"/> has no spanning. This is the same
/// GridBag-to-layout substitution the ported <c>PLAFEditor</c> records.</item>
/// <item><c>TitledBorder</c>/<c>BorderFactory.createEtchedBorder(Color, Color)</c> → the ported
/// <see cref="TitledBorder"/> and <see cref="BorderFactory.CreateEtchedBorder(Color, Color)"/> applied with
/// <see cref="CPanel.SetBorder"/>; <c>BorderFactory.createLoweredBevelBorder</c> → <see cref="BorderFactory.CreateLoweredBevelBorder"/>.</item>
/// <item><c>ImageIcon</c>/<c>Env.getImageIcon("*.gif")</c>/<c>setIconImage</c>: the port ships no GIF icon set and
/// <see cref="Form.Icon"/> takes a different type, so the button images and the frame icon are left unset (documented, not
/// faked — the same treatment the ported <see cref="Info"/> popup records) and only the tooltips are set.</item>
/// <item><c>ResultTable</c>/<c>RModel</c>/<c>RModelExcelExporter</c>/<c>RColumn</c> → the ported <see cref="ResultTable"/>,
/// <see cref="RModel"/>, <see cref="RModelExcelExporter"/> and <see cref="RColumn"/> of <c>Compiere.Report.Core</c> (the
/// namespace Java imported): the result table is the <c>table</c> field, <see cref="ResultTable.GetRModel"/> is Java's
/// <c>table.getRModel()</c> and <see cref="ExportExcel"/> uses <see cref="RModelExcelExporter"/> as Java does.</item>
/// <item><c>MAcctSchemaElement</c> element-type constants come from the ported model class
/// (<see cref="MAcctSchemaElement.ELEMENTTYPE_Organization"/> &amp; co.) instead of the generated
/// <c>X_C_AcctSchema_Element</c> constants Java imported; the string values are identical.</item>
/// <item><c>MAcctSchemaElement.getAD_Column().getAD_Table().getTableName()</c> is not expressible on the ported model (no
/// <c>GetAD_Column</c>); the local <see cref="AcctViewerData.GetAD_ColumnTableName"/> reads the same dictionary navigation by
/// SQL (reported gap: add <c>GetAD_Column()</c> to the model and delete the helper).</item>
/// <item><c>Query(...).setClient_ID().firstOnly()</c> → <see cref="Query.SetClient_ID"/> plus
/// <see cref="Query.First{T}"/>.</item>
/// <item><c>AEnv.zoom(AD_Table_ID, Record_ID)</c> → the ported <see cref="AEnv.Zoom(int,int)"/> (see
/// <see cref="ActionZoom"/>); <c>AEnv.postImmediate(windowNo, clientId, tableId, recordId, force)</c> is ported as
/// <see cref="AEnv.PostImmediate(int,int,int,int,bool)"/> and is used here exactly as Java calls it.</item>
/// <item><c>AEnv.addToWindowManager(this)</c> → the ported <see cref="AEnv.AddToWindowManager(CFrame)"/> has the Java
/// overload and is called here in Java's order (before <see cref="AEnv.ShowCenterScreen"/>).</item>
/// <item><c>ADialog.error(WindowNo, parent, "PostingError-N", error)</c> → the ported single-message overload with the two
/// Java texts composed by <see cref="ComposeError"/> (the same technique the ported <see cref="Info"/> uses).</item>
/// <item><c>pack()</c> → <see cref="Control.PerformLayout"/>: WinForms lays the window out itself, so there is no
/// preferred-size packing step to repeat.</item>
/// <item><c>dispose()</c> → <see cref="Dispose(bool)"/> (the clean-up Java's override did), as in the ported
/// <see cref="Info"/>.</item>
/// <item><c>Env.createWindowNo(this)</c> → <see cref="Env.CreateWindowNo"/>; <c>CLogMgt.isLevelFinest()</c> → the ported
/// <see cref="CLogMgt.IsLevelFinest"/>.</item>
/// <item><c>forcePost.setToolTipText(...)</c>: the ported <see cref="CCheckBox"/> has no tooltip text (WinForms needs a
/// <see cref="ToolTip"/> provider), so the Java tooltip is registered on <c>forcePost</c> through
/// <see cref="m_forcePostToolTip"/>.</item>
/// </list>
/// <para><b>Remaining gap:</b> the icon set (WinForms glyphs instead of the GIF set). Every field, constructor, method and
/// SQL of the Java class is otherwise ported; no member is stubbed.</para>
/// </remarks>
public class AcctViewer : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -6160970582569467185L;

    /// <summary>State info (Java <c>accountViewerData</c>).</summary>
    private AcctViewerData? accountViewerData;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(AcctViewer));

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>Tabbed pane (Java <c>tabbedPane</c>).</summary>
    private readonly CTabbedPane tabbedPane = new();

    /// <summary>Query panel (Java <c>query</c>).</summary>
    private readonly CPanel query = new();

    /// <summary>Result scroll pane (Java <c>result</c>).</summary>
    private readonly CScrollPane result = new();

    /// <summary>Result table (Java <c>table</c>).</summary>
    private readonly ResultTable table = new();

    /// <summary>South panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>Query button (Java <c>bQuery</c>).</summary>
    private readonly CButton bQuery = new();

    /// <summary>Print button (Java <c>bPrint</c>).</summary>
    private readonly CButton bPrint = new();

    /// <summary>Export button (Java <c>bExport</c>).</summary>
    private readonly CButton bExport = new();

    /// <summary>Zoom button (Java <c>bZoom</c>).</summary>
    private readonly CButton bZoom = new();

    /// <summary>Status line (Java <c>statusLine</c>).</summary>
    private readonly CLabel statusLine = new();

    /// <summary>The <see cref="ALayout"/> engine of the selection panel (Java <c>selectionPanel.setLayout(selectionLayout)</c>).</summary>
    private readonly ALayout selectionLayout = new();

    /// <summary>The <see cref="ALayout"/> engine of the display panel (Java <c>displayPanel.setLayout(displayLayout)</c>).</summary>
    private readonly ALayout displayLayout = new();

    /// <summary>Selection panel (Java <c>selectionPanel</c>).</summary>
    private readonly CPanel selectionPanel;

    /// <summary>Display panel (Java <c>displayPanel</c>).</summary>
    private readonly CPanel displayPanel;

    /// <summary>Selection border (Java <c>selectionBorder</c>).</summary>
    private TitledBorder? selectionBorder;

    /// <summary>Display border (Java <c>displayBorder</c>).</summary>
    private TitledBorder? displayBorder;

    /// <summary>Display quantity check box (Java <c>displayQty</c>).</summary>
    private readonly CCheckBox displayQty = new();

    /// <summary>Display source amount check box (Java <c>displaySourceAmt</c>).</summary>
    private readonly CCheckBox displaySourceAmt = new();

    /// <summary>Display document info check box (Java <c>displayDocumentInfo</c>).</summary>
    private readonly CCheckBox displayDocumentInfo = new();

    /// <summary>Sort-by label (Java <c>lSort</c>).</summary>
    private readonly CLabel lSort = new();

    /// <summary>Sort key 1 (Java <c>sortBy1</c>).</summary>
    private readonly CComboBox sortBy1 = new();

    /// <summary>Sort key 2 (Java <c>sortBy2</c>).</summary>
    private readonly CComboBox sortBy2 = new();

    /// <summary>Sort key 3 (Java <c>sortBy3</c>).</summary>
    private readonly CComboBox sortBy3 = new();

    /// <summary>Group-by 1 check box (Java <c>group1</c>).</summary>
    private readonly CCheckBox group1 = new();

    /// <summary>Group-by 2 check box (Java <c>group2</c>).</summary>
    private readonly CCheckBox group2 = new();

    /// <summary>Group-by 3 check box (Java <c>group3</c>).</summary>
    private readonly CCheckBox group3 = new();

    /// <summary>Group-by label (Java <c>lGroup</c>).</summary>
    private readonly CLabel lGroup = new();

    /// <summary>Accounting schema combo (Java <c>selAcctSchema</c>).</summary>
    private readonly CComboBox selAcctSchema = new();

    /// <summary>Posting type combo (Java <c>selPostingType</c>).</summary>
    private readonly CComboBox selPostingType = new();

    /// <summary>Select-document check box (Java <c>selDocument</c>).</summary>
    private readonly CCheckBox selDocument = new();

    /// <summary>Table combo (Java <c>selTable</c>).</summary>
    private readonly CComboBox selTable = new();

    /// <summary>Record button (Java <c>selRecord</c>).</summary>
    private readonly CButton selRecord = new();

    /// <summary>Organization label (Java <c>lOrg</c>).</summary>
    private readonly CLabel lOrg = new();

    /// <summary>Organization combo (Java <c>selOrg</c>).</summary>
    private readonly CComboBox selOrg = new();

    /// <summary>Account label (Java <c>lAcct</c>).</summary>
    private readonly CLabel lAcct = new();

    /// <summary>Account button (Java <c>selAcct</c>).</summary>
    private readonly CButton selAcct = new();

    /// <summary>Date label (Java <c>lDate</c>).</summary>
    private readonly CLabel lDate = new();

    /// <summary>Accounting-schema label (Java <c>lacctSchema</c>).</summary>
    private readonly CLabel lacctSchema = new();

    /// <summary>Posting-type label (Java <c>lpostingType</c>).</summary>
    private readonly CLabel lpostingType = new();

    /// <summary>Date-from editor (Java <c>selDateFrom</c>).</summary>
    private readonly Compiere.Grid.Ed.VDate selDateFrom = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Date-to editor (Java <c>selDateTo</c>).</summary>
    private readonly Compiere.Grid.Ed.VDate selDateTo = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Additional segment labels (Java <c>lsel1</c> … <c>lsel13</c>).</summary>
    private readonly CLabel[] lsel = new CLabel[13];

    /// <summary>Additional segment buttons (Java <c>sel1</c> … <c>sel13</c>).</summary>
    private readonly CButton[] sel = new CButton[13];

    //
    /// <summary>Re-post button (Java <c>bRePost</c>).</summary>
    private readonly CButton bRePost = new();

    /// <summary>Force check box (Java <c>forcePost</c>).</summary>
    private readonly CCheckBox forcePost = new();

    /// <summary>
    /// Tooltip provider of <see cref="forcePost"/>: the ported <see cref="CCheckBox"/> has no <c>ToolTipText</c> (WinForms
    /// needs a <see cref="ToolTip"/> provider), so the Java tooltip is registered on it here.
    /// </summary>
    private readonly ToolTip m_forcePostToolTip = new();

    /// <summary>Sort key 4 (Java <c>sortBy4</c>).</summary>
    private readonly CComboBox sortBy4 = new();

    /// <summary>Group-by 4 check box (Java <c>group4</c>).</summary>
    private readonly CCheckBox group4 = new();

    /// <summary>Default constructor (Java <c>AcctViewer()</c>).</summary>
    public AcctViewer()
        : this(0, 0, 0)
    {
    }   //  AcctViewer

    /// <summary>
    /// Detail constructor (Java <c>AcctViewer(int, int, int)</c>).
    /// </summary>
    /// <param name="clientId">client.</param>
    /// <param name="tableId">table.</param>
    /// <param name="recordId">record.</param>
    public AcctViewer(int clientId, int tableId, int recordId)
        : base(Msg.GetMsg(Env.GetCtx(), "AcctViewer"))
    {
        selectionPanel = new CPanel(selectionLayout);
        displayPanel = new CPanel(displayLayout);
        for (var i = 0; i < lsel.Length; i++)
        {
            lsel[i] = new CLabel();
            sel[i] = new CButton();
        }

        s_log.Info("AD_Table_ID=" + tableId + ", Record_ID=" + recordId);
        //  Java: setDefaultCloseOperation(DISPOSE_ON_CLOSE) — WinForms disposes a closed form already.
        accountViewerData = new AcctViewerData(Env.GetCtx(), Env.CreateWindowNo(this), clientId, tableId);
        AEnv.AddToWindowManager(this);
        /* Historical note below (Java's call is the line above):
        //  Java: AEnv.addToWindowManager(this) — not carried (see the type remarks).
        */
        try
        {
            JbInit();
            DynInit(tableId, recordId);
            AEnv.ShowCenterScreen(this);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, string.Empty, e);
            Dispose();
        }
    }   //  AcctViewer

    /// <summary>
    /// Static init (Java <c>jbInit</c>).
    /// <pre>
    ///   - mainPanel
    ///       - tabbedPane
    ///           - query
    ///           - result
    /// </pre>
    /// </summary>
    private void JbInit()
    {
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(mainPanel);
        tabbedPane.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(tabbedPane);
        //  Selection
        selectionBorder = new TitledBorder(
            BorderFactory.CreateEtchedBorder(),
            Msg.GetMsg(Env.GetCtx(), "Selection"));
        selectionPanel.SetBorder(selectionBorder);
        lacctSchema.SetLabelFor(selAcctSchema);
        lacctSchema.Text = Msg.Translate(Env.GetCtx(), "C_AcctSchema_ID");
        lpostingType.SetLabelFor(selPostingType);
        lpostingType.Text = Msg.Translate(Env.GetCtx(), "PostingType");
        selDocument.Text = Msg.GetMsg(Env.GetCtx(), "SelectDocument");
        selDocument.CheckedChanged += (_, _) => ActionPerformed(string.Empty, selDocument);
        //
        lOrg.SetLabelFor(selOrg);
        lOrg.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        lAcct.SetLabelFor(selAcct);
        lAcct.Text = Msg.Translate(Env.GetCtx(), "Account_ID");
        lDate.SetLabelFor(selDateFrom);
        lDate.Text = Msg.Translate(Env.GetCtx(), "DateAcct");
        for (var i = 0; i < lsel.Length; i++)
        {
            lsel[i].SetLabelFor(sel[i]);
        }

        //  Display
        displayBorder = new TitledBorder(
            BorderFactory.CreateEtchedBorder(),
            Msg.GetMsg(Env.GetCtx(), "Display"));
        displayPanel.SetBorder(displayBorder);
        displayQty.Text = Msg.GetMsg(Env.GetCtx(), "DisplayQty");
        displaySourceAmt.Text = Msg.GetMsg(Env.GetCtx(), "DisplaySourceInfo");
        displayDocumentInfo.Text = Msg.GetMsg(Env.GetCtx(), "DisplayDocumentInfo");
        displayDocumentInfo.Checked = true;
        displayDocumentInfo.CheckedChanged += (_, _) => ActionPerformed(string.Empty, displayDocumentInfo);
        lSort.Text = Msg.GetMsg(Env.GetCtx(), "SortBy");
        lGroup.Text = Msg.GetMsg(Env.GetCtx(), "GroupBy");
        //
        AddDisplay(displayDocumentInfo, new ALayoutConstraint(0, 0));
        AddDisplay(displaySourceAmt, new ALayoutConstraint(1, 0));
        AddDisplay(displayQty, new ALayoutConstraint(2, 0));
        AddDisplay(lSort, new ALayoutConstraint(4, 0));
        AddDisplay(sortBy1, new ALayoutConstraint(5, 0));
        AddDisplay(group1, new ALayoutConstraint(5, 1));
        AddDisplay(sortBy2, new ALayoutConstraint(6, 0));
        AddDisplay(group2, new ALayoutConstraint(6, 1));
        AddDisplay(lGroup, new ALayoutConstraint(4, 1));
        AddDisplay(sortBy3, new ALayoutConstraint(7, 0));
        AddDisplay(group3, new ALayoutConstraint(7, 1));
        AddDisplay(sortBy4, new ALayoutConstraint(8, 0));
        AddDisplay(group4, new ALayoutConstraint(8, 1));
        //
        AddSelection(lacctSchema, new ALayoutConstraint(0, 0));
        AddSelection(selAcctSchema, new ALayoutConstraint(0, 1));
        AddSelection(selDocument, new ALayoutConstraint(1, 0));
        AddSelection(selTable, new ALayoutConstraint(1, 1));
        AddSelection(selRecord, new ALayoutConstraint(1, 2));
        AddSelection(lpostingType, new ALayoutConstraint(2, 0));
        AddSelection(selPostingType, new ALayoutConstraint(2, 1));
        AddSelection(lDate, new ALayoutConstraint(3, 0));
        AddSelection(selDateFrom, new ALayoutConstraint(3, 1));
        AddSelection(selDateTo, new ALayoutConstraint(3, 2));
        AddSelection(lOrg, new ALayoutConstraint(4, 0));
        AddSelection(selOrg, new ALayoutConstraint(4, 1));
        AddSelection(lAcct, new ALayoutConstraint(5, 0));
        AddSelection(selAcct, new ALayoutConstraint(5, 1));
        for (var i = 0; i < lsel.Length; i++)
        {
            AddSelection(lsel[i], new ALayoutConstraint(6 + i, 0));
            AddSelection(sel[i], new ALayoutConstraint(6 + i, 1));
        }

        //
        query.Dock = DockStyle.Fill;
        selectionPanel.Dock = DockStyle.Fill;
        query.Controls.Add(selectionPanel);
        displayPanel.Dock = DockStyle.Right;
        displayPanel.Width = 260;
        query.Controls.Add(displayPanel);
        //
        tabbedPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "ViewerQuery"), null, query, null, tabbedPane.TabPages.Count);
        result.Dock = DockStyle.Fill;
        table.Dock = DockStyle.Fill;
        result.Controls.Add(table);
        tabbedPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "ViewerResult"), null, result, null, tabbedPane.TabPages.Count);
        tabbedPane.SelectedIndexChanged += (_, _) => StateChanged();
        //  South
        statusLine.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        statusLine.SetBorder(BorderFactory.CreateLoweredBevelBorder());
        southPanel.Controls.Add(statusLine);
        statusLine.Dock = DockStyle.Fill;
        bRePost.Text = Msg.GetMsg(Env.GetCtx(), "RePost");
        bRePost.ToolTipText = Msg.GetMsg(Env.GetCtx(), "RePostInfo");
        bRePost.Click += (_, _) => ActionPerformed(string.Empty, bRePost);
        bRePost.Visible = false;
        forcePost.Text = Msg.GetMsg(Env.GetCtx(), "Force");
        m_forcePostToolTip.SetToolTip(forcePost, Msg.GetMsg(Env.GetCtx(), "ForceInfo"));
        forcePost.Visible = false;
        var leftSide = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
        };
        leftSide.Controls.Add(bRePost);
        leftSide.Controls.Add(forcePost);
        southPanel.Controls.Add(leftSide);
        //
        //  Java sets GIF icons on the buttons; the port ships no such icon set (see the type remarks).
        bQuery.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Refresh");
        bQuery.Click += (_, _) => ActionPerformed(string.Empty, bQuery);
        bPrint.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Print");
        bPrint.Click += (_, _) => ActionPerformed(string.Empty, bPrint);
        bExport.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Export");
        bExport.Visible = displayDocumentInfo.Checked;
        bExport.Click += (_, _) => ActionPerformed(string.Empty, bExport);
        bZoom.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Zoom");
        bZoom.Visible = displayDocumentInfo.Checked;
        bZoom.Click += (_, _) => ActionPerformed(string.Empty, bZoom);
        var rightSide = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft,
        };
        rightSide.Controls.Add(bZoom);
        rightSide.Controls.Add(bExport);
        rightSide.Controls.Add(bPrint);
        rightSide.Controls.Add(bQuery);
        southPanel.Controls.Add(rightSide);
        southPanel.Dock = DockStyle.Bottom;
        Controls.Add(southPanel);
    }   //  jbInit

    /// <summary>
    /// Dynamic init (Java <c>dynInit</c>).
    /// </summary>
    /// <param name="tableId">table.</param>
    /// <param name="recordId">record.</param>
    private void DynInit(int tableId, int recordId)
    {
        var data = accountViewerData!;
        data.FillAcctSchema(selAcctSchema);
        selAcctSchema.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, selAcctSchema);
        ActionAcctSchema();
        //
        data.FillTable(selTable);
        selTable.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, selTable);
        selRecord.Text = "";
        selRecord.Click += (_, _) => ActionPerformed(string.Empty, selRecord);
        //
        data.FillPostingType(selPostingType);

        //  Mandatory Elements
        data.FillOrg(selOrg);
        selAcct.ActionCommand = "Account_ID";
        selAcct.Click += (_, _) => ActionPerformed(string.Empty, selAcct);
        selAcct.Text = "";

        //  Document Select
        var haveDocument = tableId != 0 && recordId != 0;
        selDocument.Checked = haveDocument;
        ActionDocument();
        ActionTable();
        statusLine.Text = " " + Msg.GetMsg(Env.GetCtx(), "ViewerOptions");

        //  Initial Query
        if (haveDocument)
        {
            data.AD_Table_ID = tableId;
            data.Record_ID = recordId;
            ActionQuery();
            var keyColumn = selRecord.ActionCommand;
            var tableName = keyColumn[..^3];
            var selectSQL = keyColumn + "=" + recordId.ToString(CultureInfo.InvariantCulture);
            data.buttonRecordID[keyColumn] = recordId;
            selRecord.Text = data.GetButtonText(tableName, keyColumn, selectSQL);
        }

        //  Display quantity as default
        displayQty.SetValue("Y");
    }   //  dynInit

    /// <summary>
    /// Disposes the state and the children (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            accountViewerData?.Dispose();
            accountViewerData = null;
            Controls.Clear();
        }

        base.Dispose(disposing);
    }   //  dispose

    /**************************************************************************
     *  Tab Changed
     *  @param changeEvent ChangeEvent
     *************************************************************************/

    /// <summary>Tab changed (Java <c>stateChanged</c>).</summary>
    private void StateChanged()
    {
        var visible = accountViewerData!.documentQuery && tabbedPane.SelectedIndex == 1;
        bRePost.Visible = visible;
        bExport.Visible = tabbedPane.SelectedIndex == 1;
        if (Ini.IsPropertyBool(Ini.P_SHOW_ADVANCED))
        {
            forcePost.Visible = visible;
        }
    }   //  stateChanged

    /// <summary>
    /// Action performed (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (unused; Java dispatched on the source).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    private void ActionPerformed(string actionCommand, Control? source)
    {
        _ = actionCommand;
        if (ReferenceEquals(source, displayDocumentInfo))
        {
            bZoom.Visible = displayDocumentInfo.Checked;
        }

        if (ReferenceEquals(source, selAcctSchema))
        {
            ActionAcctSchema();
        }
        else if (ReferenceEquals(source, bQuery))
        {
            ActionQuery();
        }
        else if (ReferenceEquals(source, selDocument))
        {
            ActionDocument();
        }
        else if (ReferenceEquals(source, selTable))
        {
            ActionTable();
        }
        else if (ReferenceEquals(source, bRePost))
        {
            ActionRePost();
        }
        else if (ReferenceEquals(source, bPrint))
        {
            PrintScreenPainter.PrintScreen(this);
        }
        else if (ReferenceEquals(source, bZoom))
        {
            ActionZoom();
        }
        else if (ReferenceEquals(source, bExport))
        {
            ExportExcel();
        }
        //  InfoButtons
        else if (source is CButton button)
        {
            ActionButton(button);
        }
    }   //  actionPerformed

    /// <summary>New accounting schema (Java <c>actionAcctSchema</c>).</summary>
    private void ActionAcctSchema()
    {
        var data = accountViewerData!;
        if (selAcctSchema.GetValue() is not KeyNamePair keyNamePair)
        {
            return;
        }

        data.C_AcctSchema_ID = keyNamePair.Key;
        data.ASchema = MAcctSchema.Get(Env.GetCtx(), data.C_AcctSchema_ID);
        s_log.Info(data.ASchema.ToString());
        //
        //  Sort Options
        sortBy1.RemoveAllItems();
        sortBy2.RemoveAllItems();
        sortBy3.RemoveAllItems();
        sortBy4.RemoveAllItems();
        SortAddItem(new ValueNamePair("", ""));
        SortAddItem(new ValueNamePair("DateAcct", Msg.Translate(Env.GetCtx(), "DateAcct")));
        SortAddItem(new ValueNamePair("DateTrx", Msg.Translate(Env.GetCtx(), "DateTrx")));
        SortAddItem(new ValueNamePair("C_Period_ID", Msg.Translate(Env.GetCtx(), "C_Period_ID")));
        //
        var selectionIndex = 0;
        var elements = data.ASchema?.GetAcctSchemaElements() ?? [];
        for (var i = 0; i < elements.Length && selectionIndex < lsel.Length; i++)
        {
            var acctSchemaElement = elements[i];
            var columnName = acctSchemaElement.GetColumnName();
            string? displayColumnName;
            if (columnName is "User1_ID" or "User2_ID" or "User3_ID" or "User4_ID")
            {
                displayColumnName = acctSchemaElement.Name;
            }
            else
            {
                displayColumnName = acctSchemaElement.GetDisplayColumnName();
            }

            //  Add Sort Option
            SortAddItem(new ValueNamePair(columnName, Msg.Translate(Env.GetCtx(), displayColumnName)));
            //  Additional Elements
            if (!acctSchemaElement.IsElementType(MAcctSchemaElement.ELEMENTTYPE_Organization)
                && !acctSchemaElement.IsElementType(MAcctSchemaElement.ELEMENTTYPE_Account))
            {
                var segmentLabel = lsel[selectionIndex];
                var segmentButton = sel[selectionIndex];
                segmentLabel.Text = Msg.Translate(Env.GetCtx(), displayColumnName);
                segmentLabel.Visible = true;
                segmentButton.ActionCommand = columnName;
                segmentButton.Click += (_, _) => ActionPerformed(string.Empty, segmentButton);
                segmentButton.Text = "";
                segmentButton.Visible = true;
                selectionIndex++;
            }
        }

        //  don't show remaining
        while (selectionIndex < lsel.Length)
        {
            lsel[selectionIndex].Visible = false;
            sel[selectionIndex++].Visible = false;
        }
    }   //  actionAcctSchema

    /// <summary>
    /// Adds a sort/group item to the four sort combo boxes (Java <c>sortAddItem</c>).
    /// </summary>
    /// <param name="valueNamePair">the name pair.</param>
    private void SortAddItem(ValueNamePair valueNamePair)
    {
        sortBy1.AddElement(valueNamePair);
        sortBy2.AddElement(valueNamePair);
        sortBy3.AddElement(valueNamePair);
        sortBy4.AddElement(valueNamePair);
    }   //  sortAddItem

    /// <summary>Query (Java <c>actionQuery</c>).</summary>
    private void ActionQuery()
    {
        var data = accountViewerData!;
        //  Parameter Info
        var para = new StringBuilder();
        //  Reset Selection Data
        data.C_AcctSchema_ID = 0;
        data.AD_Org_ID = 0;

        //  Save Selection Choices
        if (selAcctSchema.GetValue() is KeyNamePair keyNamePair)
        {
            data.C_AcctSchema_ID = keyNamePair.Key;
        }

        _ = para.Append("C_AcctSchema_ID=").Append(data.C_AcctSchema_ID);
        //
        data.PostingType = (selPostingType.GetValue() as ValueNamePair)?.Value ?? "";
        _ = para.Append(", PostingType=").Append(data.PostingType);

        //  Document
        data.documentQuery = selDocument.Checked;
        _ = para.Append(", DocumentQuery=").Append(data.documentQuery);
        if (selDocument.Checked)
        {
            if (data.AD_Table_ID == 0 || data.Record_ID == 0)
            {
                return;
            }

            _ = para.Append(", AD_Table_ID=").Append(data.AD_Table_ID)
                .Append(", Record_ID=").Append(data.Record_ID);
        }
        else
        {
            data.DateFrom = selDateFrom.GetTimestamp();
            _ = para.Append(", DateFrom=").Append(data.DateFrom);
            data.DateTo = selDateTo.GetTimestamp();
            _ = para.Append(", DateTo=").Append(data.DateTo);
            if (selOrg.GetValue() is KeyNamePair orgPair)
            {
                data.AD_Org_ID = orgPair.Key;
            }

            _ = para.Append(", AD_Org_ID=").Append(data.AD_Org_ID);
            //
            if (data.whereInfo is not null)
            {
                foreach (var where in data.whereInfo.Values)
                {
                    _ = para.Append(", ").Append(where);
                }
            }
        }

        //  Save Display Choices
        data.displayQty = displayQty.Checked;
        _ = para.Append(" - Display Qty=").Append(data.displayQty);
        data.displaySourceAmt = displaySourceAmt.Checked;
        _ = para.Append(", Source=").Append(data.displaySourceAmt);
        data.displayDocumentInfo = displayDocumentInfo.Checked;
        _ = para.Append(", Doc=").Append(data.displayDocumentInfo);
        //
        data.sortBy1 = (sortBy1.GetValue() as ValueNamePair)?.Value ?? "";
        data.group1 = group1.Checked;
        _ = para.Append(" - Sorting: ").Append(data.sortBy1).Append('/').Append(data.group1);
        data.sortBy2 = (sortBy2.GetValue() as ValueNamePair)?.Value ?? "";
        data.group2 = group2.Checked;
        _ = para.Append(", ").Append(data.sortBy2).Append('/').Append(data.group2);
        data.sortBy3 = (sortBy3.GetValue() as ValueNamePair)?.Value ?? "";
        data.group3 = group3.Checked;
        _ = para.Append(", ").Append(data.sortBy3).Append('/').Append(data.group3);
        data.sortBy4 = (sortBy4.GetValue() as ValueNamePair)?.Value ?? "";
        data.group4 = group4.Checked;
        _ = para.Append(", ").Append(data.sortBy4).Append('/').Append(data.group4);

        bQuery.Enabled = false;
        statusLine.Text = " " + Msg.GetMsg(Env.GetCtx(), "Processing");

        s_log.Config(para.ToString());
        _ = Thread.Yield();

        //  Switch to Result pane
        tabbedPane.SelectedIndex = 1;

        //  Set TableModel with Query
        table.SetModel(data.Query());

        bQuery.Enabled = true;
        statusLine.Text = " " + Msg.GetMsg(Env.GetCtx(), "ViewerOptions");
    }   //  actionQuery

    /// <summary>Document selection (Java <c>actionDocument</c>).</summary>
    private void ActionDocument()
    {
        var isDocumentSelected = selDocument.Checked;
        selTable.Enabled = isDocumentSelected;
        selRecord.Enabled = isDocumentSelected;
        //
        selDateFrom.SetReadWrite(!isDocumentSelected);
        selDateTo.SetReadWrite(!isDocumentSelected);
        selOrg.Enabled = !isDocumentSelected;
        selAcct.Enabled = !isDocumentSelected;
        for (var i = 0; i < 8; i++)
        {
            sel[i].Enabled = !isDocumentSelected;
        }
    }   //  actionDocument

    /// <summary>Save the table selection and reset the record selection (Java <c>actionTable</c>).</summary>
    private void ActionTable()
    {
        var data = accountViewerData!;
        if (selTable.GetValue() is not ValueNamePair valueNamePair)
        {
            return;
        }

        data.AD_Table_ID = data.tableInfo.TryGetValue(valueNamePair.Value, out var tableId) ? tableId : 0;
        s_log.Config(valueNamePair.Value + " = " + data.AD_Table_ID);
        //  Reset Record
        data.Record_ID = 0;
        selRecord.Text = "";
        selRecord.ActionCommand = valueNamePair.Value + "_ID";
    }   //  actionTable

    /// <summary>
    /// Action button: opens an info window to pick one segment value (Java <c>actionButton</c>).
    /// </summary>
    /// <param name="button">the pressed button.</param>
    /// <returns>the id.</returns>
    private int ActionButton(CButton button)
    {
        var data = accountViewerData!;
        var keyColumn = button.ActionCommand;
        s_log.Info(keyColumn);
        var whereClause = "(IsSummary='N' OR IsSummary IS NULL)";
        var lookupColumn = keyColumn;
        var recordId = data.GetButtonRecordID(keyColumn);

        if (keyColumn.Equals("Account_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema?.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Account);
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (keyColumn.Equals("User1_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema?.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList1);
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (keyColumn.Equals("User2_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema?.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList2);
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (keyColumn.Equals("User3_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema?.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList3);
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (keyColumn.Equals("User4_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema?.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList4);
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (keyColumn.Equals("M_Product_ID", StringComparison.Ordinal))
        {
            whereClause = "";
        }

        if (lookupColumn.Equals("UserElement1_ID", StringComparison.Ordinal))
        {
            var et = new Query(Env.GetCtx(), MAcctSchemaElement.Table_Name,
                    "elementtype = 'X1' ", null)
                .SetClient_ID()
                .First<MAcctSchemaElement>();
            if (et is not null)
            {
                var tableName = AcctViewerData.GetAD_ColumnTableName(et.AD_Column_ID);
                lookupColumn = (tableName ?? string.Empty) + "_ID";
                whereClause = "";
            }
        }

        if (lookupColumn.Equals("UserElement2_ID", StringComparison.Ordinal))
        {
            var et = new Query(Env.GetCtx(), MAcctSchemaElement.Table_Name,
                    "elementtype = 'X2' ", null)
                .SetClient_ID()
                .First<MAcctSchemaElement>();
            if (et is not null)
            {
                var tableName = AcctViewerData.GetAD_ColumnTableName(et.AD_Column_ID);
                lookupColumn = (tableName ?? string.Empty) + "_ID";
                whereClause = "";
            }
        }
        else if (selDocument.Checked)
        {
            whereClause = "";
        }

        if (ReferenceEquals(button, selRecord))   //  Record_ID
        {
            recordId = data.Record_ID;
        }
        else
        {
            recordId = data.GetButtonRecordID(keyColumn);
        }

        var tableNameForInfo = lookupColumn[..^3];
        var info = Info.Create(this, true, data.WindowNo, tableNameForInfo, lookupColumn, recordId, "", false, true,
            whereClause);
        if (!info.LoadedOK())
        {
            info.Dispose();
            button.Text = "";
            data.whereInfo[keyColumn] = "";
            data.buttonRecordID[keyColumn] = 0;
            return 0;
        }

        info.Visible = true;

        var isCancelled = info.IsCancelled();
        var isOK = info.IsOk();
        var key = 0;

        if (isCancelled && !isOK)   //  Delete the saved info
        {
            key = 0;
            if (ReferenceEquals(button, selRecord))   //  Record_ID
            {
                data.Record_ID = key;
            }
            else
            {
                data.whereInfo[keyColumn] = "";    //  no query
                data.buttonRecordID[keyColumn] = key;
            }

            button.Text = "";
        }
        else if (!isCancelled && isOK)
        {
            //  Save for query
            var selectSQL = info.GetSelectedSQL();      //  C_Project_ID=100 or ""
            key = info.GetSelectedKey() is int selectedKey ? selectedKey : 0;
            s_log.Config(keyColumn + " - " + key);
            if (ReferenceEquals(button, selRecord))      //  Record_ID
            {
                data.Record_ID = key;
            }
            else
            {
                data.whereInfo[keyColumn] = keyColumn + "=" + key;   //  Add to query
                data.buttonRecordID[keyColumn] = key;
            }

            //  Display Selection and resize
            button.Text = data.GetButtonText(tableNameForInfo, lookupColumn, selectSQL);
            PerformLayout();    //  Java: pack()
        }
        else if (isCancelled == isOK)   //  xor: window closed or error - no change
        {
            //  accountViewerData not changed
            key = ReferenceEquals(button, selRecord) ? data.Record_ID : data.GetButtonRecordID(keyColumn);
        }

        return key;
    }   //  actionButton

    /// <summary>Zoom to the document (Java <c>actionZoom</c>).</summary>
    private void ActionZoom()
    {
        if (displayDocumentInfo.Checked && table.GetSelectedRow() >= 0)
        {
            var model = accountViewerData!.GetRModel();
            var columnTableId = model.GetColumnIndex("AD_Table_ID");
            var columnRecordId = model.GetColumnIndex("Record_ID");
            if (columnRecordId >= 0 && columnTableId >= 0)
            {
                var tableKeyPair = table.GetValueAt(table.GetSelectedRow(), columnTableId) as KeyNamePair;
                if (tableKeyPair is not null
                    && table.GetValueAt(table.GetSelectedRow(), columnRecordId) is int recordId)
                {
                    //	Java: AEnv.zoom(tableKeyPair.getKey(), recordId) where the pair comes from the result table's AD_Table_ID
                    //	column, so the first argument is an AD_Table_ID (AEnv.java:561 reads AD_Table.AD_Window_ID/PO_Window_ID from it).
                    AEnv.Zoom(tableKeyPair.Key, recordId);
                }
            }
        }
    }


    /// <summary>Re-post record (Java <c>actionRePost</c>).</summary>
    private void ActionRePost()
    {
        var data = accountViewerData!;
        if (data.documentQuery
            && data.AD_Table_ID != 0 && data.Record_ID != 0
            && ADialog.Ask(data.WindowNo, this, "PostImmediate?"))
        {
            Cursor = Cursors.WaitCursor;
            var force = forcePost.Checked;
            //  Java: AEnv.postImmediate(windowNo, clientId, tableId, recordId, force) — the ported AEnv.PostImmediate has that
            //  signature, and is used here exactly as in Java.
            var error = AEnv.PostImmediate(data.WindowNo, data.AD_Client_ID, data.AD_Table_ID, data.Record_ID, force);
            Cursor = Cursors.Default;
            if (error is not null)
            {
                ADialog.Error(0, this, ComposeError("PostingError-N", error));
            }

            ActionQuery();
        }
    }   //  actionRePost

    /// <summary>Export to Excel (Java <c>exportExcel</c>).</summary>
    private void ExportExcel()
    {
        var model = table.GetRModel();
        if (model is null)
        {
            return;
        }

        try
        {
            var exporter = new RModelExcelExporter(model);
            exporter.Export(null, null);
        }
        catch (Exception e)
        {
            ADialog.Error(0, this, ComposeError("Error", e.Message));
            if (CLogMgt.IsLevelFinest())
            {
                s_log.Log(LogLevel.Severe, e.Message, e);
            }
        }
    }

    /// <summary>
    /// Composes the two Java <c>ADialog.error</c> arguments into one message (the ported <see cref="ADialog"/> only takes
    /// the message text).
    /// </summary>
    /// <param name="adMessage">the message token.</param>
    /// <param name="detail">the detail text.</param>
    /// <returns>the composed message.</returns>
    private static string ComposeError(string adMessage, string? detail)
        => Msg.GetMsg(Env.GetCtx(), adMessage) + (string.IsNullOrEmpty(detail) ? "" : "\n" + detail);

    /// <summary>
    /// Adds a control to the selection panel at an <see cref="ALayoutConstraint"/> position (Java
    /// <c>selectionPanel.add(comp, new GridBagConstraints(...))</c>).
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="constraint">the grid position.</param>
    private void AddSelection(Control control, ALayoutConstraint constraint)
    {
        selectionLayout.AddLayoutComponent(control, constraint);
        selectionPanel.Controls.Add(control);
    }

    /// <summary>
    /// Adds a control to the display panel at an <see cref="ALayoutConstraint"/> position (Java
    /// <c>displayPanel.add(comp, new GridBagConstraints(...))</c>).
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="constraint">the grid position.</param>
    private void AddDisplay(Control control, ALayoutConstraint constraint)
    {
        displayLayout.AddLayoutComponent(control, constraint);
        displayPanel.Controls.Add(control);
    }

    /// <summary>
    /// The selection border (port-only read accessor for the Java field <c>selectionBorder</c>, which Java only assigns).
    /// </summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public TitledBorder? GetSelectionBorder() => selectionBorder;

    /// <summary>
    /// The display border (port-only read accessor for the Java field <c>displayBorder</c>, which Java only assigns).
    /// </summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public TitledBorder? GetDisplayBorder() => displayBorder;
}   //  AcctViewer
