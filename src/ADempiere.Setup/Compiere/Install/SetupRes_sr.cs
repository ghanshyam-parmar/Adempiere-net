namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Serbian). Port of <c>org.compiere.install.SetupRes_sr</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_sr.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// Several values mix Cyrillic and Latin script and keep the double spaces after <c>Грешка</c> found in the Java source.
/// </remarks>
public static class SetupRes_sr
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Поставке Adempiere сервера"],
        ["Ok", "У реду"],
        ["File", "Датотека"],
        ["Exit", "Излаз"],
        ["Help", "Помоћ"],
        ["PleaseCheck", "Молимо проверите"],
        ["UnableToConnect", "Грешка у Adempiere повезивању на web"],
        ["AdempiereHomeInfo", "Adempiere Home је главни директоријум"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Web (HTML) Port"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "Назив сервера апликације"],
        ["AppsServer", "Сервер апликације"],
        ["DatabaseTypeInfo", "Тип базе података"],
        ["DatabaseType", "Тип базе података"],
        ["DatabaseNameInfo", "Назив базе"],
        ["DatabaseName", "Назив базе (SID)"],
        ["DatabasePortInfo", "Port базе"],
        ["DatabasePort", "Port базе"],
        ["DatabaseUserInfo", "Adempiere корисник базе"],
        ["DatabaseUser", "Корисник базе"],
        ["DatabasePasswordInfo", "Лозинка корисника базе"],
        ["DatabasePassword", "Лозинка базе"],
        ["TNSNameInfo", "TNS или глобални назив базе"],
        ["TNSName", "TNS назив"],
        ["SystemPasswordInfo", "Лозинка System корисника"],
        ["SystemPassword", "System лозинка"],
        ["MailServerInfo", "Mail сервер"],
        ["MailServer", "Mail сервер"],
        ["AdminEMailInfo", "Email Adempiere администратора"],
        ["AdminEMail", "EMail администратора"],
        ["DatabaseServerInfo", "Назив сервера базе"],
        ["DatabaseServer", "Сервер базе"],
        ["JavaHomeInfo", "Java Home директоријум"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Сервер апликације JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Adempiere Mail корисник"],
        ["MailUser", "Mail корисник"],
        ["MailPasswordInfo", "Adempiere Mail лозинка корисника"],
        ["MailPassword", "Mail лозинка"],
        ["KeyStorePassword", "Key Store лозинка"],
        ["KeyStorePasswordInfo", "Лозинка од SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Тип сервера"],
        ["AppsTypeInfo", "Тип JEE апликативног сервера"],
        ["ServerDir", "Именик сервера апликација"],
        ["ServerDirInfo", "Директоријум сервера апликација Ј2ЕЕ"],
        ["ErrorServerDir", "Грешка у директоријуму сервера апликација"],
        ["DeployDir", "Распоређивање"],
        ["DeployDirInfo", "J2EE Deployment директоријум"],
        ["ErrorDeployDir", "Error Deployment директоријум"],
        ["TestInfo", "Тест поставки"],
        ["Test", "Тест"],
        ["SaveInfo", "Сними поставке"],
        ["Save", "Сними"],
        ["HelpInfo", "Помоћ"],
        ["ServerError", "Грешка приликом подешавања сервера"],
        ["ErrorJavaHome", "Грешка Java Home"],
        ["ErrorAdempiereHome", "Грешка Adempiere Home"],
        ["ErrorAppsServer", "Грешка  Апликативни сервер (не користи localhost)"],
        ["ErrorWebPort", "Грешка  Web Port"],
        ["ErrorJNPPort", "Грешка  JNP Port"],
        ["ErrorDatabaseServer", "Грешка  Сервер базе (не користи localhost)"],
        ["ErrorDatabasePort", "Грешка  Port базе"],
        ["ErrorJDBC", "Грешка  JDBC веза"],
        ["ErrorTNS", "Грешка  TNS веза"],
        ["ErrorMailServer", "Грешка  Mail сервер (не користи localhost)"],
        ["ErrorMail", "Грешка  Mail"],
        ["ErrorSave", "Грешка приликом снимања фајла"],
        ["EnvironmentSaved", "Окружење је снимљено\nСада можете покренути апликативни сервер."],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
