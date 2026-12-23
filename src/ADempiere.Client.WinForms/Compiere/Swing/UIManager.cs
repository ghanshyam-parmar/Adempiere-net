using Adempiere.Plaf;
using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// The look-and-feel registry and UI-default lookup. Port of <c>javax.swing.UIManager</c>.
/// </summary>
/// <remarks>
/// <para>Java's <c>UIManager</c> owns the installed look-and-feels and the <c>UIDefaults</c> table the current one
/// produces; the client asks it for colours and fonts (<c>UIManager.getColor("control")</c>). The port keeps that role.
/// What it cannot keep is the delegate side — <c>setLookAndFeel</c> in Java swaps the <c>ComponentUI</c> of every open
/// window. WinForms controls are not painted by a look-and-feel, so setting a look-and-feel only switches the
/// colour/font table the client reads.</para>
/// <para>The default look-and-feel is the port's <see cref="CompiereLookAndFeel"/> (the Java default is the JDK Metal
/// L&amp;F). The client normally replaces it from the saved properties through <c>AdempierePLAF.setPLAF()</c>; using the
/// Compiere L&amp;F as the fallback means colour lookups are never null before that call.</para>
/// </remarks>
public static class UIManager
{
    /// <summary>Name/class pair of an installed look-and-feel (Java <c>UIManager.LookAndFeelInfo</c>).</summary>
    public sealed class LookAndFeelInfo
    {
        /// <summary>Creates the pair.</summary>
        /// <param name="name">display name.</param>
        /// <param name="className">full type name of the look-and-feel class.</param>
        public LookAndFeelInfo(string name, string className)
        {
            Name = name;
            ClassName = className;
        }

        /// <summary>The display name (Java <c>getName</c>).</summary>
        public string Name { get; }

        /// <summary>The full type name (Java <c>getClassName</c>).</summary>
        public string ClassName { get; }
    }

    private static readonly List<LookAndFeelInfo> InstalledLookAndFeels = new();

    private static LookAndFeel? lookAndFeel;

    static UIManager()
    {
        InstallLookAndFeel(CompiereLookAndFeel.NAME, typeof(CompiereLookAndFeel).FullName!);
        InstallLookAndFeel(AdempiereLookAndFeel.NAME, typeof(AdempiereLookAndFeel).FullName!);
        lookAndFeel = new CompiereLookAndFeel();
    }

    /// <summary>
    /// Installs a look-and-feel so it can be selected by name (Java <c>installLookAndFeel</c>). Installing a class name
    /// that is already present replaces its display name.
    /// </summary>
    /// <param name="name">display name.</param>
    /// <param name="className">full type name of the look-and-feel class.</param>
    public static void InstallLookAndFeel(string name, string className)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(className);

        var existing = InstalledLookAndFeels.FindIndex(info =>
            string.Equals(info.ClassName, className, StringComparison.Ordinal));
        var replacement = new LookAndFeelInfo(name, className);
        if (existing >= 0)
        {
            InstalledLookAndFeels[existing] = replacement;
        }
        else
        {
            InstalledLookAndFeels.Add(replacement);
        }
    }

    /// <summary>The installed look-and-feels (Java <c>getInstalledLookAndFeels</c>).</summary>
    /// <returns>a copy of the list.</returns>
    public static LookAndFeelInfo[] GetInstalledLookAndFeels() => InstalledLookAndFeels.ToArray();

    /// <summary>The current look-and-feel (Java <c>getLookAndFeel</c>).</summary>
    /// <returns>the look-and-feel.</returns>
    public static LookAndFeel GetLookAndFeel() => lookAndFeel ??= new CompiereLookAndFeel();

    /// <summary>Sets the current look-and-feel (Java <c>setLookAndFeel(LookAndFeel)</c>).</summary>
    /// <param name="laf">the look-and-feel; <see langword="null"/> is ignored.</param>
    public static void SetLookAndFeel(LookAndFeel? laf)
    {
        if (laf is not null)
        {
            lookAndFeel = laf;
        }
    }

    /// <summary>
    /// Sets the current look-and-feel from a full type name (Java <c>setLookAndFeel(String)</c>). The type must live in
    /// the client assembly and derive from <see cref="LookAndFeel"/>.
    /// </summary>
    /// <param name="className">the full type name.</param>
    /// <exception cref="ArgumentException">the name does not denote a look-and-feel type.</exception>
    public static void SetLookAndFeel(string className)
    {
        ArgumentNullException.ThrowIfNull(className);

        var type = typeof(LookAndFeel).Assembly.GetType(className, throwOnError: false)
                   ?? global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
        if (type is null || !typeof(LookAndFeel).IsAssignableFrom(type) || type.IsAbstract)
        {
            throw new ArgumentException("Not a look-and-feel class: " + className, nameof(className));
        }

        SetLookAndFeel((LookAndFeel)Activator.CreateInstance(type)!);
    }

    /// <summary>The UI table of the current look-and-feel (Java <c>getLookAndFeelDefaults</c>).</summary>
    /// <returns>the table.</returns>
    public static UIDefaults GetLookAndFeelDefaults() => GetLookAndFeel().GetDefaults();

    /// <summary>Returns a UI-default value (Java <c>UIManager.get(Object)</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public static object? Get(object key) => GetLookAndFeelDefaults().Get(key);

    /// <summary>Returns a UI-default colour (Java <c>UIManager.getColor</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the colour, or <see langword="null"/>.</returns>
    public static Color? GetColor(object key) => GetLookAndFeelDefaults().GetColor(key);

    /// <summary>Returns a UI-default font (Java <c>UIManager.getFont</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the font, or <see langword="null"/>.</returns>
    public static Font? GetFont(object key) => GetLookAndFeelDefaults().GetFont(key);

    /// <summary>Stores a UI-default value (Java <c>UIManager.put</c>).</summary>
    /// <param name="key">the key.</param>
    /// <param name="value">the value.</param>
    public static void Put(object key, object? value) => GetLookAndFeelDefaults().Put(key, value);

    /// <summary>
    /// Applies the look-and-feel defaults that correspond to <paramref name="control"/>'s type (font, foreground,
    /// background; the grid also selection and grid colours).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Port-only counterpart of what Swing's <c>ComponentUI.update</c>/<c>installDefaults</c> does when a component is
    /// created: Java components read the <c>UIManager</c> table by their UI key, WinForms controls know nothing about it, so
    /// each ported <c>C*</c> control calls this once from its constructor (before the client can override anything).
    /// </para>
    /// <para>
    /// The key mapping is the JDK/Swing one: <c>Label</c>, <c>Button</c>, <c>TextField</c>, <c>ComboBox</c>,
    /// <c>CheckBox</c>, <c>RadioButton</c>, <c>Table</c>, <c>Tree</c>, <c>TabbedPane</c> and <c>Panel</c>.
    /// </para>
    /// </remarks>
    /// <param name="control">the control to style, or <see langword="null"/>.</param>
    public static void ApplyControlDefaults(Control? control)
    {
        if (control is null)
        {
            return;
        }

        //	WinForms chrome that Swing painted itself: a ToolStrip (menu bar, toolbar, status bar) is not a Swing component
        //	with a UI key of its own, so it reads the theme's control colours from the same table.
        if (control is ToolStrip strip)
        {
            if (GetColor("control") is { } stripBackground)
            {
                strip.BackColor = stripBackground;
            }

            if (GetColor("controlText") is { } stripForeground)
            {
                strip.ForeColor = stripForeground;
            }

            //	Metal/Compiere paint the menu bar, tool bar and popups with the theme colours; the WinForms default
            //	renderer ignores them, so the strips get the theme-driven renderer.
            strip.Renderer = new CompiereThemeToolStripRenderer();
            return;
        }

        var key = control switch
        {
            DataGridView => "Table",
            TreeView => "Tree",
            TabControl => "TabbedPane",
            ComboBox => "ComboBox",
            CheckBox => "CheckBox",
            RadioButton => "RadioButton",
            TextBox => "TextField",
            Button => "Button",
            Label => "Label",
            Panel => "Panel",
            _ => null,
        };
        if (key is null)
        {
            return;
        }

        if (GetFont(key + ".font") is { } font)
        {
            control.Font = font;
        }

        if (GetColor(key + ".foreground") is { } foreground)
        {
            control.ForeColor = foreground;
        }

        if (GetColor(key + ".background") is { } background)
        {
            control.BackColor = background;
        }

        if (control is DataGridView grid)
        {
            //	Java's table header is painted by the look-and-feel (MetalHeaderRenderer: theme control background and text);
            //	WinForms' visual-style header ignores the theme, so the header styles come from the same table.
            grid.EnableHeadersVisualStyles = false;
            if (GetColor("control") is { } headerBackground)
            {
                grid.ColumnHeadersDefaultCellStyle.BackColor = headerBackground;
                grid.RowHeadersDefaultCellStyle.BackColor = headerBackground;
            }

            if (GetColor("controlText") is { } headerForeground)
            {
                grid.ColumnHeadersDefaultCellStyle.ForeColor = headerForeground;
                grid.RowHeadersDefaultCellStyle.ForeColor = headerForeground;
            }

            //	Grid colours come from the ported renderers (VCellRenderer/VHeaderRenderer read the theme) and from the
            //	theme's Table.selectionBackground/Table.selectionForeground entries - no per-control colours here.
            if (GetColor("Table.selectionBackground") is { } selection)
            {
                grid.DefaultCellStyle.SelectionBackColor = selection;
            }

            if (GetColor("Table.selectionForeground") is { } selectionText)
            {
                grid.DefaultCellStyle.SelectionForeColor = selectionText;
            }
        }

        //	A plain DataGridView's header is painted by WinForms; Java painted it with CompiereTableHeaderUI (the Compiere
        //	background plus the 3D bevel). The ported grids (VTable/MiniTable) already paint their headers through
        //	VHeaderRenderer, so the bevel is only added for the plain grid.
        if (control is DataGridView plainGrid && plainGrid.GetType() == typeof(DataGridView)
            && plainGrid.ColumnHeadersVisible)
        {
            var headerUi = Compiere.Plaf.CompiereTableHeaderUI.CreateUI(plainGrid);
            plainGrid.Paint += (_, e) =>
            {
                if (plainGrid.ColumnHeadersVisible && plainGrid.ColumnHeadersHeight > 0)
                {
                    var previous = e.Graphics.Clip;
                    using var headerRegion = new Region(new Rectangle(0, 0, plainGrid.Width, plainGrid.ColumnHeadersHeight));
                    e.Graphics.SetClip(headerRegion, System.Drawing.Drawing2D.CombineMode.Intersect);
                    headerUi.Paint(e.Graphics, plainGrid);
                    e.Graphics.Clip = previous;
                }
            };
        }

        if (control is TabControl tabControl)
        {
            //	Java's JTabbedPane background is the theme's control colour (Metal sets it from the theme); WinForms tab
            //	pages default to white, which showed as a white block under the form.
            var tabBackground = GetColor("TabbedPane.background") ?? GetColor("control");
            if (tabBackground is { } tabPageBackground)
            {
                tabControl.BackColor = tabPageBackground;
                foreach (TabPage page in tabControl.TabPages)
                {
                    page.BackColor = tabPageBackground;
                }
            }
        }

        //	WinForms paints its scrollbars with the visual-style renderer, which ignores the theme. Java's Metal scrollbar is
        //	the classic grey 3D bar, so every scroll container switches its native ScrollBar children to the classic style
        //	when they are created (the bars appear only when the container overflows, hence the event hook).
        if (control is ScrollableControl or TabControl or DataGridView or TextBoxBase)
        {
            void StyleScrollBars(object? sender, EventArgs args) => NativeTheme.Apply(control);
            control.HandleCreated += StyleScrollBars;
            control.Layout += StyleScrollBars;
            if (control.IsHandleCreated)
            {
                StyleScrollBars(control, EventArgs.Empty);
            }
        }
    }
}
