using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Inbound &amp; outbound operation line (<c>WM_InOutBoundLine</c>).
/// Reduced port of <c>org.eevolution.wms.model.MWMInOutBoundLine</c>: only the members the ported validators
/// (<see cref="Compiere.Wms.Model.Validator.WarehouseManagement"/> and <see cref="Compiere.Freight.Model.Validator.Freight"/>) use are
/// present (the Java class is 299 lines and its remaining methods need <c>MWMInOutBound</c>, which is only partially ported).
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the constructors (by id / from a reader row; a new line starts with <c>Processed = "N"</c> as Java's
/// <c>setProcessed(false)</c>), <see cref="GetQtyToPick"/> (<c>getQtyToPick()</c>), <see cref="ToString"/>, the generated column accessors
/// (<c>WM_InOutBoundLine_ID</c>, <c>PickedQty</c>, <c>MovementQty</c>, <c>FreightAmt</c>, <c>FreightRate</c>, <c>M_Freight_ID</c>,
/// <c>C_OrderLine_ID</c>, <c>DD_OrderLine_ID</c>) and the navigation substitutes <see cref="GetParent"/>, <see cref="GetC_OrderLine"/>,
/// <see cref="GetM_Shipper"/>, <see cref="GetDD_OrderLine"/>.</para>
/// <para><b>Not ported</b> (documented gap): the parent-bound constructors and <c>getProduct</c>/<c>getInvoiceLine</c>/<c>getBPartner</c>/
/// <c>getQtyToDeliver</c>/<c>getM_Warehouse_ID</c> and the static finders (<c>getByInvoiceLine</c>/<c>getByOrderLine</c>) plus the
/// quantity-delivered queries; they need the full <c>MWMInOutBound</c> (659 Java lines) and the order/invoice navigation getters.</para>
/// </remarks>
public class MWMInOutBoundLine : X_WM_InOutBoundLine
{
    private MWMInOutBound? m_parent;
    private MOrderLine? m_orderLine;
    private MDDOrderLine? m_ddOrderLine;

    /// <summary>Loads a line by ID (Java <c>MWMInOutBoundLine(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="WM_InOutBoundLine_ID">the line id.</param>
    /// <param name="trxName">the transaction.</param>
    public MWMInOutBoundLine(IDictionary<string, object?> ctx, int WM_InOutBoundLine_ID, string? trxName = null)
        : base(ctx, WM_InOutBoundLine_ID, trxName)
    {
        if (WM_InOutBoundLine_ID == 0)
        {
            //	Java: setProcessed(false) - the generated column is the Y/N string.
            Processed = "N";
        }
    }

    /// <summary>Loads a line by ID (Java <c>MWMInOutBoundLine(Properties, int)</c>, transaction <see langword="null"/>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="WM_InOutBoundLine_ID">the line id.</param>
    public MWMInOutBoundLine(IDictionary<string, object?> ctx, int WM_InOutBoundLine_ID)
        : this(ctx, WM_InOutBoundLine_ID, null)
    {
    }

    /// <summary>Creates a line from the current reader row (Java <c>MWMInOutBoundLine(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MWMInOutBoundLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Quantity to pick: movement quantity minus the picked quantity (Java <c>getQtyToPick</c>).</summary>
    /// <returns>the quantity to pick.</returns>
    public decimal GetQtyToPick() => (MovementQty ?? 0m) - (PickedQty ?? 0m);

    /// <summary>The parent order (Java <c>getParent</c>, cached).</summary>
    /// <returns>the parent order.</returns>
    public MWMInOutBound GetParent()
    {
        m_parent ??= new MWMInOutBound(GetCtx(), WM_InOutBound_ID, Get_TrxName());
        return m_parent;
    }

    /// <summary>The sales order line, loaded from <c>C_OrderLine_ID</c> (Java <c>getOrderLine()</c> navigation).</summary>
    /// <returns>the order line, or <see langword="null"/>.</returns>
    public MOrderLine? GetC_OrderLine()
    {
        if (C_OrderLine_ID <= 0)
        {
            return null;
        }

        return m_orderLine ??= new MOrderLine(GetCtx(), C_OrderLine_ID, Get_TrxName());
    }

    /// <summary>The distribution order line, loaded from <c>DD_OrderLine_ID</c> (Java <c>new MDDOrderLine(ctx, DD_OrderLine_ID, trx)</c>).</summary>
    /// <returns>the distribution order line, or <see langword="null"/>.</returns>
    public MDDOrderLine? GetDD_OrderLine()
    {
        if (DD_OrderLine_ID <= 0)
        {
            return null;
        }

        return m_ddOrderLine ??= new MDDOrderLine(GetCtx(), DD_OrderLine_ID, Get_TrxName());
    }

    /// <summary>The shipper of the line, loaded from <c>M_Shipper_ID</c> (Java <c>getM_Shipper()</c> navigation).</summary>
    /// <returns>the shipper, or <see langword="null"/>.</returns>
    public X_M_Shipper? GetM_Shipper() => M_Shipper_ID > 0 ? new X_M_Shipper(GetCtx(), M_Shipper_ID, Get_TrxName()) : null;

    /// <summary>The movement quantity (Java <c>getMovementQty()</c>).</summary>
    /// <returns>the quantity.</returns>
    public decimal GetMovementQty() => MovementQty ?? 0m;

    /// <inheritdoc />
    public override string ToString() => "MInOutBoundLine[" + GetID() + "-]";
}
