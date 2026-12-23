using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Order line model.
/// Port of <c>org.compiere.model.MOrderLine</c> (1,256 lines).
/// </summary>
/// <remarks>
/// <para>Substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over <see cref="DbDataReader"/>;
/// <c>Env.ZERO</c> → <c>0m</c> (the port has no <c>Env.ZERO</c>); <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/>; <c>StringBuffer</c> → <see cref="string"/>
/// concatenation; <c>IllegalStateException</c> → <see cref="InvalidOperationException"/>.</para>
/// <para>Naming: the generated <see cref="X_C_OrderLine"/> base exposes properties instead of Java's
/// <c>get*/set*</c> pairs, so getters become property reads. Where Java <em>overrides</em> a generated setter or sets a
/// getter-only column, the member is kept as a Java-named method (<c>setQtyEntered</c>, <c>setQtyOrdered</c>,
/// <c>setQtyDelivered</c>, <c>setC_UOM_ID</c>, …) writing through <c>PO.Set_ValueNoCheck</c>, which is exactly what the
/// Java generated setter does for a non-updateable column. Those methods are public because <c>MOrder</c> writes line
/// columns from a different class (Java reaches the public generated setters there).</para>
/// <para>Classes the Java class uses that were ported separately in the same namespace (<c>Compiere.Model.Documents</c>)
/// and are used here as in Java: <c>MProductPricing</c> (price calculation), <c>MPriceList</c> (tax-included flag) and
/// <c>Tax</c> (tax determination). Since <c>ProductNotOnPriceListException</c> is not ported, the same
/// <c>@ProductNotOnPriceList@</c> message is raised as an <see cref="AdempiereException"/>.</para>
/// <para>Remaining gaps:</para>
/// <list type="bullet">
/// <item><c>MInOutLine</c>/<c>MInvoiceLine</c> — <see cref="setRef_InOutLine"/> and <see cref="setRef_InvoiceLine"/>
/// are omitted (the RMA reference setters need the shipment/invoice line models, which are not ported).</item>
/// <item><c>MRequisitionLine.unlinkC_OrderLine_ID</c> — <see cref="BeforeDelete"/> runs the same <c>UPDATE</c> the Java
/// method performs (it only nulls <c>C_OrderLine_ID</c> on the matching requisition lines).</item>
/// <item><c>MCharge.getC_TaxCategory()</c> is not part of the ported <c>MCharge</c>; the tax category is read from its
/// <c>C_TaxCategory_ID</c> column instead.</item>
/// </list>
/// </remarks>
public class MOrderLine : X_C_OrderLine, IDocumentLine
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MOrderLine));

    /// <summary>Price list of the parent order.</summary>
    private int m_M_PriceList_ID;

    /// <summary>Whether the parent order is a sales transaction.</summary>
    private bool m_IsSOTrx = true;

    /// <summary>Product pricing (Java's <c>m_productPrice</c>).</summary>
    private MProductPricing? m_productPrice;

    /// <summary>Tax (cached).</summary>
    private MTax? m_tax;

    /// <summary>Cached currency precision.</summary>
    private int? m_precision;

    /// <summary>Product (cached).</summary>
    private MProduct? m_product;

    /// <summary>Charge (cached).</summary>
    private MCharge? m_charge;

    /// <summary>Parent order (cached).</summary>
    private MOrder? m_parent;

    /// <summary>
    /// Gets the unreserved quantity of a product in a warehouse.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_Warehouse_ID">Warehouse.</param>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="M_AttributeSetInstance_ID">Attribute set instance; 0 ignores it.</param>
    /// <param name="excludeC_OrderLine_ID">Order line to exclude.</param>
    /// <returns>Unreserved quantity; <c>0m</c> when nothing matches or on error.</returns>
    public static decimal? getNotReserved(IDictionary<string, object?> ctx, int M_Warehouse_ID,
        int M_Product_ID, int M_AttributeSetInstance_ID, int excludeC_OrderLine_ID)
    {
        decimal? retValue = 0m;
        var sql = "SELECT SUM(QtyOrdered-QtyDelivered-QtyReserved) "
                  + "FROM C_OrderLine ol"
                  + " INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) "
                  + "WHERE ol.M_Warehouse_ID=?" //	#1
                  + " AND M_Product_ID=?" //	#2
                  + " AND o.IsSOTrx='Y' AND o.DocStatus='DR'"
                  + " AND QtyOrdered-QtyDelivered-QtyReserved<>0"
                  + " AND ol.C_OrderLine_ID<>?";
        if (M_AttributeSetInstance_ID != 0)
        {
            sql += " AND M_AttributeSetInstance_ID=?";
        }

        var parameters = new List<object?> { M_Warehouse_ID, M_Product_ID, excludeC_OrderLine_ID };
        if (M_AttributeSetInstance_ID != 0)
        {
            parameters.Add(M_AttributeSetInstance_ID);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, null);
            using var rs = statement.ExecuteReader();
            if (rs.Read())
            {
                retValue = rs.IsDBNull(0) ? null : rs.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (retValue is { } unreserved)
        {
            s_log.Fine(unreserved.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        else
        {
            s_log.Fine("-");
        }

        return retValue;
    }

    /// <summary>
    /// Creates or loads an order line.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_OrderLine_ID">Order line to load; 0 creates a new line.</param>
    /// <param name="trxName">Transaction.</param>
    public MOrderLine(IDictionary<string, object?> ctx, int C_OrderLine_ID, string? trxName = null)
        : base(ctx, C_OrderLine_ID, trxName)
    {
        if (C_OrderLine_ID == 0)
        {
            //	setC_Order_ID (0);
            //	setLine (0);
            //	setM_Warehouse_ID (0);	// @M_Warehouse_ID@
            //	setC_BPartner_ID(0);
            //	setC_BPartner_Location_ID (0);	// @C_BPartner_Location_ID@
            //	setC_Currency_ID (0);	// @C_Currency_ID@
            //	setDateOrdered (new Timestamp(System.currentTimeMillis()));	// @DateOrdered@
            //
            //	setC_Tax_ID (0);
            //	setC_UOM_ID (0);
            //
            FreightAmt = 0m;
            setLineNetAmt(0m);
            //
            PriceEntered = 0m;
            setPriceActual(0m);
            PriceLimit = 0m;
            PriceList = 0m;
            //
            setM_AttributeSetInstance_ID(0);
            //
            QtyEntered = 0m;
            QtyOrdered = 0m; // 1
            setQtyDelivered(0m);
            setQtyInvoiced(0m);
            setQtyReserved(0m);
            //
            IsDescription = "N";
            Processed = "N";
            Line = 0;
        }
    }

    /// <summary>
    /// Creates a new line for an order, copying the header defaults.
    /// </summary>
    /// <param name="order">Parent order; must be saved.</param>
    public MOrderLine(MOrder order)
        : this(order.GetCtx(), 0, order.Get_TrxName())
    {
        if (order.GetID() == 0)
        {
            throw new ArgumentException("Header not saved");
        }

        setC_Order_ID(order.C_Order_ID); //	parent
        setOrder(order);
    }

    /// <summary>Loads a line from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MOrderLine(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Sets the defaults from the order. Does not set the parent reference.
    /// </summary>
    /// <param name="order">Order.</param>
    public void setOrder(MOrder order)
    {
        SetClientOrg(order);
        setC_BPartner_ID(order.C_BPartner_ID);
        C_BPartner_Location_ID = order.C_BPartner_Location_ID;
        setM_Warehouse_ID(order.M_Warehouse_ID);
        DateOrdered = order.DateOrdered;
        DatePromised = order.DatePromised;
        setC_Currency_ID(order.C_Currency_ID);
        //
        setHeaderInfo(order); //	sets m_order
        //	Don't set Activity, etc as they are overwrites
    }

    /// <summary>
    /// Sets the header information of the parent order.
    /// </summary>
    /// <param name="order">Order.</param>
    public void setHeaderInfo(MOrder order)
    {
        m_parent = order;
        m_precision = order.GetPrecision();
        m_M_PriceList_ID = order.M_PriceList_ID;
        m_IsSOTrx = order.isSOTrx();
    }

    /// <summary>Gets the parent order, loading it when needed.</summary>
    /// <returns>Parent order.</returns>
    public MOrder getParent()
    {
        var parent = m_parent;
        if (parent is null)
        {
            parent = new MOrder(GetCtx(), C_Order_ID, Get_TrxName());
            m_parent = parent;
        }

        return parent;
    }

    /// <summary>
    /// Sets price entered and actual (use when the line UOM is the product UOM).
    /// </summary>
    /// <param name="priceActual">Price.</param>
    public void setPrice(decimal? priceActual)
    {
        PriceEntered = priceActual;
        setPriceActual(priceActual);
    }

    /// <summary>
    /// Sets the actual price.
    /// </summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="priceActual">Actual price.</param>
    public void setPriceActual(decimal? priceActual)
    {
        if (priceActual is null)
        {
            throw new ArgumentException("PriceActual is mandatory");
        }

        Set_ValueNoCheck(COLUMNNAME_PriceActual, priceActual);
    }

    /// <summary>
    /// Sets the price from the order's standard price list. Uses the price list of the parent order (a new line gets
    /// it from <see cref="setHeaderInfo"/>).
    /// </summary>
    public void setPrice()
    {
        if (M_Product_ID == 0)
        {
            return;
        }

        if (m_M_PriceList_ID == 0)
        {
            throw new InvalidOperationException("PriceList unknown!");
        }

        setPrice(m_M_PriceList_ID);
    }

    /// <summary>
    /// Sets the price from a price list.
    /// </summary>
    /// <remarks>Substitution for the absent <c>MProductPricing</c>: reads the newest valid product price of the price
    /// list. See the class remarks for the precise gap.</remarks>
    /// <param name="M_PriceList_ID">Price list.</param>
    public void setPrice(int M_PriceList_ID)
    {
        if (M_Product_ID == 0)
        {
            return;
        }

        //
        s_log.Fine(ToString() + " - M_PriceList_ID=" + M_PriceList_ID);
        getProductPricing(M_PriceList_ID);
        var productPrice = m_productPrice!;
        setPriceActual(productPrice.GetPriceStd());
        PriceList = productPrice.GetPriceList();
        PriceLimit = productPrice.GetPriceLimit();
        //
        if ((QtyEntered ?? 0m) == (QtyOrdered ?? 0m))
        {
            PriceEntered = PriceActual;
        }
        else
        {
            PriceEntered = (PriceActual ?? 0m)
                           * Math.Round((QtyOrdered ?? 0m) / (QtyEntered ?? 0m), 12, MidpointRounding.AwayFromZero);
        }

        //	Calculate Discount
        Discount = productPrice.GetDiscount();
        //	Set UOM

        if (C_UOM_ID == 0)
        {
            //	Adempiere-122 changes
            setC_UOM_ID(productPrice.GetC_UOM_ID());
        }
    }

    /// <summary>
    /// Gets and calculates the product pricing.
    /// </summary>
    /// <param name="M_PriceList_ID">Price list.</param>
    /// <returns>Product pricing.</returns>
    private MProductPricing getProductPricing(int M_PriceList_ID)
    {
        var productPrice = new MProductPricing(M_Product_ID,
            C_BPartner_ID, QtyOrdered, m_IsSOTrx, Get_TrxName());
        m_productPrice = productPrice;
        productPrice.SetM_PriceList_ID(M_PriceList_ID);
        productPrice.SetPriceDate(DateOrdered);
        //
        productPrice.CalculatePrice();
        return productPrice;
    }

    /// <summary>
    /// Sets the tax.
    /// </summary>
    /// <returns><see langword="true"/> when a tax was set.</returns>
    public bool setTax()
    {
        var ii = Tax.Get(GetCtx(), M_Product_ID, C_Charge_ID, DateOrdered, DateOrdered,
            AD_Org_ID, M_Warehouse_ID,
            C_BPartner_Location_ID, //	should be bill to
            C_BPartner_Location_ID, m_IsSOTrx, Get_TrxName());
        if (ii == 0)
        {
            s_log.Log(LogLevel.Severe, "No Tax found");
            return false;
        }

        C_Tax_ID = ii;
        return true;
    }

    /// <summary>
    /// Calculates the line net amount, with or without tax.
    /// </summary>
    public void setLineNetAmt()
    {
        //	Line Net Amt
        decimal? lineNetAmount = null;
        if (M_Product_ID != 0)
        {
            var lineProduct = MProduct.Get(GetCtx(), M_Product_ID, Get_TrxName())!;
            if (lineProduct.C_UOM_ID != C_UOM_ID
                && PriceEntered is { } priceEntered && priceEntered != 0m
                && QtyEntered is { } qtyEntered && qtyEntered != 0m)
            {
                lineNetAmount = qtyEntered * priceEntered;
            }
        }

        //	Set default
        lineNetAmount ??= (PriceActual ?? 0m) * (QtyOrdered ?? 0m);
        var documentLevel = getTax().IsDocumentLevel == "Y";

        //	juddm: Tax Exempt & Tax Included in Price List & not Document Level - Adjust Line Amount
        //  http://sourceforge.net/tracker/index.php?func=detail&aid=1733602&group_id=176962&atid=879332
        if (isTaxIncluded() && !documentLevel)
        {
            var taxStdAmt = 0m;
            var taxThisAmt = 0m;

            var orderTax = getTax();
            MTax? stdTax = null;

            //	get the standard tax
            var product = getProduct();
            if (product is null)
            {
                var charge = getCharge();
                if (charge is not null) // Charge
                {
                    //	Java: ((MTaxCategory) getCharge().getC_TaxCategory()).getDefaultTax(); the ported MCharge
                    //	exposes the column, not the MTaxCategory accessor.
                    stdTax = new MTax(GetCtx(),
                        new MTaxCategory(GetCtx(), charge.C_TaxCategory_ID, Get_TrxName()).GetDefaultTax().C_Tax_ID,
                        Get_TrxName());
                }
            }
            else // Product
            {
                stdTax = new MTax(GetCtx(),
                    new MTaxCategory(GetCtx(), product.C_TaxCategory_ID, Get_TrxName()).GetDefaultTax().C_Tax_ID,
                    Get_TrxName());
            }

            if (stdTax is not null)
            {
                s_log.Fine("stdTax rate is " + stdTax.Rate);
                s_log.Fine("orderTax rate is " + orderTax.Rate);

                taxThisAmt += orderTax.CalculateTax(lineNetAmount, isTaxIncluded(), getPrecision());
                taxStdAmt += stdTax.CalculateTax(lineNetAmount, isTaxIncluded(), getPrecision());

                lineNetAmount = lineNetAmount - taxStdAmt + taxThisAmt;

                s_log.Fine("Price List includes Tax and Tax Changed on Order Line: New Tax Amt: "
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

    /// <summary>
    /// Sets the line net amount.
    /// </summary>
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
    /// <returns>Tax.</returns>
    private MTax getTax()
    {
        var tax = m_tax;
        if (tax is null)
        {
            tax = MTax.Get(GetCtx(), C_Tax_ID);
            m_tax = tax;
        }

        return tax;
    }

    /// <summary>Gets the currency precision of the line.</summary>
    /// <returns>Precision.</returns>
    public int getPrecision()
    {
        if (m_precision is int precision)
        {
            return precision;
        }

        //
        if (C_Currency_ID == 0)
        {
            setOrder(getParent());
            if (m_precision is int parentPrecision)
            {
                return parentPrecision;
            }
        }

        if (C_Currency_ID != 0)
        {
            var cur = MCurrency.Get(GetCtx(), C_Currency_ID);
            if (cur.GetID() != 0)
            {
                m_precision = MCurrency.GetStdPrecision(GetCtx(), C_Currency_ID);
                return MCurrency.GetStdPrecision(GetCtx(), C_Currency_ID);
            }
        }

        //	Fallback
        var sql = "SELECT c.StdPrecision "
                  + "FROM C_Currency c INNER JOIN C_Order x ON (x.C_Currency_ID=c.C_Currency_ID) "
                  + "WHERE x.C_Order_ID=?";
        var i = DB.GetSQLValue(Get_TrxName(), sql, C_Order_ID);
        m_precision = i;
        return i;
    }

    /// <summary>Sets the product and its UOM.</summary>
    /// <param name="product">Product, or <see langword="null"/> to clear.</param>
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
            Set_ValueNoCheck(COLUMNNAME_C_UOM_ID, null);
        }

        setM_AttributeSetInstance_ID(0);
    }

    /// <summary>Sets the product, optionally setting its UOM.</summary>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="setUOM">Set the product UOM too.</param>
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
    /// <param name="C_UOM_ID">UOM; 0 keeps the current one.</param>
    public void setM_Product_ID(int M_Product_ID, int C_UOM_ID)
    {
        base.M_Product_ID = M_Product_ID;
        if (C_UOM_ID != 0)
        {
            setC_UOM_ID(C_UOM_ID);
        }

        setM_AttributeSetInstance_ID(0);
    }

    /// <summary>Gets the product.</summary>
    /// <returns>Product or <see langword="null"/>.</returns>
    public MProduct? getProduct()
    {
        if (m_product is null && M_Product_ID != 0)
        {
            m_product = MProduct.Get(GetCtx(), M_Product_ID, Get_TrxName());
        }

        return m_product;
    }

    /// <summary>
    /// Sets the attribute set instance (0 is a valid id).
    /// </summary>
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
    /// Sets the warehouse; ignored when the line is already delivered/invoiced/reserved.
    /// </summary>
    /// <param name="M_Warehouse_ID">Warehouse.</param>
    public void setM_Warehouse_ID(int M_Warehouse_ID)
    {
        if (M_Warehouse_ID > 0
            && this.M_Warehouse_ID != M_Warehouse_ID
            && !canChangeWarehouse())
        {
            s_log.Severe("Ignored - Already Delivered/Invoiced/Reserved");
        }
        else
        {
            base.M_Warehouse_ID = M_Warehouse_ID;
        }
    }

    /// <summary>Whether the warehouse can be changed.</summary>
    /// <returns><see langword="true"/> when nothing was delivered or reserved.</returns>
    public bool canChangeWarehouse()
    {
        if ((QtyDelivered ?? 0m) != 0m)
        {
            s_log.SaveError("Error", Msg.Translate(GetCtx(), "QtyDelivered") + "=" + QtyDelivered);
            return false;
        }

        if ((QtyReserved ?? 0m) != 0m)
        {
            s_log.SaveError("Error", Msg.Translate(GetCtx(), "QtyReserved") + "=" + QtyReserved);
            return false;
        }

        //	We can change
        return true;
    }

    /// <summary>Gets the transaction organization, falling back to the parent order's.</summary>
    /// <remarks>Java overrides <c>getAD_OrgTrx_ID()</c>; the port hides the generated property with the same fallback.
    /// Reads keep working for the other document classes (which only read the line's transaction organization).</remarks>
    public new int AD_OrgTrx_ID
    {
        get
        {
            var ii = base.AD_OrgTrx_ID;
            if (ii == 0)
            {
                ii = getParent().AD_OrgTrx_ID;
            }

            return ii;
        }
    }

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MOrderLine[" + GetID() + ", Line=" + Line + ", Ordered=" + QtyOrdered
           + ", Delivered=" + QtyDelivered + ", Invoiced=" + QtyInvoiced + ", Reserved=" + QtyReserved
           + ", LineNet=" + LineNetAmt + "]";

    /// <summary>
    /// Adds text to the description.
    /// </summary>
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

    /// <summary>Gets the description text (JSP access).</summary>
    /// <returns>Description.</returns>
    public string? GetDescriptionText() => base.Description;

    /// <summary>Gets the name of the product or charge.</summary>
    /// <returns>Name, or "" when the line has neither.</returns>
    public string? getName()
    {
        getProduct();
        if (m_product is not null)
        {
            return m_product.Name;
        }

        if (C_Charge_ID != 0)
        {
            var charge = MCharge.Get(GetCtx(), C_Charge_ID);
            return charge?.Name;
        }

        return "";
    }

    /// <summary>Sets the charge and clears the UOM.</summary>
    /// <param name="C_Charge_ID">Charge.</param>
    public void setC_Charge_ID(int C_Charge_ID)
    {
        base.C_Charge_ID = C_Charge_ID;
        if (C_Charge_ID > 0)
        {
            Set_ValueNoCheck(COLUMNNAME_C_UOM_ID, null);
        }
    }

    /// <summary>Calculates the discount from list and actual price.</summary>
    public void setDiscount()
    {
        var list = PriceList ?? 0m;
        //	No List Price
        if (list == 0m)
        {
            return;
        }

        var discount = (list - (PriceActual ?? 0m)) * 100m / list;
        Discount = Math.Round(discount, getPrecision(), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Whether the price list includes tax.
    /// </summary>
    /// <returns><see langword="true"/> when tax is included.</returns>
    public bool isTaxIncluded()
    {
        if (m_M_PriceList_ID == 0)
        {
            m_M_PriceList_ID = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_PriceList_ID FROM C_Order WHERE C_Order_ID=?",
                C_Order_ID);
        }

        var pl = MPriceList.Get(GetCtx(), m_M_PriceList_ID, Get_TrxName());
        return pl.IsTaxIncluded == "Y";
    }

    /// <summary>Sets qty entered and ordered (use when the line UOM is the product UOM).</summary>
    /// <param name="qty">Quantity.</param>
    public void setQty(decimal? qty)
    {
        base.QtyEntered = qty;
        base.QtyOrdered = base.QtyEntered;
    }

    /// <summary>
    /// Sets the qty entered, enforcing the entered UOM precision.
    /// </summary>
    /// <param name="qtyEntered">Quantity.</param>
    public void setQtyEntered(decimal? qtyEntered)
    {
        if (qtyEntered is { } qty && C_UOM_ID != 0)
        {
            var precision = MUOM.GetPrecision(GetCtx(), C_UOM_ID);
            qtyEntered = Math.Round(qty, precision, MidpointRounding.AwayFromZero);
        }

        base.QtyEntered = qtyEntered;
    }

    /// <summary>
    /// Sets the qty ordered, enforcing the product UOM precision.
    /// </summary>
    /// <param name="qtyOrdered">Quantity.</param>
    public void setQtyOrdered(decimal? qtyOrdered)
    {
        var product = getProduct();
        if (qtyOrdered is { } qty && product is not null)
        {
            var precision = product.GetUOMPrecision();
            qtyOrdered = Math.Round(qty, precision, MidpointRounding.AwayFromZero);
        }

        base.QtyOrdered = qtyOrdered;
    }

    /// <summary>Sets the delivered qty.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="qtyDelivered">Delivered quantity.</param>
    public void setQtyDelivered(decimal? qtyDelivered) => Set_ValueNoCheck(COLUMNNAME_QtyDelivered, qtyDelivered);

    /// <summary>Sets the invoiced qty.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="qtyInvoiced">Invoiced quantity.</param>
    public void setQtyInvoiced(decimal? qtyInvoiced) => Set_ValueNoCheck(COLUMNNAME_QtyInvoiced, qtyInvoiced);

    /// <summary>Sets the reserved qty.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="qtyReserved">Reserved quantity.</param>
    public void setQtyReserved(decimal? qtyReserved) => Set_ValueNoCheck(COLUMNNAME_QtyReserved, qtyReserved);

    /// <summary>Sets the delivered date.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="dateDelivered">Delivered date.</param>
    public void setDateDelivered(DateTime? dateDelivered) => Set_ValueNoCheck(COLUMNNAME_DateDelivered, dateDelivered);

    /// <summary>Sets the invoiced date.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="dateInvoiced">Invoiced date.</param>
    public void setDateInvoiced(DateTime? dateInvoiced) => Set_ValueNoCheck(COLUMNNAME_DateInvoiced, dateInvoiced);

    /// <summary>Sets the order (parent).</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cOrderId">Order.</param>
    public void setC_Order_ID(int cOrderId) => Set_ValueNoCheck(COLUMNNAME_C_Order_ID, cOrderId);

    /// <summary>Sets the order line (identity of a copied line).</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cOrderLineId">Order line.</param>
    public void setC_OrderLine_ID(int cOrderLineId) => Set_ValueNoCheck(COLUMNNAME_C_OrderLine_ID, cOrderLineId);

    /// <summary>Sets the linked order line.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="linkOrderLineId">Linked order line.</param>
    public void setLink_OrderLine_ID(int linkOrderLineId) => Set_ValueNoCheck(COLUMNNAME_Link_OrderLine_ID, linkOrderLineId);

    /// <summary>Sets the business partner.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cBPartnerId">Business partner.</param>
    public void setC_BPartner_ID(int cBPartnerId) => Set_ValueNoCheck(COLUMNNAME_C_BPartner_ID, cBPartnerId);

    /// <summary>Sets the currency.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cCurrencyId">Currency.</param>
    public void setC_Currency_ID(int cCurrencyId) => Set_ValueNoCheck(COLUMNNAME_C_Currency_ID, cCurrencyId);

    /// <summary>Sets the UOM.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cUomId">UOM.</param>
    public void setC_UOM_ID(int cUomId) => Set_ValueNoCheck(COLUMNNAME_C_UOM_ID, cUomId);

    /// <summary>
    /// Before save.
    /// </summary>
    /// <param name="newRecord">Whether this is a new record.</param>
    /// <returns><see langword="true"/> when it can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && getParent().isComplete())
        {
            s_log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "C_OrderLine"));
            return false;
        }

        //	Get Defaults from Parent
        if (C_BPartner_ID == 0 || C_BPartner_Location_ID == 0
            || M_Warehouse_ID == 0
            || C_Currency_ID == 0)
        {
            setOrder(getParent());
        }

        if (m_M_PriceList_ID == 0)
        {
            setHeaderInfo(getParent());
        }

        //	R/O Check - Product/Warehouse Change
        if (!newRecord
            && (Is_ValueChanged("M_Product_ID") || Is_ValueChanged("M_Warehouse_ID")))
        {
            if (!canChangeWarehouse())
            {
                return false;
            }
        } //	Product Changed

        //	Charge
        if (C_Charge_ID != 0 && M_Product_ID != 0)
        {
            M_Product_ID = 0;
        }

        //	No Product
        if (M_Product_ID == 0)
        {
            setM_AttributeSetInstance_ID(0);
        }
        //	Product
        else //	Set/check Product Price
        {
            //	Set Price if Actual = 0
            if (m_productPrice is null
                && (PriceActual ?? 0m) == 0m
                && (PriceList ?? 0m) == 0m)
            {
                setPrice();
            }

            //	Check if on Price list
            if (m_productPrice is null)
            {
                getProductPricing(m_M_PriceList_ID);
            }

            if (Processed != "Y"
                && getParent().Get_ValueAsBoolean(X_C_Order.COLUMNNAME_Processed) == false
                && (newRecord
                    || Is_ValueChanged(COLUMNNAME_M_Product_ID)
                    || Is_ValueChanged(COLUMNNAME_C_UOM_ID)
                    || Is_ValueChanged(COLUMNNAME_QtyEntered)
                    || Is_ValueChanged(COLUMNNAME_Discount)
                    || Is_ValueChanged(COLUMNNAME_PriceEntered)))
            {
                var productPrice = m_productPrice!;
                if (!productPrice.IsCalculated())
                {
                    if (!getParent().isReturnOrder())
                    {
                        //	Java throws ProductNotOnPriceListException; the ported tree has no such class, so the same
                        //	@ProductNotOnPriceList@ message parts are raised directly.
                        var productName = MProduct.Get(GetCtx(), productPrice.GetM_Product_ID())?.Name;
                        var priceListName = MPriceList.Get(GetCtx(), productPrice.GetM_PriceList_ID(), null).Name;
                        throw new AdempiereException("@ProductNotOnPriceList@ - @Line@:" + Line
                                                     + ", @M_Product_ID@:" + productName
                                                     + ", @M_PriceList_ID@:" + priceListName
                                                     + ", @Date@:" + productPrice.GetPriceDate());
                    }
                }
                else if (newRecord
                         || Is_ValueChanged(COLUMNNAME_M_Product_ID)
                         || Is_ValueChanged(COLUMNNAME_C_UOM_ID)
                         || Is_ValueChanged(COLUMNNAME_QtyEntered)
                         || Is_ValueChanged(COLUMNNAME_PriceEntered))
                {
                    if (!getParent().isReturnOrder())
                    {
                        PriceList = productPrice.GetPriceList();
                        PriceLimit = productPrice.GetPriceLimit();
                        Discount = productPrice.GetDiscount();
                    }
                }
            }
        }

        //	UOM
        if (C_UOM_ID == 0
            && (M_Product_ID != 0
                || (PriceEntered ?? 0m) != 0m
                || C_Charge_ID != 0))
        {
            var C_UOM_ID = MUOM.GetDefault_UOM_ID(GetCtx());
            if (C_UOM_ID > 0)
            {
                setC_UOM_ID(C_UOM_ID);
            }
        }

        //	Qty Precision
        if (newRecord || Is_ValueChanged("QtyEntered"))
        {
            setQtyEntered(QtyEntered);
        }

        if (newRecord || Is_ValueChanged("QtyOrdered"))
        {
            setQtyOrdered(QtyOrdered);
        }

        //	Qty on instance ASI for SO
        if (getParent().isSOTrx()
            && !getParent().isReturnOrder()
            && M_AttributeSetInstance_ID != 0
            && (newRecord || Is_ValueChanged("M_Product_ID")
                || Is_ValueChanged("M_AttributeSetInstance_ID")
                || Is_ValueChanged("M_Warehouse_ID")))
        {
            var product = getProduct()!;
            if ("Y".Equals(product.IsStocked, StringComparison.Ordinal))
            {
                var M_AttributeSet_ID = product.M_AttributeSet_ID;
                var isInstance = M_AttributeSet_ID != 0;
                if (isInstance)
                {
                    var mas = MAttributeSet.Get(GetCtx(), M_AttributeSet_ID)!;
                    isInstance = mas.IsInstanceAttribute == "Y";
                }

                //	Max
                if (isInstance)
                {
                    var storages = MStorage.GetWarehouse(GetCtx(),
                        M_Warehouse_ID, M_Product_ID, M_AttributeSetInstance_ID,
                        M_AttributeSet_ID, false, null, true, Get_TrxName());
                    var qty = 0m;
                    for (var i = 0; i < storages.Length; i++)
                    {
                        if (storages[i].M_AttributeSetInstance_ID == M_AttributeSetInstance_ID)
                        {
                            qty += storages[i].QtyOnHand ?? 0m;
                        }
                    }

                    if ((QtyOrdered ?? 0m) > qty)
                    {
                        s_log.Warning("Qty - Stock=" + qty + ", Ordered=" + QtyOrdered);
                        s_log.SaveError("QtyInsufficient", "=" + qty);
                        return false;
                    }
                }
            } //	stocked
        } //	SO instance

        //	FreightAmt Not used
        if ((FreightAmt ?? 0m) != 0m)
        {
            FreightAmt = 0m;
        }

        //	Set Tax
        if (C_Tax_ID == 0)
        {
            setTax();
        }

        //	Get Line No
        if (Line == 0)
        {
            var sql = "SELECT COALESCE(MAX(Line),0)+10 FROM C_OrderLine WHERE C_Order_ID=?";
            var ii = DB.GetSQLValue(Get_TrxName(), sql, C_Order_ID);
            Line = ii;
        }

        //	Calculations & Rounding
        setLineNetAmt(); //	extended Amount with or without tax
        setDiscount();

        return true;
    }

    /// <summary>
    /// Before delete.
    /// </summary>
    /// <returns><see langword="true"/> when it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        //	R/O Check - Something delivered. etc.
        if ((QtyDelivered ?? 0m) != 0m)
        {
            s_log.SaveError("DeleteError", Msg.Translate(GetCtx(), "QtyDelivered") + "=" + QtyDelivered);
            return false;
        }

        if ((QtyInvoiced ?? 0m) != 0m)
        {
            s_log.SaveError("DeleteError", Msg.Translate(GetCtx(), "QtyInvoiced") + "=" + QtyInvoiced);
            return false;
        }

        if ((QtyReserved ?? 0m) != 0m)
        {
            //	For PO should be On Order
            s_log.SaveError("DeleteError", Msg.Translate(GetCtx(), "QtyReserved") + "=" + QtyReserved);
            return false;
        }

        // UnLink All Requisitions
        //	Substitution for MRequisitionLine.unlinkC_OrderLine_ID (MRequisitionLine is not ported); Java nulls
        //	C_OrderLine_ID on every matching requisition line.
        DB.ExecuteUpdateEx("UPDATE M_RequisitionLine SET C_OrderLine_ID=NULL WHERE C_OrderLine_ID=?",
            [GetID()], Get_TrxName());

        return true;
    }

    /// <summary>
    /// After save.
    /// </summary>
    /// <param name="newRecord">Whether this is a new record.</param>
    /// <param name="success">Whether the save succeeded.</param>
    /// <returns>Whether the save succeeded.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord
            || (!newRecord && Is_ValueChanged(MOrderLine.COLUMNNAME_C_Tax_ID)
                && !getParent().Get_ValueAsBoolean(X_C_Order.COLUMNNAME_Processed))
            || (!newRecord && Is_ValueChanged(MOrderLine.COLUMNNAME_LineNetAmt)
                && !getParent().Get_ValueAsBoolean(X_C_Order.COLUMNNAME_Processed))
            || (!newRecord && Is_ValueChanged(MOrderLine.COLUMNNAME_QtyEntered)
                && !getParent().Get_ValueAsBoolean(X_C_Order.COLUMNNAME_Processed))
            || (!newRecord && Is_ValueChanged(MOrderLine.COLUMNNAME_PriceActual)
                && !getParent().Get_ValueAsBoolean(X_C_Order.COLUMNNAME_Processed)))
        {
            return updateHeaderTax();
        }

        return true;
    }

    /// <summary>
    /// After delete.
    /// </summary>
    /// <param name="success">Whether the delete succeeded.</param>
    /// <returns>Whether the delete succeeded.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        if (S_ResourceAssignment_ID != 0)
        {
            var ra = new MResourceAssignment(GetCtx(), S_ResourceAssignment_ID, Get_TrxName());
            ra.Delete(true);
        }

        return updateHeaderTax();
    }

    /// <summary>
    /// Updates the tax and the order header totals.
    /// </summary>
    /// <returns><see langword="true"/> when the header was updated.</returns>
    private bool updateHeaderTax()
    {
        //	Recalculate Tax for this Tax
        if (!getParent().Get_ValueAsBoolean(X_C_Order.COLUMNNAME_Processed))
        {
            getParent().calculateTaxTotal();
        }

        //	Update Order Header
        var sql = "UPDATE C_Order i"
                  + " SET TotalLines="
                  + "(SELECT COALESCE(SUM(LineNetAmt),0) FROM C_OrderLine il WHERE i.C_Order_ID=il.C_Order_ID) "
                  + "WHERE C_Order_ID=" + C_Order_ID;
        var no = DB.ExecuteUpdate(sql, null, Get_TrxName());
        if (no != 1)
        {
            s_log.Warning("(1) #" + no);
        }

        if (isTaxIncluded())
        {
            sql = "UPDATE C_Order i "
                  + " SET GrandTotal=TotalLines "
                  + "WHERE C_Order_ID=" + C_Order_ID;
        }
        else
        {
            sql = "UPDATE C_Order i "
                  + " SET GrandTotal=TotalLines+"
                  + "(SELECT COALESCE(SUM(TaxAmt),0) FROM C_OrderTax it WHERE i.C_Order_ID=it.C_Order_ID) "
                  + "WHERE C_Order_ID=" + C_Order_ID;
        }

        no = DB.ExecuteUpdate(sql, null, Get_TrxName());
        if (no != 1)
        {
            s_log.Warning("(2) #" + no);
        }

        m_parent = null;
        return no == 1;
    }

    /// <summary>
    /// Reserves (or unreserves) the line quantity in the warehouse.
    /// </summary>
    public void reserveStock()
    {
        //	Binding
        var target = getParent().isBinding() ? QtyOrdered : 0m;
        var difference = (target ?? 0m) - (QtyReserved ?? 0m) - (QtyDelivered ?? 0m);
        if (difference == 0m)
        {
            return;
        }

        s_log.Fine("Line=" + Line
                   + " - Target=" + target + ",Difference=" + difference
                   + " - Ordered=" + QtyOrdered
                   + ",Reserved=" + QtyReserved + ",Delivered=" + QtyDelivered);

        //	Check Product - Stocked and Item
        var product = getProduct();
        if (product is not null)
        {
            if ("Y".Equals(product.IsStocked, StringComparison.Ordinal))
            {
                //	Mandatory Product Attribute Set Instance
                MAttributeSet.ValidateAttributeSetInstanceMandatory(product, Table_ID, isSOTrx(),
                    M_AttributeSetInstance_ID);
                var ordered = isSOTrx() ? 0m : difference;
                var reserved = isSOTrx() ? difference : 0m;
                //	update line
                setQtyReserved((QtyReserved ?? 0m) + difference);
                var locatorId = 0;
                //	Get Locator to reserve
                if (M_AttributeSetInstance_ID != 0) //	Get existing Location
                {
                    locatorId = MStorage.GetM_Locator_ID(M_Warehouse_ID,
                        M_Product_ID, M_AttributeSetInstance_ID,
                        ordered, Get_TrxName());
                }

                //	Get default Location
                if (locatorId == 0)
                {
                    // try to take default locator for product first
                    // if it is from the selected warehouse
                    var warehouse = MWarehouse.Get(GetCtx(), M_Warehouse_ID)!;
                    locatorId = product.M_Locator_ID;
                    if (locatorId != 0)
                    {
                        var locator = new MLocator(GetCtx(), product.M_Locator_ID, Get_TrxName());
                        //product has default locator defined but is not from the order warehouse
                        if (locator.M_Warehouse_ID != warehouse.GetID())
                        {
                            locatorId = warehouse.GetDefaultLocator().M_Locator_ID;
                        }
                    }
                    else
                    {
                        locatorId = warehouse.GetDefaultLocator().M_Locator_ID;
                    }
                }

                //	Update Storage
                MStorage.Add(GetCtx(), M_Warehouse_ID, locatorId,
                    M_Product_ID,
                    M_AttributeSetInstance_ID, M_AttributeSetInstance_ID,
                    0m, reserved, ordered, Get_TrxName());
            } //	stocked
        }
    }

    /// <summary>Locator of the line (<see cref="IDocumentLine"/>); not used by orders.</summary>
    /// <remarks>Java: <c>return 0</c> (TODO).</remarks>
    public int M_Locator_ID
    {
        get => 0;
        set
        {
            //	Java: TODO Auto-generated method stub - nothing to do.
        }
    }

    /// <summary>Movements qty (<see cref="IDocumentLine"/>): Java returns <c>QtyEntered</c>.</summary>
    /// <returns>Qty entered.</returns>
    public decimal? GetMovementQty() => QtyEntered;

    /// <summary>Qty still to deliver.</summary>
    /// <returns>Qty ordered minus qty delivered.</returns>
    public decimal? getQtyToDelivery() => (QtyOrdered ?? 0m) - (QtyDelivered ?? 0m);

    /// <summary>Reversal line (<see cref="IDocumentLine"/>); not used by orders.</summary>
    /// <returns>Always 0.</returns>
    public int GetReversalLine_ID() => 0;

    /// <summary>Whether this is a sales transaction (from the parent order).</summary>
    /// <returns><see langword="true"/> for a sales order.</returns>
    public bool isSOTrx() => getParent().isSOTrx();

    /// <summary>Accounting date (from the parent order).</summary>
    /// <returns>Date accounted.</returns>
    public DateTime? GetDateAcct() => getParent().DateAcct;

    /// <summary>Reversal document line (<see cref="IDocumentLine"/>); orders have none.</summary>
    /// <returns>Always <see langword="null"/>.</returns>
    public IDocumentLine? GetReversalDocumentLine() => null;

    /// <summary>Target attribute set instance (<see cref="IDocumentLine"/>); not used by orders.</summary>
    /// <returns>Always -1.</returns>
    public int M_AttributeSetInstanceTo_ID => -1;

    /// <summary>Target locator (<see cref="IDocumentLine"/>); not used by orders.</summary>
    /// <returns>Always -1.</returns>
    public int M_LocatorTo_ID => -1;

    /// <summary>Document type (from the parent order).</summary>
    /// <returns>Document type.</returns>
    public int C_DocType_ID => getParent().C_DocType_ID;

    /// <summary>Actual price in the document currency.</summary>
    /// <returns>Actual price.</returns>
    public decimal? GetPriceActualCurrency() => PriceActual;

    /// <summary>Currency (from the parent order).</summary>
    /// <remarks>Java overrides <c>getC_Currency_ID()</c> to read the parent order. The getter-only generated property
    /// is hidden so that property reads keep the Java behaviour.</remarks>
    public new int C_Currency_ID => getParent().C_Currency_ID;

    /// <summary>Conversion type (from the parent order).</summary>
    /// <returns>Conversion type.</returns>
    public int C_ConversionType_ID => getParent().C_ConversionType_ID;

    /// <summary>Whether this line is a reversal parent.</summary>
    /// <returns><see langword="true"/> when the order line id is below the reversal line id.</returns>
    public bool IsReversalParent() => C_OrderLine_ID < GetReversalLine_ID();

    /// <summary>Description (<see cref="IDocumentLine"/>).</summary>
    /// <returns>Description.</returns>
    public string? GetDescription() => Description;

    /// <summary>Actual price (<see cref="IDocumentLine"/>).</summary>
    /// <returns>Actual price.</returns>
    public decimal? GetPriceActual() => PriceActual;

    /// <summary>Whether this is a sales transaction (<see cref="IDocumentLine"/>).</summary>
    /// <remarks>Explicit implementation because the Java override is <c>isSOTrx()</c> while the ported interface
    /// member is <c>IsSOTrx()</c>.</remarks>
    /// <returns><see langword="true"/> for a sales order.</returns>
    bool IDocumentLine.IsSOTrx() => isSOTrx();
}
