using System.Globalization;
using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// Adempiere colour tabbed pane: every tab carries a <see cref="CompiereColor"/> background, strips its <c>&amp;</c>
/// mnemonic into an <c>ALT+key</c> accelerator and enforces a tool tip. Port of <c>org.compiere.swing.CTabbedPane</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JTabbedPane</c>; the port derives from <see cref="TabControl"/> and keeps every constructor,
/// field, constant, method and the nested <c>CTAction</c>. Java's tab indexes become <see cref="TabControl.TabPages"/>
/// indexes; the tab placement and layout policy (inherited <c>JTabbedPane</c> members) map onto
/// <see cref="TabControl.Alignment"/>/<see cref="TabControl.Multiline"/> through <see cref="SetTabPlacement"/> and
/// <see cref="SetTabLayoutPolicy"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTabbedPane</c> â†’ <see cref="TabControl"/>; <c>insertTab</c> â†’ <see cref="InsertTab"/> (a <see cref="TabPage"/>
/// inserted into <see cref="TabControl.TabPages"/>); <c>setTitleAt</c> â†’ <see cref="SetTitleAt"/>;
/// <c>getTabCount</c> â†’ <see cref="TabControl.TabPages"/><c>.Count</c>; <c>setSelectedIndex</c> â†’
/// <see cref="TabControl.SelectedIndex"/>.</item>
/// <item><c>Icon</c> â†’ <see cref="Image"/>. A <see cref="TabPage"/> shows an image only through the control's
/// <see cref="TabControl.ImageList"/>, so the pane owns a private 16Ã—16 <see cref="ImageList"/> and each tab with an icon
/// points at its image index; Java's per-tab <c>Icon</c> argument is therefore kept.</item>
/// <item><c>JTabbedPane.TOP</c>/<c>BOTTOM</c>/<c>LEFT</c>/<c>RIGHT</c> keep their numeric values in
/// <see cref="SwingConstants"/> and map to <see cref="TabAlignment"/>; WinForms requires
/// <see cref="TabControl.Multiline"/> for the side placements, so <see cref="SetTabPlacement"/> forces it.
/// <c>WRAP_TAB_LAYOUT</c>/<c>SCROLL_TAB_LAYOUT</c> map to <see cref="TabControl.Multiline"/> on/off: WinForms wraps
/// overflowing tabs over several rows, and when multiline is off it shows scroll arrows â€” the closest equivalent of
/// Java's scrolling policy (see <see cref="SetTabLayoutPolicy"/> for the side-placement exception).</item>
/// <item><c>putClientProperty</c>/<c>getClientProperty</c> â†’
/// <see cref="ClientProperties"/>; the <see cref="CompiereLookAndFeel.BACKGROUND"/> key and the
/// <c>AdempierePLAF.getFormBackground()</c> default are the same as in Java.</item>
/// <item><c>setBackground(Color)</c> â†’ the <see cref="Control.BackColor"/> override, which also stores the
/// <see cref="CompiereColor"/>. Java's <c>TabbedPaneUI</c> painted gradients/lines/textures from that property; WinForms
/// paints the flat <see cref="CompiereColor.GetFlatColor"/> only â€” the gradient rendering is a gap of the ported control
/// (no UI delegate), while the property itself round-trips unchanged.</item>
/// <item><c>repaint()</c> â†’ <see cref="Control.Invalidate()"/>; <c>System.err.println</c> â†’
/// <see cref="Console.Error"/>; <c>System.out.println("Action: " + e)</c> â†’ <c>Console.WriteLine</c>.</item>
/// <item><c>KeyStroke</c>/<c>AbstractAction</c>/<c>InputMap</c>/<c>ActionMap</c>: Java registers the nested
/// <c>CTAction</c> under <c>ACTION_SELECT</c> in the action map and binds <c>ALT+1â€¦0</c> and each tab's <c>ALT+mnemonic</c>
/// in the window-focused input map. The port keeps the same action object (<see cref="CTAction"/>) and dispatches it from
/// <see cref="ProcessCmdKey"/>, which handles the same keys. Note the two Java latent bugs the port corrects and documents:
/// (a) Swing's input-map dispatch passes a <see langword="null"/> action command to
/// <c>CTAction.actionPerformed</c> (the action sets no <c>ACTION_COMMAND_KEY</c>), so the numeric <c>ALT+key</c> bindings
/// Java registered there never selected a tab â€” the port passes the pressed character as the command, which is what
/// <c>CTAction</c> parses (the per-tab <c>ALT+mnemonic</c> selection was done by the tabbed-pane UI's own binding in Java,
/// which the port reproduces in <see cref="ProcessCmdKey"/>); (b) the numeric binding lived in the <c>else</c> branch and
/// was never registered for a text without a mnemonic, so the port resolves <c>ALT+1â€¦0</c> from the tab index for every
/// tab. <b>Gap:</b> Java's input map was window-wide; WinForms routes command keys along the focused control's parent chain,
/// so the accelerators fire while the pane or a control on one of its pages has focus, not from an unrelated control of the
/// same window.</item>
/// <item><c>JTabbedPane.setMnemonicAt(int,int)</c> (the underlined mnemonic Java renders) is ported as
/// <see cref="SetMnemonicAt(int, int)"/> storing the character in the Java field <c>m_mnemonic</c>; a WinForms tab page
/// cannot underline a character, so the mnemonic is <i>not drawn</i>, only bound to <c>ALT+key</c> â€” a documented gap of
/// the rendered mnemonic, not of the selection.</item>
/// <item><c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/> (no Java serialization in .NET).</item>
/// <item>Java's commented-out code is <b>not</b> code: the empty <c>JPanel</c> background block in <c>insertTab</c> and the
/// large commented-out mnemonic-selection heuristic at the end of <c>setMnemonicAt</c> are reproduced as comments, because
/// they never executed in Java.</item>
/// </list>
/// </remarks>
public class CTabbedPane : TabControl
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5845265820245543812L;

    /// <summary>Tab layout policy that wraps overflowing tabs (Java <c>JTabbedPane.WRAP_TAB_LAYOUT</c>, value 0).</summary>
    public const int WRAP_TAB_LAYOUT = 0;

    /// <summary>Tab layout policy that scrolls overflowing tabs (Java <c>JTabbedPane.SCROLL_TAB_LAYOUT</c>, value 1).</summary>
    public const int SCROLL_TAB_LAYOUT = 1;

    /// <summary>Select action text (Java <c>ACTION_SELECT</c>).</summary>
    private const string ACTION_SELECT = "CAS";

    /// <summary>Select action (Java <c>s_action</c>).</summary>
    private static readonly CTAction s_action = new(ACTION_SELECT);

    /// <summary>Used mnemonics (Java <c>m_mnemonic</c>), padded with <c>'\0'</c> up to the highest tab index.</summary>
    private readonly List<char> m_mnemonic = new(10);

    /// <summary>The images shown on the tabs (the port counterpart of Java's per-tab <c>Icon</c>).</summary>
    private readonly ImageList m_tabImages = new()
    {
        ImageSize = new Size(16, 16),
        ColorDepth = System.Windows.Forms.ColorDepth.Depth32Bit,
    };

    /// <summary>The tab placement (Java <c>JTabbedPane.getTabPlacement</c>).</summary>
    private int m_tabPlacement = SwingConstants.TOP;

    /// <summary>The tab layout policy (Java <c>JTabbedPane.getTabLayoutPolicy</c>).</summary>
    private int m_tabLayoutPolicy = WRAP_TAB_LAYOUT;

    /// <summary>
    /// Creates an empty tabbed pane with the default tab placement (<see cref="SwingConstants.TOP"/>) and the default tab
    /// layout policy (<see cref="WRAP_TAB_LAYOUT"/>) (Java <c>CTabbedPane()</c>).
    /// </summary>
    public CTabbedPane()
    {
        Init();
    }

    /// <summary>
    /// Creates an empty tabbed pane with the given tab placement and the default layout policy (Java
    /// <c>CTabbedPane(int tabPlacement)</c>, i.e. <c>JTabbedPane(tabPlacement)</c>).
    /// </summary>
    /// <param name="tabPlacement">the placement of the tabs relative to the content:
    /// <see cref="SwingConstants.TOP"/>, <see cref="SwingConstants.BOTTOM"/>, <see cref="SwingConstants.LEFT"/> or
    /// <see cref="SwingConstants.RIGHT"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">when <paramref name="tabPlacement"/> is not one of the four values
    /// (Java throws <c>IllegalArgumentException</c>).</exception>
    public CTabbedPane(int tabPlacement)
    {
        Init();
        SetTabPlacement(tabPlacement);
    }

    /// <summary>
    /// Creates an empty tabbed pane with the given tab placement and layout policy (Java
    /// <c>CTabbedPane(int tabPlacement, int tabLayoutPolicy)</c>).
    /// </summary>
    /// <param name="tabPlacement">the placement of the tabs relative to the content.</param>
    /// <param name="tabLayoutPolicy"><see cref="WRAP_TAB_LAYOUT"/> or <see cref="SCROLL_TAB_LAYOUT"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">when the placement or the policy is not a supported value (Java throws
    /// <c>IllegalArgumentException</c>).</exception>
    public CTabbedPane(int tabPlacement, int tabLayoutPolicy)
    {
        Init();
        SetTabPlacement(tabPlacement);
        SetTabLayoutPolicy(tabLayoutPolicy);
    }

    /// <summary>
    /// Creates an empty tabbed pane with the default placement and layout policy and the given background colour (Java
    /// <c>CTabbedPane(CompiereColor)</c>).
    /// </summary>
    /// <param name="bg">the background colour, or <see langword="null"/> to restore the standard one.</param>
    public CTabbedPane(CompiereColor? bg)
    {
        Init();
        SetBackgroundColor(bg);
    }

    /// <summary>
    /// Common initialisation (Java <c>init</c>, whose body is empty). The port uses it to install the image list that carries
    /// the tab icons, which a Swing tab gets per tab but a <see cref="TabPage"/> gets through the control's
    /// <see cref="TabControl.ImageList"/>, and to apply Java's default layout policy (<c>WRAP_TAB_LAYOUT</c>, i.e. the
    /// multi-row layout).
    /// </summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        this.ImageList = m_tabImages;
        Multiline = m_tabLayoutPolicy == WRAP_TAB_LAYOUT;

        //	Java's JTabbedPane is painted by CompiereTabbedPaneUI. WinForms' TabControl paints its own tabs, so the pane is
        //	owner-drawn and each tab header goes through the shared CompiereWidgetPainter.PaintTabItem (the same Java paintTab
        //	sequence the Avalonia tab strip uses), which keeps both clients visually identical.
        //	User choice: the strip is drawn by WinForms itself (DrawMode.Normal) -- Windows centres the tab caption in the tab, which
        //	is what makes the tab names line up reliably. The ported AdempiereTabbedPaneUI painting stays available for the pages
        //	(the tab strip look is therefore the native one, a documented deviation).
        DrawMode = TabDrawMode.Normal;
    }

    /// <summary>The shared tab-strip state (the same type the Avalonia tab strip uses).</summary>
    private readonly Compiere.Widgets.CTabStripState m_tabState = new();

    /// <summary>Copies the pane state into the shared tab-strip state before a tab is painted.</summary>
    private void SyncTabState()
    {
        if (m_tabState.Titles.Count != TabPages.Count)
        {
            m_tabState.Titles.Clear();
            foreach (TabPage page in TabPages)
            {
                m_tabState.Titles.Add(page.Text);
            }
        }

        m_tabState.SelectedIndex = SelectedIndex;
        m_tabState.Font = WinFormsPainter.FromFont(Font);
    }

    /// <summary>The tab placement, as one of the <see cref="SwingConstants"/> side values (Java <c>getTabPlacement</c>).</summary>
    /// <returns>the placement.</returns>
    public int GetTabPlacement() => m_tabPlacement;

    /// <summary>
    /// Sets the tab placement (Java <c>JTabbedPane.setTabPlacement</c>): maps the <see cref="SwingConstants"/> side value to
    /// <see cref="TabAlignment"/>. WinForms can only place the tabs on the left/right when
    /// <see cref="TabControl.Multiline"/> is on, so the side placements force it.
    /// </summary>
    /// <param name="tabPlacement">the placement.</param>
    /// <exception cref="ArgumentOutOfRangeException">when <paramref name="tabPlacement"/> is not
    /// <see cref="SwingConstants.TOP"/>, <see cref="SwingConstants.BOTTOM"/>, <see cref="SwingConstants.LEFT"/> or
    /// <see cref="SwingConstants.RIGHT"/>.</exception>
    public void SetTabPlacement(int tabPlacement)
    {
        switch (tabPlacement)
        {
            case SwingConstants.TOP:
                Alignment = TabAlignment.Top;
                break;
            case SwingConstants.BOTTOM:
                Alignment = TabAlignment.Bottom;
                break;
            case SwingConstants.LEFT:
                Multiline = true;
                Alignment = TabAlignment.Left;
                break;
            case SwingConstants.RIGHT:
                Multiline = true;
                Alignment = TabAlignment.Right;
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(tabPlacement), tabPlacement, "Tab placement must be TOP, BOTTOM, LEFT or RIGHT");
        }

        m_tabPlacement = tabPlacement;
    }

    /// <summary>The tab layout policy (Java <c>getTabLayoutPolicy</c>).</summary>
    /// <returns><see cref="WRAP_TAB_LAYOUT"/> or <see cref="SCROLL_TAB_LAYOUT"/>.</returns>
    public int GetTabLayoutPolicy() => m_tabLayoutPolicy;

    /// <summary>
    /// Sets the tab layout policy (Java <c>JTabbedPane.setTabLayoutPolicy</c>): <see cref="WRAP_TAB_LAYOUT"/> turns the
    /// multi-row layout on, <see cref="SCROLL_TAB_LAYOUT"/> turns it off so WinForms shows scroll arrows instead. The
    /// side placements need the multi-row layout, so the policy cannot turn it off there; the setting is still recorded.
    /// </summary>
    /// <param name="tabLayoutPolicy">the policy.</param>
    /// <exception cref="ArgumentOutOfRangeException">when <paramref name="tabLayoutPolicy"/> is neither
    /// <see cref="WRAP_TAB_LAYOUT"/> nor <see cref="SCROLL_TAB_LAYOUT"/> (Java throws <c>IllegalArgumentException</c>).</exception>
    public void SetTabLayoutPolicy(int tabLayoutPolicy)
    {
        switch (tabLayoutPolicy)
        {
            case WRAP_TAB_LAYOUT:
                Multiline = true;
                break;
            case SCROLL_TAB_LAYOUT:
                //	WinForms needs the multi-row layout for the left/right placements, so it stays on there.
                if (Alignment is not (TabAlignment.Left or TabAlignment.Right))
                {
                    Multiline = false;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(tabLayoutPolicy), tabLayoutPolicy,
                    "Tab layout policy must be WRAP_TAB_LAYOUT or SCROLL_TAB_LAYOUT");
        }

        m_tabLayoutPolicy = tabLayoutPolicy;
    }

    /// <summary>
    /// The background colour; setting it also stores the <see cref="CompiereColor"/> background, like Java's
    /// <c>setBackground(Color)</c> (the Java comment "ignored by UI" applies to the Swing UI delegate, which the port does
    /// not have).
    /// </summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            if (value.Equals(base.BackColor))
            {
                return;
            }

            base.BackColor = value;
            SetBackgroundColor(new CompiereColor(value));
        }
    }

    /// <summary>Sets the standard background (Java <c>setBackgroundColor()</c>).</summary>
    public void SetBackgroundColor() => SetBackgroundColor(null);

    /// <summary>
    /// Sets the <see cref="CompiereColor"/> background; <see langword="null"/> restores the standard one (Java
    /// <c>setBackgroundColor(CompiereColor)</c>).
    /// </summary>
    /// <param name="bg">the background, or <see langword="null"/>.</param>
    public void SetBackgroundColor(CompiereColor? bg)
    {
        bg ??= new CompiereColor(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground());
        ClientProperties.Put(this, CompiereLookAndFeel.BACKGROUND, bg);
        base.BackColor = bg.GetFlatColor();

        //	Java: repaint().
        Invalidate();
    }

    /// <summary>
    /// The <see cref="CompiereColor"/> background, or <see langword="null"/> (Java <c>getBackgroundColor</c>).
    /// </summary>
    /// <returns>the background.</returns>
    public CompiereColor? GetBackgroundColor()
    {
        try
        {
            return ClientProperties.Get<CompiereColor>(this, CompiereLookAndFeel.BACKGROUND);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("CTabbedPane - ClientProperty: " + exception.Message);
        }

        return null;
    }

    /// <summary>
    /// Inserts a tab (Java <c>insertTab</c>). The title's <c>&amp;</c> mnemonic is stripped unless the text is HTML, an
    /// empty tool tip falls back to the title, and the first tab registers the select action (Java
    /// <c>getActionMap().put(ACTION_SELECT, s_action)</c>). Java's <c>JPanel</c> background block is commented out there, so
    /// the port keeps it as a comment. If the text carries no mnemonic, Java then tries to set the numeric accelerator
    /// directly; the port reproduces that call (which returns <see langword="false"/>, because a bare digit has no
    /// <c>&amp;</c>), while the numeric keys themselves are resolved from the tab index by <see cref="ProcessCmdKey"/>.
    /// </summary>
    /// <param name="text">the title with the optional mnemonic to be displayed in this tab.</param>
    /// <param name="icon">the icon to be displayed in this tab.</param>
    /// <param name="component">the component to be displayed when this tab is clicked.</param>
    /// <param name="tip">the tool tip to be displayed for this tab.</param>
    /// <param name="index">the position to insert this new tab.</param>
    public void InsertTab(string text, Image? icon, Control? component, string? tip, int index)
    {
        //	Java titles may be HTML (`<html>Business<br>Partner</html>`), which Swing renders and WinForms would show literally.
        var title = HtmlText.ToPlainText(text);
        if (!text.StartsWith("<html>", StringComparison.OrdinalIgnoreCase))
        {
            var pos = title.IndexOf('&');
            if (pos != -1)
            {
                title = title.Remove(pos, 1);
            }
        }

        //	Enforce the tool tip.
        if (string.IsNullOrEmpty(tip))
        {
            tip = title;
        }

        var page = new TabPage(title) { ToolTipText = tip };
        UIManager.ApplyControlDefaults(page);
        if (icon is not null)
        {
            m_tabImages.Images.Add(icon);
            page.ImageIndex = m_tabImages.Images.Count - 1;
        }

        TabPages.Insert(index, page);

        if (component is not null)
        {
            //	Java's tabbed pane lays the component out to fill the content area; WinForms expresses that as Dock.Fill.
            component.Dock = DockStyle.Fill;
            page.Controls.Add(component);
        }

        //	Set component background: Java tests `component instanceof JPanel` and checks its BACKGROUND client property,
        //	but the whole body is commented out (AdempiereColor.setBackground/setOpaque), so nothing happens there.
        //	Java sets the first tab's select action here; the port's ProcessCmdKey dispatches the same action for every tab.

        if (!SetMnemonicAt(index, text))
        {
            //	Only one mnemonic: set the numeric accelerator directly, as Java does.
            if (index < 9)
            {
                SetMnemonicAt(index, (1 + index).ToString(CultureInfo.InvariantCulture));
            }
            else if (index == 9)
            {
                SetMnemonicAt(index, "0");
            }
        }

        //	Java's else branch registers ALT+1..0 in the window input map; ProcessCmdKey maps those keys for every tab, so
        //	no registration is needed here.
    }

    /// <summary>
    /// Sets the title of a tab (Java <c>setTitleAt</c>): the <c>&amp;</c> mnemonic is stripped unless the text is HTML. Java
    /// does not update the mnemonic here (its <c>setMnemonicAt</c> call is commented out), and the port keeps that.
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <param name="text">the title with the optional mnemonic.</param>
    public void SetTitleAt(int index, string text)
    {
        //	Java may set an HTML title here too (the APanel renames the tabs after a query); render it as plain text.
        var title = HtmlText.ToPlainText(text);
        if (!text.StartsWith("<html>", StringComparison.OrdinalIgnoreCase))
        {
            var pos = title.IndexOf('&');

            //	We have a mnemonic - it creates ALT+char.
            if (pos != -1)
            {
                title = title.Remove(pos, 1);
            }
        }

        TabPages[index].Text = title;
    }

    /// <summary>
    /// Sets the mnemonic for a tab from its title text (Java <c>setMnemonicAt(int, String)</c>). The old mnemonic binding of
    /// the index is removed first; a text with <c>&amp;x</c> (and not HTML) binds <c>x</c>, upper-cased, unless it is a
    /// space. Java's inherited <c>setMnemonicAt(int, int)</c> is called to register it.
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <param name="text">the text.</param>
    /// <returns><see langword="true"/> when a mnemonic was set.</returns>
    public bool SetMnemonicAt(int index, string text)
    {
        if (index < 0)
        {
            //	Java would throw IndexOutOfBoundsException here.
            return false;
        }

        //	Remove the old binding.
        while (m_mnemonic.Count < index + 1)
        {
            m_mnemonic.Add('\0');
        }

        var keyCode = m_mnemonic[index];
        if (keyCode != '\0')
        {
            RemoveMnemonicKey(keyCode);
        }

        m_mnemonic[index] = '\0';

        if (!text.StartsWith("<html>", StringComparison.Ordinal))
        {
            var pos = text.IndexOf('&');

            //	Java's guard `text.length() > pos` is always true, so a trailing '&' threw StringIndexOutOfBoundsException;
            //	the port guards the character that is actually read.
            if (pos != -1 && text.Length > pos + 1)
            {
                //	Java upper-cases the whole text and reads charAt(pos+1); upper-casing the character keeps the index.
                keyCode = char.ToUpperInvariant(text[pos + 1]);
                if (keyCode != ' ')
                {
                    SetMnemonicAt(index, keyCode);
                    m_mnemonic[index] = keyCode;
                    return true;
                }
            }
        }

        //	Java continues with a commented-out heuristic that never ran (first character, first free character of a word,
        //	any free character). It is not carried over as code.

        return false;
    }

    /// <summary>
    /// Sets the mnemonic key code for a tab index (Java <c>JTabbedPane.setMnemonicAt(int, int)</c>, which <see cref="CTabbedPane"/>
    /// inherits and calls from <see cref="SetMnemonicAt(int, string)"/>). A WinForms tab page cannot underline the character,
    /// so the port records it for the <c>ALT+key</c> handling of <see cref="ProcessCmdKey"/> instead of rendering it.
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <param name="keyCode">the key code (the mnemonic character).</param>
    public void SetMnemonicAt(int index, int keyCode)
    {
        if (index < 0)
        {
            return;
        }

        while (m_mnemonic.Count < index + 1)
        {
            m_mnemonic.Add('\0');
        }

        m_mnemonic[index] = (char)keyCode;
    }

    /// <summary>
    /// The mnemonic key code of a tab (Java <c>JTabbedPane.getMnemonicAt(int)</c>): 0 when no mnemonic is set.
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <returns>the key code, or 0.</returns>
    public int GetMnemonicAt(int index) => index >= 0 && index < m_mnemonic.Count ? m_mnemonic[index] : 0;

    /// <summary>
    /// Removes an <c>ALT+key</c> binding for a character (Java's input-map remove of
    /// <c>KeyStroke.getKeyStroke(keyCode, ALT_MASK)</c>): every index bound to that character is released, which is what
    /// removing the key stroke did.
    /// </summary>
    /// <param name="keyCode">the character.</param>
    private void RemoveMnemonicKey(char keyCode)
    {
        if (keyCode == '\0')
        {
            return;
        }

        for (var i = 0; i < m_mnemonic.Count; i++)
        {
            if (m_mnemonic[i] == keyCode)
            {
                m_mnemonic[i] = '\0';
            }
        }
    }

    /// <summary>
    /// Dispatches the select action for command keys (the port counterpart of the Swing
    /// <c>ActionMap</c>/<c>InputMap</c> entries): <c>ALT+1â€¦9</c>/<c>ALT+0</c> select tabs 1â€¦10 and <c>ALT+letter</c> selects the
    /// tab whose mnemonic it is. Everything else goes to the base control.
    /// </summary>
    /// <param name="msg">the Windows message (passed through).</param>
    /// <param name="keyData">the key and modifiers.</param>
    /// <returns><see langword="true"/> when the key selected a tab.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & Keys.Alt) == Keys.Alt)
        {
            var key = keyData & Keys.KeyCode;

            var keyCode = (int)key;

            //	ALT+1..9 and ALT+0 (Java's additional numeric accelerators).
            if (keyCode >= (int)Keys.D1 && keyCode <= (int)Keys.D9)
            {
                var digit = (char)('1' + (keyCode - (int)Keys.D1));
                return s_action.ActionPerformed(this, digit.ToString());
            }

            if (key == Keys.D0)
            {
                return s_action.ActionPerformed(this, "0");
            }

            //	ALT+mnemonic (Java's setMnemonicAt input map).
            if (keyCode >= (int)Keys.A && keyCode <= (int)Keys.Z)
            {
                var mnemonic = (char)('A' + (keyCode - (int)Keys.A));
                var index = m_mnemonic.IndexOf(mnemonic);
                if (index >= 0 && index < TabPages.Count)
                {
                    SelectedIndex = index;
                    return true;
                }
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    /// String representation (Java <c>toString</c>): the class name, the base control's text and the
    /// <see cref="CompiereColor"/> background.
    /// </summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("CTabbedPane [");
        sb.Append(base.ToString());
        var bg = GetBackgroundColor();
        if (bg is not null)
        {
            sb.Append(bg);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Select action (Java nested class <c>CTAction</c>, an <c>AbstractAction</c>): selects the tab whose number the action
    /// command spells (a single character, <c>'1'</c>â€¦<c>'9'</c>/<c>'0'</c>). Port of the private nested class.
    /// </summary>
    private sealed class CTAction
    {
        /// <summary>Creates the action with its name (Java <c>CTAction(String)</c>, i.e. <c>AbstractAction(actionName)</c>).</summary>
        /// <param name="actionName">the action name.</param>
        public CTAction(string actionName)
        {
            ActionName = actionName;
            ActionCommand = actionName;
        }

        /// <summary>The action name (Java <c>getValue(NAME)</c>).</summary>
        public string ActionName { get; }

        /// <summary>The action command (the port counterpart of <c>Action.ACTION_COMMAND_KEY</c>; set to the action name, as
        /// <see cref="CDialog.DialogAction"/> does, because Java's input map supplied the command at dispatch time).</summary>
        public string ActionCommand { get; }

        /// <summary>
        /// Performs the action (Java <c>actionPerformed(ActionEvent)</c>): the source must be a <see cref="CTabbedPane"/>
        /// and the command a single character; the character minus <c>'1'</c> is the tab index to select, and an index out of
        /// range is reported on the console as in Java.
        /// </summary>
        /// <param name="pane">the source pane (Java <c>e.getSource()</c>), or <see langword="null"/>.</param>
        /// <param name="actionCommand">the action command (Java <c>e.getActionCommand()</c>), or <see langword="null"/>.</param>
        /// <returns><see langword="true"/> when a tab was selected (the port reports the outcome to <see cref="ProcessCmdKey"/>,
        /// which Java's void <c>actionPerformed</c> could not).</returns>
        public bool ActionPerformed(CTabbedPane? pane, string? actionCommand)
        {
            if (!string.Equals(ActionName, ACTION_SELECT, StringComparison.Ordinal) || pane is null)
            {
                return false;
            }

            if (actionCommand is null || actionCommand.Length != 1)
            {
                return false;
            }

            var index = actionCommand[0] - '1';
            if (index > -1 && index < pane.TabPages.Count)
            {
                pane.SelectedIndex = index;
                return true;
            }

            //	Java: System.out.println("Action: " + e).
            Console.WriteLine("Action: " + actionCommand + " on " + pane.GetType().Name);
            return false;
        }
    }
}