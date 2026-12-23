namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (French). Port of <c>org.compiere.install.SetupRes_fr</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_fr.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// The file mixes Java <c>\u00E9</c>-style escapes and literal accented characters (e.g. "R&#233;pertoire");
/// both are transcribed exactly as they appear.
/// </remarks>
public static class SetupRes_fr
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Configuration du serveur Adempiere"],
        ["Ok", "Ok"],
        ["File", "Fichier"],
        ["Exit", "Sortir"],
        ["Help", "Aide"],
        ["PleaseCheck", "Verifiez"],
        ["UnableToConnect", "Impossible d'obtenir de l'aide depuis le site web Adempiere"],
        ["AdempiereHomeInfo", "R\u00E9pertoire racine d'Adempiere est le repertoire principale"],
        ["AdempiereHome", "R\u00E9pertoire racine d'Adempiere"],
        ["WebPortInfo", "Port Web (HTML)"],
        ["WebPort", "Port Web"],
        ["AppsServerInfo", "Nom du serveur d'application"],
        ["AppsServer", "Serveur d'application"],
        ["DatabaseTypeInfo", "Type de base de donn\u00E9es"],
        ["DatabaseType", "Type de base de donn\u00E9es"],
        ["DatabaseNameInfo", "Nom de la base de donn\u00E9e (Service)"],
        ["DatabaseName", "Nom de la base de donn\u00E9es"],
        ["DatabasePortInfo", "Port d'\u00E9coute de la base de donn\u00E9es"],
        ["DatabasePort", "Port de la base de donn\u00E9es"],
        ["DatabaseUserInfo", "ID de l'utilisateur de la base de donn\u00E9es Adempiere"],
        ["DatabaseUser", "Utilisateur de la base de donn\u00E9es"],
        ["DatabasePasswordInfo", "Mot de passe de la base de donn\u00E9es Adempiere"],
        ["DatabasePassword", "Mot de passe de la base de donn\u00E9es"],
        ["TNSNameInfo", "D\u00E9couverte de bases de donn\u00E9ees (TNS)"],
        ["TNSName", "Recherche de bases de donn\u00E9ees"],
        ["SystemPasswordInfo", "Mot de passe de l'utilisateur System de la bases de donn\u00E9ees"],
        ["SystemPassword", "Mot de passe utilisateur System"],
        ["MailServerInfo", "Serveur de courrier"],
        ["MailServer", "Serveur de courrier"],
        ["AdminEMailInfo", "Courriel de l'administrateur Adempiere"],
        ["AdminEMail", "Courriel de l'administreur"],
        ["DatabaseServerInfo", "Nom du serveur de base de donn\u00E9es"],
        ["DatabaseServer", "Serveur de base de donn\u00E9es"],
        ["JavaHomeInfo", "R\u00E9pertoire installation de Java"],
        ["JavaHome", "R\u00E9pertoire Java"],
        ["JNPPortInfo", "Port JPN du serveur d'application"],
        ["JNPPort", "Port JNP"],
        ["MailUserInfo", "Utilisateur courriel Adempiere"],
        ["MailUser", "Utilisateur courriel"],
        ["MailPasswordInfo", "Mot de passe de l'utilisateur Adempiere"],
        ["MailPassword", "Mot de passe courriel"],
        ["KeyStorePassword", "Mot de passe KeyStore"],
        ["KeyStorePasswordInfo", "Mot de passe pour le KeyStore SSL"],
        ["JavaType", "VM Java"],
        ["JavaTypeInfo", "Vendeur de VM Java"],
        ["AppsType", "Type de serveur"],
        ["AppsTypeInfo", "Type de serveur d'application J2EE"],
        ["ServerDir", "Répertoire du serveur d'applications"],
        ["ServerDirInfo", "Répertoire du serveur d'applications J2EE"],
        ["ErrorServerDir", "Erreur dans le répertoire du serveur d'applications"],
        ["DeployDir", "D\u00E9ploiement"],
        ["DeployDirInfo", "R\u00E9pertoire de d\u00E9ploiement J2EE"],
        ["ErrorDeployDir", "Erreur sur le r\u00E9pertoire de d\u00E9ploiement"],
        ["TestInfo", "Test de la configuration"],
        ["Test", "Test"],
        ["SaveInfo", "Sauvegarder la configuration"],
        ["Save", "Sauvegarder"],
        ["HelpInfo", "Obtenir de l'aide"],
        ["ServerError", "Erreur de la configuration du serveur"],
        ["ErrorJavaHome", "Erreur sur le r\u00E9pertoire Java"],
        ["ErrorAdempiereHome", "Erreur sur le r\u00E9pertoire Adempiere"],
        ["ErrorAppsServer", "Erreur Serveur Apps (ne pas utiliser localhost)"],
        ["ErrorWebPort", "Erreur port Web"],
        ["ErrorJNPPort", "Erreur port JNP"],
        ["ErrorDatabaseServer", "Erreur serveur de base de donn\u00E9es (ne pas utiliser localhost)"],
        ["ErrorDatabasePort", "Erreur port de la base de donn\u00E9es"],
        ["ErrorJDBC", "Erreur sur la connection JDBC"],
        ["ErrorTNS", "Erreur sur la connection TNS"],
        ["ErrorMailServer", "Erreur serveur de Courriel (ne pas utiliser localhost)"],
        ["ErrorMail", "Erreur Mail"],
        ["ErrorSave", "Erreur lors de la sauvegarde du fichier"],
        ["EnvironmentSaved", "Fichier sauvegard\u00E9 .... d\u00E9marrage du d\u00E9ploiement\nVous pouvez re d\u00E9marrer le serveur d'application une fois le programme execut\u00E9.\nV\u00E9rifiez les erreurs dans les fichiers de traces.\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
