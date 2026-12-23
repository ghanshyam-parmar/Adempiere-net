using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Role</c> record with all of its access rows and included roles.
/// Port of <c>org.adempiere.pipo.handler.RoleElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item>The typed <c>Query.list()</c> calls become <see cref="Query.List{T}"/> on the ported access models
/// (<see cref="MRoleOrgAccess"/>, <see cref="MUserRoles"/>, <see cref="MProcessAccess"/>,
/// <see cref="MWindowAccess"/>, <see cref="MFormAccess"/>, <see cref="MWorkflowAccess"/>,
/// <see cref="MTableAccess"/>, <see cref="MColumnAccess"/>, <see cref="MRecordAccess"/>) and on the generated
/// <see cref="X_AD_Browse_Access"/>, <see cref="X_AD_Task_Access"/>, <see cref="X_AD_Dashboard_Access"/>,
/// <see cref="X_AD_Document_Action_Access"/> and <see cref="X_AD_Role_Included"/> rows, which are the same records
/// the Java models wrap.</item>
/// <item><c>MRole.get(ctx, roleId)</c> is ported as <see cref="MRole.Get(IDictionary{string, object?}, int)"/>
/// (the two-argument overload with the same id lookup).</item>
/// </list>
/// </remarks>
public class RoleElementHandler : GenericPOHandler
{
    /// <summary>Create the role element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        var roleId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Role_ID);
        packOut.CreateGenericPO(document, I_AD_Role.Table_ID, roleId, true, null);
        //	Org Access
        var orgAccessList = new Query(ctx, I_AD_Role_OrgAccess.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MRoleOrgAccess>();
        foreach (var access in orgAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	User Access
        var userAccessList = new Query(ctx, I_AD_User_Roles.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MUserRoles>();
        foreach (var access in userAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Process Access
        var processAccessList = new Query(ctx, I_AD_Process_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MProcessAccess>();
        foreach (var access in processAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Window Access
        var windowAccessList = new Query(ctx, I_AD_Window_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MWindowAccess>();
        foreach (var access in windowAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Form Access
        var formAccessList = new Query(ctx, I_AD_Form_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MFormAccess>();
        foreach (var access in formAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Browse Access
        var browseAccessList = new Query(ctx, I_AD_Browse_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<X_AD_Browse_Access>();
        foreach (var access in browseAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Task Access
        var taskAccessList = new Query(ctx, I_AD_Task_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<X_AD_Task_Access>();
        foreach (var access in taskAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Dashboard Access
        var dashboardAccessList = new Query(ctx, I_AD_Dashboard_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<X_AD_Dashboard_Access>();
        foreach (var access in dashboardAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Workflow Access
        var workflowAccessList = new Query(ctx, I_AD_Workflow_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MWorkflowAccess>();
        foreach (var access in workflowAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Document Action Access
        var documentActionAccessList = new Query(ctx, I_AD_Document_Action_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<X_AD_Document_Action_Access>();
        foreach (var access in documentActionAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Include Role Access
        var includeRoleAccessList = new Query(ctx, I_AD_Role_Included.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<X_AD_Role_Included>();
        foreach (var access in includeRoleAccessList)
        {
            var includedRole = MRole.Get(ctx, access.Included_Role_ID);
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, includedRole, true, null);
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Table Access
        var tableAccessList = new Query(ctx, I_AD_Table_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .List<MTableAccess>();
        foreach (var access in tableAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Column Access
        var columnAccessList = new Query(Env.GetCtx(), I_AD_Column_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .SetOnlyActiveRecords(true)
            .List<MColumnAccess>();
        foreach (var access in columnAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }

        //	Record Access
        var recordAccessList = new Query(Env.GetCtx(), I_AD_Record_Access.Table_Name, "AD_Role_ID = ?", null)
            .SetParameters(roleId)
            .SetOnlyActiveRecords(true)
            .List<MRecordAccess>();
        foreach (var access in recordAccessList)
        {
            packOut.GetGenericPOHandler().SetIgnoreWhenSaveError(true);
            packOut.GetGenericPOHandler().SetIgnoreWhenMissingMandatoryReference(true);
            packOut.CreateGenericPO(document, access);
        }
    }
}
