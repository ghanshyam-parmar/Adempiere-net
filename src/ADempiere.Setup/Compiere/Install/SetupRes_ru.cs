namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Russian). Port of <c>org.compiere.install.SetupRes_ru</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_ru.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// </remarks>
public static class SetupRes_ru
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Установка сервера Adempiere"],
        ["Ok", "Ok"],
        ["File", "Файл"],
        ["Exit", "Выход"],
        ["Help", "Помощь"],
        ["PleaseCheck", "Пожалуйста проверьте"],
        ["UnableToConnect", "Невозможно получить информацию c сайта Adempiere"],
        ["AdempiereHomeInfo", "Adempiere Home - это главный каталог"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Веб (HTML) порт"],
        ["WebPort", "Веб порт"],
        ["AppsServerInfo", "Имя сервера приложений"],
        ["AppsServer", "Сервер приложений"],
        ["DatabaseTypeInfo", "Тип базы данных"],
        ["DatabaseType", "Тип базы данных"],
        ["DatabaseNameInfo", "Имя базы данных"],
        ["DatabaseName", "Имя базы данных (SID)"],
        ["DatabasePortInfo", "Порт БД Listener"],
        ["DatabasePort", "Порт БД"],
        ["DatabaseUserInfo", "ID пользователя БД"],
        ["DatabaseUser", "Пользователь БД"],
        ["DatabasePasswordInfo", "Пароль пользователя БД"],
        ["DatabasePassword", "Пароль БД"],
        ["TNSNameInfo", "TNS или Global Database Name"],
        ["TNSName", "Имя TNS"],
        ["SystemPasswordInfo", "Пароль пользователя System"],
        ["SystemPassword", "Пароль System"],
        ["MailServerInfo", "Сервер электронной почты"],
        ["MailServer", "Сервер эл. почты"],
        ["AdminEMailInfo", "Емайл администратора"],
        ["AdminEMail", "Емайл администратора"],
        ["DatabaseServerInfo", "Имя сервера БД"],
        ["DatabaseServer", "Сервер БД"],
        ["JavaHomeInfo", "Каталог Java Home"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Порт JNP сервера приложений"],
        ["JNPPort", "Порт JNP"],
        ["MailUserInfo", "Пользователь электронной почты"],
        ["MailUser", "Пользователь эл. почты"],
        ["MailPasswordInfo", "Пароль пользователя электронной почты"],
        ["MailPassword", "Пароль для эл. почты"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "Тип сервера приложений J2EE"],
        ["ServerDir", "Каталог сервера приложений"],
        ["ServerDirInfo", "Каталог сервера приложений J2EE"],
        ["ErrorServerDir", "Ошибка в каталоге сервера приложений"],
        ["DeployDir", "Развертывание"],
        ["DeployDirInfo", "Каталог развертывания J2EE"],
        ["ErrorDeployDir", "Каталог ошибок развертывания"],
        ["TestInfo", "Проверка настроек"],
        ["Test", "Проверка"],
        ["SaveInfo", "Сохранить настройки"],
        ["Save", "Сохранить"],
        ["HelpInfo", "Помощь"],
        ["ServerError", "Ошибка установки сервера"],
        ["ErrorJavaHome", "Ошибка Java Home"],
        ["ErrorAdempiereHome", "Ошибка Adempiere Home"],
        ["ErrorAppsServer", "Ошибка сервера приложений (не используйте localhost)"],
        ["ErrorWebPort", "Ошибка веб порта"],
        ["ErrorJNPPort", "Ошибка порта JNP"],
        ["ErrorDatabaseServer", "Ошибка сервера БД (не используйте localhost)"],
        ["ErrorDatabasePort", "Ошибка порта БД"],
        ["ErrorJDBC", "Ошибка соединения по JDBC"],
        ["ErrorTNS", "Ошибка соединения через TNS"],
        ["ErrorMailServer", "Ошибка сервера электронной почты (не используйте localhost)"],
        ["ErrorMail", "Ошибка почты"],
        ["ErrorSave", "Ошибка сохранения файла"],
        ["EnvironmentSaved", "Параметры сохранены\nВам необходимо перезапустить сервер."],
        ["RMIoverHTTP", "Tunnel Objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI over HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
