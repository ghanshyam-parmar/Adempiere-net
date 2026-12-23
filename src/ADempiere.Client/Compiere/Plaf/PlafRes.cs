namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (English). Port of <c>org.compiere.plaf.PlafRes</c>.
/// </summary>
/// <remarks>
/// Java extends <c>ListResourceBundle</c>, whose constructor calls <c>getContents()</c>; a translated subclass therefore
/// only overrides the content matrix. The port mirrors that contract: <see cref="GetContents()"/> is <c>virtual</c> and
/// the constructor builds the lookup from it, so a <c>PlafRes_xx</c> subclass supplies its own <c>Contents</c> matrix and
/// inherits <c>GetString(key)</c> unchanged. One subclass per language lives next to this file.
/// </remarks>
public class PlafRes
{
    /// <summary>The content (the Java <c>contents</c> matrix).</summary>
    protected static readonly object?[][] Contents =
    [
        ["BackColType", "Background Color Type"],
        ["BackColType_Flat", "Flat"],
        ["BackColType_Gradient", "Gradient"],
        ["BackColType_Lines", "Lines"],
        ["BackColType_Texture", "Texture"],
        //
        ["LookAndFeelEditor", "Look & Feel Editor"],
        ["LookAndFeel", "Look & Feel"],
        ["Theme", "Theme"],
        ["EditAdempiereTheme", "Edit Adempiere Theme"],
        ["SetDefault", "Default Background"],
        ["SetDefaultColor", "Background Color"],
        ["ColorBlind", "Color Deficiency"],
        ["Example", "Example"],
        ["Reset", "Reset"],
        ["OK", "OK"],
        ["Cancel", "Cancel"],
        //
        ["AdempiereThemeEditor", "Adempiere Theme Editor"],
        ["MetalColors", "Metal Colors"],
        ["AdempiereColors", "Adempiere Colors"],
        ["AdempiereFonts", "Adempiere Fonts"],
        ["Primary1Info", "Shadow, Separator"],
        ["Primary1", "Primary 1"],
        ["Primary2Info", "Focus Line, Selected Menu"],
        ["Primary2", "Primary 2"],
        ["Primary3Info", "Table Selected Row, Selected Text, ToolTip Background"],
        ["Primary3", "Primary 3"],
        ["Secondary1Info", "Border Lines"],
        ["Secondary1", "Secondary 1"],
        ["Secondary2Info", "Inactive Tabs, Pressed Fields, Inactive Border + Text"],
        ["Secondary2", "Secondary 2"],
        ["Secondary3Info", "Background"],
        ["Secondary3", "Secondary 3"],
        //
        ["ControlFontInfo", "Control Font"],
        ["ControlFont", "Label Font"],
        ["SystemFontInfo", "Tool Tip, Tree nodes"],
        ["SystemFont", "System Font"],
        ["UserFontInfo", "User Entered Data"],
        ["UserFont", "Field Font"],
        ["SmallFont", "Small Font"],
        ["WindowTitleFont", "Title Font"],
        ["MenuFont", "Menu Font"],
        //
        ["MandatoryInfo", "Mandatory Field Background"],
        ["Mandatory", "Mandatory"],
        ["ErrorInfo", "Error Field Background"],
        ["Error", "Error"],
        ["InfoInfo", "Info Field Background"],
        ["Info", "Info"],
        ["WhiteInfo", "Lines"],
        ["White", "White"],
        ["BlackInfo", "Lines, Text"],
        ["Black", "Black"],
        ["InactiveInfo", "Inactive Field Background"],
        ["Inactive", "Inactive"],
        ["TextOKInfo", "OK Text Foreground"],
        ["TextOK", "Text - OK"],
        ["TextIssueInfo", "Error Text Foreground"],
        ["TextIssue", "Text - Error"],
        //
        ["FontChooser", "Font Chooser"],
        ["Fonts", "Fonts"],
        ["Plain", "Plain"],
        ["Italic", "Italic"],
        ["Bold", "Bold"],
        ["BoldItalic", "Bold & Italic"],
        ["Name", "Name"],
        ["Size", "Size"],
        ["Style", "Style"],
        ["TestString",
            "This is just a Test! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Font"],
        //
        ["AdempiereColorEditor", "Adempiere Color Editor"],
        ["AdempiereType", "Color Type"],
        ["GradientUpperColor", "Gradient Upper Color"],
        ["GradientLowerColor", "Gradient Lower Color"],
        ["GradientStart", "Gradient Start"],
        ["GradientDistance", "Gradient Distance"],
        ["TextureURL", "Texture URL"],
        ["TextureAlpha", "Texture Alpha"],
        ["TextureTaintColor", "Texture Taint Color"],
        ["LineColor", "Line Color"],
        ["LineBackColor", "Background Color"],
        ["LineWidth", "Line Width"],
        ["LineDistance", "Line Distance"],
        ["FlatColor", "Flat Color"],
        ["UITheme", "User Interface Theme"],
        ["Preview", "Preview"],
    ];

    private readonly Dictionary<string, string> m_map = new(StringComparer.Ordinal);

    /// <summary>Creates the English bundle (Java's <c>ListResourceBundle</c> constructor).</summary>
    public PlafRes()
        : this(Contents)
    {
    }

    /// <summary>
    /// Creates a bundle from an explicit content matrix. A translated bundle (<c>PlafRes_xx</c>) exposes its matrix through
    /// <see cref="Create"/> and uses this constructor, which is the port's counterpart of the Java
    /// <c>ListResourceBundle</c> subclass contract.
    /// </summary>
    /// <param name="contents">the key/value matrix.</param>
    public PlafRes(object?[][] contents)
    {
        ArgumentNullException.ThrowIfNull(contents);

        foreach (var entry in contents)
        {
            if (entry is [string key, string value])
            {
                m_map[key] = value;
            }
        }
    }

    /// <summary>
    /// Wraps an explicit content matrix in a bundle. This is the port's stand-in for instantiating a Java
    /// <c>ListResourceBundle</c> subclass: the translated bundles (<c>PlafRes_xx</c>) expose their matrix and callers use
    /// this factory.
    /// </summary>
    /// <param name="contents">the key/value matrix.</param>
    /// <returns>the bundle.</returns>
    public static PlafRes From(object?[][] contents) => new(contents);

    /// <summary>Returns the string for <paramref name="key"/> (empty when missing).</summary>
    /// <param name="key">resource key.</param>
    /// <returns>the text.</returns>
    public string GetString(string key) => m_map.TryGetValue(key, out var value) ? value : string.Empty;

    /// <summary>Returns the content (Java <c>getContents</c>); a translated bundle overrides this.</summary>
    /// <returns>the key/value matrix.</returns>
    protected virtual object?[][] GetContents() => Contents;

    /// <summary>The keys of the bundle.</summary>
    public IEnumerable<string> Keys => m_map.Keys;
}
