using System.Data.Common;
using System.Diagnostics;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model.Wf;

/// <summary>
/// Workflow Process.
/// Port of <c>org.compiere.wf.MWFProcess</c> (647 lines).
/// </summary>
/// <remarks>
/// <para>
/// Partial port. <c>MWFActivity</c> (<c>org.compiere.wf.MWFActivity</c>, 1,757 lines) is not ported and is left for a
/// later batch, so the members that create, query, advance or close activities have no typed activity model to compile
/// against and are omitted. Omitted members, with their Java line ranges:
/// </para>
/// <list type="bullet">
/// <item><description><c>getActivities(boolean requery, boolean onlyActive)</c> (Java 149-168) - returns
/// <c>MWFActivity[]</c>. Generic <c>AD_WF_Activity</c> rows could be loaded through <c>Query</c>, but every consumer
/// listed below needs activity behaviour (state, run, node), not just column values.</description></item>
/// <item><description><c>checkActivities(PO lastPO)</c> (Java 236-306) - walks the activities and starts the next one;
/// <c>startNext</c> is the blocking dependency.</description></item>
/// <item><description><c>startNext(MWFActivity last, MWFActivity[] activities, PO lastPO)</c> (Java 315-352) - needs
/// <c>MWFNode.JOINELEMENT_AND</c>/<c>MWFNode.SPLITELEMENT_XOR</c>, <c>MWFNodeNext.IsValidFor</c> and
/// <c>new MWFActivity(process, nextNodeId, lastPO)</c> plus <c>activity.Run()</c>.</description></item>
/// <item><description><c>perform(Trx documentTransaction, String action)</c> (Java 434-449) and
/// <c>startWork(Trx documentTransaction)</c> (Java 455-487) - the <c>Start</c> action creates and runs the first
/// <c>MWFActivity</c>.</description></item>
/// <item><description>The force-close loop over the active activities inside <c>setWFState</c> (Java 209-222) - the
/// rest of <c>setWFState</c>, including saving the new process state, is ported.</description></item>
/// <item><description><c>getWorkflow()</c> (Java 416-427) and the <c>m_wf</c>/<c>m_activities</c> fields (Java 132-135)
/// - only used by the deferred members above.</description></item>
/// </list>
/// <para>
/// Assumptions: <c>MWorkflow</c> is ported to this same namespace and is referenced here only through its generated
/// <c>X_AD_Workflow</c> members (<c>ValidFrom</c>, <c>ValidTo</c>, <c>AD_Workflow_ID</c>, <c>Priority</c>,
/// <c>AD_Table_ID</c>, <c>AD_WF_Responsible_ID</c>) plus <c>GetCtx()</c>/<c>Get_TrxName()</c>; <c>MWFNode</c> and
/// <c>MWFNodeNext</c> are not referenced because only the deferred activity members need them. Java's generated
/// <c>X_AD_WF_Process.WFSTATE_*</c> constants are represented by <c>StateEngine.STATE_*</c>, because the generated C#
/// <c>X_AD_WF_Process</c> carries no list constants. Java's <c>getRecord_ID()</c> returns <c>int</c> while the generated
/// C# <c>Record_ID</c> property is declared as <c>string?</c>, so <see cref="GetRecord_ID"/> reads the column as an
/// integer. <c>MTable.Get</c> is nullable in the port, so the places where Java dereferences the table without a check
/// throw <see cref="InvalidOperationException"/> when the table is missing.
/// </para>
/// <para>
/// Integration note: Java <c>MWorkflow.start(ProcessInfo)</c> (707-773) calls the deferred
/// <c>getActivities</c>/<c>startWork</c>, so the parallel <c>MWorkflow</c> port must defer <c>start</c>/<c>startWait</c>
/// with the same MWFActivity batch; <c>WFProcessManage</c> only needs the load constructor and <c>unlockDocument</c>,
/// which are available.
/// </para>
/// </remarks>
public class MWFProcess : X_AD_WF_Process
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MWFProcess));

    /// <summary>State machine. Java <c>m_state</c>.</summary>
    private StateEngine? m_state;

    /// <summary>Process info. Java <c>processInfo</c>.</summary>
    private ProcessInfo? processInfo;

    /// <summary>Persistent object. Java <c>m_po</c>.</summary>
    private PO? m_po;

    /// <summary>Message from activity. Java <c>m_processMsg</c>.</summary>
    private string? m_processMsg;

    /// <summary>Document transaction. Java <c>workflowProcessTransaction</c>.</summary>
    private Trx? workflowProcessTransaction;

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="adWfProcessId">process</param>
    /// <param name="trxName">transaction</param>
    public MWFProcess(IDictionary<string, object?> ctx, int adWfProcessId, string? trxName = null)
        : base(ctx, adWfProcessId, trxName)
    {
        if (adWfProcessId == 0)
        {
            throw new ArgumentException("Cannot create new WF Process directly");
        }

        m_state = new StateEngine(WFState);
    }

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="reader">result set</param>
    /// <param name="trxName">transaction</param>
    public MWFProcess(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        m_state = new StateEngine(WFState);
    }

    /// <summary>
    /// New constructor.
    /// </summary>
    /// <remarks>Deprecated in Java; kept for compatibility and delegating to the transaction-aware overload.</remarks>
    /// <param name="wf">workflow</param>
    /// <param name="pi">Process Info (Record_ID)</param>
    public MWFProcess(MWorkflow wf, ProcessInfo pi)
        : this(wf, pi, wf.Get_TrxName())
    {
    }

    /// <summary>
    /// New constructor.
    /// </summary>
    /// <param name="wf">workflow</param>
    /// <param name="pi">Process Info (Record_ID)</param>
    /// <param name="trxName">transaction</param>
    public MWFProcess(MWorkflow wf, ProcessInfo pi, string? trxName)
        : base(wf.GetCtx(), 0, trxName)
    {
        if (!TimeUtil.IsValid(wf.ValidFrom, wf.ValidTo))
        {
            throw new InvalidOperationException("Workflow not valid");
        }

        processInfo = pi;
        AD_Workflow_ID = wf.AD_Workflow_ID;
        Priority = wf.Priority;
        base.WFState = StateEngine.STATE_NotStarted;

        //	Document
        AD_Table_ID = wf.AD_Table_ID;
        Set_Value("Record_ID", pi.GetRecord_ID());
        //	Responsible/User
        if (wf.AD_WF_Responsible_ID == 0)
        {
            SetAD_WF_Responsible_ID();
        }
        else
        {
            AD_WF_Responsible_ID = wf.AD_WF_Responsible_ID;
        }

        m_state = new StateEngine(WFState);
        SetProcessed(false);
    }

    /// <summary>
    /// Get State.
    /// </summary>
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
    /// Get Action Options.
    /// </summary>
    /// <returns>array of valid actions</returns>
    public string[] GetActionOptions() => GetState().GetActionOptions();

    /// <summary>
    /// Set Process State and update Actions.
    /// </summary>
    /// <remarks>
    /// Java also force-closes all active activities when the new state is closed (Java 209-222); that loop is deferred
    /// with <c>MWFActivity</c>. The state validation, persistence and processed flag are ported.
    /// </remarks>
    /// <param name="wfState">WFState</param>
    public void SetWFState(string? wfState)
    {
        if (m_state is null)
        {
            m_state = new StateEngine(WFState);
        }

        if (m_state.IsClosed())
        {
            return;
        }

        if (string.Equals(WFState, wfState, StringComparison.Ordinal))
        {
            return;
        }

        //
        if (m_state.IsValidNewState(wfState))
        {
            Log.Fine(wfState ?? "");
            base.WFState = wfState;
            m_state = new StateEngine(WFState);
            if (m_state.IsClosed())
            {
                SetProcessed(true);
            }

            Save();
            //	Force close to all Activities - deferred with MWFActivity (Java 209-222)
        }
        else
        {
            Log.Log(LogLevel.Severe, "Ignored Invalid Transformation - New=" + wfState
                + ", Current=" + WFState);
        }
    }

    /// <summary>
    /// Set Workflow Responsible.
    /// Searches for a Invoker.
    /// </summary>
    public void SetAD_WF_Responsible_ID()
    {
        var adWfResponsibleId = DB.GetSQLValueEx(null,
            MRole.GetDefault(GetCtx(), false).AddAccessSQL(
                "SELECT AD_WF_Responsible_ID FROM AD_WF_Responsible "
                + "WHERE ResponsibleType='H' AND COALESCE(AD_User_ID,0)=0 "
                + "ORDER BY AD_Client_ID DESC",
                "AD_WF_Responsible", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO));
        AD_WF_Responsible_ID = adWfResponsibleId;
    }

    /// <summary>
    /// Set User from
    /// - (1) Responsible
    /// - (2) Document Sales Rep
    /// - (3) Document UpdatedBy
    /// - (4) Process invoker
    /// </summary>
    /// <param name="userId">process invoker</param>
    private void SetUser_ID(int? userId)
    {
        //	Responsible
        var resp = MWFResponsible.Get(GetCtx(), AD_WF_Responsible_ID);
        //	(1) User - Directly responsible
        var adUserId = resp?.AD_User_ID ?? 0;

        //	Invoker - get Sales Rep or last updater of Document
        if (adUserId == 0 && resp?.IsInvoker() == true)
        {
            //	(2) Doc Owner
            if (m_po is DocAction docAction)
            {
                adUserId = docAction.GetDoc_User_ID();
            }

            //	(2) Sales Rep
            if (adUserId == 0 && m_po is not null && m_po.GetColumnIndex("SalesRep_ID") != -1)
            {
                var salesRep = m_po.Get_Value("SalesRep_ID");
                if (salesRep is int salesRepId)
                {
                    adUserId = salesRepId;
                }
            }

            //	(3) UpdatedBy
            if (adUserId == 0 && m_po is not null)
            {
                adUserId = m_po.Get_ValueAsInt(m_po.GetColumnIndex("UpdatedBy"));
            }
        }

        //	(4) Process Owner
        if (adUserId == 0)
        {
            adUserId = userId ?? 0;
        }

        //	Fallback
        if (adUserId == 0)
        {
            adUserId = Env.GetAD_User_ID(GetCtx());
        }

        //
        AD_User_ID = adUserId;
    }

    /// <summary>
    /// Get Persistent Object.
    /// </summary>
    /// <returns>po</returns>
    public PO? GetPO()
    {
        if (m_po is not null)
        {
            return m_po;
        }

        if (GetRecord_ID() == 0)
        {
            return null;
        }

        var table = MTable.Get(GetCtx(), AD_Table_ID)
            ?? throw new InvalidOperationException("Table not found - AD_Table_ID=" + AD_Table_ID);
        m_po = table.GetPO(GetRecord_ID(), GetWorkflowProcessTransaction().TrxName);
        return m_po;
    }

    /// <summary>
    /// Set Text Msg (add to existing).
    /// </summary>
    /// <param name="po">base object</param>
    public void SetTextMsg(PO? po)
    {
        if (po is DocAction docAction)
        {
            SetTextMsg(docAction.GetSummary());
        }
    }

    /// <summary>
    /// Set Text Msg (add to existing).
    /// </summary>
    /// <param name="textMsg">msg</param>
    public void SetTextMsg(string? textMsg)
    {
        var oldText = TextMsg;
        if (global::Compiere.Util.Util.IsEmpty(oldText))
        {
            base.TextMsg = textMsg;
        }
        else if (!global::Compiere.Util.Util.IsEmpty(textMsg))
        {
            base.TextMsg = oldText + "\n - " + textMsg;
        }
    }

    /// <summary>
    /// Add to Text Msg.
    /// </summary>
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
                var stackTrace = new StackTrace(cause, true).GetFrames();
                for (var i = 0; i < stackTrace.Length; i++)
                {
                    var frame = stackTrace[i];
                    var className = frame.GetMethod()?.DeclaringType?.FullName ?? "";
                    if (i == 0 || className.StartsWith("Compiere", StringComparison.Ordinal)
                        || className.StartsWith("Adempiere", StringComparison.Ordinal))
                    {
                        textMsg.Append(" (").Append(i).Append("): ")
                            .Append(frame)
                            .Append("\n");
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
            base.TextMsg = global::Compiere.Util.Util.TrimSize(oldText + "\n - " + textMsg, 1000);
        }
    }

    /// <summary>
    /// Set Runtime (Error) Message.
    /// </summary>
    /// <param name="msg">message</param>
    public void SetProcessMsg(string? msg)
    {
        m_processMsg = msg;
        if (!global::Compiere.Util.Util.IsEmpty(msg))
        {
            SetTextMsg(msg);
        }
    }

    /// <summary>
    /// Get Runtime (Error) Message.
    /// </summary>
    /// <returns>msg</returns>
    public string? GetProcessMsg() => m_processMsg;

    /// <summary>
    /// Sets the transaction used to read the document and clears/validates the process when the document is missing.
    /// </summary>
    /// <param name="trx">transaction</param>
    public void SetWorkflowProcessTransaction(Trx trx)
    {
        workflowProcessTransaction = trx;
        var po = GetPO();
        if (po is null)
        {
            SetTextMsg("No PO with ID=" + GetRecord_ID());
            AddTextMsg(new Exception(""));
            base.WFState = StateEngine.STATE_Terminated;
        }
        else
        {
            SetTextMsg(po);
        }

        var info = GetProcessInfo();
        if (info is not null)
        {
            SetUser_ID(info.GetAD_User_ID());
        }
    }

    /// <summary>
    /// The transaction used to read the document.
    /// </summary>
    /// <returns>transaction</returns>
    public Trx GetWorkflowProcessTransaction()
    {
        if (workflowProcessTransaction is null)
        {
            throw new AdempiereException(" @Transaction@ @AD_Workflow_ID@ @NotFound@");
        }

        return workflowProcessTransaction;
    }

    /// <summary>
    /// The process info used to create this process.
    /// </summary>
    /// <returns>process info</returns>
    public ProcessInfo? GetProcessInfo() => processInfo;

    /// <summary>
    /// Lock Document the entity data based on field processing set on for this document.
    /// </summary>
    public void LockDocument()
    {
        var domain = MTable.Get(GetCtx(), AD_Table_ID)
            ?? throw new InvalidOperationException("Table not found - AD_Table_ID=" + AD_Table_ID);
        var update = "UPDATE " + domain.GetTableName() + " SET Processing='Y' WHERE (Processing='N' OR Processing IS NULL) AND " + domain.GetKeyColumns()[0] + "=?";
        DB.ExecuteUpdateEx(update, new object?[] { GetRecord_ID() }, null);
    }

    /// <summary>
    /// Unlock Document the entity data based on field processing set off for this document.
    /// </summary>
    public void UnlockDocument()
    {
        var domain = MTable.Get(GetCtx(), AD_Table_ID)
            ?? throw new InvalidOperationException("Table not found - AD_Table_ID=" + AD_Table_ID);
        var update = "UPDATE " + domain.GetTableName() + " SET Processing='N' WHERE " + domain.GetKeyColumns()[0] + "=?";
        DB.ExecuteUpdateEx(update, new object?[] { GetRecord_ID() }, null);
    }

    /// <summary>
    /// The record ID of the document this process operates on (Java's <c>getRecord_ID()</c>).
    /// </summary>
    /// <remarks>The generated C# <c>Record_ID</c> property is a <c>string?</c> column; the value is an integer id.</remarks>
    /// <returns>record ID, or 0</returns>
    public int GetRecord_ID() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Record_ID));

    /// <summary>
    /// Sets the processed flag (Java's generated <c>setProcessed(boolean)</c>).
    /// </summary>
    /// <param name="processed">processed</param>
    private void SetProcessed(bool processed) => Set_ValueNoCheck(COLUMNNAME_Processed, processed ? "Y" : "N");
}
