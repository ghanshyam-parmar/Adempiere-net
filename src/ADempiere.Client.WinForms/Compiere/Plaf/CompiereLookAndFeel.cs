using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// The Compiere look-and-feel. Port of <c>org.compiere.plaf.CompiereLookAndFeel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalLookAndFeel</c> and installs a set of <c>Compiere*UI</c> delegates plus the blue-metal theme.
/// WinForms components are not painted by a look-and-feel, so the port keeps the <b>theme registry and the UI-default
/// table</b> (name, description, theme selection, the <c>BACKGROUND</c>/<c>BACKGROUND_FILL</c>/<c>TABLEVEL</c> client
/// property keys and the <c>…UI</c> class-name entries) and does not install delegates. The mapping table is retained
/// because the Java class carries it and future control ports consult it; it is data, never reflected on.</para>
/// <para><c>MetalLookAndFeel.setCurrentTheme</c> is the class's own <see cref="SetCurrentTheme"/>; the theme type is
/// <see cref="CompiereTheme"/> (the JDK <c>MetalTheme</c> has no counterpart).</para>
/// </remarks>
public class CompiereLookAndFeel : LookAndFeel
{
    /// <summary>The look-and-feel name (Java <c>NAME</c>).</summary>
    public const string NAME = "Compiere";

    private static readonly CompiereTheme sCompiereTheme = new CompiereThemeBlueMetal();

    private static CompiereTheme sTheme = sCompiereTheme;

    /// <summary>Whether corners are painted round (Java <c>ROUND</c>).</summary>
    protected static bool ROUND = false;

    /// <summary>Key of the client property that paints a <c>CompiereColor</c> background (Java <c>BACKGROUND</c>).</summary>
    public const string BACKGROUND = "CompiereBackground";

    /// <summary>
    /// Key of the client property that forces the standard background for rectangle items (Java
    /// <c>BACKGROUND_FILL</c>).
    /// </summary>
    public const string BACKGROUND_FILL = "CompiereBackgroundFill";

    /// <summary>Key of the client property holding a panel's tab level (Java <c>TABLEVEL</c>).</summary>
    public const string TABLEVEL = "TabLevel";

    /// <summary>The version tag (Java <c>VERSION</c>).</summary>
    public const string VERSION = "R1.4.0";

    /// <summary>Creates the look-and-feel (Java constructor).</summary>
    public CompiereLookAndFeel()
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
    public override string GetDescription() => "Compiere Look & Feel - (c) 2001-2005 Jorg Janke";

    /// <summary>
    /// Builds the UI-default table (Java <c>getDefaults</c>: current theme, class defaults, system colours, component
    /// defaults).
    /// </summary>
    /// <returns>the table.</returns>
    public override UIDefaults GetDefaults()
    {
        //	Java: MetalLookAndFeel.setCurrentTheme(s_theme) before building the table.
        SetCurrentTheme(sTheme);

        var defaults = new UIDefaults();
        InitSystemColorDefaults(defaults);
        InitComponentDefaults(defaults);
        InitClassDefaults(defaults);
        return defaults;
    }

    /// <summary>
    /// Records the Java UI-delegate class names (Java <c>initClassDefaults</c>). WinForms installs no delegates, so these
    /// entries are reference data; the names are the port's namespace for the Java <c>org.compiere.plaf.Compiere*UI</c>
    /// classes.
    /// </summary>
    /// <param name="table">the table.</param>
    protected virtual void InitClassDefaults(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);

        PutDefault(table, "PanelUI");
        PutDefault(table, "ButtonUI");
        PutDefault(table, "ToggleButtonUI");
        PutDefault(table, "TabbedPaneUI");
        PutDefault(table, "TableHeaderUI");
        PutDefault(table, "RadioButtonUI");
        PutDefault(table, "CheckBoxUI");
        PutDefault(table, "ComboBoxUI");
        PutDefault(table, "MenuUI");
        PutDefault(table, "MenuBarUI");
        PutDefault(table, "MenuItemUI");
        PutDefault(table, "CheckBoxMenuItemUI");
        PutDefault(table, "ToolBarUI");
        PutDefault(table, "RootPaneUI");
        PutDefault(table, "ViewportUI");
        PutDefault(table, "SplitPaneUI");
        PutDefault(table, "ScrollPaneUI");
        PutDefault(table, "LabelUI");
        PutDefault(table, "ToolTipUI");
        PutDefault(table, "TextAreaUI");
    }

    /// <summary>Puts the "uiKey → class name" pair (Java <c>putDefault</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="uiKey">the Swing UI key.</param>
    private static void PutDefault(UIDefaults table, string uiKey)
        => table.Put(uiKey, "Compiere.Plaf.Compiere" + uiKey);

    /// <summary>
    /// Seeds the system-colour keys from the active theme (Java <c>initSystemColorDefaults</c>). Java's Metal L&amp;F
    /// derives <c>control</c>/<c>controlText</c>/<c>text</c>/… from the active theme; the port derives the same keys from
    /// <see cref="CompiereTheme"/>.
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
    /// Seeds the component defaults from the theme (Java <c>initComponentDefaults</c>): fonts, panel background, the
    /// ComboBox background aliases and the extended-theme field colours.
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

        //	Java: ComboBox defaults alias the text-field background.
        var textFieldBackground = table.GetColor("TextField.background");
        table.Put("ComboBox.background", textFieldBackground);
        table.Put("ComboBox.listBackground", textFieldBackground);

        //	Java: the theme publishes the field-state colours (error/mandatory/inactive/info).
        sTheme.AddCustomEntriesToTable(table);
    }

    /// <summary>Re-creates the default theme (Java <c>createDefaultTheme</c>).</summary>
    protected virtual void CreateDefaultTheme() => SetCurrentTheme(sTheme);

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

    /// <summary>The Compiere blue-metal theme instance (Java <c>getCompiereTheme</c>).</summary>
    /// <returns>the theme.</returns>
    public static CompiereTheme GetCompiereTheme() => sCompiereTheme;

    /// <summary>Error feedback (Java <c>provideErrorFeedback</c>).</summary>
    /// <param name="component">the component the error occurred in.</param>
    public override void ProvideErrorFeedback(Control? component) => base.ProvideErrorFeedback(component);
}
