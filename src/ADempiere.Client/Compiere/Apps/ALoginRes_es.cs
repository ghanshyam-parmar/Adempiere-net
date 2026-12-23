namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Spanish). Port of <c>org.compiere.apps.ALoginRes_es</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_es
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Conexión"],
        ["Defaults", "Predeterminados"],
        ["Login", "Autenticación ADempiere"],
        ["File", "Archivo"],
        ["Exit", "Salir"],
        ["Help", "Ayuda"],
        ["About", "Acerca de"],
        ["Host", "&Servidor"],
        ["Database", "Base de datos"],
        ["User", "&Usuario"],
        ["EnterUser", "Introduzca Usuario Aplicación"],
        ["Password", "&Contraseña"],
        ["EnterPassword", "Introduzca Contraseña Aplicación"],
        ["Language", "Lenguaje"],
        ["SelectLanguage", "Seleccione su lenguaje"],
        ["Role", "Rol"],
        ["Client", "Compañía"],
        ["Organization", "Organización"],
        ["Date", "Fecha"],
        ["Warehouse", "Almacén"],
        ["Printer", "Impresora"],
        ["Connected", "Conectado"],
        ["NotConnected", "No Conectado"],
        ["DatabaseNotFound", "Base de datos no encontrada"],
        ["UserPwdError", "Usuario-Contraseña no coinciden"],
        ["RoleNotFound", "Perfil no encontrado/incompleto"],
        ["Authorized", "Autorizado"],
        ["Ok", "Aceptar"],
        ["Cancel", "Cancelar"],
        ["VersionConflict", "Conflicto de versión:"],
        ["VersionInfo", "Servidor <> Cliente"],
        ["PleaseUpgrade", "Favor descargar una nueva versión desde el servidor"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
