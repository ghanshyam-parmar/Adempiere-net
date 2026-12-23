using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create RfQ PO.
/// Create purchase order(s) for the response(s) and lines marked as Selected Winner using the selected Purchase Quantity
/// (in RfQ Line Quantity).
/// Port of <c>org.compiere.process.RfQCreatePO</c> (186 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>RfQCreatePOAbstract</c>. That abstract class is not on disk as a separate
/// type in the port: its parameter field, getter, setter and <c>prepare()</c> are folded into this class (same parameter
/// name) and <see cref="Prepare"/> reads it with the ported <see cref="SvrProcess.GetParameterAsInt(string)"/> accessor.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// over the ported <c>POResultSet</c>-free reader loop; <c>log.info/config</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Config(string)"/>.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (the CLR equivalent used elsewhere in the
/// port).</item>
/// <item><c>order.setIsSOTrx(false)</c> → the generated flag property with <c>"N"</c>; <c>setC_DocTypeTarget_ID(int)</c> →
/// the generated <c>C_DocTypeTarget_ID</c> setter; <c>setBPartner/setC_DocTypeTarget_ID()/saveEx</c> are the ported
/// <see cref="MOrder"/> members. <c>ol.setM_Product_ID(productId, uomId)</c>, <c>setDescription/setQty/setPrice</c> and
/// <c>saveEx</c> are the ported <see cref="MOrderLine"/> members.</item>
/// </list>
/// <para><b>Absent dependency — <c>MRfQ</c>:</b> the RfQ model is not ported, so the <c>C_RfQ</c> row is loaded as the
/// generated <see cref="X_C_RfQ"/> (the same record). Its <c>getSalesRep_ID</c>/<c>getDateWorkComplete</c> reads are the
/// generated column properties, and <see cref="RfqToString"/> reproduces <c>MRfQ.toString()</c> over that row.
/// <c>MRfQ.getResponses(completedOnly, activeOnly)</c> is reproduced by <see cref="GetResponses"/> with Java's SQL, filters
/// and ordering (it selects the <c>C_RfQResponse</c> rows and constructs the ported <see cref="MRfQResponse"/>).</para>
/// <para><b>Absent dependencies — <c>MRfQResponseLine</c> / <c>MRfQResponseLineQty</c>:</b>
/// <see cref="MRfQResponse.GetLines(bool)"/> returns the generated <see cref="X_C_RfQResponseLine"/> records (Java's SQL,
/// active filter and transaction name are kept), and Java's <c>MRfQResponseLine.getQtys(false)</c>,
/// <c>MRfQResponseLine.getRfQLine()</c>, <c>MRfQResponseLineQty.getRfQLineQty()</c> and
/// <c>MRfQResponseLineQty.getNetAmt()</c> are reproduced by <see cref="GetQtys"/>, <see cref="GetRfQLine"/>,
/// <see cref="GetRfQLineQty"/> and <see cref="GetNetAmt"/> (same SQL/record loads and Java's amount formula). The Java
/// boolean accessors <c>isActive</c>/<c>isSelectedWinner</c>/<c>isPurchaseQty</c> are the generated <c>"Y"</c>/<c>"N"</c>
/// flag columns compared to <c>"Y"</c>.</para>
/// <para>Omitted Java members: the generated abstract setters (<c>setDocTypeId</c>) are not reproduced because the Java
/// class never calls them; the getter it does call is. <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// </remarks>
public class RfQCreatePO : SvrProcess
{
    /// <summary>Parameter Name for Document Type.</summary>
    private const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
    }

    /// <summary>Getter Parameter Value for Document Type.</summary>
    /// <returns>Document type id.</returns>
    private int GetDocTypeId() => docTypeId;

    /// <summary>
    /// Process.
    /// Create purchase order(s) for the response(s) and lines marked as Selected Winner using the selected Purchase
    /// Quantity (in RfQ Line Quantity). If a Response is marked as Selected Winner, all lines are created (and Selected
    /// Winner of other responses ignored). If there is no response marked as Selected Winner, the lines are used.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        var rfq = new X_C_RfQ(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (rfq.GetID() == 0)
        {
            throw new ArgumentException("No RfQ found");
        }

        log.Info(RfqToString(rfq));

        //	Complete
        var responses = GetResponses(rfq, true, true);
        log.Config("#Responses=" + responses.Length);
        if (responses.Length == 0)
        {
            throw new ArgumentException("No completed RfQ Responses found");
        }

        //	Winner for entire RfQ
        for (var i = 0; i < responses.Length; i++)
        {
            var response = responses[i];
            if (response.IsSelectedWinner != "Y")
            {
                continue;
            }

            //
            var bp = new MBPartner(GetCtx(), response.C_BPartner_ID, Get_TrxName());
            log.Config("Winner=" + bp);
            var order = new MOrder(GetCtx(), 0, Get_TrxName());
            order.IsSOTrx = "N"; //	setIsSOTrx (false)
            if (GetDocTypeId() != 0)
            {
                order.C_DocTypeTarget_ID = GetDocTypeId();
            }
            else
            {
                order.setC_DocTypeTarget_ID();
            }

            order.setBPartner(bp);
            order.C_BPartner_Location_ID = response.C_BPartner_Location_ID;
            order.SalesRep_ID = rfq.SalesRep_ID;
            if (response.DateWorkComplete is not null)
            {
                order.DatePromised = response.DateWorkComplete;
            }
            else if (rfq.DateWorkComplete is not null)
            {
                order.DatePromised = rfq.DateWorkComplete;
            }

            order.SaveEx();
            //
            var lines = response.GetLines(false);
            for (var j = 0; j < lines.Length; j++)
            {
                //	Respones Line
                var line = lines[j];
                if (line.IsActive != "Y")
                {
                    continue;
                }

                var qtys = GetQtys(line);
                //	Response Line Qty
                for (var k = 0; k < qtys.Length; k++)
                {
                    var qty = qtys[k];
                    //	Create PO Lline for all Purchase Line Qtys
                    var rfqLineQty = GetRfQLineQty(qty);
                    if (rfqLineQty.IsActive == "Y" && rfqLineQty.IsPurchaseQty == "Y")
                    {
                        var ol = new MOrderLine(order);
                        ol.setM_Product_ID(GetRfQLine(line).M_Product_ID, rfqLineQty.C_UOM_ID);
                        ol.Description = line.Description;
                        ol.setQty(rfqLineQty.Qty);
                        var price = GetNetAmt(qty);
                        ol.setPrice();
                        ol.setPrice(price);
                        ol.SaveEx();
                    }
                }
            }

            response.C_Order_ID = order.C_Order_ID;
            response.SaveEx();
            return order.DocumentNo;
        }

        //	Selected Winner on Line Level
        var noOrders = 0;
        for (var i = 0; i < responses.Length; i++)
        {
            var response = responses[i];
            MBPartner? bp = null;
            MOrder? order = null;
            //	For all Response Lines
            var lines = response.GetLines(false);
            for (var j = 0; j < lines.Length; j++)
            {
                var line = lines[j];
                if (line.IsActive != "Y" || line.IsSelectedWinner != "Y")
                {
                    continue;
                }

                //	New/different BP
                if (bp is null || bp.C_BPartner_ID != response.C_BPartner_ID)
                {
                    bp = new MBPartner(GetCtx(), response.C_BPartner_ID, Get_TrxName());
                    order = null;
                }

                log.Config("Line=" + line + ", Winner=" + bp);
                //	New Order
                if (order is null)
                {
                    order = new MOrder(GetCtx(), 0, Get_TrxName());
                    order.IsSOTrx = "N"; //	setIsSOTrx (false)
                    if (GetDocTypeId() != 0)
                    {
                        order.C_DocTypeTarget_ID = GetDocTypeId();
                    }
                    else
                    {
                        order.setC_DocTypeTarget_ID();
                    }

                    order.setBPartner(bp);
                    order.C_BPartner_Location_ID = response.C_BPartner_Location_ID;
                    order.SalesRep_ID = rfq.SalesRep_ID;
                    order.SaveEx();
                    noOrders++;
                    AddLog(0, null, null, order.DocumentNo);
                }

                //	For all Qtys
                var qtys = GetQtys(line);
                for (var k = 0; k < qtys.Length; k++)
                {
                    var qty = qtys[k];
                    var rfqLineQty = GetRfQLineQty(qty);
                    if (rfqLineQty.IsActive == "Y" && rfqLineQty.IsPurchaseQty == "Y")
                    {
                        var ol = new MOrderLine(order);
                        ol.setM_Product_ID(GetRfQLine(line).M_Product_ID, rfqLineQty.C_UOM_ID);
                        ol.Description = line.Description;
                        ol.setQty(rfqLineQty.Qty);
                        var price = GetNetAmt(qty);
                        ol.setPrice();
                        ol.setPrice(price);
                        ol.SaveEx();
                    }
                }	//	for all Qtys
            }	//	for all Response Lines

            if (order is not null)
            {
                response.C_Order_ID = order.C_Order_ID;
                response.SaveEx();
            }
        }

        return "#" + noOrders;
    }	//	doIt

    // ---------------------------------------------------------------- substitutes for the absent RfQ models

    /// <summary>
    /// Reproduces <c>MRfQ.toString()</c> over the <c>C_RfQ</c> row.
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>String representation.</returns>
    private static string RfqToString(X_C_RfQ rfq)
    {
        var sb = new StringBuilder("MRfQ[");
        sb.Append(rfq.GetID()).Append(",Name=").Append(rfq.Name)
            .Append(",QuoteType=").Append(rfq.QuoteType)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Reproduces <c>MRfQ.getResponses(completedOnly, activeOnly)</c>.
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <param name="completedOnly">completed only.</param>
    /// <param name="activeOnly">active only.</param>
    /// <returns>the response rows.</returns>
    private MRfQResponse[] GetResponses(X_C_RfQ rfq, bool completedOnly, bool activeOnly)
    {
        var list = new List<MRfQResponse>();
        var sql = new StringBuilder("SELECT * FROM C_RfQResponse WHERE C_RfQ_ID=?");
        if (activeOnly)
        {
            sql.Append(" AND IsActive='Y'");
        }

        if (completedOnly)
        {
            sql.Append(" AND IsComplete='Y'");
        }

        sql.Append(" ORDER BY Price");
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), [rfq.C_RfQ_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MRfQResponse(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return [.. list];
    }	//	getResponses

    /// <summary>
    /// The quantities of a response line (Java <c>MRfQResponseLine.getQtys(false)</c>).
    /// </summary>
    /// <param name="line">response line row.</param>
    /// <returns>the quantity rows.</returns>
    private X_C_RfQResponseLineQty[] GetQtys(X_C_RfQResponseLine line)
    {
        var list = new List<X_C_RfQResponseLineQty>();
        const string sql = "SELECT * FROM C_RfQResponseLineQty "
                           + "WHERE C_RfQResponseLine_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [line.C_RfQResponseLine_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_C_RfQResponseLineQty(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    }	//	getQtys

    /// <summary>
    /// The RfQ line of a response line (Java <c>MRfQResponseLine.getRfQLine()</c>).
    /// </summary>
    /// <param name="line">response line row.</param>
    /// <returns>the RfQ line row.</returns>
    private X_C_RfQLine GetRfQLine(X_C_RfQResponseLine line)
        => new(GetCtx(), line.C_RfQLine_ID, Get_TrxName());

    /// <summary>
    /// The RfQ line quantity of a response quantity (Java <c>MRfQResponseLineQty.getRfQLineQty()</c>).
    /// </summary>
    /// <param name="qty">response quantity row.</param>
    /// <returns>the RfQ line quantity row.</returns>
    private X_C_RfQLineQty GetRfQLineQty(X_C_RfQResponseLineQty qty)
        => new(GetCtx(), qty.C_RfQLineQty_ID, Get_TrxName());

    /// <summary>
    /// Get Net Amt (price minus discount in %) (Java <c>MRfQResponseLineQty.getNetAmt</c>).
    /// </summary>
    /// <param name="qty">response quantity row.</param>
    /// <returns>net amount or null.</returns>
    private static decimal? GetNetAmt(X_C_RfQResponseLineQty qty)
    {
        if (qty.Price is not { } price || price == 0m)
        {
            return null;
        }

        //
        if (qty.Discount is not { } discount || discount == 0m)
        {
            return price;
        }

        //	Calculate
        //	double result = price.doubleValue() * (100.0 - discount.doubleValue()) / 100.0;
        var factor = 100m - discount;
        return Math.Round(price * factor / 100m, 2, MidpointRounding.AwayFromZero);
    }
}	//	RfQCreatePO
