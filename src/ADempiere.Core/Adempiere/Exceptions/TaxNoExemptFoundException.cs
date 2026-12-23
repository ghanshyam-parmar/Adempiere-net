using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>Thrown when no tax-exempt configuration is found for an organization.</summary>
public class TaxNoExemptFoundException : AdempiereException
{
    private const string AD_Message = "TaxNoExemptFound";

    /// <summary>Creates the exception.</summary>
    public TaxNoExemptFoundException(int adOrgId)
        : base(BuildMessage(adOrgId))
    {
    }

    private static string BuildMessage(int adOrgId)
    {
        var msg = new System.Text.StringBuilder("@").Append(AD_Message).Append('@');
        msg.Append("@AD_Org_ID@:").Append(GetOrgString(adOrgId));
        return msg.ToString();
    }

    private static string GetOrgString(int adOrgId)
    {
        if (adOrgId <= 0)
        {
            return "*";
        }

        var org = Compiere.Model.MOrg.Get(Env.GetCtx(), adOrgId);
        if (org is null || org.GetID() != adOrgId)
        {
            return "?";
        }

        return org.Name ?? "?";
    }
}