using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Landed Cost Model.
/// Line-for-line port of <c>org.compiere.model.MLandedCost</c> (173 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with
/// <see cref="SqlStatement.ExecuteReader"/>; <c>java.util.ArrayList</c> → <see cref="List{T}"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// the inherited <c>log</c> field → the private <see cref="s_log"/> logger (no instance logger on <see cref="PO"/>).</para>
/// <para>Generated-base surrogate: <c>LANDEDCOSTDISTRIBUTION_Quantity</c> is declared by Java's generated
/// <c>X_C_LandedCost</c> only (the C# generator does not emit reference-list constants), so the identical value
/// (<c>"Q"</c>) is declared here under the same name, the substitution used by the sibling ports. The generated
/// <c>LandedCostDistribution</c>/<c>M_Product_ID</c>/<c>M_InOut_ID</c>/<c>M_InOutLine_ID</c>/<c>M_CostElement_ID</c>
/// properties are settable, so the Java getters/setters map to them.</para>
/// <para>Absent classes: <c>MInvoiceLine</c> is ported (<c>Compiere.Model.Documents</c>), so <see cref="GetLandedCosts"/>
/// and <see cref="AllocateCosts"/> use it unchanged. <c>MLandedCostAllocation</c> is not ported; Java's
/// <c>allocateCosts</c> only delegates to <c>MInvoiceLine.allocateLandedCosts()</c>, which already documents that
/// allocation-algorithm gap, so this class inherits exactly that documented behaviour and adds no new gap.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the two commented-out constructor
/// setters are kept as comments.</para>
/// <para>Callers that can now be rebased: the landed-cost paths of <c>MInvoice</c>/<c>MOrder</c>/
/// <c>MInvoiceLine.copyLandedCostFrom</c>, which currently document <c>MLandedCost</c> as missing.</para>
/// </remarks>
public class MLandedCost : X_C_LandedCost
{
    /// <summary>Landed cost distribution: quantity ("Q"); Java's generated <c>X_C_LandedCost</c> declares it.</summary>
    private const string LANDEDCOSTDISTRIBUTION_Quantity = "Q";

    /// <summary>Get Costs of Invoice Line.</summary>
    /// <param name="il">invoice line.</param>
    /// <returns>array of landed cost lines.</returns>
    public static MLandedCost[] GetLandedCosts(MInvoiceLine il)
    {
        var list = new List<MLandedCost>();
        const string Sql = "SELECT * FROM C_LandedCost WHERE C_InvoiceLine_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [il.C_InvoiceLine_ID], il.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MLandedCost(il.GetCtx(), rs, il.Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MLandedCost));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_LandedCost_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MLandedCost(IDictionary<string, object?> ctx, int C_LandedCost_ID, string? trxName)
        : base(ctx, C_LandedCost_ID, trxName)
    {
        if (C_LandedCost_ID == 0)
        {
            //	SetC_InvoiceLine_ID (0);
            //	SetM_CostElement_ID (0);
            LandedCostDistribution = LANDEDCOSTDISTRIBUTION_Quantity; //	Q
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MLandedCost(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	One Reference
        if (M_Product_ID == 0
            && M_InOut_ID == 0
            && M_InOutLine_ID == 0)
        {
            s_log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                "@NotFound@ @M_Product_ID@ | @M_InOut_ID@ | @M_InOutLine_ID@"));
            return false;
        }

        //	No Product if Line entered
        if (M_InOutLine_ID != 0 && M_Product_ID != 0)
        {
            M_Product_ID = 0;
        }

        return true;
    }

    /// <summary>
    /// Allocate Costs. Done at Invoice Line Level.
    /// </summary>
    /// <returns>error message or "".</returns>
    public string AllocateCosts()
    {
        var il = new MInvoiceLine(GetCtx(), C_InvoiceLine_ID, Get_TrxName());
        return il.allocateLandedCosts();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MLandedCost[");
        sb.Append(GetID())
            .Append(",CostDistribution=").Append(LandedCostDistribution)
            .Append(",M_CostElement_ID=").Append(M_CostElement_ID);
        if (M_InOut_ID != 0)
        {
            sb.Append(",M_InOut_ID=").Append(M_InOut_ID);
        }

        if (M_InOutLine_ID != 0)
        {
            sb.Append(",M_InOutLine_ID=").Append(M_InOutLine_ID);
        }

        if (M_Product_ID != 0)
        {
            sb.Append(",M_Product_ID=").Append(M_Product_ID);
        }

        sb.Append("]");
        return sb.ToString();
    }
}
