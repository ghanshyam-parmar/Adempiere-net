namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Spanish). Port of <c>org.compiere.plaf.PlafRes_es</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_es
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tipo Color de Fondo"],
        ["BackColType_Flat", "Plano"],
        ["BackColType_Gradient", "Pendiente"],
        ["BackColType_Lines", "Líneas"],
        ["BackColType_Texture", "Textura"],
        //
        ["LookAndFeelEditor", "Editor Look & Feel"],
        ["LookAndFeel", "Look & Feel"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Editar Tema Adempiere"],
        ["SetDefault", "Fondo Por Defecto"],
        ["SetDefaultColor", "Color de Fondo"],
        ["ColorBlind", "Deficiéncia de Color"],
        ["Example", "Ejemplo"],
        ["Reset", "Reiniciar"],
        ["OK", "Aceptar"],
        ["Cancel", "Cancelar"],
        //
        ["AdempiereThemeEditor", "Editor Tema Adempiere"],
        ["MetalColors", "Colores Metálicos"],
        ["AdempiereColors", "Colores Adempiere"],
        ["AdempiereFonts", "Fuentes Adempiere"],
        ["Primary1Info", "Sombra, Separador"],
        ["Primary1", "Primario 1"],
        ["Primary2Info", "Línea Enfocada, Menú Seleccionado"],
        ["Primary2", "Primario 2"],
        ["Primary3Info", "Fila de Tabla Seleccionada, Texto Seleccionado, Indicador de Fondo"],
        ["Primary3", "Primario 3"],
        ["Secondary1Info", "Líneas Marco"],
        ["Secondary1", "Secundario 1"],
        ["Secondary2Info", "Pestañas Inactivas, Campos Pulsados, Texto + Marco Inactivos"],
        ["Secondary2", "Secundario 2"],
        ["Secondary3Info", "Fondo"],
        ["Secondary3", "Secundario 3"],
        //
        ["ControlFontInfo", "Fuente de Control"],
        ["ControlFont", "Fuente de Etiqueta"],
        ["SystemFontInfo", "Indicador, Árbol Nodo"],
        ["SystemFont", "Fuente del Sistema"],
        ["UserFontInfo", "Datos Entrados Por el Usuario"],
        ["UserFont", "Fuente de Campo"],
        ["SmallFont", "Fuente Pequeña"],
        ["WindowTitleFont", "Fuente de Título"],
        ["MenuFont", "Fuente del Menú"],
        //
        ["MandatoryInfo", "Campo de fondo Obligatorio"],
        ["Mandatory", "Obligatorio"],
        ["ErrorInfo", "Error en el Campo de Fondo"],
        ["Error", "Error"],
        ["InfoInfo", "Información Campo de Fondo"],
        ["Info", "Información"],
        ["WhiteInfo", "Líneas"],
        ["White", "Blanco"],
        ["BlackInfo", "Líneas, Texto"],
        ["Black", "Negro"],
        ["InactiveInfo", "Campo de Fondo Inactivo"],
        ["Inactive", "Inactivo"],
        ["TextOKInfo", "Texto Superior OK"],
        ["TextOK", "Texto - OK"],
        ["TextIssueInfo", "Error en el Texto Superior"],
        ["TextIssue", "Texto - Error"],
        //
        ["FontChooser", "Seleccionador de Fuente"],
        ["Fonts", "Fuentes"],
        ["Plain", "Plana"],
        ["Italic", "Itálica"],
        ["Bold", "Negrita"],
        ["BoldItalic", "Negrita & Itálica"],
        ["Name", "Nombre"],
        ["Size", "Tamaño"],
        ["Style", "Estilo"],
        ["TestString", "Esto es solo una prueba! El rápido zorro marrón está haciendo alguna cosa. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Fuente"],
        //
        ["AdempiereColorEditor", "Editor Color Adempiere"],
        ["AdempiereType", "Tipo Color"],
        ["GradientUpperColor", "Color Superior Degradado"],
        ["GradientLowerColor", "Color Inferior Degradado"],
        ["GradientStart", "Inicio Degradado"],
        ["GradientDistance", "Distancia Degradado"],
        ["TextureURL", "Textura URL"],
        ["TextureAlpha", "Textura Alfa"],
        ["TextureTaintColor", "Textura Color Empañado"],
        ["LineColor", "Color de Línea"],
        ["LineBackColor", "Color de Fondo"],
        ["LineWidth", "Anchura Línea"],
        ["LineDistance", "Distancia Línea"],
        ["FlatColor", "Color Plano"],
        ["UITheme", "Tema Interface de Usuario"],
        ["Preview", "Pre-visualizar"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
