using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Validate Workflow Process.
/// Line-for-line port of <c>org.compiere.wf.WorkflowValidate</c> (61 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage19</c>; the <c>Stage*</c> folders are excluded from
/// compilation, so this file is staged rather than built. Java package <c>org.compiere.wf</c> → C# namespace
/// <see cref="Compiere.Model"/> (the namespace of the already-ported workflow classes such as
/// <c>MWorkflowAccess</c>; the older <see cref="Compiere.Model.Wf"/> batch is imported explicitly).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>MWorkflow.get(ctx, id)</c> → <see cref="MWorkflow.Get(IDictionary{string,object?},int)"/> (nullable, dereferenced
/// with the same effect as Java's unchecked return); <c>log</c> → the inherited <see cref="SvrProcess.log"/>;
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>; <c>wf.validate()</c> →
/// <see cref="MWorkflow.Validate()"/>; <c>wf.saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>wf.isValid()</c> (the
/// generated boolean accessor over the Y/N <c>IsValid</c> column) → <see cref="X_AD_Workflow.IsValid"/> compared with
/// <c>"Y"</c>; <c>Msg.getMsg</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>;
/// <c>AdempiereUserError</c> is ported in <see cref="Compiere.Util"/>; <c>throws Exception</c> has no C# counterpart
/// (see <see cref="SvrProcess.DoIt"/>).</para>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization). The Java field-name typo
/// <c>p_AD_Worlflow_ID</c> is kept verbatim so the port stays line-for-line.</para>
/// </remarks>
public class WorkflowValidate : SvrProcess
{
    /// <summary>The workflow to validate.</summary>
    private int p_AD_Worlflow_ID;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        p_AD_Worlflow_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        var wf = MWorkflow.Get(GetCtx(), p_AD_Worlflow_ID)!;
        log.Info("WF=" + wf);

        var msg = wf.Validate();
        wf.SaveEx();
        if (msg.Length > 0)
        {
            throw new AdempiereUserError(Msg.GetMsg(GetCtx(), "WorflowNotValid") + " - " + msg);
        }

        return wf.IsValid == "Y" ? "@OK@" : "@Error@";
    }   //	doIt
}   //	WorkflowValidate
