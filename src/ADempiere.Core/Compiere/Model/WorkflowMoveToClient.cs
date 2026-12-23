using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Move Workflow Customizations to Client.
/// Line-for-line port of <c>org.compiere.wf.WorkflowMoveToClient</c> (124 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage19</c>; the <c>Stage*</c> folders are excluded from
/// compilation. Java package <c>org.compiere.wf</c> → C# namespace <see cref="Compiere.Model"/> (the namespace of the
/// already-ported workflow classes).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>ProcessInfoParameter[]</c> →
/// <see cref="ProcessInfoParameter"/>[] (<see cref="Compiere.Process"/>); <c>getParameter()</c> →
/// <see cref="SvrProcess.GetParameter"/>; <c>para.getParameter()</c>/<c>getParameterName()</c> →
/// <see cref="ProcessInfoParameter.GetParameter"/>/<see cref="ProcessInfoParameter.GetParameterName"/>;
/// <c>getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt"/>;
/// <c>get_TrxName()</c> → <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/>; <c>DB.executeUpdate(sql, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>; <c>AdempiereSystemError</c> is
/// ported in <see cref="Compiere.Util"/>; <c>throws Exception</c> has no C# counterpart (see
/// <see cref="SvrProcess.DoIt"/>).</para>
/// <para><b>Empty statement removed</b>: Java's <c>if (para[i].getParameter() == null) ;</c> is replaced by a
/// <c>continue</c> in the parameter loop, which has the same effect (a parameter without a value is skipped, and the
/// "Unknown Parameter" branch is only reached for named parameters that have a value) and avoids the C# CS0642
/// warning/error about an empty statement before <c>else</c>.</para>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization). The SQL text is kept verbatim, including the
/// <c>EntityType NOT IN ('D','C')</c> filters and the inserted numeric ids.</para>
/// </remarks>
public class WorkflowMoveToClient : SvrProcess
{
    /// <summary>The new Client.</summary>
    private int p_AD_Client_ID;

    /// <summary>The Workflow.</summary>
    private int p_AD_Workflow_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        ProcessInfoParameter[] para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java: empty statement (the parameter has no value).
                continue;
            }

            if (string.Equals(name, "AD_Client_ID", StringComparison.Ordinal))
            {
                p_AD_Client_ID = para[i].GetParameterAsInt();
            }
            else if (string.Equals(name, "AD_Workflow_ID", StringComparison.Ordinal))
            {
                p_AD_Workflow_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - AD_Client_ID=" + p_AD_Client_ID + ", AD_Workflow_ID=" + p_AD_Workflow_ID);

        var changes = 0;
        //	WF
        var sql = "UPDATE AD_Workflow SET AD_Client_ID=" + p_AD_Client_ID
            + " WHERE AD_Client_ID=0 AND EntityType NOT IN ('D','C')"
            + " AND AD_Workflow_ID=" + p_AD_Workflow_ID;
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new AdempiereSystemError("Error updating Workflow");
        }

        changes += no;

        //	Node
        sql = "UPDATE AD_WF_Node SET AD_Client_ID=" + p_AD_Client_ID
            + " WHERE AD_Client_ID=0 AND EntityType NOT IN ('D','C')"
            + " AND AD_Workflow_ID=" + p_AD_Workflow_ID;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new AdempiereSystemError("Error updating Workflow Node");
        }

        changes += no;

        //	Node Next
        sql = "UPDATE AD_WF_NodeNext SET AD_Client_ID=" + p_AD_Client_ID
            + " WHERE AD_Client_ID=0 AND EntityType NOT IN ('D','C')"
            + " AND (AD_WF_Node_ID IN (SELECT AD_WF_Node_ID FROM AD_WF_Node WHERE AD_Workflow_ID=" + p_AD_Workflow_ID
                + ") OR AD_WF_Next_ID IN (SELECT AD_WF_Node_ID FROM AD_WF_Node WHERE AD_Workflow_ID=" + p_AD_Workflow_ID
                + "))";
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new AdempiereSystemError("Error updating Workflow Transition");
        }

        changes += no;

        //	Node Parameters
        sql = "UPDATE AD_WF_Node_Para SET AD_Client_ID=" + p_AD_Client_ID
            + " WHERE AD_Client_ID=0 AND EntityType NOT IN ('D','C')"
            + " AND AD_WF_Node_ID IN (SELECT AD_WF_Node_ID FROM AD_WF_Node WHERE AD_Workflow_ID=" + p_AD_Workflow_ID
            + ")";
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new AdempiereSystemError("Error updating Workflow Node Parameters");
        }

        changes += no;

        //	Node Next Condition
        sql = "UPDATE AD_WF_NextCondition SET AD_Client_ID=" + p_AD_Client_ID
            + " WHERE AD_Client_ID=0 AND EntityType NOT IN ('D','C')"
            + " AND AD_WF_NodeNext_ID IN ("
                + "SELECT AD_WF_NodeNext_ID FROM AD_WF_NodeNext "
                + "WHERE AD_WF_Node_ID IN (SELECT AD_WF_Node_ID FROM AD_WF_Node WHERE AD_Workflow_ID=" + p_AD_Workflow_ID
                + ") OR AD_WF_Next_ID IN (SELECT AD_WF_Node_ID FROM AD_WF_Node WHERE AD_Workflow_ID=" + p_AD_Workflow_ID
                + "))";
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new AdempiereSystemError("Error updating Workflow Transition Condition");
        }

        changes += no;

        return "@Updated@ - #" + changes;
    }   //	doIt
}   //	WorkflowMoveToClient
