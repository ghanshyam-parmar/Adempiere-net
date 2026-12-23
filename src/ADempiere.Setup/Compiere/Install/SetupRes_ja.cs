namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Japanese). Port of <c>org.compiere.install.SetupRes_ja</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_ja.java</c> omits <c>KeyStorePassword</c>/<c>KeyStorePasswordInfo</c> and the mail
/// protocol/port and mail auth/encryption keys of the base bundle.
/// The file mixes Java <c>\uXXXX</c> escapes and literal Japanese characters; both are transcribed exactly as they appear.
/// </remarks>
public static class SetupRes_ja
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec \u30b5\u30fc\u30d0\u30fc \u8a2d\u5b9a"],
        ["Ok", "Ok"],
        ["File", "\u30d5\u30a1\u30a4\u30eb"],
        ["Exit", "\u7d42\u4e86"],
        ["Help", "\u30d8\u30eb\u30d7"],
        ["PleaseCheck", "\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044"],
        ["UnableToConnect", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30db\u30fc\u30e0\u30da\u30fc\u30b8\u306b\u63a5\u7d9a\u3067\u304d\u307e\u305b\u3093"],
        ["AdempiereHomeInfo", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30db\u30fc\u30e0\u30d5\u30a9\u30eb\u30c0"],
        ["AdempiereHome", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30db\u30fc\u30e0"],
        ["WebPortInfo", "\u30a6\u30a7\u30d6 (HTML) \u30dd\u30fc\u30c8"],
        ["WebPort", "\u30a6\u30a7\u30d6 \u30dd\u30fc\u30c8"],
        ["AppsServerInfo", "\u30a2\u30d7\u30ea\u30b1\u30fc\u30b7\u30e7\u30f3\u30fb\u30b5\u30fc\u30d0\u540d"],
        ["AppsServer", "\u30a2\u30d7\u30ea\u30b1\u30fc\u30b7\u30e7\u30f3\u30fb\u30b5\u30fc\u30d0"],
        ["DatabaseTypeInfo", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9"],
        ["DatabaseType", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9"],
        ["DatabaseNameInfo", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u540d"],
        ["DatabaseName", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u540d (SID)"],
        ["DatabasePortInfo", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9 \u5f85\u53d7\u3051 \u30dd\u30fc\u30c8"],
        ["DatabasePort", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9 \u30dd\u30fc\u30c8"],
        ["DatabaseUserInfo", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30e6\u30fc\u30b6\u540d"],
        ["DatabaseUser", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30e6\u30fc\u30b6\u540d"],
        ["DatabasePasswordInfo", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30d1\u30b9\u30ef\u30fc\u30c9"],
        ["DatabasePassword", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30d1\u30b9\u30ef\u30fc\u30c9"],
        ["TNSNameInfo", "\u30b0\u30ed\u30fc\u30d0\u30eb\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u540d (TNS)"],
        ["TNSName", "TNS"],
        ["SystemPasswordInfo", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u306e\u30b7\u30b9\u30c6\u30e0\u30e6\u30fc\u30b6\u306e\u30d1\u30b9\u30ef\u30fc\u30c9"],
        ["SystemPassword", "\u30b7\u30b9\u30c6\u30e0\u30d1\u30b9\u30ef\u30fc\u30c9"],
        ["MailServerInfo", "\u30e1\u30fc\u30eb\u30fb\u30b5\u30fc\u30d0"],
        ["MailServer", "\u30e1\u30fc\u30eb\u30fb\u30b5\u30fc\u30d0"],
        ["AdminEMailInfo", "\u30b7\u30b9\u30c6\u30e0\u7ba1\u7406\u8005\u306e\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9"],
        ["AdminEMail", "\u30e1\u30fc\u30eb"],
        ["DatabaseServerInfo", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30fb\u30b5\u30fc\u30d0\u540d"],
        ["DatabaseServer", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30fb\u30b5\u30fc\u30d0\u540d"],
        ["JavaHomeInfo", "Java\u306e\u30db\u30fc\u30e0\u30d5\u30a9\u30eb\u30c0"],
        ["JavaHome", "Java\u306e\u30db\u30fc\u30e0"],
        ["JNPPortInfo", "\u30a2\u30d7\u30ea\u30b1\u30fc\u30b7\u30e7\u30f3\u30fb\u30b5\u30fc\u30d0\u306eJNP \u30dd\u30fc\u30c8"],
        ["JNPPort", "JNP \u30dd\u30fc\u30c8"],
        ["MailUserInfo", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30e1\u30fc\u30eb\u30e6\u30fc\u30b6\u540d"],
        ["MailUser", "\u30e1\u30fc\u30eb\u30e6\u30fc\u30b6"],
        ["MailPasswordInfo", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30e1\u30fc\u30eb\u30d1\u30b9\u30ef\u30fc\u30c9"],
        ["MailPassword", "\u30e1\u30fc\u30eb\u30d1\u30b9\u30ef\u30fc\u30c9"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM ベンダー"],
        ["AppsType", "サーバータイプ"],
        ["AppsTypeInfo", "J2EEアプリケーションサーバータイプ"],
        ["ServerDir", "アプリケーションサーバーディレクトリ"],
        ["ServerDirInfo", "J2EEアプリケーションサーバーディレクトリ"],
        ["ErrorServerDir", "アプリケーションサーバーディレクトリのエラー"],
        ["DeployDir", "デプロイメント"],
        ["DeployDirInfo", "J2EEデプロイメントディレクトリ"],
        ["ErrorDeployDir", "エラーデプロイメントディレクトリ"],
        ["TestInfo", "\u8a2d\u5b9a\u306e\u30c6\u30b9\u30c8"],
        ["Test", "\u30c6\u30b9\u30c8"],
        ["SaveInfo", "\u8a2d\u5b9a\u306e\u4fdd\u5b58"],
        ["Save", "\u4fdd\u5b58"],
        ["HelpInfo", "\u30d8\u30eb\u30d7"],
        ["ServerError", "\u30b5\u30fc\u30d0\u8a2d\u5b9a\u30a8\u30e9\u30fc"],
        ["ErrorJavaHome", "Java\u306e\u30db\u30fc\u30e0\u30a8\u30e9\u30fc"],
        ["ErrorAdempiereHome", "\u30a2\u30c7\u30f3\u30d4\u30a8\u30fc\u30ec\u306e\u30db\u30fc\u30e0\u30da\u30fc\u30b8\u30a8\u30e9\u30fc"],
        ["ErrorAppsServer", "\u30a2\u30d7\u30ea\u30b1\u30fc\u30b7\u30e7\u30f3\u30fb\u30b5\u30fc\u30d0\u306e\u30a8\u30e9\u30fc\uff1alocalhost"],
        ["ErrorWebPort", "\u30a6\u30a8\u30d6\u30dd\u30fc\u30c8\u306e\u30a8\u30e9\u30fc"],
        ["ErrorJNPPort", "JNP\u30dd\u30fc\u30c8\u306e\u30a8\u30e9\u30fc"],
        ["ErrorDatabaseServer", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30fb\u30b5\u30fc\u30d0\u306e\u30a8\u30e9\u30fc\uff1alocalhost"],
        ["ErrorDatabasePort", "\u30c7\u30fc\u30bf\u30d9\u30fc\u30b9\u30dd\u30fc\u30c8\u306e\u30a8\u30e9\u30fc"],
        ["ErrorJDBC", "JDBC\u63a5\u7d9a\u306e\u30a8\u30e9\u30fc"],
        ["ErrorTNS", "TNS\u63a5\u7d9a\u306e\u30a8\u30e9\u30fc"],
        ["ErrorMailServer", "\u30e1\u30fc\u30eb\u30fb\u30b5\u30fc\u30d0\u306e\u30a8\u30e9\u30fc\uff1alocalhost"],
        ["ErrorMail", "\u30e1\u30fc\u30eb\u306e\u30a8\u30e9\u30fc"],
        ["ErrorSave", "\u4fdd\u5b58\u306e\u30a8\u30e9\u30fc"],
        ["EnvironmentSaved", "\u8a2d\u5b9a\u3092\u4fdd\u5b58\u3057\u307e\u3057\u305f\u3002\n\u30a2\u30d7\u30ea\u30b1\u30fc\u30b7\u30e7\u30f3\u30fb\u30b5\u30fc\u30d0\u3092\u958b\u3044\u3066\u4e0b\u3055\u3044\u3002"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
