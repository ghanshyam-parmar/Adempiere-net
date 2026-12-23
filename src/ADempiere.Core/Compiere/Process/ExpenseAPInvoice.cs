using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;
using System.Text;

namespace Compiere.Process;

/// <summary>
/// Create AP Invoices from Expense Reports.
/// Port of <c>org.compiere.process.ExpenseAPInvoice</c> (224 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the same two parameters, the same <c>prepare()</c>, the same expense-report query, the same
/// "one invoice per business partner" grouping, the same line loop and the same final
/// <c>completeInvoice</c>/<c>@Created@</c> handling.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Timestamp</c> → <see cref="DateTime"/>?; the Java casts
/// <c>(Timestamp)para[i].getParameter()</c>/<c>getParameter_To()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp"/> / <see cref="ProcessInfoParameter.GetParameterToAsTimestamp"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>BigDecimal</c> → <see cref="decimal"/>
/// (<c>Env.ZERO</c> → <see cref="decimal.Zero"/>).</item>
/// <item><c>DB.prepareStatement(sql, trxName)</c> + the <c>pstmt.setInt/setTimestamp(par++, …)</c> calls →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}?, string?, int)"/> binding the same values in the same
/// order at prepare time (the <c>par</c> index is therefore not ported). <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>DB.close(rs, pstmt)</c> → the <c>using</c> declarations.</item>
/// <item><c>MTimeExpense</c> → <see cref="MTimeExpense"/> (ported); <c>getLines(false)</c> → <see cref="MTimeExpense.GetLines(bool)"/>,
/// which returns the generated <see cref="Adempiere.Core.Domains.Models.X_S_TimeExpenseLine"/> rows of the same table
/// (the ported <see cref="Compiere.Model.MTimeExpense"/> documents that substitution); every line member read/written
/// here is one of those generated columns.</item>
/// <item><c>MBPartner</c> → <see cref="MBPartner"/>; <c>MInvoice</c> → <see cref="MInvoice"/>; <c>MInvoiceLine</c> →
/// <see cref="MInvoiceLine"/>; <c>MDocType.DOCBASETYPE_APInvoice</c> → <see cref="MDocType.DOCBASETYPE_APInvoice"/>.</item>
/// <item>Generated-setter calls map to the port's member of the same name: <c>setClientOrg</c> →
/// <see cref="PO.SetClientOrg(int, int)"/>, <c>setC_DocTypeTarget_ID(DocBaseType)</c> →
/// <see cref="MInvoice.setC_DocTypeTarget_ID(string)"/>, <c>setDocumentNo</c> → <see cref="MInvoice.setDocumentNo"/>,
/// <c>setBPartner</c> → <see cref="MInvoice.setBPartner"/>, <c>setM_PriceList_ID</c> →
/// <see cref="MInvoice.setM_PriceList_ID"/>, <c>setDocAction</c> → <see cref="MInvoice.SetDocAction"/>,
/// <c>processIt</c> → <see cref="MInvoice.ProcessIt"/>, <c>setM_Product_ID(int,bool)</c> →
/// <see cref="MInvoiceLine.setM_Product_ID"/>, <c>setQty</c>/<c>setPrice</c>/<c>setTax</c> →
/// <see cref="MInvoiceLine.setQty(decimal?)"/>/<see cref="MInvoiceLine.setPrice(decimal?)"/>/<see cref="MInvoiceLine.setTax"/>;
/// the remaining header/line fields are the generated properties (e.g. <c>invoice.C_Activity_ID</c>,
/// <c>il.Description</c>). <c>get_ID()</c> → <see cref="PO.GetID"/>.</item>
/// <item><c>line.setC_InvoiceLine_ID(…)</c> on the expense line: the generated <c>C_InvoiceLine_ID</c> property is
/// getter-only, so the same value is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> on that row (as
/// the generated Java setter's <c>set_ValueNoCheck</c> does). <c>saveEx</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>Msg.translate</c> → <see cref="Msg.Translate(IDictionary{string,object?}, string?)"/>;
/// <c>DisplayType.getDateFormat(DisplayType.Date).format(…)</c> → <see cref="DisplayType.GetDateFormat(int)"/> plus
/// <see cref="SimpleDateFormat.Format"/>; <c>log.info/log.log(Level.SEVERE, …)</c> → <see cref="CLogger.Info(string)"/>/
/// <see cref="CLogger.Log(LogLevel, string)"/>.</item>
/// </list>
/// <para>Documented substitutions:</para>
/// <list type="bullet">
/// <item>Java declares <c>MInvoice invoice = null</c> and dereferences it without a check (the break branch is the only
/// way it can be null); the port keeps that shape with the null-forgiving initializer so the header stays non-nullable,
/// exactly as Java treats it.</item>
/// <item><c>new IllegalStateException("Cannot save Invoice"/"Cannot save Invoice Line")</c>: Java constructs and
/// <b>discards</b> these exceptions (they never throw); the port keeps the same no-op branch with a comment instead of
/// allocating the object (the constructors have no side effect).</item>
/// <item>Java's <c>Env.ZERO.compareTo(getQtyReimbursed())</c> would throw for a NULL column; the port compares
/// <c>?? 0m</c> (the port-wide NULL coercion of the generated columns), which treats NULL as zero.</item>
/// <item>The date format of Java's <c>format(te.getDateReport())</c> raises a <c>NullPointerException</c> for a missing
/// report date; the port formats <c>?? default</c> (the same substitution the ported
/// <c>PaymentCreateFromInvoice</c> documents).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port).</para>
/// </remarks>
public class ExpenseAPInvoice : SvrProcess
{
    /// <summary>Business Partner.</summary>
    private int m_C_BPartner_ID = 0;

    /// <summary>Date Report from.</summary>
    private DateTime? m_DateFrom = null;

    /// <summary>Date Report to.</summary>
    private DateTime? m_DateTo = null;

    /// <summary>Number of invoices created.</summary>
    private int m_noInvoices = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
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
            else if ("C_BPartner_ID".Equals(name))
            {
                m_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if ("DateReport".Equals(name))
            {
                m_DateFrom = para[i].GetParameterAsTimestamp();
                m_DateTo = para[i].GetParameterToAsTimestamp();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        var sql = new StringBuilder("SELECT * "
                                    + "FROM S_TimeExpense e "
                                    + "WHERE e.Processed='Y'"
                                    + " AND e.AD_Client_ID=?");				//	#1
        if (m_C_BPartner_ID != 0)
        {
            sql.Append(" AND e.C_BPartner_ID=?");	//	#2
        }
        if (m_DateFrom != null)
        {
            sql.Append(" AND e.DateReport >= ?");	//	#3
        }
        if (m_DateTo != null)
        {
            sql.Append(" AND e.DateReport <= ?");	//	#4
        }
        sql.Append(" AND EXISTS (SELECT * FROM S_TimeExpenseLine el "
                   + "WHERE e.S_TimeExpense_ID=el.S_TimeExpense_ID"
                   + " AND el.C_InvoiceLine_ID IS NULL"
                   + " AND el.ConvertedAmt<>0) "
                   + "ORDER BY e.C_BPartner_ID, e.S_TimeExpense_ID");
        //
        var old_BPartner_ID = -1;
        MInvoice invoice = null!;
        //
        //  Java prepares the statement and then binds the four possible values with par++; the port binds the same
        //  values in the same order at prepare time.
        var parameters = new List<object?> { GetAD_Client_ID() };
        if (m_C_BPartner_ID != 0)
        {
            parameters.Add(m_C_BPartner_ID);
        }
        if (m_DateFrom != null)
        {
            parameters.Add(m_DateFrom);
        }
        if (m_DateTo != null)
        {
            parameters.Add(m_DateTo);
        }
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
            using var rs = preparedStatement.ExecuteReader();
            while (rs.Read())				//	********* Expense Line Loop
            {
                var te = new MTimeExpense(GetCtx(), rs, Get_TrxName());

                //	New BPartner - New Order
                if (te.C_BPartner_ID != old_BPartner_ID)
                {
                    CompleteInvoice(invoice);
                    var bp = new MBPartner(GetCtx(), te.C_BPartner_ID, Get_TrxName());
                    //
                    log.Info("New Invoice for " + bp);
                    invoice = new MInvoice(GetCtx(), 0, null);
                    invoice.SetClientOrg(te.AD_Client_ID, te.AD_Org_ID);
                    invoice.setC_DocTypeTarget_ID(MDocType.DOCBASETYPE_APInvoice);	//	API
                    invoice.setDocumentNo(te.DocumentNo);
                    //
                    invoice.setBPartner(bp);
                    if (invoice.C_BPartner_Location_ID == 0)
                    {
                        log.Log(LogLevel.Severe, "No BP Location: " + bp);
                        AddLog(0, te.DateReport,
                            null, "No Location: " + te.DocumentNo + " " + bp.Name);
                        invoice = null!;
                        break;
                    }
                    invoice.setM_PriceList_ID(te.M_PriceList_ID);
                    invoice.SalesRep_ID = te.GetDoc_User_ID();
                    var descr = Msg.Translate(GetCtx(), "S_TimeExpense_ID")
                                + ": " + te.DocumentNo + " "
                                + DisplayType.GetDateFormat(DisplayType.Date).Format(te.DateReport ?? default);
                    invoice.Description = descr;
                    if (!invoice.Save())
                    {
                        //  Java constructs and discards an IllegalStateException("Cannot save Invoice") here.
                    }
                    old_BPartner_ID = bp.C_BPartner_ID;
                }
                var tel = te.GetLines(false);
                for (var i = 0; i < tel.Length; i++)
                {
                    var line = tel[i];

                    //	Already Invoiced or nothing to be reimbursed
                    if (line.C_InvoiceLine_ID != 0
                        || decimal.Zero.CompareTo(line.QtyReimbursed ?? 0m) == 0
                        || decimal.Zero.CompareTo(line.PriceReimbursed ?? 0m) == 0)
                    {
                        continue;
                    }

                    //	Update Header info
                    if (line.C_Activity_ID != 0 && line.C_Activity_ID != invoice.C_Activity_ID)
                    {
                        invoice.C_Activity_ID = line.C_Activity_ID;
                    }
                    if (line.C_Campaign_ID != 0 && line.C_Campaign_ID != invoice.C_Campaign_ID)
                    {
                        invoice.C_Campaign_ID = line.C_Campaign_ID;
                    }
                    if (line.C_Project_ID != 0 && line.C_Project_ID != invoice.C_Project_ID)
                    {
                        invoice.C_Project_ID = line.C_Project_ID;
                    }
                    if (!invoice.Save())
                    {
                        //  Java constructs and discards an IllegalStateException("Cannot save Invoice") here.
                    }

                    //	Create OrderLine
                    var il = new MInvoiceLine(invoice);
                    //
                    if (line.M_Product_ID != 0)
                    {
                        il.setM_Product_ID(line.M_Product_ID, true);
                    }
                    il.setQty(line.QtyReimbursed);		//	Entered/Invoiced
                    il.Description = line.Description;
                    //
                    il.C_Project_ID = line.C_Project_ID;
                    il.setC_ProjectPhase_ID(line.C_ProjectPhase_ID);
                    il.setC_ProjectTask_ID(line.C_ProjectTask_ID);
                    il.C_Activity_ID = line.C_Activity_ID;
                    il.C_Campaign_ID = line.C_Campaign_ID;
                    //
                    //	il.setPrice();	//	not really a list/limit price for reimbursements
                    il.setPrice(line.PriceReimbursed);	//
                    il.setTax();
                    if (!il.Save())
                    {
                        //  Java constructs and discards an IllegalStateException("Cannot save Invoice Line") here.
                    }
                    //	Update TEL
                    line.Set_ValueOfColumn("C_InvoiceLine_ID", il.C_InvoiceLine_ID);
                    line.SaveEx();
                }	//	for all expense lines
            }								//	********* Expense Line Loop
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }
        //  Java's finally calls DB.close(rs, pstmt); the using declarations above dispose both.
        CompleteInvoice(invoice);
        return "@Created@=" + m_noInvoices;
    }   //	doIt

    /// <summary>
    /// Complete Invoice.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    private void CompleteInvoice(MInvoice invoice)
    {
        if (invoice is null)
        {
            return;
        }
        invoice.SetDocAction(DocAction.ACTION_Prepare);
        invoice.ProcessIt(DocAction.ACTION_Prepare);
        if (!invoice.Save())
        {
            //  Java constructs and discards an IllegalStateException("Cannot save Invoice") here.
        }
        //
        m_noInvoices++;
        AddLog(invoice.GetID(), invoice.DateInvoiced,
            invoice.GrandTotal, invoice.DocumentNo);
    }   //	completeInvoice
}   //	ExpenseAPInvoice
