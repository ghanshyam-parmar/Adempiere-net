namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_ja).
/// Port of <c>org.compiere.db.DBRes_ja</c>.
/// </summary>
public class DBRes_ja : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "アデンピエーレの接続" },
        { "Name", "名前" },
        { "AppsHost", "アプリケーション・サーバ" },
        { "AppsPort", "アプリケーション・ポート" },
        { "TestApps", "アプリケーション・サーバのテスト" },
        { "DBHost", "データベース・サーバ" },
        { "DBPort", "データベース・ポート" },
        { "DBName", "データベースの名前" },
        { "DBUidPwd", "ユーザ / パスワード" },
        { "ViaFirewall", "ファイアウォール" },
        { "FWHost", "ファイアウォール・サーバ" },
        { "FWPort", "ファイアウォール・ポート" },
        { "TestConnection", "データベース・サーバのテスト" },
        { "Type", "データベース" },
        { "BequeathConnection", "継承接続" },
        { "Overwrite", "オーバーライド" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "接続エラー" },
        { "ServerNotActive", "サーバーが見つかりません" },
    };
}