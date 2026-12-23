using Adempiere.Core.Domains.Models;

namespace Adempiere.Exceptions;

/// <summary>Thrown when a business partner has no address.</summary>
public class BPartnerNoAddressException : BPartnerException
{
    /// <summary>The message code.</summary>
    public const string AD_Message = "BPartnerNoAddress";

    /// <summary>Creates the exception for a partner.</summary>
    public BPartnerNoAddressException(I_C_BPartner bp)
        : base(AD_Message, bp)
    {
    }
}