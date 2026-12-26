using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Model.Wf;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.@event;
using org.adempiere.webui.panel;
using org.adempiere.webui.window;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.apps.wf;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.wf.WWFActivity</c> (719 J): the workflow-activity form. It lists the open
/// activities the current user is responsible for, shows the selected activity's node text, help and history HTML, and
/// lets the user answer a user-choice node, open a user-window/user-form/smart-browse node, forward the activity or
/// confirm it.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions (missing port pieces, adapted minimally):</b></para>
/// <list type="bullet">
/// <item>The ZK widgets <c>org.zkoss.zul.Html</c> and <c>org.zkoss.zul.Div</c> are not ported: private nested stand-ins
/// <see cref="Html"/> (keeps the content string and visibility) and <see cref="Div"/> (an <see cref="HtmlBasedComponent"/>
/// with the alignment) represent them. The ported <c>org.adempiere.webui.component.Textbox</c> has no visibility state,
/// so <c>fAnswerText</c> uses the private nested <see cref="VisibleTextbox"/> (a <c>Textbox</c> with the ZK
/// <c>setVisible</c>/<c>isVisible</c> flag). The visual ZK DOM and layout are not built (as in the other ported forms).</item>
/// <item><c>Events.ON_CLICK</c>/<c>Events.ON_SELECT</c> are the strings <c>"onClick"</c>/<c>"onSelect"</c>. ZK invokes the
/// registered listeners; in the port the UI layer calls <see cref="onEvent"/> with either a <see cref="ZkEvent"/> (its
/// name and target) or the component/button object itself.</item>
/// <item><c>Clients.showBusy(...)</c> and <c>Events.echoEvent("onOK", this, null)</c> are not ported (there is no ZK
/// client/event echo in the server port): the OK click runs <see cref="onOK"/> synchronously and the busy indicator is a
/// no-op.</item>
/// <item><c>WListbox.setItemRenderer(renderer)</c> is not available on the ported <c>WListbox</c> (it owns its renderer);
/// the Java renderer's columns and header are applied to the listbox's own renderer through <c>listbox.setData(model,
/// columns)</c> + <c>getItemRenderer().setListHeader(0, header)</c>. <c>ListHeader.setWidth("30px")</c> and
/// <c>WListItemRenderer.addTableValueChangeListener(listbox)</c> have no counterpart (the ported <c>ListHeader</c> has no
/// width and the ported <c>WListbox</c> does not implement the listener contract; the ZK renderer listener plumbing is not
/// ported). <c>North.setSplittable(true)</c> and <c>Grid.setHeight("100%")</c> have no ported setter and are omitted
/// (<c>Row.setValign("top")</c> is kept as the row style <c>vertical-align: top</c>).</item>
/// <item><c>ListModelTable.add(List&lt;Object&gt;)</c> is not present in the ported generic <c>ListModelTable&lt;T&gt;</c>:
/// each activity row is appended with <c>setNoRows</c>/<c>setDataAt</c> in the same Priority / NodeName / Summary column
/// order. <c>model.setNoColumns(3)</c> is still called.</item>
/// <item><c>MWFActivity.getTextMsg()</c> is the generated <c>TextMsg</c> property; <c>node.getAction()</c>/<c>getName()</c>/
/// <c>getDescription()</c> are <c>node.Action</c>/<c>node.Name</c>/<c>node.Description</c>; <c>MColumn.get_ID()</c> is
/// <c>GetID()</c>; the <c>MWFNode.ACTION_*</c> constants are compared with <c>node.Action</c>; <c>Msg.translate</c>/
/// <c>Msg.getMsg</c> are <c>Msg.Translate</c>/<c>Msg.GetMsg</c>; <c>DB.close(rs, pstmt)</c> is the <c>using</c> scope;
/// <c>System.currentTimeMillis()</c> is <see cref="Environment.TickCount64"/>.</item>
/// <item><c>m_activity.getPO().get_TableName()</c> is null-guarded in the port (<c>po?.Get_TableName() ?? ""</c>) where
/// Java would throw on a missing PO. In <c>onOK</c>, the Java dereference of <c>m_column</c> (user-choice without a
/// column) is treated as a missing answer (<c>@FillMandatory@ @Answer@</c>) instead of a NullReferenceException.</item>
/// <item><c>AEnv.zoom(int,int)</c> and <c>AEnv.showWindow(object)</c> are the ported (no-op/desktop-forwarding) helpers;
/// <c>ADForm.openForm(AD_Form_ID)</c> and <c>WBrowser.openBrowse(0, AD_Browse_ID, "", IsSOTrx)</c> are the ported
/// factories. <c>FDialog.info/error</c> record the last message in the ported <c>FDialog</c> (see there).</item>
/// </list>
/// </remarks>
public class WWFActivity : ADForm
{
    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private new int m_WindowNo = 0;

    /// <summary>Open activities (Java <c>m_activities</c>; filled by <see cref="loadActivities"/>).</summary>
    private MWFActivity[] m_activities = null!;

    /// <summary>Current activity (Java <c>m_activity</c>).</summary>
    private MWFActivity? m_activity = null;

    /// <summary>Current activity index (Java <c>m_index</c>).</summary>
    private int m_index = 0;

    /// <summary>Set column of a user-choice node (Java <c>m_column</c>).</summary>
    private MColumn? m_column = null;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WWFActivity));

    //
    /// <summary>Node label (Java <c>lNode</c>).</summary>
    private Label lNode = new Label(Msg.Translate(Env.GetCtx(), "AD_WF_Node_ID"));

    /// <summary>Node name field (Java <c>fNode</c>).</summary>
    private Textbox fNode = new Textbox();

    /// <summary>Description label (Java <c>lDesctiption</c>, the Java typo kept).</summary>
    private Label lDesctiption = new Label(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Node description field (Java <c>fDescription</c>).</summary>
    private Textbox fDescription = new Textbox();

    /// <summary>Help label (Java <c>lHelp</c>).</summary>
    private Label lHelp = new Label(Msg.Translate(Env.GetCtx(), "Help"));

    /// <summary>Node help field (Java <c>fHelp</c>).</summary>
    private Textbox fHelp = new Textbox();

    /// <summary>History label (Java <c>lHistory</c>).</summary>
    private Label lHistory = new Label(Msg.Translate(Env.GetCtx(), "History"));

    /// <summary>Activity history HTML (Java <c>fHistory</c>, a ZK <c>Html</c>; see the class remarks).</summary>
    private Html fHistory = new Html();

    /// <summary>Answer label (Java <c>lAnswer</c>).</summary>
    private Label lAnswer = new Label(Msg.GetMsg(Env.GetCtx(), "Answer"));

    /// <summary>Free-text answer field (Java <c>fAnswerText</c>, a ZK Textbox with visibility).</summary>
    private VisibleTextbox fAnswerText = new VisibleTextbox();

    /// <summary>Answer list (Java <c>fAnswerList</c>).</summary>
    private Listbox fAnswerList = new Listbox();

    /// <summary>Answer button (Java <c>fAnswerButton</c>).</summary>
    private Button fAnswerButton = new Button();

    /// <summary>Zoom button (Java <c>bZoom</c>).</summary>
    private Button bZoom = new Button();

    /// <summary>Message label (Java <c>lTextMsg</c>).</summary>
    private Label lTextMsg = new Label(Msg.GetMsg(Env.GetCtx(), "Messages"));

    /// <summary>Message field (Java <c>fTextMsg</c>).</summary>
    private Textbox fTextMsg = new Textbox();

    /// <summary>OK button (Java <c>bOK</c>).</summary>
    private Button bOK = new Button();

    /// <summary>Forward-to user lookup (Java <c>fForward</c>; created in <see cref="initForm"/>).</summary>
    private WSearchEditor fForward = null!;

    /// <summary>Forward label (Java <c>lForward</c>).</summary>
    private Label lForward = new Label(Msg.GetMsg(Env.GetCtx(), "Forward"));

    /// <summary>Optional marker (Java <c>lOptional</c>).</summary>
    private Label lOptional = new Label("(" + Msg.Translate(Env.GetCtx(), "Optional") + ")");

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private StatusBarPanel statusBar = new StatusBarPanel();

    /// <summary>Activity table model (Java <c>model</c>).</summary>
    private ListModelTable<object?>? model = null;

    /// <summary>Activity listbox (Java <c>listbox</c>).</summary>
    private WListbox listbox = new WListbox();

    /// <summary>History wrapper start tag (Java <c>HISTORY_DIV_START_TAG</c>).</summary>
    private const string HISTORY_DIV_START_TAG = "<div style='width: 100%; height: 100px; border: 1px solid #7F9DB9;'>";

    /// <summary>Java <c>WWFActivity()</c>.</summary>
    public WWFActivity()
        : base()
    {
    }

    /// <summary>Java <c>initForm()</c>: loads the activities, builds the forward lookup and the form, then shows
    /// nothing (<c>display(-1)</c>).</summary>
    protected override void initForm()
    {
        loadActivities();

        fAnswerList.setMold("select");

        bZoom.setImage("/images/Zoom16.png");
        bOK.setImage("/images/Ok16.png");

        var lookup = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 10443, DisplayType.Search);
        fForward = new WSearchEditor(lookup, Msg.Translate(Env.GetCtx(), "AD_User_ID"), "", true, false, true);

        init();
        display(-1);
    }

    /// <summary>Java <c>init()</c>: builds the grid of labels/editors and the border layout with the activity list,
    /// the detail grid and the status bar.</summary>
    private void init()
    {
        var grid = new Grid();
        grid.setWidth("100%");
        // Java: grid.setHeight("100%") — the ported Grid has no height setter (documented in the class remarks).
        grid.setStyle("margin:0; padding:0; position: absolute; align: center; valign: center;");
        grid.makeNoStrip();
        grid.setOddRowSclass("even");

        var rows = new Rows();
        grid.appendChild(rows);

        var row = new Row();
        rows.appendChild(row);
        var div = new Div();
        div.setAlign("right");
        div.appendChild(lNode);
        row.appendChild(div);
        row.appendChild(fNode);
        fNode.setWidth("100%");
        fNode.setReadonly(true);

        row = new Row();
        rows.appendChild(row);
        // Java: row.setValign("top") — not modelled on Row; the equivalent vertical-align is kept in the row style.
        row.setStyle("vertical-align: top");
        div = new Div();
        div.setAlign("right");
        div.appendChild(lDesctiption);
        row.appendChild(div);
        row.appendChild(fDescription);
        fDescription.setMultiline(true);
        fDescription.setWidth("100%");
        fDescription.setReadonly(true);

        row = new Row();
        rows.appendChild(row);
        div = new Div();
        div.setAlign("right");
        div.appendChild(lHelp);
        row.appendChild(div);
        row.appendChild(fHelp);
        fHelp.setMultiline(true);
        fHelp.setWidth("100%");
        fHelp.setReadonly(true);
        fHelp.setRows(3);
        row.appendChild(new Label());

        row = new Row();
        rows.appendChild(row);
        div = new Div();
        div.setAlign("right");
        div.appendChild(lHistory);
        row.appendChild(div);
        row.appendChild(fHistory);
        row.appendChild(new Label());

        row = new Row();
        rows.appendChild(row);
        div = new Div();
        div.setAlign("right");
        div.appendChild(lAnswer);
        row.appendChild(div);
        var hbox = new Hbox();
        hbox.appendChild(fAnswerText);
        hbox.appendChild(fAnswerList);
        hbox.appendChild(fAnswerButton);
        fAnswerButton.addEventListener("onClick", this);
        row.appendChild(hbox);
        row.appendChild(bZoom);
        bZoom.addEventListener("onClick", this);

        row = new Row();
        rows.appendChild(row);
        div = new Div();
        div.setAlign("right");
        div.appendChild(lTextMsg);
        row.appendChild(div);
        row.appendChild(fTextMsg);
        fTextMsg.setMultiline(true);
        fTextMsg.setWidth("100%");
        row.appendChild(new Label());

        row = new Row();
        rows.appendChild(row);
        div = new Div();
        div.setAlign("right");
        div.appendChild(lForward);
        row.appendChild(div);
        hbox = new Hbox();
        hbox.appendChild(fForward.getComponent());
        hbox.appendChild(lOptional);
        row.appendChild(hbox);
        row.appendChild(bOK);
        bOK.addEventListener("onClick", this);

        var layout = new Borderlayout();
        layout.setWidth("100%");
        layout.setHeight("100%");
        layout.setStyle("background-color: transparent; position: absolute;");

        var north = new North();
        north.appendChild(listbox);
        // Java: north.setSplittable(true) — the ported North has no splittable state.
        north.setFlex(true);
        north.setHeight("50%");
        layout.appendChild(north);
        north.setStyle("background-color: transparent");
        listbox.addEventListener("onSelect", this);

        var center = new Center();
        center.appendChild(grid);
        layout.appendChild(center);
        center.setStyle("background-color: transparent");
        center.setFlex(true);

        var south = new South();
        south.appendChild(statusBar);
        layout.appendChild(south);
        south.setStyle("background-color: transparent");

        this.appendChild(layout);
        this.setStyle("height: 100%; width: 100%; position: absolute;");
    }

    /// <summary>Java <c>onEvent(Event)</c>: dispatches the click of the zoom / OK / answer button and the activity
    /// list selection. The event may be a <see cref="ZkEvent"/> (name + target), or the target component itself.</summary>
    public override void onEvent(object? eventArg)
    {
        object? comp = eventArg;
        string? eventName = null;
        if (eventArg is ZkEvent zkEvent)
        {
            comp = zkEvent.getTarget();
            eventName = zkEvent.getName();
        }

        if (eventName == null || eventName == "onClick")
        {
            if (ReferenceEquals(comp, bZoom))
            {
                cmd_zoom();
            }
            else if (ReferenceEquals(comp, bOK))
            {
                // Java: Clients.showBusy(msg Processing, true); Events.echoEvent("onOK", this, null).
                // The port has no ZK busy indicator or event echo - run onOK synchronously.
                onOK();
            }
            else if (ReferenceEquals(comp, fAnswerButton))
            {
                cmd_button();
            }
        }

        if ((eventName == "onSelect" || eventName == "onSel" || eventName == null)
            && ReferenceEquals(comp, listbox))
        {
            m_index = listbox.getSelectedIndex();
            if (m_index >= 0)
            {
                display(m_index);
            }
        }
    }

    /// <summary>Get active activities count (Java <c>getActivitiesCount</c>).</summary>
    /// <returns>the open activities count for the current user.</returns>
    public int getActivitiesCount()
    {
        int count = 0;

        string sql = "SELECT count(*) FROM AD_WF_Activity a "
            + "WHERE a.Processed='N' AND a.WFState='OS' AND ("
            //	Owner of Activity
            + " a.AD_User_ID=?"	//	#1
            //	Invoker (if no invoker = all)
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND COALESCE(r.AD_User_ID,0)=0 AND COALESCE(r.AD_Role_ID,0)=0 AND (a.AD_User_ID=? OR a.AD_User_ID IS NULL))"	//	#2
            // Responsible User
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND r.AD_User_ID=?)"		//	#3
            //	Responsible Role
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r INNER JOIN AD_User_Roles ur ON (r.AD_Role_ID=ur.AD_Role_ID)"
            + " WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID AND ur.AD_User_ID=?))";	//	#4
            //
            //+ ") ORDER BY a.Priority DESC, Created";
        int AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());
        var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        sql = role.AddAccessSQL(sql, "a", true, false);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_User_ID, AD_User_ID, AD_User_ID, AD_User_ID }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read() && !rs.IsDBNull(0))
            {
                count = rs.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return count;
    }

    /// <summary>Loads the open activities and fills the activity list model (Java <c>loadActivities</c>).</summary>
    /// <returns>the number of loaded activities.</returns>
    public int loadActivities()
    {
        long start = Environment.TickCount64;

        int MAX_ACTIVITIES_IN_LIST = MSysConfig.GetIntValue("MAX_ACTIVITIES_IN_LIST", 200, Env.GetAD_Client_ID(Env.GetCtx()));

        var newModel = new ListModelTable<object?>();
        model = newModel;

        var list = new List<MWFActivity>();
        string sql = "SELECT * FROM AD_WF_Activity a "
            + "WHERE a.Processed='N' AND a.WFState='OS' AND ("
            //	Owner of Activity
            + " a.AD_User_ID=?"	//	#1
            //	Invoker (if no invoker = all)
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND COALESCE(r.AD_User_ID,0)=0 AND COALESCE(r.AD_Role_ID,0)=0 AND (a.AD_User_ID=? OR a.AD_User_ID IS NULL))"	//	#2
            // Responsible User
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND r.AD_User_ID=?)"		//	#3
            //	Responsible Role
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r INNER JOIN AD_User_Roles ur ON (r.AD_Role_ID=ur.AD_Role_ID)"
            + " WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID AND ur.AD_User_ID=?)"	//	#4
            //
            + ") ORDER BY a.Priority DESC, Created";
        int AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());
        var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        sql = role.AddAccessSQL(sql, "a", true, false);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_User_ID, AD_User_ID, AD_User_ID, AD_User_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var activity = new MWFActivity(Env.GetCtx(), rs, null);
                list.Add(activity);
                // Java: List<Object> rowData = [Priority, NodeName, Summary]; model.add(rowData).
                var rowIndex = newModel.getNoRows();
                newModel.setNoRows(rowIndex + 1);
                newModel.setDataAt(activity.Priority, rowIndex, 0);
                newModel.setDataAt(activity.GetNodeName(), rowIndex, 1);
                newModel.setDataAt(activity.GetSummary(), rowIndex, 2);
                if (list.Count > MAX_ACTIVITIES_IN_LIST && MAX_ACTIVITIES_IN_LIST > 0)
                {
                    log.Warning("More then 200 Activities - ignored");
                    break;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        m_activities = list.ToArray();
        //
        log.Fine("#" + m_activities.Length
            + "(" + (Environment.TickCount64 - start) + "ms)");
        m_index = 0;

        string[] columns = new string[] { Msg.Translate(Env.GetCtx(), "Priority"),
                Msg.Translate(Env.GetCtx(), "AD_WF_Node_ID"),
                Msg.Translate(Env.GetCtx(), "Summary") };

        // Java: WListItemRenderer renderer = new WListItemRenderer(Arrays.asList(columns)); header width 30px;
        // renderer.setListHeader(0, header); renderer.addTableValueChangeListener(listbox); model.setNoColumns(...);
        // listbox.setModel(model); listbox.setItemRenderer(renderer); repaint; setFixedLayout(true).
        // The ported WListbox owns its renderer (no setItemRenderer); setData installs the model and the columns on it,
        // then the header is put on the listbox's renderer. ListHeader width and the table-value listener are not
        // modelled (see the class remarks).
        var header = new ListHeader();
        newModel.setNoColumns(columns.Length);
        listbox.setData(newModel, columns);
        listbox.getItemRenderer().setListHeader(0, header);
        listbox.repaint();
        listbox.setFixedLayout(true);

        return m_activities.Length;
    }	//	loadActivities

    /// <summary>Resets the detail fields and selects the activity at <paramref name="selIndex"/> (Java
    /// <c>resetDisplay</c>).</summary>
    /// <param name="selIndex">the selected index, or a negative value for none.</param>
    /// <returns>the selected activity, or <see langword="null"/>.</returns>
    private MWFActivity? resetDisplay(int selIndex)
    {
        fAnswerText.setVisible(false);
        fAnswerList.setVisible(false);
        fAnswerButton.setVisible(false);
        fAnswerButton.setImage("/images/mWindow.png");
        fTextMsg.setReadonly(!(selIndex >= 0));
        bZoom.setEnabled(selIndex >= 0);
        bOK.setEnabled(selIndex >= 0);
        fForward.setValue(null);
        fForward.setReadWrite(selIndex >= 0);
        //
        statusBar.setStatusDB((selIndex + 1) + "/" + m_activities.Length);
        m_activity = null;
        m_column = null;
        if (m_activities.Length > 0)
        {
            if (selIndex >= 0 && selIndex < m_activities.Length)
            {
                m_activity = m_activities[selIndex];
            }
        }

        //	Nothing to show
        if (m_activity == null)
        {
            fNode.setText("");
            fDescription.setText("");
            fHelp.setText("");
            fHistory.setContent(HISTORY_DIV_START_TAG + "&nbsp;</div>");
            statusBar.setStatusDB("0/0");
            statusBar.setStatusLine(Msg.GetMsg(Env.GetCtx(), "WFNoActivities"));
        }

        return m_activity;
    }	//	resetDisplay

    /// <summary>Shows the activity at <paramref name="index"/>: fills the editors, the history HTML and the
    /// user-action controls (Java <c>display</c>).</summary>
    /// <param name="index">the activity index, or a negative value to clear.</param>
    public void display(int index)
    {
        log.Fine("Index=" + index);
        //
        var activity = resetDisplay(index);
        m_activity = activity;
        //	Nothing to show
        if (activity == null)
        {
            return;
        }

        //	Display Activity
        fNode.setText(activity.GetNodeName());
        fDescription.setValue(activity.GetNodeDescription());
        fHelp.setValue(activity.GetNodeHelp());
        //
        fHistory.setContent(HISTORY_DIV_START_TAG + activity.GetHistoryHTML() + "</div>");

        //	User Actions
        var node = activity.GetNode();
        if (MWFNode.ACTION_UserChoice.Equals(node.Action))
        {
            if (m_column == null)
            {
                m_column = node.GetColumn();
            }

            if (m_column != null && m_column.GetID() != 0)
            {
                fAnswerList.removeAllItems();
                int dt = m_column.GetAD_Reference_ID();
                if (dt == DisplayType.YesNo)
                {
                    ValueNamePair[] values = MRefList.GetList(Env.GetCtx(), 319, false);		//	_YesNo
                    for (int i = 0; i < values.Length; i++)
                    {
                        fAnswerList.appendItem(values[i].Name, values[i].Value);
                    }

                    fAnswerList.setVisible(true);
                }
                else if (dt == DisplayType.List)
                {
                    ValueNamePair[] values = MRefList.GetList(Env.GetCtx(), m_column.GetAD_Reference_Value_ID(), false);
                    for (int i = 0; i < values.Length; i++)
                    {
                        fAnswerList.appendItem(values[i].Name, values[i].Value);
                    }

                    fAnswerList.setVisible(true);
                }
                else	//	other display types come here
                {
                    fAnswerText.setText("");
                    fAnswerText.setVisible(true);
                }
            }
        }
        //	--
        else if (MWFNode.ACTION_UserWindow.Equals(node.Action)
            || MWFNode.ACTION_UserForm.Equals(node.Action))
        {
            fAnswerButton.setLabel(node.Name);
            fAnswerButton.setTooltiptext(node.Description);
            fAnswerButton.setVisible(true);
        }
        else
        {
            log.Log(LogLevel.Severe, "Unknown Node Action: " + node.Action);
        }

        statusBar.setStatusDB((m_index + 1) + "/" + m_activities.Length);
        statusBar.setStatusLine(Msg.GetMsg(Env.GetCtx(), "WFActivities"));
    }	//	display

    /// <summary>Zoom to the record of the current activity (Java <c>cmd_zoom</c>).</summary>
    private void cmd_zoom()
    {
        log.Config("Activity=" + m_activity);
        var activity = m_activity;
        if (activity == null)
        {
            return;
        }

        AEnv.zoom(activity.AD_Table_ID, activity.GetRecord_ID());
    }	//	cmd_zoom

    /// <summary>Answer button: opens the node's window, form or smart browse (Java <c>cmd_button</c>).</summary>
    private void cmd_button()
    {
        log.Config("Activity=" + m_activity);
        var activity = m_activity;
        if (activity == null)
        {
            return;
        }

        //
        var node = activity.GetNode();
        if (MWFNode.ACTION_UserWindow.Equals(node.Action))
        {
            int AD_Window_ID = node.AD_Window_ID;		// Explicit Window
            var po = activity.GetPO();
            string ColumnName = (po?.Get_TableName() ?? string.Empty) + "_ID";
            int Record_ID = activity.GetRecord_ID();
            var query = MQuery.GetEqualQuery(ColumnName, Record_ID);
            bool IsSOTrx = activity.IsSOTrx();
            //
            log.Info("Zoom to AD_Window_ID=" + AD_Window_ID
                + " - " + query + " (IsSOTrx=" + IsSOTrx + ")");

            AEnv.zoom(AD_Window_ID, query);
        }
        else if (MWFNode.ACTION_UserForm.Equals(node.Action))
        {
            int AD_Form_ID = node.AD_Form_ID;

            var form = ADForm.openForm(AD_Form_ID);
            AEnv.showWindow(form);
        }
        else if (MWFNode.ACTION_SmartBrowse.Equals(node.Action))
        {
            int AD_Browse_ID = node.AD_Browse_ID;

            var browse = org.eevolution.form.WBrowser.openBrowse(0, AD_Browse_ID, "", activity.IsSOTrx());
            AEnv.showWindow(browse);
        }
        else
        {
            log.Log(LogLevel.Severe, "No User Action:" + node.Action);
        }
    }	//	cmd_button

    /// <summary>OK: forwards the activity, saves the user choice/confirmation inside a transaction, reports the
    /// result, reloads the activity list and clears the display (Java <c>onOK</c>).</summary>
    public void onOK()
    {
        log.Config("Activity=" + m_activity);
        var activity = m_activity;
        if (activity == null)
        {
            // Java: Clients.showBusy(null, false).
            return;
        }

        int AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());
        string? textMsg = fTextMsg.getValue();
        //
        var node = activity.GetNode();

        object? forward = fForward.getValue();
        string? errorMessage = null;

        // ensure activity is ran within a transaction - [ 1953628 ]
        Trx? trx = null;
        try
        {
            trx = Trx.Get(Trx.CreateTrxName("FWFA"), true)
                ?? throw new InvalidOperationException("Trx.get() returned null");
            activity.Set_TrxName(trx.TrxName);

            if (forward != null)
            {
                log.Config("Forward to " + forward);
                int fw = forward is int intValue ? intValue : Convert.ToInt32(forward);
                if (fw == AD_User_ID || fw == 0)
                {
                    log.Log(LogLevel.Severe, "Forward User=" + fw);
                    trx.Rollback();
                    trx.Close();
                    return;
                }

                if (!activity.ForwardTo(fw, textMsg))
                {
                    errorMessage = "@CannotForward@";
                    trx.Rollback();
                    trx.Close();
                    return;
                }
            }
            //	User Choice - Answer
            else if (MWFNode.ACTION_UserChoice.Equals(node.Action))
            {
                if (m_column == null)
                {
                    m_column = node.GetColumn();
                }

                //	Java dereferenced m_column unconditionally; the port treats a missing column as a missing answer.
                if (m_column == null)
                {
                    errorMessage = "@FillMandatory@ @Answer@";
                    trx.Rollback();
                    trx.Close();
                    return;
                }

                //	Do we have an answer?
                int dt = m_column.GetAD_Reference_ID();
                string? value = fAnswerText.getText();
                if (dt == DisplayType.YesNo || dt == DisplayType.List)
                {
                    ListItem? li = fAnswerList.getSelectedItem();
                    if (li != null)
                    {
                        value = li.Value?.ToString();
                    }
                }

                if (value == null || value.Length == 0)
                {
                    errorMessage = "@FillMandatory@ @Answer@";
                    trx.Rollback();
                    trx.Close();
                    return;
                }

                //
                log.Config("Answer=" + value + " - " + textMsg);
                try
                {
                    activity.SetUserChoice(AD_User_ID, value, dt, textMsg);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, node.GetName(false) ?? string.Empty, e);
                    errorMessage = "@Error@: " + e.Message;
                    trx.Rollback();
                    trx.Close();
                    return;
                }
            }
            //	User Action
            else
            {
                log.Config("Action=" + node.Action + " - " + textMsg);
                try
                {
                    // ensure activity is ran within a transaction
                    activity.SetUserConfirmation(AD_User_ID, textMsg);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, node.GetName(false) ?? string.Empty, e);
                    errorMessage = "@Error@ " + e.Message;
                    trx.Rollback();
                    trx.Close();
                    return;
                }
            }

            trx.Commit();
        }
        finally
        {
            // Java: Clients.showBusy(null, false) — no ZK busy indicator in the port.
            trx?.Close();
            if (Compiere.Util.Util.IsEmpty(errorMessage))
            {
                FDialog.info(m_WindowNo, this, "WorkflowResult",
                        Msg.ParseTranslation(Env.GetCtx(), "@AD_WF_Node_ID@") + " : " + activity.GetNodeName() + " -> " + activity.TextMsg);
            }
            else
            {
                FDialog.error(m_WindowNo, this, Msg.ParseTranslation(Env.GetCtx(), errorMessage ?? string.Empty));
            }
        }

        //	Next
        loadActivities();
        display(-1);
    }	//	onOK

    /// <summary>Stand-in for the ZK <c>org.zkoss.zul.Html</c> component (not ported): stores the HTML content and its
    /// visibility.</summary>
    private sealed class Html
    {
        /// <summary>The HTML content (Java ZK <c>setContent</c>/<c>getContent</c>).</summary>
        public string? Content { get; private set; }

        /// <summary>Java ZK <c>getContent()</c>.</summary>
        public string? getContent() => Content;

        /// <summary>Java ZK <c>setContent(String)</c>.</summary>
        public void setContent(string? content) => Content = content;

        /// <summary>Visibility (Java ZK <c>setVisible</c>/<c>isVisible</c>).</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
        public void setVisible(bool visible) => Visible = visible;

        /// <summary>Java ZK <c>isVisible()</c>.</summary>
        public bool isVisible() => Visible;
    }

    /// <summary>Stand-in for the ZK <c>org.zkoss.zul.Div</c> component (not ported): an <see cref="HtmlBasedComponent"/>
    /// with the text alignment used by the form's label cells.</summary>
    private sealed class Div : HtmlBasedComponent
    {
        /// <summary>The alignment (Java ZK <c>setAlign</c>/<c>getAlign</c>).</summary>
        public string? Align { get; private set; }

        /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
        public void setAlign(string? align) => Align = align;

        /// <summary>Java ZK <c>getAlign()</c>.</summary>
        public string? getAlign() => Align;
    }

    /// <summary>Ported <see cref="Textbox"/> with the ZK <c>setVisible</c>/<c>isVisible</c> state the ported Textbox lacks;
    /// used for the free-text answer field (<c>fAnswerText</c>).</summary>
    private sealed class VisibleTextbox : Textbox
    {
        /// <summary>Visibility (Java ZK <c>setVisible</c>/<c>isVisible</c>).</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
        public void setVisible(bool visible) => Visible = visible;

        /// <summary>Java ZK <c>isVisible()</c>.</summary>
        public bool isVisible() => Visible;
    }
}
