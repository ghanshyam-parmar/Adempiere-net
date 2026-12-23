using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Process;

namespace Compiere.Model;

/// <summary>
/// Process-parameter customization handler.
/// Line-for-line port of <c>org.compiere.model.MProcessParaCustom</c> (87 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>; <c>getCtx()</c>/<c>get_TrxName()</c> ->
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>serialVersionUID</c> is omitted (no Java
/// serialization).</para>
/// <para><b>Getter-only generated columns</b>: <c>AD_ProcessCustom_ID</c> and <c>AD_Process_Para_ID</c> have no setter
/// in <see cref="X_AD_ProcessParaCustom"/>, so Java's setters are written through
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> (house rule). The overridden <c>setAD_Process_Para_ID</c>
/// becomes the public <see cref="SetAD_Process_Para_ID"/> method.</para>
/// <para><b>Moved model</b>: <c>org.compiere.model.MProcessPara</c> is ported in namespace
/// <see cref="Compiere.Model.Process"/>, hence the <c>using</c> above; <c>MProcessPara.get</c> is the ported
/// <see cref="MProcessPara.Get"/>.</para>
/// </remarks>
public class MProcessParaCustom : X_AD_ProcessParaCustom
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_ProcessParaCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProcessParaCustom(IDictionary<string, object?> ctx, int AD_ProcessParaCustom_ID, string? trxName)
        : base(ctx, AD_ProcessParaCustom_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProcessParaCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create from parent.</summary>
    /// <param name="customProcess">custom process.</param>
    public MProcessParaCustom(MProcessCustom customProcess)
        : this(customProcess.GetCtx(), 0, customProcess.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_ProcessCustom_ID, customProcess.AD_ProcessCustom_ID); //	setAD_ProcessCustom_ID
    }

    /// <summary>Set Process Parameter id (Java's <c>setAD_Process_Para_ID</c> override).</summary>
    /// <param name="processParaId">process parameter.</param>
    public void SetAD_Process_Para_ID(int processParaId)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Process_Para_ID, processParaId); //	super.setAD_Process_Para_ID (processParaId)
        if (processParaId > 0)
        {
            MProcessPara? processParameter = MProcessPara.Get(GetCtx(), processParaId);
            if (processParameter is not null)
            {
                SetProcessParameter(processParameter);
            }
        }
    }

    /// <summary>
    /// Copy all values from custom parameter. Note that if the current custom parameter already exists then the
    /// referenced parameter is kept.
    /// </summary>
    /// <param name="customParameter">custom parameter.</param>
    public void OverwriteValuesFromCustomParameter(MProcessParaCustom customParameter)
    {
        if (AD_ProcessParaCustom_ID == 0)
        {
            throw new AdempiereException("Use default constructor based on other custom parameter");
        }

        int parameterId = AD_Process_Para_ID;
        int customProcessId = AD_ProcessCustom_ID;
        PO.CopyValues(customParameter, this);
        IsActive = customParameter.IsActive;
        Set_ValueOfColumn(COLUMNNAME_AD_ProcessCustom_ID, customProcessId); //	set_ValueNoCheck (own record)
        Set_ValueOfColumn(COLUMNNAME_AD_Process_Para_ID, parameterId); //	set_ValueNoCheck (own record)
    }

    /// <summary>Set Process Parameter.</summary>
    /// <param name="processParameter">process parameter.</param>
    public void SetProcessParameter(MProcessPara processParameter)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Process_Para_ID, processParameter.AD_Process_Para_ID); //	super.setAD_Process_Para_ID
        IsActive = processParameter.IsActive;
        SeqNo = processParameter.SeqNo;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MProcessParaCustom [getAD_ProcessCustom_ID()=" + AD_ProcessCustom_ID + ", getAD_Process_Para_ID()="
            + AD_Process_Para_ID + ", getName()=" + Name + "]";
    }
}
