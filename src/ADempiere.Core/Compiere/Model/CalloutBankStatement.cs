using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank Statement Callout.
/// Line-for-line port of <c>org.compiere.model.CalloutBankStatement</c> (159 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>), whose
/// <see cref="CalloutEngine.Start"/> dispatches <c>AD_Column.Callout</c> to <see cref="BankAccount"/>,
/// <see cref="Amount"/> and <see cref="Payment"/> (Java <c>bankAccount</c>/<c>amount</c>/<c>payment</c>; the port uses
/// PascalCase and <see cref="CalloutEngine.GetMethod"/> accepts both forms).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?.</description></item>
/// <item><description><c>MBankAccount.get(ctx, C_BankAccount_ID)</c> → <see cref="MBankAccount.Get"/> (already ported,
/// cached) and <c>ba.load(...)</c> → <see cref="PO.Load"/>; Java's generated
/// <c>MBankAccount.getCurrentBalance()</c> is the generated <see cref="X_C_BankAccount.CurrentBalance"/> property of the
/// ported row (<see cref="MBankAccount"/> inherits it; Java's <c>M</c> class adds no getter).</description></item>
/// <item><description><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>
/// and <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based <c>rs.getBigDecimal(1)</c> → 0-based
/// <see cref="JdbcRead.GetDecimal(System.Data.Common.DbDataReader,int)"/>; <c>DB.close(rs, pstmt)</c> →
/// <c>using</c> declarations.</description></item>
/// <item><description><c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no arithmetic constants);
/// Java's <c>null → Env.ZERO</c> guards are kept. <c>BigDecimal.compareTo(Env.ZERO) == 0</c> → <c>stmt == 0m</c>.</description></item>
/// <item><description><b>Casts</b>: <c>((Integer)value).intValue()</c> → <c>value as int?</c> with Java's null/zero
/// guard kept; <c>(BigDecimal)value</c>/<c>(BigDecimal)mTab.getValue(...)</c> → <c>as decimal?</c>.</description></item>
/// <item><description><c>SQLException</c> → <see cref="Exception"/> (C# has no checked exceptions);
/// <c>log.log(Level.SEVERE, …)</c> → the inherited <see cref="CalloutEngine.Log"/>; <c>e.getLocalizedMessage()</c> →
/// <see cref="Exception.Message"/>. The re-calculation call <c>amount(...)</c> becomes <see cref="Amount"/>.</description></item>
/// </list>
/// <para><b>Location</b>: staging folder <c>Compiere/Model/Staging</c> (compile-isolated); eventual home
/// <c>Compiere/Model/CalloutBankStatement.cs</c> in namespace <see cref="Compiere.Model"/>.</para>
/// </remarks>
public class CalloutBankStatement : CalloutEngine
{
    /// <summary>
    /// Bank Account Changed: updates the beginning balance (Java <c>bankAccount</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value (the selected <c>C_BankAccount_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string BankAccount(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (value is null)
        {
            return "";
        }

        var cBankAccountId = (int)value!;
        var ba = MBankAccount.Get(ctx, cBankAccountId);
        ba.Load(ba.Get_TrxName());
        gridTab.SetValue("BeginningBalance", ba.CurrentBalance);
        return "";
    } //	bankAccount

    /// <summary>
    /// BankStmt - Amount: calculates <c>ChargeAmt = StmtAmt - TrxAmt - InterestAmt</c> or, if the charge is entered,
    /// <c>InterestAmt = StmtAmt - TrxAmt - ChargeAmt</c> (Java <c>amount</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Amount(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        //  Get Stmt & Trx
        var stmt = gridTab.GetValue("StmtAmt") as decimal? ?? 0m;
        var trx = gridTab.GetValue("TrxAmt") as decimal? ?? 0m;
        var bd = stmt - trx;

        //  Charge - calculate Interest
        if (gridField.GetColumnName() == "ChargeAmt")
        {
            var charge = value as decimal? ?? 0m;
            bd -= charge;
            //	log.trace(log.l5_DData, "Interest (" + bd + ") = Stmt(" + stmt + ") - Trx(" + trx + ") - Charge(" + charge + ")");
            gridTab.SetValue("InterestAmt", bd);
        }
        //  Calculate Charge
        else
        {
            var interest = gridTab.GetValue("InterestAmt") as decimal? ?? 0m;
            bd -= interest;
            //	log.trace(log.l5_DData, "Charge (" + bd + ") = Stmt(" + stmt + ") - Trx(" + trx + ") - Interest(" + interest + ")");
            gridTab.SetValue("ChargeAmt", bd);
        }

        return "";
    } //  amount

    /// <summary>
    /// BankStmt - Payment: updates the transaction amount when a payment is selected (Java <c>payment</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value (the selected <c>C_Payment_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Payment(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        var cPaymentId = value as int?;
        if (cPaymentId is null or 0)
        {
            return "";
        }

        var paymentId = cPaymentId.GetValueOrDefault();
        //
        var stmt = gridTab.GetValue("StmtAmt") as decimal? ?? 0m;

        const string Sql = "SELECT PayAmt FROM C_Payment_v WHERE C_Payment_ID=?"; //	1
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [paymentId]);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                var bd = JdbcRead.GetDecimal(rs, 0);
                gridTab.SetValue("TrxAmt", bd);
                if (stmt == 0m)
                {
                    gridTab.SetValue("StmtAmt", bd);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "BankStmt_Payment", e);
            return e.Message;
        }

        //  Recalculate Amounts
        Amount(ctx, windowNo, gridTab, gridField, value);
        return "";
    } //	payment
} //	CalloutBankStatement
