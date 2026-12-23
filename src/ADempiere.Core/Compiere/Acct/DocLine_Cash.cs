using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;

namespace Compiere.Acct;

/// <summary>
/// Cash Journal Line.
/// Port of <c>org.compiere.acct.DocLine_Cash</c> (153 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>MInvoice.get(ctx, id)</c> keeps its Java spelling because that is how the ported
/// <see cref="MInvoice"/> exposes it; <see cref="MPayment"/> has the three-argument
/// <c>(ctx, C_Payment_ID, trxName)</c> constructor used by the Java code.</para>
/// <para>Public surface: <c>DocLine_Cash(X_C_CashLine, Doc_Cash)</c>, the <c>CASHTYPE_*</c> constants,
/// <c>GetCashType()</c>, <c>GetC_BankAccount_ID()</c>, <c>GetC_Invoice_ID()</c>, <c>GetAmount()</c>,
/// <c>GetDiscountAmt()</c>, <c>GetWriteOffAmt()</c>, plus every inherited <see cref="DocLine"/> member.</para>
/// <para>Assumption (absent model class): Java takes <c>MCashLine</c>, which is not ported; the constructor takes the
/// generated <see cref="X_C_CashLine"/> row (same documented substitution as <c>MCostDetail</c>'s
/// <c>MTransaction</c> -&gt; <c>X_M_Transaction</c>), which exposes every member this class reads. A future
/// <c>MCashLine</c> would derive from it and stay accepted. The header <c>Doc_Cash</c> is ported in parallel into this
/// namespace.</para>
/// <para>Java's private <c>m_DiscountAmt</c>/<c>m_WriteOffAmt</c> shadow the private fields of the same name in
/// <see cref="DocLine"/>; C# allows the same shadowing because the base fields are private, so the names are kept.
/// <c>m_C_Payment_ID</c> is only read by the constructor, exactly as in Java (no getter exists there).</para>
/// </remarks>
public class DocLine_Cash : DocLine
{
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="line">Cash line.</param>
    /// <param name="doc">Header.</param>
    public DocLine_Cash(X_C_CashLine line, Doc_Cash doc)
        : base(line, doc)
    {
        m_CashType = line.CashType;
        m_C_BankAccount_ID = line.C_BankAccount_ID;
        m_C_Invoice_ID = line.C_Invoice_ID;
        m_C_Payment_ID = line.C_Payment_ID;

        //
        if (m_C_Invoice_ID != 0)
        {
            var invoice = MInvoice.get(line.GetCtx(), m_C_Invoice_ID);
            SetC_BPartner_ID(invoice.C_BPartner_ID);
        }

        //
        if (m_C_Payment_ID != 0)
        {
            var payment = new MPayment(line.GetCtx(), m_C_Payment_ID, null);
            SetC_BPartner_ID(payment.C_BPartner_ID);
        }

        //
        m_Amount = line.Amount;
        m_DiscountAmt = line.DiscountAmt;
        m_WriteOffAmt = line.WriteOffAmt;
        SetAmount(m_Amount);
    } //  DocLine_Cash

    /// <summary>Cash Type.</summary>
    private string? m_CashType = "";

    //  AD_Reference_ID=217
    /// <summary>Charge - C.</summary>
    public const string CASHTYPE_CHARGE = "C";

    /// <summary>Difference - D.</summary>
    public const string CASHTYPE_DIFFERENCE = "D";

    /// <summary>Expense - E.</summary>
    public const string CASHTYPE_EXPENSE = "E";

    /// <summary>Invoice - I.</summary>
    public const string CASHTYPE_INVOICE = "I";

    /// <summary>Receipt - R.</summary>
    public const string CASHTYPE_RECEIPT = "R";

    /// <summary>Transfer - T.</summary>
    public const string CASHTYPE_TRANSFER = "T";

    //  References
    private int m_C_BankAccount_ID = 0;
    private int m_C_Invoice_ID = 0;
    private int m_C_Payment_ID = 0;

    //  Amounts
    private decimal? m_Amount = 0m; //	Env.ZERO
    private decimal? m_DiscountAmt = 0m; //	Env.ZERO
    private decimal? m_WriteOffAmt = 0m; //	Env.ZERO

    /// <summary>
    /// Get Cash Type.
    /// </summary>
    /// <returns>Cash type.</returns>
    public string? GetCashType()
    {
        return m_CashType;
    } //  getCashType

    /// <summary>
    /// Get Bank Account.
    /// </summary>
    /// <returns>Bank Account.</returns>
    public int GetC_BankAccount_ID()
    {
        return m_C_BankAccount_ID;
    } //  getC_BankAccount_ID

    /// <summary>
    /// Get Invoice.
    /// </summary>
    /// <returns>C_Invoice_ID.</returns>
    public int GetC_Invoice_ID()
    {
        return m_C_Invoice_ID;
    } //  getC_Invoice_ID

    /// <summary>
    /// Get Amount.
    /// </summary>
    /// <returns>Payment Amount.</returns>
    public decimal? GetAmount()
    {
        return m_Amount;
    }

    /// <summary>
    /// Get Discount.
    /// </summary>
    /// <returns>Discount Amount.</returns>
    public decimal? GetDiscountAmt()
    {
        return m_DiscountAmt;
    }

    /// <summary>
    /// Get WriteOff.
    /// </summary>
    /// <returns>Write-Off Amount.</returns>
    public decimal? GetWriteOffAmt()
    {
        return m_WriteOffAmt;
    }
} //  DocLine_Cash
