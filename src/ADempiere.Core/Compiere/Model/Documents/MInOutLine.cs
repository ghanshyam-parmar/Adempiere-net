using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// InOut (Shipment/Receipt) Line.
/// Line-for-line port of <c>org.compiere.model.MInOutLine</c> (907 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>Properties</c> → <c>IDictionary&lt;string, object?&gt;</c>;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c>; <c>set_ValueNoCheck</c> on this instance → the same protected
/// PO method (Java does the same here).</para>
/// <para>Java implements <c>IDocumentLine</c> and <c>DocumentReversalLineEnable</c>; both contracts exist in the port
/// and are implemented. Because the generated <c>X_M_InOutLine</c> properties for <c>C_OrderLine_ID</c>,
/// <c>C_UOM_ID</c> and <c>M_InOut_ID</c> are getter-only, the Java generated setters used by this class are provided
/// as <c>SetC_OrderLine_ID</c>, <c>SetC_UOM_ID</c> and <c>SetM_InOut_ID</c> (writing through
/// <c>PO.Set_ValueOfColumn</c>). The Java <c>setM_Locator_ID</c>/<c>setQtyEntered</c>/<c>setMovementQty</c> overrides
/// cannot override the generated property setters either, so they are exposed as the methods
/// <see cref="SetM_Locator_ID(int)"/>, <see cref="SetM_Locator_ID(decimal?)"/>, <see cref="SetQtyEntered"/> and
/// <see cref="SetMovementQty"/>; the getter overrides that fall back to the header (<c>getC_Project_ID</c>,
/// <c>getC_Activity_ID</c>, <c>getC_Campaign_ID</c>, <c>getAD_OrgTrx_ID</c>) are exposed as <c>Get…()</c> methods.
/// </para>
/// <para>Absent classes are replaced by generic dictionary loads:</para>
/// <list type="bullet">
/// <item><c>MOrderLine</c> → <see cref="X_C_OrderLine"/>: <c>setOrderLine</c> and <c>sameOrderLineUOM</c> take/load the
/// generated order-line record.</item>
/// <item><c>MInvoiceLine</c> → <see cref="X_C_InvoiceLine"/>: <c>setInvoiceLine</c> takes the generated invoice-line
/// record; <c>MInvoiceLine.getOfInOutLine</c> is reproduced by a <c>C_InvoiceLine</c> query.</item>
/// <item><c>MMatchPO</c> → a generic <c>M_MatchPO</c> query inside <c>getBase</c>; <c>MRMALine</c> → the generated
/// <see cref="X_M_RMALine"/> in <c>beforeSave</c>.</item>
/// <item><c>MLandedCost</c> constants are inlined as private constants (values taken from the Java class).</item>
/// <item><c>MClient.getC_Currency_ID()</c> → <c>MClientInfo.Get(ctx).GetC_Currency_ID()</c>.</item>
/// <item><c>WarehouseLocatorConflictException</c> takes the generated <c>I_M_Warehouse</c>/<c>I_M_Locator</c>
/// interfaces, which the ported <c>MWarehouse</c>/<c>MLocator</c> do not implement; the same message text is thrown as
/// an <see cref="AdempiereException"/>.</item>
/// <item><c>Env.ZERO</c> as a locator quantity → <c>0m</c>; the Java RMA-line chain in <c>beforeSave</c> is guarded on
/// <c>M_InOutLine_ID &gt; 0</c> where Java would dereference a null record.</item>
/// <item><c>MConversionRate</c> exists in <c>Compiere.Model.Cost</c> and is used for <c>getPriceActual()</c>.</item>
/// </list>
/// </remarks>
public class MInOutLine : X_M_InOutLine, IDocumentLine, DocumentReversalLineEnable
{
    /// <summary>Landed cost distribution: costs ("C").</summary>
    private const string LANDEDCOSTDISTRIBUTION_Costs = "C";

    /// <summary>Landed cost distribution: line ("L").</summary>
    private const string LANDEDCOSTDISTRIBUTION_Line = "L";

    /// <summary>Landed cost distribution: quantity ("Q").</summary>
    private const string LANDEDCOSTDISTRIBUTION_Quantity = "Q";

    /// <summary>Landed cost distribution: volume ("V").</summary>
    private const string LANDEDCOSTDISTRIBUTION_Volume = "V";

    /// <summary>Landed cost distribution: weight ("W").</summary>
    private const string LANDEDCOSTDISTRIBUTION_Weight = "W";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger("org.compiere.model.MInOutLine");

    /// <summary>Cache of lines by id (Java's <c>s_cache</c>).</summary>
    private static readonly CCache<int, MInOutLine> s_cache = new(Table_Name, 40, 5);

    /// <summary>Product.</summary>
    private MProduct? m_product;

    /// <summary>Warehouse (not a column of this table).</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Parent.</summary>
    private MInOut? m_parent;

    /// <summary>Get Ship lines Of Order Line.</summary>
    public static MInOutLine[] GetOfOrderLine(IDictionary<string, object?> ctx,
        int C_OrderLine_ID, string? where, string? trxName)
    {
        var whereClause = "C_OrderLine_ID=?" + (!global::Compiere.Util.Util.IsEmpty(where, true) ? " AND " + where : "");
        var list = new Query(ctx, Table_Name, whereClause, trxName)
            .SetParameters(C_OrderLine_ID)
            .List<MInOutLine>();
        return [.. list];
    }

    /// <summary>Get Ship lines Of RMA Line.</summary>
    public static MInOutLine[] GetOfRMALine(IDictionary<string, object?> ctx,
        int M_RMALine_ID, string? where, string? trxName)
    {
        var whereClause = "M_RMALine_ID=? " + (!global::Compiere.Util.Util.IsEmpty(where, true) ? " AND " + where : "");
        var list = new Query(ctx, Table_Name, whereClause, trxName)
            .SetParameters(M_RMALine_ID)
            .List<MInOutLine>();
        return [.. list];
    }

    /// <summary>Get Ship lines Of Order Line.</summary>
    public static MInOutLine[] Get(IDictionary<string, object?> ctx, int C_OrderLine_ID, string? trxName)
        => GetOfOrderLine(ctx, C_OrderLine_ID, null, trxName);

    /// <summary>Returns the cached line, or <see langword="null"/> for a non-positive id.</summary>
    public static MInOutLine? Get(IDictionary<string, object?> ctx, int M_InOutLine_ID)
    {
        if (M_InOutLine_ID <= 0)
        {
            return null;
        }

        var retValue = s_cache.Get(M_InOutLine_ID);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MInOutLine(ctx, M_InOutLine_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(M_InOutLine_ID, retValue);
        }

        return retValue;
    }

    /// <summary>Standard Constructor.</summary>
    public MInOutLine(IDictionary<string, object?> ctx, int M_InOutLine_ID, string? trxName)
        : base(ctx, M_InOutLine_ID, trxName)
    {
        if (M_InOutLine_ID == 0)
        {
            M_AttributeSetInstance_ID = 0;
            ConfirmedQty = 0m;
            PickedQty = 0m;
            ScrappedQty = 0m;
            TargetQty = 0m;
            IsInvoiced = "N";
            IsDescription = "N";
        }
    }

    /// <summary>Load Constructor.</summary>
    public MInOutLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    public MInOutLine(MInOut inout)
        : this(inout.GetCtx(), 0, inout.Get_TrxName())
    {
        SetClientOrg(inout);
        SetM_InOut_ID(inout.GetM_InOut_ID());
        SetM_Warehouse_ID(inout.M_Warehouse_ID);
        C_Project_ID = inout.C_Project_ID;
        m_parent = inout;
    }

    /// <summary>Get Parent.</summary>
    public MInOut GetParent()
    {
        var parent = m_parent;
        if (parent is null)
        {
            parent = new MInOut(GetCtx(), M_InOut_ID, Get_TrxName());
            m_parent = parent;
        }

        return parent;
    }

    /// <summary>Set Order Line. Does not set Quantity!</summary>
    /// <remarks>Java takes <c>MOrderLine</c>; the absent class is replaced by <see cref="X_C_OrderLine"/>.</remarks>
    public void SetOrderLine(X_C_OrderLine oLine, int M_Locator_ID, decimal? Qty)
    {
        SetC_OrderLine_ID(oLine.C_OrderLine_ID);
        Line = oLine.Line;
        SetC_UOM_ID(oLine.C_UOM_ID);
        var product = MProduct.Get(GetCtx(), oLine.M_Product_ID, Get_TrxName());
        if (product is null)
        {
            Set_ValueNoCheck(COLUMNNAME_M_Product_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, null);
        }
        else
        {
            M_Product_ID = oLine.M_Product_ID;
            M_AttributeSetInstance_ID = oLine.M_AttributeSetInstance_ID;
            //
            if (product.IsItem())
            {
                if (M_Locator_ID == 0)
                {
                    SetM_Locator_ID(Qty); //	requires warehouse, product, asi
                }
                else
                {
                    SetM_Locator_ID(M_Locator_ID);
                }
            }
            else
            {
                Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, null);
            }
        }

        C_Charge_ID = oLine.C_Charge_ID;
        Description = oLine.Description;
        IsDescription = oLine.IsDescription;
        M_Shipper_ID = oLine.M_Shipper_ID;
        M_FreightCategory_ID = oLine.M_FreightCategory_ID;
        FreightAmt = oLine.FreightAmt;
        //
        C_Project_ID = oLine.C_Project_ID;
        C_ProjectPhase_ID = oLine.C_ProjectPhase_ID;
        C_ProjectTask_ID = oLine.C_ProjectTask_ID;
        C_Activity_ID = oLine.C_Activity_ID;
        C_Campaign_ID = oLine.C_Campaign_ID;
        AD_OrgTrx_ID = oLine.AD_OrgTrx_ID;
        User1_ID = oLine.User1_ID;
        User2_ID = oLine.User2_ID;
        User3_ID = oLine.User3_ID;
        User4_ID = oLine.User4_ID;
    }

    /// <summary>Set Invoice Line. Does not set Quantity!</summary>
    /// <remarks>Java takes <c>MInvoiceLine</c>; the absent class is replaced by <see cref="X_C_InvoiceLine"/>.</remarks>
    public void SetInvoiceLine(X_C_InvoiceLine iLine, int M_Locator_ID, decimal? Qty)
    {
        SetC_OrderLine_ID(iLine.C_OrderLine_ID);
        Line = iLine.Line;
        SetC_UOM_ID(iLine.C_UOM_ID);
        var productId = iLine.M_Product_ID;
        if (productId == 0)
        {
            Set_ValueNoCheck(COLUMNNAME_M_Product_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, null);
        }
        else
        {
            M_Product_ID = productId;
            M_AttributeSetInstance_ID = iLine.M_AttributeSetInstance_ID;
            if (M_Locator_ID == 0)
            {
                SetM_Locator_ID(Qty); //	requires warehouse, product, asi
            }
            else
            {
                SetM_Locator_ID(M_Locator_ID);
            }
        }

        C_Charge_ID = iLine.C_Charge_ID;
        Description = iLine.Description;
        IsDescription = iLine.IsDescription;
        //
        C_Project_ID = iLine.C_Project_ID;
        C_ProjectPhase_ID = iLine.C_ProjectPhase_ID;
        C_ProjectTask_ID = iLine.C_ProjectTask_ID;
        C_Activity_ID = iLine.C_Activity_ID;
        C_Campaign_ID = iLine.C_Campaign_ID;
        AD_OrgTrx_ID = iLine.AD_OrgTrx_ID;
        User1_ID = iLine.User1_ID;
        User2_ID = iLine.User2_ID;
        User3_ID = iLine.User3_ID;
        User4_ID = iLine.User4_ID;
    }

    /// <summary>Get Warehouse.</summary>
    public int GetM_Warehouse_ID()
    {
        if (m_M_Warehouse_ID == 0)
        {
            m_M_Warehouse_ID = GetParent().M_Warehouse_ID;
        }

        return m_M_Warehouse_ID;
    }

    /// <summary>Set Warehouse.</summary>
    public void SetM_Warehouse_ID(int warehouseId) => m_M_Warehouse_ID = warehouseId;

    /// <summary>Set M_Locator_ID (Java override of the generated setter).</summary>
    public void SetM_Locator_ID(int M_Locator_ID)
    {
        if (M_Locator_ID < 0)
        {
            throw new ArgumentException("M_Locator_ID is mandatory.");
        }

        //	set to 0 explicitly to reset
        this.M_Locator_ID = M_Locator_ID;
    }

    /// <summary>Set (default) Locator based on qty. Assumes Warehouse is set.</summary>
    public void SetM_Locator_ID(decimal? Qty)
    {
        //	Locator established
        if (M_Locator_ID != 0)
        {
            return;
        }

        //	No Product
        if (M_Product_ID == 0)
        {
            Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, null);
            return;
        }

        //	Get existing Location
        var mLocatorId = MStorage.GetM_Locator_ID(GetM_Warehouse_ID(),
            M_Product_ID, M_AttributeSetInstance_ID,
            Qty, Get_TrxName());
        //	Get default Location
        if (mLocatorId == 0)
        {
            var wh = MWarehouse.Get(GetCtx(), GetM_Warehouse_ID());
            if (wh is not null)
            {
                mLocatorId = wh.GetDefaultLocator().M_Locator_ID;
            }
        }

        SetM_Locator_ID(mLocatorId);
    }

    /// <summary>Set Movement/Movement Qty.</summary>
    public void SetQty(decimal? Qty)
    {
        SetQtyEntered(Qty);
        SetMovementQty(QtyEntered);
    }

    /// <summary>Set Qty Entered - enforce entered UOM (Java override of the generated setter).</summary>
    public void SetQtyEntered(decimal? qtyEntered)
    {
        if (qtyEntered is not null && C_UOM_ID != 0)
        {
            var precision = MUOM.GetPrecision(GetCtx(), C_UOM_ID);
            qtyEntered = Math.Round(qtyEntered ?? 0m, precision, MidpointRounding.AwayFromZero);
        }

        QtyEntered = qtyEntered;
    }

    /// <summary>Set Movement Qty - enforce Product UOM (Java override of the generated setter).</summary>
    public void SetMovementQty(decimal? movementQty)
    {
        var product = GetProduct();
        if (movementQty is not null && product is not null)
        {
            var precision = product.GetUOMPrecision();
            movementQty = Math.Round(movementQty ?? 0m, precision, MidpointRounding.AwayFromZero);
        }

        MovementQty = movementQty;
    }

    /// <summary>Get Product.</summary>
    public MProduct? GetProduct()
    {
        if (m_product is null && M_Product_ID != 0)
        {
            m_product = MProduct.Get(GetCtx(), M_Product_ID, Get_TrxName());
        }

        return m_product;
    }

    /// <summary>Set Product.</summary>
    public void SetProduct(MProduct? product)
    {
        m_product = product;
        if (product is not null)
        {
            M_Product_ID = product.M_Product_ID;
            SetC_UOM_ID(product.C_UOM_ID);
        }
        else
        {
            M_Product_ID = 0;
            SetC_UOM_ID(0);
        }

        M_AttributeSetInstance_ID = 0;
    }

    /// <summary>Set M_Product_ID.</summary>
    public void SetM_Product_ID(int M_Product_ID, bool setUOM)
    {
        if (setUOM)
        {
            SetProduct(MProduct.Get(GetCtx(), M_Product_ID));
        }
        else
        {
            this.M_Product_ID = M_Product_ID;
        }

        M_AttributeSetInstance_ID = 0;
    }

    /// <summary>Set Product and UOM.</summary>
    public void SetM_Product_ID(int M_Product_ID, int C_UOM_ID)
    {
        if (M_Product_ID != 0)
        {
            this.M_Product_ID = M_Product_ID;
        }

        SetC_UOM_ID(C_UOM_ID);
        M_AttributeSetInstance_ID = 0;
        m_product = null;
    }

    /// <summary>Add to Description.</summary>
    public void AddDescription(string? description)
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

    /// <summary>Get C_Project_ID (with header fallback).</summary>
    public int GetC_Project_ID()
    {
        var ii = C_Project_ID;
        if (ii == 0)
        {
            ii = GetParent().C_Project_ID;
        }

        return ii;
    }

    /// <summary>Get C_Activity_ID (with header fallback).</summary>
    public int GetC_Activity_ID()
    {
        var ii = C_Activity_ID;
        if (ii == 0)
        {
            ii = GetParent().C_Activity_ID;
        }

        return ii;
    }

    /// <summary>Get C_Campaign_ID (with header fallback).</summary>
    public int GetC_Campaign_ID()
    {
        var ii = C_Campaign_ID;
        if (ii == 0)
        {
            ii = GetParent().C_Campaign_ID;
        }

        return ii;
    }

    /// <summary>Get AD_OrgTrx_ID (with header fallback).</summary>
    public int GetAD_OrgTrx_ID()
    {
        var ii = AD_OrgTrx_ID;
        if (ii == 0)
        {
            ii = GetParent().AD_OrgTrx_ID;
        }

        return ii;
    }

    /// <summary>Before Save.</summary>
    protected override bool BeforeSave(bool newRecord)
    {
        Log.Fine("");
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "M_InOutLine"));
            return false;
        }

        // Locator is mandatory if no charge is defined - teo_sarca BF [ 2757978 ]
        var product = GetProduct();
        if (product is not null && MProduct.PRODUCTTYPE_Item == product.ProductType)
        {
            if (M_Locator_ID <= 0 && C_Charge_ID <= 0)
            {
                throw new FillMandatoryException(COLUMNNAME_M_Locator_ID);
            }
        }

        //	Get Line No
        if (Line == 0)
        {
            const string Sql = "SELECT COALESCE(MAX(Line),0)+10 FROM M_InOutLine WHERE M_InOut_ID=?";
            var ii = DB.GetSQLValueEx(Get_TrxName(), Sql, M_InOut_ID);
            Line = ii;
        }

        //	UOM
        if (C_UOM_ID == 0)
        {
            SetC_UOM_ID(Env.GetContextAsInt(GetCtx(), "#C_UOM_ID"));
        }

        if (C_UOM_ID == 0)
        {
            var cUomId = MUOM.GetDefault_UOM_ID(GetCtx());
            if (cUomId > 0)
            {
                SetC_UOM_ID(cUomId);
            }
        }

        //	Qty Precision
        if (newRecord || Is_ValueChanged("QtyEntered"))
        {
            SetQtyEntered(QtyEntered);
        }

        if (newRecord || Is_ValueChanged("MovementQty"))
        {
            SetMovementQty(MovementQty);
        }

        //	Order/RMA Line
        if (C_OrderLine_ID == 0 && M_RMALine_ID == 0)
        {
            if (GetParent().IsSOTrx == "Y")
            {
                Log.SaveError("FillMandatory", Msg.Translate(GetCtx(), "C_Order_ID"));
                return false;
            }
        }

        //RMA Line set C_OrderLine_ID
        if (M_RMALine_ID > 0)
        {
            var rmaLine = new X_M_RMALine(GetCtx(), M_RMALine_ID, Get_TrxName());
            // Java dereferences the RMA line's shipment line unconditionally; the port only follows an existing one.
            if (rmaLine.M_InOutLine_ID > 0)
            {
                var ioLine = new X_M_InOutLine(GetCtx(), rmaLine.M_InOutLine_ID, Get_TrxName());
                SetC_OrderLine_ID(ioLine.C_OrderLine_ID);
            }
        }

        // Validate Locator/Warehouse - teo_sarca, BF [ 2784194 ]
        if (M_Locator_ID > 0)
        {
            var locator = MLocator.Get(GetCtx(), M_Locator_ID);
            if (locator is not null && GetM_Warehouse_ID() != locator.M_Warehouse_ID)
            {
                var warehouse = MWarehouse.Get(GetCtx(), GetM_Warehouse_ID());
                throw new AdempiereException("@WarehouseLocatorConflict@"
                                             + " @M_Warehouse_ID@: " + (warehouse is not null ? warehouse.Name : "?")
                                             + " @M_Locator_ID@: " + locator.Value
                                             + " @Line@: " + Line);
            }
        }

        return true;
    }

    /// <summary>Before Delete.</summary>
    protected override bool BeforeDelete()
    {
        if (GetParent().DocStatus == Compiere.Process.DocAction.STATUS_Drafted)
        {
            return true;
        }

        Log.SaveError("Error", Msg.GetMsg(GetCtx(), "CannotDelete"));
        return false;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MInOutLine[" + GetID()
           + ",M_Product_ID=" + M_Product_ID
           + ",QtyEntered=" + QtyEntered
           + ",MovementQty=" + MovementQty
           + ",M_AttributeSetInstance_ID=" + M_AttributeSetInstance_ID
           + "]";

    /// <summary>Get Base value for Cost Distribution.</summary>
    public decimal? GetBase(string? costDistribution)
    {
        if (LANDEDCOSTDISTRIBUTION_Costs == costDistribution)
        {
            var invoiceLine = GetInvoiceLineOfInOutLine(this);

            if (invoiceLine is null)
            {
                var whereClause = new StringBuilder(X_M_MatchPO.COLUMNNAME_C_OrderLine_ID).Append("=? AND ");
                whereClause.Append(X_M_MatchPO.COLUMNNAME_M_Product_ID).Append("=? AND ");
                whereClause.Append(X_M_MatchPO.COLUMNNAME_C_InvoiceLine_ID).Append("<> 0");
                var matchPO = new Query(GetCtx(), X_M_MatchPO.Table_Name, whereClause.ToString(), Get_TrxName())
                    .SetParameters(C_OrderLine_ID, M_Product_ID)
                    .First<X_M_MatchPO>();
                if (matchPO is not null)
                {
                    invoiceLine = new X_C_InvoiceLine(GetCtx(), matchPO.C_InvoiceLine_ID, Get_TrxName());
                }
            }

            if (invoiceLine is null)
            {
                Log.Severe("No Invoice Line for: " + ToString());
                return 0m;
            }

            return (MovementQty ?? 0m) * (invoiceLine.PriceActual ?? 0m); // Actual delivery
        }

        if (LANDEDCOSTDISTRIBUTION_Line == costDistribution)
        {
            return 1m;
        }

        if (LANDEDCOSTDISTRIBUTION_Quantity == costDistribution)
        {
            return MovementQty;
        }

        if (LANDEDCOSTDISTRIBUTION_Volume == costDistribution)
        {
            var product = GetProduct();
            if (product is null)
            {
                Log.Severe("No Product");
                return 0m;
            }

            return (MovementQty ?? 0m) * (product.Volume ?? 0m);
        }

        if (LANDEDCOSTDISTRIBUTION_Weight == costDistribution)
        {
            var product = GetProduct();
            if (product is null)
            {
                Log.Severe("No Product");
                return 0m;
            }

            return (MovementQty ?? 0m) * (product.Weight ?? 0m);
        }

        //
        Log.Severe("Invalid Criteria: " + costDistribution);
        return 0m;
    }

    /// <summary>Whether the order line and this line share the same UOM.</summary>
    public bool SameOrderLineUOM()
    {
        if (C_OrderLine_ID <= 0)
        {
            return false;
        }

        var oLine = new X_C_OrderLine(GetCtx(), C_OrderLine_ID, Get_TrxName());

        if (oLine.C_UOM_ID != C_UOM_ID)
        {
            return false;
        }

        // inout has orderline and both has the same UOM
        return true;
    }

    /// <summary>Get the Price Actual.</summary>
    public decimal? GetPriceActual()
    {
        var priceActual = MConversionRate.ConvertBase(GetCtx(), GetPriceActualCurrency(), C_Currency_ID,
            GetDateAcct(), C_ConversionType_ID,
            GetAD_Client_ID(), GetAD_Org_ID());
        return priceActual;
    }

    /// <summary>Whether this document line is the Sales transaction.</summary>
    public bool IsSOTrx() => GetParent().IsSOTrx == "Y";

    /// <summary>Get Date Acct (from the header).</summary>
    public DateTime? GetDateAcct() => GetParent().DateAcct;

    /// <summary>Get the reversed document line.</summary>
    public IDocumentLine? GetReversalDocumentLine()
    {
        if (GetReversalLine_ID() <= 0)
        {
            return null;
        }

        return new MInOutLine(GetCtx(), GetReversalLine_ID(), Get_TrxName());
    }

    /// <summary>Attribute Set Instance To (not applicable to shipments).</summary>
    public int M_AttributeSetInstanceTo_ID => -1;

    /// <summary>Locator To (not applicable to shipments).</summary>
    public int M_LocatorTo_ID => -1;

    /// <summary>Document type (from the header).</summary>
    public int C_DocType_ID => GetParent().C_DocType_ID;

    /// <summary>Document type (from the header; Java <c>getC_DocType_ID</c>).</summary>
    public int GetC_DocType_ID() => C_DocType_ID;

    /// <summary>Get Price Actual in the document currency.</summary>
    public decimal? GetPriceActualCurrency()
    {
        decimal? price = null;
        if (C_OrderLine_ID > 0)
        {
            price = DB.GetSQLValueBDEx(Get_TrxName(),
                "SELECT ol.PriceActual AS price "
                + " FROM C_OrderLine ol INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                + " WHERE C_OrderLine_ID=?",
                C_OrderLine_ID);

            if (price is null || price == 0m)
            {
                price = DB.GetSQLValueBDEx(Get_TrxName(),
                    " SELECT ol.PriceActual AS price"
                    + " FROM M_MatchPO mpo LEFT JOIN C_OrderLine ol ON ( mpo.C_OrderLine_ID=ol.C_OrderLine_ID) "
                    + " INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                    + " WHERE  mpo.M_InOutLine_ID=?", M_InOutLine_ID);
            }

            if (price is null || price == 0m)
            {
                price = DB.GetSQLValueBDEx(Get_TrxName(),
                    " SELECT il.PriceActual AS price "
                    + " FROM M_MatchInv mi LEFT JOIN C_InvoiceLine il ON (il.C_InvoiceLine_ID=mi.C_InvoiceLine_ID) "
                    + " INNER JOIN C_Invoice i ON (i.C_Invoice_ID=il.C_Invoice_ID) "
                    + " WHERE  mi.M_InOutLine_ID=?", M_InOutLine_ID);
            }
        }

        if (M_RMALine_ID > 0)
        {
            price = DB.GetSQLValueBDEx(Get_TrxName(),
                "SELECT Amt FROM M_RMALine"
                + " WHERE M_RMALine_ID=?",
                M_RMALine_ID);
        }

        if (price is null)
        {
            price = 0m;
        }

        return price;
    }

    /// <summary>Get C_Currency_ID.</summary>
    public int C_Currency_ID => GetC_Currency_ID();

    /// <summary>Get C_Currency_ID (Java <c>getC_Currency_ID</c>).</summary>
    public int GetC_Currency_ID()
    {
        // Java: MClient.get(getCtx()).getC_Currency_ID(); the client id comes from AD_ClientInfo.
        var clientInfo = MClientInfo.Get(GetCtx());
        var currencyId = clientInfo is null ? 0 : clientInfo.GetC_Currency_ID();
        if (C_OrderLine_ID > 0)
        {
            currencyId = DB.GetSQLValueEx(Get_TrxName(),
                "SELECT o.C_Currency_ID "
                + " FROM C_OrderLine ol INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                + " WHERE C_OrderLine_ID=?",
                C_OrderLine_ID);

            if (currencyId <= 0)
            {
                currencyId = DB.GetSQLValueEx(Get_TrxName(),
                    " SELECT o.C_Currency_ID "
                    + " FROM M_MatchPO mpo LEFT JOIN C_OrderLine ol ON ( mpo.C_OrderLine_ID=ol.C_OrderLine_ID) "
                    + " INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                    + " WHERE  mpo.M_InOutLine_ID=?", M_InOutLine_ID);
            }

            if (currencyId <= 0)
            {
                currencyId = DB.GetSQLValueEx(Get_TrxName(),
                    " SELECT i.C_Currency_ID "
                    + " FROM M_MatchInv mi LEFT JOIN C_InvoiceLine il ON (il.C_InvoiceLine_ID=mi.C_InvoiceLine_ID) "
                    + " INNER JOIN C_Invoice i ON (i.C_Invoice_ID=il.C_Invoice_ID) "
                    + " WHERE  mi.M_InOutLine_ID=?", M_InOutLine_ID);
            }
        }

        //if (getM_RMALine_ID() > 0)
        //	currencyId = -1;
        return currencyId;
    }

    /// <summary>Get C_ConversionType_ID.</summary>
    public int C_ConversionType_ID => GetC_ConversionType_ID();

    /// <summary>Get C_ConversionType_ID (Java <c>getC_ConversionType_ID</c>).</summary>
    public int GetC_ConversionType_ID()
    {
        var conversionTypeId = MConversionType.GetDefault(GetAD_Client_ID());
        if (C_OrderLine_ID > 0)
        {
            conversionTypeId = DB.GetSQLValueEx(Get_TrxName(),
                "SELECT o.C_ConversionType_ID "
                + " FROM C_OrderLine ol INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                + " WHERE C_OrderLine_ID=?",
                C_OrderLine_ID);

            if (conversionTypeId <= 0)
            {
                conversionTypeId = DB.GetSQLValueEx(Get_TrxName(),
                    " SELECT o.C_ConversionType_ID "
                    + " FROM M_MatchPO mpo LEFT JOIN C_OrderLine ol ON ( mpo.C_OrderLine_ID=ol.C_OrderLine_ID) "
                    + " INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                    + " WHERE  mpo.M_InOutLine_ID=?", M_InOutLine_ID);
            }

            if (conversionTypeId <= 0)
            {
                conversionTypeId = DB.GetSQLValueEx(Get_TrxName(),
                    " SELECT i.C_ConversionType_ID "
                    + " FROM M_MatchInv mi LEFT JOIN C_InvoiceLine il ON (il.C_InvoiceLine_ID=mi.C_InvoiceLine_ID) "
                    + " INNER JOIN C_Invoice i ON (i.C_Invoice_ID=il.C_Invoice_ID) "
                    + " WHERE  mi.M_InOutLine_ID=?", M_InOutLine_ID);
            }
        }

        //if (getM_RMALine_ID() > 0)
        //	conversionTypeId = -1;

        return conversionTypeId;
    }

    /// <summary>Whether this line is a reversal parent.</summary>
    public bool IsReversalParent() => M_InOutLine_ID < ReversalLine_ID;

    /// <summary>Retrieves the invoice line id associated with the Shipment/Receipt Line.</summary>
    public int GetInvoiceLineId()
    {
        // Java uses Query.firstId(), which returns -1 when nothing matches; DB.GetSQLValueEx has the same contract.
        var invoiceLineId = DB.GetSQLValueEx(Get_TrxName(),
            "SELECT C_InvoiceLine_ID FROM C_InvoiceLine WHERE M_InOutLine_ID=?", M_InOutLine_ID);
        //	Validate
        if (invoiceLineId <= 0)
        {
            if (GetParent().IsSOTrx == "Y")
            {
                invoiceLineId = DB.GetSQLValue(Get_TrxName(),
                    "SELECT il.C_InvoiceLine_ID "
                    + "FROM C_InvoiceLine il "
                    + "WHERE il.C_OrderLine_ID = ? "
                    + "AND EXISTS(SELECT 1 FROM "
                    + "						C_Invoice i "
                    + "						WHERE i.C_Invoice_ID = il.C_Invoice_ID "
                    + "						AND i.DocStatus IN('CO', 'CL'))", C_OrderLine_ID);
            }
        }

        //
        if (invoiceLineId == -1)
        {
            invoiceLineId = 0;
        }

        return invoiceLineId;
    }

    // ---------------------------------------------------------------- generated-setter surrogates

    /// <summary>Sets the order line id (Java <c>setC_OrderLine_ID</c>; the property is getter-only).</summary>
    public void SetC_OrderLine_ID(int cOrderLineId)
        => Set_ValueOfColumn(COLUMNNAME_C_OrderLine_ID, cOrderLineId);

    /// <summary>Sets the UOM id (Java <c>setC_UOM_ID</c>; the property is getter-only).</summary>
    public void SetC_UOM_ID(int cUomId)
        => Set_ValueOfColumn(COLUMNNAME_C_UOM_ID, cUomId);

    /// <summary>Sets the shipment id (Java <c>setM_InOut_ID</c>; the property is getter-only).</summary>
    public void SetM_InOut_ID(int mInOutId)
        => Set_ValueOfColumn(COLUMNNAME_M_InOut_ID, mInOutId);

    /// <summary>Returns the shipment-line id (Java <c>getM_InOutLine_ID</c>).</summary>
    public int GetM_InOutLine_ID() => M_InOutLine_ID;

    /// <summary>Returns the RMA-line id (Java <c>getM_RMALine_ID</c>; the property is getter-only).</summary>
    public int GetM_RMALine_ID() => M_RMALine_ID;

    /// <summary>Returns the description (IDocumentLine).</summary>
    public string? GetDescription() => Description;

    /// <summary>Returns the movement quantity (IDocumentLine).</summary>
    public decimal? GetMovementQty() => MovementQty;

    /// <summary>Returns the reversal line id (DocumentReversalLineEnable).</summary>
    public int GetReversalLine_ID() => ReversalLine_ID;

    /// <summary>Sets the reversal line id (DocumentReversalLineEnable).</summary>
    public void SetReversalLine_ID(int reversalLineId) => ReversalLine_ID = reversalLineId;

    // ---------------------------------------------------------------- helpers replacing absent classes

    /// <summary>Java <c>MInvoiceLine.getOfInOutLine(MInOutLine)</c> through a generic query.</summary>
    private static X_C_InvoiceLine? GetInvoiceLineOfInOutLine(MInOutLine sLine)
    {
        var list = new Query(sLine.GetCtx(), X_C_InvoiceLine.Table_Name, "M_InOutLine_ID=?", sLine.Get_TrxName())
            .SetParameters(sLine.M_InOutLine_ID)
            .List<X_C_InvoiceLine>();

        if (list.Count == 0)
        {
            return null;
        }

        if (list.Count > 1)
        {
            Log.Warning("More than one C_InvoiceLine of " + sLine);
        }

        return list[0];
    }
}
