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
/// Model of the (deprecated) "Create Receipt from Order / Invoice / RMA" form: loads the candidate lines, fills the mini
/// table and creates the receipt lines. Port of <c>org.compiere.apps.form.CreateFromShipment</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CreateFromHelper</c> and is marked <c>@Deprecated</c> (FR [ 327 ]: Create-From in <c>M_InOut</c>
/// moved to a Smart Browse); the port keeps the class and repeats the deprecation. The class is the model half of the
/// form — the view <c>VCreateFromShipmentUI</c> extends it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>ArrayList&lt;KeyNamePair&gt;</c> → <see cref="List{T}"/> of <see cref="KeyNamePair"/>;
/// <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Boolean</c> → <see cref="bool"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list and a <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based
/// <c>ResultSet</c> ordinals become 0-based reader ordinals and the <c>close</c>/<c>finally</c> blocks become
/// <c>using</c> scopes. Java catches <c>SQLException</c>/<c>Exception</c>; the ported statement reports SQL failures as
/// exceptions, so the blocks catch <see cref="Exception"/> (as the port's other query builders do).</item>
/// <item><c>DB.TO_CHAR(column, displayType, AD_Language)</c> is not declared by the ported <see cref="DB"/>; the local
/// <see cref="ToChar"/> helper delegates to the configured database (the same helper <c>CreateFromInvoice</c> and
/// <c>CreateFromHelper</c> use).</item>
/// <item><c>BigDecimal.setScale(precision, ROUND_HALF_DOWN)</c> → <see cref="SetScaleHalfDown"/> and
/// <c>divide(…, 12, ROUND_HALF_UP)</c> → <see cref="DivideHalfUp"/> (the same rounding helpers as
/// <c>CreateFromInvoice</c>; .NET has no half-down mode, so the exact tie is detected and stepped toward zero).</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/>; the private
/// <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the single implementation (the same substitution
/// as <c>CreateFromInvoice</c>).</item>
/// <item>Java's generated getters/setters become the ported row properties (<c>M_AttributeSetInstance_ID</c>,
/// <c>Description</c>, <c>C_Project_ID</c>, <c>C_ProjectPhase_ID</c>, <c>C_ProjectTask_ID</c>, <c>C_Activity_ID</c>,
/// <c>C_Campaign_ID</c>, <c>AD_OrgTrx_ID</c>, <c>User1_ID</c>…<c>User4_ID</c>, <c>C_Charge_ID</c>,
/// <c>M_InOutLine_ID</c>, <c>M_RMALine_ID</c>, <c>M_Warehouse_ID</c>, <c>IsDropShip</c>) or the Java-named methods the
/// port kept (<c>MInOutLine.SetM_Product_ID</c>, <c>SetQty</c>, <c>SetQtyEntered</c>, <c>SetMovementQty</c>,
/// <c>SetC_UOM_ID</c>, <c>SetC_OrderLine_ID</c>, <c>SetM_Locator_ID</c>, <c>MInOut.SetC_Order_ID</c>,
/// <c>SetC_Invoice_ID</c>, <c>SetM_Warehouse_ID</c>, <c>MInvoiceLine.setM_InOutLine_ID</c>).</item>
/// <item><c>MInvoice.isCreditMemo</c>/<c>MRMA.getShipment</c>/<c>MProduct.getUOMPrecision</c> keep their Java names
/// (<see cref="MInvoice.isCreditMemo"/>, <see cref="MRMA.GetShipment"/>, <see cref="MProduct.GetUOMPrecision"/>);
/// <c>MRMA.isSOTrx()</c> is the generated <c>IsSOTrx</c> string property compared with <c>"Y"</c>.</item>
/// <item><c>MWarehouse.getDefaultLocator()</c> is not declared by the ported <see cref="MWarehouse"/>; the equivalent
/// ported factory is <see cref="MLocator.GetDefault(MWarehouse)"/> (implemented locally — reported as a gap).</item>
/// <item><c>X_M_Transaction.MOVEMENTTYPE_CustomerReturns</c>/<c>MOVEMENTTYPE_VendorReturns</c> are not declared by the
/// ported generated row; the private <see cref="CustomerReturns"/>/<see cref="VendorReturns"/> constants keep the Java
/// values (<c>"C+"</c>/<c>"V-"</c>) (implemented locally — reported as a gap).</item>
/// <item><c>I_M_InOut.Table_ID</c>/<c>AdempiereException</c> are the ported <see cref="I_M_InOut"/> constant and
/// <see cref="AdempiereException"/>; the logger is inherited from <see cref="CreateFromHelper"/>.</item>
/// </list>
/// <para>The class has no constant of its own and no nested type in Java. The three <c>getXxxData(…, M_Locator_ID)</c>
/// overloads only store the default locator and delegate, exactly as in Java.</para>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 327 ] - Create From for M_InOut replaced by a Smart Browse).")]
public class CreateFromShipment : CreateFromHelper
{
    /// <summary>Customer-returns movement type value (Java <c>X_M_Transaction.MOVEMENTTYPE_CustomerReturns</c>).</summary>
    private const string CustomerReturns = "C+";

    /// <summary>Vendor-returns movement type value (Java <c>X_M_Transaction.MOVEMENTTYPE_VendorReturns</c>).</summary>
    private const string VendorReturns = "V-";

    /// <summary>Loaded invoice (Java <c>m_invoice</c>).</summary>
    private MInvoice? m_invoice;

    /// <summary>Loaded RMA (Java <c>m_rma</c>).</summary>
    private MRMA? m_rma;

    /// <summary>Loaded order (Java <c>p_order</c>).</summary>
    private MOrder? p_order;

    /// <summary>Default locator of the form (Java <c>defaultLocator_ID</c>).</summary>
    private int defaultLocator_ID;

    /// <summary>Record identifier of the receipt (Java <c>m_Record_ID</c>).</summary>
    private int m_Record_ID;

    /// <summary>
    /// Validates the table and record the form was opened for (Java <c>validTable</c>).
    /// </summary>
    /// <param name="p_AD_Table_ID">the table the form is invoked from.</param>
    /// <param name="p_Record_ID">the receipt record.</param>
    /// <exception cref="AdempiereException">when the table is not <c>M_InOut</c> or the record id is not set.</exception>
    protected void ValidTable(int p_AD_Table_ID, int p_Record_ID)
    {
        //	Valid Table
        if (p_AD_Table_ID != I_M_InOut.Table_ID)
        {
            throw new AdempiereException("@AD_Table_ID@ @M_InOut_ID@ @NotFound@");
        }

        //	Valid Record Identifier
        if (p_Record_ID <= 0)
        {
            throw new AdempiereException("@SaveErrorRowNotFound@");
        }

        //	Default
        m_Record_ID = p_Record_ID;
    }

    /// <summary>
    /// Loads the customer RMAs of a business partner (Java <c>loadRMAData</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    /// <returns>the RMA id/display pairs.</returns>
    protected List<KeyNamePair> LoadRMAData(int cBPartner_ID)
    {
        var list = new List<KeyNamePair>();

        var sqlStmt = "SELECT r.M_RMA_ID, r.DocumentNo || '-' || r.Amt from M_RMA r "
            + "WHERE ISSOTRX='Y' AND r.DocStatus in ('CO', 'CL') "
            + "AND r.C_BPartner_ID=? "
            + "AND r.M_RMA_ID in (SELECT rl.M_RMA_ID FROM M_RMALine rl "
            + "WHERE rl.M_RMA_ID=r.M_RMA_ID AND rl.QtyDelivered < rl.Qty "
            + "AND rl.M_InOutLine_ID IS NOT NULL)";

        try
        {
            using var pstmt = DB.PrepareStatement(sqlStmt, new object?[] { cBPartner_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sqlStmt, e);
        }

        return list;
    }

    /// <summary>
    /// Loads the open vendor invoices of a business partner (Java <c>loadInvoiceData</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    /// <returns>the invoice id/display pairs, ordered by invoice date.</returns>
    protected List<KeyNamePair> LoadInvoiceData(int cBPartner_ID)
    {
        var list = new List<KeyNamePair>();

        var display = new StringBuilder("i.DocumentNo||' - '||")
            .Append(ToChar("DateInvoiced", DisplayType.Date, Env.GetAD_Language(Env.GetCtx())))
            .Append("|| ' - ' ||")
            .Append(ToChar("GrandTotal", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx())));
        //
        var sql = new StringBuilder("SELECT i.C_Invoice_ID,").Append(display)
            .Append(" FROM C_Invoice i "
                + "WHERE i.C_BPartner_ID=? AND i.IsSOTrx='N' AND i.DocStatus IN ('CL','CO')"
                + " AND i.C_Invoice_ID IN "
                + "(SELECT il.C_Invoice_ID FROM C_InvoiceLine il"
                + " LEFT OUTER JOIN M_MatchInv mi ON (il.C_InvoiceLine_ID=mi.C_InvoiceLine_ID) "
                + " JOIN C_Invoice i2 ON (il.C_Invoice_ID = i2.C_Invoice_ID) "
                + " WHERE i2.C_BPartner_ID=? AND i2.IsSOTrx='N' AND i2.DocStatus IN ('CL','CO') "
                + "GROUP BY il.C_Invoice_ID,mi.C_InvoiceLine_ID,il.QtyInvoiced "
                + "HAVING (il.QtyInvoiced<>SUM(mi.Qty) AND mi.C_InvoiceLine_ID IS NOT NULL)"
                + " OR mi.C_InvoiceLine_ID IS NULL) "
                + "ORDER BY i.DateInvoiced");

        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { cBPartner_ID, cBPartner_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return list;
    }

    /// <summary>
    /// Loads the open order lines (Java <c>getOrderData</c>).
    /// </summary>
    /// <param name="c_Order_ID">the order.</param>
    /// <param name="forInvoice">whether the invoice match is used instead of the receipt match.</param>
    /// <returns>the rows: selected, qty, UOM, locator, product, vendor product no, order line, receipt line, invoice
    /// line.</returns>
    protected List<List<object?>> GetOrderData(int c_Order_ID, bool forInvoice)
    {
        /**
         *  Selected        - 0
         *  Qty             - 1
         *  C_UOM_ID        - 2
         *  M_Locator_ID    - 3
         *  M_Product_ID    - 4
         *  VendorProductNo - 5
         *  OrderLine       - 6
         *  ShipmentLine    - 7
         *  InvoiceLine     - 8
         */
        log.Config("C_Order_ID=" + c_Order_ID);
        p_order = new MOrder(Env.GetCtx(), c_Order_ID, null);      //  save

        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT "
            + "l.QtyOrdered-SUM(COALESCE(m.Qty,0)),"                    //	1
            + "CASE WHEN l.QtyOrdered=0 THEN 0 ELSE l.QtyEntered/l.QtyOrdered END,"    //	2
            + " l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name),"           //	3..4
            + " p.M_Locator_ID, loc.Value, "                            // 5..6
            + " COALESCE(l.M_Product_ID,0),COALESCE(p.Name,c.Name), "   //	7..8
            + " po.VendorProductNo, "                                   // 9
            + " l.C_OrderLine_ID,l.Line "                               //	10..11
            + "FROM C_OrderLine l"
            + " LEFT OUTER JOIN M_Product_PO po ON (l.M_Product_ID = po.M_Product_ID AND l.C_BPartner_ID = po.C_BPartner_ID) "
            + " LEFT OUTER JOIN M_MatchPO m ON (l.C_OrderLine_ID=m.C_OrderLine_ID AND ");
        sql.Append(forInvoice ? "m.C_InvoiceLine_ID" : "m.M_InOutLine_ID");
        sql.Append(" IS NOT NULL)")
            .Append(" LEFT OUTER JOIN M_Product p ON (l.M_Product_ID=p.M_Product_ID)"
                + " LEFT OUTER JOIN M_Locator loc on (p.M_Locator_ID=loc.M_Locator_ID)"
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
        sql.Append(" WHERE l.C_Order_ID=? "         //	#1
            + "GROUP BY l.QtyOrdered,CASE WHEN l.QtyOrdered=0 THEN 0 ELSE l.QtyEntered/l.QtyOrdered END, "
            + "l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name), p.M_Locator_ID, loc.Value, po.VendorProductNo, "
            + "l.M_Product_ID,COALESCE(p.Name,c.Name), l.Line,l.C_OrderLine_ID "
            + "ORDER BY l.Line");
        //
        log.Finer(sql.ToString());

        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { c_Order_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>
                {
                    false,                                           //  0-Selection
                };
                var qtyOrdered = JdbcRead.GetDecimal(rs, 0) ?? 0m;
                var multiplier = JdbcRead.GetDecimal(rs, 1) ?? 0m;
                var qtyEntered = qtyOrdered * multiplier;
                line.Add(qtyEntered);  //  1-Qty
                var pp = new KeyNamePair(JdbcRead.GetInt(rs, 2), JdbcRead.GetString(rs, 3)?.Trim());
                line.Add(pp);                           //  2-UOM
                // Add locator
                line.Add(GetLocatorKeyNamePair(JdbcRead.GetInt(rs, 4))); // 3-Locator
                // Add product
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 6), JdbcRead.GetString(rs, 7));
                line.Add(pp);                           //  4-Product
                line.Add(JdbcRead.GetString(rs, 8));    // 5-VendorProductNo
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 9), JdbcRead.GetString(rs, 10));
                line.Add(pp);                           //  6-OrderLine
                line.Add(null);                         //  7-Ship
                line.Add(null);                         //  8-Invoice
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return data;
    }   //  LoadOrder

    /// <summary>
    /// Loads the RMA lines (Java <c>getRMAData</c>).
    /// </summary>
    /// <param name="m_RMA_ID">the RMA.</param>
    /// <returns>the rows: selected, qty, UOM, locator, product, vendor product no, order, RMA line, invoice line.</returns>
    protected List<List<object?>> GetRMAData(int m_RMA_ID)
    {
        m_invoice = null;
        p_order = null;
        m_rma = new MRMA(Env.GetCtx(), m_RMA_ID, null);

        var data = new List<List<object?>>();
        var sqlStmt = new StringBuilder();
        sqlStmt.Append("SELECT rl.M_RMALine_ID, rl.line, rl.Qty - rl.QtyDelivered, iol.M_Product_ID, p.Name, uom.C_UOM_ID, COALESCE(uom.UOMSymbol,uom.Name) ");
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
                var line = new List<object?>(9)
                {
                    false,                          // 0-Selection
                    JdbcRead.GetDecimal(rs, 2),     // 1-Qty
                };
                var pp = new KeyNamePair(JdbcRead.GetInt(rs, 5), JdbcRead.GetString(rs, 6));
                line.Add(pp); // 2-UOM
                line.Add(GetLocatorKeyNamePair(0));
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 3), JdbcRead.GetString(rs, 4));
                line.Add(pp); // 4-Product
                line.Add(null); //5-Vendor Product No
                line.Add(null); //6-Order
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                line.Add(pp);   //7-RMA
                line.Add(null); //8-invoice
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
    /// Loads the invoice lines (Java <c>getInvoiceData</c>).
    /// </summary>
    /// <param name="c_Invoice_ID">the invoice.</param>
    /// <returns>the rows: selected, qty, UOM, locator, product, vendor product no, order line, receipt line, invoice
    /// line.</returns>
    protected List<List<object?>> GetInvoiceData(int c_Invoice_ID)
    {
        m_invoice = new MInvoice(Env.GetCtx(), c_Invoice_ID, null); // save
        p_order = null;
        m_rma = null;

        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT " // Entered UOM
            + "l.QtyInvoiced-SUM(NVL(mi.Qty,0)),l.QtyEntered/l.QtyInvoiced,"
            + " l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name)," // 3..4
            + " p.M_Locator_ID, loc.Value, " // 5..6
            + " l.M_Product_ID,p.Name, po.VendorProductNo, l.C_InvoiceLine_ID,l.Line," // 7..11
            + " l.C_OrderLine_ID " // 12
            + " FROM C_InvoiceLine l ");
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
            .Append(" LEFT OUTER JOIN M_Locator loc on (p.M_Locator_ID=loc.M_Locator_ID)")
            .Append(" INNER JOIN C_Invoice inv ON (l.C_Invoice_ID=inv.C_Invoice_ID)")
            .Append(" LEFT OUTER JOIN M_Product_PO po ON (l.M_Product_ID = po.M_Product_ID AND inv.C_BPartner_ID = po.C_BPartner_ID)")
            .Append(" LEFT OUTER JOIN M_MatchInv mi ON (l.C_InvoiceLine_ID=mi.C_InvoiceLine_ID)")
            .Append(" WHERE l.C_Invoice_ID=? AND l.QtyInvoiced<>0 ")
            .Append("GROUP BY l.QtyInvoiced,l.QtyEntered/l.QtyInvoiced,"
                + "l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name),"
                + "p.M_Locator_ID, loc.Value, "
                + "l.M_Product_ID,p.Name, po.VendorProductNo, l.C_InvoiceLine_ID,l.Line,l.C_OrderLine_ID ")
            .Append("ORDER BY l.Line");

        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { c_Invoice_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(9)
                {
                    false, // 0-Selection
                };
                var qtyInvoiced = JdbcRead.GetDecimal(rs, 0) ?? 0m;
                var multiplier = JdbcRead.GetDecimal(rs, 1) ?? 0m;
                var qtyEntered = qtyInvoiced * multiplier;
                line.Add(qtyEntered); // 1-Qty
                var pp = new KeyNamePair(JdbcRead.GetInt(rs, 2), JdbcRead.GetString(rs, 3)?.Trim());
                line.Add(pp); // 2-UOM
                // Add locator
                line.Add(GetLocatorKeyNamePair(JdbcRead.GetInt(rs, 4))); // 3-Locator
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 6), JdbcRead.GetString(rs, 7));
                line.Add(pp); // 4-Product
                line.Add(JdbcRead.GetString(rs, 8));    // 5-VendorProductNo
                var cOrderLineId = JdbcRead.GetInt(rs, 11);
                if (rs.IsDBNull(11))
                {
                    line.Add(null); // 6-Order
                }
                else
                {
                    line.Add(new KeyNamePair(cOrderLineId, "."));
                }

                line.Add(null); // 7-Ship
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 9), JdbcRead.GetString(rs, 10));
                line.Add(pp); // 8-Invoice
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return data;
    }

    /// <summary>
    /// The locator to use for a line, falling back to the product's, the order's and the form's default (Java
    /// <c>getLocatorKeyNamePair</c>).
    /// </summary>
    /// <param name="m_Locator_ID">the line's locator, or 0.</param>
    /// <returns>the locator pair, or <see langword="null"/> when none is valid.</returns>
    protected KeyNamePair? GetLocatorKeyNamePair(int m_Locator_ID)
    {
        MLocator? locator = null;

        // Load desired Locator
        if (m_Locator_ID > 0)
        {
            locator = MLocator.Get(Env.GetCtx(), m_Locator_ID);
            // Validate warehouse
            if (locator is not null && locator.M_Warehouse_ID != GetM_Warehouse_ID())
            {
                locator = null;
            }
        }

        // Try to use default locator from Order Warehouse
        if (locator is null && p_order is not null && p_order.M_Warehouse_ID == GetM_Warehouse_ID())
        {
            var wh = MWarehouse.Get(Env.GetCtx(), p_order.M_Warehouse_ID);
            if (wh is not null)
            {
                //	Java: wh.getDefaultLocator() — the ported equivalent is MLocator.GetDefault(MWarehouse).
                locator = MLocator.GetDefault(wh);
            }
        }

        // Try to get from locator field
        if (locator is null && defaultLocator_ID > 0)
        {
            locator = MLocator.Get(Env.GetCtx(), defaultLocator_ID);
        }

        // Validate Warehouse
        if (locator is null || locator.M_Warehouse_ID != GetM_Warehouse_ID())
        {
            var warehouse = MWarehouse.Get(Env.GetCtx(), GetM_Warehouse_ID());
            locator = warehouse is null ? null : MLocator.GetDefault(warehouse);
        }

        KeyNamePair? pp = null;
        if (locator is not null)
        {
            pp = new KeyNamePair(locator.GetID(), locator.Value);
        }

        return pp;
    }

    /// <summary>
    /// Configures the mini table's columns (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    protected virtual void ConfigureMiniTable(IMiniTable miniTable)
    {
        miniTable.SetColumnClass(0, typeof(bool), false);       //  Selection
        miniTable.SetColumnClass(1, typeof(decimal), false);    //  Qty
        miniTable.SetColumnClass(2, typeof(string), true);      //  UOM
        miniTable.SetColumnClass(3, typeof(string), false);     //  Locator
        miniTable.SetColumnClass(4, typeof(string), true);      //  Product
        miniTable.SetColumnClass(5, typeof(string), true);      //  VendorProductNo
        miniTable.SetColumnClass(6, typeof(string), true);      //  Order
        miniTable.SetColumnClass(7, typeof(string), true);      //  Ship
        miniTable.SetColumnClass(8, typeof(string), true);      //  Invoice

        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>
    /// Creates the receipt lines for the selected table rows (Java <c>save</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>whether the lines and the header were saved.</returns>
    public bool Save(IMiniTable miniTable, string? trxName)
    {
        var m_Locator_ID = defaultLocator_ID;
        if (m_Locator_ID == 0)
        {
            return false;
        }

        // Get Shipment
        var inout = new MInOut(Env.GetCtx(), m_Record_ID, trxName);
        log.Config(inout + ", C_Locator_ID=" + m_Locator_ID);

        // Lines
        for (var i = 0; i < miniTable.GetRowCount(); i++)
        {
            if (GetValueAt(miniTable, i, 0) is bool selected && selected)
            {
                // variable values
                var qtyEntered = (decimal?)GetValueAt(miniTable, i, 1) ?? 0m;   // Qty
                var pp = GetValueAt(miniTable, i, 2) as KeyNamePair;            // UOM
                var c_UOM_ID = pp?.Key ?? 0;
                pp = GetValueAt(miniTable, i, 3) as KeyNamePair;                // Locator
                // If a locator is specified on the product, choose that otherwise default locator
                m_Locator_ID = pp is not null && pp.Key != 0 ? pp.Key : defaultLocator_ID;

                pp = GetValueAt(miniTable, i, 4) as KeyNamePair;                // Product
                var m_Product_ID = pp?.Key ?? 0;
                var c_OrderLine_ID = 0;
                pp = GetValueAt(miniTable, i, 6) as KeyNamePair;                // OrderLine
                if (pp is not null)
                {
                    c_OrderLine_ID = pp.Key;
                }

                var m_RMALine_ID = 0;
                pp = GetValueAt(miniTable, i, 7) as KeyNamePair;                // RMA
                // If we have RMA
                if (pp is not null)
                {
                    m_RMALine_ID = pp.Key;
                }

                var c_InvoiceLine_ID = 0;
                MInvoiceLine? il = null;
                pp = GetValueAt(miniTable, i, 8) as KeyNamePair;                // InvoiceLine
                if (pp is not null)
                {
                    c_InvoiceLine_ID = pp.Key;
                }

                if (c_InvoiceLine_ID != 0)
                {
                    il = new MInvoiceLine(Env.GetCtx(), c_InvoiceLine_ID, trxName);
                }

                //	Precision of Qty UOM
                var precision = 2;
                if (m_Product_ID != 0)
                {
                    var product = MProduct.Get(Env.GetCtx(), m_Product_ID);
                    precision = product?.GetUOMPrecision() ?? 2;	//	Java dereferenced it; a missing product keeps the default scale
                }

                qtyEntered = SetScaleHalfDown(qtyEntered, precision);
                //
                log.Fine("Line QtyEntered=" + qtyEntered
                    + ", Product=" + m_Product_ID
                    + ", OrderLine=" + c_OrderLine_ID + ", InvoiceLine=" + c_InvoiceLine_ID);

                //	Credit Memo - negative Qty
                if (m_invoice is not null && m_invoice.isCreditMemo())
                {
                    qtyEntered = -qtyEntered;
                }

                //	Create new InOut Line
                var iol = new MInOutLine(inout);
                iol.SetM_Product_ID(m_Product_ID, c_UOM_ID); //	Line UOM
                iol.SetQty(qtyEntered);                     //	Movement/Entered
                //
                MOrderLine? ol = null;
                MRMALine? rmal = null;
                if (c_OrderLine_ID != 0)
                {
                    iol.SetC_OrderLine_ID(c_OrderLine_ID);
                    ol = new MOrderLine(Env.GetCtx(), c_OrderLine_ID, trxName);
                    if (ol.QtyEntered != ol.QtyOrdered)
                    {
                        iol.SetMovementQty(DivideHalfUp(qtyEntered * (ol.QtyOrdered ?? 0m), ol.QtyEntered ?? 0m));
                        iol.SetC_UOM_ID(ol.C_UOM_ID);
                    }

                    iol.M_AttributeSetInstance_ID = ol.M_AttributeSetInstance_ID;
                    iol.Description = ol.Description;
                    //
                    iol.C_Project_ID = ol.C_Project_ID;
                    iol.C_ProjectPhase_ID = ol.C_ProjectPhase_ID;
                    iol.C_ProjectTask_ID = ol.C_ProjectTask_ID;
                    iol.C_Activity_ID = ol.C_Activity_ID;
                    iol.C_Campaign_ID = ol.C_Campaign_ID;
                    iol.AD_OrgTrx_ID = ol.AD_OrgTrx_ID;
                    iol.User1_ID = ol.User1_ID;
                    iol.User2_ID = ol.User2_ID;
                    iol.User3_ID = ol.User3_ID;
                    iol.User4_ID = ol.User4_ID;
                }
                else if (il is not null)
                {
                    if (il.QtyEntered != il.QtyInvoiced)
                    {
                        iol.SetQtyEntered(DivideHalfUp(qtyEntered * (il.QtyInvoiced ?? 0m), il.QtyEntered ?? 0m));
                        iol.SetC_UOM_ID(il.C_UOM_ID);
                    }

                    iol.Description = il.Description;
                    iol.C_Project_ID = il.C_Project_ID;
                    iol.C_ProjectPhase_ID = il.C_ProjectPhase_ID;
                    iol.C_ProjectTask_ID = il.C_ProjectTask_ID;
                    iol.C_Activity_ID = il.C_Activity_ID;
                    iol.C_Campaign_ID = il.C_Campaign_ID;
                    iol.AD_OrgTrx_ID = il.AD_OrgTrx_ID;
                    iol.User1_ID = il.User1_ID;
                    iol.User2_ID = il.User2_ID;
                    iol.User3_ID = il.User3_ID;
                    iol.User4_ID = il.User4_ID;
                }
                else if (m_RMALine_ID != 0)
                {
                    rmal = new MRMALine(Env.GetCtx(), m_RMALine_ID, trxName);
                    iol.M_RMALine_ID = m_RMALine_ID;
                    iol.SetQtyEntered(qtyEntered);
                    iol.Description = rmal.Description;
                    iol.M_AttributeSetInstance_ID = rmal.GetM_AttributeSetInstance_ID();
                    iol.C_Project_ID = rmal.GetC_Project_ID();
                    iol.C_ProjectPhase_ID = rmal.GetC_ProjectPhase_ID();
                    iol.C_ProjectTask_ID = rmal.GetC_ProjectTask_ID();
                    iol.C_Activity_ID = rmal.GetC_Activity_ID();
                    iol.AD_OrgTrx_ID = rmal.GetAD_OrgTrx_ID();
                    iol.User1_ID = rmal.GetUser1_ID();
                    iol.User2_ID = rmal.GetUser2_ID();
                    iol.User3_ID = rmal.GetUser3_ID();
                    iol.User4_ID = rmal.GetUser4_ID();
                }

                //	Charge
                if (m_Product_ID == 0)
                {
                    if (ol is not null && ol.C_Charge_ID != 0)           //	from order
                    {
                        iol.C_Charge_ID = ol.C_Charge_ID;
                    }
                    else if (il is not null && il.C_Charge_ID != 0)      //	from invoice
                    {
                        iol.C_Charge_ID = il.C_Charge_ID;
                    }
                    else if (rmal is not null && rmal.C_Charge_ID != 0)  // from rma
                    {
                        iol.C_Charge_ID = rmal.C_Charge_ID;
                    }
                }

                // Set locator
                iol.SetM_Locator_ID(m_Locator_ID);
                if (!iol.Save(trxName))
                {
                    log.Log(LogLevel.Severe, "Line NOT created #" + i);
                }
                //	Create Invoice Line Link
                else if (il is not null)
                {
                    il.setM_InOutLine_ID(iol.M_InOutLine_ID);
                    il.SaveEx();
                }
            }   //   if selected
        }   //  for all rows

        /**
         *  Update Header
         *  - if linked to another order/invoice/rma - remove link
         *  - if no link set it
         */
        if (p_order is not null && p_order.C_Order_ID != 0)
        {
            inout.SetC_Order_ID(p_order.C_Order_ID);
            inout.AD_OrgTrx_ID = p_order.AD_OrgTrx_ID;
            inout.C_Project_ID = p_order.C_Project_ID;
            inout.C_Campaign_ID = p_order.C_Campaign_ID;
            inout.C_Activity_ID = p_order.C_Activity_ID;
            inout.User1_ID = p_order.User1_ID;
            inout.User2_ID = p_order.User2_ID;
            inout.User3_ID = p_order.User3_ID;
            inout.User4_ID = p_order.User4_ID;

            if (p_order.IsDropShip == "Y")
            {
                inout.SetM_Warehouse_ID(p_order.M_Warehouse_ID);
                inout.IsDropShip = p_order.IsDropShip;
                inout.DropShip_BPartner_ID = p_order.DropShip_BPartner_ID;
                inout.DropShip_Location_ID = p_order.DropShip_Location_ID;
                inout.DropShip_User_ID = p_order.DropShip_User_ID;
            }
        }

        if (m_invoice is not null && m_invoice.C_Invoice_ID != 0)
        {
            if (inout.C_Order_ID == 0)
            {
                inout.SetC_Order_ID(m_invoice.C_Order_ID);
            }

            inout.SetC_Invoice_ID(m_invoice.C_Invoice_ID);
            inout.AD_OrgTrx_ID = m_invoice.AD_OrgTrx_ID;
            inout.C_Project_ID = m_invoice.C_Project_ID;
            inout.C_Campaign_ID = m_invoice.C_Campaign_ID;
            inout.C_Activity_ID = m_invoice.C_Activity_ID;
            inout.User1_ID = m_invoice.User1_ID;
            inout.User2_ID = m_invoice.User2_ID;
            inout.User3_ID = m_invoice.User3_ID;
            inout.User4_ID = m_invoice.User4_ID;
        }

        if (m_rma is not null && m_rma.M_RMA_ID != 0)
        {
            var originalIO = m_rma.GetShipment();
            inout.IsSOTrx = m_rma.IsSOTrx == "Y" ? "Y" : "N";
            inout.SetC_Order_ID(0);
            inout.SetC_Invoice_ID(0);
            inout.M_RMA_ID = m_rma.M_RMA_ID;
            inout.AD_OrgTrx_ID = originalIO?.AD_OrgTrx_ID ?? 0;
            inout.C_Project_ID = originalIO?.C_Project_ID ?? 0;
            inout.C_Campaign_ID = originalIO?.C_Campaign_ID ?? 0;
            inout.C_Activity_ID = originalIO?.C_Activity_ID ?? 0;
            inout.User1_ID = originalIO?.User1_ID ?? 0;
            inout.User2_ID = originalIO?.User2_ID ?? 0;
            inout.User3_ID = originalIO?.User3_ID ?? 0;
            inout.User4_ID = originalIO?.User4_ID ?? 0;
        }

        inout.SaveEx();
        return true;
    }   //  saveInvoice

    /// <summary>
    /// Headers of the selection table (Java <c>getOISColumnNames</c>).
    /// </summary>
    /// <returns>the headers.</returns>
    protected List<string> GetOISColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(9)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "Quantity"),
            Msg.Translate(Env.GetCtx(), "C_UOM_ID"),
            Msg.Translate(Env.GetCtx(), "M_Locator_ID"),
            Msg.Translate(Env.GetCtx(), "M_Product_ID"),
            Msg.GetElement(Env.GetCtx(), "VendorProductNo", false),
            Msg.GetElement(Env.GetCtx(), "C_Order_ID", false),
            Msg.GetElement(Env.GetCtx(), "M_RMA_ID", false),
            Msg.GetElement(Env.GetCtx(), "C_Invoice_ID", false),
        };

        return columnNames;
    }

    /// <summary>
    /// Stores the default locator and loads the order (Java <c>getOrderData(int, boolean, int)</c>).
    /// </summary>
    /// <param name="c_Order_ID">the order.</param>
    /// <param name="forInvoice">whether the invoice match is used.</param>
    /// <param name="m_Locator_ID">the default locator.</param>
    /// <returns>the rows.</returns>
    protected List<List<object?>> GetOrderData(int c_Order_ID, bool forInvoice, int m_Locator_ID)
    {
        defaultLocator_ID = m_Locator_ID;
        return GetOrderData(c_Order_ID, forInvoice);
    }

    /// <summary>
    /// Stores the default locator and loads the RMA (Java <c>getRMAData(int, int)</c>).
    /// </summary>
    /// <param name="m_RMA_ID">the RMA.</param>
    /// <param name="m_Locator_ID">the default locator.</param>
    /// <returns>the rows.</returns>
    protected List<List<object?>> GetRMAData(int m_RMA_ID, int m_Locator_ID)
    {
        defaultLocator_ID = m_Locator_ID;
        return GetRMAData(m_RMA_ID);
    }

    /// <summary>
    /// Stores the default locator and loads the invoice (Java <c>getInvoiceData(int, int)</c>).
    /// </summary>
    /// <param name="c_Invoice_ID">the invoice.</param>
    /// <param name="m_Locator_ID">the default locator.</param>
    /// <returns>the rows.</returns>
    protected List<List<object?>> GetInvoiceData(int c_Invoice_ID, int m_Locator_ID)
    {
        defaultLocator_ID = m_Locator_ID;
        return GetInvoiceData(c_Invoice_ID);
    }

    /// <summary>
    /// Warehouse of the receipt the form was opened for (Java <c>getM_Warehouse_ID</c>).
    /// </summary>
    /// <returns>the warehouse, or 0.</returns>
    protected int GetM_Warehouse_ID()
    {
        if (m_Record_ID <= 0)
        {
            return 0;
        }

        //	For other
        var inOut = new MInOut(Env.GetCtx(), m_Record_ID, null);
        //	Default
        return inOut.M_Warehouse_ID;
    }

    /// <summary>
    /// Business partner of the receipt the form was opened for (Java <c>getC_BPartner_ID</c>).
    /// </summary>
    /// <returns>the partner, or 0.</returns>
    protected int GetC_BPartner_ID()
    {
        if (m_Record_ID <= 0)
        {
            return 0;
        }

        //	For other
        var inOut = new MInOut(Env.GetCtx(), m_Record_ID, null);
        //	Default
        return inOut.C_BPartner_ID;
    }

    /// <summary>
    /// Whether the receipt is a customer or vendor return (Java <c>isRMA</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    protected bool IsRMA()
    {
        if (m_Record_ID <= 0)
        {
            return false;
        }

        //	For other
        var inOut = new MInOut(Env.GetCtx(), m_Record_ID, null);
        //	Default
        return inOut.MovementType is not null
               && (string.Equals(inOut.MovementType, CustomerReturns, StringComparison.Ordinal)
                   || string.Equals(inOut.MovementType, VendorReturns, StringComparison.Ordinal));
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

    /// <summary>
    /// Rounds like Java's <c>BigDecimal.setScale(scale, ROUND_HALF_DOWN)</c>: to the nearest value, with exact halves
    /// going toward zero.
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
    /// Divides and rounds like Java's <c>divide(divisor, 12, ROUND_HALF_UP)</c>.
    /// </summary>
    /// <param name="value">the dividend.</param>
    /// <param name="divisor">the divisor.</param>
    /// <returns>the quotient rounded to 12 decimals, or 0 when the divisor is 0.</returns>
    private static decimal DivideHalfUp(decimal value, decimal divisor)
        => divisor == 0m ? 0m : Math.Round(value / divisor, 12, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Formats a column through the database (substitute for the unported <c>DB.TO_CHAR</c>).
    /// </summary>
    /// <param name="columnName">the column or expression.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="adLanguage">the language.</param>
    /// <returns>the SQL fragment.</returns>
    private static string ToChar(string columnName, int displayType, string? adLanguage)
    {
        if (columnName.Length == 0 || adLanguage is null)
        {
            throw new ArgumentException("Required parameter missing");
        }

        //	Java: DB.TO_CHAR -> s_cc.getDatabase().TO_CHAR (a NullReferenceException when no connection is configured).
        return CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
    }
}
