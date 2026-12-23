using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Distribution order line (<c>DD_OrderLine</c>).
/// Reduced port of <c>org.eevolution.distribution.model.MDDOrderLine</c>: only the members the ported validators
/// (<see cref="Compiere.Wms.Model.Validator.WarehouseManagement"/> and <see cref="Compiere.Freight.Model.Validator.Freight"/>) use are
/// present (the Java class is 693 lines and its constructors/quantity/precision/beforeSave logic depend on <c>MDDOrder</c>, which is not ported
/// in full).
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the constructors (by id / from a reader row), the generated column accessors of <see cref="X_DD_OrderLine"/> and the
/// navigation substitutes the freight validator calls: <see cref="GetParent"/> (Java <c>getParent()</c>), <see cref="GetM_Shipper"/>,
/// <see cref="GetM_Locator"/>; the freight fields are the generated properties <see cref="X_DD_OrderLine.FreightRate"/>,
/// <see cref="X_DD_OrderLine.FreightAmt"/>, <see cref="X_DD_OrderLine.M_Freight_ID"/> (the Java <c>setFreightRate</c>/<c>setFreightAmt</c>/
/// <c>setM_Freight_ID</c> map to their setters).</para>
/// <para><b>Not ported</b> (documented gap): the Java quantity setters/precision logic, <c>setOrder</c>/<c>getProduct</c>,
/// <c>beforeSave</c>/<c>beforeDelete</c>/<c>afterSave</c>/<c>afterDelete</c>, <c>reserveStock</c>/<c>orderedStock</c>, <c>getQtyToDeliver</c>
/// and the other document-line helpers; they need the full <c>MDDOrder</c> (1181 Java lines).</para>
/// </remarks>
public class MDDOrderLine : X_DD_OrderLine
{
    private MDDOrder? m_parent;

    /// <summary>Loads a distribution order line by ID (Java <c>MDDOrderLine(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="DD_OrderLine_ID">the line id.</param>
    /// <param name="trxName">the transaction.</param>
    public MDDOrderLine(IDictionary<string, object?> ctx, int DD_OrderLine_ID, string? trxName = null)
        : base(ctx, DD_OrderLine_ID, trxName)
    {
    }

    /// <summary>Creates a line from the current reader row (Java <c>MDDOrderLine(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MDDOrderLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>The parent order (Java <c>getParent</c>, cached).</summary>
    /// <returns>the parent order.</returns>
    public MDDOrder GetParent()
    {
        m_parent ??= new MDDOrder(GetCtx(), DD_Order_ID, Get_TrxName());
        return m_parent;
    }

    /// <summary>The shipper of the line, loaded from <c>M_Shipper_ID</c> (Java <c>getM_Shipper()</c> navigation).</summary>
    /// <returns>the shipper, or <see langword="null"/>.</returns>
    public X_M_Shipper? GetM_Shipper() => M_Shipper_ID > 0 ? new X_M_Shipper(GetCtx(), M_Shipper_ID, Get_TrxName()) : null;

    /// <summary>The locator of the line (Java <c>getM_Locator()</c> navigation).</summary>
    /// <returns>the locator, or <see langword="null"/>.</returns>
    public MLocator? GetM_Locator() => M_Locator_ID > 0 ? new MLocator(GetCtx(), M_Locator_ID, Get_TrxName()) : null;
}
