using Adempiere.Core.Domains.Models;

namespace Adempiere.Exceptions;

/// <summary>Thrown when an invoice is already fully matched.</summary>
public class InvoiceFullyMatchedException : AdempiereException
{
    /// <summary>The message code.</summary>
    public const string AD_Message = "InvoiceFullyMatched";

    /// <summary>Creates the exception.</summary>
    public InvoiceFullyMatchedException()
        : base("@" + AD_Message + "@")
    {
    }
}