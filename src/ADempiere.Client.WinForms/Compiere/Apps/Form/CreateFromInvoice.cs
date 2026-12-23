using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Db.Core;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Model of the (deprecated) "Create Invoice from Order / Receipt / RMA" form: loads the candidate lines of an order, a
/// receipt or an RMA, fills the mini table and creates the invoice lines. Port of
/// <c>org.compiere.apps.form.CreateFromInvoice</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CreateFromHelper</c> and marks the class <c>@Deprecated</c> (FR [ 442 ]: the Create-From UI for
/// <c>C_Invoice</c> moved to a Smart Browse); the port keeps the class and repeats the deprecation.</para>
/// <para>The class is the model half of the form (the view <c>VCreateFromInvoiceUI</c> extends it in Java and is not
/// ported yet); the port therefore keeps Java's <c>protected</c> visibility and method set
/// (<c>validTable</c>/<c>getOrderData</c>/<c>loadShipmentData</c>/<c>loadRMAData</c>/<c>getShipmentData</c>/
/// <c>getRMAData</c>/<c>configureMiniTable</c>/<c>getOISColumnNames</c>/<c>getDocBaseType</c>/<c>getC_BPartner_ID</c>
/// plus the public <c>save</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>ArrayList&lt;KeyNamePair&gt;</c> → <see cref="List{T}"/> of
/// <see cref="KeyNamePair"/>; <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Boolean</c> → <see cref="bool"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list and a <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based
/// <c>ResultSet</c> ordinals become 0-based reader ordinals and <c>DB.close(rs, pstmt)</c>/<c>rs.close()</c> become the
/// <c>using</c> scopes. Java catches <c>SQLException</c>/<c>Exception</c>; the ported statement validates its SQL with
/// an <see cref="ArgumentException"/>, so those blocks catch <see cref="Exception"/> (as the port's other query builders
/// do).</item>
/// <item><c>DB.TO_CHAR(column, displayType, AD_Language)</c> is not declared by the ported <see cref="DB"/>; the local
/// <see cref="ToChar"/> helper delegates to the configured database (the same helper <c>CreateFromHelper</c> and
/// <c>CreateFrom</c> use).</item>
/// <item><c>BigDecimal.setScale(precision, ROUND_HALF_DOWN)</c> → <see cref="SetScaleHalfDown"/>: .NET has no half-down
/// rounding mode, and <see cref="MidpointRounding"/>'s directed modes truncate instead of breaking ties, so the helper
/// detects the exact tie and steps toward zero, rounding all other values like Java.</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/>; the private
/// <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the single implementation (the same substitution
/// as <c>CreateFromStatement</c>).</item>
/// <item><c>MOrderLine</c>/<c>MInvoiceLine</c>/<c>MInOutLine</c>/<c>MRMALine</c>/<c>MProduct</c>/
/// <c>MUOMConversion</c> are the ported model classes: Java's generated getters/setters become the ported properties or
/// the Java-named methods the port kept (<c>setM_Product_ID</c>, <c>setQty</c>, <c>setQtyInvoiced</c>,
/// <c>setShipLine</c>, <c>setOrderLine</c>, <c>setRMALine</c>, <c>setPrice</c>, <c>setTax</c>, <c>setOrder</c>), and
/// <c>MProduct.get</c>/<c>MUOMConversion.convertProductFrom</c> become <see cref="MProduct.Get(IDictionary{string,object?},int)"/>/
/// <see cref="MUOMConversion.ConvertProductFrom"/>.</item>
/// <item><c>I_C_Invoice.Table_ID</c> is the ported domain constant of the generated interface
/// <see cref="I_C_Invoice"/>; <c>AdempiereException</c> is the ported <see cref="AdempiereException"/>.</item>
/// <item><c>MRMA.getInOut_ID()</c>/<c>MInOut.getC_Order_ID()</c>/<c>getM_RMA_ID()</c>/<c>MInvoice.getC_DocTypeTarget_ID()</c>
/// are the generated row properties of the ported classes, which read the same columns.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java; the logger is inherited from
/// <see cref="CreateFromHelper"/>. Java's last <c>finally</c> block of <c>loadRMAData</c> logs when a statement cannot
/// be closed — the ported statements are disposable, so the <c>using</c> scope replaces that path.</para>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 442 ] - Create From for C_Invoice replaced by a Smart Browse).")]
public class CreateFromInvoice : CreateFromHelper
{
    /// <summary>Loaded order (Java <c>p_order</c>).</summary>
    private MOrder? p_order;

    /// <summary>Loaded RMA (Java <c>m_rma</c>).</summary>
    private MRMA? m_rma;

    /// <summary>Record identifier of the invoice the form was opened for (Java <c>m_Record_ID</c>).</summary>
    private int m_Record_ID;

    /// <summary>
    /// Validates the table and record the form was opened for (Java <c>validTable</c>).
    /// </summary>
    /// <param name="adTableId">the table the form is invoked from.</param>
    /// <param name="recordId">the invoice record.</param>
    /// <exception cref="AdempiereException">when the table is not <c>C_Invoice</c> or the record id is not set.</exception>
    protected void ValidTable(int adTableId, int recordId)
    {
        //	Valid Table
        if (adTableId != I_C_Invoice.Table_ID)
        {
            throw new AdempiereException("@AD_Table_ID@ @C_Invoice_ID@ @NotFound@");
        }

        //	Valid Record Identifier
        if (recordId <= 0)
        {
            throw new AdempiereException("@SaveErrorRowNotFound@");
        }

        //	Default
        m_Record_ID = recordId;
    }

    /// <summary>
    /// Loads the open lines of an order (Java <c>getOrderData</c>).
    /// </summary>
    /// <param name="cOrderId">the order.</param>
    /// <param name="forInvoice">whether the invoice line is matched instead of the shipment line.</param>
    /// <returns>the rows: selected, qty, UOM, product, vendor product no, order line, shipment line, invoice line.</returns>
    protected List<List<object?>> GetOrderData(int cOrderId, bool forInvoice)
    {
        /*
         *  Selected        - 0
         *  Qty             - 1
         *  C_UOM_ID        - 2
         *  M_Product_ID    - 3
         *  VendorProductNo - 4
         *  OrderLine       - 5
         *  ShipmentLine    - 6
         *  InvoiceLine     - 7
         */
        log.Config("C_Order_ID=" + cOrderId);
        p_order = new MOrder(Env.GetCtx(), cOrderId, null);

        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT "
            + "l.QtyOrdered-SUM(COALESCE(m.Qty,0)),"                                  //	1
            + "CASE WHEN l.QtyOrdered=0 THEN 0 ELSE l.QtyEntered/l.QtyOrdered END,"  //	2
            + " l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name),"                        //	3..4
            + " COALESCE(l.M_Product_ID,0),COALESCE(p.Name,c.Name),po.VendorProductNo," //	5..7
            + " l.C_OrderLine_ID,l.Line "                                            //	8..9
            + "FROM C_OrderLine l"
            + " LEFT OUTER JOIN M_Product_PO po ON (l.M_Product_ID = po.M_Product_ID AND l.C_BPartner_ID = po.C_BPartner_ID) "
            + " LEFT OUTER JOIN M_MatchPO m ON (l.C_OrderLine_ID=m.C_OrderLine_ID AND ");
        sql.Append(forInvoice ? "m.C_InvoiceLine_ID" : "m.M_InOutLine_ID");
        sql.Append(" IS NOT NULL)")
            .Append(" LEFT OUTER JOIN M_Product p ON (l.M_Product_ID=p.M_Product_ID)"
                + " LEFT OUTER JOIN C_Charge c ON (l.C_Charge_ID=c.C_Charge_ID)");
        if (Env.IsBaseLanguage(Env.GetCtx(), "C_UOM"))
        {
            sql.Append(" LEFT OUTER JOIN C_UOM uom ON (l.C_UOM_ID=uom.C_UOM_ID)");
        }
        else
        {
            sql.Append(" LEFT OUTER JOIN C_UOM_Trl uom ON (l.C_UOM_ID=uom.C_UOM_ID AND uom.AD_Language='")
                .Append(Env.GetAD_Language(Env.GetCtx())).Append("')");
        }

        //
        sql.Append(" WHERE l.C_Order_ID=? "           //	#1
            + "GROUP BY l.QtyOrdered,CASE WHEN l.QtyOrdered=0 THEN 0 ELSE l.QtyEntered/l.QtyOrdered END, "
            + "l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name),po.VendorProductNo, "
            + "l.M_Product_ID,COALESCE(p.Name,c.Name), l.Line,l.C_OrderLine_ID "
            + "ORDER BY l.Line");
        //
        log.Finer(sql.ToString());
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { cOrderId });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>();
                line.Add(false);                                        //  0-Selection
                var qtyOrdered = rs.IsDBNull(0) ? 0m : rs.GetDecimal(0);
                var multiplier = rs.IsDBNull(1) ? 0m : rs.GetDecimal(1);
                var qtyEntered = qtyOrdered * multiplier;
                line.Add(qtyEntered);                                   //  1-Qty
                var pp = new KeyNamePair(rs.IsDBNull(2) ? 0 : rs.GetInt32(2),
                    rs.IsDBNull(3) ? null : rs.GetString(3).Trim());
                line.Add(pp);                                           //  2-UOM
                pp = new KeyNamePair(rs.IsDBNull(4) ? 0 : rs.GetInt32(4), rs.IsDBNull(5) ? null : rs.GetString(5));
                line.Add(pp);                                           //  3-Product
                line.Add(rs.IsDBNull(6) ? null : rs.GetString(6));      //  4-VendorProductNo
                pp = new KeyNamePair(rs.IsDBNull(7) ? 0 : rs.GetInt32(7), rs.IsDBNull(8) ? null : rs.GetString(8));
                line.Add(pp);                                           //  5-OrderLine
                line.Add(null);                                         //  6-Ship
                line.Add(null);                                         //  7-Invoice
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
            //	Java resets rs/pstmt to null here; the using scope disposes them.
        }

        return data;
    }   //  LoadOrder

    /// <summary>
    /// Loads the receipts of a business partner that still have lines to invoice (Java <c>loadShipmentData</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    /// <returns>the receipt id/display pairs, ordered by movement date.</returns>
    protected List<KeyNamePair> LoadShipmentData(int cBPartner_ID)
    {
        var list = new List<KeyNamePair>();

        //	Display
        var display = new StringBuilder("s.DocumentNo||' - '||")
            .Append(ToChar("s.MovementDate", DisplayType.Date, Env.GetAD_Language(Env.GetCtx())));
        //
        var sql = new StringBuilder("SELECT s.M_InOut_ID,").Append(display)
            .Append(" FROM M_InOut s "
                + "WHERE s.C_BPartner_ID=? AND s.IsSOTrx='N' AND s.DocStatus IN ('CL','CO')"
                + " AND s.M_InOut_ID IN "
                + "(SELECT sl.M_InOut_ID FROM M_InOutLine sl"
                + " LEFT OUTER JOIN M_MatchInv mi ON (sl.M_InOutLine_ID=mi.M_InOutLine_ID) "
                + " JOIN M_InOut s2 ON (sl.M_InOut_ID=s2.M_InOut_ID) "
                + " WHERE s2.C_BPartner_ID=? AND s2.IsSOTrx='N' AND s2.DocStatus IN ('CL','CO') "
                + "GROUP BY sl.M_InOut_ID,mi.M_InOutLine_ID,sl.MovementQty "
                + "HAVING (sl.MovementQty<>SUM(mi.Qty) AND mi.M_InOutLine_ID IS NOT NULL)"
                + " OR mi.M_InOutLine_ID IS NULL) "
                + "ORDER BY s.MovementDate");
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { cBPartner_ID, cBPartner_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(rs.IsDBNull(0) ? 0 : rs.GetInt32(0), rs.IsDBNull(1) ? null : rs.GetString(1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return list;
    }

    /// <summary>
    /// Loads the customer RMAs of a business partner that still need an invoice (Java <c>loadRMAData</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    /// <returns>the RMA id/display pairs.</returns>
    protected List<KeyNamePair> LoadRMAData(int cBPartner_ID)
    {
        var list = new List<KeyNamePair>();

        const string sqlStmt = "SELECT r.M_RMA_ID, r.DocumentNo || '-' || r.Amt from M_RMA r "
            + "WHERE ISSOTRX='N' AND r.DocStatus in ('CO', 'CL') "
            + "AND r.C_BPartner_ID=? "
            + "AND NOT EXISTS (SELECT * FROM C_Invoice inv "
            + "WHERE inv.M_RMA_ID=r.M_RMA_ID AND inv.DocStatus IN ('CO', 'CL'))";

        try
        {
            using var pstmt = DB.PrepareStatement(sqlStmt, new object?[] { cBPartner_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(rs.IsDBNull(0) ? 0 : rs.GetInt32(0), rs.IsDBNull(1) ? null : rs.GetString(1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sqlStmt, e);
        }

        return list;
    }

    /// <summary>
    /// Loads the not-yet-invoiced lines of a receipt (Java <c>getShipmentData</c>).
    /// </summary>
    /// <param name="m_InOut_ID">the receipt.</param>
    /// <returns>the rows: selected, qty, UOM, product, vendor product no, order line, shipment line, RMA line.</returns>
    protected List<List<object?>> GetShipmentData(int m_InOut_ID)
    {
        log.Config("M_InOut_ID=" + m_InOut_ID);
        var inout = new MInOut(Env.GetCtx(), m_InOut_ID, null);
        p_order = null;
        if (inout.C_Order_ID != 0)
        {
            p_order = new MOrder(Env.GetCtx(), inout.C_Order_ID, null);
        }

        m_rma = null;
        if (inout.M_RMA_ID != 0)
        {
            m_rma = new MRMA(Env.GetCtx(), inout.M_RMA_ID, null);
        }

        //
        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT "  //	QtyEntered
            + "l.MovementQty-SUM(NVL(mi.Qty, 0)), l.QtyEntered/l.MovementQty,"
            + " l.C_UOM_ID, COALESCE(uom.UOMSymbol, uom.Name),"             //  3..4
            + " l.M_Product_ID, p.Name, po.VendorProductNo, l.M_InOutLine_ID, l.Line,"        //  5..9
            + " l.C_OrderLine_ID " //  10
            + " FROM M_InOutLine l ");
        if (Env.IsBaseLanguage(Env.GetCtx(), "C_UOM"))
        {
            sql.Append(" LEFT OUTER JOIN C_UOM uom ON (l.C_UOM_ID=uom.C_UOM_ID)");
        }
        else
        {
            sql.Append(" LEFT OUTER JOIN C_UOM_Trl uom ON (l.C_UOM_ID=uom.C_UOM_ID AND uom.AD_Language='")
                .Append(Env.GetAD_Language(Env.GetCtx())).Append("')");
        }

        sql.Append(" LEFT OUTER JOIN M_Product p ON (l.M_Product_ID=p.M_Product_ID)")
            .Append(" INNER JOIN M_InOut io ON (l.M_InOut_ID=io.M_InOut_ID)")
            .Append(" LEFT OUTER JOIN M_Product_PO po ON (l.M_Product_ID = po.M_Product_ID AND io.C_BPartner_ID = po.C_BPartner_ID)")
            .Append(" LEFT OUTER JOIN M_MatchInv mi ON (l.M_InOutLine_ID=mi.M_InOutLine_ID)")

            .Append(" WHERE l.M_InOut_ID=? AND l.MovementQty<>0 ")
            .Append("GROUP BY l.MovementQty, l.QtyEntered/l.MovementQty, "
                + "l.C_UOM_ID, COALESCE(uom.UOMSymbol, uom.Name), "
                + "l.M_Product_ID, p.Name, po.VendorProductNo, l.M_InOutLine_ID, l.Line, l.C_OrderLine_ID ")
            .Append("ORDER BY l.Line");

        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { m_InOut_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(7);
                line.Add(false);                                        //  0-Selection
                var qtyMovement = rs.IsDBNull(0) ? 0m : rs.GetDecimal(0);
                var multiplier = rs.IsDBNull(1) ? 0m : rs.GetDecimal(1);
                var qtyEntered = qtyMovement * multiplier;
                line.Add(qtyEntered);                                   //  1-Qty
                var pp = new KeyNamePair(rs.IsDBNull(2) ? 0 : rs.GetInt32(2),
                    rs.IsDBNull(3) ? null : rs.GetString(3).Trim());
                line.Add(pp);                                           //  2-UOM
                pp = new KeyNamePair(rs.IsDBNull(4) ? 0 : rs.GetInt32(4), rs.IsDBNull(5) ? null : rs.GetString(5));
                line.Add(pp);                                           //  3-Product
                line.Add(rs.IsDBNull(6) ? null : rs.GetString(6));      //  4-VendorProductNo
                if (rs.IsDBNull(9))
                {
                    line.Add(null);                                     //  5-Order
                }
                else
                {
                    line.Add(new KeyNamePair(rs.GetInt32(9), "."));
                }

                pp = new KeyNamePair(rs.IsDBNull(7) ? 0 : rs.GetInt32(7), rs.IsDBNull(8) ? null : rs.GetString(8));
                line.Add(pp);                                           //  6-Ship
                line.Add(null);                                         //  7-RMA
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return data;
    }   //  loadShipment

    /// <summary>
    /// Loads the invoiceable lines of an RMA (Java <c>getRMAData</c>).
    /// </summary>
    /// <param name="m_RMA_ID">the RMA.</param>
    /// <returns>the rows: selected, qty, UOM, product, vendor product no, order line, shipment line, RMA line.</returns>
    protected List<List<object?>> GetRMAData(int m_RMA_ID)
    {
        p_order = null;

        //	    MRMA m_rma = new MRMA(Env.getCtx(), M_RMA_ID, null);

        var data = new List<List<object?>>();
        var sqlStmt = new StringBuilder();
        sqlStmt.Append("SELECT rl.M_RMALine_ID, rl.line, rl.Qty - COALESCE(rl.QtyInvoiced, 0), iol.M_Product_ID, p.Name, uom.C_UOM_ID, COALESCE(uom.UOMSymbol,uom.Name) ");
        sqlStmt.Append("FROM M_RMALine rl INNER JOIN M_InOutLine iol ON rl.M_InOutLine_ID=iol.M_InOutLine_ID ");

        if (Env.IsBaseLanguage(Env.GetCtx(), "C_UOM"))
        {
            sqlStmt.Append("LEFT OUTER JOIN C_UOM uom ON (uom.C_UOM_ID=iol.C_UOM_ID) ");
        }
        else
        {
            sqlStmt.Append("LEFT OUTER JOIN C_UOM_Trl uom ON (uom.C_UOM_ID=iol.C_UOM_ID AND uom.AD_Language='");
            sqlStmt.Append(Env.GetAD_Language(Env.GetCtx())).Append("') ");
        }

        sqlStmt.Append("LEFT OUTER JOIN M_Product p ON p.M_Product_ID=iol.M_Product_ID ");
        sqlStmt.Append("WHERE rl.M_RMA_ID=? ");
        sqlStmt.Append("AND rl.M_INOUTLINE_ID IS NOT NULL");

        sqlStmt.Append(" UNION ");

        sqlStmt.Append("SELECT rl.M_RMALine_ID, rl.line, rl.Qty - rl.QtyDelivered, 0, c.Name, uom.C_UOM_ID, COALESCE(uom.UOMSymbol,uom.Name) ");
        sqlStmt.Append("FROM M_RMALine rl INNER JOIN C_Charge c ON c.C_Charge_ID = rl.C_Charge_ID ");
        if (Env.IsBaseLanguage(Env.GetCtx(), "C_UOM"))
        {
            sqlStmt.Append("LEFT OUTER JOIN C_UOM uom ON (uom.C_UOM_ID=100) ");
        }
        else
        {
            sqlStmt.Append("LEFT OUTER JOIN C_UOM_Trl uom ON (uom.C_UOM_ID=100 AND uom.AD_Language='");
            sqlStmt.Append(Env.GetAD_Language(Env.GetCtx())).Append("') ");
        }

        sqlStmt.Append("WHERE rl.M_RMA_ID=? ");
        sqlStmt.Append("AND rl.C_Charge_ID IS NOT NULL");

        try
        {
            using var pstmt = DB.PrepareStatement(sqlStmt.ToString(), new object?[] { m_RMA_ID, m_RMA_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(7);
                line.Add(false);   // 0-Selection
                line.Add(rs.IsDBNull(2) ? null : rs.GetDecimal(2));  // 1-Qty
                var pp = new KeyNamePair(rs.IsDBNull(5) ? 0 : rs.GetInt32(5), rs.IsDBNull(6) ? null : rs.GetString(6));
                line.Add(pp); // 2-UOM
                pp = new KeyNamePair(rs.IsDBNull(3) ? 0 : rs.GetInt32(3), rs.IsDBNull(4) ? null : rs.GetString(4));
                line.Add(pp); // 3-Product
                line.Add(null); //4-Vendor Product No
                line.Add(null); //5-Order
                pp = new KeyNamePair(rs.IsDBNull(0) ? 0 : rs.GetInt32(0), rs.IsDBNull(1) ? null : rs.GetString(1));
                line.Add(null);   //6-Ship
                line.Add(pp);   //7-RMA
                data.Add(line);
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, sqlStmt.ToString(), ex);
        }

        return data;
    }

    /// <summary>
    /// Configures the columns of the selection table (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    protected void ConfigureMiniTable(IMiniTable miniTable)
    {
        miniTable.SetColumnClass(0, typeof(bool), false);          //  0-Selection
        miniTable.SetColumnClass(1, typeof(decimal), true);        //  1-Qty
        miniTable.SetColumnClass(2, typeof(string), true);         //  2-UOM
        miniTable.SetColumnClass(3, typeof(string), true);         //  3-Product
        miniTable.SetColumnClass(4, typeof(string), true);         //  4-VendorProductNo
        miniTable.SetColumnClass(5, typeof(string), true);         //  5-Order
        miniTable.SetColumnClass(6, typeof(string), true);         //  6-Ship
        miniTable.SetColumnClass(7, typeof(string), true);         //  7-Invoice
        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>
    /// Creates an invoice line for every checked row (Java <c>save</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>always <see langword="true"/> (Java reports failures through the logger).</returns>
    public bool Save(IMiniTable miniTable, string? trxName)
    {
        //  Invoice
        //	Yamel Senih FR [ 114 ] get Record ID from record
        var invoice = new MInvoice(Env.GetCtx(), m_Record_ID, trxName);
        log.Config(invoice.ToString());

        if (p_order is not null)
        {
            invoice.setOrder(p_order);  //	overwrite header values
            invoice.SaveEx();
        }

        if (m_rma is not null)
        {
            invoice.M_RMA_ID = m_rma.M_RMA_ID;
            invoice.SaveEx();
        }

        //  Lines
        for (var i = 0; i < miniTable.GetRowCount(); i++)
        {
            if (GetValueAt(miniTable, i, 0) is bool selected && selected)
            {
                MProduct? product = null;
                //  variable values
                var qtyEntered = (decimal?)GetValueAt(miniTable, i, 1) ?? 0m;   //  1-Qty

                var pp = GetValueAt(miniTable, i, 2) as KeyNamePair;            //  2-UOM
                var cUomId = pp?.Key ?? 0;
                //
                pp = GetValueAt(miniTable, i, 3) as KeyNamePair;                //  3-Product
                var mProductId = 0;
                if (pp is not null)
                {
                    mProductId = pp.Key;
                }

                //
                var cOrderLineId = 0;
                pp = GetValueAt(miniTable, i, 5) as KeyNamePair;                //  5-OrderLine
                if (pp is not null)
                {
                    cOrderLineId = pp.Key;
                }

                var mInOutLineId = 0;
                pp = GetValueAt(miniTable, i, 6) as KeyNamePair;                //  6-Shipment
                if (pp is not null)
                {
                    mInOutLineId = pp.Key;
                }

                //
                var mRmaLineId = 0;
                pp = GetValueAt(miniTable, i, 7) as KeyNamePair;                //  7-RMALine
                if (pp is not null)
                {
                    mRmaLineId = pp.Key;
                }

                //	Precision of Qty UOM
                var precision = 2;
                if (mProductId != 0)
                {
                    product = MProduct.Get(Env.GetCtx(), mProductId);
                    precision = product!.GetUOMPrecision();
                }

                qtyEntered = SetScaleHalfDown(qtyEntered, precision);
                //
                log.Fine("Line QtyEntered=" + qtyEntered
                    + ", Product_ID=" + mProductId
                    + ", OrderLine_ID=" + cOrderLineId + ", InOutLine_ID=" + mInOutLineId);

                //	Create new Invoice Line
                var invoiceLine = new MInvoiceLine(invoice);
                invoiceLine.setM_Product_ID(mProductId, cUomId);    //	Line UOM
                invoiceLine.setQty(qtyEntered);                    //	Invoiced/Entered
                decimal? qtyInvoiced = null;
                if (mProductId > 0 && product!.C_UOM_ID != cUomId)
                {
                    qtyInvoiced = MUOMConversion.ConvertProductFrom(Env.GetCtx(), mProductId, cUomId, qtyEntered);
                }

                if (qtyInvoiced is null)
                {
                    qtyInvoiced = qtyEntered;
                }

                invoiceLine.setQtyInvoiced(qtyInvoiced);

                //  Info
                MOrderLine? orderLine = null;
                if (cOrderLineId != 0)
                {
                    orderLine = new MOrderLine(Env.GetCtx(), cOrderLineId, trxName);
                }

                //
                MRMALine? rmaLine = null;
                if (mRmaLineId > 0)
                {
                    rmaLine = new MRMALine(Env.GetCtx(), mRmaLineId, null);
                }

                //
                MInOutLine? inoutLine = null;
                if (mInOutLineId != 0)
                {
                    inoutLine = new MInOutLine(Env.GetCtx(), mInOutLineId, trxName);
                    if (orderLine is null && inoutLine.C_OrderLine_ID != 0)
                    {
                        cOrderLineId = inoutLine.C_OrderLine_ID;
                        orderLine = new MOrderLine(Env.GetCtx(), cOrderLineId, trxName);
                    }
                }
                else if (cOrderLineId > 0)
                {
                    const string whereClause = "EXISTS (SELECT 1 FROM M_InOut io WHERE io.M_InOut_ID=M_InOutLine.M_InOut_ID AND io.DocStatus IN ('CO','CL'))";
                    var lines = MInOutLine.GetOfOrderLine(Env.GetCtx(), cOrderLineId, whereClause, trxName);
                    log.Fine("Receipt Lines with OrderLine = #" + lines.Length);
                    if (lines.Length > 0)
                    {
                        for (var j = 0; j < lines.Length; j++)
                        {
                            var line = lines[j];
                            if (line.QtyEntered == qtyEntered)
                            {
                                inoutLine = line;
                                mInOutLineId = inoutLine.M_InOutLine_ID;
                                break;
                            }
                        }

                        if (inoutLine is null)
                        {
                            inoutLine = lines[0];   //	first as default
                            mInOutLineId = inoutLine.M_InOutLine_ID;
                        }
                    }
                }
                else if (mRmaLineId != 0)
                {
                    const string whereClause = "EXISTS (SELECT 1 FROM M_InOut io WHERE io.M_InOut_ID=M_InOutLine.M_InOut_ID AND io.DocStatus IN ('CO','CL'))";
                    var lines = MInOutLine.GetOfRMALine(Env.GetCtx(), mRmaLineId, whereClause, null);
                    log.Fine("Receipt Lines with RMALine = #" + lines.Length);
                    if (lines.Length > 0)
                    {
                        for (var j = 0; j < lines.Length; j++)
                        {
                            var line = lines[j];
                            if (rmaLine!.Qty == qtyEntered)
                            {
                                inoutLine = line;
                                mInOutLineId = inoutLine.M_InOutLine_ID;
                                break;
                            }
                        }

                        //	Java tests rmaLine (which is never null here) instead of inoutLine — reproduced unchanged.
                        if (rmaLine is null)
                        {
                            inoutLine = lines[0];   //	first as default
                            mInOutLineId = inoutLine.M_InOutLine_ID;
                        }
                    }
                }
                //	get Ship info

                //	Shipment Info
                if (inoutLine is not null)
                {
                    invoiceLine.setShipLine(inoutLine);     //	overwrites
                }
                else
                {
                    log.Fine("No Receipt Line");
                    //	Order Info
                    if (orderLine is not null)
                    {
                        invoiceLine.setOrderLine(orderLine);    //	overwrites
                    }
                    else
                    {
                        log.Fine("No Order Line");
                        invoiceLine.setPrice();
                        invoiceLine.setTax();
                    }

                    //RMA Info
                    if (rmaLine is not null)
                    {
                        invoiceLine.setRMALine(rmaLine);        //	overwrites
                    }
                    else
                    {
                        log.Fine("No RMA Line");
                    }
                }

                invoiceLine.SaveEx();
            }   //   if selected
        }   //  for all rows

        return true;
    }   //  saveInvoice

    /// <summary>
    /// The column headers of the selection table (Java <c>getOISColumnNames</c>).
    /// </summary>
    /// <returns>the translated column names.</returns>
    protected List<string> GetOISColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(7)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "Quantity"),
            Msg.Translate(Env.GetCtx(), "C_UOM_ID"),
            Msg.Translate(Env.GetCtx(), "M_Product_ID"),
            Msg.GetElement(Env.GetCtx(), "VendorProductNo", false),
            Msg.GetElement(Env.GetCtx(), "C_Order_ID", false),
            Msg.GetElement(Env.GetCtx(), "M_InOut_ID", false),
            Msg.GetElement(Env.GetCtx(), "M_RMA_ID", false),
        };

        return columnNames;
    }

    /// <summary>
    /// The document base type of the invoice's target document type (Java <c>getDocBaseType</c>).
    /// </summary>
    /// <returns>the document base type, or the empty string.</returns>
    protected string GetDocBaseType()
    {
        if (m_Record_ID <= 0)
        {
            return "";
        }

        //	For other
        var invoice = new MInvoice(Env.GetCtx(), m_Record_ID, null);
        //	The ported MDocType.Get is non-nullable (Java's null test guarded the cache miss).
        var docType = MDocType.Get(Env.GetCtx(), invoice.C_DocTypeTarget_ID);
        return docType.DocBaseType ?? "";
    }

    /// <summary>
    /// The business partner of the invoice, or 0 when no record is loaded (Java <c>getC_BPartner_ID</c>).
    /// </summary>
    /// <returns>the business partner id.</returns>
    protected int GetC_BPartner_ID()
    {
        if (m_Record_ID <= 0)
        {
            return 0;
        }

        //	For other
        var invoice = new MInvoice(Env.GetCtx(), m_Record_ID, null);
        //	Default
        return invoice.C_BPartner_ID;
    }

    /// <summary>
    /// Builds a <c>TO_CHAR</c> expression for a column (the unported <c>DB.TO_CHAR</c>; Java throws
    /// <c>IllegalArgumentException</c> when a required parameter is missing, then delegates to the database).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="adLanguage">the language.</param>
    /// <returns>the SQL expression.</returns>
    private static string ToChar(string columnName, int displayType, string? adLanguage)
    {
        if (columnName.Length == 0 || adLanguage is null)
        {
            throw new ArgumentException("Required parameter missing");
        }

        //	Java: DB.TO_CHAR -> s_cc.getDatabase().TO_CHAR (a NullReferenceException when no connection is configured).
        return CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
    }

    /// <summary>
    /// Rounds like Java's <c>BigDecimal.setScale(scale, ROUND_HALF_DOWN)</c>: to the nearest value, with exact halves
    /// going toward zero. .NET's <see cref="MidpointRounding"/> offers no half-down mode (the directed modes truncate
    /// instead of only breaking ties), so the exact tie is detected on the shifted value and rounded toward zero.
    /// </summary>
    /// <param name="value">the value.</param>
    /// <param name="scale">the number of decimals.</param>
    /// <returns>the rounded value.</returns>
    private static decimal SetScaleHalfDown(decimal value, int scale)
    {
        var factor = 1m;
        for (var i = 0; i < scale; i++)
        {
            factor *= 10m;
        }

        var shifted = value * factor;
        var truncated = decimal.Truncate(shifted);
        var fraction = shifted - truncated;
        if (fraction == 0.5m || fraction == -0.5m)
        {
            //	HALF_DOWN: an exact half is rounded toward zero.
            return truncated / factor;
        }

        return Math.Round(value, Math.Clamp(scale, 0, 28), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Reads a cell of the selection table (substitute for the <c>getValueAt</c> that the ported
    /// <see cref="IMiniTable"/> does not declare).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the cell value.</returns>
    /// <exception cref="NotSupportedException">when the table is not a <see cref="MiniTable"/>.</exception>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
    {
        if (miniTable is MiniTable table)
        {
            return table.GetValueAt(row, column);
        }

        throw new NotSupportedException(
            "IMiniTable.getValueAt is not declared by the ported IMiniTable; pass a MiniGrid.MiniTable.");
    }
}
