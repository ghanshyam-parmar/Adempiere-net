namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_pt</c>.
/// </summary>
public static class IniRes_pt
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Acordo de Licença",
        ["Do_you_accept"] = "Você aceita os termos da Licença ?",
        ["No"] = "Licença",
        ["Yes_I_Understand"] = "Sim, eu Entendi e Aceito",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licença rejeitada ou expirada",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}