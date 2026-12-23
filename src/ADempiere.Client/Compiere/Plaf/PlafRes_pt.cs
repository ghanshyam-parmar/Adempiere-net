namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Portuguese). Port of <c>org.compiere.plaf.PlafRes_pt</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_pt
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tipo da Cor de Fundo"],
        ["BackColType_Flat", "Plano"],
        ["BackColType_Gradient", "Degradê"],
        ["BackColType_Lines", "Linhas"],
        ["BackColType_Texture", "Textura"],
        //
        ["LookAndFeelEditor", "Editor: Look & Feel"],
        ["LookAndFeel", "Look & Feel"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Editar Tema Adempiere"],
        ["SetDefault", "Fundo Padrão"],
        ["SetDefaultColor", "Cor de Fundo"],
        ["ColorBlind", "Deficiência de Cor"],
        ["Example", "Exemplo"],
        ["Reset", "Reinicializar"],
        ["OK", "OK"],
        ["Cancel", "Cancelar"],
        //
        ["AdempiereThemeEditor", "Adempiere: Editor de Temas"],
        ["MetalColors", "Cores Metal"],
        ["AdempiereColors", "Cores Adempiere"],
        ["AdempiereFonts", "Fontes Adempiere"],
        ["Primary1Info", "Sombra, Separador"],
        ["Primary1", "Primário 1"],
        ["Primary2Info", "Linha de Foco, Menu Selecionado"],
        ["Primary2", "Primário 2"],
        ["Primary3Info", "Linha da Tabele Selecionada, Texto Selecionado, Fundo Dicas"],
        ["Primary3", "Primário 3"],
        ["Secondary1Info", "Bordas de Linhas"],
        ["Secondary1", "Secundário 1"],
        ["Secondary2Info", "Tabs Inativas, Campos Pressed, Borda Inativa + Texto"],
        ["Secondary2", "Secundário 2"],
        ["Secondary3Info", "�rea de Fundo"],
        ["Secondary3", "Secundário 3"],
        //
        ["ControlFontInfo", "Controle de Fonte"],
        ["ControlFont", "Rótulo da Fonte"],
        ["SystemFontInfo", "Tool Tip, Tree nodes"],
        ["SystemFont", "System Font"],
        ["UserFontInfo", "Entrada de Dados pelo Usuário"],
        ["UserFont", "Fonte dos Campos"],
        ["SmallFont", "Fonte pequena"],
        ["WindowTitleFont", "Fonte do Título"],
        ["MenuFont", "Fonte do Menu"],
        //
        ["MandatoryInfo", "Fundo de Campos Obrigat�rios"],
        ["Mandatory", "Obrigatório"],
        ["ErrorInfo", "Fundo de Campo de Erro"],
        ["Error", "Erro"],
        ["InfoInfo", "Fundo de Campos Informativos"],
        ["Info", "Info"],
        ["WhiteInfo", "Linhas"],
        ["White", "Branco"],
        ["BlackInfo", "Linhas, Texto"],
        ["Black", "Preto"],
        ["InactiveInfo", "Fundo de Campo Inativo"],
        ["Inactive", "Inativo"],
        ["TextOKInfo", "OK Fundo do Texto"],
        ["TextOK", "Texto - OK"],
        ["TextIssueInfo", "Fundo do Texto de Erro"],
        ["TextIssue", "Texto - Erro"],
        //
        ["FontChooser", "Selecionar Fonte"],
        ["Fonts", "Fontes"],
        ["Plain", "Plano"],
        ["Italic", "Itálico"],
        ["Bold", "Negrito"],
        ["BoldItalic", "Negrito & Itálico"],
        ["Name", "Nome"],
        ["Size", "Tamanho"],
        ["Style", "Estilo"],
        ["TestString", "Somente teste! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Fonte"],
        //
        ["AdempiereColorEditor", "Adempiere: Editor de Cores"],
        ["AdempiereType", "Tipo de Cor"],
        ["GradientUpperColor", "Cor Degradê Superior"],
        ["GradientLowerColor", "Cor Degradê Inferior"],
        ["GradientStart", "Início do Degradê"],
        ["GradientDistance", "Distância do Degradê"],
        ["TextureURL", "URL Textura"],
        ["TextureAlpha", "Alfa Textura"],
        ["TextureTaintColor", "Coloração da Textura"],
        ["LineColor", "Cor da Linha"],
        ["LineBackColor", "Cores de Fundo"],
        ["LineWidth", "Largura da Linha"],
        ["LineDistance", "Distância das linhas"],
        ["FlatColor", "Cores Planas"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
