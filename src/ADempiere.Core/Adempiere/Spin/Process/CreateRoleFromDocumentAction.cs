using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process (Create from Document Actions): grants a role the selected document actions.
/// Port of <c>org.spin.process.CreateRoleFromDocumentAction</c> (96 Java lines); Java package
/// <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; the generated base <see cref="CreateRoleFromDocumentActionAbstract"/>,
/// <see cref="MRefList"/>, <see cref="Query"/> and the <see cref="DocAction"/> reference constants are ported.</para>
/// <para><b>Substitutions</b>: <c>prepare()</c>/<c>doIt()</c> → the ported
/// <see cref="Compiere.Process.SvrProcess.Prepare"/>/<see cref="Compiere.Process.SvrProcess.DoIt"/> overrides;
/// <c>getSelectionKeys()</c> is a <see cref="List{T}"/>? in the port, so the Java stream/forEach becomes a
/// <see langword="foreach"/> over <c>GetSelectionKeys() ?? []</c>; <c>java.util.concurrent.atomic.AtomicInteger</c> →
/// an <see cref="int"/> passed by <see langword="ref"/> (it only counts inside this one method chain); the Java
/// generic call <c>.&lt;MRefList&gt;list()</c> → <see cref="Query.List{T}"/>; the Java raw <c>.list()</c> →
/// <c>List&lt;PO&gt;</c>.</para>
/// <para><b>Generated-base substitution</b>: all three columns written on
/// <see cref="X_AD_Document_Action_Access"/> (<c>AD_Role_ID</c>, <c>C_DocType_ID</c>, <c>AD_Ref_List_ID</c>) are
/// getter-only in the generated model, so Java's generated setters become
/// <see cref="PO.Set_ValueOfColumn"/> with the generated <c>COLUMNNAME_*</c> constants (the same columns are written,
/// exactly as the ported <c>MBrowseFieldCustom</c>/<c>MBrowseCustom</c> do for the same reason).</para>
/// </remarks>
public class CreateRoleFromDocumentAction : CreateRoleFromDocumentActionAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@AD_Role_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var documentActionsProcessed = 0;
        List<MRefList> actionsList = GetActions();
        foreach (var documentTypeId in GetSelectionKeys() ?? [])
        {
            //	Process Document Action
            DeletePreviousDocumentActions(documentTypeId);
            foreach (var action in actionsList)
            {
                if (GetSelectionAsBoolean(documentTypeId, "IsSelected_" + action.AD_Ref_List_ID))
                {
                    ProcessDocumentActionAccess(documentTypeId, action.AD_Ref_List_ID,
                        ref documentActionsProcessed);
                }
            }
        }

        return "@DocAction@ @Processed@ " + documentActionsProcessed;
    }

    /// <summary>
    /// Process document action.
    /// </summary>
    /// <param name="documentTypeId">Document type id.</param>
    /// <param name="actionToAdd">Reference list (document action) id.</param>
    /// <param name="actionsProcessed">Processed counter.</param>
    private void ProcessDocumentActionAccess(int documentTypeId, int actionToAdd, ref int actionsProcessed)
    {
        var access = new X_AD_Document_Action_Access(GetCtx(), 0, Get_TrxName());
        access.Set_ValueOfColumn(X_AD_Document_Action_Access.COLUMNNAME_AD_Role_ID, GetRecord_ID());
        access.Set_ValueOfColumn(X_AD_Document_Action_Access.COLUMNNAME_C_DocType_ID, documentTypeId);
        access.Set_ValueOfColumn(X_AD_Document_Action_Access.COLUMNNAME_AD_Ref_List_ID, actionToAdd);
        access.SaveEx();
        actionsProcessed++;
    }

    /// <summary>
    /// Get actions to process.
    /// </summary>
    /// <returns>The document-action reference-list rows.</returns>
    private List<MRefList> GetActions()
    {
        return new Query(GetCtx(), I_AD_Ref_List.Table_Name,
                I_AD_Ref_List.COLUMNNAME_AD_Reference_ID + " = ?", Get_TrxName())
            .SetParameters(DocAction.AD_REFERENCE_ID)
            .List<MRefList>();
    }

    /// <summary>
    /// Delete previous document actions.
    /// </summary>
    /// <param name="documentTypeId">Document type id.</param>
    private void DeletePreviousDocumentActions(int documentTypeId)
    {
        foreach (var documentActionAccess in new Query(GetCtx(), I_AD_Document_Action_Access.Table_Name,
                     "C_DocType_ID = ? AND AD_Role_ID= ?", Get_TrxName())
                 .SetParameters(documentTypeId, GetRecord_ID())
                 .List<PO>())
        {
            documentActionAccess.Delete(true);
        }
    }
}
