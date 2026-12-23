using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process (Copy Browser from other ASP).
/// Port of <c>org.spin.process.ASPCopyBrowserFrom</c> (89 Java lines); Java package <c>org.spin.process</c> →
/// C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; the generated base <see cref="ASPCopyBrowserFromAbstract"/> and the used models
/// (<see cref="MBrowseCustom"/>, <see cref="MBrowseFieldCustom"/>, <see cref="PO"/>) are ported.</para>
/// <para><b>Substitutions</b>: <c>prepare()</c>/<c>doIt()</c> → the ported
/// <see cref="Compiere.Process.SvrProcess.Prepare"/>/<see cref="Compiere.Process.SvrProcess.DoIt"/> overrides;
/// <c>getSelectionKeys()</c> is a <see cref="List{T}"/>? in the port, so Java's stream/forEach becomes a
/// <see langword="foreach"/> over <c>GetSelectionKeys() ?? []</c>; <c>java.util.Optional</c> +
/// <c>stream().filter().findFirst()</c> → <see cref="Enumerable.FirstOrDefault{T}(IEnumerable{T},Func{T,bool})"/> with a
/// null test (the same "present" test); <c>java.util.concurrent.atomic.AtomicInteger</c> → a local
/// <see cref="int"/> counter, because it never crosses a method boundary.</para>
/// <para><b>Generated-base substitution</b>: <c>setASP_Level_ID</c> is getter-only in
/// <see cref="X_AD_BrowseCustom"/>, so the ASP-level write is <see cref="PO.Set_ValueOfColumn"/> with the generated
/// <see cref="X_AD_BrowseCustom.COLUMNNAME_ASP_Level_ID"/> (the same columns are written; <c>AD_Role_ID</c> and
/// <c>AD_User_ID</c> keep their generated property setters). <c>setIsDisplayed(false)</c> is the generated flag
/// property assigned <c>"N"</c> (ADempiere stores flags as Y/N). <c>I_ASP_Level/I_AD_Role/I_AD_User.Table_ID</c> are
/// the generated constants of the ported <c>Adempiere.Core.Domains.Models</c> interfaces.</para>
/// </remarks>
public class ASPCopyBrowserFrom : ASPCopyBrowserFromAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@Record_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var counter = 0;
        foreach (var customBrowseId in GetSelectionKeys() ?? [])
        {
            var fromCustomBrowse = new MBrowseCustom(GetCtx(), customBrowseId, Get_TrxName());
            var toCustomBrowse = new MBrowseCustom(GetCtx(), 0, Get_TrxName());
            //	Copy all
            PO.CopyValues(fromCustomBrowse, toCustomBrowse);
            if (GetTable_ID() == I_ASP_Level.Table_ID)
            {
                toCustomBrowse.Set_ValueOfColumn(X_AD_BrowseCustom.COLUMNNAME_ASP_Level_ID, GetRecord_ID());
            }
            else if (GetTable_ID() == I_AD_Role.Table_ID)
            {
                toCustomBrowse.AD_Role_ID = GetRecord_ID();
            }
            else if (GetTable_ID() == I_AD_User.Table_ID)
            {
                toCustomBrowse.AD_User_ID = GetRecord_ID();
            }

            toCustomBrowse.SaveEx();
            //	Copy fields
            List<MBrowseFieldCustom> fromFieldList = fromCustomBrowse.GetFields();
            List<MBrowseFieldCustom> toFieldList = toCustomBrowse.GetFields();
            if (fromFieldList is not null
                && fromFieldList.Count != 0)
            {
                //	Set default to old parameters
                foreach (var parameter in toFieldList)
                {
                    parameter.IsDisplayed = "N"; //	setIsDisplayed(false)
                    parameter.SaveEx();
                }

                //	Set
                foreach (var fromField in fromFieldList)
                {
                    MBrowseFieldCustom? maybeCustomField = toFieldList
                        .FirstOrDefault(toField => toField.AD_Browse_Field_ID == fromField.AD_Browse_Field_ID);
                    if (maybeCustomField is not null)
                    {
                        var fieldToOverwrite = maybeCustomField;
                        fieldToOverwrite.OverwriteValuesFromCustomField(fromField);
                        fieldToOverwrite.SaveEx();
                        counter++;
                    }
                }
            }
        }

        return "@Update@: " + counter;
    }
}
