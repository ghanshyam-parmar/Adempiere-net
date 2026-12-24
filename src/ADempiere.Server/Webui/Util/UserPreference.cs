using System.Globalization;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.UserPreference</c> (250 J): the per-user web preferences (language, role, client, org, warehouse,
/// AutoCommit, AutoNew, window-tab placement/collapsible, MenuCollapsed) stored as AD_Preference rows.
/// </summary>
/// <remarks>
/// Java's default language uses <c>System.getProperty("user.language") + "_" + System.getProperty("user.country")</c> through
/// <c>Language.getName(...)</c>; the port uses the current culture name via the ported <c>Language.GetAD_Language</c> (fallback en_US).
/// </remarks>
public sealed class UserPreference
{
    /// <summary>P_LANGUAGE.</summary>
    public const string P_LANGUAGE = "Language";

    private static readonly string DefaultLanguage = GetDefaultLanguage();

    /// <summary>P_ROLE.</summary>
    public const string P_ROLE = "Role";
    private const string DefaultRole = "";

    /// <summary>P_CLIENT.</summary>
    public const string P_CLIENT = "Client";
    private const string DefaultClient = "";

    /// <summary>P_ORG.</summary>
    public const string P_ORG = "Organization";
    private const string DefaultOrg = "";

    /// <summary>P_WAREHOUSE.</summary>
    public const string P_WAREHOUSE = "Warehouse";
    private const string DefaultWarehouse = "";

    /// <summary>P_AUTO_COMMIT.</summary>
    public const string P_AUTO_COMMIT = "AutoCommit";
    private const string DefaultAutoCommit = "Y";

    /// <summary>LANGUAGE_NAME.</summary>
    public const string LANGUAGE_NAME = "#LanguageName";

    /// <summary>P_WINDOW_TAB_PLACEMENT.</summary>
    public const string P_WINDOW_TAB_PLACEMENT = "WindowTabPlacement";
    private const string DefaultWindowTabPlacement = "Left";

    /// <summary>P_WINDOW_TAB_COLLAPSIBLE.</summary>
    public const string P_WINDOW_TAB_COLLAPSIBLE = "WindowTabCollapsible";
    private const string DefaultWindowTabCollapsible = "N";

    /// <summary>P_AUTO_NEW.</summary>
    public const string P_AUTO_NEW = "AutoNew";
    private const string DefaultAutoNew = "Y";

    /// <summary>P_MENU_COLLAPSED.</summary>
    public const string P_MENU_COLLAPSED = "MenuCollapsed";
    private const string DefaultMenuCollapsed = "N";

    private static readonly string[] PROPERTIES =
    [
        P_LANGUAGE, P_ROLE, P_CLIENT, P_ORG, P_WAREHOUSE, P_AUTO_COMMIT, P_AUTO_NEW,
        P_WINDOW_TAB_PLACEMENT, P_WINDOW_TAB_COLLAPSIBLE, P_MENU_COLLAPSED,
    ];

    private static readonly string[] VALUES =
    [
        DefaultLanguage, DefaultRole, DefaultClient, DefaultOrg, DefaultWarehouse, DefaultAutoCommit, DefaultAutoNew,
        DefaultWindowTabPlacement, DefaultWindowTabCollapsible, DefaultMenuCollapsed,
    ];

    private readonly Dictionary<string, string> props = new(StringComparer.Ordinal);
    private int m_AD_User_ID;

    /// <summary>Saves the preferences as AD_Preference rows (Java <c>savePreference</c>).</summary>
    public void SavePreference()
    {
        if (m_AD_User_ID <= 0)
        {
            return;
        }

        for (var i = 0; i < PROPERTIES.Length; i++)
        {
            var attribute = PROPERTIES[i];
            var value = GetProperty(attribute);
            var query = new Query(Env.GetCtx(), "AD_Preference",
                "AD_User_ID = ? AND Attribute = ? AND AD_Window_ID Is NULL", null);
            var preference = query.SetParameters(m_AD_User_ID, attribute).First<MPreference>();
            if (preference is null)
            {
                preference = new MUserPreference(Env.GetCtx(), 0, null);
                preference.AD_User_ID = m_AD_User_ID;
                preference.Attribute = attribute;
            }
            else if (preference.GetAD_Client_ID() > 0 || preference.GetAD_Org_ID() > 0)
            {
                preference = new MUserPreference(Env.GetCtx(), preference.AD_Preference_ID, null);
            }

            if (!string.IsNullOrEmpty(value))
            {
                preference.Value = value;
                preference.SaveEx();
            }
        }
    }

    /// <summary>Loads the preferences of a user (Java <c>loadPreference</c>).</summary>
    public void LoadPreference(int adUserId)
    {
        if (adUserId <= 0)
        {
            return;
        }

        m_AD_User_ID = adUserId;
        props.Clear();
        for (var i = 0; i < PROPERTIES.Length; i++)
        {
            var attribute = PROPERTIES[i];
            var value = VALUES[i];
            var query = new Query(Env.GetCtx(), "AD_Preference",
                "AD_User_ID = ? AND Attribute = ? AND AD_Window_ID Is NULL", null);
            var preference = query.SetParameters(m_AD_User_ID, attribute).First<MPreference>();
            if (preference is not null)
            {
                value = preference.Value ?? value;
            }

            props[attribute] = value;
        }
    }

    /// <summary>Deletes the preference rows of the user (Java <c>deletePreference</c>).</summary>
    public void DeletePreference()
    {
        if (m_AD_User_ID <= 0)
        {
            return;
        }

        props.Clear();
        for (var i = 0; i < PROPERTIES.Length; i++)
        {
            var attribute = PROPERTIES[i];
            var query = new Query(Env.GetCtx(), "AD_Preference",
                "AD_User_ID = ? AND Attribute = ? AND AD_Window_ID Is NULL", null);
            var preference = query.SetParameters(m_AD_User_ID, attribute).First<MPreference>();
            if (preference is not null)
            {
                preference.Delete(true);
            }
        }
    }

    /// <summary>Sets a string preference (Java <c>setProperty(String, String)</c>).</summary>
    public void SetProperty(string key, string? value) => props[key] = value ?? string.Empty;

    /// <summary>Sets a boolean preference as Y/N (Java <c>setProperty(String, boolean)</c>).</summary>
    public void SetProperty(string key, bool value) => SetProperty(key, value ? "Y" : "N");

    /// <summary>Sets an int preference (Java <c>setProperty(String, int)</c>).</summary>
    public void SetProperty(string key, int value) => SetProperty(key, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Gets a preference (Java <c>getProperty</c>): "" when the key is null or not set.</summary>
    public string GetProperty(string? key)
    {
        if (key is null)
        {
            return string.Empty;
        }

        return props.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value) ? value : string.Empty;
    }

    /// <summary>True when the preference is "Y" (Java <c>isPropertyBool</c>).</summary>
    public bool IsPropertyBool(string key) => GetProperty(key) == "Y";

    private static string GetDefaultLanguage()
    {
        try
        {
            var name = CultureInfo.CurrentCulture.Name.Replace('-', '_');
            return string.IsNullOrEmpty(name) ? "en_US" : Language.GetLanguage(name).GetAD_Language();
        }
        catch (Exception)
        {
            return "en_US";
        }
    }
}

