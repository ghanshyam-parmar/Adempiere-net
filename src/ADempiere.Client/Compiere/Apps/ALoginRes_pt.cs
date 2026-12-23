namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Portuguese). Port of <c>org.compiere.apps.ALoginRes_pt</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it. The Java source stores two U+FFFD replacement characters instead of çã in
/// <c>PleaseUpgrade</c> (the file lost them when it was saved); they are copied verbatim, so the port shows exactly what
/// the Java client showed.
/// </remarks>
public static class ALoginRes_pt
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Conexão"],
        ["Defaults", "Padrões"],
        ["Login", "ADempiere Login"],
        ["File", "Arquivo"],
        ["Exit", "Sair"],
        ["Help", "Ajuda"],
        ["About", "Sobre"],
        ["Host", "Servidor"],
        ["Database", "Banco de Dados"],
        ["User", "Usuário"],
        ["EnterUser", "Entre com o Usuário da Aplicação"],
        ["Password", "Senha"],
        ["EnterPassword", "Entre com a senha da Aplicação"],
        ["Language", "Idioma"],
        ["SelectLanguage", "Selecione o idioma"],
        ["Role", "Regra"],
        ["Client", "Cliente"],
        ["Organization", "Organização"],
        ["Date", "Data"],
        ["Warehouse", "Depósito"],
        ["Printer", "Impressora"],
        ["Connected", "Conectado"],
        ["NotConnected", "Não conectado"],
        ["DatabaseNotFound", "Banco de Dados não encontrado"],
        ["UserPwdError", "Usuário/Senha inválidos"],
        ["RoleNotFound", "Regra não encontrada/incorreta"],
        ["Authorized", "Autorizado"],
        ["Ok", "Ok"],
        ["Cancel", "Cancelar"],
        ["VersionConflict", "Conflito de Versões:"],
        ["VersionInfo", "Servidor <> Cliente"],
        ["PleaseUpgrade", "Favor executar o programa de atualiza\uFFFD\uFFFDo"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
