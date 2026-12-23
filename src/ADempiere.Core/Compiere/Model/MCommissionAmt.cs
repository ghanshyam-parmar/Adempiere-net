using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Commission run amount (per commission line and sales representative).
/// Port of <c>org.compiere.model.MCommissionAmt</c> (156 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>saveEx</c> -&gt; <see cref="PO.SaveEx()"/>.</para>
/// <para><c>C_CommissionRun_ID</c>/<c>C_CommissionLine_ID</c> are read-only on the generated class, so the Java
/// setters become <c>PO.set_Value</c> calls on this instance.</para>
/// </remarks>
public class MCommissionAmt : X_C_CommissionAmt
{
    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCommissionAmtId">Commission amount or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionAmt(IDictionary<string, object?> ctx, int cCommissionAmtId, string? trxName = null)
        : base(ctx, cCommissionAmtId, trxName)
    {
        if (cCommissionAmtId == 0)
        {
            //	setC_CommissionRun_ID (0);
            //	setC_CommissionLine_ID (0);
            ActualQty = 0m;
            CommissionAmt = 0m;
            ConvertedAmt = 0m;
        }
    }	//	MCommissionAmt

    /// <summary>Parent constructor.</summary>
    /// <param name="run">Parent run.</param>
    /// <param name="cCommissionLineId">Commission line.</param>
    public MCommissionAmt(MCommissionRun run, int cCommissionLineId)
        : this(run.GetCtx(), 0, run.Get_TrxName())
    {
        SetClientOrg(run);
        Set_Value(COLUMNNAME_C_CommissionRun_ID, run.C_CommissionRun_ID);
        Set_Value(COLUMNNAME_C_CommissionLine_ID, cCommissionLineId);
    }	//	MCommissionAmt

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionAmt(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }	//	MCommissionAmt

    /// <summary>Get the details.</summary>
    /// <returns>Array of details.</returns>
    public MCommissionDetail[] GetDetails()
    {
        const string WhereClause = X_C_CommissionDetail.COLUMNNAME_C_CommissionAmt_ID + "=?";
        var list = new Query(GetCtx(), X_C_CommissionDetail.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_CommissionAmt_ID)
            .List<MCommissionDetail>();
        return [.. list];
    }	//	getDetails

    /// <summary>Calculate the commission totals from the details.</summary>
    public void UpdateCommissionAmount()
    {
        var totalConvertedAmt = 0m;
        var totalActualQty = 0m;
        var totalCommissionAmt = 0m;
        //	Iterate it
        foreach (var detail in GetDetails())
        {
            //	Set totals
            totalConvertedAmt += detail.ConvertedAmt ?? 0m;
            totalActualQty += detail.ActualQty ?? 0m;
            totalCommissionAmt += detail.CommissionAmt ?? 0m;
        }

        //	Set Totals to model
        ConvertedAmt = totalConvertedAmt;
        ActualQty = totalActualQty;
        CommissionAmt = totalCommissionAmt;
    }	//	calculateCommission

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!newRecord)
        {
            UpdateRunHeader();
        }

        return success;
    }	//	afterSave

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            UpdateRunHeader();
        }

        return success;
    }	//	afterDelete

    /// <summary>Update the amount header (the commission run).</summary>
    private void UpdateRunHeader()
    {
        var run = new MCommissionRun(GetCtx(), C_CommissionRun_ID, Get_TrxName());
        run.UpdateFromAmt();
        run.SaveEx();
    }	//	updateRunHeader
}	//	MCommissionAmt
