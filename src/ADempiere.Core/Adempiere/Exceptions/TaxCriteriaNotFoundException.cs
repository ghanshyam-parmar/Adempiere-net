namespace Adempiere.Exceptions;

/// <summary>Thrown when tax criteria cannot be resolved.</summary>
public class TaxCriteriaNotFoundException : AdempiereException
{
    private const string AD_Message = "TaxCriteriaNotFound";

    /// <summary>Creates the exception.</summary>
    public TaxCriteriaNotFoundException(string? criteriaName, int criteriaId)
        : base(BuildMessage(criteriaName, criteriaId))
    {
    }

    private static string BuildMessage(string? criteriaName, int criteriaId)
    {
        var msg = new System.Text.StringBuilder("@").Append(AD_Message).Append('@');
        msg.Append(" @").Append(criteriaName).Append('@');
        msg.Append(" (ID ").Append(criteriaId).Append(')');
        return msg.ToString();
    }
}