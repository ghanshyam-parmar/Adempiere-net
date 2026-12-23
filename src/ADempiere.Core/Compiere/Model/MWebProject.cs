using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Web-project definition; creates its four content trees on first save.
/// Port of <c>org.compiere.model.MWebProject</c>.
/// </summary>
public class MWebProject : X_CM_WebProject
{
    private static readonly CCache<int, MWebProject> s_cache = new("CM_WebProject", 5);

    /// <summary>The cached web project.</summary>
    public static MWebProject Get(IDictionary<string, object?> ctx, int cmWebProjectId)
    {
        var cached = s_cache.Get(cmWebProjectId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MWebProject(ctx, cmWebProjectId, null);
        if (retValue.GetID() == cmWebProjectId)
        {
            s_cache.Put(cmWebProjectId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a web project by ID.</summary>
    public MWebProject(IDictionary<string, object?> ctx, int cmWebProjectId, string? trxName = null)
        : base(ctx, cmWebProjectId, trxName)
    {
    }

    /// <summary>Creates a web project from the current reader row.</summary>
    public MWebProject(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Create trees.
        if (newRecord)
        {
            var tree = new MTree(GetCtx(), Name + MTree.TREETYPE_CMContainer, MTree.TREETYPE_CMContainer,
                Get_TrxName());
            if (!tree.Save())
            {
                return false;
            }

            Set_ValueNoCheck("AD_TreeCMC_ID", tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")));
            //
            tree = new MTree(GetCtx(), Name + MTree.TREETYPE_CMContainerStage, MTree.TREETYPE_CMContainerStage,
                Get_TrxName());
            if (!tree.Save())
            {
                return false;
            }

            Set_ValueNoCheck("AD_TreeCMS_ID", tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")));
            //
            tree = new MTree(GetCtx(), Name + MTree.TREETYPE_CMTemplate, MTree.TREETYPE_CMTemplate, Get_TrxName());
            if (!tree.Save())
            {
                return false;
            }

            Set_ValueNoCheck("AD_TreeCMT_ID", tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")));
            //
            tree = new MTree(GetCtx(), Name + MTree.TREETYPE_CMMedia, MTree.TREETYPE_CMMedia, Get_TrxName());
            if (!tree.Save())
            {
                return false;
            }

            Set_ValueNoCheck("AD_TreeCMM_ID", tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")));
        }

        return true;
    }
}
