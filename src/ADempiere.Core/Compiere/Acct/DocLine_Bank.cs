using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Bank Statement Line.
/// Port of <c>org.compiere.acct.DocLine_Bank</c> (124 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> are only used through
/// <see cref="DB.GetSQLValue(string?, string, object?[])"/>.</para>
/// <para>Public surface: <c>DocLine_Bank(X_C_BankStatementLine, Doc_BankStatement)</c>, <c>GetC_Payment_ID()</c>,
/// <c>GetAD_Org_ID(bool)</c>, <c>IsReversal()</c>, <c>GetInterestAmt()</c>, <c>GetStmtAmt()</c>,
/// <c>GetTrxAmt()</c>, plus every inherited <see cref="DocLine"/> member.</para>
/// <para>Assumption (absent model class): Java takes <c>MBankStatementLine</c>, which is not ported. Following the
/// documented absent-model substitution already used by the compiled <c>MCostDetail</c> port
/// (<c>MTransaction</c> -&gt; <c>X_M_Transaction</c>), the constructor takes the generated
/// <see cref="X_C_BankStatementLine"/> row, which exposes every member this class reads; a future
/// <c>MBankStatementLine</c> would derive from it and stay accepted. The header <c>Doc_BankStatement</c> is ported in
/// parallel into this namespace.</para>
/// <para>Java's <c>line.isReversal()</c> is a generated flag; the port stores flags as the <c>"Y"</c>/<c>"N"</c>
/// strings of the generated column, so the comparison is <c>== "Y"</c>.</para>
/// </remarks>
public class DocLine_Bank : DocLine
{
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="line">Statement line.</param>
    /// <param name="doc">Header.</param>
    public DocLine_Bank(X_C_BankStatementLine line, Doc_BankStatement doc)
        : base(line, doc)
    {
        m_C_Payment_ID = line.C_Payment_ID;
        m_IsReversal = line.IsReversal == "Y"; //	Java line.isReversal()
        //
        m_StmtAmt = line.StmtAmt;
        m_InterestAmt = line.InterestAmt;
        m_TrxAmt = line.TrxAmt;
        //
        SetDateDoc(line.ValutaDate);
        SetDateAcct(doc.GetDateAcct()); // adaxa-pb use statement date
        SetC_BPartner_ID(line.C_BPartner_ID);
    } //  DocLine_Bank

    /// <summary>Reversal Flag.</summary>
    private bool m_IsReversal = false;

    /// <summary>Payment.</summary>
    private int m_C_Payment_ID = 0;

    private decimal? m_TrxAmt = 0m; //	Env.ZERO
    private decimal? m_StmtAmt = 0m; //	Env.ZERO
    private decimal? m_InterestAmt = 0m; //	Env.ZERO

    /// <summary>
    /// Get Payment.
    /// </summary>
    /// <returns>C_Paymnet_ID.</returns>
    public int GetC_Payment_ID()
    {
        return m_C_Payment_ID;
    } //  getC_Payment_ID

    /// <summary>
    /// Get AD_Org_ID.
    /// </summary>
    /// <param name="payment">If true get Org from payment.</param>
    /// <returns>Org.</returns>
    public int GetAD_Org_ID(bool payment)
    {
        if (payment && GetC_Payment_ID() != 0)
        {
            const string sql = "SELECT AD_Org_ID FROM C_Payment WHERE C_Payment_ID=?";
            var id = DB.GetSQLValue(null, sql, GetC_Payment_ID());
            if (id > 0)
            {
                return id;
            }
        }

        return base.GetAD_Org_ID();
    } //	getAD_Org_ID

    /// <summary>
    /// Is Reversal.
    /// </summary>
    /// <returns><see langword="true"/> if reversal.</returns>
    public bool IsReversal()
    {
        return m_IsReversal;
    } //  isReversal

    /// <summary>
    /// Get Interest.
    /// </summary>
    /// <returns>InterestAmount.</returns>
    public decimal? GetInterestAmt()
    {
        return m_InterestAmt;
    } //  getInterestAmt

    /// <summary>
    /// Get Statement.
    /// </summary>
    /// <returns>Statement Amount.</returns>
    public decimal? GetStmtAmt()
    {
        return m_StmtAmt;
    } //  getStrmtAmt

    /// <summary>
    /// Get Transaction.
    /// </summary>
    /// <returns>Transaction amount.</returns>
    public decimal? GetTrxAmt()
    {
        return m_TrxAmt;
    } //  getTrxAmt
} //  DocLine_Bank
