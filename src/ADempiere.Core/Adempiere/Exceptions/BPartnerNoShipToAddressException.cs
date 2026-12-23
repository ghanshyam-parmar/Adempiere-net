using Adempiere.Core.Domains.Models;

namespace Adempiere.Exceptions;

/// <summary>Thrown when a business partner has no ship-to address.</summary>
public class BPartnerNoShipToAddressException : BPartnerException
{
    /// <summary>The message code.</summary>
    public const string AD_Message = "BPartnerNoShipToAddress";

    /// <summary>Creates the exception for a partner.</summary>
    public BPartnerNoShipToAddressException(I_C_BPartner bp)
        : base(AD_Message, bp)
    {
    }
}