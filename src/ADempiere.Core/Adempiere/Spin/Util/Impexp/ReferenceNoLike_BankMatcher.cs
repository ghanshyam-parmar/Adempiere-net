using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util.Impexp;

/// <summary>
/// Bank statement matcher that finds the payment of an imported statement line by a "like" comparison on the
/// reference number only.
/// Port of <c>org.spin.util.impexp.ReferenceNoLike_BankMatcher</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Missing interface</b>: <c>org.compiere.impexp.BankStatementMatcherInterface</c> is not ported (the
/// <c>Compiere\Impexp</c> area is empty), so this class declares the same public members without implementing an
/// interface. Re-derive it from <c>BankStatementMatcherInterface</c> and delete this note once that interface and
/// <c>MBankStatementLine</c> are ported.</item>
/// <item><b>Omitted overload</b>: Java's <c>findMatch(MBankStatementLine bsl, …)</c> overload always answers
/// <see langword="null"/>; it is omitted because <c>MBankStatementLine</c> is not ported. Nothing is lost
/// behaviourally.</item>
/// <item><c>java.util.List&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>ArrayList&lt;Object&gt;</c> → <see cref="List{T}"/> of
/// <see cref="object"/>.</item>
/// <item><b>Java collection text in SQL</b>: Java builds the <c>IN</c> lists with
/// <c>list.toString().replace('[','(').replace(']',')')</c>, i.e. <c>[1, 2]</c> → <c>(1, 2)</c>; the port reproduces
/// that text through <see cref="ToSqlInClause"/> (.NET's <c>List&lt;T&gt;.ToString()</c> is the type name).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>: <c>ibs.getTrxAmt()</c> is <see cref="decimal"/>? in the generated
/// row, so <c>?? 0m</c> keeps Java's non-null contract; the receipt test and sign inversion match Java's
/// <c>compareTo(Env.ZERO)</c>/<c>negate()</c> (<c>Env.ZERO</c> → <c>0m</c>).</item>
/// <item><c>DB.getSQLValue(trxName, sql, List)</c> → <see cref="DB.GetSQLValue(string?, string, object?[])"/> with the
/// parameter list spread with <c>ToArray()</c>; <c>Util.isEmpty</c> →
/// <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified to obey the port's naming rule).</item>
/// <item><c>getAD_Client_ID</c>/<c>getC_Payment_ID</c>/… → the generated row properties
/// (<see cref="X_I_BankStatement.AD_Client_ID"/>, <see cref="X_I_BankStatement.C_Payment_ID"/>, …);
/// <c>get_TrxName()</c> → <see cref="PO.Get_TrxName"/>.</item>
/// </list>
/// </remarks>
/// <seealso href="https://github.com/adempiere/adempiere/issues/1807"/>
public class ReferenceNoLike_BankMatcher
{
    /// <summary>Creates the matcher.</summary>
    public ReferenceNoLike_BankMatcher()
    {
    }

    /// <summary>
    /// Matches an imported bank-statement line against the payments of the client by reference number.
    /// </summary>
    /// <param name="ibs">Bank statement import line.</param>
    /// <param name="includedPayments">Payments that may be matched, or <see langword="null"/> for all.</param>
    /// <param name="exludedPayments">Payments that must not be matched, or <see langword="null"/>.</param>
    /// <returns>The match information (never <see langword="null"/>; empty when nothing matched).</returns>
    public BankStatementMatchInfo FindMatch(
        X_I_BankStatement ibs,
        List<int>? includedPayments,
        List<int>? exludedPayments)
    {
        var paymentWhereClause = new StringBuilder();
        if (includedPayments is { Count: > 0 })
        {
            paymentWhereClause.Append(" AND ").Append("p.C_Payment_ID").Append(" IN")
                .Append(ToSqlInClause(includedPayments));
        }

        if (exludedPayments is { Count: > 0 })
        {
            paymentWhereClause.Append(" AND ").Append("p.C_Payment_ID").Append(" NOT IN")
                .Append(ToSqlInClause(exludedPayments));
        }

        var info = new BankStatementMatchInfo();
        // Validate
        if (ibs.C_Payment_ID != 0)
        {
            return info;
        }

        const string orderValue = " DESC NULLS LAST";
        var sql = new StringBuilder("SELECT p.C_Payment_ID "
                                    + "FROM C_Payment p "
                                    + "WHERE p.AD_Client_ID = ? ");
        if (paymentWhereClause.Length > 0)
        {
            sql.Append(paymentWhereClause);
        }

        // Were
        var where = new StringBuilder();
        var orderByClause = new StringBuilder(" ORDER BY ");
        // Search criteria
        List<object?> parameters = [];
        // Client
        parameters.Add(ibs.AD_Client_ID);
        // For reference
        if (!Compiere.Util.Util.IsEmpty(ibs.ReferenceNo))
        {
            where.Append("? LIKE '%' || p.CheckNo || '%' ");
            where.Append("OR ? LIKE '%' || p.DocumentNo || '%' ");
            where.Append("OR p.CheckNo LIKE ? ");
            where.Append("OR p.DocumentNo LIKE ?");
            parameters.Add(ibs.ReferenceNo!.Trim());
            parameters.Add(ibs.ReferenceNo!.Trim());
            parameters.Add("%" + ibs.ReferenceNo!.Trim() + "%");
            parameters.Add("%" + ibs.ReferenceNo!.Trim() + "%");
        }

        // Add
        if (where.Length > 0)
        {
            where.Insert(0, "AND (").Append(")");
        }

        // Add Currency
        if (!Compiere.Util.Util.IsEmpty(ibs.ISO_Code))
        {
            where.Append(
                " AND EXISTS(SELECT 1 FROM C_Currency c WHERE c.C_Currency_ID = p.C_Currency_ID AND c.ISO_Code = ?) ");
            parameters.Add(ibs.ISO_Code);
        }
        else if (ibs.C_Currency_ID != 0)
        {
            where.Append(" AND p.C_Currency_ID = ? ");
            parameters.Add(ibs.C_Currency_ID);
        }

        // For Amount
        if (where.Length > 0)
        {
            where.Append(" AND ");
        }

        // Validate amount for it
        var trxAmt = ibs.TrxAmt ?? 0m;
        var isReceipt = trxAmt.CompareTo(0m) > 0;
        where.Append("(p.PayAmt = ? ");
        parameters.Add(isReceipt
            ? trxAmt
            : -trxAmt);
        // Add Receipt
        where.Append("AND p.IsReceipt = ? )");
        parameters.Add(isReceipt);
        // For Account
        if (where.Length > 0)
        {
            where.Append(" AND ");
        }

        where.Append("(p.C_BankAccount_ID = ?)");
        parameters.Add(ibs.C_BankAccount_ID);
        // Additional validation
        where.Append(" AND p.DocStatus IN('CO', 'CL')");
        where.Append(" AND p.IsReconciled = 'N'");
        where.Append(" AND NOT EXISTS(SELECT 1 FROM I_BankStatement i WHERE i.C_Payment_ID = p.C_Payment_ID) ");
        // Add Order By
        orderByClause.Append("p.DateTrx ASC");
        orderByClause.Append(", p.DocumentNo").Append(orderValue);
        orderByClause.Append(", p.CheckNo").Append(orderValue);
        orderByClause.Append(", p.Description").Append(orderValue);
        // Add where
        sql.Append(where);
        // Add Order By
        sql.Append(orderByClause);
        // Find payment
        var paymentId = DB.GetSQLValue(ibs.Get_TrxName(), sql.ToString(), parameters.ToArray());
        // set if exits
        if (paymentId > 0)
        {
            info.SetC_Payment_ID(paymentId);
        }

        return info;
    }

    /// <summary>
    /// Renders a list the way Java's <c>List.toString()</c> does before the bracket replacement
    /// (<c>"[1, 2, 3]"</c> → <c>"(1, 2, 3)"</c>). The replacement is folded into the format here because both
    /// delimiters are always replaced by the caller in Java.
    /// </summary>
    /// <param name="values">The values to render.</param>
    private static string ToSqlInClause(List<int> values)
        => "(" + string.Join(", ", values) + ")";
}
