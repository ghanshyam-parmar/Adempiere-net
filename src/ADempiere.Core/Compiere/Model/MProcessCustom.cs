using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Process;

namespace Compiere.Model;

/// <summary>
/// Process customization handler.
/// Line-for-line port of <c>org.compiere.model.MProcessCustom</c> (82 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage16</c>.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>; <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>;
/// <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Reference-list constant</b>: the generated Java <c>X_AD_ProcessCustom.HIERARCHYTYPE_Overwrite</c> (<c>"O"</c>) is
/// not emitted by the C# generator, so it is redeclared privately with the identical Java value.</para>
/// <para><b>Absent model — <c>MProcessParaCustom</c></b>: the process-parameter customization model is not ported, so
/// <see cref="GetParameters"/> returns the generated <see cref="X_AD_ProcessParaCustom"/> rows from the same query, and
/// <see cref="AfterSave"/> creates the generated row and sets the columns that the Java
/// <c>MProcessParaCustom(customProcess)</c> constructor and <c>setProcessParameter(parameter)</c> set:
/// <c>AD_ProcessCustom_ID</c>, <c>AD_Process_Para_ID</c>, <c>IsActive</c> and <c>SeqNo</c> (read from the same
/// <c>AD_Process_Para</c> row). No column is invented; the calls can be rebased once <c>MProcessParaCustom</c> is
/// ported.</para>
/// <para><b>Generated-base substitutions</b>: <c>AD_Process_ID</c> and <c>AD_ProcessCustom_ID</c> are getter-only
/// properties in <see cref="X_AD_ProcessCustom"/>, so Java's <c>setAD_Process_ID</c> override is the public
/// <see cref="SetAD_Process_ID"/> writing through <see cref="PO.Set_ValueOfColumn(string?, object?)"/>;
/// <c>setShowHelp(null)</c> is the generated property setter. <c>MProcess.get/getParametersAsList</c> are the ported
/// <see cref="MProcess.Get"/> and <see cref="MProcess.GetParametersAsList()"/>.</para>
/// </remarks>
public class MProcessCustom : X_AD_ProcessCustom
{
    /// <summary>Hierarchy type: overwrite (Java's <c>HIERARCHYTYPE_Overwrite</c>).</summary>
    private const string HIERARCHYTYPE_Overwrite = "O";

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_ProcessCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProcessCustom(IDictionary<string, object?> ctx, int AD_ProcessCustom_ID, string? trxName)
        : base(ctx, AD_ProcessCustom_ID, trxName)
    {
        ShowHelp = null; //	setShowHelp (null)
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProcessCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Set Process (Java's <c>setAD_Process_ID</c> override).</summary>
    /// <param name="processId">process.</param>
    public void SetAD_Process_ID(int processId)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Process_ID, processId); //	super.setAD_Process_ID
        if (processId > 0)
        {
            MProcess process = MProcess.Get(GetCtx(), processId);
            SetIsActive(process.IsActive == "Y"); //	setIsActive (process.isActive())
        }
    }

    /// <summary>Get parameters for it.</summary>
    /// <returns>custom process parameters.</returns>
    public List<X_AD_ProcessParaCustom> GetParameters()
    {
        //	Get
        return new Query(GetCtx(), X_AD_ProcessParaCustom.Table_Name,
                COLUMNNAME_AD_ProcessCustom_ID + " = ?", Get_TrxName())
            .SetParameters(AD_ProcessCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_ProcessParaCustom>();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord
            && !global::Compiere.Util.Util.IsEmpty(HierarchyType)
            && HierarchyType!.Equals(HIERARCHYTYPE_Overwrite)
            && AD_Process_ID > 0)
        {
            MProcess process = MProcess.Get(GetCtx(), AD_Process_ID);
            foreach (var parameter in process.GetParametersAsList())
            {
                //	Absent MProcessParaCustom: generated row + the columns setProcessParameter sets
                var customProcessParameter = new X_AD_ProcessParaCustom(GetCtx(), 0, Get_TrxName());
                customProcessParameter.Set_ValueOfColumn(X_AD_ProcessParaCustom.COLUMNNAME_AD_ProcessCustom_ID,
                    AD_ProcessCustom_ID);
                customProcessParameter.Set_ValueOfColumn(X_AD_ProcessParaCustom.COLUMNNAME_AD_Process_Para_ID,
                    parameter.AD_Process_Para_ID);
                customProcessParameter.IsActive = parameter.IsActive;
                customProcessParameter.SeqNo = parameter.SeqNo;
                customProcessParameter.SaveEx();
            }
        }
        return true;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MProcessCustom [getAD_ProcessCustom_ID()=" + AD_ProcessCustom_ID + ", getAD_Process_ID()="
            + AD_Process_ID + ", getAD_Role_ID()=" + AD_Role_ID + ", getAD_User_ID()=" + AD_User_ID
            + ", getASP_Level_ID()=" + ASP_Level_ID + "]";
    }
}
