using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Services.Dsl;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process (Copy Window from other ASP).
/// Port of <c>org.spin.process.ASPCopyFromWindow</c> (98 Java lines); Java package <c>org.spin.process</c> →
/// C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; the generated base <see cref="ASPCopyFromWindowAbstract"/>, <see cref="MWindowCustom"/>,
/// <see cref="MTable"/>, <see cref="Query"/> and the <see cref="ProcessBuilder"/> DSL are ported.</para>
/// <para><b>Substitutions</b>: <c>prepare()</c>/<c>doIt()</c> → the ported
/// <see cref="Compiere.Process.SvrProcess.Prepare"/>/<see cref="Compiere.Process.SvrProcess.DoIt"/> overrides;
/// <c>List&lt;MTabCustom&gt;</c> → <see cref="MWindowCustom.GetTabs"/> returns the generated
/// <see cref="X_AD_TabCustom"/> rows (the ported <c>MWindowCustom</c> documents that its tab list is typed on the
/// generated base); the Java <c>Optional</c> + <c>stream().filter().findFirst()</c> idiom →
/// <see cref="Enumerable.FirstOrDefault{T}(IEnumerable{T},Func{T,bool})"/> with a null test.</para>
/// <para><b>Absent-class substitutions</b>: Java calls the static members through the concrete
/// <c>ASPCopyFromTab</c> (<c>getProcessId()</c>, <c>AD_TABCUSTOM_ID</c>), which is not ported; they are inherited from
/// the ported <see cref="ASPCopyFromTabAbstract"/> and are called there. Java's <c>MTabCustom.Table_ID</c> is the
/// generated <see cref="X_AD_TabCustom.Table_ID"/> constant.</para>
/// <para><b>Generated-base substitutions</b>: <c>setASP_Level_ID</c> is getter-only in
/// <see cref="X_AD_WindowCustom"/>, so it becomes <see cref="PO.Set_ValueOfColumn"/> with
/// <see cref="X_AD_WindowCustom.COLUMNNAME_ASP_Level_ID"/>; <c>setIsActive(false)</c> is the generated flag property
/// assigned <c>"N"</c> (ADempiere stores flags as Y/N); the Java raw <c>.&lt;PO&gt;list()</c> → <see cref="Query.List{T}"/>.</para>
/// </remarks>
public class ASPCopyFromWindow : ASPCopyFromWindowAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@AD_WindowCustom_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var fromCustomWindow = new MWindowCustom(GetCtx(), GetRecord_ID(), Get_TrxName());
        var toCustomWindow = new MWindowCustom(GetCtx(), 0, Get_TrxName());
        //	
        PO.CopyValues(fromCustomWindow, toCustomWindow, true);
        toCustomWindow.Set_ValueOfColumn(X_AD_WindowCustom.COLUMNNAME_ASP_Level_ID, GetLevelId());
        toCustomWindow.SaveEx();
        //	Copy Tabs
        List<X_AD_TabCustom> sourceTabs = fromCustomWindow.GetTabs();
        foreach (var targetTab in toCustomWindow.GetTabs())
        {
            X_AD_TabCustom? maybeSourceTab = sourceTabs
                .FirstOrDefault(sourceTab => sourceTab.AD_Tab_ID == targetTab.AD_Tab_ID);
            if (maybeSourceTab is not null)
            {
                ProcessBuilder
                    .Create(GetCtx())
                    .Process(ASPCopyFromTabAbstract.GetProcessId())
                    .WithoutTransactionClose()
                    .WithRecordId(X_AD_TabCustom.Table_ID, targetTab.AD_TabCustom_ID)
                    .WithParameter(ASPCopyFromTabAbstract.AD_TABCUSTOM_ID, maybeSourceTab.AD_TabCustom_ID)
                    .Execute(Get_TrxName());
            }
            else
            {
                targetTab.IsActive = "N"; //	setIsActive(false)
                targetTab.SaveEx();
            }
        }

        CopyTranslation(fromCustomWindow, toCustomWindow);
        return "Ok";
    }

    /// <summary>
    /// Copy translation from PO.
    /// </summary>
    /// <param name="source">Source record.</param>
    /// <param name="target">Target record.</param>
    private void CopyTranslation(PO source, PO target)
    {
        var tableName = source.Get_TableName() + "_Trl";
        var sourceTable = MTable.Get(GetCtx(), source.Get_Table_ID())!;
        if (!sourceTable.GetColumnsAsList().Any(column => column.IsTranslated()))
        {
            return;
        }

        foreach (var sourceTranslation in new Query(GetCtx(), tableName,
                     source.Get_KeyColumns()[0] + " = ?", Get_TrxName())
                 .SetParameters(source.GetID())
                 .List<PO>())
        {
            foreach (var targetTranslation in new Query(GetCtx(), tableName,
                         target.Get_KeyColumns()[0] + " = ? AND AD_Language = ?", Get_TrxName())
                     .SetParameters(target.GetID(), sourceTranslation.Get_ValueAsString("AD_Language"))
                     .List<PO>())
            {
                foreach (var translatedColumn in MTable.Get(GetCtx(), source.Get_Table_ID())!
                             .GetColumnsAsList()
                             .Where(column => column.IsTranslated()))
                {
                    targetTranslation.Set_ValueOfColumn(translatedColumn.GetColumnName(),
                        sourceTranslation.Get_Value(translatedColumn.GetColumnName()));
                }

                targetTranslation.SaveEx();
            }
        }
    }
}
