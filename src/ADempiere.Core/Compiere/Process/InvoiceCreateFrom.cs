using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Invoice Create From.
/// Port of <c>org.compiere.process.InvoiceCreateFrom</c> (199 lines) and of its generated parent
/// <c>org.compiere.process.InvoiceCreateFromAbstract</c>.
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>List&lt;Integer&gt;</c> →
/// <see cref="List{T}"/> of <see cref="int"/>; <c>RoundingMode.HALF_DOWN</c> has no
/// <see cref="MidpointRounding"/> equivalent, so <see cref="RoundHalfDown"/> implements "nearest, ties toward zero"
/// exactly (the same helper as the ported <c>CostEngine</c>).</para>
/// <para><c>InvoiceCreateFromAbstract</c> is not ported: its generated <c>prepare()</c> body is empty and the
/// process-id/value/name accessors are never called, so only the empty <see cref="Prepare"/> override remains (the
/// convention of the sibling <c>Compiere.Process.InvoiceGenerate</c> port).</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>The Java lambda over <c>getSelectionKeys().forEach(...)</c> is a sequential <c>foreach</c>; its two
/// <c>AtomicInteger</c> counters (<c>referenceId</c>, <c>created</c>) become plain locals because the loop is
/// sequential, exactly like the Java <c>forEach</c> over an <c>ArrayList</c>.</item>
/// <item><c>getSelectionKeys()</c> is declared nullable in the port; Java throws a NullPointerException when the process
/// has no selection key list, so the <c>!</c> keeps that failure at the same place (the convention of the sibling
/// <c>Adempiere.Spin.Process.InOutRMACreateFrom</c> port).</item>
/// <item><c>MInvoiceLine.setC_Charge_ID</c>, <c>getC_Invoice()</c> and the reference-column setters are not declared on
/// the ported <see cref="MInvoiceLine"/>: the generated property setter is used for <c>C_Charge_ID</c>,
/// <c>Ref_InvoiceLine_ID</c> and <c>A_Asset_ID</c> (they have no model wrapper), and <c>fromLine.getC_Invoice()</c>
/// (a generated PO accessor in Java that loads the invoice by <c>C_Invoice_ID</c>) is replaced by
/// <see cref="MInvoiceLine.getParent()"/>, which loads the same invoice the same way (and caches it).</item>
/// <item>The <c>setC_OrderLine_ID</c>, <c>setM_InOutLine_ID</c>, <c>setM_AttributeSetInstance_ID</c> and
/// <c>setS_ResourceAssignment_ID</c> calls are the ported <see cref="MInvoiceLine"/> model methods;
/// <c>setProcessed(false)</c> is the generated <c>Processed</c> property written with the <c>"N"</c> flag.</item>
/// <item>The invoice-reference setters the Java class reaches through the generated PO (<c>setAD_OrgTrx_ID</c>,
/// <c>setC_Project_ID</c>, <c>setC_Campaign_ID</c>, <c>setC_Activity_ID</c>, <c>setUser1_ID</c>..<c>setUser4_ID</c>)
/// have no model wrapper on the ported <see cref="MInvoice"/>; the matching generated properties are assigned.</item>
/// <item>Java's <c>qtyEntered.setScale(...)</c> throws on a null selection value; the ported column accessor is nullable,
/// so a missing quantity is treated as <c>0m</c> (documented nullable-value substitution).</item>
/// </list>
/// </remarks>
public class InvoiceCreateFrom : SvrProcess
{
    /// <summary>Create From Type of RMA.</summary>
    private const string RMA = "A";

    /// <summary>Create From Type of Order.</summary>
    private const string ORDER = "O";

    /// <summary>Create From Type of Order (receipt).</summary>
    private const string RECEIPT = "R";

    /// <summary>Create From Type of Invoice.</summary>
    private const string INVOICE = "I";

    /// <summary>
    /// Prepare - the generated parent's <c>prepare()</c> is empty.
    /// </summary>
    protected override void Prepare()
    {
        //	Java: super.prepare(); InvoiceCreateFromAbstract.prepare() has an empty body.
    }

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        // Valid Record Identifier
        if (GetRecord_ID() == 0)
        {
            return "";
        }

        //	Get Shipment
        var invoice = new MInvoice(GetCtx(), GetRecord_ID(), Get_TrxName());
        var referenceId = 0;
        var created = 0;
        var recordIds = GetSelectionKeys()!;
        var createFromType = recordIds.Count > 0
            ? GetSelectionAsString(recordIds[0], "CF_CreateFromType")
            : null;
        log.Fine("CreateFromType=" + createFromType);
        if (createFromType == null || createFromType.Length == 0)
        {
            throw new AdempiereException("@CreateFromType@ @NotFound@");
        }

        //	Loop
        foreach (var key in recordIds)
        {
            // variable values
            var productId = GetSelectionAsInt(key, "CF_M_Product_ID");
            var chargeId = GetSelectionAsInt(key, "CF_C_Charge_ID");
            var uomId = GetSelectionAsInt(key, "CF_C_UOM_ID");
            var qtyEntered = GetSelectionAsBigDecimal(key, "CF_QtyEntered"); // Qty
            // If a locator is specified on the product, choose that otherwise default locator
            log.Fine("Line QtyEntered=" + qtyEntered
                                      + ", Product=" + productId
                                      + ", CreateFromType=" + createFromType + ", Key=" + key);

            //	Create new Invoice Line
            var invoiceLine = new MInvoiceLine(invoice);
            decimal? qtyInvoiced = null;
            //	Precision of Qty UOM
            var precision = 2;
            if (productId > 0)
            {
                var product = MProduct.Get(Env.GetCtx(), productId);
                if (product != null)
                {
                    invoiceLine.setM_Product_ID(product.M_Product_ID, uomId);
                    precision = product.GetUOMPrecision();
                    if (product.C_UOM_ID != uomId)
                    {
                        qtyEntered = RoundHalfDown(qtyEntered ?? 0m, precision);
                        qtyInvoiced = MUOMConversion.ConvertProductFrom(Env.GetCtx(), productId, uomId, qtyEntered);
                    }
                }
            }
            else if (chargeId != 0)
            {
                invoiceLine.C_Charge_ID = chargeId;	//	Java: setC_Charge_ID(chargeId)
            }

            qtyEntered = RoundHalfDown(qtyEntered ?? 0m, precision);
            qtyInvoiced ??= qtyEntered;

            invoiceLine.setQty(qtyEntered);							//	Movement/Entered
            invoiceLine.setQtyInvoiced(qtyInvoiced);
            if (createFromType == ORDER)
            {
                var orderLine = new MOrderLine(GetCtx(), key, Get_TrxName());
                //	Set reference
                referenceId = orderLine.C_Order_ID;
                invoiceLine.setOrderLine(orderLine);
            }
            else if (createFromType == INVOICE)
            {
                var fromLine = new MInvoiceLine(GetCtx(), key, Get_TrxName());
                //	Set reference
                referenceId = invoiceLine.getParent().C_Invoice_ID;
                //	Copy Values
                PO.CopyValues(fromLine, invoiceLine);
                invoiceLine.setC_Invoice_ID(invoiceLine.getParent().C_Invoice_ID);
                invoiceLine.AD_Org_ID = fromLine.AD_Org_ID;
                //	Reset
                invoiceLine.setC_OrderLine_ID(0);
                invoiceLine.Ref_InvoiceLine_ID = 0;	//	Java: setRef_InvoiceLine_ID(0)
                invoiceLine.setM_InOutLine_ID(0);
                invoiceLine.A_Asset_ID = 0;	//	Java: setA_Asset_ID(0)
                invoiceLine.setM_AttributeSetInstance_ID(0);
                invoiceLine.setS_ResourceAssignment_ID(0);
                //	New Tax
                if (invoiceLine.getParent().C_BPartner_ID != fromLine.getParent().C_BPartner_ID)
                {
                    invoiceLine.setTax();	//	recalculate
                }

                //
                invoiceLine.Processed = "N";	//	Java: setProcessed(false)
            }
            else if (createFromType == RMA)
            {
                var rmaLine = new MRMALine(GetCtx(), key, Get_TrxName());
                //	Set reference
                referenceId = rmaLine.M_RMA_ID;
                //
                invoiceLine.setRMALine(rmaLine);
            }
            else if (createFromType == RECEIPT)
            {
                var inOutLine = new MInOutLine(GetCtx(), key, Get_TrxName());
                //	Set reference
                referenceId = inOutLine.M_InOut_ID;
                invoiceLine.setShipLine(inOutLine);
            }

            //	Save
            invoiceLine.SaveEx();
            if (createFromType == INVOICE)
            {
                var fromLine = new MInvoiceLine(GetCtx(), key, Get_TrxName());
                // MZ Goodwill
                // copy the landed cost
                invoiceLine.copyLandedCostFrom(fromLine);
                invoiceLine.allocateLandedCosts();
                // end MZ
            }

            //	Add to created
            created++;
        }

        //	Add reference to Order / Invoice / RMA
        AddReference(invoice, createFromType, referenceId);
        return "@Created@ " + created;
    }

    /// <summary>
    /// Add Reference to Order / Invoice / RMA.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <param name="createFromType">Create from type.</param>
    /// <param name="referenceId">Reference id.</param>
    private void AddReference(MInvoice invoice, string createFromType, int referenceId)
    {
        //	Valid Reference
        if (referenceId == 0)
        {
            return;
        }

        if (createFromType == ORDER)
        {
            var order = new MOrder(GetCtx(), referenceId, Get_TrxName());
            invoice.setOrder(order);
        }
        else if (createFromType == INVOICE)
        {
            var fromInvoice = new MInvoice(GetCtx(), referenceId, Get_TrxName());
            invoice.AD_OrgTrx_ID = fromInvoice.AD_OrgTrx_ID;	//	Java: setAD_OrgTrx_ID(...)
            invoice.C_Project_ID = fromInvoice.C_Project_ID;	//	Java: setC_Project_ID(...)
            invoice.C_Campaign_ID = fromInvoice.C_Campaign_ID;	//	Java: setC_Campaign_ID(...)
            invoice.C_Activity_ID = fromInvoice.C_Activity_ID;	//	Java: setC_Activity_ID(...)
            invoice.User1_ID = fromInvoice.User1_ID;	//	Java: setUser1_ID(...)
            invoice.User2_ID = fromInvoice.User2_ID;	//	Java: setUser2_ID(...)
            invoice.User3_ID = fromInvoice.User3_ID;	//	Java: setUser3_ID(...)
            invoice.User4_ID = fromInvoice.User4_ID;	//	Java: setUser4_ID(...)
        }
        else if (createFromType == RMA)
        {
            var rma = new MRMA(GetCtx(), referenceId, Get_TrxName());
            invoice.setRMA(rma);
        }
        else if (createFromType == RECEIPT)
        {
            var inOut = new MInOut(GetCtx(), referenceId, Get_TrxName());
            invoice.setShipment(inOut);
        }

        //	Save
        invoice.SaveEx();
    }

    /// <summary>
    /// Java's <c>BigDecimal.setScale(scale, RoundingMode.HALF_DOWN)</c>: nearest value, ties toward zero.
    /// </summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">Scale.</param>
    /// <returns>The rounded value.</returns>
    /// <remarks>The CLR <see cref="MidpointRounding"/> enum has no HALF_DOWN member (its <c>ToZero</c> strategy is
    /// directed rounding, not "nearest"), so the same algorithm as the ported <c>CostEngine.RoundHalfDown</c> is used:
    /// truncate and move one step away from zero only when the fraction exceeds one half.</remarks>
    private static decimal RoundHalfDown(decimal value, int scale)
    {
        var factor = 1m;
        for (var i = 0; i < scale; i++)
        {
            factor *= 10m;
        }

        var scaled = value * factor;
        var truncated = decimal.Truncate(scaled);
        var fraction = scaled - truncated;
        if (Math.Abs(fraction) > 0.5m)
        {
            truncated += Math.Sign(scaled);
        }

        return truncated / factor;
    }
}
