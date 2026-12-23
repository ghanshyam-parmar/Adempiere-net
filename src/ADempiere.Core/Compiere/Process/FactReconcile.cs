using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Suspense account reconciliation report.
/// Port of <c>org.compiere.process.FactReconcile</c> (212 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>ProcessInfoParameter[]</c> loop → the port's <see cref="ProcessInfoParameter"/> array; Java's
/// <c>if (para[i].getParameter() == null) ; else if (…)</c> empty then-branch becomes an empty braced block (an empty
/// statement is CS0642). <c>(Timestamp)para[i].getParameter()</c> → <see cref="ProcessInfoParameter.GetParameterAsTimestamp()"/>;
/// <c>(Timestamp)para[i].getParameter_To()</c> → <see cref="ProcessInfoParameter.GetParameterToAsTimestamp()"/>.</item>
/// <item><c>MElementValue.getName()</c> → the generated <c>Name</c> property of <see cref="MElementValue"/>;
/// <c>account.get_ID()</c> → <see cref="PO.GetID()"/>.</item>
/// <item><c>MRule.get(ctx, id)</c> → <see cref="MRule.Get(IDictionary{string,object?}, int)"/> (returns the row or
/// <see langword="null"/>); <c>rule.is_new()</c> → <see cref="PO.Is_New()"/>; <c>getRuleType()</c>/<c>getEventType()</c>/
/// <c>getScript()</c> → the generated <c>RuleType</c>/<c>EventType</c>/<c>Script</c> properties, compared with the Java
/// literals <c>"Q"</c>/<c>"R"</c>. A <see langword="null"/> script keeps Java's <c>String.valueOf(null) == "null"</c>
/// rendering by explicitly selecting <c>"null"</c>.</item>
/// <item><c>DB.TO_DATE(Timestamp)</c> → <see cref="DB.To_Date(DateTime)"/>; the nullable parameter dates are
/// pattern-matched instead of dereferenced.</item>
/// <item><c>DB.prepareStatement(sql, trxName)</c> + <c>pstmt.setInt(1, account.get_ID())</c> +
/// <c>pstmt.executeUpdate()</c> → <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/> with the
/// same positional value (Java's three statements are re-prepared; the port executes the same SQL with the same bind
/// values). <c>catch (SQLException e)</c> → <see cref="DBException"/> (no checked exceptions in C#, so the catch is
/// <see cref="Exception"/>); <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</item>
/// <item><c>log.info/fine</c> → <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>;
/// <c>log.log(Level.SEVERE/FINE, …)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// </list>
/// <para>Omitted Java members: the unused local <c>PreparedStatement pstmt</c>/<c>ResultSet rs</c> pair and the
/// <c>finally { DB.close(rs, pstmt); }</c> block (the port's <c>DB.ExecuteUpdateEx</c> owns/disposes its own statement).
/// The Java comment block with the example matching rules is preserved as a C# comment.</para>
/// <para>Note: the Java local <c>account</c> can be <see langword="null"/> when no <c>Account_ID</c> parameter was given;
/// Java then throws a <see cref="NullReferenceException"/> inside <c>doIt</c>. The port keeps the same dereference
/// (<c>account!</c>) so the failure surfaces (it is a <see cref="SystemException"/>-class failure, not a DB failure, so
/// the <see cref="DBException"/> catch does not swallow it).</para>
/// </remarks>
public class FactReconcile : SvrProcess
{
    /// <summary>The suspense account.</summary>
    private MElementValue? account;

    /// <summary>The matching rule.</summary>
    private int ruleID;

    /// <summary>Account date from.</summary>
    private DateTime? p_DateAcct_From;

    /// <summary>Account date to.</summary>
    private DateTime? p_DateAcct_To;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var accountID = 0;
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java's empty statement: a parameter without a value is ignored.
            }
            else if ("AD_Rule_ID".Equals(name, StringComparison.Ordinal))
            {
                ruleID = para[i].GetParameterAsInt();
            }
            else if ("Account_ID".Equals(name, StringComparison.Ordinal))
            {
                accountID = para[i].GetParameterAsInt();
            }
            else if ("DateAcct".Equals(name, StringComparison.Ordinal))
            {
                p_DateAcct_From = para[i].GetParameterAsTimestamp();
                p_DateAcct_To = para[i].GetParameterToAsTimestamp();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }

            if (accountID > 0)
            {
                account = new MElementValue(GetCtx(), accountID, Get_TrxName());
            }
        }
    }	//	prepare

    /// <summary>
    /// DoIt.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("Reconcile Account: " + account?.Name);

        var subselect = "null";

        var rule = MRule.Get(GetCtx(), ruleID);

        if (rule is null || rule.Is_New() || !"Q".Equals(rule.RuleType, StringComparison.Ordinal)
            || !"R".Equals(rule.EventType, StringComparison.Ordinal))
        {
            return "Invalid rule for account reconciliation.";
        }
        else
        {
            subselect = rule.Script ?? "null";
        }

        log.Log(LogLevel.Fine, "Rule subselect: " + subselect);

        /*  example matching rules:
         *
         *
        // ar/ap TRade (Receivables/Vendor Liability)
        if ( type.equals("TR") )
            subselect = " (CASE WHEN fa.AD_Table_ID = " + MInvoice.Table_ID +
            " THEN 'C_Invoice:' || fa.Record_ID " +
            " WHEN fa.AD_Table_ID = " + MAllocationHdr.Table_ID +
            " THEN (SELECT 'C_Invoice:' || al.C_Invoice_ID FROM C_AllocationLine al " +
            " WHERE al.C_AllocationHdr_ID = fa.Record_ID " +
            " AND al.C_AllocationLine_ID = fa.Line_ID ) END)";
        // Bank in Transit
        else if ( type.equals("BT"))
            subselect = " (CASE WHEN fa.AD_Table_ID = " + MPayment.Table_ID +
            " THEN 'C_Payment:' || fa.Record_ID " +
            " WHEN fa.AD_Table_ID = " + MBankStatement.Table_ID +
            " THEN (SELECT 'C_Payment:' || bsl.C_Payment_ID FROM C_BankStatementLine bsl " +
            " WHERE bsl.C_BankStatement_ID = fa.Record_ID " +
            " AND bsl.C_BankStatementLine_ID = fa.Line_ID ) END)";
        // Payment Clearing (unallocated cash/payment selection)
        else if ( type.equals("PC") )
            subselect = " (CASE WHEN fa.AD_Table_ID = " + MPayment.Table_ID +
            " THEN 'C_Payment:' || fa.Record_ID " +
            " WHEN fa.AD_Table_ID = " + MAllocationHdr.Table_ID +
            " THEN (SELECT 'C_Payment:' || al.C_Payment_ID FROM C_AllocationLine al " +
            " WHERE al.C_AllocationHdr_ID = fa.Record_ID " +
            " AND al.C_AllocationLine_ID = fa.Line_ID ) END)";

            */

        // Set dates
        var dateWhere = "";

        if (p_DateAcct_From is { } dateAcctFrom)
        {
            dateWhere += " AND TRUNC(f.DateAcct, 'DD') >= " + DB.To_Date(dateAcctFrom);
        }
        if (p_DateAcct_To is { } dateAcctTo)
        {
            dateWhere += " AND TRUNC(f.DateAcct, 'DD') <= " + DB.To_Date(dateAcctTo);
        }

        var sql = "";

        log.Info("AD_PInstance_ID= " + GetAD_PInstance_ID());

        var count = 0;
        var unmatched = 0;
        try
        {
            // add new facts into reconciliation table
            sql = "INSERT into Fact_Reconciliation " +
                "(AD_Client_ID, AD_Org_ID, Created, CreatedBy, Updated, UpdatedBy, " +
                "IsActive, Fact_Acct_ID) " +
                "SELECT AD_Client_ID, AD_Org_ID, Created, CreatedBy, " +
                "Updated, UpdatedBy, IsActive, " +
                "Fact_Acct_ID " +
                "FROM Fact_Acct f " +
                "WHERE Account_ID = ? " +
                "AND NOT EXISTS (SELECT 1 FROM Fact_Reconciliation r " +
                "WHERE r.Fact_Acct_ID = f.Fact_Acct_ID) ";

            count = DB.ExecuteUpdateEx(sql, [account!.GetID()], Get_TrxName());
            log.Log(LogLevel.Fine, "Inserted " + count + " new facts into Fact_Reconciliation");

            // set the matchcode based on the rule found in AD_Rule
            // which is a sql fragment that returns a string based on the accounting fact
            sql = "UPDATE Fact_Reconciliation " +
                "SET MatchCode = (" + subselect +
                " ) " +
                "WHERE MatchCode is null " +
                "AND (SELECT f.Account_ID FROM Fact_Acct f " +
                "     WHERE f.Fact_Acct_ID = Fact_Reconciliation.Fact_Acct_ID " + dateWhere +
                ") = ? " +
                "AND ( " + subselect +
                " ) IS NOT NULL ";

            count = DB.ExecuteUpdateEx(sql, [account!.GetID()], Get_TrxName());

            log.Log(LogLevel.Fine, "Updated " + count + " match codes.");

            // remove any matchcodes that don't balance to zero
            sql = "UPDATE Fact_Reconciliation " +
            "SET MatchCode = null " +
            " WHERE  (SELECT f1.Account_ID FROM Fact_Acct f1 " +
            "         WHERE f1.Fact_Acct_ID=Fact_Reconciliation.Fact_Acct_ID) = ? " +
            " AND (SELECT SUM(f2.amtacctdr-f2.amtacctcr) FROM Fact_Reconciliation r " +
                "    INNER JOIN Fact_Acct f2 ON (f2.Fact_Acct_ID = r.Fact_Acct_ID) " +
                "       WHERE r.MatchCode=Fact_Reconciliation.MatchCode" +
                "       AND f2.Account_ID = ?) <> 0 " +
            " AND MatchCode IS NOT NULL";

            unmatched = DB.ExecuteUpdateEx(sql, [account!.GetID(), account!.GetID()], Get_TrxName());

            log.Log(LogLevel.Fine, "Cleared match codes from " + unmatched + " unreconciled facts.");
        }
        catch (DBException e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return e.Message;
        }

        return "Matched " + (count - unmatched) + " facts";
    }	//	doIt
}	//	FactReconcile
