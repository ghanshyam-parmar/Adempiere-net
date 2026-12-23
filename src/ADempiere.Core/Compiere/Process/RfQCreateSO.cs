using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create a sales order for an RfQ: one order line per RfQ line quantity where "Offer Quantity" is selected, priced
/// from the offer amount, else the best response amount plus the margin.
/// Port of <c>org.compiere.process.RfQCreateSO</c> (151 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the same two parameters (<c>C_DocType_ID</c> plus the <c>C_RfQ_ID</c> record id), the same
/// business-partner/location validation, the same order header defaults, the same nested line/quantity loop, the same
/// price derivation and margin rounding and the same <c>DocumentNo</c> return value.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>private static BigDecimal ONEHUNDRED</c> →
/// <see cref="decimal"/> <c>100m</c>; <c>Env.ZERO</c> → the <c>0m</c> literal (the ported <c>Env</c> exposes no
/// <c>ZERO</c> constant; the Java value is zero); <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/> in <see cref="Math.Round(decimal, int, MidpointRounding)"/>, which is the
/// same half-away-from-zero rounding for the (non-negative) price.</item>
/// <item><c>getParameterAsInt</c>/<c>getRecord_ID</c> → <see cref="SvrProcess.GetParameterAsInt(string?)"/>/
/// <see cref="SvrProcess.GetRecord_ID"/>; Java's <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>;
/// Java's bare <c>new Exception("No Business Partner/Location")</c> stays <see cref="Exception"/> (the substitution the
/// ported <c>BPartnerOrgLink</c> uses).</item>
/// <item>The generated model accessors follow the house rules: Y/N columns are <see cref="string"/> flags
/// (<c>isActive()</c> → <c>IsActive == "Y"</c>, <c>isOfferQty()</c> → <c>IsOfferQty == "Y"</c>); Java column setters with
/// no model override are the generated property setters (<c>setIsSOTrx</c> → <c>IsSOTrx = "Y"</c>,
/// <c>setC_DocTypeTarget_ID(int)</c> → <c>C_DocTypeTarget_ID</c>, <c>setC_BPartner_Location_ID</c>,
/// <c>setSalesRep_ID</c>, <c>setDatePromised</c>, <c>setDescription</c>, <c>setC_Order_ID</c>); the model methods are
/// kept by name (<c>setBPartner</c>, <c>setC_DocTypeTarget_ID()</c>, <c>setM_Product_ID(int, int)</c>, <c>setQty</c>,
/// <c>setPrice</c>).</item>
/// <item><c>rfq.getMargin()</c>/<c>qty.getMargin()</c>/<c>qty.getOfferAmt()</c>/<c>qty.getBestResponseAmt()</c> are the
/// generated nullable <see cref="decimal"/>? properties, so Java's <c>== null || signum() == 0</c> checks become the same
/// "null or zero" checks with <c>?? 0m</c> (both Java branches lead to the same value, so the null/zero distinction is
/// not observable).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class RfQCreateSO : SvrProcess
{
    /// <summary>RfQ.</summary>
    private int p_C_RfQ_ID = 0;

    /// <summary>Document Type.</summary>
    private int p_C_DocType_ID = 0;

    /// <summary>100.</summary>
    private static readonly decimal ONEHUNDRED = 100m;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("C_DocType_ID".Equals(name))
            {
                p_C_DocType_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        p_C_RfQ_ID = GetRecord_ID();
    }   //  prepare

    /// <summary>
    /// Process.
    /// A Sales Order is created for the entered Business Partner.
    /// A sales order line is created for each RfQ line quantity, where "Offer Quantity" is selected.
    /// If on the RfQ Line Quantity, an offer amount is entered (not 0), that price is used.
    /// If a magin is entered on RfQ Line Quantity, it overwrites the general margin. The margin is the percentage added
    /// to the Best Response Amount.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var rfq = new MRfQ(GetCtx(), p_C_RfQ_ID, Get_TrxName());
        if (rfq.GetID() == 0)
        {
            throw new ArgumentException("No RfQ found");
        }

        log.Info("doIt - " + rfq);

        if (rfq.C_BPartner_ID == 0 || rfq.C_BPartner_Location_ID == 0)
        {
            throw new Exception("No Business Partner/Location");
        }

        var bp = new MBPartner(GetCtx(), rfq.C_BPartner_ID, Get_TrxName());

        var order = new MOrder(GetCtx(), 0, Get_TrxName());
        order.IsSOTrx = "Y";
        if (p_C_DocType_ID != 0)
        {
            order.C_DocTypeTarget_ID = p_C_DocType_ID;
        }
        else
        {
            order.setC_DocTypeTarget_ID();
        }

        order.setBPartner(bp);
        order.C_BPartner_Location_ID = rfq.C_BPartner_Location_ID;
        order.SalesRep_ID = rfq.SalesRep_ID;
        if (rfq.DateWorkComplete is not null)
        {
            order.DatePromised = rfq.DateWorkComplete;
        }

        order.SaveEx();

        var lines = rfq.GetLines();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var qtys = line.GetQtys();
            for (var j = 0; j < qtys.Length; j++)
            {
                var qty = qtys[j];
                if (qty.IsActive == "Y" && qty.IsOfferQty == "Y")
                {
                    var ol = new MOrderLine(order);
                    ol.setM_Product_ID(line.M_Product_ID, qty.C_UOM_ID);
                    ol.Description = line.Description;
                    ol.setQty(qty.Qty);
                    //
                    var price = qty.OfferAmt ?? 0m;
                    if (price == 0m)
                    {
                        price = qty.BestResponseAmt ?? 0m;
                        if (price == 0m)
                        {
                            price = 0m;	//	Env.ZERO
                            log.Warning(" - BestResponse=0 - " + qty);
                        }
                        else
                        {
                            var margin = qty.Margin ?? 0m;
                            if (margin == 0m)
                            {
                                margin = rfq.Margin ?? 0m;
                            }

                            if (margin != 0m)
                            {
                                margin += ONEHUNDRED;
                                price = Math.Round(price * margin / ONEHUNDRED, 2, MidpointRounding.AwayFromZero);
                            }
                        }
                    }	//	price
                    ol.setPrice(price);
                    ol.SaveEx();
                }	//	Offer Qty
            }	//	All Qtys
        }	//	All Lines

        //
        rfq.C_Order_ID = order.C_Order_ID;
        rfq.SaveEx();
        return order.GetDocumentNo();
    }   //  doIt
}   //  RfQCreateSO
