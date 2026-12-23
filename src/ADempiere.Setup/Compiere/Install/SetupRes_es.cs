namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Spanish). Port of <c>org.compiere.install.SetupRes_es</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// This is the only translated bundle that carries every key of the base bundle (including the mail
/// protocol/encryption/auth/port keys added for FR [ 402 ] in the Java file).
/// Java escapes (<c>\u00f3</c> etc.) are transcribed verbatim and the literal accented characters are kept as they appear.
/// </remarks>
public static class SetupRes_es
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Configuraci\u00f3n Servidor Adempiere"],
        ["Ok", "Aceptar"],
        ["File", "Fichero"],
        ["Exit", "Salir"],
        ["Help", "Ayuda"],
        ["PleaseCheck", "Por favor Compruebe"],
        ["UnableToConnect", "No se ha podido obtener ayuda de la web de Adempiere"],
        ["AdempiereHomeInfo", "Adempiere Home es la Carpeta Principal"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Puerto Web (HTML)"],
        ["WebPort", "Puerto Web"],
        ["AppsServerInfo", "Nombre Servidor Aplicaci\u00f3n"],
        ["AppsServer", "Servidor Aplicaci\u00f3n"],
        ["DatabaseTypeInfo", "Tipo Base de Datos"],
        ["DatabaseType", "Tipo Base de Datos"],
        ["DatabaseNameInfo", "Nombre Base de Datos (Servicio)"],
        ["DatabaseName", "Nombre Base de Datos"],
        ["DatabasePortInfo", "Puerto Escucha Base de Datos"],
        ["DatabasePort", "Puerto Base de Datos"],
        ["DatabaseUserInfo", "ID Usuario Base de Datos Adempiere"],
        ["DatabaseUser", "Usuario Base de Datos"],
        ["DatabasePasswordInfo", "Contrase\u00f1a Usuario Base de Datos Adempiere"],
        ["DatabasePassword", "Contrase\u00f1a Base de Datos"],
        ["TNSNameInfo", "Bases de Datos Encontradas"],
        ["TNSName", "Buscar Bases de Datos"],
        ["SystemPasswordInfo", "Contrase\u00f1a Usuario Administrador de Base de Datos"],
        ["SystemPassword", "Contrase\u00f1a Admin BD"],
        ["MailServerInfo", "Servidor Correo"],
        ["MailServer", "Servidor Correo"],
        ["AdminEMailInfo", "Email Administrador Adempiere"],
        ["AdminEMail", "Email Admin"],
        ["DatabaseServerInfo", "Nombre Servidor Base de Datos"],
        ["DatabaseServer", "Servidor Base de Datos"],
        ["JavaHomeInfo", "Carpeta Java Home"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Puerto JNP Servidor Aplicaci\u00f3n"],
        ["JNPPort", "Puerto JNP"],
        ["MailUserInfo", "Usuario Correo Adempiere"],
        ["MailUser", "Usuario Correo"],
        ["MailPasswordInfo", "Contrase\u00f1a Usuario Correo Adempiere"],
        ["MailPassword", "Contrase\u00f1a Correo"],
        ["KeyStorePassword", "Contrase\u00f1a Key Store"],
        ["KeyStorePasswordInfo", "Contrase\u00f1a para SSL Key Store"],
        ["MailProtocolInfo", "Protocolo de Correo"],
        ["MailEncryptionTypeInfo", "Tipo de Encriptación"],
        ["MailAuthMechanismInfo", "Mecanismo de Autenticación"],
        ["MailPortInfo", "Puerto de Correo"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Proveedor Java VM"],
        ["AppsType", "Tipo Servidor"],
        ["AppsTypeInfo", "Tipo Servidor Aplicaciones J2EE"],
        ["ServerDir", "Directorio del servidor de aplicaciones"],
        ["ServerDirInfo", "Directorio del servidor de aplicaciones J2EE"],
        ["ErrorServerDir", "Error en Directorio del servidor de aplicaciones"],
        ["DeployDir", "Despliegue"],
        ["DeployDirInfo", "Directorio Despliegue J2EE"],
        ["ErrorDeployDir", "Error Directorio Despliegue"],
        ["TestInfo", "Probar Configuraci\u00f3n"],
        ["Test", "Probar"],
        ["SaveInfo", "Guardar Configuraci\u00f3n"],
        ["Save", "Guardar"],
        ["HelpInfo", "Obtener Ayuda"],
        ["ServerError", "Error Configuraci\u00f3n Servidor"],
        ["ErrorJavaHome", "Error Java Home"],
        ["ErrorAdempiereHome", "Error Adempiere Home"],
        ["ErrorAppsServer", "Error Servidor Aplicaci\u00f3n (no utilizar localhost)"],
        ["ErrorWebPort", "Error Puerto Web"],
        ["ErrorJNPPort", "Error Puerto JNP"],
        ["ErrorDatabaseServer", "Error Servidor Base de Datos (no utilizar localhost)"],
        ["ErrorDatabasePort", "Error Puerto Base de Datos"],
        ["ErrorJDBC", "Error Connexi\u00f3n JDBC"],
        ["ErrorTNS", "Error Connexi\u00f3n TNS"],
        ["ErrorMailServer", "Error Servidor Correo (no utilizar localhost)"],
        ["ErrorMail", "Error Correo"],
        ["ErrorSave", "Error Guardando Ficheros"],
        ["MailProtocol", "Protocolo"],
        ["MailEncryptionType", "Tipo de Encriptación"],
        ["MailAuthMechanism", "Mecanismo de Autenticación"],
        ["MailPort", "Puerto"],
        ["EnvironmentSaved", "Archivo de Entorno guardado .... empezando Despliegue\nPuede volver a arrancar el Servidor de la Aplicaci\u00f3n cuando el programa finalice.\nPor favor compruebe el archivo de errores.\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
