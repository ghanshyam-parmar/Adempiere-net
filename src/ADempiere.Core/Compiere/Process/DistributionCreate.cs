using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Distribution List Order.
/// Port of <c>org.compiere.process.DistributionCreate</c> (224 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java empty “ignore null value”
/// branch is inverted to <c>if (para[i].GetParameter() is not null)</c> (CS0642 is an error under
/// <c>-warnaserror</c>); <c>getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// <c>"Y".equals(param)</c> → the boolean returned by <c>ProcessInfoParameter.GetParameterAsBoolean()</c>’s
/// string equivalent, i.e. <c>"Y".Equals(para[i].GetParameterAsString(), StringComparison.Ordinal)</c>.</item>
/// <item>The Java field <c>p_Qty</c> is a nullable <c>BigDecimal</c> that is only set when the parameter is present;
/// here it is a non-nullable <see cref="decimal"/> defaulting to <c>0m</c>, so Java's
/// <c>p_Qty == null || p_Qty.signum() != 1</c> guard becomes <c>p_Qty &lt;= 0m</c> (same set of rejected inputs,
/// and the <c>decimal?</c> <c>.Value</c> access is avoided as required).</item>
/// <item><c>Env.ZERO</c> → <c>0m</c> (the ported <c>Env</c> has no numeric constants); <c>BigDecimal.multiply</c> →
/// <c>*</c>; <c>compareTo(x) != 0</c> → <c>!= 0m</c>; <c>add</c> → <c>+=</c>;
/// <c>divide(divisor, scale, RoundingMode.HALF_UP)</c> → <c>Math.Round(value / divisor, scale,
/// MidpointRounding.AwayFromZero)</c>.</item>
/// <item><c>MDistributionListLine.getRatio()</c>/<c>getMinQty()</c> return <c>decimal?</c> (Java returns
/// <c>BigDecimal</c>); both ported getters already map a missing value to <c>0m</c>, so the local <c>ratio</c> is read
/// as <c>?? 0m</c>. <c>getRatioTotal()</c> is the generated <c>RatioTotal</c> property, also read as <c>?? 0m</c>.</item>
/// <item><c>MOrder.setIsSOTrx(true)</c> → <c>IsSOTrx = "Y"</c> (the generated <c>Y/N</c> string property; Java's
/// setter writes the same flag). <c>MOrder.DocSubTypeSO_Standard</c> is declared <c>private</c> in the ported
/// <c>MOrder</c>, so the identical value <c>"SO"</c> is used. <c>setDescription(String)</c> → the generated
/// <c>Description</c> property. <c>getDocumentNo()</c> → the generated <c>DocumentNo</c> property.</item>
/// <item><c>MOrderLine.setC_BPartner_Location_ID(int)</c> is not exposed by the ported <c>MOrderLine</c>, so the same
/// generated setter is used through <c>X_C_OrderLine.C_BPartner_Location_ID</c> on the same instance.</item>
/// <item><c>MProduct.get(ctx, id)</c> → <c>MProduct.Get(IDictionary&lt;string, object?&gt;, int)</c>, which is
/// nullable; Java's version returns a record with ID 0 when not found, so the null-forgiving operator is used at the
/// same point and the following <c>get_ID() == 0</c> check is kept.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>; the plain Java <c>Exception</c> throws → <see cref="AdempiereException"/>
/// with the same messages.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>; the <c>throws Exception</c> declaration; the Java field
/// <c>m_product</c> is declared with a <c>null!</c> initializer (assigned in <c>doIt()</c> before any use, as in
/// Java) so member access needs no null-forgiving operator. <c>MDistributionList m_dl</c> is likewise declared with
/// <c>null!</c>.</para>
/// </remarks>
public class DistributionCreate : SvrProcess
{
    /// <summary>Product.</summary>
    private int p_M_Product_ID = 0;

    /// <summary>Quantity.</summary>
    private decimal p_Qty;

    /// <summary>Single Order.</summary>
    private bool p_IsCreateSingleOrder;

    /// <summary>Single Order BP.</summary>
    private int p_Bill_BPartner_ID;

    /// <summary>Single Order Location.</summary>
    private int p_Bill_Location_ID;

    /// <summary>Test Mode.</summary>
    private bool p_IsTest;

    /// <summary>Distribution List.</summary>
    private int p_M_DistributionList_ID;

    //	DatePromised
    //	C_DocType_ID

    /// <summary>Distribution List.</summary>
    private MDistributionList m_dl = null!;

    /// <summary>Single Order.</summary>
    private MOrder? m_singleOrder = null;

    /// <summary>Product.</summary>
    private MProduct m_product = null!;

    /// <summary>Total Quantity.</summary>
    private decimal m_totalQty = 0m;    //	Env.ZERO

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	log.fine("prepare - " + para[i]);
            //	Java: if (para[i].getParameter() == null) ; else if ...
            if (para[i].GetParameter() is not null)
            {
                if ("M_Product_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_M_Product_ID = para[i].GetParameterAsInt();
                }
                else if ("Qty".Equals(name, StringComparison.Ordinal))
                {
                    p_Qty = para[i].GetParameterAsBigDecimal() ?? 0m;
                }
                else if ("IsCreateSingleOrder".Equals(name, StringComparison.Ordinal))
                {
                    p_IsCreateSingleOrder = "Y".Equals(para[i].GetParameterAsString(), StringComparison.Ordinal);
                }
                else if ("Bill_BPartner_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_Bill_BPartner_ID = para[i].GetParameterAsInt();
                }
                else if ("p_Bill_Location_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_Bill_Location_ID = para[i].GetParameterAsInt();
                }
                else if ("IsTest".Equals(name, StringComparison.Ordinal))
                {
                    p_IsTest = "Y".Equals(para[i].GetParameterAsString(), StringComparison.Ordinal);
                }
                else
                {
                    log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
                }
            }
        }

        p_M_DistributionList_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (text with variables).</returns>
    protected override string? DoIt()
    {
        log.Info("M_DistributionList_ID=" + p_M_DistributionList_ID
                 + ", M_Product_ID=" + p_M_Product_ID + ", Qty=" + p_Qty
                 + ", Test=" + p_IsTest);
        if (p_IsCreateSingleOrder)
        {
            log.Info("SingleOrder=" + p_IsCreateSingleOrder
                     + ", BPartner_ID=" + p_Bill_BPartner_ID
                     + ", Location_ID=" + p_Bill_Location_ID);
        }

        //
        if (p_M_DistributionList_ID == 0)
        {
            throw new ArgumentException("No Distribution List ID");
        }

        m_dl = new MDistributionList(GetCtx(), p_M_DistributionList_ID, Get_TrxName());
        if (m_dl.GetID() == 0)
        {
            throw new AdempiereException("Distribution List not found -  M_DistributionList_ID="
                                         + p_M_DistributionList_ID);
        }

        //
        if (p_M_Product_ID == 0)
        {
            throw new ArgumentException("No Product");
        }

        m_product = MProduct.Get(GetCtx(), p_M_Product_ID)!;
        if (m_product.GetID() == 0)
        {
            throw new AdempiereException("Product not found -  M_Product_ID=" + p_M_Product_ID);
        }

        if (p_Qty <= 0m)
        {
            throw new ArgumentException("No Quantity");
        }

        //
        if (p_IsCreateSingleOrder && p_Bill_BPartner_ID == 0)
        {
            throw new ArgumentException("Invoice Business Partner required for single Order");
        }

        //	Create Single Order
        if (!p_IsTest && p_IsCreateSingleOrder)
        {
            var bp = new MBPartner(GetCtx(), p_Bill_BPartner_ID, Get_TrxName());
            if (bp.GetID() == 0)
            {
                throw new ArgumentException("Single Business Partner not found - C_BPartner_ID="
                                            + p_Bill_BPartner_ID);
            }

            //
            m_singleOrder = new MOrder(GetCtx(), 0, Get_TrxName());
            m_singleOrder.IsSOTrx = "Y";									//	setIsSOTrx(true)
            m_singleOrder.setC_DocTypeTarget_ID("SO");						//	DocSubTypeSO_Standard
            m_singleOrder.setBPartner(bp);
            if (p_Bill_Location_ID != 0)
            {
                m_singleOrder.setC_BPartner_Location_ID(p_Bill_Location_ID);
            }

            if (!m_singleOrder.Save())
            {
                throw new InvalidOperationException("Single Order not created");
            }
        }

        var lines = m_dl.GetLines();
        var counter = 0;
        for (var i = 0; i < lines.Length; i++)
        {
            if (CreateOrder(lines[i]))
            {
                counter++;
            }
        }

        //	Update Qty
        if (m_singleOrder is not null)
        {
            m_singleOrder.Description = "# " + counter + " - " + m_totalQty;
            m_singleOrder.SaveEx();
        }

        return "@Created@ #" + counter + " - @Qty@=" + m_totalQty;
    }   //	doIt

    /// <summary>
    /// Create Order for Distribution Line.
    /// </summary>
    /// <param name="dll">Distribution Line.</param>
    /// <returns><see langword="true"/> if created.</returns>
    private bool CreateOrder(MDistributionListLine dll)
    {
        var bp = new MBPartner(GetCtx(), dll.C_BPartner_ID, Get_TrxName());
        if (bp.GetID() == 0)
        {
            throw new ArgumentException("Business Partner not found - C_BPartner_ID=" + dll.C_BPartner_ID);
        }

        //	Create Order
        var order = m_singleOrder;
        if (!p_IsTest && order is null)
        {
            order = new MOrder(GetCtx(), 0, Get_TrxName());
            order.IsSOTrx = "Y";										//	setIsSOTrx(true)
            order.setC_DocTypeTarget_ID("SO");							//	DocSubTypeSO_Standard
            order.setBPartner(bp);
            if (dll.C_BPartner_Location_ID != 0)
            {
                order.setC_BPartner_Location_ID(dll.C_BPartner_Location_ID);
            }

            if (!order.Save())
            {
                log.Log(LogLevel.Severe, "Order not saved");
                return false;
            }
        }

        //	Calculate Qty
        var ratio = dll.GetRatio() ?? 0m;
        var qty = p_Qty * ratio;
        if (qty != 0m)
        {
            var ratioTotal = m_dl.RatioTotal ?? 0m;
            qty = Math.Round(qty / ratioTotal, m_product.GetUOMPrecision(), MidpointRounding.AwayFromZero);
        }

        var minQty = dll.GetMinQty() ?? 0m;
        if (qty < minQty)
        {
            qty = minQty;
        }

        m_totalQty += qty;
        //
        if (p_IsTest)
        {
            AddLog(0, null, qty, bp.Name);
            return false;
        }

        //	Create Order Line
        var line = new MOrderLine(order!);	//	Java: order is never null here (test mode returned above)
        line.setC_BPartner_ID(dll.C_BPartner_ID);
        if (dll.C_BPartner_Location_ID != 0)
        {
            line.C_BPartner_Location_ID = dll.C_BPartner_Location_ID;	//	Java: setC_BPartner_Location_ID
        }

        //
        line.setM_Product_ID(p_M_Product_ID, true);
        line.setQty(qty);
        line.setPrice();
        if (!line.Save())
        {
            log.Log(LogLevel.Severe, "OrderLine not saved");
            return false;
        }

        AddLog(0, null, qty, order!.DocumentNo + ": " + bp.Name);
        return true;
    }   //	createOrder
}   //	DistributionCreate
