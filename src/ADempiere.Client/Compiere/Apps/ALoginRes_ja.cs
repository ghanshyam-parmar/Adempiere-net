namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Japanese). Port of <c>org.compiere.apps.ALoginRes_ja</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_ja
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "接続"],
        ["Defaults", "デフォルト"],
        ["Login", "アデンピエーレ ログイン"],
        ["File", "ファイル"],
        ["Exit", "終了"],
        ["Help", "ヘルプ"],
        ["About", "情報"],
        ["Host", "サーバー"],
        ["Database", "データベース"],
        ["User", "ユーザー"],
        ["EnterUser", "アプリケーションのユーザー名を入力して下さい"],
        ["Password", "パスワード"],
        ["EnterPassword", "アプリケーションのパスワードを入力して下さい"],
        ["Language", "言語"],
        ["SelectLanguage", "言語を選択して下さい"],
        ["Role", "役割"],
        ["Client", "会社"],
        ["Organization", "部課"],
        ["Date", "日付"],
        ["Warehouse", "倉庫"],
        ["Printer", "プリンタ"],
        ["Connected", "接続済み"],
        ["NotConnected", "未接続"],
        ["DatabaseNotFound", "データベースが見つかりません"],
        ["UserPwdError", "ユーザー名とパスワードが一致しません"],
        ["RoleNotFound", "役割が見つかりません"],
        ["Authorized", "認証済み"],
        ["Ok", "OK"],
        ["Cancel", "キャンセル"],
        ["VersionConflict", "バージョンが合いません:"],
        ["VersionInfo", "サーバ <> クライアント"],
        ["PleaseUpgrade", "バージョンアップして下さい"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
