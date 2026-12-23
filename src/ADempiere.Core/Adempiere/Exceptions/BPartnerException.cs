using Adempiere.Core.Domains.Models;

namespace Adempiere.Exceptions;

/// <summary>Base exception for business-partner problems.</summary>
public abstract class BPartnerException : AdempiereException
{
    private readonly int C_BPartner_ID;

    /// <summary>Creates the exception for a partner.</summary>
    protected BPartnerException(string adMessage, I_C_BPartner? bp)
        : base("@" + adMessage + "@ - " + (bp is null ? "?" : bp.Value + "_" + bp.Name))
    {
        C_BPartner_ID = bp?.C_BPartner_ID ?? -1;
    }

    /// <summary>The business partner id (-1 when unknown).</summary>
    public int GetC_BPartner_ID() => C_BPartner_ID;
}