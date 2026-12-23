using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Copy Process from other ASP, used for the (SBP_ASPCopyFromProcess) process.
/// Port of <c>org.spin.process.ASPCopyProcessFrom</c> (89 Java lines) plus its generated parent
/// <c>org.spin.process.ASPCopyProcessFromAbstract</c> (52 Java lines, ported in
/// <see cref="ASPCopyProcessFromAbstract"/>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → a plain <see cref="int"/> (the stream
/// pipeline runs sequentially); <c>getSelectionKeys().forEach(...)</c> → <c>foreach</c>;
/// <c>Optional.ofNullable(x).ifPresent(...)</c> → a <see langword="null"/> check;
/// <c>stream().filter(...).findFirst()</c> → <see cref="System.Linq.Enumerable.FirstOrDefault{T}(IEnumerable{T},Func{T,bool})"/>;
/// <c>PO.copyValues</c> → <see cref="PO.CopyValues(PO,PO)"/>; <c>getTable_ID()</c> →
/// <see cref="SvrProcess.GetTable_ID"/>; <c>getRecord_ID()</c> → <see cref="SvrProcess.GetRecord_ID"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/>/<see cref="SvrProcess.Get_TrxName"/>.</para>
/// <para>Generated-base substitutions:</para>
/// <list type="bullet">
/// <item><c>MProcessCustom.ASP_Level_ID</c> is a getter-only property in the port, so
/// Java's <c>setASP_Level_ID</c> is written with the public <see cref="PO.Set_ValueOfColumn(string?,object?)"/> and the
/// generated column-name constant — never the protected <c>Set_ValueNoCheck</c> of another instance. The settable
/// <c>AD_Role_ID</c>/<c>AD_User_ID</c> properties map one-to-one to the Java generated setters.</item>
/// <item><c>MProcessCustom.getParameters()</c>: the ported <see cref="MProcessCustom.GetParameters"/> returns the
/// generated <see cref="X_AD_ProcessParaCustom"/> rows (the port documents its <c>MProcessParaCustom</c> list as an
/// absent-model gap). The inner overwrite therefore re-wraps the two matched rows by id with
/// <see cref="MProcessParaCustom"/> — the same rows and the same
/// <see cref="MProcessParaCustom.OverwriteValuesFromCustomParameter"/> call the Java code performs on its typed list,
/// keeping the id/column values untouched. <c>setIsActive(false)</c> is the Y/N-string <c>IsActive</c> property
/// (house rule), while <c>getAD_Process_Para_ID()</c> is the generated property read unchanged.</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class ASPCopyProcessFrom : ASPCopyProcessFromAbstract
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
        foreach (var customProcessId in GetSelectionKeys()!)
        {
            var fromCustomProcess = new MProcessCustom(GetCtx(), customProcessId, Get_TrxName());
            var toCustomProcess = new MProcessCustom(GetCtx(), 0, Get_TrxName());
            //	Copy all
            PO.CopyValues(fromCustomProcess, toCustomProcess);
            if (GetTable_ID() == I_ASP_Level.Table_ID)
            {
                toCustomProcess.Set_ValueOfColumn(X_AD_ProcessCustom.COLUMNNAME_ASP_Level_ID, GetRecord_ID());
            }
            else if (GetTable_ID() == I_AD_Role.Table_ID)
            {
                toCustomProcess.AD_Role_ID = GetRecord_ID();
            }
            else if (GetTable_ID() == I_AD_User.Table_ID)
            {
                toCustomProcess.AD_User_ID = GetRecord_ID();
            }
            toCustomProcess.SaveEx();
            //	Copy Parameters
            List<X_AD_ProcessParaCustom> fromParameterList = fromCustomProcess.GetParameters();
            List<X_AD_ProcessParaCustom> toParameterList = toCustomProcess.GetParameters();
            if (fromParameterList is not null
                && fromParameterList.Count != 0)
            {
                //	Set default to old parameters
                foreach (var parameter in toParameterList)
                {
                    parameter.IsActive = "N";
                    parameter.SaveEx();
                }
                //	Set
                foreach (var fromParameter in fromParameterList)
                {
                    var maybeCustomParameter = toParameterList
                        .FirstOrDefault(toParameter => toParameter.AD_Process_Para_ID == fromParameter.AD_Process_Para_ID);
                    if (maybeCustomParameter is not null)
                    {
                        //	Java: parameterToOverwrite is an MProcessParaCustom row of the same list
                        var parameterToOverwrite = new MProcessParaCustom(GetCtx(),
                            maybeCustomParameter.AD_ProcessParaCustom_ID, Get_TrxName());
                        var customParameter = new MProcessParaCustom(GetCtx(),
                            fromParameter.AD_ProcessParaCustom_ID, Get_TrxName());
                        parameterToOverwrite.OverwriteValuesFromCustomParameter(customParameter);
                        parameterToOverwrite.SaveEx();
                        counter++;
                    }
                }
            }
        }

        return "@Update@: " + counter;
    }
}
