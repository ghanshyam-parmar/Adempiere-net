using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Manage Workflow Activity.
/// Line-for-line port of <c>org.compiere.wf.WFActivityManage</c> (98 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage19</c>; the <c>Stage*</c> folders are excluded from
/// compilation. Java package <c>org.compiere.wf</c> → C# namespace <see cref="Compiere.Model"/> (the namespace of the
/// already-ported workflow classes).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>MWFActivity</c> /
/// <c>MWFProcess</c> are ported in <see cref="Compiere.Model.Wf"/>; <c>MUser</c> is ported in
/// <see cref="Compiere.Model.Core"/>; <c>get_TrxName()</c>/<c>getRecord_ID()</c>/<c>getAD_User_ID()</c> →
/// <see cref="SvrProcess.Get_TrxName"/>/<see cref="SvrProcess.GetRecord_ID"/>/<see cref="SvrProcess.GetAD_User_ID"/>;
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>; <c>MWFActivity.setTextMsg</c> →
/// <see cref="MWFActivity.SetTextMsg(string?)"/>; <c>setAD_User_ID</c>/<c>getAD_User_ID</c> →
/// <see cref="X_AD_WF_Activity.AD_User_ID"/>; <c>setProcessed(true)</c> (generated boolean over the Y/N
/// <c>Processed</c> column) → <c>Processed = "Y"</c>; <c>setWFState</c> →
/// <see cref="MWFActivity.SetWFState(string?)"/> with <see cref="StateEngine.STATE_Aborted"/>; <c>saveEx</c> →
/// <see cref="PO.SaveEx()"/>; <c>getAD_WF_Process_ID()</c> → the read-only <see cref="X_AD_WF_Activity.AD_WF_Process_ID"/>
/// property passed to the <see cref="MWFProcess"/> constructor; <c>process.isProcessed()</c> → <c>Processed == "Y"</c>;
/// <c>unlockDocument</c> → <see cref="MWFProcess.UnlockDocument()"/>; <c>setAD_WF_Responsible_ID</c> →
/// <see cref="X_AD_WF_Activity.AD_WF_Responsible_ID"/>; <c>user.getName()</c> → the generated
/// <see cref="X_AD_User.Name"/> property.</para>
/// <para><b>Nullability</b>: <see cref="MWFResponsible.Get(IDictionary{string,object?},int)"/> is nullable in the
/// port, so the two responsible lookups dereference with <c>!</c>, which fails (like the Java
/// <c>NullPointerException</c>) when the record does not exist.</para>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization); <c>throws Exception</c> (no checked
/// exceptions in C#, see <see cref="SvrProcess.DoIt"/>). The Java comments are kept verbatim.</para>
/// </remarks>
public class WFActivityManage : WFActivityManageAbstract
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
        var activity = new MWFActivity(GetCtx(), GetRecord_ID(), Get_TrxName());
        log.Info("doIt - " + activity);

        var user = MUser.Get(GetCtx(), GetAD_User_ID());
        //	Abort
        if (IsAbort())
        {
            var activityMessage = user.Name + ": Abort";
            activity.SetTextMsg(activityMessage);
            activity.AD_User_ID = GetAD_User_ID();
            // 2007-06-14, matthiasO.
            // Set the 'processed'-flag when an activity is aborted; not setting this flag
            // will leave the activity in an "unmanagable" state
            activity.Processed = "Y";
            activity.SetWFState(StateEngine.STATE_Aborted);
            activity.SaveEx();
            var process = new MWFProcess(GetCtx(), activity.AD_WF_Process_ID, Get_TrxName());
            if (process.Processed == "Y")
            {
                process.UnlockDocument();
            }

            return activityMessage;
        }

        string? userMessage = null;
        //	Change User
        if (GetUserId() != 0 && activity.AD_User_ID != GetUserId())
        {
            var userFrom = MUser.Get(GetCtx(), activity.AD_User_ID);
            var userTo = MUser.Get(GetCtx(), GetUserId());
            userMessage = user.Name + ": " + userFrom.Name + " -> " + userTo.Name;
            activity.SetTextMsg(userMessage);
            activity.AD_User_ID = GetUserId();
        }

        //	Change Responsible
        if (GetWFResponsibleId() != 0 && activity.AD_WF_Responsible_ID != GetWFResponsibleId())
        {
            var responsibleFrom = MWFResponsible.Get(GetCtx(), activity.AD_WF_Responsible_ID)!;
            var responsibleTo = MWFResponsible.Get(GetCtx(), GetWFResponsibleId())!;
            var responsibleMessage = user.Name + ": " + responsibleFrom.Name + " -> " + responsibleTo.Name;
            activity.SetTextMsg(responsibleMessage);
            activity.AD_WF_Responsible_ID = GetWFResponsibleId();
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
        activity.SaveEx();

        return userMessage;
    }   //	doIt
}   //	WFActivityManage
