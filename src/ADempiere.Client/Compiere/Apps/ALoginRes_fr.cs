namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (French). Port of <c>org.compiere.apps.ALoginRes_fr</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_fr
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Connexion"],
        ["Defaults", "Défauts"],
        ["Login", "Login ADempiere"],
        ["File", "Fichier"],
        ["Exit", "Sortir"],
        ["Help", "Aide"],
        ["About", "A propos de"],
        ["Host", "Serveur"],
        ["Database", "Base de données"],
        ["User", "Utilisateur"],
        ["EnterUser", "Entrer votre code utilisateur"],
        ["Password", "Mot de passe"],
        ["EnterPassword", "Entrer le mot de passe"],
        ["Language", "Langue"],
        ["SelectLanguage", "Sélectionnez votre langue"],
        ["Role", "Rôle"],
        ["Client", "Société"],
        ["Organization", "Département"],
        ["Date", "Date"],
        ["Warehouse", "Stock"],
        ["Printer", "Imprimante"],
        ["Connected", "Connecté"],
        ["NotConnected", "Non Connecté"],
        ["DatabaseNotFound", "Base de données non trouvée"],
        ["UserPwdError", "L'utilisateur n'a pas entré de mot de passe"],
        ["RoleNotFound", "Rôle non trouvé"],
        ["Authorized", "Autorisé"],
        ["Ok", "Ok"],
        ["Cancel", "Annuler"],
        ["VersionConflict", "Conflit de Version:"],
        ["VersionInfo", "Serveur <> Client"],
        ["PleaseUpgrade", "SVP, mettez à jour le programme"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
