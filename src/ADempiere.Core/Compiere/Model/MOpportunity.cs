using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Opportunity model: keeps the opportunity amount in step with the linked order's grand total before saving.
/// Port of <c>org.compiere.crm.model.MOpportunity</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's generated navigation getter <c>getC_Order()</c> is not emitted by the port's generator, so the
/// order is loaded from <c>C_Order_ID</c> (the same record); the <c>beforeSave</c> override is <see cref="BeforeSave"/>, the port's
/// <c>PO</c> hook.</para>
/// </remarks>
public class MOpportunity : X_C_Opportunity
{
    /// <summary>Loads an opportunity by ID.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="C_Opportunity_ID">the opportunity id.</param>
    /// <param name="trxName">the transaction.</param>
    public MOpportunity(IDictionary<string, object?> ctx, int C_Opportunity_ID, string? trxName = null)
        : base(ctx, C_Opportunity_ID, trxName)
    {
    }

    /// <summary>Creates an opportunity from the current reader row.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MOpportunity(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        _ = newRecord;
        if (C_Order_ID > 0)
        {
            //	Java: I_C_Order order = getC_Order(); - the generated navigation getter is not emitted by the port.
            var order = new Compiere.Model.Documents.MOrder(GetCtx(), C_Order_ID, Get_TrxName());
            if (order is not null)
            {
                OpportunityAmt = order.GrandTotal;
            }
        }

        return true;
    }
}
