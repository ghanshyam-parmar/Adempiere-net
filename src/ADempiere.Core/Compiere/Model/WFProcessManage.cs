using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Manage Workflow Process.
/// Line-for-line port of <c>org.compiere.wf.WFProcessManage</c> (93 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage19</c>; the <c>Stage*</c> folders are excluded from
/// compilation. Java package <c>org.compiere.wf</c> → C# namespace <see cref="Compiere.Model"/> (the namespace of the
/// already-ported workflow classes).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>MWFProcess</c> /
/// <c>MWorkflow</c> are ported in <see cref="Compiere.Model.Wf"/>; <c>MUser</c> is ported in
/// <see cref="Compiere.Model.Core"/>; <c>get_TrxName()</c>/<c>getRecord_ID()</c>/<c>getAD_User_ID()</c> →
/// <see cref="SvrProcess.Get_TrxName"/>/<see cref="SvrProcess.GetRecord_ID"/>/<see cref="SvrProcess.GetAD_User_ID"/>;
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>; <c>MWFProcess.setTextMsg</c> →
/// <see cref="MWFProcess.SetTextMsg(string?)"/>; <c>setAD_User_ID</c>/<c>getAD_User_ID</c> →
/// <see cref="X_AD_WF_Process.AD_User_ID"/>; <c>setAD_WF_Responsible_ID</c> →
/// <see cref="X_AD_WF_Process.AD_WF_Responsible_ID"/>; <c>setWFState</c> →
/// <see cref="MWFProcess.SetWFState(string?)"/> with <see cref="StateEngine.STATE_Aborted"/>; <c>saveEx</c> →
/// <see cref="PO.SaveEx()"/>; <c>isProcessed()</c> (generated boolean over the Y/N <c>Processed</c> column) →
/// <c>Processed == "Y"</c>; <c>unlockDocument</c> → <see cref="MWFProcess.UnlockDocument()"/>; <c>user.getName()</c>
/// → the generated <see cref="X_AD_User.Name"/> property (the port has no public <c>MUser.getName()</c>).</para>
/// <para><b>Nullability</b>: <see cref="MWFResponsible.Get(IDictionary{string,object?},int)"/> is nullable in the
/// port, so the two responsible lookups dereference with <c>!</c>, which fails (like the Java
/// <c>NullPointerException</c>) when the record does not exist.</para>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization); <c>throws Exception</c> (no checked
/// exceptions in C#, see <see cref="SvrProcess.DoIt"/>).</para>
/// </remarks>
public class WFProcessManage : WFProcessManageAbstract
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        base.Prepare();
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (variables are parsed).</returns>
    protected override string? DoIt()
    {
        var workflowProcess = new MWFProcess(GetCtx(), GetRecord_ID(), Get_TrxName());
        log.Info("doIt - " + workflowProcess);

        var user = MUser.Get(GetCtx(), GetAD_User_ID());
        //	Abort
        if (IsAbort())
        {
            var processMessage = user.Name + ": Abort";
            workflowProcess.SetTextMsg(processMessage);
            workflowProcess.AD_User_ID = GetAD_User_ID();
            workflowProcess.SetWFState(StateEngine.STATE_Aborted);
            workflowProcess.SaveEx();
            if (workflowProcess.Processed == "Y")
            {
                workflowProcess.UnlockDocument();
            }

            return processMessage;
        }

        string? userMessage = null;
        //	Change User
        if (GetUserId() != 0 && workflowProcess.AD_User_ID != GetUserId())
        {
            var userFrom = MUser.Get(GetCtx(), workflowProcess.AD_User_ID);
            var userTo = MUser.Get(GetCtx(), GetUserId());
            userMessage = user.Name + ": " + userFrom.Name + " -> " + userTo.Name;
            workflowProcess.SetTextMsg(userMessage);
            workflowProcess.AD_User_ID = GetUserId();
        }

        //	Change Responsible
        if (GetWFResponsibleId() != 0 && workflowProcess.AD_WF_Responsible_ID != GetWFResponsibleId())
        {
            var responsibleFrom = MWFResponsible.Get(GetCtx(), workflowProcess.AD_WF_Responsible_ID)!;
            var responsibleTo = MWFResponsible.Get(GetCtx(), GetWFResponsibleId())!;
            var responsibleMessage = user.Name + ": " + responsibleFrom.Name + " -> " + responsibleTo.Name;
            workflowProcess.SetTextMsg(responsibleMessage);
            workflowProcess.AD_WF_Responsible_ID = GetWFResponsibleId();
            if (userMessage is null)
            {
                userMessage = responsibleMessage;
            }
            else
            {
                userMessage += " - " + responsibleMessage;
            }
        }

        //
        workflowProcess.SaveEx();

        return userMessage;
    }   //	doIt
}   //	WFProcessManage
