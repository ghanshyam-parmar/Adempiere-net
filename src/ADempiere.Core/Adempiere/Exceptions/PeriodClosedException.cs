using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Thrown when an accounting date falls into a closed period.
/// Port of <c>org.compiere.model.PeriodClosedException</c>.
/// </summary>
public class PeriodClosedException : AdempiereException
{
    /// <summary>The document base-type reference id used to resolve the type name.</summary>
    public const int DOCBASETYPE_AD_Reference_ID = 183;

    /// <summary>Creates the exception for a date and document base type.</summary>
    public PeriodClosedException(DateTime? dateAcct, string? docBaseType)
        : base("@PeriodClosed@ @Date@=" + dateAcct + ", @DocBaseType@="
               + MRefList.GetListName(Env.GetCtx(), DOCBASETYPE_AD_Reference_ID, docBaseType))
    {
    }
}
