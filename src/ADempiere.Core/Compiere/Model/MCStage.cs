using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// CMS container stage (content management).
/// Port of <c>org.compiere.model.MCStage</c>.
/// </summary>
/// <remarks>
/// Documented substitution: the generated <c>X_*</c> classes do not emit Java's static <c>getAllIDs</c>, so the
/// element/template-table lookups use <see cref="DB.GetIDsEx"/> with the same SQL.
/// </remarks>
public class MCStage : X_CM_CStage
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCStage));

    private MWebProject? m_project;

    /// <summary>The stages of a web project, ordered by id.</summary>
    public static MCStage[] GetStages(MWebProject project)
    {
        var list = new List<MCStage>();
        const string Sql = "SELECT * FROM CM_CStage WHERE CM_WebProject_ID=? ORDER BY CM_CStage_ID";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [project.Get_ValueAsInt(project.GetColumnIndex("CM_WebProject_ID"))], project.Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MCStage(project.GetCtx(), reader, project.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>Loads a stage by ID.</summary>
    public MCStage(IDictionary<string, object?> ctx, int cmCStageId, string? trxName = null)
        : base(ctx, cmCStageId, trxName)
    {
        if (cmCStageId == 0)
        {
            IsValid = "N";
            Set_ValueNoCheck("IsModified", "N");
            IsSecure = "N";
            Set_ValueNoCheck("IsSummary", "N");
            IsIndexed = "N";
        }
    }

    /// <summary>Creates a stage from the current reader row.</summary>
    public MCStage(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the stage's relative URL, keeping only the last path segment.</summary>
    public void SetRelativeURL(string? relativeUrl)
    {
        if (relativeUrl is not null)
        {
            if (relativeUrl.EndsWith('/'))
            {
                relativeUrl = relativeUrl[..^1];
            }

            var index = relativeUrl.LastIndexOf('/');
            if (index != -1)
            {
                relativeUrl = relativeUrl[(index + 1)..];
            }
        }

        RelativeURL = relativeUrl;
    }

    /// <summary>The web project of the stage.</summary>
    public MWebProject GetWebProject()
    {
        m_project ??= MWebProject.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("CM_WebProject_ID")));
        return m_project;
    }

    /// <summary>The stage tree id of the web project.</summary>
    public int GetAD_Tree_ID()
        => GetWebProject().Get_ValueAsInt(GetWebProject().GetColumnIndex("AD_TreeCMS_ID"));

    /// <inheritdoc />
    public override string ToString() => "MCStage[" + GetID() + "-" + Name + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Length > 0 if not (binary, image, text long).
        if ((IsSummary != "Y" || "L".Equals(ContainerType))
            && Get_ValueAsInt(GetColumnIndex("CM_Template_ID")) == 0)
        {
            s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "Template"));
            return false;
        }

        // On modification set IsModified.
        if (Is_ValueChanged("IsModified"))
        {
            Set_ValueNoCheck("IsModified", "Y");
        }

        // Validate.
        SetRelativeURL(RelativeURL);
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        // If not summary node check whether all elements and template-table records exist.
        if (IsSummary != "Y")
        {
            CheckElements();
            CheckTemplateTable();
        }

        // Documented gap: Java inserts the AD_TreeNodeCMS row here; that block is commented out upstream, so no
        // tree node is created (the upstream code path is preserved).
        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        //
        var sb = new System.Text.StringBuilder("DELETE FROM AD_TreeNodeCMS ")
            .Append(" WHERE Node_ID=").Append(Get_IDOld())
            .Append(" AND AD_Tree_ID=").Append(GetAD_Tree_ID());
        var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
        if (no > 0)
        {
            s_log.Fine("#" + no + " - TreeType=CMS");
        }
        else
        {
            s_log.Warning("#" + no + " - TreeType=CMS");
        }

        return no > 0;
    }

    /// <summary>Validation hook (Java returns an empty string).</summary>
    public string ValidateStage() => "";

    /// <summary>Ensures the stage elements of the template exist.</summary>
    protected bool CheckElements()
    {
        var thisTemplate = new X_CM_Template(GetCtx(), Get_ValueAsInt(GetColumnIndex("CM_Template_ID")),
            Get_TrxName());
        var thisElementList = new System.Text.StringBuilder(thisTemplate.Elements ?? "");
        while (thisElementList.ToString().Contains('\n'))
        {
            var index = thisElementList.ToString().IndexOf('\n');
            var thisElement = thisElementList.ToString()[..index];
            thisElementList.Remove(0, index + 1);
            CheckElement(thisElement);
        }

        CheckElement(thisElementList.ToString());
        return true;
    }

    /// <summary>Creates a missing stage element.</summary>
    protected void CheckElement(string? elementName)
    {
        var sql = "SELECT CM_CStage_Element_ID FROM CM_CStage_Element WHERE CM_CStage_ID=" + GetID()
                  + " AND Name like '" + elementName + "'";
        var tableKeys = DB.GetIDsEx(Get_TrxName(), sql);
        if (tableKeys.Length == 0)
        {
            // Documented substitution: the generated X_ classes expose no cross-instance setter for the CM_CStage_ID
            // foreign key, so the missing element row is inserted directly (same columns as Java's PO save).
            const string Insert = "INSERT INTO CM_CStage_Element "
                                  + "(AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,CM_CStage_ID,Name,ContentHTML) "
                                  + "VALUES (?,0,'Y',SysDate,0,SysDate,0,?,?,' ')";
            DB.ExecuteUpdate(Insert, [AD_Client_ID, GetID(), elementName], Get_TrxName());
        }
    }

    /// <summary>Ensures the template-table rows of the stage exist.</summary>
    protected bool CheckTemplateTable()
    {
        var sql = "SELECT CM_TemplateTable_ID FROM CM_TemplateTable WHERE CM_Template_ID="
                  + Get_ValueAsInt(GetColumnIndex("CM_Template_ID"));
        var tableKeys = DB.GetIDsEx(Get_TrxName(), sql);
        foreach (var tableKey in tableKeys)
        {
            var thisTemplateTable = new X_CM_TemplateTable(GetCtx(), tableKey, Get_TrxName());
            var existingKeys = DB.GetIDsEx(Get_TrxName(),
                "SELECT CM_CStageTTable_ID FROM CM_CStageTTable WHERE CM_TemplateTable_ID="
                + thisTemplateTable.GetID());
            if (existingKeys.Length == 0)
            {
                // Documented substitution: direct insert because the FKs are not writable on the generated X_ class.
                const string Insert = "INSERT INTO CM_CStageTTable "
                                      + "(AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,CM_CStage_ID,CM_TemplateTable_ID,Name,Description,OtherClause,WhereClause) "
                                      + "VALUES (?,0,'Y',SysDate,0,SysDate,0,?,?,?,?,?,?)";
                DB.ExecuteUpdate(Insert,
                    [
                        AD_Client_ID, GetID(), thisTemplateTable.GetID(),
                        thisTemplateTable.Name, thisTemplateTable.Description,
                        thisTemplateTable.OtherClause, thisTemplateTable.WhereClause
                    ], Get_TrxName());
            }
        }

        return true;
    }
}
