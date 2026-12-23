#nullable enable

using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Wf;

/// <summary>
/// WorkFlow Model.
/// Port of <c>org.compiere.wf.MWorkflow</c> (Java: 1,031 lines).
/// </summary>
/// <remarks>
/// <para>Java-to-C# substitutions used by this file:</para>
/// <list type="bullet">
/// <item><description><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/> (nullable values).</description></item>
/// <item><description><c>ResultSet</c> → <see cref="DbDataReader"/>; a <c>PreparedStatement</c> with bound parameters →
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c>/<c>SqlStatement</c> (the port binds positional <c>?</c>
/// parameters).</description></item>
/// <item><description><c>ArrayList</c> → <see cref="List{T}"/>; <c>BigDecimal</c> → <see cref="decimal"/>;
/// <c>Timestamp</c> → <see cref="DateTime"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</description></item>
/// <item><description><c>Env.ZERO</c> → <c>0m</c> (the port's <c>Env</c> declares no <c>ZERO</c>).</description></item>
/// <item><description>The generated <see cref="X_AD_Workflow"/> emits only <c>COLUMNNAME_*</c> constants, not the
/// Java reference-list constants, so the <c>ACCESSLEVEL_*</c>, <c>DURATIONUNIT_*</c>, <c>ENTITYTYPE_*</c>,
/// <c>PUBLISHSTATUS_*</c> and <c>WORKFLOWTYPE_*</c> values used by this class are declared here with the Java
/// values.</description></item>
/// <item><description><c>java.util.Calendar</c> field constants are returned as their Java numeric values
/// (<c>YEAR = 1</c>, <c>MONTH = 2</c>, <c>DAY_OF_YEAR = 6</c>, <c>HOUR = 11</c>, <c>MINUTE = 12</c>,
/// <c>SECOND = 13</c>) because .NET has no equivalent calendar-field enumeration and callers switch on these
/// integers.</description></item>
/// <item><description><c>SQLException</c> → <see cref="DbException"/>; provider exceptions are wrapped in
/// <see cref="DBException"/> as elsewhere in the port.</description></item>
/// <item><description>Java's <c>DB.setParameters</c> converts a <see cref="bool"/> parameter to <c>"Y"</c>/<c>"N"</c>;
/// the port's binder does not, so the <c>IsValid=?</c> parameter is passed as <c>"Y"</c>.</description></item>
/// <item><description><c>getName(boolean)</c>/<c>getDescription(boolean)</c>/<c>getHelp(boolean)</c> became
/// <see cref="GetName(bool)"/>/<see cref="GetDescription(bool)"/>/<see cref="GetHelp(bool)"/> because the generated
/// properties already occupy the Java getter names; <c>isActive()</c> is the generated <c>IsActive</c>
/// property compared with <c>"Y"</c>.</description></item>
/// <item><description><c>MWorkflowAccess</c> has no <c>(MWorkflow parent, int AD_Role_ID)</c> constructor in the port,
/// so <see cref="AfterSave"/> builds the same record through the public <c>(ctx, 0, trxName)</c> constructor plus the
/// public setters (including <c>IsReadWrite = "Y"</c>, which Java's standard constructor sets).</description></item>
/// <item><description><c>serialVersionUID</c> has no .NET equivalent and is omitted, as is Java's
/// <c>main(String[])</c> method (lines 921-1000): it is a static dictionary/bootstrap demo that calls
/// <c>org.compiere.Adempiere.startup</c> and the <c>MWFNode(MWorkflow, String, String)</c> /
/// <c>MWFNodeNext(MWFNode, int)</c> constructors, none of which are part of the model contract (documented
/// gap).</description></item>
/// <item><description><c>MWFNode</c> and <c>MWFNodeNext</c> are ported in parallel to this same folder
/// (<see cref="MWFNode"/>, <see cref="MWFNodeNext"/>). Members used from them: <c>MWFNode.Table_Name</c>,
/// <c>AD_WF_Node_ID</c>, <c>AD_Client_ID</c>, <c>IsActive</c>, <c>GetNextNodeCount()</c>, <c>GetTransitions(int)</c>,
/// <c>SaveEx(string?)</c>; <c>MWFNodeNext.AD_WF_Next_ID</c>, <c>IsActive</c>.</description></item>
/// <item><description><b>Omitted members</b> (Java 707-835, 129 lines), deferred with the <c>MWFActivity</c>
/// (<c>org.compiere.wf.MWFActivity</c>, 1,757 lines) batch: <c>start(ProcessInfo)</c> (707-773), <c>isLock(int,int)</c>
/// (775-786) and <c>startWait(ProcessInfo)</c> (788-835). They drive <c>MWFProcess.getActivities(boolean, boolean)</c>
/// and <c>MWFProcess.startWork(Trx)</c>, which the parallel <c>MWFProcess</c> port omits because it has no typed
/// activity model to compile against; that port's integration note explicitly asks this port to defer
/// <c>start</c>/<c>startWait</c> with the same batch. Nothing in the ported code base calls them yet, so callers see a
/// documented gap instead of a start method that cannot start work.</description></item>
/// </list>
/// </remarks>
public class MWorkflow : X_AD_Workflow
{
    /// <summary>Access level: organization (Java <c>X_AD_Workflow.ACCESSLEVEL_Organization</c>).</summary>
    public const string ACCESSLEVEL_Organization = "1";

    /// <summary>Duration unit: year (Java <c>X_AD_Workflow.DURATIONUNIT_Year</c>).</summary>
    public const string DURATIONUNIT_Year = "Y";

    /// <summary>Duration unit: month (Java <c>X_AD_Workflow.DURATIONUNIT_Month</c>).</summary>
    public const string DURATIONUNIT_Month = "M";

    /// <summary>Duration unit: day (Java <c>X_AD_Workflow.DURATIONUNIT_Day</c>).</summary>
    public const string DURATIONUNIT_Day = "D";

    /// <summary>Duration unit: hour (Java <c>X_AD_Workflow.DURATIONUNIT_Hour</c>).</summary>
    public const string DURATIONUNIT_Hour = "h";

    /// <summary>Duration unit: minute (Java <c>X_AD_Workflow.DURATIONUNIT_Minute</c>).</summary>
    public const string DURATIONUNIT_Minute = "m";

    /// <summary>Duration unit: second (Java <c>X_AD_Workflow.DURATIONUNIT_Second</c>).</summary>
    public const string DURATIONUNIT_Second = "s";

    /// <summary>Entity type: user maintained (<c>U</c>).</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    /// <summary>Publish status: under revision (<c>U</c>).</summary>
    public const string PUBLISHSTATUS_UnderRevision = "U";

    /// <summary>Workflow type: document process (Java <c>X_AD_Workflow.WORKFLOWTYPE_DocumentProcess</c>).</summary>
    public const string WORKFLOWTYPE_DocumentProcess = "P";

    /// <summary>Workflow type: document value (Java <c>X_AD_Workflow.WORKFLOWTYPE_DocumentValue</c>).</summary>
    public const string WORKFLOWTYPE_DocumentValue = "V";

    /// <summary>Workflow type: manufacturing (Java <c>X_AD_Workflow.WORKFLOWTYPE_Manufacturing</c>).</summary>
    public const string WORKFLOWTYPE_Manufacturing = "M";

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
    /// Get Workflow from Cache.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="adWorkflowId">AD_Workflow_ID</param>
    /// <returns>workflow</returns>
    public static MWorkflow? Get(IDictionary<string, object?> ctx, int adWorkflowId)
    {
        var retValue = s_cache.Get(adWorkflowId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MWorkflow(ctx, adWorkflowId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adWorkflowId, retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Get Workflow from the table if it is a document process.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="adTableId">AD_Table_ID</param>
    /// <param name="trxName">transaction</param>
    /// <returns>workflow, or <see langword="null"/> when none is defined</returns>
    public static MWorkflow? GetWorkFlowFromDocumentTable(IDictionary<string, object?> ctx, int adTableId, string? trxName)
    {
        var adWorkflowId = DB.GetSQLValue(trxName, "SELECT AD_Workflow_ID "
            + "FROM AD_Workflow "
            + "WHERE AD_Client_ID = ? "
            + "AND AD_Table_ID = ? "
            + "AND WorkflowType = ?", 0, adTableId, WORKFLOWTYPE_DocumentProcess);
        //	Validate null
        if (adWorkflowId <= 0)
        {
            return null;
        }

        //	Get from Cache or DB
        return Get(ctx, adWorkflowId);
    }

    /// <summary>
    /// Get Doc Value Workflow.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="adClientId">client</param>
    /// <param name="adTableId">table</param>
    /// <param name="trxName">transaction</param>
    /// <returns>document value workflow array or <see langword="null"/></returns>
    public static MWorkflow[]? GetDocValue(IDictionary<string, object?> ctx, int adClientId, int adTableId, string? trxName)
    {
        var key = "C" + adClientId + "T" + adTableId;
        //	Reload
        if (s_cacheDocValue.IsReset())
        {
            const string whereClause = "WorkflowType=? AND IsValid=?";
            var workflows = new Query(ctx, Table_Name, whereClause, trxName)
                .SetParameters(WORKFLOWTYPE_DocumentValue, "Y")
                .SetOnlyActiveRecords(true)
                .SetOrderBy("AD_Client_ID, AD_Table_ID")
                .List<MWorkflow>();
            var list = new List<MWorkflow>();
            var oldKey = "";
            var newKey = "";
            foreach (var wf in workflows)
            {
                newKey = "C" + wf.GetAD_Client_ID() + "T" + wf.AD_Table_ID;
                if (!newKey.Equals(oldKey) && list.Count > 0)
                {
                    s_cacheDocValue.Put(oldKey, [.. list]);
                    list = new List<MWorkflow>();
                }

                oldKey = newKey;
                list.Add(wf);
            }

            //	Last one
            if (list.Count > 0)
            {
                s_cacheDocValue.Put(oldKey, [.. list]);
            }

            s_log.Config("#" + s_cacheDocValue.Size());
        }

        //	Look for Entry
        return s_cacheDocValue.Get(key);
    }

    private static readonly CCache<int, MWorkflow> s_cache = new("AD_Workflow", 20);
    private static readonly CCache<string, MWorkflow[]> s_cacheDocValue = new("AD_Workflow", 5);
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MWorkflow));

    /// <summary>
    /// Create/Load Workflow.
    /// </summary>
    /// <param name="ctx">Context</param>
    /// <param name="adWorkflowId">ID</param>
    /// <param name="trxName">transaction</param>
    public MWorkflow(IDictionary<string, object?> ctx, int adWorkflowId, string? trxName)
        : base(ctx, adWorkflowId, trxName)
    {
        if (adWorkflowId == 0)
        {
            //	setAD_Workflow_ID (0);
            //	setValue (null);
            //	setName (null);
            AccessLevel = ACCESSLEVEL_Organization;
            Author = "ComPiere, Inc.";
            DurationUnit = DURATIONUNIT_Day;
            Duration = 1;
            EntityType = ENTITYTYPE_UserMaintained; // U
            IsDefault = "N";
            PublishStatus = PUBLISHSTATUS_UnderRevision; // U
            Version = 0;
            Cost = 0m;
            WaitingTime = 0;
            WorkingTime = 0;
            IsBetaFunctionality = "N";
        }

        LoadTrl();
        LoadNodes();
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="reader">result set</param>
    /// <param name="trxName">transaction</param>
    public MWorkflow(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
        LoadTrl();
        LoadNodes();
    }

    /// <summary>WF Nodes</summary>
    private List<MWFNode> m_nodes = [];

    /// <summary>Translated Name</summary>
    private string? m_name_trl;

    /// <summary>Translated Description</summary>
    private string? m_description_trl;

    /// <summary>Translated Help</summary>
    private string? m_help_trl;

    /// <summary>Translation Flag</summary>
    private bool m_translated;

    /// <summary>
    /// Load Translation.
    /// </summary>
    private void LoadTrl()
    {
        if (Env.IsBaseLanguage(GetCtx(), "AD_Workflow") || GetID() == 0)
        {
            return;
        }

        var sql = "SELECT Name, Description, Help FROM AD_Workflow_Trl WHERE AD_Workflow_ID=? AND AD_Language=?";
        try
        {
            using var statement = DB.PrepareStatement(
                sql,
                new object?[] { GetID(), Env.GetAD_Language(GetCtx()) },
                null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_name_trl = reader.IsDBNull(0) ? null : reader.GetString(0);
                m_description_trl = reader.IsDBNull(1) ? null : reader.GetString(1);
                m_help_trl = reader.IsDBNull(2) ? null : reader.GetString(2);
                m_translated = true;
            }
        }
        catch (DbException e)
        {
            //log.log(Level.SEVERE, sql, e);
            throw new DBException(e, sql);
        }

        s_log.Fine("Translated=" + m_translated);
    }

    /// <summary>
    /// Load All Nodes.
    /// </summary>
    private void LoadNodes()
    {
        m_nodes = new Query(GetCtx(), MWFNode.Table_Name, "AD_WorkFlow_ID=?", Get_TrxName())
            .SetParameters(GetID())
            .SetOnlyActiveRecords(true)
            .List<MWFNode>();
        s_log.Fine("#" + m_nodes.Count);
    }

    /// <summary>
    /// Get Number of Nodes.
    /// </summary>
    /// <returns>number of nodes</returns>
    public int GetNodeCount()
    {
        return m_nodes.Count;
    }

    /// <summary>
    /// Get the nodes.
    /// </summary>
    /// <param name="ordered">ordered array</param>
    /// <param name="adClientId">for client</param>
    /// <returns>array of nodes</returns>
    public MWFNode[] GetNodes(bool ordered, int adClientId)
    {
        if (ordered)
        {
            return GetNodesInOrder(adClientId);
        }

        var list = new List<MWFNode>();
        for (var i = 0; i < m_nodes.Count; i++)
        {
            var node = m_nodes[i];
            if (node.IsActive != "Y")
            {
                continue;
            }

            if (node.AD_Client_ID == 0 || node.AD_Client_ID == adClientId)
            {
                list.Add(node);
            }
        }

        return [.. list];
    }

    /// <summary>
    /// Get the first node.
    /// </summary>
    /// <returns>array of next nodes</returns>
    public MWFNode? GetFirstNode()
    {
        return GetNode(AD_WF_Node_ID);
    }

    /// <summary>
    /// Get Node with ID in Workflow.
    /// </summary>
    /// <param name="adWfNodeId">AD_WF_Node_ID</param>
    /// <returns>node or <see langword="null"/></returns>
    protected MWFNode? GetNode(int adWfNodeId)
    {
        for (var i = 0; i < m_nodes.Count; i++)
        {
            var node = m_nodes[i];
            if (node.AD_WF_Node_ID == adWfNodeId)
            {
                return node;
            }
        }

        return null;
    }

    /// <summary>
    /// Get the next nodes.
    /// </summary>
    /// <param name="adWfNodeId">AD_WF_Node_ID</param>
    /// <param name="adClientId">for client</param>
    /// <returns>array of next nodes or <see langword="null"/></returns>
    public MWFNode[]? GetNextNodes(int adWfNodeId, int adClientId)
    {
        var node = GetNode(adWfNodeId);
        if (node is null || node.GetNextNodeCount() == 0)
        {
            return null;
        }

        //
        var nexts = node.GetTransitions(adClientId);
        var list = new List<MWFNode>();
        for (var i = 0; i < nexts.Length; i++)
        {
            var next = GetNode(nexts[i].AD_WF_Next_ID);
            if (next is not null)
            {
                list.Add(next);
            }
        }

        //	Return Nodes
        return [.. list];
    }

    /// <summary>
    /// Get The Nodes in Sequence Order.
    /// </summary>
    /// <param name="adClientId">client</param>
    /// <returns>Nodes in sequence</returns>
    private MWFNode[] GetNodesInOrder(int adClientId)
    {
        var list = new List<MWFNode>();
        AddNodesSF(list, AD_WF_Node_ID, adClientId); //	start with first
        //	Remaining Nodes
        if (m_nodes.Count != list.Count)
        {
            //	Add Stand alone
            for (var n = 0; n < m_nodes.Count; n++)
            {
                var node = m_nodes[n];
                if (node.IsActive != "Y")
                {
                    continue;
                }

                if (node.AD_Client_ID == 0 || node.AD_Client_ID == adClientId)
                {
                    var found = false;
                    for (var i = 0; i < list.Count; i++)
                    {
                        var existing = list[i];
                        if (existing.AD_WF_Node_ID == node.AD_WF_Node_ID)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        s_log.Log(LogLevel.Warning, "Added Node w/o transition: " + node);
                        list.Add(node);
                    }
                }
            }
        }

        //
        return [.. list];
    }

    /// <summary>
    /// Add Nodes recursively (depth first) to Ordered List.
    /// </summary>
    /// <param name="list">list to add to</param>
    /// <param name="adWfNodeId">start node id</param>
    /// <param name="adClientId">for client</param>
    private void AddNodesDF(List<MWFNode> list, int adWfNodeId, int adClientId)
    {
        var node = GetNode(adWfNodeId);
        if (node is not null && !list.Contains(node))
        {
            list.Add(node);
            //	Get Dependent
            var nexts = node.GetTransitions(adClientId);
            for (var i = 0; i < nexts.Length; i++)
            {
                if (nexts[i].IsActive == "Y")
                {
                    AddNodesDF(list, nexts[i].AD_WF_Next_ID, adClientId);
                }
            }
        }
    }

    /// <summary>
    /// Add Nodes recursively (sibling first) to Ordered List.
    /// </summary>
    /// <param name="list">list to add to</param>
    /// <param name="adWfNodeId">start node id</param>
    /// <param name="adClientId">for client</param>
    private void AddNodesSF(List<MWFNode> list, int adWfNodeId, int adClientId)
    {
        var tmplist = new List<MWFNode>();
        var node = GetNode(adWfNodeId);
        if (node is not null
            && (node.AD_Client_ID == 0 || node.AD_Client_ID == adClientId))
        {
            if (!list.Contains(node))
            {
                list.Add(node);
            }

            var nexts = node.GetTransitions(adClientId);
            for (var i = 0; i < nexts.Length; i++)
            {
                var child = GetNode(nexts[i].AD_WF_Next_ID);
                //	Java dereferences a null child here; the port skips it instead (no NRE).
                if (child is null || child.IsActive != "Y")
                {
                    continue;
                }

                if (child.AD_Client_ID == 0
                    || child.AD_Client_ID == adClientId)
                {
                    if (!list.Contains(child))
                    {
                        list.Add(child);
                        tmplist.Add(child);
                    }
                }
            }

            //	Remainder Nodes not connected
            for (var i = 0; i < tmplist.Count; i++)
            {
                AddNodesSF(list, tmplist[i].GetID(), adClientId);
            }
        }
    }

    /// <summary>
    /// Get first transition (Next Node) of ID.
    /// </summary>
    /// <param name="adWfNodeId">id</param>
    /// <param name="adClientId">for client</param>
    /// <returns>next AD_WF_Node_ID or 0</returns>
    public int GetNext(int adWfNodeId, int adClientId)
    {
        var nodes = GetNodesInOrder(adClientId);
        for (var i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].AD_WF_Node_ID == adWfNodeId)
            {
                var nexts = nodes[i].GetTransitions(adClientId);
                if (nexts.Length > 0)
                {
                    return nexts[0].AD_WF_Next_ID;
                }

                return 0;
            }
        }

        return 0;
    }

    /// <summary>
    /// Get Transitions (NodeNext) of ID.
    /// </summary>
    /// <param name="adWfNodeId">id</param>
    /// <param name="adClientId">for client</param>
    /// <returns>array of next nodes</returns>
    public MWFNodeNext[]? GetNodeNexts(int adWfNodeId, int adClientId)
    {
        var nodes = GetNodesInOrder(adClientId);
        for (var i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].AD_WF_Node_ID == adWfNodeId)
            {
                return nodes[i].GetTransitions(adClientId);
            }
        }

        return null;
    }

    /// <summary>
    /// Get (first) Previous Node of ID.
    /// </summary>
    /// <param name="adWfNodeId">id</param>
    /// <param name="adClientId">for client</param>
    /// <returns>next AD_WF_Node_ID or 0</returns>
    public int GetPrevious(int adWfNodeId, int adClientId)
    {
        var nodes = GetNodesInOrder(adClientId);
        for (var i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].AD_WF_Node_ID == adWfNodeId)
            {
                if (i > 0)
                {
                    return nodes[i - 1].AD_WF_Node_ID;
                }

                return 0;
            }
        }

        return 0;
    }

    /// <summary>
    /// Get very Last Node.
    /// </summary>
    /// <param name="adWfNodeId">ignored</param>
    /// <param name="adClientId">for client</param>
    /// <returns>next AD_WF_Node_ID or 0</returns>
    public int GetLast(int adWfNodeId, int adClientId)
    {
        var nodes = GetNodesInOrder(adClientId);
        if (nodes.Length > 0)
        {
            return nodes[nodes.Length - 1].AD_WF_Node_ID;
        }

        return 0;
    }

    /// <summary>
    /// Is this the first Node.
    /// </summary>
    /// <param name="adWfNodeId">id</param>
    /// <param name="adClientId">for client</param>
    /// <returns>true if first node</returns>
    public bool IsFirst(int adWfNodeId, int adClientId)
    {
        return adWfNodeId == AD_WF_Node_ID;
    }

    /// <summary>
    /// Is this the last Node.
    /// </summary>
    /// <param name="adWfNodeId">id</param>
    /// <param name="adClientId">for client</param>
    /// <returns>true if last node</returns>
    public bool IsLast(int adWfNodeId, int adClientId)
    {
        var nodes = GetNodesInOrder(adClientId);
        return adWfNodeId == nodes[nodes.Length - 1].AD_WF_Node_ID;
    }

    /// <summary>
    /// Get Name.
    /// </summary>
    /// <param name="translated">translated</param>
    /// <returns>Name</returns>
    public string? GetName(bool translated)
    {
        if (translated && m_translated)
        {
            return m_name_trl;
        }

        return Name;
    }

    /// <summary>
    /// Get Description.
    /// </summary>
    /// <param name="translated">translated</param>
    /// <returns>Description</returns>
    public string? GetDescription(bool translated)
    {
        if (translated && m_translated)
        {
            return m_description_trl;
        }

        return Description;
    }

    /// <summary>
    /// Get Help.
    /// </summary>
    /// <param name="translated">translated</param>
    /// <returns>Name</returns>
    public string? GetHelp(bool translated)
    {
        if (translated && m_translated)
        {
            return m_help_trl;
        }

        return Help;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MWorkflow[");
        sb.Append(GetID()).Append('-').Append(Name)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new</param>
    /// <returns>true</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        Validate();
        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new record</param>
    /// <param name="success">success</param>
    /// <returns>true if save complete (if not overwritten true)</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        s_log.Fine("Success=" + success);
        if (!success)
        {
            return false;
        }

        if (newRecord)
        {
            //	save all nodes -- Creating new Workflow
            var nodes = GetNodesInOrder(0);
            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i].SaveEx(Get_TrxName());
            }
        }

        if (newRecord)
        {
            var adRoleId = Env.GetAD_Role_ID(GetCtx());
            var wa = new MWorkflowAccess(GetCtx(), 0, Get_TrxName());
            //	Java's standard MWorkflowAccess constructor (ignored == 0) sets this.
            wa.IsReadWrite = "Y";
            var role = MRole.Get(GetCtx(), adRoleId);
            wa.SetClientOrg(role);
            //	Java's typed setters setAD_Workflow_ID/setAD_Role_ID are not emitted as settable properties for this
            //	composite-key table; Set_ValueOfColumn is the public equivalent (it skips the updateable check).
            wa.Set_ValueOfColumn(X_AD_Workflow_Access.COLUMNNAME_AD_Workflow_ID, AD_Workflow_ID);
            wa.Set_ValueOfColumn(X_AD_Workflow_Access.COLUMNNAME_AD_Role_ID, adRoleId);
            wa.SaveEx();
        }
        //	Menu/Workflow
        else if (Is_ValueChanged("IsActive") || Is_ValueChanged(COLUMNNAME_Name)
            || Is_ValueChanged(COLUMNNAME_Description) || Is_ValueChanged(COLUMNNAME_Help))
        {
            var menues = MMenu.Get(GetCtx(), "AD_Workflow_ID=" + AD_Workflow_ID, Get_TrxName());
            for (var i = 0; i < menues.Length; i++)
            {
                menues[i].SetIsActive(IsActive == "Y");
                menues[i].Name = Name;
                menues[i].Description = Description;
                menues[i].SaveEx();
            }
            // TODO: teo_sarca: why do we need to sync node name with workflow name? - see BF 2665963
            //	(X_AD_WF_Node[] nodes = MWindow.getWFNodes(...); ...) - commented out in Java as well.
        }

        return success;
    }

    /// <summary>
    /// Get Duration Base in Seconds.
    /// </summary>
    /// <returns>duration unit in seconds</returns>
    public long GetDurationBaseSec()
    {
        if (DurationUnit is null)
        {
            return 0;
        }
        else if (DURATIONUNIT_Second.Equals(DurationUnit))
        {
            return 1;
        }
        else if (DURATIONUNIT_Minute.Equals(DurationUnit))
        {
            return 60;
        }
        else if (DURATIONUNIT_Hour.Equals(DurationUnit))
        {
            return 3600;
        }
        else if (DURATIONUNIT_Day.Equals(DurationUnit))
        {
            return 86400;
        }
        else if (DURATIONUNIT_Month.Equals(DurationUnit))
        {
            return 2592000;
        }
        else if (DURATIONUNIT_Year.Equals(DurationUnit))
        {
            return 31536000;
        }

        return 0;
    }

    /// <summary>
    /// Get Duration CalendarField.
    /// </summary>
    /// <returns>Calendar.MINUTE, etc. (Java numeric field values)</returns>
    public int GetDurationCalendarField()
    {
        if (DurationUnit is null)
        {
            return CALENDAR_Minute;
        }
        else if (DURATIONUNIT_Second.Equals(DurationUnit))
        {
            return CALENDAR_Second;
        }
        else if (DURATIONUNIT_Minute.Equals(DurationUnit))
        {
            return CALENDAR_Minute;
        }
        else if (DURATIONUNIT_Hour.Equals(DurationUnit))
        {
            return CALENDAR_Hour;
        }
        else if (DURATIONUNIT_Day.Equals(DurationUnit))
        {
            return CALENDAR_DayOfYear;
        }
        else if (DURATIONUNIT_Month.Equals(DurationUnit))
        {
            return CALENDAR_Month;
        }
        else if (DURATIONUNIT_Year.Equals(DurationUnit))
        {
            return CALENDAR_Year;
        }

        return CALENDAR_Minute;
    }

    /// <summary>
    /// Validate workflow. Sets Valid flag.
    /// </summary>
    /// <returns>errors or ""</returns>
    public string Validate()
    {
        var errors = new StringBuilder();
        //
        if (AD_WF_Node_ID == 0)
        {
            errors.Append(" - No Start Node");
        }

        //
        if (WORKFLOWTYPE_DocumentValue.Equals(WorkflowType)
            && (DocValueLogic is null || DocValueLogic.Length == 0))
        {
            errors.Append(" - No Document Value Logic");
        }

        //

        //
        if (WorkflowType!.Equals(WORKFLOWTYPE_Manufacturing))
        {
            AD_Table_ID = 0;
        }

        //	final
        var valid = errors.Length == 0;
        IsValid = valid ? "Y" : "N";
        if (!valid)
        {
            s_log.Info("validate: " + errors);
        }

        return errors.ToString();
    }

    /// <summary>
    /// Get AD_Workflow_ID for given M_Product_ID.
    /// </summary>
    /// <param name="product">product</param>
    /// <returns>AD_Workflow_ID</returns>
    public static int GetWorkflowSearchKey(MProduct product)
    {
        var adClientId = Env.GetAD_Client_ID(product.GetCtx());
        var sql = "SELECT AD_Workflow_ID FROM AD_Workflow "
                  + " WHERE Value = ? AND AD_Client_ID = ?";
        return DB.GetSQLValueEx(null, sql, product.Value, adClientId);
    }

    /// <summary>
    /// Check if the workflow is valid for given date.
    /// </summary>
    /// <param name="date">date</param>
    /// <returns>true if valid</returns>
    public bool IsValidFromTo(DateTime date)
    {
        var validFrom = ValidFrom;
        var validTo = ValidTo;

        if (validFrom.HasValue && date < validFrom.Value)
        {
            return false;
        }

        if (validTo.HasValue && date > validTo.Value)
        {
            return false;
        }

        return true;
    }
}
