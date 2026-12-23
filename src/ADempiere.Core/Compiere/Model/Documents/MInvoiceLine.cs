using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Invoice line model.
/// Port of <c>org.compiere.model.MInvoiceLine</c> (1,324 lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// over <see cref="DbDataReader"/>; <c>Env.ZERO</c> → <c>0m</c>; <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/>; <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/>; <c>IllegalStateException</c> → <see cref="InvalidOperationException"/>.
/// <c>Tax</c>, <c>MProductPricing</c>, <c>MPriceList</c>, <c>MTax</c>, <c>MTaxCategory</c>, <c>MUOM</c>,
/// <c>MCharge</c>, <c>MProduct</c>, <c>MOrderLine</c>, <c>MInOutLine</c> and <c>MInvoice</c> are ported, so the Java
/// calls are kept as-is.</para>
/// <para>Generated-column deviations: the generated <see cref="X_C_InvoiceLine"/> exposes <c>C_Invoice_ID</c>,
/// <c>C_InvoiceLine_ID</c>, <c>C_OrderLine_ID</c>, <c>C_ProjectPhase_ID</c>, <c>C_ProjectTask_ID</c>, <c>C_UOM_ID</c>,
/// <c>LineNetAmt</c>, <c>M_InOutLine_ID</c>, <c>PriceActual</c> and <c>S_ResourceAssignment_ID</c> as getter-only
/// properties. Java's generated setters write them with <c>set_ValueNoCheck</c>; the port provides the same members
/// here (<c>setC_Invoice_ID</c>, <c>setC_OrderLine_ID</c>, <c>setC_ProjectPhase_ID</c>, <c>setC_ProjectTask_ID</c>,
/// <c>setC_UOM_ID</c>, <c>setLineNetAmt(decimal?)</c>, <c>setM_InOutLine_ID</c>, <c>setPriceActual(decimal?)</c>,
/// <c>setS_ResourceAssignment_ID</c>) so that <see cref="MInvoice"/> and the other document classes can write the
/// columns exactly as Java does. Flag columns are "Y"/"N" strings.</para>
/// <para>Absent classes (no ported counterpart, handled as documented at the member):</para>
/// <list type="bullet">
/// <item><c>MLandedCost</c>/<c>MLandedCostAllocation</c> are not ported, so <c>getLandedCost(String)</c>,
/// <c>copyLandedCostFrom(MInvoiceLine)</c>, <c>allocateLandedCosts()</c> and
/// <c>allocateLandedCostRounding()</c> are reduced to documented no-ops (Java's landed-cost allocation is not
/// available, and inventing an allocation algorithm was not allowed). <see cref="MInvoice"/> calls the two stubs at
/// the Java call sites and keeps its error handling.</item>
/// <item><c>MRMALine</c> is not ported. <c>setShipLine</c> and <c>setRMALine</c> therefore use the generated
/// <see cref="X_M_RMALine"/> row; the columns <c>M_Product_ID</c>, <c>C_UOM_ID</c>, <c>C_Tax_ID</c>,
/// <c>C_Project_ID</c>, <c>C_Activity_ID</c> and <c>C_Campaign_ID</c> that Java's <c>MRMALine</c> derives from the
/// shipment/order/invoice line are documented gaps at those two members. <see cref="MInvoice.CompleteIt"/> still
/// updates <c>QtyInvoiced</c> of the RMA line through the generated row.</item>
/// </list>
/// <para>Java's <c>log</c> (inherited from <see cref="PO"/>) and <c>s_log</c> are collapsed into <c>Log</c>, because the
/// port exposes the PO logger only through <c>Get_Logger()</c>.</para>
/// </remarks>
public class MInvoiceLine : X_C_InvoiceLine, DocumentReversalLineEnable
{
    /// <summary>Logger (Java's <c>s_log</c> / inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInvoiceLine));

    /// <summary>Cached tax.</summary>
    private MTax? m_tax;

    /// <summary>Price list of the invoice header (cached).</summary>
    private int m_M_PriceList_ID;

    /// <summary>Invoice date of the invoice header (cached).</summary>
    private DateTime? m_DateInvoiced;

    /// <summary>Business partner of the invoice header (cached).</summary>
    private int m_C_BPartner_ID;

    /// <summary>Business partner location of the invoice header (cached).</summary>
    private int m_C_BPartner_Location_ID;

    /// <summary>Sales transaction flag of the invoice header (cached).</summary>
    private bool m_IsSOTrx = true;

    /// <summary>Whether the price was already set on this line.</summary>
    private bool m_priceSet;

    /// <summary>Cached product.</summary>
    private MProduct? m_product;

    /// <summary>Cached charge.</summary>
    private MCharge? m_charge;

    /// <summary>Cached product/charge name.</summary>
    private string? m_name;

    /// <summary>Cached currency precision.</summary>
    private int? m_precision;

    /// <summary>Product pricing helper.</summary>
    private MProductPricing? m_productPricing;

    /// <summary>Parent invoice.</summary>
    private MInvoice? m_parent;

    /// <summary>
    /// Gets the invoice line referencing a shipment line.
    /// </summary>
    /// <param name="sLine">Shipment line.</param>
    /// <returns>(First) invoice line or <see langword="null"/>.</returns>
    public static MInvoiceLine? getOfInOutLine(MInOutLine? sLine)
    {
        if (sLine is null)
        {
            return null;
        }

        var whereClause = COLUMNNAME_M_InOutLine_ID + "=?";
        var list = new Query(sLine.GetCtx(), Table_Name, whereClause, sLine.Get_TrxName())
            .SetParameters(sLine.M_InOutLine_ID)
            .List<MInvoiceLine>();

        MInvoiceLine? retValue = null;
        if (list.Count > 0)
        {
            retValue = list[0];
            if (list.Count > 1)
            {
                Log.Warning("More than one C_InvoiceLine of " + sLine);
            }
        }

        return retValue;
    }

    /// <summary>
    /// Creates or loads an invoice line.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_InvoiceLine_ID">Invoice line to load; 0 creates a new line with the Java defaults.</param>
    /// <param name="trxName">Transaction.</param>
    public MInvoiceLine(IDictionary<string, object?> ctx, int C_InvoiceLine_ID, string? trxName = null)
        : base(ctx, C_InvoiceLine_ID, trxName)
    {
        if (C_InvoiceLine_ID == 0)
        {
            IsDescription = "N";
            IsPrinted = "Y";
            setLineNetAmt(0m);
            PriceEntered = 0m;
            setPriceActual(0m);
            PriceLimit = 0m;
            PriceList = 0m;
            setM_AttributeSetInstance_ID(0);
            TaxAmt = 0m;
            //
            setQtyEntered(0m);
            setQtyInvoiced(0m);
        }
    }

    /// <summary>
    /// Creates a line for an invoice.
    /// </summary>
    /// <param name="invoice">Parent invoice.</param>
    public MInvoiceLine(MInvoice invoice)
        : this(invoice.GetCtx(), 0, invoice.Get_TrxName())
    {
        if (invoice.GetID() == 0)
        {
            throw new ArgumentException("Header not saved");
        }

        SetClientOrg(invoice.GetAD_Client_ID(), invoice.GetAD_Org_ID());
        setC_Invoice_ID(invoice.C_Invoice_ID);
        setInvoice(invoice);
    }

    /// <summary>Loads an invoice line from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MInvoiceLine(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Sets the defaults from the invoice header.
    /// Called from <see cref="MInvoice.copyLinesFrom"/> as well; does not set the parent.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    public void setInvoice(MInvoice invoice)
    {
        m_parent = invoice;
        m_M_PriceList_ID = invoice.M_PriceList_ID;
        m_DateInvoiced = invoice.DateInvoiced;
        m_C_BPartner_ID = invoice.C_BPartner_ID;
        m_C_BPartner_Location_ID = invoice.C_BPartner_Location_ID;
        m_IsSOTrx = invoice.isSOTrx();
        m_precision = invoice.getPrecision();
    }

    /// <summary>Gets the parent invoice, loading it when needed.</summary>
    /// <returns>Parent invoice.</returns>
    public MInvoice getParent()
    {
        var parent = m_parent;
        if (parent is null)
        {
            parent = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
            m_parent = parent;
        }

        return parent;
    }

    /// <summary>
    /// Sets the values from an order line.
    /// Does not set the quantity.
    /// </summary>
    /// <param name="oLine">Order line.</param>
    public void setOrderLine(MOrderLine oLine)
    {
        setC_OrderLine_ID(oLine.C_OrderLine_ID);
        //
        Line = oLine.Line;
        IsDescription = oLine.IsDescription;
        Description = oLine.Description;
        //
        if (oLine.M_Product_ID == 0)
        {
            C_Charge_ID = oLine.C_Charge_ID;
        }

        //
        M_Product_ID = oLine.M_Product_ID;
        M_AttributeSetInstance_ID = oLine.M_AttributeSetInstance_ID;
        setS_ResourceAssignment_ID(oLine.S_ResourceAssignment_ID);
        setC_UOM_ID(oLine.C_UOM_ID);
        //
        PriceEntered = oLine.PriceEntered;
        setPriceActual(oLine.PriceActual);
        PriceLimit = oLine.PriceLimit;
        PriceList = oLine.PriceList;
        //
        C_Tax_ID = oLine.C_Tax_ID;
        setLineNetAmt(oLine.LineNetAmt);
        //
        C_Project_ID = oLine.C_Project_ID;
        setC_ProjectPhase_ID(oLine.C_ProjectPhase_ID);
        setC_ProjectTask_ID(oLine.C_ProjectTask_ID);
        C_Activity_ID = oLine.C_Activity_ID;
        C_Campaign_ID = oLine.C_Campaign_ID;
        AD_OrgTrx_ID = oLine.AD_OrgTrx_ID;
        User1_ID = oLine.User1_ID;
        User2_ID = oLine.User2_ID;
        User3_ID = oLine.User3_ID;
        User4_ID = oLine.User4_ID;
        //
        RRAmt = oLine.RRAmt;
        RRStartDate = oLine.RRStartDate;
    }

    /// <summary>
    /// Sets the values from a shipment line.
    /// Does not set the quantity.
    /// </summary>
    /// <param name="sLine">Shipment line.</param>
    public void setShipLine(MInOutLine sLine)
    {
        setM_InOutLine_ID(sLine.M_InOutLine_ID);
        setC_OrderLine_ID(sLine.C_OrderLine_ID);
        // Set RMALine ID if shipment/receipt is based on RMA Doc
        M_RMALine_ID = sLine.M_RMALine_ID;

        //
        Line = sLine.Line;
        IsDescription = sLine.IsDescription;
        Description = sLine.Description;
        //
        M_Product_ID = sLine.M_Product_ID;
        var invoiceProduct = getProduct();
        if (sLine.SameOrderLineUOM() || invoiceProduct is null)
        {
            setC_UOM_ID(sLine.C_UOM_ID);
        }
        else
        {
            // use product UOM if the shipment hasn't the same uom than the order
            setC_UOM_ID(invoiceProduct.C_UOM_ID);
        }

        M_AttributeSetInstance_ID = sLine.M_AttributeSetInstance_ID;
        //	setS_ResourceAssignment_ID(sLine.getS_ResourceAssignment_ID());
        if (M_Product_ID == 0)
        {
            C_Charge_ID = sLine.C_Charge_ID;
        }

        //
        var orderLineId = sLine.C_OrderLine_ID;
        if (orderLineId != 0)
        {
            var oLine = new MOrderLine(GetCtx(), orderLineId, Get_TrxName());
            setS_ResourceAssignment_ID(oLine.S_ResourceAssignment_ID);
            //
            if (sLine.SameOrderLineUOM())
            {
                PriceEntered = oLine.PriceEntered;
            }
            else
            {
                PriceEntered = oLine.PriceActual;
            }

            setPriceActual(oLine.PriceActual);
            PriceLimit = oLine.PriceLimit;
            PriceList = oLine.PriceList;
            //
            C_Tax_ID = oLine.C_Tax_ID;
            setLineNetAmt(oLine.LineNetAmt);
            C_Project_ID = oLine.C_Project_ID;
        }
        // Check if shipment line is based on RMA
        else if (sLine.M_RMALine_ID != 0)
        {
            // Set Pricing details from the RMA Line on which it is based.
            // Java takes MRMALine here; the class is not ported, so the generated row is used.
            var rmaLine = new X_M_RMALine(GetCtx(), sLine.M_RMALine_ID, Get_TrxName());
            setPrice();
            setPrice(rmaLine.Amt);
            // GAP: MRMALine.getC_Tax_ID() derives the tax from the RMA shipment/order/invoice line chain,
            // which is not ported - C_Tax_ID is left to the caller (documented gap).
            setLineNetAmt(rmaLine.LineNetAmt);
        }
        else
        {
            setPrice();
            setTax();
        }

        //
        C_Project_ID = sLine.C_Project_ID;
        setC_ProjectPhase_ID(sLine.C_ProjectPhase_ID);
        setC_ProjectTask_ID(sLine.C_ProjectTask_ID);
        C_Activity_ID = sLine.C_Activity_ID;
        C_Campaign_ID = sLine.C_Campaign_ID;
        AD_OrgTrx_ID = sLine.AD_OrgTrx_ID;
        User1_ID = sLine.User1_ID;
        User2_ID = sLine.User2_ID;
        User3_ID = sLine.User3_ID;
        User4_ID = sLine.User4_ID;
    }

    /// <summary>Adds text to the description.</summary>
    /// <param name="description">Text.</param>
    public void addDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>
    /// Sets the attribute set instance.
    /// </summary>
    /// <remarks>0 is a valid id and is written as such, as in Java.</remarks>
    /// <param name="M_AttributeSetInstance_ID">Attribute set instance.</param>
    public void setM_AttributeSetInstance_ID(int M_AttributeSetInstance_ID)
    {
        if (M_AttributeSetInstance_ID == 0) //	 0 is valid ID
        {
            Set_Value(COLUMNNAME_M_AttributeSetInstance_ID, 0);
        }
        else
        {
            base.M_AttributeSetInstance_ID = M_AttributeSetInstance_ID;
        }
    }

    /// <summary>
    /// Sets the price for the product and price list.
    /// Uses the standard SO price list when not set by the invoice constructor.
    /// </summary>
    public void setPrice()
    {
        if (M_Product_ID == 0 || isDescription())
        {
            return;
        }

        if (m_M_PriceList_ID == 0 || m_C_BPartner_ID == 0)
        {
            setInvoice(getParent());
        }

        if (m_M_PriceList_ID == 0 || m_C_BPartner_ID == 0)
        {
            throw new InvalidOperationException("setPrice - PriceList unknown!");
        }

        setPrice(m_M_PriceList_ID, m_C_BPartner_ID);
    }

    /// <summary>
    /// Sets the price for the product and price list.
    /// </summary>
    /// <param name="M_PriceList_ID">Price list.</param>
    /// <param name="C_BPartner_ID">Business partner.</param>
    public void setPrice(int M_PriceList_ID, int C_BPartner_ID)
    {
        if (M_Product_ID == 0 || isDescription())
        {
            return;
        }

        //
        Log.Fine("M_PriceList_ID=" + M_PriceList_ID);
        m_productPricing = new MProductPricing(M_Product_ID,
            C_BPartner_ID, QtyInvoiced, m_IsSOTrx, null);
        m_productPricing.SetM_PriceList_ID(M_PriceList_ID);
        m_productPricing.SetPriceDate(m_DateInvoiced);
        //
        setPriceActual(m_productPricing.GetPriceStd());
        PriceList = m_productPricing.GetPriceList();
        PriceLimit = m_productPricing.GetPriceLimit();
        //
        if ((QtyEntered ?? 0m) == (QtyInvoiced ?? 0m))
        {
            PriceEntered = PriceActual;
        }
        else
        {
            PriceEntered = (PriceActual ?? 0m)
                           * Math.Round((QtyInvoiced ?? 0m) / (QtyEntered ?? 0m), 6,
                               MidpointRounding.AwayFromZero); //	precision
        }

        //
        if (C_UOM_ID == 0)
        {
            setC_UOM_ID(m_productPricing.GetC_UOM_ID());
        }

        //
        m_priceSet = true;
    }

    /// <summary>
    /// Sets price entered and actual.
    /// Use this method when the line UOM is the product UOM.
    /// </summary>
    /// <param name="PriceActual">Price.</param>
    public void setPrice(decimal? PriceActual)
    {
        PriceEntered = PriceActual;
        setPriceActual(PriceActual);
    }

    /// <summary>
    /// Sets the actual price (the actual price is not updateable).
    /// </summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="PriceActual">Actual price.</param>
    public void setPriceActual(decimal? PriceActual)
    {
        if (PriceActual is null)
        {
            throw new ArgumentException("PriceActual is mandatory");
        }

        Set_ValueNoCheck(COLUMNNAME_PriceActual, PriceActual);
    }

    /// <summary>
    /// Sets the tax - requires the warehouse context.
    /// </summary>
    /// <returns><see langword="true"/> if found.</returns>
    public bool setTax()
    {
        if (isDescription())
        {
            return true;
        }

        //
        var M_Warehouse_ID = Env.GetContextAsInt(GetCtx(), "#M_Warehouse_ID");
        //
        var taxId = Tax.Get(GetCtx(), M_Product_ID, C_Charge_ID, m_DateInvoiced, m_DateInvoiced,
            AD_Org_ID, M_Warehouse_ID,
            m_C_BPartner_Location_ID, //	should be bill to
            m_C_BPartner_Location_ID, m_IsSOTrx, Get_TrxName());
        if (taxId == 0)
        {
            Log.Log(LogLevel.Severe, "No Tax found");
            return false;
        }

        C_Tax_ID = taxId;
        return true;
    }

    /// <summary>
    /// Calculates the tax amount.
    /// Assumes the line net amount is calculated.
    /// </summary>
    public void setTaxAmt()
    {
        var taxAmt = 0m;
        if (C_Tax_ID == 0)
        {
            return;
        }

        //	setLineNetAmt();
        var tax = MTax.Get(GetCtx(), C_Tax_ID);
        if (tax.IsDocumentLevel == "Y" && m_IsSOTrx) //	AR Inv Tax
        {
            LineTotalAmt = LineNetAmt; // @Trifon
            return;
        }

        //
        taxAmt = tax.CalculateTax(LineNetAmt, isTaxIncluded(), getPrecision());
        if (isTaxIncluded())
        {
            LineTotalAmt = LineNetAmt;
        }
        else
        {
            LineTotalAmt = (LineNetAmt ?? 0m) + taxAmt;
        }

        TaxAmt = taxAmt;
    }

    /// <summary>
    /// Calculates the extended amount.
    /// May or may not include tax.
    /// </summary>
    public void setLineNetAmt()
    {
        //	Calculations & Rounding
        decimal? lineNetAmount = null;
        if (M_Product_ID != 0)
        {
            var product = MProduct.Get(GetCtx(), M_Product_ID, Get_TrxName());
            if (product is not null
                && product.C_UOM_ID != C_UOM_ID
                && PriceEntered is { } priceEntered && priceEntered != 0m
                && QtyEntered is { } qtyEntered && qtyEntered != 0m)
            {
                lineNetAmount = qtyEntered * priceEntered;
            }
        }

        //	Set default
        lineNetAmount ??= (PriceActual ?? 0m) * (QtyInvoiced ?? 0m);
        var documentLevel = getTax().IsDocumentLevel == "Y";

        //	juddm: Tax Exempt & Tax Included in Price List & not Document Level - Adjust Line Amount
        //  http://sourceforge.net/tracker/index.php?func=detail&aid=1733602&group_id=176962&atid=879332
        if (isTaxIncluded() && !documentLevel)
        {
            var taxStdAmt = 0m;
            var taxThisAmt = 0m;

            var invoiceTax = getTax();
            MTax? stdTax = null;

            var product = getProduct();
            if (product is null)
            {
                var charge = getCharge();
                if (charge is not null) // Charge
                {
                    stdTax = new MTax(GetCtx(),
                        new MTaxCategory(GetCtx(), charge.C_TaxCategory_ID, Get_TrxName())
                            .GetDefaultTax().C_Tax_ID,
                        Get_TrxName());
                }
            }
            else // Product
            {
                stdTax = new MTax(GetCtx(),
                    new MTaxCategory(GetCtx(), product.C_TaxCategory_ID, Get_TrxName())
                        .GetDefaultTax().C_Tax_ID,
                    Get_TrxName());
            }

            if (stdTax is not null)
            {
                Log.Fine("stdTax rate is " + stdTax.Rate);
                Log.Fine("invoiceTax rate is " + invoiceTax.Rate);

                taxThisAmt += invoiceTax.CalculateTax(lineNetAmount, isTaxIncluded(), getPrecision());
                taxStdAmt += stdTax.CalculateTax(lineNetAmount, isTaxIncluded(), getPrecision());

                lineNetAmount = lineNetAmount - taxStdAmt + taxThisAmt;

                Log.Fine("Price List includes Tax and Tax Changed on Invoice Line: New Tax Amt: "
                         + taxThisAmt + " Standard Tax Amt: " + taxStdAmt + " Line Net Amt: " + lineNetAmount);
            }
        }

        if (lineNetAmount is { } netAmount)
        {
            //	Java rounds only when the scale exceeds the precision; decimal.Round is a no-op otherwise.
            lineNetAmount = Math.Round(netAmount, getPrecision(), MidpointRounding.AwayFromZero);
        }

        Set_ValueNoCheck(COLUMNNAME_LineNetAmt, lineNetAmount);
    }

    /// <summary>Sets the line net amount.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="lineNetAmt">Line net amount.</param>
    public void setLineNetAmt(decimal? lineNetAmt) => Set_ValueNoCheck(COLUMNNAME_LineNetAmt, lineNetAmt);

    /// <summary>Gets the charge.</summary>
    /// <returns>Charge or <see langword="null"/>.</returns>
    public MCharge? getCharge()
    {
        if (m_charge is null && C_Charge_ID != 0)
        {
            m_charge = MCharge.Get(GetCtx(), C_Charge_ID);
        }

        return m_charge;
    }

    /// <summary>Gets the tax.</summary>
    /// <remarks>Java's member is <c>protected</c>; the port keeps it <c>internal</c> (same assembly).</remarks>
    /// <returns>Tax.</returns>
    internal MTax getTax()
    {
        m_tax ??= MTax.Get(GetCtx(), C_Tax_ID);
        return m_tax;
    }

    /// <summary>Sets the quantity invoiced and entered.</summary>
    /// <param name="Qty">Quantity.</param>
    public void setQty(int Qty) => setQty((decimal)Qty);

    /// <summary>Sets the quantity invoiced and entered.</summary>
    /// <param name="Qty">Quantity.</param>
    public void setQty(decimal? Qty)
    {
        setQtyEntered(Qty);
        setQtyInvoiced(QtyEntered);
    }

    /// <summary>Sets the quantity entered, enforcing the entered UOM.</summary>
    /// <param name="qtyEntered">Quantity entered.</param>
    public void setQtyEntered(decimal? qtyEntered)
    {
        if (qtyEntered is { } qty && C_UOM_ID != 0)
        {
            var precision = MUOM.GetPrecision(GetCtx(), C_UOM_ID);
            qtyEntered = Math.Round(qty, precision, MidpointRounding.AwayFromZero);
        }

        QtyEntered = qtyEntered;
    }

    /// <summary>Sets the quantity invoiced, enforcing the product UOM.</summary>
    /// <param name="qtyInvoiced">Quantity invoiced.</param>
    public void setQtyInvoiced(decimal? qtyInvoiced)
    {
        var product = getProduct();
        if (qtyInvoiced is { } qty && product is not null)
        {
            var precision = product.GetUOMPrecision();
            qtyInvoiced = Math.Round(qty, precision, MidpointRounding.AwayFromZero);
        }

        QtyInvoiced = qtyInvoiced;
    }

    /// <summary>Sets the product and its UOM (or clears both).</summary>
    /// <param name="product">Product.</param>
    public void setProduct(MProduct? product)
    {
        m_product = product;
        if (m_product is not null)
        {
            M_Product_ID = m_product.M_Product_ID;
            setC_UOM_ID(m_product.C_UOM_ID);
        }
        else
        {
            M_Product_ID = 0;
            setC_UOM_ID(0);
        }

        setM_AttributeSetInstance_ID(0);
    }

    /// <summary>Sets the product, optionally taking the UOM from it.</summary>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="setUOM">Set the UOM from the product.</param>
    public void setM_Product_ID(int M_Product_ID, bool setUOM)
    {
        if (setUOM)
        {
            setProduct(MProduct.Get(GetCtx(), M_Product_ID));
        }
        else
        {
            base.M_Product_ID = M_Product_ID;
        }

        setM_AttributeSetInstance_ID(0);
    }

    /// <summary>Sets the product and UOM.</summary>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="C_UOM_ID">UOM.</param>
    public void setM_Product_ID(int M_Product_ID, int C_UOM_ID)
    {
        base.M_Product_ID = M_Product_ID;
        setC_UOM_ID(C_UOM_ID);
        setM_AttributeSetInstance_ID(0);
    }

    /// <summary>Gets the product.</summary>
    /// <returns>Product or <see langword="null"/>.</returns>
    public MProduct? getProduct()
    {
        if (m_product is null && M_Product_ID != 0)
        {
            m_product = MProduct.Get(GetCtx(), M_Product_ID);
        }

        return m_product;
    }

    /// <summary>Gets the project (line value, or the invoice header value).</summary>
    /// <returns>Project.</returns>
    public int getC_Project_ID()
    {
        var ii = base.C_Project_ID;
        if (ii == 0)
        {
            ii = getParent().C_Project_ID;
        }

        return ii;
    }

    /// <summary>Gets the activity (line value, or the invoice header value).</summary>
    /// <returns>Activity.</returns>
    public int getC_Activity_ID()
    {
        var ii = base.C_Activity_ID;
        if (ii == 0)
        {
            ii = getParent().C_Activity_ID;
        }

        return ii;
    }

    /// <summary>Gets the campaign (line value, or the invoice header value).</summary>
    /// <returns>Campaign.</returns>
    public int getC_Campaign_ID()
    {
        var ii = base.C_Campaign_ID;
        if (ii == 0)
        {
            ii = getParent().C_Campaign_ID;
        }

        return ii;
    }

    /// <summary>Gets the transaction organization (line value, or the invoice header value).</summary>
    /// <returns>Transaction organization.</returns>
    public int getAD_OrgTrx_ID()
    {
        var ii = base.AD_OrgTrx_ID;
        if (ii == 0)
        {
            ii = getParent().AD_OrgTrx_ID;
        }

        return ii;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MInvoiceLine[" + GetID() + "," + Line
           + ",QtyInvoiced=" + QtyInvoiced
           + ",LineNetAmt=" + LineNetAmt
           + "]";

    /// <summary>Gets the (product/charge) name.</summary>
    /// <returns>Name.</returns>
    public string? getName()
    {
        if (m_name is null)
        {
            var sql = "SELECT COALESCE (p.Name, c.Name) "
                      + "FROM C_InvoiceLine il"
                      + " LEFT OUTER JOIN M_Product p ON (il.M_Product_ID=p.M_Product_ID)"
                      + " LEFT OUTER JOIN C_Charge C ON (il.C_Charge_ID=c.C_Charge_ID) "
                      + "WHERE C_InvoiceLine_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(sql, [C_InvoiceLine_ID], Get_TrxName());
                using var rs = statement.ExecuteReader();
                if (rs.Read())
                {
                    m_name = rs.IsDBNull(0) ? null : rs.GetString(0);
                }

                if (m_name is null)
                {
                    m_name = "??";
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "getName", e);
            }
        }

        return m_name;
    }

    /// <summary>Sets the temporary (cached) name.</summary>
    /// <param name="tempName">Cached name.</param>
    public void setName(string? tempName) => m_name = tempName;

    /// <summary>
    /// Gets the description text (for JSP access, as opposed to <c>isDescription</c>).
    /// </summary>
    /// <returns>Description.</returns>
    public string? GetDescriptionText() => Description;

    /// <summary>Gets the currency precision.</summary>
    /// <returns>Precision.</returns>
    public int getPrecision()
    {
        if (m_precision is { } precision)
        {
            return precision;
        }

        var sql = "SELECT c.StdPrecision "
                  + "FROM C_Currency c INNER JOIN C_Invoice x ON (x.C_Currency_ID=c.C_Currency_ID) "
                  + "WHERE x.C_Invoice_ID=?";
        var i = DB.GetSQLValue(Get_TrxName(), sql, C_Invoice_ID);
        if (i < 0)
        {
            Log.Warning("getPrecision = " + i + " - set to 2");
            i = 2;
        }

        m_precision = i;
        return i;
    }

    /// <summary>Whether the tax is included in the amount.</summary>
    /// <returns><see langword="true"/> if tax is included.</returns>
    public bool isTaxIncluded()
    {
        if (m_M_PriceList_ID == 0)
        {
            m_M_PriceList_ID = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_PriceList_ID FROM C_Invoice WHERE C_Invoice_ID=?",
                C_Invoice_ID);
        }

        var pl = MPriceList.Get(GetCtx(), m_M_PriceList_ID, Get_TrxName());
        return pl.IsTaxIncluded == "Y";
    }

    /// <summary>Whether the line is a description line.</summary>
    /// <returns><see langword="true"/> when <c>IsDescription</c> is <c>Y</c>.</returns>
    private bool isDescription() => IsDescription == "Y";

    /// <summary>Sets the invoice id.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cInvoiceId">Invoice.</param>
    public void setC_Invoice_ID(int cInvoiceId) => Set_ValueNoCheck(COLUMNNAME_C_Invoice_ID, cInvoiceId);

    /// <summary>Sets the order line id.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cOrderLineId">Order line.</param>
    public void setC_OrderLine_ID(int cOrderLineId) => Set_ValueNoCheck(COLUMNNAME_C_OrderLine_ID, cOrderLineId);

    /// <summary>Sets the shipment line id.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="mInOutLineId">Shipment line.</param>
    public void setM_InOutLine_ID(int mInOutLineId) => Set_ValueNoCheck(COLUMNNAME_M_InOutLine_ID, mInOutLineId);

    /// <summary>Sets the UOM.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cUomId">UOM.</param>
    public void setC_UOM_ID(int cUomId) => Set_ValueNoCheck(COLUMNNAME_C_UOM_ID, cUomId);

    /// <summary>Sets the project phase.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cProjectPhaseId">Project phase.</param>
    public void setC_ProjectPhase_ID(int cProjectPhaseId)
        => Set_ValueNoCheck(COLUMNNAME_C_ProjectPhase_ID, cProjectPhaseId);

    /// <summary>Sets the project task.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cProjectTaskId">Project task.</param>
    public void setC_ProjectTask_ID(int cProjectTaskId)
        => Set_ValueNoCheck(COLUMNNAME_C_ProjectTask_ID, cProjectTaskId);

    /// <summary>Sets the resource assignment.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="sResourceAssignmentId">Resource assignment.</param>
    public void setS_ResourceAssignment_ID(int sResourceAssignmentId)
        => Set_ValueNoCheck(COLUMNNAME_S_ResourceAssignment_ID, sResourceAssignmentId);

    /// <summary>Returns the reversal line id (DocumentReversalLineEnable contract).</summary>
    /// <returns>Reversal line id.</returns>
    public int GetReversalLine_ID() => ReversalLine_ID;

    /// <summary>Sets the reversal line id (DocumentReversalLineEnable contract).</summary>
    /// <param name="reversalLineId">Reversal line id.</param>
    public void SetReversalLine_ID(int reversalLineId) => ReversalLine_ID = reversalLineId;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        Log.Fine("New=" + newRecord);
        if (newRecord && getParent().isComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "C_InvoiceLine"));
            return false;
        }

        // Re-set invoice header (need to update m_IsSOTrx flag) - phib [ 1686773 ]
        setInvoice(getParent());
        //	Charge
        if (C_Charge_ID != 0)
        {
            if (M_Product_ID != 0)
            {
                M_Product_ID = 0;
            }
        }
        else //	Set Product Price
        {
            if (!m_priceSet
                && 0m.CompareTo(PriceActual ?? 0m) == 0
                && 0m.CompareTo(PriceList ?? 0m) == 0)
            {
                setPrice();
            }
        }

        //	Set Tax
        if (C_Tax_ID == 0)
        {
            setTax();
        }

        //	Get Line No
        if (Line == 0)
        {
            var sql = "SELECT COALESCE(MAX(Line),0)+10 FROM C_InvoiceLine WHERE C_Invoice_ID=?";
            var ii = DB.GetSQLValue(Get_TrxName(), sql, C_Invoice_ID);
            Line = ii;
        }

        //	UOM
        if (C_UOM_ID == 0)
        {
            var cUomId = MUOM.GetDefault_UOM_ID(GetCtx());
            if (cUomId > 0)
            {
                setC_UOM_ID(cUomId);
            }
        }

        //	Qty Precision
        if (newRecord || Is_ValueChanged(COLUMNNAME_QtyEntered))
        {
            setQtyEntered(QtyEntered);
        }

        if (newRecord || Is_ValueChanged(COLUMNNAME_QtyInvoiced))
        {
            setQtyInvoiced(QtyInvoiced);
        }

        //	Calculations & Rounding
        setLineNetAmt();
        // TaxAmt recalculations should be done if the TaxAmt is zero
        // or this is an Invoice(Customer) - teo_sarca, globalqss [ 1686773 ]
        if ((TaxAmt ?? 0m).CompareTo(0m) == 0)
        {
            setTaxAmt();
        }

        //
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord
            || (!newRecord && Is_ValueChanged(COLUMNNAME_C_Tax_ID) && !getParent().Get_ValueAsBoolean(X_C_Invoice.COLUMNNAME_Processed))
            || (!newRecord && Is_ValueChanged(COLUMNNAME_QtyEntered) && !getParent().Get_ValueAsBoolean(X_C_Invoice.COLUMNNAME_Processed))
            || (!newRecord && Is_ValueChanged(COLUMNNAME_PriceActual) && !getParent().Get_ValueAsBoolean(X_C_Invoice.COLUMNNAME_Processed))
            || (!newRecord && Is_ValueChanged(COLUMNNAME_TaxAmt) && !getParent().Get_ValueAsBoolean(X_C_Invoice.COLUMNNAME_Processed)))
        {
            return updateHeaderTax();
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        // reset shipment line invoiced flag
        if (M_InOutLine_ID > 0)
        {
            var sLine = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
            sLine.IsInvoiced = "N";
            sLine.SaveEx();
        }

        return updateHeaderTax();
    }

    /// <summary>Updates the tax and the invoice header.</summary>
    /// <returns><see langword="true"/> when the header was updated.</returns>
    private bool updateHeaderTax()
    {
        // Update header only if the document is not processed - teo_sarca BF [ 2317305 ]
        if (!getParent().Get_ValueAsBoolean(X_C_Invoice.COLUMNNAME_Processed))
        {
            getParent().CalculateTaxTotal();
        }

        //	Update Invoice Header
        var sql = "UPDATE C_Invoice i"
                  + " SET TotalLines="
                  + "(SELECT COALESCE(SUM(LineNetAmt),0) FROM C_InvoiceLine il WHERE i.C_Invoice_ID=il.C_Invoice_ID) "
                  + "WHERE C_Invoice_ID=?";
        var no = DB.ExecuteUpdateEx(sql, [C_Invoice_ID], Get_TrxName());
        if (no != 1)
        {
            Log.Warning("(1) #" + no);
        }

        if (isTaxIncluded())
        {
            sql = "UPDATE C_Invoice i "
                  + " SET GrandTotal=TotalLines "
                  + "WHERE C_Invoice_ID=?";
        }
        else
        {
            sql = "UPDATE C_Invoice i "
                  + " SET GrandTotal=TotalLines+"
                  + "(SELECT COALESCE(SUM(TaxAmt),0) FROM C_InvoiceTax it WHERE i.C_Invoice_ID=it.C_Invoice_ID) "
                  + "WHERE C_Invoice_ID=?";
        }

        no = DB.ExecuteUpdateEx(sql, [C_Invoice_ID], Get_TrxName());
        if (no != 1)
        {
            Log.Warning("(2) #" + no);
        }

        m_parent = null;

        return no == 1;
    }

    /// <summary>
    /// Retrieves the shipment line id associated with the invoice line.
    /// </summary>
    /// <returns>Shipment line id.</returns>
    public int getInOutLineId()
    {
        var inOutLineId = M_InOutLine_ID;
        //	Validate
        if (inOutLineId <= 0)
        {
            if (getParent().isSOTrx())
            {
                inOutLineId = DB.GetSQLValue(Get_TrxName(),
                    "SELECT il.M_InOutLine_ID "
                    + "FROM M_InOutLine il "
                    + "WHERE il.C_OrderLine_ID = ? "
                    + "AND EXISTS(SELECT 1 FROM "
                    + "						M_InOut i "
                    + "						WHERE i.M_InOut_ID = il.M_InOut_ID "
                    + "						AND i.DocStatus IN('CO', 'CL'))", C_OrderLine_ID);
            }

            //
            if (inOutLineId == -1)
            {
                inOutLineId = 0;
            }
        }

        return inOutLineId;
    }

    /// <summary>
    /// Allocates the landed costs of this line.
    /// </summary>
    /// <remarks>
    /// GAP: Java re-creates the <c>C_LandedCostAllocation</c> rows of the line from its
    /// <c>MLandedCost</c> rules (single/multiple criteria, base values, rounding). Neither <c>MLandedCost</c> nor
    /// <c>MLandedCostAllocation</c> is ported, so the Java allocation algorithm cannot be reproduced and this member
    /// returns the success message. No allocation rows are created, deleted or re-rounded.
    /// </remarks>
    /// <returns>Error message, or "" when there is no error.</returns>
    public string allocateLandedCosts()
    {
        Log.Warning("MLandedCost/MLandedCostAllocation are not ported - landed-cost allocation skipped for "
                    + this);
        return "";
    }

    /// <summary>
    /// Copies the landed costs from another invoice line.
    /// </summary>
    /// <remarks>
    /// GAP: Java copies the source line's <c>MLandedCost</c> rules. The class is not ported, so no rows are copied and
    /// 0 is returned.
    /// </remarks>
    /// <param name="otherInvoiceLine">Invoice line.</param>
    /// <returns>Number of copied rules (always 0, see the remarks).</returns>
    public int copyLandedCostFrom(MInvoiceLine? otherInvoiceLine)
    {
        if (otherInvoiceLine is null)
        {
            return 0;
        }

        Log.Warning("MLandedCost is not ported - landed costs not copied for " + otherInvoiceLine);
        return 0;
    }

    /// <summary>
    /// Sets the line from an RMA line.
    /// </summary>
    /// <remarks>
    /// Java takes <c>MRMALine</c>, which is not ported; the generated <see cref="X_M_RMALine"/> row is used instead.
    /// Gaps: the columns Java's <c>MRMALine</c> derives from its shipment/order/invoice line chain
    /// (<c>M_Product_ID</c>, <c>C_UOM_ID</c>, <c>C_Tax_ID</c>, <c>C_Project_ID</c>, <c>C_Activity_ID</c>,
    /// <c>C_Campaign_ID</c>) are not available on the generated row and are therefore not set here.
    /// </remarks>
    /// <param name="rmaLine">RMA line.</param>
    public void setRMALine(X_M_RMALine rmaLine)
    {
        // Check if this invoice is CreditMemo - teo_sarca [ 2804142 ]
        if (!getParent().isCreditMemo())
        {
            throw new AdempiereException("InvoiceNotCreditMemo");
        }

        AD_Org_ID = rmaLine.AD_Org_ID;
        M_RMALine_ID = rmaLine.M_RMALine_ID;
        Description = rmaLine.Description;
        Line = rmaLine.Line;
        C_Charge_ID = rmaLine.C_Charge_ID;
        setPrice(rmaLine.Amt);
        var qty = rmaLine.Qty ?? 0m;
        if (rmaLine.QtyInvoiced is { } qtyInvoiced)
        {
            qty -= qtyInvoiced;
        }

        setQty(qty);
        setLineNetAmt();
        setTaxAmt();
        LineTotalAmt = rmaLine.LineNetAmt;
    }
}
