using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Cost;
using Compiere.Process;
using Compiere.Util;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Acct.Core;
using DocActionInterface = Compiere.Process.DocAction;
using Compiere.Model.Process;
using Adempiere.Exceptions;
using System.Globalization;

namespace Compiere.Model.Wf;

/// <summary>
/// Workflow Activity Model.
/// Port of <c>org.compiere.wf.MWFActivity</c> (1,757 lines), controlled by the WF Process: set node - start work.
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port, split over two <c>partial</c> files: <c>MWFActivity.cs</c> (this file - static getters,
/// constructors, state machine/event audit, persistent object, node and responsible/approval accessors) and
/// <c>MWFActivity.PartB.cs</c> (execution, user choice/confirmation, process parameters, e-mail, history and text
/// representations).
/// </para>
/// <para>
/// <b>Java to C# substitutions</b> applied throughout:
/// <c>Properties ctx</c> becomes <see cref="IDictionary{TKey,TValue}"/> of string/object?;
/// <c>ArrayList</c> becomes <see cref="List{T}"/>; <c>BigDecimal</c> becomes <see cref="decimal"/>?;
/// <c>Timestamp</c>/<c>Calendar</c> become <see cref="DateTime"/>; <c>java.io.File</c> becomes a file path
/// (<see cref="string"/>) because <c>DocAction.createPDF</c> returns a path in this port; <c>ResultSet</c> becomes
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> becomes <see cref="StringBuilder"/>; Java's
/// <c>java.util.logging.Level</c> becomes <see cref="LogLevel"/>. Flags are <c>"Y"</c>/<c>"N"</c> strings, so Java
/// <c>Boolean</c>/<c>boolean</c> columns are read and written as flags. <c>java.util.Calendar.add(int, int)</c> is
/// mapped by <c>AddCalendarField</c> (see <c>MWFActivity.PartB.cs</c>) using the Java field constants declared here.
/// Java's <c>getLocalizedMessage()</c> is <see cref="Exception.Message"/>.
/// </para>
/// <para>
/// <b>Missing dependencies and their handling</b> (Java line ranges are from <c>MWFActivity.java</c>):
/// </para>
/// <list type="bullet">
/// <item><description><c>org.compiere.wf.MWFEventAudit</c> itself is not on disk. All event-audit interaction
/// (<c>updateEventAudit</c> Java 311-328, <c>getEventAudit</c> 334-344, the audit updates of <c>forwardTo</c>
/// 1263-1277, the audit creation in the parent constructors 208-209 and <c>getHistoryHTML</c> 1617-1626) is
/// implemented generically against the generated <see cref="X_AD_WF_EventAudit"/> PO with <see cref="Query"/>:
/// <see cref="GetEventAudits"/>, <see cref="CreateEventAudit"/>, <see cref="GetEventAudit"/>,
/// <see cref="UpdateEventAudit"/>. <c>MWFEventAudit.getNodeName()</c> is <c>MWFNode.GetName(true)</c>.</description></item>
/// <item><description><c>MWFProcess.checkActivities(PO)</c> is not ported (see the MWFProcess remarks), so the
/// "inform process" call (Java 279-284) is omitted; <see cref="GetProcess"/> still performs Java's lazy process
/// creation and transaction binding. Result: activity state changes are not propagated to the parent process.</description></item>
/// <item><description><c>ACTION_AppsReport</c> / report generation (Java 897-936) is omitted: <c>ReportEngine</c>,
/// <c>MAttachment</c> and <c>MNote</c>-with-report are not on disk. Such nodes fall through to the invalid-action
/// exception at the end of <c>PerformWork</c>.</description></item>
/// <item><description><c>MMailText</c> is not on disk; <c>sendEMail</c> reads <c>R_MailText</c> directly through
/// <see cref="Adempiere.Core.Domains.Models.X_R_MailText"/> (no <c>@Variable@</c> substitution from the PO).
/// The spin notification queue (<c>DefaultNotifier</c>/<c>QueueLoader</c>) is not on disk, so
/// <c>sendEMail</c>/<c>sendNotification</c> (Java 1424-1607) send through <see cref="EMail"/> instead, and the
/// "Approval aborted" notification block of <c>setUserChoice</c> (Java 1213-1231) is omitted.</description></item>
/// <item><description><c>isPdfAttachment</c>/<c>getPdfAttachment</c> (Java 1655-1671) are omitted: Java delegates to
/// <c>PO.isAttachment(".pdf")</c>/<c>PO.getAttachmentData(".pdf")</c> and the <c>MAttachment</c> port is not on
/// disk, so neither the PDF attachment flag nor its data can be read.</description></item>
/// <item><description>Java's <c>implements Runnable</c> becomes a public <see cref="MWFActivity.Run"/> method (the
/// workflow processor calls it directly, as Java does with <c>Thread</c>).</description></item>
/// <item><description>Java overrides the generated <c>setWFState</c>/<c>setAD_WF_Node_ID</c> setters. Properties in
/// the generated C# class are not virtual, so the overrides become the public methods
/// <see cref="SetWFState"/> and <see cref="SetAD_WF_Node_ID"/> (same convention as the MWFProcess port); the
/// generated property setters bypass the override.</description></item>
/// <item><description>The generated C# <c>Record_ID</c> column is a <c>string?</c> property, so Java's
/// <c>getRecord_ID()</c>/<c>setRecord_ID(int)</c> become <see cref="GetRecord_ID"/> and an integer
/// <c>Set_Value</c>; the event audit row is written with the public
/// <c>Set_ValueOfColumn</c> API because protected setters must not be used on another instance.</description></item>
/// <item><description>The reference-list constants that Java takes from the generated
/// <c>X_AD_WF_Activity</c>/<c>X_AD_WF_EventAudit</c>/<c>X_AD_WF_Node</c> classes are declared here with their Java
/// values (<c>WFSTATE_AD_Reference_ID</c> = 305, <c>EVENTTYPE_*</c> = "PC"/"SC"/"PX",
/// <c>EMAILRECIPIENT_*</c> = "B"/"D"/"R"/"S"/"Z", the <c>Calendar</c> field constants), because the C# generator
/// emits only column constants. The state values themselves come from <see cref="StateEngine"/>.</description></item>
/// </list>
/// </remarks>
public partial class MWFActivity : X_AD_WF_Activity
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MWFActivity));

    /// <summary>AD_Reference_ID of the WFState list (Java <c>WFSTATE_AD_Reference_ID</c>).</summary>
    private const int WFSTATE_AD_Reference_ID = 305;

    /// <summary>Event type: process created (Java <c>X_AD_WF_EventAudit.EVENTTYPE_ProcessCreated</c>).</summary>
    private const string EVENTTYPE_ProcessCreated = "PC";

    /// <summary>Event type: state changed (Java <c>X_AD_WF_EventAudit.EVENTTYPE_StateChanged</c>).</summary>
    private const string EVENTTYPE_StateChanged = "SC";

    /// <summary>Event type: process completed (Java <c>X_AD_WF_EventAudit.EVENTTYPE_ProcessCompleted</c>).</summary>
    private const string EVENTTYPE_ProcessCompleted = "PX";

    /// <summary>E-mail recipient: document owner (Java <c>MWFNode.EMAILRECIPIENT_DocumentOwner</c>).</summary>
    private const string EMAILRECIPIENT_DocumentOwner = "D";

    /// <summary>E-mail recipient: document business partner (Java <c>MWFNode.EMAILRECIPIENT_DocumentBusinessPartner</c>).</summary>
    private const string EMAILRECIPIENT_DocumentBusinessPartner = "B";

    /// <summary>E-mail recipient: workflow responsible (Java <c>MWFNode.EMAILRECIPIENT_WFResponsible</c>).</summary>
    private const string EMAILRECIPIENT_WFResponsible = "R";

    /// <summary>E-mail recipient: supervisor of the document owner (Java <c>MWFNode.EMAILRECIPIENT_SupervisorOfDocumentOwner</c>).</summary>
    private const string EMAILRECIPIENT_SupervisorOfDocumentOwner = "S";

    /// <summary>E-mail recipient: supervisor of the workflow responsible (Java <c>MWFNode.EMAILRECIPIENT_SupervisorOfWFResponsible</c>).</summary>
    private const string EMAILRECIPIENT_SupervisorOfWFResponsible = "Z";

    /// <summary>Java <c>Calendar.YEAR</c>.</summary>
    private const int CALENDAR_Year = 1;

    /// <summary>Java <c>Calendar.MONTH</c>.</summary>
    private const int CALENDAR_Month = 2;

    /// <summary>Java <c>Calendar.DAY_OF_YEAR</c>.</summary>
    private const int CALENDAR_DayOfYear = 6;

    /// <summary>Java <c>Calendar.HOUR</c>.</summary>
    private const int CALENDAR_Hour = 11;

    /// <summary>Java <c>Calendar.MINUTE</c>.</summary>
    private const int CALENDAR_Minute = 12;

    /// <summary>Java <c>Calendar.SECOND</c>.</summary>
    private const int CALENDAR_Second = 13;

    /// <summary>
    /// Get Activities for table/record.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="adTableId">AD_Table_ID</param>
    /// <param name="recordId">Record_ID</param>
    /// <param name="activeOnly">if true only not processed records are returned</param>
    /// <returns>activities</returns>
    public static MWFActivity[] Get(IDictionary<string, object?> ctx, int adTableId, int recordId, bool activeOnly)
    {
        var parameters = new List<object?> { adTableId, recordId };
        var whereClause = new StringBuilder("AD_Table_ID=? AND Record_ID=?");
        if (activeOnly)
        {
            whereClause.Append(" AND Processed<>?");
            //	Java passes Boolean.TRUE; flags are stored as "Y"/"N" in this port.
            parameters.Add("Y");
        }

        var list = new Query(ctx, Table_Name, whereClause.ToString(), null)
            .SetParameters(parameters.ToArray())
            .SetOrderBy(COLUMNNAME_AD_WF_Activity_ID)
            .List<MWFActivity>();

        return [.. list];
    }

    /// <summary>
    /// Get Active Info.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="adTableId">AD_Table_ID</param>
    /// <param name="recordId">Record_ID</param>
    /// <returns>activity summary</returns>
    public static string? GetActiveInfo(IDictionary<string, object?> ctx, int adTableId, int recordId)
    {
        var acts = Get(ctx, adTableId, recordId, true);
        if (acts is null || acts.Length == 0)
        {
            return null;
        }

        //
        var sb = new StringBuilder();
        for (var i = 0; i < acts.Length; i++)
        {
            if (i > 0)
            {
                sb.Append(Env.NL);
            }

            sb.Append(acts[i].ToStringX());
        }

        return sb.ToString();
    }

    /**************************************************************************
     * 	Standard Constructor
     *	@param ctx context
     *	@param adWfActivityId id
     *	@param trxName transaction
     */
    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="adWfActivityId">AD_WF_Activity_ID</param>
    /// <param name="trxName">transaction</param>
    public MWFActivity(IDictionary<string, object?> ctx, int adWfActivityId, string? trxName = null)
        : base(ctx, adWfActivityId, trxName)
    {
        if (adWfActivityId == 0)
        {
            throw new ArgumentException("@WFA.CannotCreate@");
        }

        m_state = new StateEngine(WFState);
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="reader">result set</param>
    /// <param name="trxName">transaction</param>
    public MWFActivity(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        m_state = new StateEngine(WFState);
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="process">process</param>
    /// <param name="adWfNodeId">start node</param>
    public MWFActivity(MWFProcess process, int adWfNodeId)
        : base(process.GetCtx(), 0, process.Get_TrxName())
    {
        Set_ValueNoCheck(COLUMNNAME_AD_WF_Process_ID, process.AD_WF_Process_ID);
        Priority = process.Priority;
        //	Document Link
        AD_Table_ID = process.AD_Table_ID;
        Set_Value(COLUMNNAME_Record_ID, process.GetRecord_ID());
        //	modified by Rob Klein
        Set_ValueNoCheck(COLUMNNAME_AD_Client_ID, process.AD_Client_ID);
        Set_ValueNoCheck(COLUMNNAME_AD_Org_ID, process.AD_Org_ID);
        //	Status
        base.WFState = StateEngine.STATE_NotStarted;
        m_state = new StateEngine(WFState);
        SetProcessed(false);
        //	Set Workflow Node
        AD_Workflow_ID = process.AD_Workflow_ID;
        SetAD_WF_Node_ID(adWfNodeId);
        //	Node Priority & End Duration
        var node = MWFNode.Get(GetCtx(), adWfNodeId);
        var priority = node.Priority;
        if (priority != 0 && priority != Priority)
        {
            Priority = priority;
        }

        var limitMS = node.GetLimitMS();
        if (limitMS != 0)
        {
            EndWaitTime = DateTimeOffset.FromUnixTimeMilliseconds(limitMS + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                .LocalDateTime;
        }

        //	Responsible
        SetResponsible(process);
        _ = Save();
        //
        m_audit = CreateEventAudit(this);
        m_audit.SaveEx();
        //
        m_process = process;
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="process">process</param>
    /// <param name="nextId">start node</param>
    /// <param name="lastPO">PO from the previously executed node</param>
    public MWFActivity(MWFProcess process, int nextId, PO? lastPO)
        : this(process, nextId)
    {
        if (lastPO is not null)
        {
            //	Compare if the last PO is the same type and record needed here, if yes, use it
            if (lastPO.Get_Table_ID() == AD_Table_ID && lastPO.GetID() == GetRecord_ID())
            {
                m_po = lastPO;
            }
        }
    }

    /// <summary>State machine. Java <c>m_state</c>.</summary>
    private StateEngine? m_state;

    /// <summary>Workflow Node. Java <c>m_node</c>.</summary>
    private MWFNode? m_node;

    /// <summary>Audit. Java <c>m_audit</c> (the Java <c>MWFEventAudit</c> is represented by the generated row).</summary>
    private X_AD_WF_EventAudit? m_audit;

    /// <summary>Persistent Object. Java <c>m_po</c>.</summary>
    private PO? m_po;

    /// <summary>Document Status. Java <c>m_docStatus</c>.</summary>
    private string? m_docStatus;

    /// <summary>New Value to save in audit. Java <c>m_newValue</c>.</summary>
    private string? m_newValue;

    /// <summary>Process. Java <c>m_process</c>.</summary>
    private MWFProcess? m_process;

    /**************************************************************************
     * 	Get State
     *	@return state
     */
    /// <summary>Get State.</summary>
    /// <returns>state</returns>
    public StateEngine GetState()
    {
        if (m_state is null)
        {
            m_state = new StateEngine(WFState);
        }

        return m_state;
    }

    /// <summary>
    /// Set Activity State.
    /// It validates the new state and, if valid, creates the event audit.
    /// </summary>
    /// <remarks>
    /// Java also calls <c>MWFProcess.checkActivities(PO)</c> (Java 279-284); that method is not ported (see the type
    /// remarks), so the state change is not propagated to the parent process.
    /// </remarks>
    /// <param name="wfState">new state</param>
    public void SetWFState(string? wfState)
    {
        if (m_state is null)
        {
            m_state = new StateEngine(WFState);
        }

        if (GetState().IsClosed())
        {
            return;
        }

        if (string.Equals(WFState, wfState, StringComparison.Ordinal))
        {
            return;
        }

        //
        if (GetState().IsValidNewState(wfState))
        {
            var oldState = WFState;
            Log.Fine(oldState + "->" + wfState + ", Msg=" + TextMsg);
            base.WFState = wfState;
            m_state = new StateEngine(WFState);
            _ = Save(); //	closed in MWFProcess.checkActivities()
            UpdateEventAudit();

            //	Inform Process
            _ = GetProcess();
            //	MWFProcess.checkActivities(PO) is not ported (Java 284) - see the type remarks.
        }
        else
        {
            var msg = "@WFA.StateIgnored@ - @New@ = "
                      + MRefList.GetListName(GetCtx(), WFSTATE_AD_Reference_ID, wfState) + ", @Current@ = "
                      + MRefList.GetListName(GetCtx(), WFSTATE_AD_Reference_ID, WFState);
            Log.Log(LogLevel.Severe, msg);
            global::Compiere.Util.Trace.PrintStack();
            SetTextMsg(msg);
            _ = Save();
            // TODO: teo_sarca: throw exception ? please analyze the call hierarchy first
        }
    }

    /// <summary>Is Activity closed.</summary>
    /// <returns>true if closed</returns>
    public bool IsClosed() => GetState().IsClosed();

    /**************************************************************************
     * 	Update Event Audit
     */
    /// <summary>Update Event Audit.</summary>
    private void UpdateEventAudit()
    {
        var audit = GetEventAudit();
        audit.TextMsg = TextMsg;
        audit.WFState = WFState;
        if (m_newValue is not null)
        {
            audit.NewValue = m_newValue;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (GetState().IsClosed())
        {
            audit.EventType = EVENTTYPE_ProcessCompleted;
            var created = audit.Created is DateTime createdDate
                ? new DateTimeOffset(createdDate).ToUnixTimeMilliseconds()
                : now;
            audit.ElapsedTimeMS = now - created;
        }
        else
        {
            audit.EventType = EVENTTYPE_StateChanged;
        }

        audit.SaveEx();
    }

    /// <summary>Get/Create Event Audit.</summary>
    /// <returns>event audit row</returns>
    public X_AD_WF_EventAudit GetEventAudit()
    {
        if (m_audit is not null)
        {
            return m_audit;
        }

        var events = GetEventAudits(GetCtx(), AD_WF_Process_ID, AD_WF_Node_ID, Get_TrxName());
        m_audit = events.Count == 0 ? CreateEventAudit(this) : events[^1]; //	last event
        return m_audit;
    }

    /// <summary>
    /// Get Event Audit rows for a process (and optionally a node).
    /// </summary>
    /// <remarks>Java <c>MWFEventAudit.get(Properties, int, int, String)</c> (MWFEventAudit 67-85).</remarks>
    /// <param name="ctx">context</param>
    /// <param name="adWfProcessId">process</param>
    /// <param name="adWfNodeId">optional node</param>
    /// <param name="trxName">transaction</param>
    /// <returns>event audits ordered by ID</returns>
    private static List<X_AD_WF_EventAudit> GetEventAudits(IDictionary<string, object?> ctx, int adWfProcessId,
        int adWfNodeId, string? trxName)
    {
        var parameters = new List<object?> { adWfProcessId };
        var whereClause = new StringBuilder("AD_WF_Process_ID=?");
        if (adWfNodeId > 0)
        {
            whereClause.Append(" AND AD_WF_Node_ID=?");
            parameters.Add(adWfNodeId);
        }

        return new Query(ctx, X_AD_WF_EventAudit.Table_Name, whereClause.ToString(), trxName)
            .SetParameters(parameters.ToArray())
            .SetOrderBy(X_AD_WF_EventAudit.COLUMNNAME_AD_WF_EventAudit_ID)
            .List<X_AD_WF_EventAudit>();
    }

    /// <summary>
    /// Create an event audit for an activity.
    /// </summary>
    /// <remarks>
    /// Java <c>MWFEventAudit(MWFActivity)</c> (MWFEventAudit 138-166), which is not on disk; implemented generically
    /// against the generated <see cref="X_AD_WF_EventAudit"/> row. Java's <c>String.valueOf</c> of a null attribute
    /// value yields "null", this port stores an empty string.
    /// </remarks>
    /// <param name="activity">activity</param>
    /// <returns>new (unsaved) event audit</returns>
    private static X_AD_WF_EventAudit CreateEventAudit(MWFActivity activity)
    {
        var audit = new X_AD_WF_EventAudit(activity.GetCtx(), 0, activity.Get_TrxName())
        {
            AD_WF_Process_ID = activity.AD_WF_Process_ID,
            AD_WF_Node_ID = activity.AD_WF_Node_ID,
            AD_Table_ID = activity.AD_Table_ID,
            AD_WF_Responsible_ID = activity.AD_WF_Responsible_ID,
            AD_User_ID = activity.AD_User_ID,
            WFState = activity.WFState,
            EventType = EVENTTYPE_ProcessCreated,
            ElapsedTimeMS = 0m,
        };
        //	Public API: the protected setters may only be used on this instance.
        audit.Set_ValueOfColumn(X_AD_WF_EventAudit.COLUMNNAME_Record_ID, activity.GetRecord_ID());
        //
        var node = activity.GetNode();
        if (node.GetID() != 0)
        {
            var action = node.Action;
            if (MWFNode.ACTION_SetVariable == action || MWFNode.ACTION_UserChoice == action)
            {
                audit.AttributeName = node.GetAttributeName();
                audit.OldValue = activity.GetAttributeValue()?.ToString() ?? "";
                if (MWFNode.ACTION_SetVariable == action)
                {
                    audit.NewValue = node.AttributeValue;
                }
            }
        }

        return audit;
    }

    /**************************************************************************
     * 	Get Persistent Object in Transaction
     * 	@param trx transaction
     *	@return po
     */
    /// <summary>Get Persistent Object in Transaction.</summary>
    /// <param name="trx">transaction</param>
    /// <returns>po</returns>
    public PO? GetPO(Trx? trx)
    {
        if (m_po is not null)
        {
            if (trx is not null)
            {
                m_po.Set_TrxName(trx.TrxName);
            }

            return m_po;
        }

        var table = MTable.Get(GetCtx(), AD_Table_ID);
        m_po = trx is not null
            ? table?.GetPO(GetRecord_ID(), trx.TrxName)
            : table?.GetPO(GetRecord_ID(), null);
        return m_po;
    }

    /// <summary>Get Persistent Object.</summary>
    /// <returns>po</returns>
    public PO? GetPO() => GetPO(GetTrx());

    /// <summary>Get PO AD_Client_ID.</summary>
    /// <returns>client of PO</returns>
    public int GetPO_AD_Client_ID()
    {
        if (m_po is null)
        {
            GetPO(GetTrx());
        }

        return m_po?.GetAD_Client_ID() ?? 0;
    }

    /// <summary>Get Attribute Value (based on Node) of PO.</summary>
    /// <returns>Attribute Value or null</returns>
    public object? GetAttributeValue()
    {
        var node = GetNode();
        var adColumnId = node.AD_Column_ID;
        if (adColumnId == 0)
        {
            return null;
        }

        var po = GetPO();
        if (po is null || po.GetID() == 0)
        {
            return null;
        }

        return po.Get_ValueOfColumn(adColumnId);
    }

    /// <summary>Is SO Trx.</summary>
    /// <returns>SO Trx or, of not found, true</returns>
    public bool IsSOTrx()
    {
        var po = GetPO();
        if (po is null || po.GetID() == 0)
        {
            return true;
        }

        //	Is there a Column?
        var index = po.GetColumnIndex("IsSOTrx");
        if (index < 0)
        {
            return po.Get_TableName()?.StartsWith("M_", StringComparison.Ordinal) != true;
        }

        //	we have a column
        try
        {
            return po.Get_Value(index) switch
            {
                bool isSoTrx => isSoTrx,
                string flag => "Y".Equals(flag),
                _ => true,
            };
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
        }

        return true;
    }

    /**************************************************************************
     * 	Set AD_WF_Node_ID.
     * 	(Re)Set to Not Started
     *	@param adWfNodeId now node
     */
    /// <summary>Set AD_WF_Node_ID and (re)set to Not Started.</summary>
    /// <remarks>Java override of the generated setter; see the type remarks.</remarks>
    /// <param name="adWfNodeId">now node</param>
    public void SetAD_WF_Node_ID(int adWfNodeId)
    {
        if (adWfNodeId == 0)
        {
            throw new ArgumentException("@WFA.NodeNoDefined@");
        }

        base.AD_WF_Node_ID = adWfNodeId;
        //
        if (!StateEngine.STATE_NotStarted.Equals(WFState))
        {
            base.WFState = StateEngine.STATE_NotStarted;
            m_state = new StateEngine(WFState);
        }

        if (IsProcessed())
        {
            SetProcessed(false);
        }
    }

    /// <summary>Get WF Node.</summary>
    /// <returns>node</returns>
    public MWFNode GetNode()
    {
        if (m_node is null)
        {
            m_node = MWFNode.Get(GetCtx(), AD_WF_Node_ID);
        }

        return m_node;
    }

    /// <summary>Get WF Node Name.</summary>
    /// <returns>translated node name</returns>
    public string? GetNodeName() => GetNode().GetName(true);

    /// <summary>Get Node Description.</summary>
    /// <returns>translated node description</returns>
    public string? GetNodeDescription() => GetNode().GetDescription(true);

    /// <summary>Get Node Help.</summary>
    /// <returns>translated node help</returns>
    public string? GetNodeHelp() => GetNode().GetHelp(true);

    /// <summary>Is this an user Approval step?</summary>
    /// <returns>true if User Approval</returns>
    public bool IsUserApproval() => GetNode().IsUserApproval();

    /// <summary>Is this a Manual user step?</summary>
    /// <returns>true if Window/Form/..</returns>
    public bool IsUserManual() => GetNode().IsUserManual();

    /// <summary>Is this a user choice step?</summary>
    /// <returns>true if User Choice</returns>
    public bool IsUserChoice() => GetNode().IsUserChoice();

    /// <summary>Set Text Msg (add to existing).</summary>
    /// <param name="textMsg">text message</param>
    public void SetTextMsg(string? textMsg)
    {
        if (global::Compiere.Util.Util.IsEmpty(textMsg))
        {
            return;
        }

        var oldText = TextMsg;
        textMsg = Msg.ParseTranslation(GetCtx(), textMsg);
        if (global::Compiere.Util.Util.IsEmpty(oldText))
        {
            base.TextMsg = textMsg;
        }
        else if (textMsg is not null && textMsg.Length > 0)
        {
            base.TextMsg = oldText + Env.NL + " - " + textMsg;
        }
    }

    /// <summary>Add to Text Msg.</summary>
    /// <param name="obj">some object</param>
    public void AddTextMsg(object? obj)
    {
        if (obj is null)
        {
            return;
        }

        //
        var textMsg = new StringBuilder();
        if (obj is Exception ex)
        {
            if (!global::Compiere.Util.Util.IsEmpty(ex.Message, true))
            {
                textMsg.Append(ex.ToString());
            }
            else if (ex is NullReferenceException)
            {
                textMsg.Append(ex.GetType().FullName);
            }

            Exception? cause = ex;
            while (cause is not null)
            {
                var stackTrace = new System.Diagnostics.StackTrace(cause, true).GetFrames() ?? [];
                for (var i = 0; i < stackTrace.Length; i++)
                {
                    var frame = stackTrace[i];
                    var className = frame.GetMethod()?.DeclaringType?.FullName ?? "";
                    if (i == 0 || className.StartsWith("Compiere", StringComparison.Ordinal)
                        || className.StartsWith("Adempiere", StringComparison.Ordinal))
                    {
                        textMsg.Append(" (").Append(i).Append("): ")
                            .Append(frame)
                            .Append(Env.NL);
                    }
                }

                cause = cause.InnerException;
            }
        }
        else
        {
            textMsg.Append(obj.ToString());
        }

        //
        var oldText = TextMsg;
        if (global::Compiere.Util.Util.IsEmpty(oldText))
        {
            base.TextMsg = global::Compiere.Util.Util.TrimSize(textMsg.ToString(), 1000);
        }
        else if (textMsg.Length > 0)
        {
            base.TextMsg = global::Compiere.Util.Util.TrimSize(oldText + Env.NL + " - " + textMsg, 1000);
        }
    }

    /// <summary>Get WF State text.</summary>
    /// <returns>state text</returns>
    public string GetWFStateText()
        => MRefList.GetListName(GetCtx(), WFSTATE_AD_Reference_ID, WFState);

    /// <summary>Set Responsible and User from Process / Node.</summary>
    /// <param name="process">process</param>
    private void SetResponsible(MWFProcess process)
    {
        //	Responsible
        var adWfResponsibleId = GetNode().AD_WF_Responsible_ID;
        if (adWfResponsibleId == 0) //	not defined on Node Level
        {
            adWfResponsibleId = process.AD_WF_Responsible_ID;
        }

        AD_WF_Responsible_ID = adWfResponsibleId;
        var resp = GetResponsible();

        //	User - Directly responsible
        var adUserId = resp.AD_User_ID;
        //	Invoker - get Sales Rep or last updater of document
        if (adUserId == 0 && resp.IsInvoker())
        {
            adUserId = process.AD_User_ID;
        }

        //
        AD_User_ID = adUserId;
    }

    /// <summary>Get Responsible.</summary>
    /// <returns>responsible</returns>
    public MWFResponsible GetResponsible()
        => MWFResponsible.Get(GetCtx(), AD_WF_Responsible_ID)!;

    /// <summary>Is Invoker (no user &amp; no role).</summary>
    /// <returns>true if invoker</returns>
    public bool IsInvoker() => GetResponsible().IsInvoker();

    /// <summary>
    /// Get Approval User.
    /// If the returned user is the same, the document is approved.
    /// </summary>
    /// <param name="adUserId">starting User</param>
    /// <param name="cCurrencyId">currency</param>
    /// <param name="amount">amount</param>
    /// <param name="adOrgId">document organization</param>
    /// <param name="ownDocument">the document is owned by AD_User_ID</param>
    /// <returns>AD_User_ID - if -1 no Approver</returns>
    public int GetApprovalUser(int adUserId, int cCurrencyId, decimal? amount, int adOrgId, bool ownDocument)
    {
        //	Nothing to approve
        if (amount is null || amount.GetValueOrDefault() == 0m)
        {
            return adUserId;
        }

        var amountValue = amount.GetValueOrDefault();
        //	Starting user
        var user = MUser.Get(GetCtx(), adUserId);
        Log.Info("For User=" + user + ", Amt=" + amountValue + ", Own=" + ownDocument);

        MUser? oldUser = null;
        while (user is not null)
        {
            if (user.Equals(oldUser))
            {
                Log.Info("Loop - " + user.Name);
                return -1;
            }

            oldUser = user;
            Log.Fine("User=" + user.Name);
            //	Get Roles of User
            var roles = user.GetRoles(adOrgId);
            foreach (var role in roles)
            {
                if (ownDocument && role.IsCanApproveOwnDoc != "Y")
                {
                    continue; //	find a role with allows them to approve own
                }

                var roleAmtApproval = role.AmtApproval;
                if (roleAmtApproval is null || roleAmtApproval.GetValueOrDefault() == 0m)
                {
                    continue;
                }

                var roleAmt = roleAmtApproval.GetValueOrDefault();
                if (cCurrencyId != role.C_Currency_ID
                    && role.C_Currency_ID != 0) //	No currency = amt only
                {
                    var converted = MConversionRate.Convert(GetCtx(), //	today & default rate
                        roleAmt, role.C_Currency_ID,
                        cCurrencyId, GetAD_Client_ID(), adOrgId);
                    if (converted is null || converted.GetValueOrDefault() == 0m)
                    {
                        continue;
                    }

                    roleAmt = converted.GetValueOrDefault();
                }

                var approved = amountValue <= roleAmt;
                Log.Fine("Approved=" + approved
                         + " - User=" + user.Name + ", Role=" + role.Name
                         + ", ApprovalAmt=" + roleAmt);
                if (approved)
                {
                    return user.AD_User_ID;
                }
            }

            //	**** Find next User
            //	Get Supervisor
            if (user.Supervisor_ID != 0)
            {
                user = MUser.Get(GetCtx(), user.Supervisor_ID);
                Log.Fine("Supervisor: " + user.Name);
            }
            else
            {
                Log.Fine("No Supervisor");
                var org = MOrg.Get(GetCtx(), adOrgId);
                var orgInfo = org.GetInfo();
                //	Get Org Supervisor
                if (orgInfo is not null && orgInfo.Supervisor_ID != 0)
                {
                    user = MUser.Get(GetCtx(), orgInfo.Supervisor_ID);
                    Log.Fine("Org=" + org.Name + ",Supervisor: " + user.Name);
                }
                else
                {
                    Log.Fine("No Org Supervisor");
                    //	Get Parent Org Supervisor
                    if (orgInfo is not null && orgInfo.Parent_Org_ID != 0)
                    {
                        org = MOrg.Get(GetCtx(), orgInfo.Parent_Org_ID);
                        var parentInfo = org.GetInfo();
                        if (parentInfo is not null && parentInfo.Supervisor_ID != 0)
                        {
                            user = MUser.Get(GetCtx(), parentInfo.Supervisor_ID);
                            Log.Fine("Parent Org Supervisor: " + user.Name);
                        }
                    }
                }
            } //	No Supervisor
            //ownDocument should always be false for the next user
            ownDocument = false;
        } //	while there is a user to approve

        Log.Fine("No user found");
        return -1;
    }

    /// <summary>
    /// The process of this activity, created (and bound to the transaction) on first use.
    /// </summary>
    /// <remarks>
    /// Replaces Java's inline creation in <c>setWFState</c> (Java 279-283). Java skips the whole block when
    /// <c>m_process</c> is already set; <c>setWorkflowProcessTransaction</c> requires a transaction, so it is only
    /// bound when one exists (Java would throw a NullPointerException on a null transaction).
    /// </remarks>
    /// <returns>process</returns>
    private MWFProcess GetProcess()
    {
        if (m_process is null)
        {
            m_process = new MWFProcess(GetCtx(), AD_WF_Process_ID, Get_TrxName());
            var trx = GetTrx();
            if (trx is not null)
            {
                m_process.SetWorkflowProcessTransaction(trx);
            }
        }

        return m_process;
    }

    /// <summary>
    /// The transaction of this activity (Java's <c>Trx.get(get_TrxName(), false)</c>).
    /// </summary>
    /// <returns>transaction, or null when there is none</returns>
    private Trx? GetTrx()
    {
        var trxName = Get_TrxName();
        return string.IsNullOrWhiteSpace(trxName) ? null : Trx.Get(trxName, createNew: false);
    }

    /// <summary>
    /// The record ID of the document this activity operates on (Java's <c>getRecord_ID()</c>).
    /// </summary>
    /// <remarks>The generated C# <c>Record_ID</c> property is a <c>string?</c> column; the value is an integer id.</remarks>
    /// <returns>record ID, or 0</returns>
    public int GetRecord_ID() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Record_ID));

    /// <summary>Whether the activity is processed (Java's <c>isProcessed()</c>).</summary>
    /// <returns>true when Processed = "Y"</returns>
    private bool IsProcessed() => "Y".Equals(Processed);

    /// <summary>Sets the processed flag (Java's generated <c>setProcessed(boolean)</c>).</summary>
    /// <param name="processed">processed</param>
    private void SetProcessed(bool processed) => Set_ValueNoCheck(COLUMNNAME_Processed, processed ? "Y" : "N");
}

/// <summary>
/// Workflow Activity Model - execution, user choice, parameters, e-mail, history and text representations.
/// Part B of the port of <c>org.compiere.wf.MWFActivity</c> (Java 749-1757); see <c>MWFActivity.cs</c> for the type
/// remarks and for the list of omissions/substitutions that apply to the whole class.
/// </summary>
public partial class MWFActivity
{
    /// <summary>
    /// Execute Work.
    /// Called from <c>MWFProcess.startNext</c>; feedback to the process happens through
    /// <see cref="SetWFState"/>.
    /// </summary>
    /// <remarks>
    /// Java's <c>run()</c> (it implements <c>Runnable</c>). The Java <c>Savepoint</c> becomes a savepoint name because
    /// the C# <see cref="Trx"/> API identifies savepoints by name; the catch block follows Java line for line (Java
    /// turns the rollback failure into an <see cref="AdempiereException"/>).
    /// </remarks>
    public void Run()
    {
        Log.Info("Node=" + GetNode());
        m_newValue = null;
        var transaction = GetProcess().GetWorkflowProcessTransaction();
        //	Declare save point
        string? savepoint = null;
        try
        {
            savepoint = transaction.SetSavepoint();
            if (!GetState().IsValidAction(StateEngine.ACTION_Start))
            {
                SetTextMsg("@WFA.State@ = "
                           + MRefList.GetListName(GetCtx(), WFSTATE_AD_Reference_ID, WFState)
                           + " - @WFCannotStart@");
                AddTextMsg(new Exception(""));
                SetWFState(StateEngine.STATE_Terminated);
                return;
            }

            //
            SetWFState(StateEngine.STATE_Running);
            if (GetNode().GetID() == 0)
            {
                SetTextMsg("@AD_WF_Node_ID@ @NotFound@ - @AD_WF_Node_ID@: " + AD_WF_Node_ID);
                SetWFState(StateEngine.STATE_Aborted);
                return;
            }

            //	Do Work
            /****	Trx Start	****/
            var done = PerformWork(transaction);
            if (savepoint is not null)
            {
                transaction.ReleaseSavepoint(savepoint);
            }

            /****	Trx End		****/
            SetWFState(done ? StateEngine.STATE_Completed : StateEngine.STATE_Suspended);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, "" + GetNode(), e);
            /****	Trx Rollback	****/
            try
            {
                if (savepoint is not null)
                {
                    _ = transaction.Rollback(savepoint, throwException: true);
                }
            }
            catch (Exception sqlException)
            {
                throw new AdempiereException(sqlException.Message);
            }

            if (e.InnerException is not null)
            {
                Log.Log(LogLevel.Warning, "Cause", e.InnerException);
            }

            var processMsg = e.Message;
            SetTextMsg(processMsg);
            AddTextMsg(e);
            SetWFState(StateEngine.STATE_Terminated); //	unlocks
            //	Set Document Status
            var po = m_po;
            if (po is DocAction docAction && m_docStatus is not null)
            {
                _ = po.Load(transaction.TrxName);
                docAction.SetDocStatus(m_docStatus);
                po.SaveEx();
            }
        }
    }

    /// <summary>
    /// Perform Work.
    /// Set Text Msg.
    /// </summary>
    /// <remarks>
    /// The <c>ACTION_AppsReport</c> branch (Java 897-936) is omitted - see the type remarks; such nodes fall through
    /// to the invalid-action exception. The node field is read through <see cref="GetNode"/> so that the lazy load is
    /// explicit (Java relies on the caller having initialised it).
    /// </remarks>
    /// <param name="trx">transaction</param>
    /// <returns>true if completed, false otherwise</returns>
    /// <exception cref="Exception">if error</exception>
    private bool PerformWork(Trx trx)
    {
        var node = GetNode();
        Log.Info(node + " [" + trx.TrxName + "]");
        m_docStatus = null;
        if (node.Priority != 0) //	overwrite priority if defined
        {
            Priority = node.Priority;
        }

        var action = node.Action;

        /******	Sleep (Start/End)			******/
        if (MWFNode.ACTION_WaitSleep == action)
        {
            Log.Fine("Sleep:WaitTime=" + node.WaitTime);
            if (node.WaitingTime == 0)
            {
                return true; //	done
            }

            var cal = DateTime.Now;
            cal = AddCalendarField(cal, node.GetDurationCalendarField(), node.WaitTime);
            EndWaitTime = cal;
            return false; //	not done
        }

        /******	Document Action				******/
        else if (MWFNode.ACTION_DocumentAction == action)
        {
            Log.Fine("DocumentAction=" + node.DocAction);
            var po = GetPO(trx);
            var table = MTable.Get(GetCtx(), AD_Table_ID);
            if (po is null)
            {
                throw new Exception("@WFA.PO@ @NotFound@ - @AD_Table_ID@ = "
                                    + (table is not null ? table.GetTableName() : AD_Table_ID.ToString())
                                    + ", @Record_ID@ = " + GetRecord_ID());
            }

            var success = false;
            string? processMsg = null;
            DocAction? doc = null;
            if (po is DocAction docAction)
            {
                doc = docAction;
                //
                try
                {
                    success = docAction.ProcessIt(node.DocAction ?? ""); //	** Do the work
                    SetTextMsg(docAction.GetSummary());
                    processMsg = docAction.GetProcessMsg();
                    // Bug 1904717 - Invoice reversing has incorrect doc status
                    // Just prepare and complete return a doc status to take into account
                    // the rest of methods return boolean, so doc status must not be taken into account when not successful
                    if (DocAction.ACTION_Prepare.Equals(node.DocAction)
                        || DocAction.ACTION_Complete.Equals(node.DocAction)
                        || success)
                    {
                        m_docStatus = docAction.GetDocStatus();
                    }
                }
                catch (Exception e)
                {
                    m_process?.SetProcessMsg(e.Message);
                    throw;
                }

                m_process?.SetProcessMsg(processMsg);
            }
            else
            {
                throw new InvalidOperationException("@WFA.PO@ @WFA.NotHaveDocAction@ - "
                                                    + po.GetType().FullName
                                                    + " - @AD_Table_ID@ = "
                                                    + (table is not null ? table.GetTableName() : AD_Table_ID.ToString())
                                                    + ", @Record_ID@ = " + GetRecord_ID());
            }

            //
            po.SaveEx();
            if (!success)
            {
                if (global::Compiere.Util.Util.IsEmpty(processMsg))
                {
                    processMsg = "@WFA.PerformWork@ @Error@ - " + node.ToStringX();
                    if (doc is not null) //	problem: status will be rolled back
                    {
                        processMsg += " - @DocStatus@ " + MRefList.GetListName(GetCtx(),
                            DocAction.DOCSTATUS_AD_REFERENCE_ID, doc.GetDocStatus());
                    }
                }

                throw new Exception(processMsg);
            }

            return success;
        } //	DocumentAction

        /******	Process						******/
        else if (MWFNode.ACTION_AppsProcess == action)
        {
            Log.Fine("Process:AD_Process_ID=" + node.AD_Process_ID);
            //	Process
            var process = MProcess.Get(GetCtx(), node.AD_Process_ID);
            var pInstance = new MPInstance(process, GetRecord_ID());
            FillParameter(pInstance, trx);
            //
            var pi = new ProcessInfo(node.GetName(true), node.AD_Process_ID, AD_Table_ID, GetRecord_ID());
            pi.SetAD_User_ID(AD_User_ID);
            pi.SetAD_Client_ID(AD_Client_ID);
            pi.SetAD_PInstance_ID(pInstance.AD_PInstance_ID);
            return process.ProcessItWithoutTrxClose(pi, trx);
        }

        /******	EMail						******/
        else if (MWFNode.ACTION_EMail == action)
        {
            Log.Fine("EMail:EMailRecipient=" + node.EMailRecipient);
            var po = GetPO(trx);
            var table = MTable.Get(GetCtx(), AD_Table_ID);
            if (po is null)
            {
                throw new Exception("@WFA.PO@ @NotFound@ - @AD_Table_ID@ = "
                                    + (table is not null ? table.GetTableName() : AD_Table_ID.ToString())
                                    + ", @Record_ID@ = " + GetRecord_ID());
            }

            //	Send EMail
            SendEMail();
            return true; //	done
        } //	EMail

        /******	Set Variable				******/
        else if (MWFNode.ACTION_SetVariable == action)
        {
            var value = node.AttributeValue;
            Log.Fine("SetVariable:AD_Column_ID=" + node.AD_Column_ID + " to " + value);
            var column = node.GetColumn();
            var displayType = column?.GetAD_Reference_ID() ?? 0;
            return SetVariable(value, displayType, null, trx);
        } //	SetVariable

        /******	TODO Start WF Instance		******/
        else if (MWFNode.ACTION_SubWorkflow == action)
        {
            Log.Warning("Workflow:AD_Workflow_ID=" + node.AD_Workflow_ID);
            Log.Warning("Start WF Instance is not implemented yet");
        }

        /******	User Choice					******/
        else if (MWFNode.ACTION_UserChoice == action)
        {
            Log.Fine("UserChoice:AD_Column_ID=" + node.AD_Column_ID);
            //	Approval
            var po = GetPO(trx);
            if (node.IsUserApproval() && po is DocAction doc)
            {
                var autoApproval = false;
                //	Approval Hierarchy
                if (IsInvoker())
                {
                    //	Set Approver
                    var startUserId = Env.GetAD_User_ID(GetCtx());
                    if (startUserId == 0)
                    {
                        startUserId = doc.GetDoc_User_ID();
                    }

                    var nextUserId = GetApprovalUser(startUserId,
                        doc.GetC_Currency_ID(), doc.GetApprovalAmt(),
                        doc.GetAD_Org_ID(),
                        startUserId == doc.GetDoc_User_ID()); //	own doc
                    //	same user = approved
                    autoApproval = startUserId == nextUserId;
                    if (!autoApproval)
                    {
                        AD_User_ID = nextUserId;
                    }
                }
                else //	fixed Approver
                {
                    var resp = GetResponsible();
                    // MZ Goodwill
                    // [ 1742751 ] Workflow: User Choice is not working
                    if (resp.IsHuman())
                    {
                        autoApproval = resp.AD_User_ID == Env.GetAD_User_ID(GetCtx());
                        if (!autoApproval && resp.AD_User_ID != 0)
                        {
                            AD_User_ID = resp.AD_User_ID;
                        }
                    }
                    else if (resp.IsRole())
                    {
                        var urs = MUserRoles.GetOfRole(GetCtx(), resp.AD_Role_ID);
                        foreach (var userRole in urs)
                        {
                            if (userRole.AD_User_ID == Env.GetAD_User_ID(GetCtx()))
                            {
                                autoApproval = true;
                                break;
                            }
                        }
                    }
                    else if (resp.IsOrganization())
                    {
                        throw new AdempiereException("@WPA.OrganizationResponsible@ " + resp);
                    }
                    else
                    {
                        throw new AdempiereException("@NotSupported@ " + resp);
                    }
                    // end MZ
                }

                if (autoApproval
                    && doc.ProcessIt(DocAction.ACTION_Approve)
                    && doc.Save())
                {
                    return true; //	done
                }
            } //	approval

            return false; //	wait for user
        }

        /******	User Form					******/
        else if (MWFNode.ACTION_UserForm == action)
        {
            Log.Fine("Form:AD_Form_ID=" + node.AD_Form_ID);
            return false;
        }
        else if (MWFNode.ACTION_SmartBrowse == action)
        {
            Log.Fine("Form:AD_Browse_ID=" + node.AD_Browse_ID);
            return false;
        }

        /******	User Window					******/
        else if (MWFNode.ACTION_UserWindow == action)
        {
            Log.Fine("Window:AD_Window_ID=" + node.AD_Window_ID);
            return false;
        }

        //
        throw new ArgumentException("@WFA.InvalidAction@" + action);
    }

    /// <summary>
    /// Adds a Java <c>Calendar</c> field amount to a date.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>Calendar.add(int, int)</c> (Java 837-839): the Java field constants are mapped to the
    /// corresponding <see cref="DateTime"/> arithmetic; unknown fields behave like <c>Calendar.MINUTE</c>, which is
    /// also <c>MWorkflow.getDurationCalendarField()</c>'s fallback.
    /// </remarks>
    /// <param name="date">base date</param>
    /// <param name="calendarField">Java <c>Calendar</c> field</param>
    /// <param name="amount">amount to add</param>
    /// <returns>new date</returns>
    private static DateTime AddCalendarField(DateTime date, int calendarField, int amount) => calendarField switch
    {
        CALENDAR_Year => date.AddYears(amount),
        CALENDAR_Month => date.AddMonths(amount),
        CALENDAR_DayOfYear => date.AddDays(amount),
        CALENDAR_Hour => date.AddHours(amount),
        CALENDAR_Minute => date.AddMinutes(amount),
        CALENDAR_Second => date.AddSeconds(amount),
        _ => date.AddMinutes(amount),
    };

    /// <summary>
    /// Set Variable.
    /// </summary>
    /// <remarks>
    /// Java <c>PO.set_ValueOfColumn(int, Object)</c> takes the AD_Column_ID; the C# <see cref="PO"/> API takes the
    /// column name, so the column is resolved through <see cref="MColumn"/>. Java stores a <c>Boolean</c> for YesNo
    /// columns, this port stores the <c>"Y"</c>/<c>"N"</c> flag.
    /// </remarks>
    /// <param name="value">new Value</param>
    /// <param name="displayType">display type</param>
    /// <param name="textMsg">optional Message</param>
    /// <param name="trx">transaction</param>
    /// <returns>true if set</returns>
    /// <exception cref="Exception">if error</exception>
    private bool SetVariable(string? value, int displayType, string? textMsg, Trx? trx)
    {
        m_newValue = null;
        var po = GetPO(trx);
        var table = MTable.Get(GetCtx(), AD_Table_ID);
        if (po is null)
        {
            throw new Exception("@WFA.PO@ @NotFound@ - @AD_Table_ID@ = "
                                + (table is not null ? table.GetTableName() : AD_Table_ID.ToString())
                                + ", @Record_ID@ = " + GetRecord_ID());
        }

        //	Set Value
        object? dbValue;
        if (value is null)
        {
            dbValue = null;
        }
        else if (displayType == DisplayType.YesNo)
        {
            dbValue = "Y".Equals(value) ? "Y" : "N";
        }
        else if (DisplayType.IsNumeric(displayType))
        {
            dbValue = decimal.Parse(value, CultureInfo.InvariantCulture);
        }
        else if (DisplayType.IsID(displayType)) // Fix[3409739]DocValueWorkflow_cannot_set_var_ID_Column
        {
            dbValue = int.Parse(value, CultureInfo.InvariantCulture);
        }
        else
        {
            dbValue = value;
        }

        var node = GetNode();
        var adColumnId = node.AD_Column_ID;
        po.Set_ValueOfColumn(node.GetColumn()?.GetColumnName(), dbValue);
        po.SaveEx();
        if (dbValue is not null && !dbValue.Equals(po.Get_ValueOfColumn(adColumnId)))
        {
            throw new Exception("@WFA.PO@ @WFA.NotUpdated@ - @AD_Table_ID@: "
                                + (table is not null ? table.GetTableName() : AD_Table_ID.ToString())
                                + ", @Record_ID@ = " + GetRecord_ID()
                                + " - @WFA.Should@ = " + value + ", @Is@ = " + po.Get_ValueOfColumn(adColumnId));
        }

        //	Info
        var msg = "@" + node.GetAttributeName() + "@" + "=" + value;
        if (!string.IsNullOrEmpty(textMsg))
        {
            msg += " - " + textMsg;
        }

        SetTextMsg(msg);
        m_newValue = value;
        return true;
    }

    /// <summary>
    /// Set User Choice.
    /// </summary>
    /// <remarks>
    /// The "Approval aborted" notification block (Java 1213-1231) is omitted because the spin notification queue
    /// (<c>DefaultNotifier</c>/<c>QueueLoader</c>) is not on disk; all state handling is ported.
    /// </remarks>
    /// <param name="adUserId">user</param>
    /// <param name="value">new Value</param>
    /// <param name="displayType">display type</param>
    /// <param name="textMsg">optional Message</param>
    /// <returns>true if set</returns>
    /// <exception cref="Exception">if error</exception>
    public bool SetUserChoice(int adUserId, string? value, int displayType, string? textMsg)
    {
        //	Check if user approves own document when a role is reponsible
        /*
         * 2007-06-08, matthiasO.
         * The following sequence makes sure that only users in roles which
         * have the 'Approve own document flag' set can set the user choice
         * of 'Y' (approve) or 'N' (reject).
         * IMHO this is against the meaning of 'Approve own document': Why
         * should a user who is faced with the task of approving documents
         * generally be required to have the ability to approve his OWN
         * documents? If the document to approve really IS his own document
         * this will be respected when trying to find an approval user in
         * the call to getApprovalUser(...) below.
        */
        SetWFState(StateEngine.STATE_Running);
        AD_User_ID = adUserId;
        var trx = GetTrx();
        var ok = SetVariable(value, displayType, textMsg, trx);
        if (!ok)
        {
            return false;
        }

        var newState = StateEngine.STATE_Completed;
        //	Approval
        var po = GetPO(trx);
        if (GetNode().IsUserApproval() && po is DocAction doc)
        {
            try
            {
                //	Not approved
                if (!"Y".Equals(value))
                {
                    newState = StateEngine.STATE_Aborted;
                    if (!doc.ProcessIt(DocAction.ACTION_Reject))
                    {
                        SetTextMsg("@WFA.CannotReject@ @DocStatus@: " + doc.GetDocStatus());
                    }
                }
                else
                {
                    if (IsInvoker())
                    {
                        var startUserId = Env.GetAD_User_ID(GetCtx());
                        if (startUserId == 0)
                        {
                            startUserId = doc.GetDoc_User_ID();
                        }

                        var nextUserId = GetApprovalUser(startUserId,
                            doc.GetC_Currency_ID(), doc.GetApprovalAmt(),
                            doc.GetAD_Org_ID(),
                            startUserId == doc.GetDoc_User_ID()); //	own doc
                        //	No Approver
                        if (nextUserId <= 0)
                        {
                            newState = StateEngine.STATE_Aborted;
                            SetTextMsg("@WFA.CannotApprove@ - @WFA.NoApprover@");
                            _ = doc.ProcessIt(DocAction.ACTION_Reject);
                        }
                        else if (startUserId != nextUserId)
                        {
                            ForwardTo(nextUserId, "@WFA.NextApprover@");
                            newState = StateEngine.STATE_Suspended;
                        }
                        else //	Approve
                        {
                            if (!doc.ProcessIt(DocAction.ACTION_Approve))
                            {
                                newState = StateEngine.STATE_Aborted;
                                SetTextMsg("@WFA.CannotApprove@ - @DocStatus@: " + MRefList.GetListName(GetCtx(),
                                    DocAction.DOCSTATUS_AD_REFERENCE_ID, doc.GetDocStatus()));
                            }
                        }
                    }
                    //	No Invoker - Approve
                    else if (!doc.ProcessIt(DocAction.ACTION_Approve))
                    {
                        newState = StateEngine.STATE_Aborted;
                        SetTextMsg("@WFA.CannotApprove@ - @DocStatus@: " + MRefList.GetListName(GetCtx(),
                            DocAction.DOCSTATUS_AD_REFERENCE_ID, doc.GetDocStatus()));
                    }
                }

                doc.SaveEx();
            }
            catch (Exception e)
            {
                newState = StateEngine.STATE_Terminated;
                SetTextMsg("@WFA.UserChoice@: " + e);
                AddTextMsg(e);
                Log.Log(LogLevel.Warning, "", e);
            }

            //	Send Approval Notification - omitted, the spin notification queue is not ported (Java 1213-1231)
        }

        SetWFState(newState);
        return ok;
    }

    /// <summary>
    /// Forward To.
    /// </summary>
    /// <param name="adUserId">user</param>
    /// <param name="textMsg">text message</param>
    /// <returns>true if forwarded</returns>
    public bool ForwardTo(int adUserId, string? textMsg)
    {
        if (adUserId == AD_User_ID)
        {
            Log.Log(LogLevel.Warning, "Same User - AD_User_ID=" + adUserId);
            return false;
        }

        //
        var oldUser = MUser.Get(GetCtx(), AD_User_ID);
        var user = MUser.Get(GetCtx(), adUserId);
        if (user is null || user.GetID() == 0)
        {
            Log.Log(LogLevel.Warning, "Does not exist - AD_User_ID=" + adUserId);
            return false;
        }

        //	Update
        AD_User_ID = user.AD_User_ID;
        SetTextMsg(textMsg);
        _ = Save();
        //	Close up Old Event
        var audit = GetEventAudit();
        audit.AD_User_ID = oldUser.AD_User_ID;
        audit.TextMsg = TextMsg;
        audit.AttributeName = "AD_User_ID";
        audit.OldValue = oldUser.Name + "(" + oldUser.AD_User_ID + ")";
        audit.NewValue = user.Name + "(" + user.AD_User_ID + ")";
        //
        audit.WFState = WFState;
        audit.EventType = EVENTTYPE_StateChanged;
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var created = audit.Created is DateTime createdDate
            ? new DateTimeOffset(createdDate).ToUnixTimeMilliseconds()
            : now;
        audit.ElapsedTimeMS = now - created;
        audit.SaveEx();
        //	Create new one
        m_audit = CreateEventAudit(this);
        m_audit.SaveEx();
        return true;
    }

    /// <summary>
    /// Set User Confirmation.
    /// </summary>
    /// <param name="adUserId">user</param>
    /// <param name="textMsg">optional message</param>
    public void SetUserConfirmation(int adUserId, string? textMsg)
    {
        Log.Fine(textMsg ?? "");
        SetWFState(StateEngine.STATE_Running);
        AD_User_ID = adUserId;
        if (textMsg is not null)
        {
            SetTextMsg(textMsg);
        }

        SetWFState(StateEngine.STATE_Completed);
    }

    /// <summary>
    /// Fill Parameter.
    /// </summary>
    /// <remarks>
    /// Java sets <c>P_Number</c>/<c>P_Date</c>/<c>P_String</c> through the generated setters; the C# generated
    /// properties are used directly (the <c>MPInstancePara.SetP_Number</c> helper only takes <c>int</c>).
    /// </remarks>
    /// <param name="pInstance">process instance</param>
    /// <param name="trx">transaction</param>
    private void FillParameter(MPInstance pInstance, Trx? trx)
    {
        var po = GetPO(trx);
        //
        var nParams = GetNode().GetParameters();
        var iParams = pInstance.GetParameters();
        for (var pi = 0; pi < iParams.Length; pi++)
        {
            var iPara = iParams[pi];
            for (var np = 0; np < nParams.Length; np++)
            {
                var nPara = nParams[np];
                if (!string.Equals(iPara.ParameterName, nPara.GetAttributeName(), StringComparison.Ordinal))
                {
                    continue;
                }

                var variableName = nPara.AttributeValue;
                Log.Fine(nPara.GetAttributeName()
                         + " = " + variableName);
                //	Value - Constant/Variable
                object? value = variableName;
                if (string.IsNullOrEmpty(variableName))
                {
                    value = null;
                }
                else if (variableName.IndexOf('@') != -1 && po is not null) //	we have a variable
                {
                    //	Strip
                    var index = variableName.IndexOf('@');
                    var columnName = variableName[(index + 1)..];
                    index = columnName.IndexOf('@');
                    if (index == -1)
                    {
                        Log.Warning(nPara.GetAttributeName()
                                    + " - cannot evaluate=" + variableName);
                        break;
                    }

                    columnName = columnName[..index];
                    index = po.GetColumnIndex(columnName);
                    if (index != -1)
                    {
                        value = po.Get_Value(index);
                    }
                    else //	not a column
                    {
                        //	try Env
                        var env = Env.GetContext(GetCtx(), columnName);
                        if (env.Length == 0)
                        {
                            Log.Warning(nPara.GetAttributeName()
                                        + " - not column nor environment =" + columnName
                                        + "(" + variableName + ")");
                            break;
                        }

                        value = env;
                    }
                } //	@variable@

                //	No Value
                if (value is null)
                {
                    if (nPara.IsMandatory())
                    {
                        Log.Warning(nPara.GetAttributeName() + " - empty - mandatory!");
                    }
                    else
                    {
                        Log.Fine(nPara.GetAttributeName() + " - empty");
                    }

                    break;
                }

                //	Convert to Type
                try
                {
                    var displayType = nPara.GetDisplayType();
                    if (DisplayType.IsNumeric(displayType) || DisplayType.IsID(displayType))
                    {
                        var bd = value switch
                        {
                            decimal amount => amount,
                            int intValue => new decimal(intValue),
                            _ => decimal.Parse(value.ToString() ?? "", CultureInfo.InvariantCulture),
                        };
                        iPara.P_Number = bd;
                        Log.Fine(nPara.GetAttributeName()
                                 + " = " + variableName + " (=" + bd + "=)");
                    }
                    else if (DisplayType.IsDate(displayType))
                    {
                        var ts = value switch
                        {
                            DateTime dateValue => dateValue,
                            _ => DateTime.Parse(value.ToString() ?? "", CultureInfo.InvariantCulture),
                        };
                        iPara.P_Date = ts;
                        Log.Fine(nPara.GetAttributeName()
                                 + " = " + variableName + " (=" + ts + "=)");
                    }
                    else
                    {
                        iPara.P_String = value.ToString();
                        Log.Fine(nPara.GetAttributeName()
                                 + " = " + variableName + " (=" + value + "=) " + value.GetType().FullName);
                    }

                    if (!iPara.Save())
                    {
                        Log.Warning("Not Saved - " + nPara.GetAttributeName());
                    }
                }
                catch (Exception e)
                {
                    Log.Warning(nPara.GetAttributeName()
                                + " = " + variableName + " (" + value
                                + ") " + value.GetType().FullName
                                + " - " + e.Message);
                }

                break;
            } //	node parameter loop
        } //	instance parameter loop
    }

    /*********************************
     * 	Send EMail
     */
    /// <summary>
    /// Send EMail.
    /// </summary>
    /// <remarks>
    /// Substitutions (see the type remarks): <c>MMailText</c> is not on disk, so <c>R_MailText</c> is read directly
    /// and no <c>@Variable@</c> replacement of PO values is performed; the Java notification queue calls are replaced
    /// by <see cref="SendNotification"/> (which uses <see cref="EMail"/>); Java's <c>java.io.File</c> PDF argument is
    /// the path returned by <c>DocAction.createPDF()</c> in this port.
    /// </remarks>
    private void SendEMail()
    {
        var node = GetNode();
        int userId;
        string? documentInfo;
        string? documentSummary;
        string? pdf = null;
        //	Validate
        if (m_po is DocAction doc)
        {
            userId = doc.GetDoc_User_ID();
            documentInfo = doc.GetDocumentInfo();
            documentSummary = doc.GetSummary();
            pdf = doc.CreatePDF();
        }
        else
        {
            var po = m_po;
            userId = po is null ? 0 : po.Get_ValueAsInt(po.GetColumnIndex("CreatedBy"));
            documentInfo = node.Description;
            documentSummary = GetNodeHelp();
        }

        //	Change values
        if (global::Compiere.Util.Util.IsEmpty(documentInfo))
        {
            documentInfo = "";
        }

        if (global::Compiere.Util.Util.IsEmpty(documentSummary))
        {
            documentSummary = "";
        }

        //	MMailText is not ported: read R_MailText directly (no PO variable replacement).
        var mailText = node.R_MailText_ID == 0
            ? null
            : new X_R_MailText(GetCtx(), node.R_MailText_ID, Get_TrxName());
        //
        var subject = documentInfo + ": " + (mailText?.MailHeader ?? "");
        var message = (mailText?.MailText ?? "")
                      + Env.NL + "-----" + Env.NL + documentInfo
                      + Env.NL + documentSummary;
        //	Explicit EMail
        SendNotification(0, node.EMail, subject, message, pdf);
        //	Recipient Type
        var recipient = node.EMailRecipient;
        //	email to document user
        if (string.IsNullOrEmpty(recipient))
        {
            SendNotification(userId, null, subject, message, pdf);
        }
        else if (recipient == EMAILRECIPIENT_DocumentBusinessPartner)
        {
            var po = m_po;
            var index = po?.GetColumnIndex("AD_User_ID") ?? -1;
            if (index > 0)
            {
                var userValue = po!.Get_Value(index);
                if (userValue is int adUserId)
                {
                    if (adUserId != 0)
                    {
                        SendNotification(adUserId, null, subject, message, pdf);
                    }
                    else
                    {
                        Log.Fine("No User in Document");
                    }
                }
                else
                {
                    Log.Fine("Empty User in Document");
                }
            }
            else
            {
                Log.Fine("No User Field in Document");
            }
        }
        else if (recipient == EMAILRECIPIENT_DocumentOwner)
        {
            SendNotification(userId, null, subject, message, pdf);
        }
        else if (recipient == EMAILRECIPIENT_SupervisorOfDocumentOwner && userId > 0)
        {
            var documentUser = new MUser(GetCtx(), userId, Get_TrxName());
            if (documentUser.Supervisor_ID > 0)
            {
                SendNotification(documentUser.Supervisor_ID, null, subject, message, pdf);
            }
        }
        else if (recipient == EMAILRECIPIENT_WFResponsible)
        {
            var resp = GetResponsible();
            if (resp.IsInvoker())
            {
                SendNotification(userId, null, subject, message, pdf);
            }
            else if (resp.IsHuman())
            {
                SendNotification(resp.AD_User_ID, null, subject, message, pdf);
            }
            else if (resp.IsRole())
            {
                var role = resp.GetRole();
                if (role is not null)
                {
                    var users = MUser.GetWithRole(role);
                    foreach (var user in users)
                    {
                        SendNotification(user.AD_User_ID, null, subject, message, pdf);
                    }
                }
            }
            else if (resp.IsOrganization())
            {
                var orgId = m_po?.GetAD_Org_ID() ?? 0;
                var org = MOrgInfo.Get(GetCtx(), orgId, Get_TrxName());
                if (org is null || org.Supervisor_ID == 0)
                {
                    Log.Fine("No Supervisor for AD_Org_ID=" + orgId);
                }
                else
                {
                    SendNotification(org.Supervisor_ID, null, subject, message, pdf);
                }
            }
        }
        else if (recipient == EMAILRECIPIENT_SupervisorOfWFResponsible)
        {
            var resp = GetResponsible();
            if (resp.IsInvoker())
            {
                var documentUser = new MUser(GetCtx(), userId, Get_TrxName());
                if (documentUser.Supervisor_ID > 0)
                {
                    SendNotification(documentUser.Supervisor_ID, null, subject, message, pdf);
                }
            }
            else if (resp.IsHuman())
            {
                var documentUser = new MUser(GetCtx(), resp.AD_User_ID, Get_TrxName());
                if (documentUser.Supervisor_ID > 0)
                {
                    SendNotification(documentUser.Supervisor_ID, null, subject, message, pdf);
                }
            }
            else if (resp.IsRole())
            {
                var role = resp.GetRole();
                if (role is not null)
                {
                    var users = MUser.GetWithRole(role);
                    foreach (var user in users)
                    {
                        if (user.Supervisor_ID > 0)
                        {
                            SendNotification(user.Supervisor_ID, null, subject, message, pdf);
                        }
                    }
                }
            }
            else if (resp.IsOrganization())
            {
                var orgId = m_po?.GetAD_Org_ID() ?? 0;
                var org = MOrgInfo.Get(GetCtx(), orgId, Get_TrxName());
                if (org is null || org.Supervisor_ID == 0)
                {
                    Log.Fine("No Supervisor for AD_Org_ID=" + orgId);
                }
                else
                {
                    var user = new MUser(GetCtx(), org.Supervisor_ID, Get_TrxName());
                    if (user.Supervisor_ID > 0)
                    {
                        SendNotification(user.Supervisor_ID, null, subject, message, pdf);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Send actual EMail.
    /// </summary>
    /// <remarks>
    /// Substitution for the Java notification queue: Java wraps the call in <c>Trx.run</c> and hands the message to
    /// the spin <c>DefaultNotifier</c>, which is not on disk. This port resolves the recipient e-mail addresses and
    /// sends the message through <see cref="EMail"/> (the replacement documented for <c>javax.mail</c>); the PDF
    /// attachment is added when the file path exists.
    /// </remarks>
    /// <param name="userId">user</param>
    /// <param name="email">email string</param>
    /// <param name="subject">subject</param>
    /// <param name="message">message</param>
    /// <param name="pdf">pdf attachment path</param>
    private void SendNotification(int userId, string? email, string? subject, string? message, string? pdf)
    {
        var addresses = new List<string>();
        if (userId != 0)
        {
            var user = MUser.Get(GetCtx(), userId);
            var userMail = user.EMail;
            if (!string.IsNullOrEmpty(userMail))
            {
                addresses.Add(userMail);
            }
        }
        else if (!string.IsNullOrEmpty(email))
        {
            //	Just one / Multiple EMail
            foreach (var address in email.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                addresses.Add(address);
            }
        }

        if (addresses.Count == 0)
        {
            return;
        }

        var client = MClient.Get(GetCtx());
        var mail = new EMail(client, 0, client.RequestEMail, string.Join(";", addresses), subject, message, false);
        if (!string.IsNullOrEmpty(pdf) && File.Exists(pdf))
        {
            mail.AddAttachment(new FileInfo(pdf));
        }

        var result = mail.Send();
        if (!EMail.SENT_OK.Equals(result))
        {
            Log.Warning("EMail not sent: " + result);
        }
    }

    /**************************************************************************
     * 	Get Process Activity (Event) History
     *	@return history
     */
    /// <summary>
    /// Get Process Activity (Event) History.
    /// </summary>
    /// <remarks>
    /// Java uses <c>MWFEventAudit.get(ctx, AD_WF_Process_ID, trxName)</c> and <c>event.getNodeName()</c>; both are
    /// provided by <see cref="GetEventAudits"/> and <c>MWFNode.GetName(true)</c> (see the type remarks).
    /// </remarks>
    /// <returns>history</returns>
    public string GetHistoryHTML()
    {
        var format = DisplayType.GetDateFormat(DisplayType.DateTime);
        var sb = new StringBuilder();
        foreach (var eventAudit in GetEventAudits(GetCtx(), AD_WF_Process_ID, 0, Get_TrxName()))
        {
            sb.Append("<p>");
            if (eventAudit.Created is DateTime created)
            {
                sb.Append(format.Format(created));
            }

            sb.Append(' ')
                .Append(GetHTMLpart("b", GetEventAuditNodeName(eventAudit)))
                .Append(": ")
                .Append(GetHTMLpart(null, eventAudit.Description))
                .Append(GetHTMLpart("i", eventAudit.TextMsg));
            sb.Append("</p>");
        }

        //
        return sb.ToString();
    }

    /// <summary>Node name of an event audit row (Java <c>MWFEventAudit.getNodeName</c>).</summary>
    /// <param name="audit">event audit</param>
    /// <returns>translated node name, or "?"</returns>
    private string? GetEventAuditNodeName(X_AD_WF_EventAudit audit)
    {
        var node = MWFNode.Get(GetCtx(), audit.AD_WF_Node_ID);
        if (node.GetID() == 0)
        {
            return "?";
        }

        return node.GetName(true);
    }

    /// <summary>
    /// Get HTML part.
    /// </summary>
    /// <param name="tag">HTML tag</param>
    /// <param name="content">content</param>
    /// <returns>&lt;tag&gt;content&lt;/tag&gt;</returns>
    private StringBuilder GetHTMLpart(string? tag, string? content)
    {
        var sb = new StringBuilder();
        if (string.IsNullOrEmpty(content))
        {
            return sb;
        }

        if (!string.IsNullOrEmpty(tag))
        {
            sb.Append("<").Append(tag).Append(">");
        }

        sb.Append(content);
        if (!string.IsNullOrEmpty(tag))
        {
            sb.Append("</").Append(tag).Append(">");
        }

        return sb;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MWFActivity[");
        sb.Append(GetID()).Append(",Node=");
        if (m_node is null)
        {
            sb.Append(AD_WF_Node_ID);
        }
        else
        {
            sb.Append(m_node.Name);
        }

        sb.Append(",State=").Append(WFState)
            .Append(",AD_User_ID=").Append(AD_User_ID)
            .Append(",").Append(Created)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>
    /// User String Representation.
    /// Suspended: Approve it (Joe).
    /// </summary>
    /// <returns>info</returns>
    public string ToStringX()
    {
        var sb = new StringBuilder();
        sb.Append(GetWFStateText())
            .Append(": ").Append(GetNode().Name);
        if (AD_User_ID > 0)
        {
            var user = MUser.Get(GetCtx(), AD_User_ID);
            sb.Append(" (").Append(user.Name).Append(")");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Get Document Summary.
    /// </summary>
    /// <remarks>
    /// Java uses <c>MBPartner.get(ctx, C_BPartner_ID)</c>; <c>MBPartner</c> is not on disk, so the business partner
    /// name is read generically through <see cref="MTable"/> and the generated <see cref="X_C_BPartner"/> row.
    /// </remarks>
    /// <returns>PO Summary</returns>
    public string? GetSummary()
    {
        var po = GetPO();
        if (po is null)
        {
            return null;
        }

        var sb = new StringBuilder();
        var keyColumns = po.Get_KeyColumns();
        if (keyColumns is not null && keyColumns.Length > 0)
        {
            sb.Append(Msg.GetElement(GetCtx(), keyColumns[0])).Append(" ");
        }

        var index = po.GetColumnIndex("DocumentNo");
        if (index != -1)
        {
            sb.Append(po.Get_Value(index)).Append(": ");
        }

        index = po.GetColumnIndex("SalesRep_ID");
        int? salesRep = null;
        if (index != -1)
        {
            if (po.Get_Value(index) is int salesRepId)
            {
                salesRep = salesRepId;
            }
        }
        else
        {
            index = po.GetColumnIndex("AD_User_ID");
            if (index != -1 && po.Get_Value(index) is int userId)
            {
                salesRep = userId;
            }
        }

        if (salesRep is int sr)
        {
            var user = MUser.Get(GetCtx(), sr);
            sb.Append(user.Name).Append(" ");
        }

        //
        index = po.GetColumnIndex("C_BPartner_ID");
        if (index != -1)
        {
            if (po.Get_Value(index) is int cBPartnerId)
            {
                var partner = MTable.Get(GetCtx(), X_C_BPartner.Table_ID)?.GetPO(cBPartnerId, Get_TrxName());
                if (partner is not null)
                {
                    sb.Append(partner.Get_ValueAsString("Name")).Append(" ");
                }
            }
        }

        return sb.ToString();
    }
}
