namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Hungarian). Port of <c>org.compiere.plaf.PlafRes_hu</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_hu
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Háttérszín típus"],
        ["BackColType_Flat", "Sima"],
        ["BackColType_Gradient", "Gradiens"],
        ["BackColType_Lines", "Vonalas"],
        ["BackColType_Texture", "Textúrázott"],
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
        ["TestString", "This is just a Test! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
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

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
