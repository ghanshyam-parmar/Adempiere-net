using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model.Wf;

/// <summary>
/// Workflow Node Next - Transition.
/// Port of <c>org.compiere.wf.MWFNodeNext</c>.
/// </summary>
/// <remarks>
/// <para>Java-to-C# substitutions used by this file:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> becomes <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>ResultSet</c> becomes <see cref="DbDataReader"/>; Java's <c>Boolean</c> becomes <see cref="bool"/>?</item>
/// <item>The <c>ENTITYTYPE_UserMaintained</c> reference-list constant comes from the Java generated
/// <c>I_AD_WF_NodeNext</c>; the C# generator emits only column constants, so it is declared here with its Java
/// value.</item>
/// <item><c>setAD_WF_Node_ID</c> is getter-only in the generated C# class, so the parent constructor writes
/// <c>AD_WF_Node_ID</c> with <c>Set_ValueNoCheck</c> on this instance (the Java setter does the same write).</item>
/// <item><c>setClientOrg(int, int)</c>: Java's override only delegates to <c>super</c>; the inherited
/// <see cref="PO.SetClientOrg(int, int)"/> is used unchanged.</item>
/// <item><c>isStdUserWorkflow()</c> is a generated <c>bool</c> getter in Java but a <c>"Y"/"N"</c> string property in
/// the C# generated class, so it is read by comparing against <c>"Y"</c>.</item>
/// <item><c>m_fromSplitAnd</c> / <c>m_toJoinAnd</c> stay public fields as in Java.</item>
/// <item><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</item>
/// </list>
/// <para>Dependencies on workflow classes ported in parallel to this same namespace: <see cref="MWFNode"/>,
/// <see cref="MWFNextCondition"/> (<see cref="MWFNextCondition.IsOr"/>,
/// <see cref="MWFNextCondition.Evaluate"/>) and <see cref="MWFActivity"/> (<c>GetPO()</c>), plus
/// <see cref="Compiere.Process.DocAction"/> for the standard-user-workflow check.</para>
/// </remarks>
public class MWFNodeNext : X_AD_WF_NodeNext
{
    /// <summary>Entity type: user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MWFNodeNext));

    /// <summary>Transition conditions, loaded on first access.</summary>
    private MWFNextCondition[]? m_conditions = null;

    /// <summary>From (split element) is AND.</summary>
    public bool? m_fromSplitAnd = null;

    /// <summary>To (join element) is AND.</summary>
    public bool? m_toJoinAnd = null;

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWfNodeNextId">AD_WF_NodeNext_ID, or 0 for a new transition.</param>
    /// <param name="trxName">Transaction name.</param>
    public MWFNodeNext(IDictionary<string, object?> ctx, int adWfNodeNextId, string? trxName)
        : base(ctx, adWfNodeNextId, trxName)
    {
        if (adWfNodeNextId == 0)
        {
            //	setAD_WF_Next_ID (0);
            //	setAD_WF_Node_ID (0);
            EntityType = ENTITYTYPE_UserMaintained; // U
            IsStdUserWorkflow = "N"; // false
            SeqNo = 10; // 10
        }
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row to load.</param>
    /// <param name="trxName">Transaction name.</param>
    public MWFNodeNext(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="parent">Parent node.</param>
    /// <param name="adWfNextId">AD_WF_Next_ID.</param>
    public MWFNodeNext(MWFNode parent, int adWfNextId)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueNoCheck(COLUMNNAME_AD_WF_Node_ID, parent.AD_WF_Node_ID);
        AD_WF_Next_ID = adWfNextId;
    }

    /// <summary>Returns a string representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MWFNodeNext[");
        sb.Append(SeqNo)
            .Append(":Node=").Append(AD_WF_Node_ID).Append("->Next=").Append(AD_WF_Next_ID);
        if (m_conditions is not null)
        {
            sb.Append(",#").Append(m_conditions.Length);
        }

        if (!string.IsNullOrEmpty(Description))
        {
            sb.Append(',').Append(Description);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Returns the conditions.</summary>
    /// <param name="requery">Whether to re-read the conditions from the database.</param>
    /// <returns>Array of conditions.</returns>
    public MWFNextCondition[] GetConditions(bool requery)
    {
        if (!requery && m_conditions is not null)
        {
            return m_conditions;
        }

        //
        var whereClause = MWFNextCondition.COLUMNNAME_AD_WF_NodeNext_ID + "=?";
        var list = new Query(GetCtx(), MWFNextCondition.Table_Name, whereClause, Get_TrxName())
            .SetParameters(AD_WF_NodeNext_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(MWFNextCondition.COLUMNNAME_SeqNo)
            .List<MWFNextCondition>();
        var conditions = list.ToArray();
        m_conditions = conditions;
        return conditions;
    }

    /// <summary>Whether the transition is unconditional.</summary>
    /// <returns><see langword="true"/> if there are no conditions.</returns>
    public bool IsUnconditional() => IsStdUserWorkflow != "Y" && GetConditions(false).Length == 0;

    /// <summary>Whether this is a valid transition for the activity.</summary>
    /// <param name="activity">Activity.</param>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsValidFor(MWFActivity activity)
    {
        if (IsStdUserWorkflow == "Y")
        {
            var po = activity.GetPO();
            if (po is DocAction da)
            {
                var docStatus = da.GetDocStatus();
                var docAction = da.GetDocAction();
                if (!DocAction.ACTION_Complete.Equals(docAction)
                    || DocAction.STATUS_Completed.Equals(docStatus)
                    || DocAction.STATUS_WaitingConfirmation.Equals(docStatus)
                    || DocAction.STATUS_WaitingPayment.Equals(docStatus)
                    || DocAction.STATUS_Voided.Equals(docStatus)
                    || DocAction.STATUS_Closed.Equals(docStatus)
                    || DocAction.STATUS_Reversed.Equals(docStatus))
                /*
                || DocAction.ACTION_Complete.equals(docAction)
                || DocAction.ACTION_ReActivate.equals(docAction)
                || DocAction.ACTION_None.equals(docAction)
                || DocAction.ACTION_Post.equals(docAction)
                || DocAction.ACTION_Unlock.equals(docAction)
                || DocAction.ACTION_Invalidate.equals(docAction)	) */
                {
                    s_log.Fine("isValidFor =NO= StdUserWF - Status=" + docStatus + " - Action=" + docAction);
                    return false;
                }
            }
        }

        //	No Conditions
        var conditions = GetConditions(false);
        if (conditions.Length == 0)
        {
            s_log.Fine("#0 " + ToString());
            return true;
        }

        //	First condition always AND
        var ok = conditions[0].Evaluate(activity);
        for (var i = 1; i < conditions.Length; i++)
        {
            if (conditions[i].IsOr())
            {
                ok = ok || conditions[i].Evaluate(activity);
            }
            else
            {
                ok = ok && conditions[i].Evaluate(activity);
            }
        } //	for all conditions

        s_log.Fine("isValidFor (" + ok + ") " + ToString());
        return ok;
    }

    /// <summary>Whether the split element is AND.</summary>
    /// <returns>The from split AND flag.</returns>
    public bool IsFromSplitAnd()
    {
        if (m_fromSplitAnd is not null)
        {
            return m_fromSplitAnd == true;
        }

        return false;
    }

    /// <summary>Sets whether the split element is AND (set by <c>MWFNode.loadNext</c>).</summary>
    /// <param name="fromSplitAnd">The from split AND flag.</param>
    public void SetFromSplitAnd(bool fromSplitAnd) => m_fromSplitAnd = fromSplitAnd;

    /// <summary>Whether the join element is AND.</summary>
    /// <returns>The to join AND flag.</returns>
    public bool IsToJoinAnd()
    {
        if (m_toJoinAnd is null && AD_WF_Next_ID != 0)
        {
            var next = MWFNode.Get(GetCtx(), AD_WF_Next_ID);
            SetToJoinAnd(MWFNode.JOINELEMENT_AND.Equals(next.JoinElement));
        }

        if (m_toJoinAnd is not null)
        {
            return m_toJoinAnd == true;
        }

        return false;
    }

    /// <summary>Sets whether the join element is AND.</summary>
    /// <param name="toJoinAnd">The to join AND flag.</param>
    private void SetToJoinAnd(bool toJoinAnd) => m_toJoinAnd = toJoinAnd;
}
