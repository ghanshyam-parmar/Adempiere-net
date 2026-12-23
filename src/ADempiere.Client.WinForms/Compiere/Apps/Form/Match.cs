using System.Text;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Manual matching model: builds the "to be matched" / "matching" queries of the match form and creates the
/// <c>M_MatchInv</c>/<c>M_MatchPO</c> records for the selected pairs. Port of <c>org.compiere.apps.form.Match</c>.
/// </summary>
/// <remarks>
/// <para>Java is an abstract-free form model (no Swing type at all) that <c>VMatch</c> drives: the view passes the two
/// mini tables and the search parameters in, the model appends the where clause to its own <c>m_sql</c> choice and loads
/// the tables. The port keeps that split, the same fields, the same nine column indexes and the same SQL text.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Integer</c> → <see cref="int"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/>.</item>
/// <item><c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, so Java's big-decimal zero is written as
/// <c>0m</c> (the same substitution the ported <c>Allocation</c>/<c>PayPrint</c> use).</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/> (Java declares it,
/// the port declares only the setter): the private <see cref="GetValueAt"/> helper casts to the ported
/// <see cref="MiniTable"/>, exactly as <c>Allocation</c> and <c>CreateFromShipment</c> do.</item>
/// <item>Java's <c>Optional&lt;BigDecimal&gt;</c> arithmetic in <see cref="CmdProcess"/> becomes nullable
/// <see cref="decimal"/> arithmetic (<c>qty ?? 0m</c>, <c>totalQty is { } remaining</c>), which is the same "absent
/// means zero" logic.</item>
/// <item>Java's unguarded <c>(KeyNamePair)table.getValueAt(...)</c> casts would throw on an empty cell. The port tests for
/// <see langword="null"/> and skips the row (logging the skip) instead of letting a
/// <see cref="NullReferenceException"/> escape, because a WinForms cell can legitimately be empty while the grid is
/// being filled.</item>
/// <item><c>DB.createStatement()</c>/<c>stmt.executeQuery(sql)</c> → <see cref="DB.PrepareStatement(string,string?)"/>
/// and <see cref="SqlStatement.ExecuteReader"/> with <c>using</c>, i.e. the same statement-plus-reader pair; the port has
/// no unparameterised <c>Statement</c>.</item>
/// <item><c>Trx.createTrxName</c>/<c>Trx.get</c>/<c>commit</c>/<c>rollback</c>/<c>close</c> → the ported
/// <see cref="Trx"/> methods; <see cref="Trx.Get"/> can return <see langword="null"/> (as in Java), so the row is skipped
/// when no transaction is available.</item>
/// <item><c>match.getC_InvoiceLine().getC_Invoice()</c>/<c>match.getM_InOutLine().getM_InOut()</c> are private PO
/// navigations in the ported <see cref="MMatchInv"/>; the cancelled/voided test therefore uses the invoice and shipment
/// headers the matching record was built from (<c>iLine.getParent()</c> / <c>sLine.GetParent()</c>), which are the same
/// two documents.</item>
/// <item><c>sLine.getParent().getC_DocType().getDocBaseType()</c> → <see cref="MDocType.Get"/> on the header's
/// <c>C_DocType_ID</c> (the ported documents do not keep a <c>C_DocType</c> navigation property).</item>
/// <item><c>PO.get_ID()</c> → <see cref="PO.GetID()"/> (that is the port's name for the same accessor).</item>
/// <item><c>MProduct.isStocked()</c> → <see cref="MProduct.IsStockedProduct"/>, which is the same
/// <c>IsStocked='Y' &amp;&amp; IsItem()</c> test.</item>
/// <item>Java's <c>String ignoreError = DocumentEngine.postImmediate(...)</c> discards the returned error text; the port
/// discards it explicitly with <c>_ =</c> and logs nothing, as in Java.</item>
/// </list>
/// <para>The class has five constants that Java keeps as <c>private static final</c> (<see cref="MATCH_INVOICE"/>,
/// <see cref="MATCH_SHIPMENT"/>, <see cref="MATCH_ORDER"/>, <see cref="MODE_NOTMATCHED"/>, <see cref="MODE_MATCHED"/>)
/// and seven column indexes, kept as constants with the same values. It has no nested type.</para>
/// </remarks>
public class Match
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Match));

    /// <summary>Match options: invoice, shipment, order (Java <c>m_matchOptions</c>).</summary>
    private readonly string[] m_matchOptions =
    [
        Msg.GetElement(Env.GetCtx(), "C_Invoice_ID", false),
        Msg.GetElement(Env.GetCtx(), "M_InOut_ID", false),
        Msg.GetElement(Env.GetCtx(), "C_Order_ID", false),
    ];

    /// <summary>Match from invoice (Java <c>MATCH_INVOICE</c>).</summary>
    private const int MATCH_INVOICE = 0;

    /// <summary>Match from shipment (Java <c>MATCH_SHIPMENT</c>).</summary>
    private const int MATCH_SHIPMENT = 1;

    /// <summary>Match from order (Java <c>MATCH_ORDER</c>).</summary>
    private const int MATCH_ORDER = 2;

    /// <summary>Show the not-matched records (Java <c>MODE_NOTMATCHED</c>).</summary>
    private const int MODE_NOTMATCHED = 0;

    /// <summary>Show the matched records (Java <c>MODE_MATCHED</c>).</summary>
    private const int MODE_MATCHED = 1;

    /// <summary>Business partner column index (Java <c>I_BPartner</c>).</summary>
    private const int I_BPartner = 3;

    /// <summary>Document line column index (Java <c>I_Line</c>).</summary>
    private const int I_Line = 4;

    /// <summary>Product column index (Java <c>I_Product</c>).</summary>
    private const int I_Product = 5;

    /// <summary>Quantity column index (Java <c>I_QTY</c>).</summary>
    private const int I_QTY = 6;

    /// <summary>Matched-quantity column index (Java <c>I_MATCHED</c>).</summary>
    private const int I_MATCHED = 7;

    /// <summary>Organisation column index (Java <c>I_Org</c>).</summary>
    private const int I_Org = 8;

    /// <summary>The query being built (Java <c>m_sql</c>).</summary>
    private StringBuilder? m_sql;

    /// <summary>The date column of the displayed table (Java <c>m_dateColumn</c>).</summary>
    private string m_dateColumn = string.Empty;

    /// <summary>The quantity column of the displayed table (Java <c>m_qtyColumn</c>).</summary>
    private string m_qtyColumn = string.Empty;

    /// <summary>The group-by/having clause of the displayed table (Java <c>m_groupBy</c>).</summary>
    private string m_groupBy = string.Empty;

    /// <summary>The line-id column used by the order query (Java <c>m_linetype</c>).</summary>
    private StringBuilder? m_linetype;

    /// <summary>
    /// The possible "match to" options for a "match from" selection (Java <c>cmd_matchFrom</c>).
    /// </summary>
    /// <param name="selection">the selected "match from" option text.</param>
    /// <returns>the options the "match to" combo offers.</returns>
    protected List<string> CmdMatchFrom(string? selection)
    {
        var vector = new List<string>(2);
        if (selection == m_matchOptions[MATCH_INVOICE])
        {
            vector.Add(m_matchOptions[MATCH_SHIPMENT]);
        }
        else if (selection == m_matchOptions[MATCH_ORDER])
        {
            vector.Add(m_matchOptions[MATCH_SHIPMENT]);
        }
        else //	shipment
        {
            vector.Add(m_matchOptions[MATCH_INVOICE]);
            vector.Add(m_matchOptions[MATCH_ORDER]);
        }

        return vector;
    }

    /// <summary>
    /// Performs the search for the "to be matched" table (Java <c>cmd_search</c>): creates the SQL and loads the table.
    /// </summary>
    /// <param name="xMatchedTable">the table to fill.</param>
    /// <param name="display">the "match from" index (see the <c>MATCH_*</c> constants).</param>
    /// <param name="matchToString">the selected "match to" option text.</param>
    /// <param name="product">the product filter, or <see langword="null"/>.</param>
    /// <param name="vendor">the business partner filter, or <see langword="null"/>.</param>
    /// <param name="from">the date-from filter, or <see langword="null"/>.</param>
    /// <param name="to">the date-to filter, or <see langword="null"/>.</param>
    /// <param name="matched">whether matched (rather than not-matched) records are searched.</param>
    /// <returns>the filled table.</returns>
    protected IMiniTable CmdSearch(IMiniTable xMatchedTable, int display, string? matchToString,
        int? product, int? vendor, DateTime? from, DateTime? to, bool matched)
    {
        //	** Create SQL **
        var matchToType = MATCH_INVOICE;
        if (matchToString == m_matchOptions[MATCH_SHIPMENT])
        {
            matchToType = MATCH_SHIPMENT;
        }
        else if (matchToString == m_matchOptions[MATCH_ORDER])
        {
            matchToType = MATCH_ORDER;
        }

        TableInit(display, matchToType, matched); //	sets m_sql

        //	** Add Where Clause **
        //	Product
        if (product is not null)
        {
            m_sql!.Append(" AND lin.M_Product_ID=").Append(product.Value);
        }

        //	BPartner
        if (vendor is not null)
        {
            m_sql!.Append(" AND hdr.C_BPartner_ID=").Append(vendor.Value);
        }

        //	Date
        if (from is not null && to is not null)
        {
            m_sql!.Append(" AND ").Append(m_dateColumn).Append(" BETWEEN ")
                .Append(DB.To_Date(from.Value)).Append(" AND ").Append(DB.To_Date(to.Value));
        }
        else if (from is not null)
        {
            m_sql!.Append(" AND ").Append(m_dateColumn).Append(" >= ").Append(DB.To_Date(from.Value));
        }
        else if (to is not null)
        {
            m_sql!.Append(" AND ").Append(m_dateColumn).Append(" <= ").Append(DB.To_Date(to.Value));
        }

        //	** Load Table **
        TableLoad(xMatchedTable);
        return xMatchedTable;
    }

    /// <summary>
    /// Matches the selected rows: creates one matching record per selected "matched to" row (Java <c>cmd_process</c>).
    /// </summary>
    /// <param name="xMatchedTable">the "to be matched" table.</param>
    /// <param name="xMatchedToTable">the "matching" table.</param>
    /// <param name="matchMode">the match mode (<c>MODE_NOTMATCHED</c> or <c>MODE_MATCHED</c>).</param>
    /// <param name="matchFrom">the "match from" index.</param>
    /// <param name="matchTo">the "match to" option text.</param>
    /// <param name="m_xMatched">the quantity still to match.</param>
    protected void CmdProcess(IMiniTable xMatchedTable, IMiniTable xMatchedToTable, int matchMode, int matchFrom,
        object? matchTo, decimal m_xMatched)
    {
        log.Config("");

        //	Matched From
        var matchedRow = xMatchedTable.GetSelectedRow();
        if (matchedRow < 0)
        {
            return;
        }

        if (GetValueAt(xMatchedTable, matchedRow, I_Line) is not KeyNamePair lineMatched)
        {
            log.Warning("No line in the selected row " + matchedRow);
            return;
        }

        if (GetValueAt(xMatchedTable, matchedRow, I_Product) is not KeyNamePair product)
        {
            log.Warning("No product in the selected row " + matchedRow);
            return;
        }

        decimal? totalQty = m_xMatched;

        //	Matched To
        for (var row = 0; row < xMatchedToTable.GetRowCount(); row++)
        {
            if (GetValueAt(xMatchedToTable, row, 0) is not IDColumn id || !id.IsSelected())
            {
                continue;
            }

            //	need to be the same product
            if (GetValueAt(xMatchedToTable, row, I_Product) is not KeyNamePair productCompare
                || product.Key != productCompare.Key)
            {
                continue;
            }

            if (GetValueAt(xMatchedToTable, row, I_Line) is not KeyNamePair lineMatchedTo)
            {
                continue;
            }

            //	Qty
            decimal? qty = null;
            var docQty = ToDecimal(GetValueAt(xMatchedToTable, row, I_QTY));
            var matchedQty = ToDecimal(GetValueAt(xMatchedToTable, row, I_MATCHED));

            if (matchMode == MODE_NOTMATCHED)
            {
                qty = docQty; //	doc
            }

            qty = (qty ?? 0m) - (matchedQty ?? 0m);

            if (qty is { } candidate && candidate > (totalQty ?? 0m))
            {
                qty = totalQty;
            }

            if (totalQty is { } remaining)
            {
                totalQty = remaining - (qty ?? 0m);
            }

            //	Invoice or PO
            var invoice = true;
            if (matchFrom == MATCH_ORDER || Equals(matchTo, m_matchOptions[MATCH_ORDER]))
            {
                invoice = false;
            }

            //	Get Shipment_ID
            int M_InOutLine_ID;
            int Line_ID;
            if (matchFrom == MATCH_SHIPMENT)
            {
                M_InOutLine_ID = lineMatched.Key; //	upper table
                Line_ID = lineMatchedTo.Key;
            }
            else
            {
                M_InOutLine_ID = lineMatchedTo.Key; //	lower table
                Line_ID = lineMatched.Key;
            }

            //	Create it
            var innerTrxName = Trx.CreateTrxName("Match");
            var innerTrx = Trx.Get(innerTrxName, true);
            if (innerTrx is null)
            {
                log.Warning("No transaction for " + innerTrxName);
                continue;
            }

            if (CreateMatchRecord(invoice, M_InOutLine_ID, Line_ID, qty ?? 0m, innerTrxName))
            {
                innerTrx.Commit();
            }
            else
            {
                innerTrx.Rollback();
            }

            innerTrx.Close();
        }

        //	requery
    }

    /// <summary>
    /// Performs the search for the "matching" table of the selected "to be matched" row (Java <c>cmd_searchTo</c>).
    /// </summary>
    /// <param name="xMatchedTable">the "to be matched" table.</param>
    /// <param name="xMatchedToTable">the table to fill.</param>
    /// <param name="displayString">the selected "match to" option text.</param>
    /// <param name="matchToType">the "match from" index.</param>
    /// <param name="sameBPartner">whether the business partner must be the same.</param>
    /// <param name="sameProduct">whether the product must be the same.</param>
    /// <param name="sameQty">whether the quantity must be the same.</param>
    /// <param name="matched">whether matched (rather than not-matched) records are searched.</param>
    /// <returns>the filled table.</returns>
    protected IMiniTable CmdSearchTo(IMiniTable xMatchedTable, IMiniTable xMatchedToTable, string? displayString,
        int matchToType, bool sameBPartner, bool sameProduct, bool sameQty, bool matched)
    {
        var row = xMatchedTable.GetSelectedRow();
        log.Config("Row=" + row);
        if (row < 0)
        {
            //	Java read the cell of row -1 and threw; the port leaves the table unchanged (the view already clears it).
            log.Warning("No selected row");
            return xMatchedToTable;
        }

        //	** Create SQL **
        var display = MATCH_INVOICE;
        if (displayString == m_matchOptions[MATCH_SHIPMENT])
        {
            display = MATCH_SHIPMENT;
        }
        else if (displayString == m_matchOptions[MATCH_ORDER])
        {
            display = MATCH_ORDER;
        }

        TableInit(display, matchToType, matched); //	sets m_sql

        //	** Add Where Clause **
        if (GetValueAt(xMatchedTable, row, I_BPartner) is not KeyNamePair bPartner
            || GetValueAt(xMatchedTable, row, I_Product) is not KeyNamePair product)
        {
            log.Warning("No business partner/product in the selected row " + row);
            return xMatchedToTable;
        }

        log.Fine("BPartner=" + bPartner + " - Product=" + product);
        //
        if (sameBPartner)
        {
            m_sql!.Append(" AND hdr.C_BPartner_ID=").Append(bPartner.Key);
        }

        if (sameProduct)
        {
            m_sql!.Append(" AND lin.M_Product_ID=").Append(product.Key);
        }

        //	calculate qty
        var docQty = ToDecimal(GetValueAt(xMatchedTable, row, I_QTY));
        if (sameQty)
        {
            m_sql!.Append(" AND ").Append(m_qtyColumn).Append('=').Append(docQty ?? 0m);
        }

        //	** Load Table **
        TableLoad(xMatchedToTable);
        return xMatchedToTable;
    }

    /// <summary>
    /// Initialises the table access: creates the SQL, the date/quantity columns and the group-by clause
    /// (Java <c>tableInit</c>).
    /// <para>The driving table is "hdr" (e.g. for <c>hdr.C_BPartner_ID=..</c>), the line table is "lin" (e.g. for
    /// <c>lin.M_Product_ID=..</c>). The SQL depends on the match mode: matched lists all fully or partially matched
    /// records, not matched lists the records that are not fully matched.</para>
    /// </summary>
    /// <param name="display">the displayed table (see the <c>MATCH_*</c> constants).</param>
    /// <param name="matchToType">the matching table (see the <c>MATCH_*</c> constants).</param>
    /// <param name="matched">whether matched (rather than not-matched) records are selected.</param>
    protected void TableInit(int display, int matchToType, bool matched)
    {
        log.Config("Display=" + m_matchOptions[display]
            + ", MatchTo=" + m_matchOptions[matchToType]
            + ", Matched=" + matched);

        m_sql = new StringBuilder();
        if (display == MATCH_INVOICE)
        {
            m_dateColumn = "hdr.DateInvoiced";
            m_qtyColumn = "lin.QtyInvoiced";
            m_sql.Append("SELECT hdr.C_Invoice_ID,hdr.DocumentNo, hdr.DateInvoiced, bp.Name,hdr.C_BPartner_ID,"
                + " lin.Line,lin.C_InvoiceLine_ID, p.Name,lin.M_Product_ID,"
                + " lin.QtyInvoiced,SUM(NVL(mi.Qty,0)), org.Name, hdr.AD_Org_ID "
                + "FROM C_Invoice hdr"
                + " INNER JOIN AD_Org org ON (hdr.AD_Org_ID=org.AD_Org_ID)"
                + " INNER JOIN C_BPartner bp ON (hdr.C_BPartner_ID=bp.C_BPartner_ID)"
                + " INNER JOIN C_InvoiceLine lin ON (hdr.C_Invoice_ID=lin.C_Invoice_ID)"
                + " INNER JOIN M_Product p ON (lin.M_Product_ID=p.M_Product_ID)"
                + " INNER JOIN C_DocType dt ON (hdr.C_DocType_ID=dt.C_DocType_ID AND dt.DocBaseType IN ('API','APC'))"
                + " FULL JOIN M_MatchInv mi ON (lin.C_InvoiceLine_ID=mi.C_InvoiceLine_ID) "
                + "WHERE hdr.DocStatus IN ('CO','CL')");
            m_groupBy = " GROUP BY hdr.C_Invoice_ID,hdr.DocumentNo,hdr.DateInvoiced,bp.Name,hdr.C_BPartner_ID,"
                + " lin.Line,lin.C_InvoiceLine_ID,p.Name,lin.M_Product_ID,lin.QtyInvoiced, org.Name, hdr.AD_Org_ID "
                + "HAVING "
                + (matched ? "0" : "lin.QtyInvoiced")
                + "<>SUM(NVL(mi.Qty,0))";
        }
        else if (display == MATCH_ORDER)
        {
            m_dateColumn = "hdr.DateOrdered";
            m_qtyColumn = "lin.QtyOrdered";
            m_sql.Append("SELECT hdr.C_Order_ID,hdr.DocumentNo, hdr.DateOrdered, bp.Name,hdr.C_BPartner_ID,"
                + " lin.Line,lin.C_OrderLine_ID, p.Name,lin.M_Product_ID,"
                + " lin.QtyOrdered,SUM(COALESCE(mo.Qty,0)), org.Name, hdr.AD_Org_ID "
                + "FROM C_Order hdr"
                + " INNER JOIN AD_Org org ON (hdr.AD_Org_ID=org.AD_Org_ID)"
                + " INNER JOIN C_BPartner bp ON (hdr.C_BPartner_ID=bp.C_BPartner_ID)"
                + " INNER JOIN C_OrderLine lin ON (hdr.C_Order_ID=lin.C_Order_ID)"
                + " INNER JOIN M_Product p ON (lin.M_Product_ID=p.M_Product_ID)"
                + " INNER JOIN C_DocType dt ON (hdr.C_DocType_ID=dt.C_DocType_ID AND dt.DocBaseType='POO')"
                + " FULL JOIN M_MatchPO mo ON (lin.C_OrderLine_ID=mo.C_OrderLine_ID) "
                + " WHERE ");
            m_linetype = new StringBuilder();
            m_linetype.Append(matchToType == MATCH_SHIPMENT ? "M_InOutLine_ID" : "C_InvoiceLine_ID");
            if (matched)
            {
                m_sql.Append(" mo." + m_linetype + " IS NOT NULL ");
            }
            else
            {
                m_sql.Append(" ( mo." + m_linetype + " IS NULL OR "
                    + " (lin.QtyOrdered <>  (SELECT sum(mo1.Qty) AS Qty"
                    + " FROM m_matchpo mo1 WHERE "
                    + " mo1.C_ORDERLINE_ID=lin.C_ORDERLINE_ID AND "
                    + " hdr.C_ORDER_ID=lin.C_ORDER_ID AND "
                    + " mo1." + m_linetype
                    + " IS NOT NULL group by mo1.C_ORDERLINE_ID))) ");
            }

            m_sql.Append(" AND hdr.DocStatus IN ('CO','CL')");
            m_groupBy = " GROUP BY hdr.C_Order_ID,hdr.DocumentNo,hdr.DateOrdered,bp.Name,hdr.C_BPartner_ID,"
                + " lin.Line,lin.C_OrderLine_ID,p.Name,lin.M_Product_ID,lin.QtyOrdered, org.Name, hdr.AD_Org_ID "
                + "HAVING "
                + (matched ? "0" : "lin.QtyOrdered")
                + "<>SUM(COALESCE(mo.Qty,0))";
        }
        else //	Shipment
        {
            m_dateColumn = "hdr.MovementDate";
            m_qtyColumn = "lin.MovementQty";
            m_sql.Append("SELECT hdr.M_InOut_ID,hdr.DocumentNo, hdr.MovementDate, bp.Name,hdr.C_BPartner_ID,"
                + " lin.Line,lin.M_InOutLine_ID, p.Name,lin.M_Product_ID,"
                + " lin.MovementQty,SUM(NVL(m.Qty,0)),org.Name, hdr.AD_Org_ID "
                + "FROM M_InOut hdr"
                + " INNER JOIN AD_Org org ON (hdr.AD_Org_ID=org.AD_Org_ID)"
                + " INNER JOIN C_BPartner bp ON (hdr.C_BPartner_ID=bp.C_BPartner_ID)"
                + " INNER JOIN M_InOutLine lin ON (hdr.M_InOut_ID=lin.M_InOut_ID)"
                + " INNER JOIN M_Product p ON (lin.M_Product_ID=p.M_Product_ID)"
                + " INNER JOIN C_DocType dt ON (hdr.C_DocType_ID = dt.C_DocType_ID AND dt.DocBaseType IN ('MMR','MMS'))"
                + " FULL JOIN ")
                .Append(matchToType == MATCH_ORDER ? "M_MatchPO" : "M_MatchInv")
                .Append(" m ON (lin.M_InOutLine_ID=m.M_InOutLine_ID) "
                + "WHERE hdr.DocStatus IN ('CO','CL') and dt.issotrx = 'N' ");
            m_groupBy = " GROUP BY hdr.M_InOut_ID,hdr.DocumentNo,hdr.MovementDate,bp.Name,hdr.C_BPartner_ID,"
                + " lin.Line,lin.M_InOutLine_ID,p.Name,lin.M_Product_ID,lin.MovementQty, org.Name, hdr.AD_Org_ID "
                + "HAVING "
                + (matched ? "0" : "lin.MovementQty")
                + "<>SUM(NVL(m.Qty,0))";
        }
    }

    /// <summary>
    /// Fills the table using <c>m_sql</c> (Java <c>tableLoad</c>).
    /// </summary>
    /// <param name="table">the table to fill.</param>
    protected void TableLoad(IMiniTable table)
    {
        var sql = MRole.GetDefault().AddAccessSQL(
            m_sql!.ToString(), "hdr", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO)
            + m_groupBy;
        log.Finest(sql);
        try
        {
            using var stmt = DB.PrepareStatement(sql);
            using var rs = stmt.ExecuteReader();
            table.LoadTable(rs);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
    }

    /// <summary>
    /// Creates one matching record (Java <c>createMatchRecord</c>).
    /// </summary>
    /// <param name="invoice">whether an invoice (rather than a purchase order) is matched.</param>
    /// <param name="M_InOutLine_ID">the shipment line.</param>
    /// <param name="Line_ID">the invoice line or order line.</param>
    /// <param name="qty">the quantity.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>whether the record was created.</returns>
    protected bool CreateMatchRecord(bool invoice, int M_InOutLine_ID, int Line_ID,
        decimal qty, string? trxName)
    {
        if (qty == 0m)
        {
            return true;
        }

        log.Fine("IsInvoice=" + invoice
            + ", M_InOutLine_ID=" + M_InOutLine_ID + ", Line_ID=" + Line_ID
            + ", Qty=" + qty);
        //
        var success = false;
        var sLine = new MInOutLine(Env.GetCtx(), M_InOutLine_ID, trxName);
        if (invoice) //	Shipment - Invoice
        {
            //	Update Invoice Line
            var iLine = new MInvoiceLine(Env.GetCtx(), Line_ID, trxName);
            iLine.setM_InOutLine_ID(M_InOutLine_ID);
            if (sLine.C_OrderLine_ID != 0)
            {
                iLine.setC_OrderLine_ID(sLine.C_OrderLine_ID);
            }

            iLine.SaveEx();
            //	Create Shipment - Invoice Link
            if (iLine.M_Product_ID != 0)
            {
                var useReceiptDateAcct = MSysConfig.GetBooleanValue("MATCHINV_USE_DATEACCT_FROM_RECEIPT",
                    false, iLine.GetAD_Client_ID());
                var receiptHeader = sLine.GetParent();
                var invoiceHeader = iLine.getParent();
                var isReceiptPeriodOpen = MPeriod.IsOpen(Env.GetCtx(), receiptHeader.DateAcct,
                    MDocType.Get(Env.GetCtx(), receiptHeader.C_DocType_ID).DocBaseType, receiptHeader.AD_Org_ID);
                var isInvoicePeriodOpen = MPeriod.IsOpen(Env.GetCtx(), invoiceHeader.DateAcct,
                    MDocType.Get(Env.GetCtx(), invoiceHeader.C_DocType_ID).DocBaseType, invoiceHeader.AD_Org_ID);

                MMatchInv match;
                if (useReceiptDateAcct && isReceiptPeriodOpen)
                {
                    match = new MMatchInv(iLine, receiptHeader.DateAcct, qty);
                }
                else if (isInvoicePeriodOpen)
                {
                    match = new MMatchInv(iLine, invoiceHeader.DateAcct, qty);
                }
                else
                {
                    match = new MMatchInv(iLine, null, qty);
                }

                match.SetM_InOutLine_ID(M_InOutLine_ID);
                match.SaveEx();
                if (match.Save())
                {
                    success = true;
                }
                else
                {
                    log.Log(LogLevel.Severe, "Inv Match not created: " + match);
                }

                //	Java: match.getC_InvoiceLine().getC_Invoice() / match.getM_InOutLine().getM_InOut().
                var invoiceStatus = invoiceHeader.DocStatus;
                var inOutStatus = receiptHeader.DocStatus;
                if (invoiceStatus == "VO" || invoiceStatus == "RE"
                    || inOutStatus == "VO" || inOutStatus == "RE")
                {
                    _ = match.ReverseIt(match.GetDateAcct());
                }
            }
            else
            {
                success = true;
            }

            //	Create PO - Invoice Link = corrects PO
            if (iLine.C_OrderLine_ID != 0 && iLine.M_Product_ID != 0)
            {
                var matchPO = new MMatchPO(iLine, GetInvoiceDateAcct(iLine), qty);
                matchPO.SetC_InvoiceLine_ID(iLine);
                if (!matchPO.Save())
                {
                    log.Log(LogLevel.Severe, "PO(Inv) Match not created: " + matchPO);
                }

                if (MClient.IsClientAccountingImmediate())
                {
                    //	Java kept the returned error text in an unused local.
                    _ = DocumentEngine.PostImmediate(matchPO.GetCtx(), matchPO.GetAD_Client_ID(),
                        matchPO.Get_Table_ID(), matchPO.GetID(), true, matchPO.Get_TrxName());
                }
            }
        }
        else //	Shipment - Order
        {
            //	Update Shipment Line
            sLine.SetC_OrderLine_ID(Line_ID);
            sLine.SaveEx();
            //	Update Order Line
            var oLine = new MOrderLine(Env.GetCtx(), Line_ID, trxName);
            if (oLine.GetID() != 0) //	other in MInOut.completeIt
            {
                oLine.setQtyReserved((oLine.QtyReserved ?? 0m) - qty);
                if (!oLine.Save())
                {
                    log.Severe("QtyReserved not updated - C_OrderLine_ID=" + Line_ID);
                }
            }

            //	Create PO - Shipment Link
            if (sLine.M_Product_ID != 0)
            {
                var match = new MMatchPO(sLine, null, qty);
                if (!match.Save())
                {
                    log.Log(LogLevel.Severe, "PO Match not created: " + match);
                }
                else
                {
                    success = true;
                    //	Correct Ordered Qty for Stocked Products (see MOrder.reserveStock / MInOut.processIt)
                    if (sLine.GetProduct() is { } matchedProduct && matchedProduct.IsStockedProduct())
                    {
                        success = MStorage.Add(Env.GetCtx(), sLine.GetM_Warehouse_ID(),
                            sLine.M_Locator_ID,
                            sLine.M_Product_ID,
                            sLine.M_AttributeSetInstance_ID, oLine.M_AttributeSetInstance_ID,
                            null, null, -qty, trxName);
                    }
                }
            }
            else
            {
                success = true;
            }
        }

        return success;
    }

    /// <summary>
    /// The accounting date of an invoice line's invoice (Java <c>iLine.getParent().getDateAcct()</c>).
    /// </summary>
    /// <param name="iLine">the invoice line.</param>
    /// <returns>the accounting date, or <see langword="null"/>.</returns>
    private static DateTime? GetInvoiceDateAcct(MInvoiceLine iLine) => iLine.getParent().DateAcct;

    /// <summary>
    /// Reads a cell of a selection table (substitute for the <c>getValueAt</c> that the ported
    /// <see cref="IMiniTable"/> does not declare).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the cell value.</returns>
    /// <exception cref="NotSupportedException">when the table is not a <see cref="MiniTable"/>.</exception>
    protected static object? GetValueAt(IMiniTable miniTable, int row, int column)
    {
        if (miniTable is MiniTable table)
        {
            return table.GetValueAt(row, column);
        }

        throw new NotSupportedException(
            "IMiniTable.getValueAt is not declared by the ported IMiniTable; pass a MiniGrid.MiniTable.");
    }

    /// <summary>Converts a cell value to <see cref="decimal"/> (Java's <c>(BigDecimal)</c> cast).</summary>
    /// <param name="value">the cell value.</param>
    /// <returns>the decimal, or <see langword="null"/> when the cell is empty.</returns>
    protected static decimal? ToDecimal(object? value) => value switch
    {
        decimal decimalValue => decimalValue,
        null => null,
        _ => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture),
    };
}
