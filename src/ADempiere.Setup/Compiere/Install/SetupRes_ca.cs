namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Catalan). Port of <c>org.compiere.install.SetupRes_ca</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java escapes (<c>\u00f3</c> etc.) are transcribed verbatim; C# interprets them identically.
/// Java file <c>SetupRes_ca.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// </remarks>
public static class SetupRes_ca
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Configuraci\u00f3 Servidor Adempiere"],
        ["Ok", "Acceptar"],
        ["File", "Fitxer"],
        ["Exit", "Sortir"],
        ["Help", "Ajuda"],
        ["PleaseCheck", "Sisplau Comproveu"],
        ["UnableToConnect", "No s'ha pogut obtenir ajuda de la web d'Adempiere"],
        ["AdempiereHomeInfo", "Adempiere Home \u00e9s la Carpeta Principal"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Port Web (HTML)"],
        ["WebPort", "Port Web"],
        ["AppsServerInfo", "Nom Servidor Aplicaci\u00f3"],
        ["AppsServer", "Servidor Aplicaci\u00f3"],
        ["DatabaseTypeInfo", "Tipus Base de Dades"],
        ["DatabaseType", "Tipus Base de Dades"],
        ["DatabaseNameInfo", "Nom Base de Dades (Serve\u00ef)"],
        ["DatabaseName", "Nom Base de Dades"],
        ["DatabasePortInfo", "Port Escolta Base de Dades"],
        ["DatabasePort", "Port Base de Dades"],
        ["DatabaseUserInfo", "ID Usuari Base de Dades Adempiere"],
        ["DatabaseUser", "Usuari Base de Dades"],
        ["DatabasePasswordInfo", "Contrasenya Usuari Base de Dades Adempiere"],
        ["DatabasePassword", "Contrasenya Base de Dades"],
        ["TNSNameInfo", "Bases de Dades Trobades"],
        ["TNSName", "Buscar Bases de Dades"],
        ["SystemPasswordInfo", "Contrasenya Usuari System"],
        ["SystemPassword", "Contrasenya System"],
        ["MailServerInfo", "Servidor Correu"],
        ["MailServer", "Servidor Correu"],
        ["AdminEMailInfo", "Email Administrador Adempiere"],
        ["AdminEMail", "Email Admin"],
        ["DatabaseServerInfo", "Nom Servidor Base de Dades"],
        ["DatabaseServer", "Servidor Base de Dades"],
        ["JavaHomeInfo", "Carpeta Java Home"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Port JNP Servidor Aplicaci\u00f3"],
        ["JNPPort", "Port JNP"],
        ["MailUserInfo", "Usuari Correu Adempiere"],
        ["MailUser", "Usuari Correu"],
        ["MailPasswordInfo", "Contrasenya Usuari Correu Adempiere"],
        ["MailPassword", "Contrasenya Correu"],
        ["KeyStorePassword", "Contrasenya Key Store"],
        ["KeyStorePasswordInfo", "Contrasenya per SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Prove\u00efdor Java VM"],
        ["AppsType", "Tipus Servidor"],
        ["AppsTypeInfo", "Tipus Servidor Aplicacions J2EE"],
        ["ServerDir", "Directori del servidor d'aplicacions"],
        ["ServerDirInfo", "Directori del servidor d'aplicacions J2EE"],
        ["ErrorServerDir", "Error al directori del servidor d'aplicacions"],
        ["DeployDir", "Desplegament"],
        ["DeployDirInfo", "Directori Desplegament J2EE"],
        ["ErrorDeployDir", "Error Directori Desplegament"],
        ["TestInfo", "Provar Configuraci\u00f3"],
        ["Test", "Provar"],
        ["SaveInfo", "Guardar Configuraci\u00f3"],
        ["Save", "Guardar"],
        ["HelpInfo", "Obtenir Ajuda"],
        ["ServerError", "Error Configuraci\u00f3 Servidor"],
        ["ErrorJavaHome", "Error Java Home"],
        ["ErrorAdempiereHome", "Error Adempiere Home"],
        ["ErrorAppsServer", "Error Servidor Aplicaci\u00f3 (no utilitzar localhost)"],
        ["ErrorWebPort", "Error Port Web"],
        ["ErrorJNPPort", "Error Port JNP"],
        ["ErrorDatabaseServer", "Error Servidor Base de Dades (no utilitzar localhost)"],
        ["ErrorDatabasePort", "Error Port Base de Dades"],
        ["ErrorJDBC", "Error Connexi\u00f3 JDBC"],
        ["ErrorTNS", "Error Connexi\u00f3 TNS"],
        ["ErrorMailServer", "Error Servidor Correu (no utilitzar localhost)"],
        ["ErrorMail", "Error Correu"],
        ["ErrorSave", "Error Guardant Fitxer"],
        ["EnvironmentSaved", "Arxiu d'Entorn guardat .... comen\u00e7ant Desplegament\nPot tornar a engegar el Servidor de l'Aplicaci\u00f3 quan el programa finalitzi.\nSi us plau comprobi l'arxiu d'errors\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
