using Compiere.Plaf;
using Compiere.Swing;

namespace Adempiere.Plaf;

/// <summary>
/// The Adempiere look-and-feel. Port of <c>org.adempiere.plaf.AdempiereLookAndFeel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the JGoodies <c>Plastic3DLookAndFeel</c> and installs <c>Adempiere*UI</c> delegates with the
/// Adempiere theme. As with <see cref="CompiereLookAndFeel"/>, WinForms has no delegate layer, so the port keeps the theme
/// registry, the name/description, the <c>TABLEVEL</c>/<c>HIDE_IF_ONE_TAB</c> keys and the UI-default table. The base class
/// is <see cref="LookAndFeel"/>; the theme type is <see cref="CompiereTheme"/>, because the port has a single theme
/// representation (the JGoodies <c>PlasticTheme</c> has no counterpart).</para>
/// <para><see cref="GetInstalledThemes"/> stands in for the list the JGoodies base class exposes; it returns the Adempiere
/// theme instances the client can select.</para>
/// <para>Icons (Java's JGoodies/JDK GIF resources) come from the client's Font Awesome font, like the toolbar icons.</para>
/// </remarks>
public class AdempiereLookAndFeel : LookAndFeel
{
    /// <summary>The look-and-feel name (Java <c>NAME</c>).</summary>
    public const string NAME = "Adempiere";

    private static readonly CompiereTheme sAdempiereTheme = new AdempiereTheme();

    private static CompiereTheme sTheme = sAdempiereTheme;

    /// <summary>Whether corners are painted round (Java <c>ROUND</c>).</summary>
    protected static bool ROUND = false;

    /// <summary>Key of the client property holding a panel's tab level (Java <c>TABLEVEL</c>).</summary>
    public const string TABLEVEL = "TabLevel";

    /// <summary>Key of the "hide if only one tab" hint (Java <c>HIDE_IF_ONE_TAB</c>).</summary>
    public const string HIDE_IF_ONE_TAB = "adempiere.hideIfOneTab";

    /// <summary>Creates the look-and-feel (Java constructor).</summary>
    public AdempiereLookAndFeel()
    {
    }

    /// <summary>The look-and-feel name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public override string GetName() => NAME;

    /// <summary>The look-and-feel id (Java <c>getID</c>).</summary>
    /// <returns>the id.</returns>
    public override string GetId() => NAME;

    /// <summary>The description (Java <c>getDescription</c>).</summary>
    /// <returns>the description.</returns>
    public override string GetDescription() => "Adempiere Look & Feel - (c) 2001-2005 Victor Perez";

    /// <summary>Builds the UI-default table (Java <c>getDefaults</c>).</summary>
    /// <returns>the table.</returns>
    public override UIDefaults GetDefaults()
    {
        var defaults = new UIDefaults();
        InitSystemColorDefaults(defaults);
        InitComponentDefaults(defaults);
        InitClassDefaults(defaults);
        return defaults;
    }

    /// <summary>
    /// Records the Java UI-delegate class names (Java <c>initClassDefaults</c>); reference data in the port.
    /// </summary>
    /// <param name="table">the table.</param>
    protected virtual void InitClassDefaults(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);

        PutDefault(table, "ComboBoxUI");
        PutDefault(table, "LabelUI");
        PutDefault(table, "TabbedPaneUI");
    }

    /// <summary>Puts the "uiKey → class name" pair (Java <c>putDefault</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="uiKey">the Swing UI key.</param>
    private static void PutDefault(UIDefaults table, string uiKey)
        => table.Put(uiKey, "Adempiere.Plaf.Adempiere" + uiKey);

    /// <summary>
    /// Seeds the system-colour keys from the Adempiere theme (Java <c>initSystemColorDefaults</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    protected virtual void InitSystemColorDefaults(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);

        table.Put("control", sTheme.GetSecondary3());
        table.Put("controlText", sTheme.GetBlack());
        table.Put("controlHighlight", sTheme.GetSecondary2());
        table.Put("controlShadow", sTheme.GetSecondary2());
        table.Put("controlDarkShadow", sTheme.GetSecondary1());
        table.Put("controlInfo", sTheme.GetSecondary1());
        table.Put("text", sTheme.GetWhite());
        table.Put("textText", sTheme.GetBlack());
        table.Put("textHighlight", sTheme.GetPrimary2());
        table.Put("textHighlightText", sTheme.GetWhite());
        table.Put("textInactiveText", sTheme.GetSecondary1());
        table.Put("info", sTheme.GetInfo());
    }

    /// <summary>
    /// Seeds the component defaults from the Adempiere theme (Java <c>initComponentDefaults</c>), including the
    /// ComboBox aliases and the theme's own custom entries.
    /// </summary>
    /// <param name="table">the table.</param>
    protected virtual void InitComponentDefaults(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);

        table.Put("Panel.background", sTheme.GetSecondary3());
        table.Put("Panel.foreground", sTheme.GetBlack());
        table.Put("Label.background", sTheme.GetSecondary3());
        table.Put("Label.foreground", sTheme.GetBlack());
        table.Put("Label.font", sTheme.GetControlTextFont());
        table.Put("Button.background", sTheme.GetSecondary3());
        table.Put("Button.foreground", sTheme.GetBlack());
        table.Put("Button.font", sTheme.GetControlTextFont());
        table.Put("TextField.background", sTheme.GetWhite());
        table.Put("TextField.foreground", sTheme.GetBlack());
        table.Put("TextField.font", sTheme.GetControlTextFont());
        table.Put("TextArea.font", sTheme.GetControlTextFont());
        table.Put("Table.font", sTheme.GetControlTextFont());
        table.Put("Table.background", sTheme.GetWhite());
        table.Put("Table.foreground", sTheme.GetBlack());
        table.Put("Table.selectionBackground", sTheme.GetPrimary2());
        table.Put("Table.selectionForeground", sTheme.GetWhite());
        table.Put("TabbedPane.font", sTheme.GetControlTextFont());
        table.Put("Menu.font", sTheme.GetMenuTextFont());
        table.Put("MenuBar.font", sTheme.GetMenuTextFont());
        table.Put("MenuItem.font", sTheme.GetMenuTextFont());
        table.Put("ToolTip.font", sTheme.GetControlTextFont());

        //	ComboBox defaults alias the text-field background (Java initComponentDefaults).
        var textFieldBackground = table.GetColor("TextField.background");
        table.Put("ComboBox.background", textFieldBackground);
        table.Put("ComboBox.listBackground", textFieldBackground);

        //	Java's tree icons are resources of the JGoodies package; the port renders the same roles from the client's
        //	Font Awesome font (folder/file glyphs) so no per-icon asset ships.
        table.Put("Tree.openIcon", Compiere.Apps.AIcon.GetIcon(Compiere.Apps.AIcon.TreeOpen));
        table.Put("Tree.closedIcon", Compiere.Apps.AIcon.GetIcon(Compiere.Apps.AIcon.TreeClosed));
        table.Put("Tree.leafIcon", Compiere.Apps.AIcon.GetIcon(Compiere.Apps.AIcon.TreeLeaf));

        //	Java: the theme publishes the field-state colours.
        sTheme.AddCustomEntriesToTable(table);
    }

    /// <summary>Sets the current theme (Java <c>setCurrentTheme</c>); <see langword="null"/> is ignored.</summary>
    /// <param name="theme">the theme.</param>
    public static void SetCurrentTheme(CompiereTheme? theme)
    {
        if (theme is not null)
        {
            sTheme = theme;
        }
    }

    /// <summary>The current theme (Java <c>getCurrentTheme</c>).</summary>
    /// <returns>the theme.</returns>
    public static CompiereTheme GetCurrentTheme() => sTheme;

    /// <summary>The default Adempiere theme (Java <c>getDefaultTheme</c>).</summary>
    /// <returns>the theme.</returns>
    public static CompiereTheme GetDefaultTheme() => sAdempiereTheme;

    /// <summary>
    /// The themes installed with this look-and-feel (Java <c>getInstalledThemes</c>): the Adempiere themes the client can
    /// choose from.
    /// </summary>
    /// <returns>the themes.</returns>
    public static IReadOnlyList<CompiereTheme> GetInstalledThemes() => [new AdempiereThemeInnova()];

    /// <summary>Error feedback (Java <c>provideErrorFeedback</c>).</summary>
    /// <param name="component">the component the error occurred in.</param>
    public override void ProvideErrorFeedback(Control? component) => base.ProvideErrorFeedback(component);
}
