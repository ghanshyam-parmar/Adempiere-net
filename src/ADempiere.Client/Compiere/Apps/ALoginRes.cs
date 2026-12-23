using System.Collections;

namespace Compiere.Apps;

/// <summary>
/// Base login resource bundle. Port of <c>org.compiere.apps.ALoginRes</c>.
/// </summary>
/// <remarks>
/// Java extends <c>ListResourceBundle</c> (one subclass per language). The port keeps the same
/// <c>GetContents()</c> shape and a <c>GetString(key)</c> accessor, so the login dialog reads its labels through the same
/// contract. Only the base (English) bundle is ported; the translated subclasses are not carried over.
/// </remarks>
public class ALoginRes
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    protected static readonly object?[][] Contents =
    [
        ["Connection", "Connection"],
        ["Defaults", "Defaults"],
        ["Login", "ADempiere Login"],
        ["File", "&File"],
        ["Exit", "Exit"],
        ["Help", "&Help"],
        ["About", "About"],
        ["Host", "&Server"],
        ["Database", "Database"],
        ["User", "&User ID"],
        ["EnterUser", "Enter Application User ID"],
        ["Password", "&Password"],
        ["EnterPassword", "Enter Application Password"],
        ["Language", "&Language"],
        ["SelectLanguage", "Select your language"],
        ["Role", "&Role"],
        ["Client", "&Client"],
        ["Organization", "&Organization"],
        ["Date", "&Date"],
        ["Warehouse", "&Warehouse"],
        ["Printer", "Prin&ter"],
        ["Connected", "Connected"],
        ["NotConnected", "Not Connected"],
        ["DatabaseNotFound", "Database not found"],
        ["UserPwdError", "User does not match password"],
        ["RoleNotFound", "Role not found/complete"],
        ["Authorized", "Authorized"],
        ["Ok", "&Ok"],
        ["Cancel", "&Cancel"],
        ["VersionConflict", "Version Conflict:"],
        ["VersionInfo", "Server <> Client"],
        ["PleaseUpgrade", "Please download new Version from Server"],
    ];

    private readonly Dictionary<string, string> m_map = new(StringComparer.Ordinal);

    /// <summary>Creates the bundle.</summary>
    public ALoginRes()
    {
        foreach (var entry in Contents)
        {
            if (entry is [string key, string value])
            {
                m_map[key] = value;
            }
        }
    }

    /// <summary>Returns the translated string for <paramref name="key"/> (empty when missing).</summary>
    /// <param name="key">resource key.</param>
    /// <returns>the text.</returns>
    public string GetString(string key) => m_map.TryGetValue(key, out var value) ? value : string.Empty;

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    protected object?[][] GetContents() => Contents;

    /// <summary>Enumerates the keys, for completeness with <see cref="IEnumerable"/> in the Java API.</summary>
    /// <returns>the keys.</returns>
    public IEnumerable<string> Keys => m_map.Keys;
}
