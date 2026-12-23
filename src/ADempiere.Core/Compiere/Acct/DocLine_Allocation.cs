using System.Text;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Allocation Line.
/// Port of <c>org.compiere.acct.DocLine_Allocation</c> (166 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>StringBuffer</c> -&gt;
/// <see cref="StringBuilder"/>; <c>java.util.Properties</c> is inherited from <see cref="DocLine"/>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> are used only through <see cref="DB.GetSQLValue(string?, string, object?[])"/>.
/// Java's private <c>m_DiscountAmt</c>/<c>m_WriteOffAmt</c>/<c>m_OverUnderAmt</c> shadow the private fields of the same
/// name in <see cref="DocLine"/>; C# allows the same shadowing because the base fields are private, so the names are
/// kept.</para>
/// <para>Public surface: <c>DocLine_Allocation(MAllocationLine, Doc)</c>, <c>GetInvoiceC_Currency_ID()</c>,
/// <c>GetC_Order_ID()</c>, <c>GetC_Charge_ID()</c>, <c>GetDiscountAmt()</c>, <c>GetOverUnderAmt()</c>,
/// <c>GetWriteOffAmt()</c>, <c>GetC_CashLine_ID()</c>, <c>GetC_Invoice_ID()</c>, <c>GetC_Payment_ID()</c>,
/// <c>ToString()</c>, plus every inherited <see cref="DocLine"/> member.</para>
/// <para>Assumption: <see cref="MAllocationLine"/> is already ported in <c>Compiere.Model.Documents</c> (staged
/// alongside <c>MAllocationHdr</c>); its generated column accessors are properties
/// (<c>C_Payment_ID</c>, <c>C_CashLine_ID</c>, <c>C_Invoice_ID</c>, <c>C_Order_ID</c>, <c>Amount</c>,
/// <c>DiscountAmt</c>, <c>WriteOffAmt</c>, <c>OverUnderAmt</c>). The Adaxa <c>C_Charge_ID</c> column is not a
/// generated property of that class, so Java's <c>get_Value("C_Charge_ID")</c> stays a generic read.</para>
/// </remarks>
public class DocLine_Allocation : DocLine
{
    /// <summary>
    /// DocLine_Allocation.
    /// </summary>
    /// <param name="line">Allocation line.</param>
    /// <param name="doc">Header.</param>
    public DocLine_Allocation(MAllocationLine line, Doc doc)
        : base(line, doc)
    {
        m_C_Payment_ID = line.C_Payment_ID;
        m_C_CashLine_ID = line.C_CashLine_ID;
        m_C_Invoice_ID = line.C_Invoice_ID;
        m_C_Order_ID = line.C_Order_ID;

        //
        // Adaxa Paul
        m_C_Charge_ID = line.Get_Value("C_Charge_ID") is int chargeId ? chargeId : 0;

        SetAmount(line.Amount);
        m_DiscountAmt = line.DiscountAmt;
        m_WriteOffAmt = line.WriteOffAmt;
        m_OverUnderAmt = line.OverUnderAmt;
    } //	DocLine_Allocation

    private int m_C_Invoice_ID;
    private int m_C_Payment_ID;
    private int m_C_CashLine_ID;
    private int m_C_Order_ID;

    /// <summary>
    /// adaxa-pb
    /// </summary>
    private int m_C_Charge_ID;

    private decimal? m_DiscountAmt;
    private decimal? m_WriteOffAmt;
    private decimal? m_OverUnderAmt;

    /// <summary>
    /// Get Invoice C_Currency_ID.
    /// </summary>
    /// <returns>0 if no invoice, -1 if not found.</returns>
    public int GetInvoiceC_Currency_ID()
    {
        if (m_C_Invoice_ID == 0)
        {
            return 0;
        }

        const string sql = "SELECT C_Currency_ID "
                           + "FROM C_Invoice "
                           + "WHERE C_Invoice_ID=?";
        return DB.GetSQLValue(null, sql, m_C_Invoice_ID);
    } //	getInvoiceC_Currency_ID

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("DocLine_Allocation[");
        sb.Append(GetID())
            .Append(",Amt=").Append(GetAmtSource())
            .Append(",Discount=").Append(GetDiscountAmt())
            .Append(",WriteOff=").Append(GetWriteOffAmt())
            .Append(",OverUnderAmt=").Append(GetOverUnderAmt())
            .Append(" - C_Payment_ID=").Append(m_C_Payment_ID)
            .Append(",C_CashLine_ID=").Append(m_C_CashLine_ID)
            .Append(",C_Invoice_ID=").Append(m_C_Invoice_ID)
            .Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Get C_Order_ID.
    /// </summary>
    /// <returns>The C_Order_ID.</returns>
    public int GetC_Order_ID()
    {
        return m_C_Order_ID;
    }

    /// <summary>
    /// adaxa-pb
    /// </summary>
    /// <returns>The C_Charge_ID.</returns>
    /// <remarks>Java overrides <see cref="DocLine.GetC_Charge_ID"/> here (the base member is declared virtual for that
    /// reason), returning the value cached from the Adaxa <c>C_Charge_ID</c> column.</remarks>
    public override int GetC_Charge_ID()
    {
        return m_C_Charge_ID;
    }

    /// <summary>
    /// Get the discount amount.
    /// </summary>
    /// <returns>The discountAmt.</returns>
    public decimal? GetDiscountAmt()
    {
        return m_DiscountAmt;
    }

    /// <summary>
    /// Get the over/under amount.
    /// </summary>
    /// <returns>The overUnderAmt.</returns>
    public decimal? GetOverUnderAmt()
    {
        return m_OverUnderAmt;
    }

    /// <summary>
    /// Get the write-off amount.
    /// </summary>
    /// <returns>The writeOffAmt.</returns>
    public decimal? GetWriteOffAmt()
    {
        return m_WriteOffAmt;
    }

    /// <summary>
    /// Get the cash line id.
    /// </summary>
    /// <returns>The c_CashLine_ID.</returns>
    public int GetC_CashLine_ID()
    {
        return m_C_CashLine_ID;
    }

    /// <summary>
    /// Get the invoice id.
    /// </summary>
    /// <returns>The c_Invoice_ID.</returns>
    public int GetC_Invoice_ID()
    {
        return m_C_Invoice_ID;
    }

    /// <summary>
    /// Get the payment id.
    /// </summary>
    /// <returns>The c_Payment_ID.</returns>
    public int GetC_Payment_ID()
    {
        return m_C_Payment_ID;
    }
} //	DocLine_Allocation
