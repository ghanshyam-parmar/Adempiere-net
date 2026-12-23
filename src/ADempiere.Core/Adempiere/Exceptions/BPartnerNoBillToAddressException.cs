using Adempiere.Core.Domains.Models;

namespace Adempiere.Exceptions;

/// <summary>Thrown when a business partner has no bill-to address.</summary>
public class BPartnerNoBillToAddressException : BPartnerException
{
    /// <summary>The message code.</summary>
    public const string AD_Message = "BPartnerNoBillToAddress";

    /// <summary>Creates the exception for a partner.</summary>
    public BPartnerNoBillToAddressException(I_C_BPartner bp)
        : base(AD_Message, bp)
    {
    }
}