using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Payment Selection Lines from AP Invoices.
/// Line-for-line port of <c>org.compiere.process.PaySelectionCreateFrom</c> (281 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>;
/// <c>java.sql.PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?)"/> over
/// <see cref="System.Data.Common.DbDataReader"/>; Java's sequential <c>pstmt.setInt/setTimestamp/setString</c> calls
/// become one parameter list in the same order (the ported statement binds positional parameters up front); the
/// <c>ResultSet</c> value reads use <see cref="JdbcRead"/> because JDBC coerces NULL (<c>getInt</c> → 0,
/// <c>getBigDecimal</c> → null) and <see cref="System.Data.Common.DbDataReader"/> throws instead — the port's documented
/// <c>JdbcRead</c> convention, which keeps Java's results; Java's <c>finally</c>-style statement closes are the
/// <c>using</c> declarations; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>Env.ZERO.compareTo(x) == 0</c> → <c>x == 0m</c>;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>,
/// <c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (the port's house rules for those Java
/// types); <c>log.info</c>/<c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Log(LogLevel,string)"/>.</para>
/// <para><b>Generated-base substitutions</b>: <c>psel.getPayDate()</c>/<c>psel.isProcessed()</c>/
/// <c>psel.getAD_Client_ID()</c>/<c>psel.getC_PaySelection_ID()</c> are the generated
/// <c>PayDate</c>/<c>Processed == "Y"</c>/<c>AD_Client_ID</c>/<c>C_PaySelection_ID</c> members of
/// <see cref="X_C_PaySelection"/>; <c>psel.getC_Currency_ID()</c> is <see cref="MPaySelection.GetC_Currency_ID"/>;
/// <c>pselLine.save()</c> → <see cref="MPaySelectionLine"/>'s inherited <see cref="PO.Save()"/>.</para>
/// <para><b>Java variable shadowing</b>: Java's local <c>String PaymentRule</c> (which shadows the field
/// <c>p_PaymentRule</c>) is written <c>paymentRule</c> here — the generated row also has a <c>PaymentRule</c> property,
/// so the lower-case local keeps the C# member lookup unambiguous.</para>
/// <para><b>Null-handling note (documented):</b> Java's <c>Env.ZERO.compareTo(PayAmt) == 0</c> raises a
/// <c>NullPointerException</c> when the query returns a NULL open amount; the lifted C# comparison
/// <c>payAmt == 0m</c> is false for <see langword="null"/>, so the row is kept and the null is passed on to
/// <see cref="MPaySelectionLine.SetInvoice"/> exactly as Java passes the null it never reached.</para>
/// <para><b>Deprecated</b>: Java marks the class <c>@Deprecated</c>; C# has no annotation equivalent here, so the
/// deprecation is recorded in this remark instead of an <see cref="ObsoleteAttribute"/> (an attribute would make every
/// use a compiler warning).</para>
/// <para><b>Prepare inversion</b>: Java's <c>if (parameter == null) ; else if (…)</c> chain is written with a
/// <c>continue</c> on the null parameter (a bare <c>if (x) ;</c> is a C# error, CS0642).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class PaySelectionCreateFrom : SvrProcess
{
    /// <summary>Only When Discount.</summary>
    private bool p_OnlyDiscount;

    /// <summary>Only when Due.</summary>
    private bool p_OnlyDue;

    /// <summary>Include Disputed.</summary>
    private bool p_IncludeInDispute;

    /// <summary>Match Requirement.</summary>
    private string p_MatchRequirement = "N";

    /// <summary>Payment Rule.</summary>
    private string? p_PaymentRule;

    /// <summary>BPartner.</summary>
    private int p_C_BPartner_ID;

    /// <summary>BPartner Group.</summary>
    private int p_C_BP_Group_ID;

    /// <summary>Payment Selection.</summary>
    private int p_C_PaySelection_ID;

    /// <summary>Due Date.</summary>
    private DateTime? p_DueDate;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: `if (getParameter() == null) ; else if (...)`. The empty branch is a `continue` here (a bare
            //	`if (x) ;` is a C# error, CS0642) and keeps the same "skip the remaining tests" behaviour.
            if (para[i].GetParameter() is null)
            {
                continue;
            }

            if (name == "OnlyDiscount")
            {
                p_OnlyDiscount = "Y".Equals(para[i].GetParameter());
            }
            else if (name == "OnlyDue")
            {
                p_OnlyDue = "Y".Equals(para[i].GetParameter());
            }
            else if (name == "IncludeInDispute")
            {
                p_IncludeInDispute = "Y".Equals(para[i].GetParameter());
            }
            else if (name == "MatchRequirement")
            {
                p_MatchRequirement = para[i].GetParameterAsString()!;
            }
            else if (name == "PaymentRule")
            {
                p_PaymentRule = para[i].GetParameterAsString();
            }
            else if (name == "C_BPartner_ID")
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_BP_Group_ID")
            {
                p_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else if (name == "DueDate")
            {
                p_DueDate = para[i].GetParameterAsTimestamp();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_C_PaySelection_ID = GetRecord_ID();
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_PaySelection_ID=" + p_C_PaySelection_ID
                 + ", OnlyDiscount=" + p_OnlyDiscount + ", OnlyDue=" + p_OnlyDue
                 + ", IncludeInDispute=" + p_IncludeInDispute
                 + ", MatchRequirement=" + p_MatchRequirement
                 + ", PaymentRule=" + p_PaymentRule
                 + ", C_BP_Group_ID=" + p_C_BP_Group_ID + ", C_BPartner_ID=" + p_C_BPartner_ID);

        var psel = new MPaySelection(GetCtx(), p_C_PaySelection_ID, Get_TrxName());
        if (psel.GetID() == 0)
        {
            throw new ArgumentException("Not found C_PaySelection_ID=" + p_C_PaySelection_ID);
        }

        if (psel.Processed == "Y")
        {
            throw new ArgumentException("@Processed@");
        }

        if (p_DueDate is null)
        {
            p_DueDate = psel.PayDate;
        }

        //	psel.getPayDate();

        var sql = "SELECT i.C_Invoice_ID, i.C_InvoicePaySchedule_ID,"
                  //	Open
                  + " currencyConvert(invoiceOpen(i.C_Invoice_ID, i.C_InvoicePaySchedule_ID)"
                  + ",i.C_Currency_ID, ?,?, i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID)," //	##1/2 Currency_To,PayDate
                  //	Discount
                  + " currencyConvert(paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?)" //	##3 PayDate
                  + ",i.C_Currency_ID, ?,?,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID)," //	##4/5 Currency_To,PayDate
                  + " PaymentRule, IsSOTrx " //	4..6
                  + "FROM C_Invoice_v i "
                  + "LEFT OUTER JOIN C_InvoicePaySchedule ips ON (i.C_InvoicePaySchedule_ID = ips.C_InvoicePaySchedule_ID) "
                  + "WHERE IsSOTrx='N' AND IsPaid='N' AND DocStatus IN ('CO','CL')"
                  + " AND i.AD_Client_ID=?" //	##6
                  // And a payment is needed  ##7
                  + " AND invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID)-paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?) != 0.0"
                  //	Existing Payments - Will reselect Invoice if prepared but not paid 
                  //  BR3450248 - Partially paid invoice does not appear in payment selection
                  + " AND NOT EXISTS (SELECT * FROM C_PaySelectionLine psl"
                  + " INNER JOIN C_PaySelectionCheck psc ON (psl.C_PaySelectionCheck_ID=psc.C_PaySelectionCheck_ID)"
                  + " LEFT OUTER JOIN C_Payment pmt ON (pmt.C_Payment_ID=psc.C_Payment_ID)"
                  + " WHERE i.C_Invoice_ID=psl.C_Invoice_ID"
                  + " AND i.C_InvoicePaySchedule_ID is null" // include all InvoicePaySchedules - these are handled by invoiceOpen()
                  + " AND psl.IsActive='Y'"
                  + " AND (pmt.DocStatus IS NULL OR pmt.DocStatus NOT IN ('VO','RE'))"
                  + " AND psl.differenceamt = 0.0) "
                  // Avoid repeats in current PaySelection which can happen if the button is clicked more than once
                  + " AND NOT EXISTS (SELECT * FROM C_PaySelectionLine psl"
                  + " WHERE i.C_Invoice_ID=psl.C_Invoice_ID AND psl.IsActive='Y'"
                  + " AND psl.C_PaySelection_ID = ?)"; // ##8 Current selection
        //	Disputed
        if (!p_IncludeInDispute)
        {
            sql += " AND i.IsInDispute='N'";
        }

        //	PaymentRule (optional)
        if (p_PaymentRule is not null)
        {
            sql += " AND PaymentRule=?"; //	##
        }

        //	OnlyDiscount
        if (p_OnlyDiscount)
        {
            if (p_OnlyDue)
            {
                sql += " AND (";
            }
            else
            {
                sql += " AND ";
            }

            sql += "paymentTermDiscount(invoiceOpen(i.C_Invoice_ID, i.C_InvoicePaySchedule_ID), C_Currency_ID, C_PaymentTerm_ID, DateInvoiced, ?) > 0"; //	##
        }

        //	OnlyDue
        if (p_OnlyDue)
        {
            if (p_OnlyDiscount)
            {
                sql += " OR ";
            }
            else
            {
                sql += " AND ";
            }

            sql += "COALESCE(ips.duedate,paymentTermDueDate(i.C_PaymentTerm_ID, i.DateInvoiced)) <= ?"; //	##
            if (p_OnlyDiscount)
            {
                sql += ")";
            }
        }

        //	Business Partner
        if (p_C_BPartner_ID != 0)
        {
            sql += " AND C_BPartner_ID=?"; //	##
        }
        //	Business Partner Group
        else if (p_C_BP_Group_ID != 0)
        {
            sql += " AND EXISTS (SELECT * FROM C_BPartner bp "
                   + "WHERE bp.C_BPartner_ID=i.C_BPartner_ID AND bp.C_BP_Group_ID=?)"; //	##
        }

        //	PO Matching Requirement
        if (p_MatchRequirement == "P" || p_MatchRequirement == "B")
        {
            sql += " AND EXISTS (SELECT * FROM C_InvoiceLine il "
                   + "WHERE i.C_Invoice_ID=il.C_Invoice_ID"
                   + " AND QtyInvoiced=(SELECT SUM(Qty) FROM M_MatchPO m "
                   + "WHERE il.C_InvoiceLine_ID=m.C_InvoiceLine_ID))";
        }

        //	Receipt Matching Requirement
        if (p_MatchRequirement == "R" || p_MatchRequirement == "B")
        {
            sql += " AND EXISTS (SELECT * FROM C_InvoiceLine il "
                   + "WHERE i.C_Invoice_ID=il.C_Invoice_ID"
                   + " AND QtyInvoiced=(SELECT SUM(Qty) FROM M_MatchInv m "
                   + "WHERE il.C_InvoiceLine_ID=m.C_InvoiceLine_ID))";
        }

        //
        var lines = 0;
        var c_CurrencyTo_ID = psel.GetC_Currency_ID();
        try
        {
            var parameters = new List<object?>
            {
                c_CurrencyTo_ID,
                psel.PayDate,
                //
                psel.PayDate,
                c_CurrencyTo_ID,
                psel.PayDate,
                //
                psel.AD_Client_ID,
                psel.PayDate,
                psel.C_PaySelection_ID,
            };
            if (p_PaymentRule is not null)
            {
                parameters.Add(p_PaymentRule);
            }

            if (p_OnlyDiscount)
            {
                parameters.Add(psel.PayDate);
            }

            if (p_OnlyDue)
            {
                parameters.Add(p_DueDate);
            }

            if (p_C_BPartner_ID != 0)
            {
                parameters.Add(p_C_BPartner_ID);
            }
            else if (p_C_BP_Group_ID != 0)
            {
                parameters.Add(p_C_BP_Group_ID);
            }

            //
            using var pstmt = DB.PrepareStatement(sql, parameters, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var c_Invoice_ID = JdbcRead.GetInt(rs, 0);
                var c_InvoicePaySchedule_ID = JdbcRead.GetInt(rs, 1);
                var payAmt = JdbcRead.GetDecimal(rs, 2);
                if (c_Invoice_ID == 0 || payAmt == 0m)
                {
                    continue;
                }

                var discountAmt = JdbcRead.GetDecimal(rs, 3);
                var paymentRule = JdbcRead.GetString(rs, 4);
                var isSOTrx = JdbcRead.GetString(rs, 5) == "Y";
                //
                lines++;
                var pselLine = new MPaySelectionLine(psel, lines * 10, paymentRule);
                //	
                pselLine.SetInvoice(c_Invoice_ID, c_InvoicePaySchedule_ID, isSOTrx,
                    payAmt, payAmt - discountAmt, discountAmt);
                if (!pselLine.Save())
                {
                    throw new InvalidOperationException("Cannot save MPaySelectionLine");
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Java's second try/catch only closes the statement; the `using` above already disposes it.

        return "@C_PaySelectionLine_ID@  - #" + lines;
    } //	doIt
} //	PaySelectionCreateFrom
