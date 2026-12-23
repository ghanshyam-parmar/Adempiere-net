using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Re-Price Order or Invoice.
/// Port of <c>org.compiere.process.OrderRePrice</c> (107 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>
/// (the ported parameter type already reads the same numeric value; the house rule avoids a cast to a boxed
/// <see cref="decimal"/>).</item>
/// <item><c>log.info</c>/<c>log.log(Level.SEVERE, ...)</c> → <see cref="CLogger.Info(string)"/> /
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MOrder(ctx, id, trxName)</c> → <see cref="MOrder"/>; <c>order.getGrandTotal()</c> →
/// the generated <c>GrandTotal</c> property; <c>order.getLines()</c> → <see cref="MOrder.getLines()"/>;
/// <c>order.getM_PriceList_ID()</c> → the generated <c>M_PriceList_ID</c> property; <c>order.getDocumentNo()</c> →
/// <see cref="MOrder.GetDocumentNo"/>.</item>
/// <item><c>lines[i].setPrice(...)</c> → <see cref="MOrderLine.setPrice(int)"/> and
/// <see cref="MInvoiceLine.setPrice(int, int)"/>; <c>lines[i].saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>new MInvoice(ctx, id, null)</c> → <see cref="MInvoice"/>; <c>invoice.getLines(false)</c> →
/// <see cref="MInvoice.getLines(bool)"/>; <c>invoice.getGrandTotal()</c> → the generated <c>GrandTotal</c> property;
/// <c>invoice.getM_PriceList_ID()</c>/<c>getC_BPartner_ID()</c> → the generated properties;
/// <c>invoice.getDocumentNo()</c> → <see cref="MInvoice.GetDocumentNo"/>.</item>
/// <item><c>Env.NL</c> → <see cref="Env.NL"/>; <c>BigDecimal</c> → nullable <see cref="decimal"/> (concatenated as
/// text, so a null amount prints Java's <c>null</c>); <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/>; the Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the two parameter fields, <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class OrderRePrice : SvrProcess
{
    /// <summary>Order to re-price.</summary>
    private int p_C_Order_ID = 0;

    /// <summary>Invoice to re-price.</summary>
    private int p_C_Invoice_ID = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if (string.Equals(name, "C_Order_ID", StringComparison.Ordinal))
                p_C_Order_ID = para[i].GetParameterAsInt();
            else if (string.Equals(name, "C_Invoice_ID", StringComparison.Ordinal))
                p_C_Invoice_ID = para[i].GetParameterAsInt();
            else
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("C_Order_ID=" + p_C_Order_ID + ", C_Invoice_ID=" + p_C_Invoice_ID);
        if (p_C_Order_ID == 0 && p_C_Invoice_ID == 0)
            throw new ArgumentException("Nothing to do");

        var retValue = "";
        if (p_C_Order_ID != 0)
        {
            var order = new MOrder(GetCtx(), p_C_Order_ID, Get_TrxName());
            var oldPrice = order.GrandTotal;
            var lines = order.getLines();
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i].setPrice(order.M_PriceList_ID);
                lines[i].SaveEx();
            }

            order = new MOrder(GetCtx(), p_C_Order_ID, Get_TrxName());
            var newPrice = order.GrandTotal;
            retValue = order.GetDocumentNo() + ":  " + oldPrice + " -> " + newPrice;
        }

        if (p_C_Invoice_ID != 0)
        {
            var invoice = new MInvoice(GetCtx(), p_C_Invoice_ID, null);
            var oldPrice = invoice.GrandTotal;
            var lines = invoice.getLines(false);
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i].setPrice(invoice.M_PriceList_ID, invoice.C_BPartner_ID);
                lines[i].SaveEx();
            }

            invoice = new MInvoice(GetCtx(), p_C_Invoice_ID, null);
            var newPrice = invoice.GrandTotal;
            if (retValue.Length > 0)
                retValue += Env.NL;
            retValue += invoice.GetDocumentNo() + ":  " + oldPrice + " -> " + newPrice;
        }

        //
        return retValue;
    } //	doIt
} //	OrderRePrice
