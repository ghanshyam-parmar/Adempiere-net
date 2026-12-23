using System.Globalization;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Shipment from Order Line.
/// Port of <c>org.compiere.process.OrderLineCreateShipment</c> (99 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>OrderLineCreateShipmentAbstract</c>, which is owned by the abstract-shells
/// batch; the port keeps the real inheritance, so <c>getDocTypeId()</c>/<c>getMovementDate()</c>/<c>setMovementDate</c>/
/// <c>getDocAction()</c>/<c>setDocAction</c> are the generated parent accessors
/// (<see cref="GetDocTypeId"/>, <see cref="GetMovementDate"/>, etc.).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Env.getContextAsDate(getCtx(), "#Date")</c> has no accessor in the ported <see cref="Env"/>; the private
/// <see cref="GetContextAsDate"/> helper of the sibling port <c>Adempiere.Process.InOutGenerateRMA</c> is reproduced
/// verbatim (raw context entry first, else the parsed context string). <c>new Timestamp(System.currentTimeMillis())</c>
/// → <see cref="DateTime.Now"/>.</item>
/// <item><c>DocAction.ACTION_Complete</c>/<c>DocAction.ACTION_Prepare</c> → the constants of the ported
/// <see cref="DocAction"/> interface (same values <c>"CO"</c>/<c>"PR"</c>).</item>
/// <item><c>new MOrderLine(ctx, id, trxName)</c>, <c>line.get_ID()</c> → the ported <see cref="MOrderLine"/> and
/// <see cref="PO.GetID"/>; <c>line.getC_Order_ID</c>/<c>getQtyOrdered</c>/<c>getQtyDelivered</c>/<c>getQtyReserved</c>/
/// <c>getM_Warehouse_ID</c>/<c>getDatePromised</c>/<c>getC_UOM_ID</c> → the generated <c>X_C_OrderLine</c> properties
/// (<c>C_Order_ID</c>, <c>QtyOrdered</c>, <c>QtyDelivered</c>, <c>QtyReserved</c>, <c>M_Warehouse_ID</c>,
/// <c>DatePromised</c>, <c>C_UOM_ID</c>), read with <c>?? 0m</c> where Java's <c>BigDecimal.subtract</c> would fail on
/// null.</item>
/// <item><c>MOrder.DOCSTATUS_Completed.equals(order.getDocStatus())</c>: the ported <see cref="MOrder"/> keeps its
/// <c>DOCSTATUS_*</c> constants private, so the identical value is taken from
/// <see cref="DocAction.STATUS_Completed"/> and compared with <see cref="MOrder.GetDocStatus"/>.</item>
/// <item><c>new MInOut(order, docTypeId, movementDate)</c> → <see cref="MInOut(X_C_Order, int, DateTime?)"/>;
/// <c>shipment.setM_Warehouse_ID</c> → <see cref="MInOut.SetM_Warehouse_ID"/>; <c>setMovementDate</c> → the generated
/// <c>MovementDate</c> property; <c>saveEx</c> → <see cref="PO.SaveEx()"/>; <c>processIt</c> →
/// <see cref="MInOut.ProcessIt"/>; <c>getDocumentNo</c> → <see cref="MInOut.GetDocumentNo"/>.</item>
/// <item><c>new MInOutLine(shipment)</c> → <see cref="MInOutLine(MInOut)"/>; <c>sline.setOrderLine(line, 0, qty)</c> →
/// <see cref="MInOutLine.SetOrderLine(X_C_OrderLine, int, decimal?)"/> (the ported <see cref="MOrderLine"/> is an
/// <c>X_C_OrderLine</c>, so it is passed directly); <c>setQtyEntered</c>/<c>setC_UOM_ID</c>/<c>setQty</c>/
/// <c>setM_Warehouse_ID</c> → <see cref="MInOutLine.SetQtyEntered"/>, <see cref="MInOutLine.SetC_UOM_ID"/>,
/// <see cref="MInOutLine.SetQty"/> and <see cref="MInOutLine.SetM_Warehouse_ID"/>.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> with the same message; <c>Env.ZERO</c> →
/// <c>0m</c>; <c>log.info</c>/<c>log.warning</c> → <see cref="CLogger.Info(string)"/> /
/// <see cref="CLogger.Warning(string)"/>; the Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class OrderLineCreateShipment : OrderLineCreateShipmentAbstract
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        base.Prepare();
        if (GetMovementDate() is null)
        {
            SetMovementDate(GetContextAsDate(GetCtx(), "#Date"));
            if (GetMovementDate() is null)
            {
                SetMovementDate(DateTime.Now);
            }
        }

        //	DocAction check
        if (GetDocAction() is null)
        {
            SetDocAction(DocAction.ACTION_Complete);
        }
        else if (!DocAction.ACTION_Complete.Equals(GetDocAction()))
        {
            SetDocAction(DocAction.ACTION_Prepare);
        }
    } //	prepare

    /// <summary>
    /// Create Invoice.
    /// </summary>
    /// <returns>document no.</returns>
    protected override string? DoIt()
    {
        log.Info("C_OrderLine_ID=" + GetRecord_ID());
        if (GetRecord_ID() == 0)
        {
            throw new ArgumentException("@C_OrderLine_ID@ @NotFound@");
        }
        //
        var line = new MOrderLine(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (line.GetID() == 0)
        {
            throw new ArgumentException("@C_OrderLine_ID@ @NotFound@");
        }
        var order = new MOrder(GetCtx(), line.C_Order_ID, Get_TrxName());
        if (!DocAction.STATUS_Completed.Equals(order.GetDocStatus()))
            throw new ArgumentException("@CreateShipment.OrderNotCompleted@");

        if ((line.QtyOrdered ?? 0m) - (line.QtyDelivered ?? 0m) <= 0m)
            return "@CreateShipment.LineShipped@";

        var shipment = new MInOut(order, GetDocTypeId(), GetMovementDate());
        shipment.SetM_Warehouse_ID(line.M_Warehouse_ID);
        shipment.MovementDate = line.DatePromised;
        shipment.SaveEx();
        //	Add Line
        var sline = new MInOutLine(shipment);
        sline.SetOrderLine(line, 0, line.QtyReserved);
        sline.SetQtyEntered(line.QtyReserved);
        sline.SetC_UOM_ID(line.C_UOM_ID);
        sline.SetQty(line.QtyReserved);
        sline.SetM_Warehouse_ID(line.M_Warehouse_ID);
        sline.SaveEx();
        //	Process It
        if (!shipment.ProcessIt(GetDocAction()!))
        {
            log.Warning("Failed: " + shipment);
        }

        shipment.SaveEx();

        return "@M_InOut_ID@ @Created@: " + shipment.GetDocumentNo();
    } //	OrderLineCreateShipment

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the ported <see cref="Env"/> has no date accessor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, or <see langword="null"/>.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        if (ctx.TryGetValue(context, out var value) && value is DateTime contextDate)
        {
            return contextDate;
        }

        var stringValue = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(stringValue))
        {
            return null;
        }

        return DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }
}
