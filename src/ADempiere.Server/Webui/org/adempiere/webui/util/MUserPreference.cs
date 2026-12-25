using Compiere.Model;

namespace org.adempiere.webui.util;

/// <summary>Port of <c>org.adempiere.webui.util.MUserPreference</c>: an AD_Preference row of the web-client user preference
/// (client/org 0, i.e. system-wide per user).</summary>
public class MUserPreference : MPreference
{
    /// <summary>Java <c>MUserPreference(Properties ctx, int AD_Preference_ID, String trxName)</c>.</summary>
    public MUserPreference(IDictionary<string, object?> ctx, int adPreferenceId, string? trxName = null)
        : base(ctx, adPreferenceId, trxName)
    {
        SetClientOrg(0, 0);
    }
}
