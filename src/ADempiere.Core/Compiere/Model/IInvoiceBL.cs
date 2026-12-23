using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Invoice business-logic contract.
/// Port of <c>org.compiere.model.IInvoiceBL</c>.
/// </summary>
public interface IInvoiceBL
{
    /// <summary>Writes off an invoice.</summary>
    void WriteOffInvoice(I_C_Invoice invoice, decimal? openAmt, string? description);
}
