namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Catalan). Port of <c>org.compiere.apps.ALoginRes_ca</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_ca
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Connexió"],
        ["Defaults", "Valors Predeterminats"],
        ["Login", "Accés ADempiere"],
        ["File", "Fitxer"],
        ["Exit", "Sortir"],
        ["Help", "Ajuda"],
        ["About", "Referent"],
        ["Host", "Servidor"],
        ["Database", "Base de Dades"],
        ["User", "Usuari"],
        ["EnterUser", "Introduïr Usuari Aplicació"],
        ["Password", "Contrasenya"],
        ["EnterPassword", "Entrar Contrasenya Usuari Aplicació"],
        ["Language", "Idioma"],
        ["SelectLanguage", "Seleccioni Idioma"],
        ["Role", "Rol"],
        ["Client", "Entitat"],
        ["Organization", "Organització"],
        ["Date", "Data"],
        ["Warehouse", "Magatzem"],
        ["Printer", "Impressora"],
        ["Connected", "Connectat"],
        ["NotConnected", "No Connectat"],
        ["DatabaseNotFound", "No s'ha trobat la Base de Dades"],
        ["UserPwdError", "No coincideix l'Usuari i la Contrasenya"],
        ["RoleNotFound", "Rol no trobat/completat"],
        ["Authorized", "Autoritzat"],
        ["Ok", "Acceptar"],
        ["Cancel", "Cancel.lar"],
        ["VersionConflict", "Conflicte Versions:"],
        ["VersionInfo", "Servidor <> Client"],
        ["PleaseUpgrade", "Descarregui una nova versió del Programa"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
