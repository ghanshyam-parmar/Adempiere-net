namespace Compiere.Model;

/// <summary>
/// Result of matching a bank statement line to a partner/payment/invoice.
/// Port of <c>org.compiere.model.BankStatementMatchInfo</c>.
/// </summary>
public class BankStatementMatchInfo
{
    private int m_C_BPartner_ID;
    private int m_C_Payment_ID;
    private int m_C_Invoice_ID;

    /// <summary>Creates an empty match info.</summary>
    public BankStatementMatchInfo()
    {
    }

    /// <summary>Whether anything matched.</summary>
    public bool IsMatched()
        => m_C_BPartner_ID > 0 || m_C_Payment_ID > 0 || m_C_Invoice_ID > 0;

    /// <summary>The matched business partner.</summary>
    public int GetC_BPartner_ID() => m_C_BPartner_ID;

    /// <summary>Sets the matched business partner.</summary>
    public void SetC_BPartner_ID(int cBPartnerId) => m_C_BPartner_ID = cBPartnerId;

    /// <summary>The matched payment.</summary>
    public int GetC_Payment_ID() => m_C_Payment_ID;

    /// <summary>Sets the matched payment.</summary>
    public void SetC_Payment_ID(int cPaymentId) => m_C_Payment_ID = cPaymentId;

    /// <summary>The matched invoice.</summary>
    public int GetC_Invoice_ID() => m_C_Invoice_ID;

    /// <summary>Sets the matched invoice.</summary>
    public void SetC_Invoice_ID(int cInvoiceId) => m_C_Invoice_ID = cInvoiceId;
}
