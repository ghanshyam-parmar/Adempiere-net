using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Requisition Line Model.
/// Line-for-line port of <c>org.compiere.model.MRequisitionLine</c> (453 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.List</c> →
/// <see cref="List{T}"/>; <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c>;
/// <c>org.adempiere.exceptions.AdempiereException</c> → <see cref="AdempiereException"/>;
/// <c>List.of(...).toArray()</c> → <c>new object?[] { ... }</c>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_M_RequisitionLine"/> cannot be edited):</para>
/// <list type="bullet">
/// <item><c>M_Requisition_ID</c> and <c>C_UOM_ID</c> are getter-only properties in C#, so Java's
/// <c>setM_Requisition_ID</c>/<c>setC_UOM_ID</c> are written through the protected <see cref="PO"/> value layer on this
/// instance (<c>Set_Value(COLUMNNAME_…, value)</c>, which is what Java's generated setters do).</item>
/// <item><c>C_BPartner_Location_ID</c> is a column of Java's <c>M_RequisitionLine</c> but is not emitted by the C#
/// generator; <see cref="GetC_BPartner_Location_ID"/> reads it through the dictionary index when the running dictionary
/// has it and returns 0 otherwise (the same guard <c>DocLine</c> uses for optional columns).</item>
/// <item>Java's <c>getM_Product()</c> and <c>getM_Requisition()</c> overrides implement the generated relation getters
/// (which return the <c>I_M_Product</c>/<c>I_M_Requisition</c> interfaces); those getters are not emitted by the C#
/// generator, so they are plain methods returning the ported <see cref="MProduct"/>/<see cref="MRequisition"/>
/// models.</item>
/// <item><c>getParent().isProcessed()</c> has no counterpart method on the ported <see cref="MRequisition"/>; the same
/// information is the <c>Processed</c> flag, tested as <c>!= "Y"</c> (<c>MRequisition.IsComplete()</c> is the ported
/// counterpart of <c>isComplete()</c>).</item>
/// </list>
/// <para><b>Callers that can now be rebased:</b> <see cref="MRequisition"/> is already ported, and this file completes
/// the line side, so the requisition/replenish processes that still use the generated
/// <see cref="X_M_RequisitionLine"/> rows and reproduce <c>setLineNetAmt()</c> inline can call
/// <see cref="SetLineNetAmt"/> instead. <c>getM_Product()</c> now returns a real <see cref="MProduct"/>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRequisitionLine : X_M_RequisitionLine
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRequisitionLine));

    /// <summary>Parent.</summary>
    private MRequisition? parent;

    /// <summary>PriceList.</summary>
    private int priceListId;

    /// <summary>
    /// Get corresponding Requisition Line for given Order Line.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_Order_ID">order.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Requisition Lines.</returns>
    public static MRequisitionLine[] ForC_Order_ID(IDictionary<string, object?> ctx, int C_Order_ID, string? trxName)
    {
        var whereClause = "EXISTS (SELECT 1 FROM C_OrderLine ol"
                          + " WHERE ol.C_OrderLine_ID=M_RequisitionLine.C_OrderLine_ID"
                          + " AND ol.C_Order_ID=?)";
        var list = new Query(ctx, Table_Name, whereClause, trxName)
            .SetParameters(C_Order_ID)
            .List<MRequisitionLine>();
        return [.. list];
    }

    /// <summary>
    /// UnLink Requisition Lines for given Order.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_Order_ID">order.</param>
    /// <param name="trxName">transaction.</param>
    public static void UnlinkC_Order_ID(IDictionary<string, object?> ctx, int C_Order_ID, string? trxName)
    {
        foreach (var line in MRequisitionLine.ForC_Order_ID(ctx, C_Order_ID, trxName))
        {
            line.C_OrderLine_ID = 0;
            line.SaveEx();
        }
    }

    /// <summary>
    /// Get corresponding Requisition Line(s) for given Order Line.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_OrderLine_ID">order line.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>array of Requisition Line(s).</returns>
    public static MRequisitionLine[] ForC_OrderLine_ID(IDictionary<string, object?> ctx, int C_OrderLine_ID,
        string? trxName)
    {
        var whereClause = COLUMNNAME_C_OrderLine_ID + "=?";
        var list = new Query(ctx, Table_Name, whereClause, trxName)
            .SetParameters(C_OrderLine_ID)
            .List<MRequisitionLine>();
        return [.. list];
    }

    /// <summary>
    /// UnLink Requisition Lines for given Order Line.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_OrderLine_ID">order line.</param>
    /// <param name="trxName">transaction.</param>
    public static void UnlinkC_OrderLine_ID(IDictionary<string, object?> ctx, int C_OrderLine_ID, string? trxName)
    {
        foreach (var line in ForC_OrderLine_ID(ctx, C_OrderLine_ID, trxName))
        {
            line.C_OrderLine_ID = 0;
            line.SaveEx();
        }
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_RequisitionLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRequisitionLine(IDictionary<string, object?> ctx, int M_RequisitionLine_ID, string? trxName)
        : base(ctx, M_RequisitionLine_ID, trxName)
    {
        if (M_RequisitionLine_ID == 0)
        {
        //	SetM_Requisition_ID (0);
            Line = 0;	// @SQL=SELECT COALESCE(MAX(Line),0)+10 AS DefaultValue FROM M_RequisitionLine WHERE M_Requisition_ID=@M_Requisition_ID@
            LineNetAmt = 0m;
            PriceActual = 0m;
            Qty = 1m;	// 1
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRequisitionLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="requisition">requisition.</param>
    public MRequisitionLine(MRequisition requisition)
        : this(requisition.GetCtx(), 0, requisition.Get_TrxName())
    {
        SetClientOrg(requisition);
        Set_Value(COLUMNNAME_M_Requisition_ID, requisition.M_Requisition_ID); //	Java: setM_Requisition_ID
        priceListId = requisition.M_PriceList_ID;
        parent = requisition;
    }

    /// <summary>
    /// Get Ordered Qty.
    /// </summary>
    /// <returns>Ordered Qty.</returns>
    public decimal? GetQtyOrdered()
    {
        if (C_OrderLine_ID > 0)
        {
            return Qty;
        }
        return 0m;
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent.</returns>
    public MRequisition GetParent()
    {
        if (parent is null)
        {
            parent = new MRequisition(GetCtx(), M_Requisition_ID, Get_TrxName());
        }
        return parent;
    }

    /// <summary>Java's <c>getM_Requisition()</c> relation getter.</summary>
    /// <returns>The parent requisition.</returns>
    public MRequisition GetM_Requisition() => GetParent();

    /// <summary>
    /// Get the date when this product is required by planner.
    /// </summary>
    /// <returns>Date required.</returns>
    /// <seealso cref="MRequisition"/>
    public DateTime? GetDateRequired() => GetParent().DateRequired;

    /// <summary>
    /// Set Price.
    /// </summary>
    public void SetPrice()
    {
        if (C_Charge_ID != 0)
        {
            var charge = MCharge.Get(GetCtx(), C_Charge_ID)!;
            PriceActual = charge.ChargeAmt; //	Java: setPriceActual(charge.getChargeAmt())
        }
        if (M_Product_ID == 0)
        {
            return;
        }
        if (priceListId == 0)
        {
            priceListId = GetParent().M_PriceList_ID;
        }
        if (priceListId == 0)
        {
            throw new AdempiereException("PriceList unknown!");
        }
        SetPrice(priceListId);
    }

    /// <summary>
    /// Set Price for Product and PriceList.
    /// </summary>
    /// <param name="M_PriceList_ID">price list.</param>
    public void SetPrice(int M_PriceList_ID)
    {
        if (M_Product_ID == 0)
        {
            return;
        }
        //
        Log.Fine("M_PriceList_ID=" + M_PriceList_ID);
        var isSOTrx = false;
        var pp = new MProductPricing(M_Product_ID,
            C_BPartner_ID, Qty, isSOTrx, null);
        pp.SetM_PriceList_ID(M_PriceList_ID);
    //	pp.setPriceDate(getDateOrdered());
        //
        PriceActual = pp.GetPriceStd();
    }

    /// <summary>
    /// Calculate Line Net Amt.
    /// </summary>
    public void SetLineNetAmt()
    {
        var lineNetAmt = (Qty ?? 0m) * (PriceActual ?? 0m);
        LineNetAmt = lineNetAmt; //	super.setLineNetAmt (lineNetAmt)
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "M_RequisitionLine"));
            return false;
        }
        if (Line == 0)
        {
            var sql = "SELECT COALESCE(MAX(Line),0)+10 FROM M_RequisitionLine WHERE M_Requisition_ID=?";
            var ii = DB.GetSQLValueEx(Get_TrxName(), sql, M_Requisition_ID);
            Line = ii;
        }
        //	Product & ASI - Charge
        if (M_Product_ID != 0 && C_Charge_ID != 0)
        {
            C_Charge_ID = 0;
        }
        if (M_AttributeSetInstance_ID != 0 && C_Charge_ID != 0)
        {
            M_AttributeSetInstance_ID = 0;
        }
        // Product UOM
        if (M_Product_ID > 0 && C_UOM_ID <= 0)
        {
            Set_Value(COLUMNNAME_C_UOM_ID, GetM_Product()!.C_UOM_ID); //	Java: setC_UOM_ID
        }
        //
        if ((PriceActual ?? 0m) == 0m)
        {
            SetPrice();
        }

        //	Set Tax
        if (C_Tax_ID == 0)
        {
            SetTax();
        }

        if ((TaxAmt ?? 0m) == 0m)
        {
            SetTaxAmt();
        }

        if (newRecord
            || (!newRecord && Is_ValueChanged(COLUMNNAME_C_Tax_ID) && GetParent().Processed != "Y")
            || (!newRecord && Is_ValueChanged(COLUMNNAME_Qty) && GetParent().Processed != "Y")
            || (!newRecord && Is_ValueChanged(COLUMNNAME_PriceActual) && GetParent().Processed != "Y")
           )
        {
            SetTaxAmt();
        }

        SetLineNetAmt();
        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }
        if (newRecord
            || (!newRecord && Is_ValueChanged(COLUMNNAME_C_Tax_ID) && GetParent().Processed != "Y")
            || (!newRecord && Is_ValueChanged(COLUMNNAME_Qty) && GetParent().Processed != "Y")
            || (!newRecord && Is_ValueChanged(COLUMNNAME_PriceActual) && GetParent().Processed != "Y")
           )
        {
            SetTaxAmt();
            return UpdateHeaderTax();
        }

        return true;
    }

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>true/false.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }
        return UpdateHeader();
    }

    /// <summary>Java's <c>getM_Product()</c> relation getter.</summary>
    /// <returns>The product.</returns>
    public MProduct? GetM_Product() => MProduct.Get(GetCtx(), M_Product_ID);

    /// <summary>
    /// Update Header.
    /// </summary>
    /// <returns>header updated.</returns>
    private bool UpdateHeader()
    {
        Log.Fine("");
        const string sql = "UPDATE M_Requisition r"
                           + " SET TotalLines="
                           + "(SELECT COALESCE(SUM(LineNetAmt),0) FROM M_RequisitionLine rl "
                           + "WHERE r.M_Requisition_ID=rl.M_Requisition_ID) "
                           + "WHERE M_Requisition_ID = ?";
        var no = DB.ExecuteUpdateEx(sql, new object?[] { M_Requisition_ID }, Get_TrxName());
        if (no != 1)
        {
            Log.Log(LogLevel.Severe, "Header update #" + no);
        }
        parent = null;
        return no == 1;
    }

    /// <summary>
    /// Set Tax.
    /// </summary>
    /// <returns>true if tax is set.</returns>
    public bool SetTax()
    {
        if (C_BPartner_ID > 0 && GetC_BPartner_Location_ID() > 0)
        {
            var taxId = Tax.Get(GetCtx(), M_Product_ID, C_Charge_ID, GetParent().DateDoc, GetParent().DateDoc,
                AD_Org_ID, GetParent().M_Warehouse_ID,
                GetC_BPartner_Location_ID(),		//	should be bill to
                GetC_BPartner_Location_ID(), false, Get_TrxName());
            if (taxId == 0)
            {
                Log.Log(LogLevel.Severe, "No Tax found");
                return false;
            }
            C_Tax_ID = taxId;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Calculate Tax Amt.
    /// Assumes Line Net is calculated.
    /// </summary>
    public void SetTaxAmt()
    {
        var taxAmt = 0m;
        if (C_Tax_ID == 0)
        {
            return;
        }
        //	SetLineNetAmt();
        var tax = MTax.Get(GetCtx(), C_Tax_ID);
        if (tax.IsDocumentLevel == "Y")	//	AR Inv Tax
        {
            LineTotalAmt = LineNetAmt; // @Trifon
            return;
        }
        //
        taxAmt = tax.CalculateTax(LineNetAmt, GetParent().IsTaxIncluded(), GetParent().GetPrecision());
        if (GetParent().IsTaxIncluded())
        {
            LineTotalAmt = LineNetAmt;
        }
        else
        {
            LineTotalAmt = (LineNetAmt ?? 0m) + taxAmt;
        }
        Set_Value(COLUMNNAME_TaxAmt, taxAmt); //	super.setTaxAmt (taxAmt)
    }

    /// <summary>
    /// Update Tax &amp; Header.
    /// </summary>
    /// <returns>true if header updated.</returns>
    private bool UpdateHeaderTax()
    {
        //	Recalculate Tax for this Tax
        if (GetParent().Processed != "Y")
        {
            GetParent().CalculateTaxTotal();
        }

        //	Update Order Header
        const string updateRequisitionTotalLines = "UPDATE M_Requisition r"
                                                   + " SET TotalLines="
                                                   + "(SELECT COALESCE(SUM(LineNetAmt),0) FROM M_RequisitionLine rl WHERE r.M_Requisition_ID=rl.M_Requisition_ID) "
                                                   + "WHERE M_Requisition_ID = ? ";
        var no = DB.ExecuteUpdateEx(updateRequisitionTotalLines, new object?[] { M_Requisition_ID }, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("(1) #" + no);
        }

        if (GetParent().IsTaxIncluded())
        {
            const string updateRequisitionGrandTotal = "UPDATE M_Requisition r "
                                                       + " SET GrandTotal=TotalLines "
                                                       + "WHERE M_Requisition_ID = ? ";
            no = DB.ExecuteUpdateEx(updateRequisitionGrandTotal, new object?[] { M_Requisition_ID }, Get_TrxName());
        }
        else
        {
            const string updateRequisitionGrandTotal = "UPDATE M_Requisition r "
                                                       + " SET GrandTotal=TotalLines+"
                                                       + "(SELECT COALESCE(SUM(TaxAmt),0) FROM M_RequisitionTax rt WHERE rt.M_Requisition_ID=rt.M_Requisition_ID) "
                                                       + "WHERE M_Requisition_ID = ? ";
            no = DB.ExecuteUpdateEx(updateRequisitionGrandTotal, new object?[] { M_Requisition_ID }, Get_TrxName());
        }
        if (no != 1)
        {
            Log.Warning("(2) #" + no);
        }
        parent = null;
        return no == 1;
    }

    /// <summary>
    /// Java's <c>getC_BPartner_Location_ID()</c>; the generated C# base does not emit this column.
    /// </summary>
    /// <returns>The location id, or 0 when the running dictionary has no such column.</returns>
    /// <remarks>Java reads the generated column; the port reads the same column through the dictionary index and
    /// returns 0 when it is absent (the guard <c>DocLine</c> uses for optional columns).</remarks>
    private int GetC_BPartner_Location_ID()
    {
        var index = GetColumnIndex("C_BPartner_Location_ID");
        return index == -1 ? 0 : Get_ValueAsInt(index);
    }
}
