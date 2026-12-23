using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Wf;

/// <summary>
/// Workflow Event Audit.
/// Port of <c>org.compiere.wf.MWFEventAudit</c> (181 lines).
/// </summary>
/// <remarks>
/// <para>
/// <b>Java to C# substitutions</b>: <c>Properties ctx</c> becomes <see cref="IDictionary{TKey,TValue}"/> of
/// string/object?; <c>ResultSet</c> becomes <see cref="DbDataReader"/>; <c>ArrayList</c> becomes
/// <see cref="List{T}"/>; <c>StringBuffer</c> becomes <see cref="StringBuilder"/>; <c>BigDecimal</c> becomes
/// <see cref="decimal"/>; <c>Timestamp</c> becomes <see cref="DateTime"/>.
/// </para>
/// <para>
/// <b>Port-specific notes</b>:
/// </para>
/// <list type="bullet">
/// <item><description><c>Env.ZERO</c> is not emitted by the C# <c>Env</c> port; the equivalent <c>0m</c> is used.</description></item>
/// <item><description>The generated C# <c>Record_ID</c> column is a <c>string?</c> property, so Java's
/// <c>setRecord_ID(int)</c> is written with the public <c>Set_ValueOfColumn</c> API and the integer id of the
/// activity (same handling as the MWFActivity port).</description></item>
/// <item><description><c>getNodeName()</c> needs the language for Java's single-argument
/// <c>get_Translation(String)</c>; it passes <c>Env.GetAD_Language(getCtx())</c>, exactly the language Java's
/// <c>PO.get_Translation(String)</c> reads internally.</description></item>
/// <item><description>The Java generated <c>X_AD_WF_EventAudit</c> also exposes the public reference-list constants
/// <c>EVENTTYPE_StateChanged</c> ("SC"), <c>EVENTTYPE_ProcessCompleted</c> ("PX") and <c>EVENTTYPE_AD_Reference_ID</c>
/// (306). The C# generator emits only column constants and this class references just
/// <see cref="EVENTTYPE_ProcessCreated"/>, so the other constants are not declared here (no-unused-members rule).</description></item>
/// <item><description><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</description></item>
/// <item><description><c>MWFActivity.getNode()</c> never returns <see langword="null"/> in this port (it returns a new
/// unsaved <see cref="MWFNode"/> for a missing id), so the Java <c>node != null</c> half of the check is dropped and
/// only <c>get_ID() != 0</c> remains.</description></item>
/// </list>
/// </remarks>
public class MWFEventAudit : X_AD_WF_EventAudit
{
    /// <summary>Event type: process created (Java <c>X_AD_WF_EventAudit.EVENTTYPE_ProcessCreated</c>).</summary>
    public const string EVENTTYPE_ProcessCreated = "PC";

    /// <summary>
    /// Get Event Audit for node.
    /// </summary>
    /// <remarks>Deprecated in Java (since 3.4.0); use the <c>Get(Properties, int, int, String)</c> overload.</remarks>
    /// <param name="ctx">context</param>
    /// <param name="adWfProcessId">process</param>
    /// <param name="adWfNodeId">optional node</param>
    /// <returns>event audit or null</returns>
    public static MWFEventAudit[] Get(IDictionary<string, object?> ctx, int adWfProcessId, int adWfNodeId)
    {
        return Get(ctx, adWfProcessId, adWfNodeId, null);
    }

    /// <summary>Get Event Audit for node.</summary>
    /// <param name="ctx">context</param>
    /// <param name="adWfProcessId">process</param>
    /// <param name="adWfNodeId">optional node</param>
    /// <param name="trxName">transaction</param>
    /// <returns>event audit or null</returns>
    public static MWFEventAudit[] Get(IDictionary<string, object?> ctx, int adWfProcessId, int adWfNodeId,
        string? trxName)
    {
        var parameters = new List<object?> { adWfProcessId };
        var whereClause = new StringBuilder("AD_WF_Process_ID=?");
        if (adWfNodeId > 0)
        {
            whereClause.Append(" AND AD_WF_Node_ID=?");
            parameters.Add(adWfNodeId);
        }

        var list = new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetParameters(parameters.ToArray())
            .SetOrderBy(COLUMNNAME_AD_WF_EventAudit_ID)
            .List<MWFEventAudit>();
        //
        var retValue = new MWFEventAudit[list.Count];
        list.CopyTo(retValue);
        return retValue;
    }

    /// <summary>
    /// Get Event Audit for node.
    /// </summary>
    /// <remarks>Deprecated in Java (since 3.4.0); use the <c>Get(Properties, int, String)</c> overload.</remarks>
    /// <param name="ctx">context</param>
    /// <param name="adWfProcessId">process</param>
    /// <returns>event audit or null</returns>
    public static MWFEventAudit[] Get(IDictionary<string, object?> ctx, int adWfProcessId)
    {
        return Get(ctx, adWfProcessId, null);
    }

    /// <summary>Get Event Audit for node.</summary>
    /// <param name="ctx">context</param>
    /// <param name="adWfProcessId">process</param>
    /// <param name="trxName">transaction</param>
    /// <returns>event audit or null</returns>
    public static MWFEventAudit[] Get(IDictionary<string, object?> ctx, int adWfProcessId, string? trxName)
    {
        return Get(ctx, adWfProcessId, 0, trxName);
    }

    /**************************************************************************
     * 	Standard Constructor
     * 	@param ctx context
     *	@param AD_WF_EventAudit_ID id
     * 	@param trxName transaction
     */
    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="adWfEventAuditId">AD_WF_EventAudit_ID id</param>
    /// <param name="trxName">transaction</param>
    public MWFEventAudit(IDictionary<string, object?> ctx, int adWfEventAuditId, string? trxName)
        : base(ctx, adWfEventAuditId, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="rs">result set</param>
    /// <param name="trxName">transaction</param>
    public MWFEventAudit(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Activity constructor.</summary>
    /// <param name="activity">activity</param>
    public MWFEventAudit(MWFActivity activity)
        : base(activity.GetCtx(), 0, activity.Get_TrxName())
    {
        AD_WF_Process_ID = activity.AD_WF_Process_ID;
        AD_WF_Node_ID = activity.AD_WF_Node_ID;
        AD_Table_ID = activity.AD_Table_ID;
        Set_ValueOfColumn(COLUMNNAME_Record_ID, activity.GetRecord_ID());
        //
        AD_WF_Responsible_ID = activity.AD_WF_Responsible_ID;
        AD_User_ID = activity.AD_User_ID;
        //
        WFState = activity.WFState;
        EventType = EVENTTYPE_ProcessCreated;
        ElapsedTimeMS = 0m; //	Env.ZERO
        //
        var node = activity.GetNode();
        if (node.GetID() != 0)
        {
            var action = node.Action;
            if (MWFNode.ACTION_SetVariable.Equals(action)
                || MWFNode.ACTION_UserChoice.Equals(action))
            {
                AttributeName = node.GetAttributeName();
                OldValue = activity.GetAttributeValue()?.ToString() ?? "null";
                if (MWFNode.ACTION_SetVariable.Equals(action))
                {
                    NewValue = node.AttributeValue;
                }
            }
        }
    }

    /// <summary>Get Node Name.</summary>
    /// <returns>node name</returns>
    public string? GetNodeName()
    {
        var node = MWFNode.Get(GetCtx(), AD_WF_Node_ID);
        if (node.GetID() == 0)
        {
            return "?";
        }

        return node.Get_Translation(MWFNode.COLUMNNAME_Name, Env.GetAD_Language(GetCtx()));
    }
}
