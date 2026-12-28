using System.Text;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;

namespace Compiere.Apps.Forms
{
    /// <summary>
    /// Manual matching model: builds the "to be matched" / "matching" queries of the match form and creates the
    /// <c>M_MatchInv</c>/<c>M_MatchPO</c> records for the selected pairs. Port of <c>org.compiere.apps.form.Match</c>
    /// (517 J).
    /// </summary>
    /// <remarks>
    /// <para>The Java class lives in the Swing client module, which the server project does not reference (its WinForms
    /// port is in <c>ADempiere.Client.WinForms/Compiere/Apps/Form/Match.cs</c>). It is therefore embedded in this file,
    /// in its Java namespace and with its Java camelCase method names (<c>cmd_matchFrom</c>, <c>cmd_search</c>,
    /// <c>cmd_process</c>, <c>cmd_searchTo</c>, <c>tableInit</c>, <c>tableLoad</c>, <c>createMatchRecord</c>), so that
    /// <c>WMatch</c> keeps the Java inheritance and calls. When a shared server-side <c>Match</c> is introduced this
    /// block can be removed and the base reference kept.</para>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
    /// <c>Integer</c> → <see cref="int"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
    /// <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>.</item>
    /// <item><c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, so Java's big-decimal zero is written as
    /// <c>0m</c> (the same substitution the ported <c>Allocation</c>/<c>PayPrint</c> use).</item>
    /// <item><c>IMiniTable.getValueAt(int,int)</c> → <see cref="IMiniTable.GetValueAt"/> (the Core interface declares the
    /// PascalCase accessor); cell decimals are read through <see cref="ToDecimal"/>, which accepts a boxed
    /// <see cref="decimal"/> or any convertible value.</item>
    /// <item>Java's <c>Optional&lt;BigDecimal&gt;</c> arithmetic in <see cref="cmd_process"/> becomes nullable
    /// <see cref="decimal"/> arithmetic (<c>qty ?? 0m</c>, <c>totalQty is { } remaining</c>), which is the same "absent
    /// means zero" logic.</item>
    /// <item>Java's unguarded <c>(KeyNamePair)table.getValueAt(...)</c> casts would throw on an empty cell. The port tests
    /// for <see langword="null"/> and skips the row (logging the skip) instead of letting a
    /// <see cref="NullReferenceException"/> escape, because a table cell can legitimately be empty while the grid is
    /// being filled.</item>
    /// <item><c>DB.createStatement()</c>/<c>stmt.executeQuery(sql)</c> → <see cref="DB.PrepareStatement(string,string?)"/>
    /// and <see cref="SqlStatement.ExecuteReader"/> with <c>using</c>, i.e. the same statement-plus-reader pair; the port
    /// has no unparameterised <c>Statement</c>.</item>
    /// <item><c>Trx.createTrxName</c>/<c>Trx.get</c>/<c>commit</c>/<c>rollback</c>/<c>close</c> → the ported
    /// <see cref="Trx"/> methods; <see cref="Trx.Get"/> can return <see langword="null"/> (as in Java), so the row is
    /// skipped when no transaction is available.</item>
    /// <item><c>match.getC_InvoiceLine().getC_Invoice()</c>/<c>match.getM_InOutLine().getM_InOut()</c> are private PO
    /// navigations in the ported <see cref="MMatchInv"/>; the cancelled/voided test therefore uses the invoice and
    /// shipment headers the matching record was built from (<c>iLine.getParent()</c> / <c>sLine.GetParent()</c>), which
    /// are the same two documents.</item>
    /// <item><c>sLine.getParent().getC_DocType().getDocBaseType()</c> → <see cref="MDocType.Get"/> on the header's
    /// <c>C_DocType_ID</c> (the ported documents do not keep a <c>C_DocType</c> navigation property).</item>
    /// <item><c>PO.get_ID()</c> → <see cref="PO.GetID()"/> (that is the port's name for the same accessor).</item>
    /// <item><c>MProduct.isStocked()</c> → <see cref="MProduct.IsStockedProduct"/>, which is the same
    /// <c>IsStocked='Y' &amp;&amp; IsItem()</c> test.</item>
    /// <item>Java's <c>String ignoreError = DocumentEngine.postImmediate(...)</c> discards the returned error text; the
    /// port discards it explicitly with <c>_ =</c> and logs nothing, as in Java.</item>
    /// </list>
    /// <para>The class has the Java private constants <c>MATCH_INVOICE</c>, <c>MATCH_SHIPMENT</c>, <c>MATCH_ORDER</c>,
    /// <c>MODE_NOTMATCHED</c>, <c>MODE_MATCHED</c> and the seven column indexes, kept as constants with the same
    /// values. It has no nested type.</para>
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
        protected List<string> cmd_matchFrom(string? selection)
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
        /// Performs the search for the "to be matched" table (Java <c>cmd_search</c>): creates the SQL and loads the
        /// table.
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
        protected IMiniTable cmd_search(IMiniTable xMatchedTable, int display, string? matchToString,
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

            tableInit(display, matchToType, matched); //	sets m_sql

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
            tableLoad(xMatchedTable);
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
        protected void cmd_process(IMiniTable xMatchedTable, IMiniTable xMatchedToTable, int matchMode, int matchFrom,
            object? matchTo, decimal m_xMatched)
        {
            log.Config("");

            //	Matched From
            var matchedRow = xMatchedTable.GetSelectedRow();
            if (matchedRow < 0)
            {
                return;
            }

            if (xMatchedTable.GetValueAt(matchedRow, I_Line) is not KeyNamePair lineMatched)
            {
                log.Warning("No line in the selected row " + matchedRow);
                return;
            }

            if (xMatchedTable.GetValueAt(matchedRow, I_Product) is not KeyNamePair product)
            {
                log.Warning("No product in the selected row " + matchedRow);
                return;
            }

            decimal? totalQty = m_xMatched;

            //	Matched To
            for (var row = 0; row < xMatchedToTable.GetRowCount(); row++)
            {
                if (xMatchedToTable.GetValueAt(row, 0) is not IDColumn id || !id.IsSelected())
                {
                    continue;
                }

                //	need to be the same product
                if (xMatchedToTable.GetValueAt(row, I_Product) is not KeyNamePair productCompare
                    || product.Key != productCompare.Key)
                {
                    continue;
                }

                if (xMatchedToTable.GetValueAt(row, I_Line) is not KeyNamePair lineMatchedTo)
                {
                    continue;
                }

                //	Qty
                decimal? qty = null;
                var docQty = ToDecimal(xMatchedToTable.GetValueAt(row, I_QTY));
                var matchedQty = ToDecimal(xMatchedToTable.GetValueAt(row, I_MATCHED));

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

                if (createMatchRecord(invoice, M_InOutLine_ID, Line_ID, qty ?? 0m, innerTrxName))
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
        protected IMiniTable cmd_searchTo(IMiniTable xMatchedTable, IMiniTable xMatchedToTable, string? displayString,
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

            tableInit(display, matchToType, matched); //	sets m_sql

            //	** Add Where Clause **
            if (xMatchedTable.GetValueAt(row, I_BPartner) is not KeyNamePair bPartner
                || xMatchedTable.GetValueAt(row, I_Product) is not KeyNamePair product)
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
            var docQty = ToDecimal(xMatchedTable.GetValueAt(row, I_QTY));
            if (sameQty)
            {
                m_sql!.Append(" AND ").Append(m_qtyColumn).Append('=').Append(docQty ?? 0m);
            }

            //	** Load Table **
            tableLoad(xMatchedToTable);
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
        protected void tableInit(int display, int matchToType, bool matched)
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
        protected void tableLoad(IMiniTable table)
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
                log.Log(Compiere.Util.LogLevel.Severe, sql, e);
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
        protected bool createMatchRecord(bool invoice, int M_InOutLine_ID, int Line_ID,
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
                        log.Log(Compiere.Util.LogLevel.Severe, "Inv Match not created: " + match);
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
                        log.Log(Compiere.Util.LogLevel.Severe, "PO(Inv) Match not created: " + matchPO);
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
                        log.Log(Compiere.Util.LogLevel.Severe, "PO Match not created: " + match);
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

        /// <summary>Converts a cell value to <see cref="decimal"/> (Java's <c>(BigDecimal)</c> cast).</summary>
        /// <param name="value">the cell value.</param>
        /// <returns>the decimal, or <see langword="null"/> when the cell is empty.</returns>
        private static decimal? ToDecimal(object? value) => value switch
        {
            decimal decimalValue => decimalValue,
            null => null,
            _ => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture),
        };
    }
}

namespace org.adempiere.webui.apps.form
{
    /// <summary>
    /// Port of <c>org.adempiere.webui.apps.form.WMatch</c> (547 J): the Manual Matching form. Extends the embedded
    /// <see cref="Compiere.Apps.Forms.Match"/> model (see that type's remarks) and keeps the whole ZK layout and
    /// listener logic on the ported component/editor/event stand-ins.
    /// </summary>
    /// <remarks>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><b>Base class:</b> Java's <c>org.compiere.apps.form.Match</c> is a client class not referenced by the server
    /// project; it is embedded in this file (<c>namespace Compiere.Apps.Forms</c>) so the inheritance and the
    /// <c>cmd_matchFrom</c>/<c>cmd_search</c>/<c>cmd_searchTo</c>/<c>cmd_process</c> calls stay identical.</item>
    /// <item><b>ZK layout:</b> the Java <c>zkInit()</c> builds the ZK tree with the ported stand-ins
    /// (<see cref="Borderlayout"/>, <see cref="North"/>, <see cref="Center"/>, <see cref="South"/>, <see cref="Panel"/>,
    /// <see cref="Grid"/>, <see cref="Rows"/>, <see cref="Row"/>, <see cref="Label"/>, <see cref="WListbox"/>,
    /// <see cref="Checkbox"/>, <see cref="Button"/>); the child structure/state is kept, the browser DOM is not rendered.
    /// The Java <c>Space</c> spacers have no ported stand-in and are omitted (visual only).</item>
    /// <item><b>List rendering:</b> the ported <see cref="Listbox"/> has no ZK <c>setModel</c>/<c>getModel</c>/
    /// <c>setItemRenderer</c>. A private <see cref="SimpleListModel"/> (<see cref="m_matchToModel"/>) keeps the model that
    /// Java retrieved with <c>matchTo.getModel()</c>; <see cref="SetMatchToModel"/> rebuilds the <c>matchTo</c> items
    /// with <see cref="Listbox.appendItem"/> so <c>getSelectedIndex</c>/<c>getSelectedItem</c> and
    /// <see cref="getMatchToLabel"/> behave as in Java.</item>
    /// <item><b>Items:</b> ZK's <c>ListItem.getLabel()</c>/<c>getValue()</c> are the port's <see cref="ListItem.Label"/>
    /// and <see cref="ListItem.Value"/> properties.</item>
    /// <item><b>Events:</b> <c>Events.ON_SELECT</c> is the string <c>"onSelect"</c>; <see cref="onEvent"/> accepts a
    /// <see cref="ZkEvent"/> (target extracted) or the raw target (matchFrom, matchTo, bSearch, bProcess, checkboxes,
    /// table/child component). <c>AEnv.contains</c> in the port is reference equality; the table's model listener
    /// (<see cref="tableChanged"/>) is the recalculation hook for selection changes.</item>
    /// <item><b>CSS class:</b> Java's <c>LayoutUtils.addSclass("status-border", statusBar)</c> is omitted because the
    /// ported <see cref="StatusBarPanel"/> is not an <c>ISclassComponent</c> (no CSS is applied in the port).</item>
    /// <item><b>Numbers/dates:</b> <c>BigDecimal</c> → <see cref="decimal"/>; <c>Env.ZERO</c> → <c>0m</c> (not declared
    /// by the ported <see cref="Env"/>); <c>Timestamp</c> → <see cref="DateTime"/>?; the <c>Integer</c> value of the
    /// lookup editors is read with <see cref="ToIntOrNull"/> and the date editors with <see cref="ToDateTimeOrNull"/>.</item>
    /// <item><b>IDColumn:</b> Java's <c>isSelected()</c>/<c>setSelected(boolean)</c> are the port's
    /// <see cref="IDColumn.IsSelected"/>/<see cref="IDColumn.SetSelected"/>; <c>MMatchPO.consolidate</c> is
    /// <see cref="MMatchPO.Consolidate"/>.</item>
    /// <item><b>Overload:</b> WMatch's zero-argument <c>cmd_searchTo()</c> overloads the base <c>cmd_searchTo(...)</c>
    /// (C# keeps both callable by signature); the base overload is called with <c>base.cmd_searchTo(...)</c> so both
    /// Java names are preserved.</item>
    /// <item><b>Null guards:</b> in <see cref="tableChanged"/> a missing selected product or comparison product is
    /// skipped (the row is deselected) instead of raising a <see cref="NullReferenceException"/> as the Java casts
    /// would.</item>
    /// <item><b>Table-model hook:</b> <c>xMatchedToTable.getModel().addTableModelListener(this)</c> becomes a cast of
    /// the ported <see cref="WListbox.getModel"/> result to <see cref="ListModelTable{T}"/> plus
    /// <see cref="ListModelTable{T}.addTableModelListener"/>.</item>
    /// </list>
    /// </remarks>
    public class WMatch : Compiere.Apps.Forms.Match, IFormController, WTableModelListener
    {
        /// <summary>The form container (Java <c>private CustomForm form = new CustomForm()</c>).</summary>
        private CustomForm form = new CustomForm();

        /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
        private int m_WindowNo = 0;

        /// <summary>Logger (Java <c>private static CLogger log = CLogger.getCLogger(WMatch.class)</c>).</summary>
        private static readonly CLogger log = CLogger.GetCLogger(typeof(WMatch));

        /// <summary>The client (Java <c>m_AD_Client_ID</c>).</summary>
        private int m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());

        /// <summary>The organisation (Java <c>m_AD_Org_ID</c>).</summary>
        private int m_AD_Org_ID = Env.GetAD_Org_ID(Env.GetCtx());

        /// <summary>The user (Java <c>m_by</c>).</summary>
        private int m_by = Env.GetAD_User_ID(Env.GetCtx());

        /// <summary>Match options (Java <c>m_matchOptions</c>).</summary>
        private string[] m_matchOptions = new string[] {
            Msg.GetElement(Env.GetCtx(), "C_Invoice_ID", false),
            Msg.GetElement(Env.GetCtx(), "M_InOut_ID", false),
            Msg.GetElement(Env.GetCtx(), "C_Order_ID", false) };

        /// <summary>Match mode (Java <c>m_matchMode</c>).</summary>
        private string[] m_matchMode = new string[] {
            Msg.Translate(Env.GetCtx(), "NotMatched"),
            Msg.Translate(Env.GetCtx(), "Matched") };

        /// <summary>Mode: not matched (Java <c>MODE_NOTMATCHED</c>).</summary>
        private const int MODE_NOTMATCHED = 0;

        /// <summary>Mode: matched (Java <c>MODE_MATCHED</c>).</summary>
        private const int MODE_MATCHED = 1;

        /// <summary>Index of Qty in the table (Java <c>I_QTY</c>).</summary>
        private const int I_QTY = 6;

        /// <summary>Index of Matched in the table (Java <c>I_MATCHED</c>).</summary>
        private const int I_MATCHED = 7;

        /// <summary>Quantity to be matched (Java <c>m_xMatched</c>).</summary>
        private decimal m_xMatched = 0m;

        /// <summary>Quantity selected for matching (Java <c>m_xMatchedTo</c>).</summary>
        private decimal m_xMatchedTo = 0m;

        /// <summary>The "match to" list model (Java <c>matchTo.getModel()</c>; the ported Listbox has no model).</summary>
        private SimpleListModel? m_matchToModel;

        //	Widgets (Java field names; the ZK layout only builds/places them)

        /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
        private Panel mainPanel = new Panel();

        /// <summary>Status bar (Java <c>statusBar</c>).</summary>
        private StatusBarPanel statusBar = new StatusBarPanel();

        /// <summary>Main layout (Java <c>mainLayout</c>).</summary>
        private Borderlayout mainLayout = new Borderlayout();

        /// <summary>North panel (Java <c>northPanel</c>).</summary>
        private Panel northPanel = new Panel();

        /// <summary>North grid (Java <c>northLayout = GridFactory.newGridLayout()</c>).</summary>
        private Grid northLayout = GridFactory.newGridLayout();

        /// <summary>Match-from label (Java <c>matchFromLabel</c>).</summary>
        private Label matchFromLabel = new Label();

        /// <summary>Match-from list (Java <c>matchFrom</c>; created from <see cref="m_matchOptions"/> in the ctor).</summary>
        private Listbox matchFrom;

        /// <summary>Match-to label (Java <c>matchToLabel</c>).</summary>
        private Label matchToLabel = new Label();

        /// <summary>Match-to list (Java <c>matchTo</c>).</summary>
        private Listbox matchTo = ListboxFactory.newDropdownListbox();

        /// <summary>Match-mode label (Java <c>matchModeLabel</c>).</summary>
        private Label matchModeLabel = new Label();

        /// <summary>Match-mode list (Java <c>matchMode</c>; created from <see cref="m_matchMode"/> in the ctor).</summary>
        private Listbox matchMode;

        /// <summary>Business-partner filter (Java <c>onlyVendor</c>).</summary>
        private WSearchEditor? onlyVendor = null;

        /// <summary>Product filter (Java <c>onlyProduct</c>).</summary>
        private WSearchEditor? onlyProduct = null;

        /// <summary>Business-partner label (Java <c>onlyVendorLabel</c>).</summary>
        private Label onlyVendorLabel = new Label();

        /// <summary>Product label (Java <c>onlyProductLabel</c>).</summary>
        private Label onlyProductLabel = new Label();

        /// <summary>Date-from label (Java <c>dateFromLabel</c>).</summary>
        private Label dateFromLabel = new Label();

        /// <summary>Date-to label (Java <c>dateToLabel</c>).</summary>
        private Label dateToLabel = new Label();

        /// <summary>Date-from editor (Java <c>dateFrom</c>).</summary>
        private WDateEditor dateFrom = new WDateEditor("DateFrom", false, false, true, "DateFrom");

        /// <summary>Date-to editor (Java <c>dateTo</c>).</summary>
        private WDateEditor dateTo = new WDateEditor("DateTo", false, false, true, "DateTo");

        /// <summary>Search button (Java <c>bSearch</c>).</summary>
        private Button bSearch = new Button();

        /// <summary>South panel (Java <c>southPanel</c>).</summary>
        private Panel southPanel = new Panel();

        /// <summary>South grid (Java <c>southLayout = GridFactory.newGridLayout()</c>).</summary>
        private Grid southLayout = GridFactory.newGridLayout();

        /// <summary>To-be-matched label (Java <c>xMatchedLabel</c>).</summary>
        private Label xMatchedLabel = new Label();

        /// <summary>Matching label (Java <c>xMatchedToLabel</c>).</summary>
        private Label xMatchedToLabel = new Label();

        /// <summary>Difference label (Java <c>differenceLabel</c>).</summary>
        private Label differenceLabel = new Label();

        /// <summary>To-be-matched quantity editor (Java <c>xMatched</c>).</summary>
        private WNumberEditor xMatched = new WNumberEditor("xMatched", false, true, false, DisplayType.Quantity, "xMatched");

        /// <summary>Matching quantity editor (Java <c>xMatchedTo</c>).</summary>
        private WNumberEditor xMatchedTo = new WNumberEditor("xMatchedTo", false, true, false, DisplayType.Quantity, "xMatchedTo");

        /// <summary>Difference quantity editor (Java <c>difference</c>).</summary>
        private WNumberEditor difference = new WNumberEditor("Difference", false, true, false, DisplayType.Quantity, "Difference");

        /// <summary>Process button (Java <c>bProcess</c>).</summary>
        private Button bProcess = new Button();

        /// <summary>Center panel (Java <c>centerPanel</c>).</summary>
        private Panel centerPanel = new Panel();

        /// <summary>Center layout (Java <c>centerLayout</c>).</summary>
        private Borderlayout centerLayout = new Borderlayout();

        /// <summary>To-be-matched table label (Java <c>xMatchedBorder</c>).</summary>
        private Label xMatchedBorder = new Label("xMatched");

        /// <summary>To-be-matched table (Java <c>xMatchedTable</c>).</summary>
        private WListbox xMatchedTable = ListboxFactory.newDataTable();

        /// <summary>Matching table label (Java <c>xMatchedToBorder</c>).</summary>
        private Label xMatchedToBorder = new Label("xMatchedTo");

        /// <summary>Matching table (Java <c>xMatchedToTable</c>).</summary>
        private WListbox xMatchedToTable = ListboxFactory.newDataTable();

        /// <summary>Checkbox panel (Java <c>xPanel</c>).</summary>
        private Panel xPanel = new Panel();

        /// <summary>Same-product checkbox (Java <c>sameProduct</c>).</summary>
        private Checkbox sameProduct = new Checkbox();

        /// <summary>Same-partner checkbox (Java <c>sameBPartner</c>).</summary>
        private Checkbox sameBPartner = new Checkbox();

        /// <summary>Same-quantity checkbox (Java <c>sameQty</c>).</summary>
        private Checkbox sameQty = new Checkbox();

        /// <summary>
        /// Initialise the panel (Java <c>WMatch()</c>): sets IsSOTrx=N in the window context, creates the two search
        /// editors, builds the ZK layout (<see cref="zkInit"/>) and the table/listeners (<see cref="dynInit"/>), then
        /// consolidates the match records and synchronises the "match to" list.
        /// </summary>
        public WMatch()
        {
            log.Info("WinNo=" + m_WindowNo
                + " - AD_Client_ID=" + m_AD_Client_ID + ", AD_Org_ID=" + m_AD_Org_ID + ", By=" + m_by);
            Env.SetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", "N");

            //	Java initializes the two dropdowns from the option arrays at field-declaration time; C# field
            //	initializers cannot reference other instance fields, so they are created here before zkInit().
            matchFrom = ListboxFactory.newDropdownListbox(m_matchOptions);
            matchMode = ListboxFactory.newDropdownListbox(m_matchMode);

            try
            {
                //	UI
                onlyVendor = WSearchEditor.createBPartner(m_WindowNo);
                onlyProduct = WSearchEditor.createProduct(m_WindowNo);
                zkInit();
                dynInit();

                southPanel.appendChild(new Separator());
                southPanel.appendChild(statusBar);
                //	Java: LayoutUtils.addSclass("status-border", statusBar) — StatusBarPanel is not an ISclassComponent
                //	in the port, so the CSS class is not added.

                MMatchPO.Consolidate(Env.GetCtx());
                cmd_matchTo();
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "", e);
            }
        }	//	init

        /// <summary>
        /// Static Init (Java <c>zkInit</c>). Builds the main/north/center/south panels, the two data tables, the
        /// matching options and checkboxes, and places every component in the same hierarchy as Java.
        /// </summary>
        private void zkInit()
        {
            form.appendChild(mainPanel);
            mainPanel.setStyle("width: 99%; height: 100%; padding: 0; margin: 0");
            mainPanel.appendChild(mainLayout);
            mainLayout.setWidth("100%");
            mainLayout.setHeight("100%");
            northPanel.appendChild(northLayout);
            matchFromLabel.setText(Msg.Translate(Env.GetCtx(), "MatchFrom"));
            matchToLabel.setText(Msg.Translate(Env.GetCtx(), "MatchTo"));
            matchModeLabel.setText(Msg.Translate(Env.GetCtx(), "MatchMode"));
            onlyVendorLabel.setText(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
            onlyProductLabel.setText(Msg.Translate(Env.GetCtx(), "M_Product_ID"));
            dateFromLabel.setText(Msg.Translate(Env.GetCtx(), "DateFrom"));
            dateToLabel.setText(Msg.Translate(Env.GetCtx(), "DateTo"));
            bSearch.setLabel(Msg.Translate(Env.GetCtx(), "Search"));
            southPanel.appendChild(southLayout);
            xMatchedLabel.setText(Msg.Translate(Env.GetCtx(), "ToBeMatched"));
            xMatchedToLabel.setText(Msg.Translate(Env.GetCtx(), "Matching"));
            differenceLabel.setText(Msg.Translate(Env.GetCtx(), "Difference"));
            bProcess.setLabel(Msg.Translate(Env.GetCtx(), "Process"));
            centerPanel.appendChild(centerLayout);
            sameProduct.setSelected(true);
            sameProduct.setText(Msg.Translate(Env.GetCtx(), "SameProduct"));
            sameBPartner.setSelected(true);
            sameBPartner.setText(Msg.Translate(Env.GetCtx(), "SameBPartner"));
            sameQty.setSelected(false);
            sameQty.setText(Msg.Translate(Env.GetCtx(), "SameQty"));

            North north = new North();
            mainLayout.appendChild(north);
            north.appendChild(northPanel);

            Rows rows = northLayout.newRows();
            Row row = rows.newRow();
            row.appendChild(matchFromLabel.rightAlign());
            row.appendChild(matchFrom);
            row.appendChild(matchToLabel.rightAlign());
            row.appendChild(matchTo);
            //	Java: row.appendChild(new Space()) — no Space stand-in in the port.

            row = rows.newRow();
            row.setSpans("1,1,3");
            row.appendChild(matchModeLabel.rightAlign());
            row.appendChild(matchMode);
            //	Java: row.appendChild(new Space());

            row = rows.newRow();
            row.appendChild(onlyVendorLabel.rightAlign());
            row.appendChild(onlyVendor?.getComponent());
            row.appendChild(onlyProductLabel.rightAlign());
            row.appendChild(onlyProduct?.getComponent());
            //	Java: row.appendChild(new Space());

            row = rows.newRow();
            row.appendChild(dateFromLabel.rightAlign());
            row.appendChild(dateFrom.getComponent());
            row.appendChild(dateToLabel.rightAlign());
            row.appendChild(dateTo.getComponent());
            row.appendChild(bSearch);

            South south = new South();
            mainLayout.appendChild(south);
            south.appendChild(southPanel);

            rows = southLayout.newRows();

            row = rows.newRow();
            row.appendChild(xMatchedLabel.rightAlign());
            row.appendChild(xMatched.getComponent());
            row.appendChild(xMatchedToLabel.rightAlign());
            row.appendChild(xMatchedTo.getComponent());
            row.appendChild(differenceLabel.rightAlign());
            row.appendChild(difference.getComponent());
            row.appendChild(bProcess);

            Center center = new Center();
            mainLayout.appendChild(center);
            center.appendChild(centerPanel);
            center.setFlex(true);
            centerLayout.setWidth("100%");
            centerLayout.setHeight("100%");
            north = new North();
            centerLayout.appendChild(north);
            north.setStyle("border: none");
            Panel p = new Panel();
            p.appendChild(xMatchedBorder);
            p.appendChild(xMatchedTable);
            xMatchedTable.setWidth("99%");
            xMatchedTable.setHeight("85%");
            p.setStyle("width: 100%; height: 100%; padding: 0; margin: 0");
            north.appendChild(p);
            north.setHeight("44%");

            south = new South();
            centerLayout.appendChild(south);
            south.setStyle("border: none");
            xMatchedToTable.setWidth("99%");
            xMatchedToTable.setHeight("99%");
            south.appendChild(xMatchedToTable);
            south.setHeight("44%");

            center = new Center();
            centerLayout.appendChild(center);
            center.setStyle("border: none");
            center.setFlex(false);
            //	Java: center.setHeight("6%");
            center.appendChild(xPanel);
            xPanel.appendChild(sameBPartner);
            //	Java: xPanel.appendChild(new Space());
            xPanel.appendChild(sameProduct);
            //	Java: xPanel.appendChild(new Space());
            xPanel.appendChild(sameQty);
            xPanel.setHeight("50px");
            xPanel.appendChild(new Separator());
            xPanel.appendChild(xMatchedToBorder);
        }   //  jbInit

        /// <summary>
        /// Dynamic Init (Java <c>dynInit</c>): defines the table layout, prepares both tables, selects the first
        /// "match from" option, wires the listeners, creates the "match to" list model and synchronises the tables.
        /// </summary>
        private void dynInit()
        {
            ColumnInfo[] layout = new ColumnInfo[] {
                new ColumnInfo(" ",                                         ".", typeof(IDColumn), false, false, ""),
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "DocumentNo"),   ".", typeof(string)),             //  1
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "Date"),         ".", typeof(DateTime)),
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),".", typeof(KeyNamePair), "."),   //  3
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "Line"),         ".", typeof(KeyNamePair), "."),
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "M_Product_ID"), ".", typeof(KeyNamePair), "."),   //  5
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "Qty"),          ".", typeof(decimal)),
                new ColumnInfo(Msg.Translate(Env.GetCtx(), "Matched"),      ".", typeof(decimal))
            };

            xMatchedTable.prepareTable(layout, "", "", false, "");
            xMatchedToTable.prepareTable(layout, "", "", true, "");

            matchFrom.setSelectedIndex(0);
            //  Listener
            matchFrom.addActionListener(this);
            matchTo.addActionListener(this);
            bSearch.addActionListener(this);
            xMatchedTable.addEventListener("onSelect", this);
            if (xMatchedToTable.getModel() is ListModelTable<object?> tableModel)
            {
                tableModel.addTableModelListener(this);
            }

            bProcess.addActionListener(this);
            sameBPartner.addActionListener(this);
            sameProduct.addActionListener(this);
            sameQty.addActionListener(this);

            //  Init Yvonne
            string? selection = matchFrom.getSelectedItem()?.Value as string;
            var model = new SimpleListModel(ToModelItems(cmd_matchFrom(matchFrom.getSelectedItem()?.Label)));
            SetMatchToModel(model);
            //  Set Title
            xMatchedBorder.setValue(selection);
            //  Reset Table
            xMatchedTable.setRowCount(0);
            //  sync To
            matchTo.setSelectedIndex(0);
            cmd_matchTo();

            statusBar.setStatusLine("");
            statusBar.setStatusDB("0");
        }   //  dynInit

        /// <summary>
        /// Java <c>matchTo.setItemRenderer(model); matchTo.setModel(model);</c> — the ported <see cref="Listbox"/> has no
        /// ZK list model, so the model is retained in <see cref="m_matchToModel"/> and its elements are appended as
        /// items (label and value both the option text, as in Java's <c>SimpleListModel</c>).
        /// </summary>
        /// <param name="model">the "match to" model.</param>
        private void SetMatchToModel(SimpleListModel model)
        {
            m_matchToModel = model;
            matchTo.removeAllItems();
            for (var i = 0; i < model.getSize(); i++)
            {
                var item = model.getElementAt(i)?.ToString();
                matchTo.appendItem(item, item);
            }
        }

        /// <summary>Converts the <c>Vector&lt;String&gt;</c> of <c>cmd_matchFrom</c> to the <c>List&lt;Object&gt;</c> of <see cref="SimpleListModel"/>.</summary>
        /// <param name="values">the option strings.</param>
        /// <returns>the list of objects.</returns>
        private static List<object?> ToModelItems(List<string> values)
        {
            var list = new List<object?>(values.Count);
            foreach (var value in values)
            {
                list.Add(value);
            }

            return list;
        }

        /// <summary>Dispose (Java <c>dispose</c>): closes the active desktop window.</summary>
        public void dispose()
        {
            if (org.adempiere.webui.session.SessionManager.getAppDesktop()
                is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }	//	dispose

        /// <summary>
        /// Action Listener (Java <c>onEvent</c>): "match from" rebuilds the "match to" model; "match to" retitles;
        /// search and process re-query the "to be matched" table; the checkboxes recalculate; a table selection
        /// recalculates the "matching" table and quantities.
        /// </summary>
        /// <param name="e">the event, a <see cref="ZkEvent"/> or the raw target.</param>
        public void onEvent(object? e)
        {
            var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
            int? product = ToIntOrNull(onlyProduct?.getValue());
            int? vendor = ToIntOrNull(onlyVendor?.getValue());
            DateTime? from = ToDateTimeOrNull(dateFrom.getValue());
            DateTime? to = ToDateTimeOrNull(dateTo.getValue());

            if (ReferenceEquals(target, matchFrom))
            {
                string? selection = matchFrom.getSelectedItem()?.Value as string;
                var model = new SimpleListModel(ToModelItems(cmd_matchFrom(matchFrom.getSelectedItem()?.Label)));
                SetMatchToModel(model);
                //  Set Title
                xMatchedBorder.setValue(selection);
                //  Reset Table
                xMatchedTable.setRowCount(0);
                //  sync To
                matchTo.setSelectedIndex(0);
                cmd_matchTo();
            }
            else if (ReferenceEquals(target, matchTo))
            {
                cmd_matchTo();
            }
            else if (ReferenceEquals(target, bSearch))
            {
                xMatchedTable = (WListbox)cmd_search(xMatchedTable, matchFrom.getSelectedIndex(),
                    matchTo.getSelectedItem()?.Label, product, vendor, from, to,
                    matchMode.getSelectedIndex() == MODE_MATCHED);

                xMatched.setValue(0m);
                //  Status Info
                statusBar.setStatusLine(matchFrom.getSelectedItem()?.Label
                    + "# = " + xMatchedTable.getRowCount(),
                    xMatchedTable.getRowCount() == 0);
                statusBar.setStatusDB("0");
                cmd_searchTo();
            }
            else if (ReferenceEquals(target, bProcess))
            {
                cmd_process(xMatchedTable, xMatchedToTable, matchMode.getSelectedIndex(),
                    matchFrom.getSelectedIndex(), matchTo.getSelectedItem(), m_xMatched);
                xMatchedTable = (WListbox)cmd_search(xMatchedTable, matchFrom.getSelectedIndex(),
                    matchTo.getSelectedItem()?.Label, product, vendor, from, to,
                    matchMode.getSelectedIndex() == MODE_MATCHED);
                xMatched.setValue(0m);
                //  Status Info
                statusBar.setStatusLine(matchFrom.getSelectedItem()?.Label
                    + "# = " + xMatchedTable.getRowCount(),
                    xMatchedTable.getRowCount() == 0);
                statusBar.setStatusDB("0");
                cmd_searchTo();
            }
            else if (ReferenceEquals(target, sameBPartner)
                || ReferenceEquals(target, sameProduct)
                || ReferenceEquals(target, sameQty))
            {
                cmd_searchTo();
            }
            else if (AEnv.contains(xMatchedTable, target))
            {
                cmd_searchTo();
            }
        }   //  actionPerformed

        /// <summary>
        /// Match To Changed (Java <c>cmd_matchTo</c>): sets the "matching" title from the model and clears the table.
        /// </summary>
        private void cmd_matchTo()
        {
            int index = matchTo.getSelectedIndex();
            string selection = m_matchToModel?.getElementAt(index)?.ToString()
                ?? matchTo.getSelectedItem()?.Label ?? string.Empty;
            xMatchedToBorder.setValue(selection);
            //  Reset Table
            xMatchedToTable.setRowCount(0);
        }   //  cmd_matchTo

        /// <summary>
        /// Fill xMatchedTo (Java <c>cmd_searchTo()</c>, zero-argument overload): searches the matching records for the
        /// selected "to be matched" row, then updates the to-be-matched / matching / difference quantities and the status
        /// bar.
        /// </summary>
        private void cmd_searchTo()
        {
            int row = xMatchedTable.getSelectedRow();
            log.Config("Row=" + row);

            decimal? qty = 0m;
            if (row < 0)
            {
                xMatchedToTable.setRowCount(0);
            }
            else
            {
                //  ** Create SQL **
                string? displayString = matchTo.getSelectedItem()?.Label;
                int matchToType = matchFrom.getSelectedIndex();
                decimal? docQty = ToDecimalOrNull(xMatchedTable.getValueAt(row, I_QTY));
                decimal? matchedQty = ToDecimalOrNull(xMatchedTable.getValueAt(row, I_MATCHED));
                qty = (docQty ?? 0m) - (matchedQty ?? 0m);
                xMatchedToTable = (WListbox)base.cmd_searchTo(xMatchedTable, xMatchedToTable, displayString, matchToType,
                    sameBPartner.isSelected(), sameProduct.isSelected(), sameQty.isSelected(),
                    matchMode.getSelectedIndex() == MODE_MATCHED);
            }

            //  Display To be Matched Qty
            m_xMatched = qty ?? 0m;
            xMatched.setValue(m_xMatched);
            xMatchedTo.setValue(0m);
            difference.setValue(m_xMatched);
            //  Status Info
            statusBar.setStatusLine(matchFrom.getSelectedItem()?.Label
                + "# = " + xMatchedTable.getRowCount() + " - "
                + getMatchToLabel()
                + "# = " + xMatchedToTable.getRowCount(),
                xMatchedToTable.getRowCount() == 0);
            statusBar.setStatusDB("0");
        }   //  cmd_seachTo

        /// <summary>Gets the selected "match to" label from the list model (Java <c>getMatchToLabel</c>).</summary>
        /// <returns>the selected label.</returns>
        private string getMatchToLabel()
        {
            int index = matchTo.getSelectedIndex();
            return m_matchToModel?.getElementAt(index)?.ToString()
                ?? matchTo.getSelectedItem()?.Label ?? string.Empty;
        }

        /// <summary>
        /// Table Model Listener - calculates the matched quantity (Java <c>tableChanged</c>): only column 0 changes
        /// matter; every selected "matching" row with the same product as the selected "to be matched" row contributes
        /// its not-matched quantity, then its matched quantity is subtracted; mismatching products are deselected.
        /// </summary>
        /// <param name="e">the table model event.</param>
        public void tableChanged(WTableModelEvent e)
        {
            if (e.getColumn() != 0)
            {
                return;
            }

            log.Config("Row=" + e.getFirstRow() + "-" + e.getLastRow() + ", Col=" + e.getColumn()
                + ", Type=" + e.getType());

            //  Matched From
            int matchedRow = xMatchedTable.getSelectedRow();
            KeyNamePair? Product = matchedRow >= 0 ? xMatchedTable.getValueAt(matchedRow, 5) as KeyNamePair : null;

            //  Matched To
            decimal? qty = 0m;
            int noRows = 0;
            for (int row = 0; row < xMatchedToTable.getRowCount(); row++)
            {
                if (xMatchedToTable.getValueAt(row, 0) is IDColumn id && id.IsSelected())
                {
                    KeyNamePair? ProductCompare = xMatchedToTable.getValueAt(row, 5) as KeyNamePair;
                    if (Product is null || ProductCompare is null || Product.Key != ProductCompare.Key)
                    {
                        id.SetSelected(false);
                    }
                    else
                    {
                        decimal? docQty = ToDecimalOrNull(xMatchedToTable.getValueAt(row, I_QTY));
                        decimal? matchedQty = ToDecimalOrNull(xMatchedToTable.getValueAt(row, I_MATCHED));

                        if (matchMode.getSelectedIndex() == MODE_NOTMATCHED)
                        {
                            qty = (qty ?? 0m) + (docQty ?? 0m); //  doc
                        }

                        qty = (qty ?? 0m) - (matchedQty ?? 0m); //  matched
                        noRows++;
                    }
                }
            }

            //  update quantities
            m_xMatchedTo = qty ?? 0m;
            xMatchedTo.setValue(m_xMatchedTo);
            difference.setValue(m_xMatched - m_xMatchedTo);
            bProcess.setEnabled(noRows != 0);
            //  Status
            statusBar.setStatusDB(noRows + "");
        }   //  tableChanged

        /// <summary>Java <c>getForm()</c>: the container form.</summary>
        /// <returns>the form.</returns>
        public ADForm? getForm() => form;

        /// <summary>IFormController (the port interface uses <c>GetForm</c>): the container form.</summary>
        /// <returns>the form.</returns>
        public ADForm? GetForm() => form;

        /// <summary>Reads a lookup value as an integer (Java's <c>(Integer)</c> cast).</summary>
        /// <param name="value">the editor value.</param>
        /// <returns>the integer value, or <see langword="null"/>.</returns>
        private static int? ToIntOrNull(object? value) => value switch
        {
            null => null,
            int intValue => intValue,
            decimal decimalValue => (int)decimalValue,
            _ => int.TryParse(value.ToString(), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : null,
        };

        /// <summary>Reads a date-editor value as a timestamp (Java's <c>(Timestamp)</c> cast).</summary>
        /// <param name="value">the editor value.</param>
        /// <returns>the date, or <see langword="null"/>.</returns>
        private static DateTime? ToDateTimeOrNull(object? value) => value switch
        {
            null => null,
            DateTime dateTime => dateTime,
            DateTimeOffset dateTimeOffset => dateTimeOffset.DateTime,
            _ => null,
        };

        /// <summary>Reads a table cell as a decimal (Java's <c>(BigDecimal)</c> cast).</summary>
        /// <param name="value">the cell value.</param>
        /// <returns>the decimal, or <see langword="null"/>.</returns>
        private static decimal? ToDecimalOrNull(object? value) => value switch
        {
            null => null,
            decimal decimalValue => decimalValue,
            _ => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture),
        };
    }
}
