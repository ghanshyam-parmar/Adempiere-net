using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application action: an action command that creates a button and a menu item and delegates execution to an attached
/// listener, with the display text translated and its <c>&amp;</c> mnemonic extracted. Port of
/// <c>org.compiere.apps.AppsAction</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractAction</c> and relies on the Swing <c>Action</c> value map plus input/action maps.
/// WinForms has neither, so the port keeps the same state and accessors (<see cref="GetName"/>, <see cref="GetButton"/>,
/// <see cref="GetMenuItem"/>, <see cref="SetDelegate"/>, <see cref="SetPressed"/>, <see cref="IsPressed"/>,
/// <see cref="GetMnemonic"/>, <see cref="Dispose"/>) on a plain class.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Icon</c> â†’ <see cref="Image"/>; the Java GIF lookups (<c>Env.getImageIcon2("Ok16")</c>, â€¦) become the client's
/// Font Awesome glyphs (see <see cref="AIcon"/>), resolved by action name. Actions without a glyph get
/// <see langword="null"/> â€” the same outcome as a missing image file in Java â€” and the button shows its text.</item>
/// <item><c>KeyStroke accelerator</c> â†’ <see cref="Keys"/> plus a modifier flag; it is applied to the button's
/// <see cref="ToolStripMenuItem.ShortcutKeys"/> when a menu item exists, or kept for the caller to install.</item>
/// <item><c>ActionListener</c> â†’ <see cref="ActionListenerHandler"/>, called with the action command on click.</item>
/// <item><c>putValue(MNEMONIC_KEY)</c> â†’ the stored <see cref="GetMnemonic"/> character.</item>
/// </list>
/// </remarks>
public sealed class AppsAction
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8522301377339185496L;

    /// <summary>Button size (Java <c>BUTTON_SIZE</c> = new Dimension(28,28); user request: 32x32 with the 16 px glyphs).</summary>
    public static readonly Size BUTTON_SIZE = new(32, 32);

    /// <summary>Button insets (Java <c>BUTTON_INSETS</c>).</summary>
    public static readonly Padding BUTTON_INSETS = Padding.Empty;

    /// <summary>
    /// Receives an action (Java <c>ActionListener.actionPerformed</c>). The action command identifies the pressed control.
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised it.</param>
    public delegate void ActionListenerHandler(string actionCommand, Control? source);

    private readonly string m_action;
    private readonly Keys m_accelerator;
    private readonly bool m_hasAccelerator;
    private readonly bool m_toggle;
    private Image? m_smallPressed;
    private bool m_pressed;
    private char? m_mnemonic;

    private Control? m_button;
    private ToolStripItem? m_menu;

    /// <summary>Creates a toggle action (Java <c>AppsAction(String, KeyStroke, boolean)</c>).</summary>
    /// <param name="action">the base action command.</param>
    /// <param name="accelerator">the accelerator, or <see langword="null"/>.</param>
    /// <param name="toggle">whether the action keeps a pressed state.</param>
    public AppsAction(string action, Keys? accelerator, bool toggle)
        : this(action, accelerator, null, toggle)
    {
    }

    /// <summary>Creates an action (Java <c>AppsAction(String, KeyStroke, String)</c>).</summary>
    /// <param name="action">the base action command.</param>
    /// <param name="accelerator">the accelerator, or <see langword="null"/>.</param>
    /// <param name="text">the display text, or <see langword="null"/> to translate the action.</param>
    public AppsAction(string action, Keys? accelerator, string? text)
        : this(action, accelerator, text, false)
    {
    }

    /// <summary>Creates an action (Java <c>AppsAction(String, KeyStroke, String, boolean)</c>).</summary>
    /// <param name="action">the base action command.</param>
    /// <param name="accelerator">the accelerator, or <see langword="null"/>.</param>
    /// <param name="toolTipText">the display text, or <see langword="null"/> to translate the action.</param>
    /// <param name="toggle">whether the action keeps a pressed state.</param>
    public AppsAction(string action, Keys? accelerator, string? toolTipText, bool toggle)
    {
        ArgumentNullException.ThrowIfNull(action);

        m_action = action;
        m_toggle = toggle;
        //	Java's AppsAction(String, KeyStroke, String text) uses that text as the button label (ConfirmPanel's
        //	createOKButton(withText) relies on it); only a null/empty text means "icon only".
        m_explicitText = string.IsNullOrEmpty(toolTipText) ? null : toolTipText;
        if (accelerator is not null)
        {
            m_accelerator = accelerator.Value;
            m_hasAccelerator = true;
        }

        //	Data: translate the text and extract the mnemonic.
        toolTipText ??= Msg.GetMsg(Env.GetCtx(), action);
        var position = toolTipText.IndexOf('&', StringComparison.Ordinal);
        if (position != -1 && toolTipText.Length > position + 1)
        {
            var ch = char.ToUpperInvariant(toolTipText[position + 1]);
            if (ch != ' ')
            {
                toolTipText = toolTipText.Remove(position, 1);
                m_mnemonic = ch;
            }
        }

        DisplayText = toolTipText;
        ToolTipText = toolTipText;

        var small = GetIcon(action, true);
        var large = GetIcon(action, false);
        Image? largePressed = null;

        //	Toggle icons have the pressed name with X.
        if (m_toggle)
        {
            m_smallPressed = GetIcon(action + "X", true) ?? small;
            largePressed = GetIcon(action + "X", false) ?? large;
        }

        //	Create the button.
        if (toggle)
        {
            var toggleButton = new CToggleButton { SelectedImage = largePressed };
            m_button = toggleButton;
        }
        else
        {
            m_button = new CButton();
        }

        m_button.Name = action;
        //	Correcting action items.
        //
        //	Java's JToggleButton and JButton are both AbstractButtons, so `getButton()` configured both the same way (icon only,
        //	fixed size, tooltip). The port's CToggleButton is a CheckBox with Appearance.Button (see its remarks), which does not
        //	derive from WinForms' Button: the previous code only handled Button, so every toggle action (Find, Attachment, Chat,
        //	Multi, History) kept its default AutoSize and no image and showed up as an empty 104x24 box in the toolbar.
        if (m_button is Button button)
        {
            if (m_explicitText is { } label)
            {
                //	A requested label: icon plus text, sized to the content (a fixed button cannot show a word).
                button.Image = large;
                button.Text = label;
                button.AutoSize = true;
                button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                button.TextImageRelation = TextImageRelation.ImageBeforeText;
            }
            else
            {
                //	Icon-only buttons size to their content (Java's JButton in a JToolBar), so the 24 px glyph sets the button size;
                //	Java: m_button.setSize(BUTTON_SIZE) — a fixed-size button; the ported CButton clamps its preferred size to
                //	Minimum/MaximumSize (see CButton.GetPreferredSize), so the ToolStripControlHost keeps the 36x32 size.
                button.AutoSize = false;
                button.MinimumSize = BUTTON_SIZE;
                button.MaximumSize = BUTTON_SIZE;
                button.Size = BUTTON_SIZE;

                if (large is not null)
                {
                    button.Image = large;
                    button.Text = string.Empty;
                }
                else
                {
                    button.Text = toolTipText;
                }

            }

            button.Padding = BUTTON_INSETS;
        }
        else if (m_button is CheckBox toggleCheckBox)
        {
            toggleCheckBox.Padding = BUTTON_INSETS;
            toggleCheckBox.TextAlign = ContentAlignment.MiddleCenter;
            if (m_explicitText is { } toggleLabel)
            {
                toggleCheckBox.AutoSize = true;
                toggleCheckBox.Image = large;
                toggleCheckBox.Text = toggleLabel;
                toggleCheckBox.TextImageRelation = TextImageRelation.ImageBeforeText;
            }
            else
            {
                toggleCheckBox.AutoSize = false;
                toggleCheckBox.MinimumSize = BUTTON_SIZE;
                toggleCheckBox.MaximumSize = BUTTON_SIZE;
                toggleCheckBox.Size = BUTTON_SIZE;
                if (large is not null)
                {
                    toggleCheckBox.Image = large;
                    toggleCheckBox.Text = string.Empty;
                    toggleCheckBox.TextImageRelation = TextImageRelation.ImageAboveText;
                }
                else
                {
                    toggleCheckBox.Text = toolTipText;
                }
            }
        }

        //	Java's Action.SHORT_DESCRIPTION is what the Swing button shows as its tooltip; with an icon-only button the tooltip is
        //	the only way to identify the action, so every button gets one.
        ButtonToolTip.SetToolTip(m_button, ToolTipText);
        m_button.AccessibleName = ToolTipText;

        m_button.Click += (_, _) => Perform();
    }

    /// <summary>The explicit button label passed to the constructor (Java <c>AppsAction(action, keyStroke, text)</c>).</summary>
    private readonly string? m_explicitText;

    /// <summary>Shared tooltip provider for the action buttons (Java: the Swing action's short description).</summary>
    private static readonly ToolTip ButtonToolTip = new() { AutoPopDelay = 8000, InitialDelay = 400, ReshowDelay = 200 };

    /// <summary>The action command (Java <c>m_action</c>).</summary>
    public string ActionCommand => m_action;

    /// <summary>The display text with the mnemonic removed (Java <c>Action.NAME</c>).</summary>
    public string DisplayText { get; }

    /// <summary>The tooltip text with the mnemonic removed (Java <c>Action.SHORT_DESCRIPTION</c>).</summary>
    public string ToolTipText { get; }

    /// <summary>Whether the action is a toggle (Java <c>m_toggle</c>).</summary>
    public bool IsToggle => m_toggle;

    /// <summary>The accelerator key, if any (Java <c>Action.ACCELERATOR_KEY</c>).</summary>
    public Keys? Accelerator => m_hasAccelerator ? m_accelerator : null;

    /// <summary>The delegate receiving the action (Java <c>m_delegate</c>).</summary>
    public ActionListenerHandler? Delegate { get; private set; }

    /// <summary>The name/action command (Java <c>getName</c>).</summary>
    /// <returns>the action command.</returns>
    public string GetName() => m_action;

    /// <summary>The button created for this action (Java <c>getButton</c>).</summary>
    /// <returns>the button, or <see langword="null"/> after <see cref="Dispose"/>.</returns>
    public Control? GetButton() => m_button;

    /// <summary>The menu item created for this action (Java <c>getMenuItem</c>).</summary>
    /// <returns>the menu item, or <see langword="null"/> after <see cref="Dispose"/>.</returns>
    public ToolStripItem? GetMenuItem()
    {
        if (m_menu is null)
        {
            if (m_toggle)
            {
                var checkItem = new CCheckBoxMenuItem();
                if (m_smallPressed is not null)
                {
                    checkItem.Image = m_smallPressed;
                }

                m_menu = checkItem;
            }
            else
            {
                m_menu = new CMenuItem();
            }

            m_menu.Name = m_action;
            //	Menu items carry the 16 px glyph (Java's en getImageIcon2(name + "16")); a 24 px image in a menu strip is drawn
            //	oversized.
            m_menu.Image = GetIcon(m_action, false);
            m_menu.Text = DisplayText;
            if (m_hasAccelerator && m_menu is ToolStripMenuItem menuItem)
            {
                try
                {
                    menuItem.ShortcutKeys = m_accelerator;
                }
                catch (System.ComponentModel.InvalidEnumArgumentException)
                {
                    //	Java's KeyStroke accepts keys WinForms refuses as a menu shortcut (PrintScreen = 44, for example) and
                    //	throws InvalidEnumArgumentException. The key stays handled by the panel's ProcessCmdKey; only the
                    //	shortcut text is shown next to the item (same fallback AEnv.AddMenuItem documents).
                    menuItem.ShortcutKeyDisplayString = m_accelerator.ToString();
                }
            }

            var item = m_menu;
            item.Click += (_, _) => Perform();
        }

        return m_menu;
    }

    /// <summary>Sets the delegate receiving the action (Java <c>setDelegate</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void SetDelegate(ActionListenerHandler? listener) => Delegate = listener;

    /// <summary>Sets the pressed state of a toggle action (Java <c>setPressed</c>).</summary>
    /// <param name="pressed">the state.</param>
    public void SetPressed(bool pressed)
    {
        if (!m_toggle)
        {
            return;
        }

        m_pressed = pressed;

        //	Set button.
        if (m_button is CheckBox toggleButton)
        {
            toggleButton.Checked = pressed;
        }

        //	Set menu.
        if (m_menu is CCheckBoxMenuItem checkItem)
        {
            checkItem.Checked = pressed;
        }
    }

    /// <summary>Whether the toggle action is pressed (Java <c>isPressed</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsPressed() => m_pressed;

    /// <summary>The mnemonic character, or <see langword="null"/> (Java <c>getMnemonic</c>).</summary>
    /// <returns>the character.</returns>
    public char? GetMnemonic() => m_mnemonic;

    /// <summary>Performs the action: toggles and notifies the delegate (Java <c>actionPerformed</c>).</summary>
    public void Perform()
    {
        //	Toggle items.
        if (m_toggle)
        {
            SetPressed(!m_pressed);
        }

        //	Inform.
        Delegate?.Invoke(m_action, m_button);
    }

    /// <summary>Releases the created controls (Java <c>dispose</c>).</summary>
    public void Dispose()
    {
        m_button = null;
        m_menu = null;
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("AppsAction[");
        sb.Append(m_action);
        if (m_hasAccelerator)
        {
            sb.Append(",Accelerator=").Append(m_accelerator);
        }

        if (m_mnemonic is not null)
        {
            sb.Append(",MnemonicKey=").Append(m_mnemonic);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Resolves the icon for an action name (Java <c>getIcon</c>/<c>Env.getImageIcon2(name + "16"|"24")</c>). The port maps
    /// the action names it knows to Font Awesome glyphs; unknown names return <see langword="null"/>, exactly as a missing
    /// Java image resource did.
    /// </summary>
    /// <param name="name">the action name.</param>
    /// <param name="small">whether a 16 px icon is wanted.</param>
    /// <returns>the icon, or <see langword="null"/> when the icon font is unavailable.</returns>
    /// <remarks>
    /// <para>Java resolved the GIF (<c>Env.getImageIcon2(name + "16"/"24")</c>) that shipped with the client, so <b>every</b>
    /// standard action had an icon; the port maps each action name to its Font Awesome equivalent. The names are the
    /// <c>AppsAction</c>/<c>ConfirmPanel</c>/<c>APanel</c> action commands (<c>New</c>, <c>Save</c>, <c>Delete</c>, â€¦), including the
    /// record-navigation and dialog ones.</para>
    /// <para>An unknown action falls back to <see cref="AIcon.Info"/> instead of returning <see langword="null"/>: a 28Ã—28 toolbar
    /// button that shows its <i>text</i> is unreadable (Java's buttons are icon-only with a tooltip), so a neutral glyph plus the
    /// tooltip is the faithful rendering. <see langword="null"/> is returned only when the icon font itself is unavailable, in
    /// which case the button falls back to text and the tooltip stays visible.</para>
    /// </remarks>
    private static Image? GetIcon(string name, bool small)
    {
        return AIcon.GetIcon(Glyph(name), small ? AIcon.SmallIconSize : AIcon.LargeIconSize);
    }

    /// <summary>The glyph an action maps to (Java icon name → Font Awesome glyph).</summary>
    /// <param name="name">the action name.</param>
    /// <returns>the glyph.</returns>
    private static char Glyph(string name) => name switch
    {
        "Ok" or "Confirm" => AIcon.Ok,
        "Cancel" or "End" => AIcon.Cancel,
        "Refresh" or "ReQuery" or "RefreshData" => AIcon.Refresh,
        "New" or "NewRecord" => AIcon.New,
        "Delete" or "DeleteRecord" or "DeleteSelection" => AIcon.Delete,
        "Save" or "SaveChanges" => AIcon.Save,
        "Ignore" or "Undo" or "UndoChanges" => AIcon.Ignore,
        "Copy" or "CopyRecord" => AIcon.Copy,
        "Help" => AIcon.Help,
        "Zoom" or "Query" or "Find" => AIcon.Query,
        "Process" or "Run" => AIcon.Process,
        "Print" => AIcon.Print,
        "PrintPreview" => AIcon.Preview,
        "ScreenShot" or "PrintScreen" => AIcon.Camera,
        "Export" => AIcon.Export,
        "History" => AIcon.History,
        "Workflow" or "WorkFlow" => AIcon.Workflow,
        "ZoomAcross" => AIcon.ZoomAcross,
        "Parent" => AIcon.Parent,
        "Detail" => AIcon.Detail,
        "Request" or "Requests" => AIcon.Request,
        "Archive" => AIcon.Archive,
        "Attachment" => AIcon.Attachment,
        "Chat" => AIcon.Chat,
        "WinSize" or "WindowSize" => AIcon.WindowSize,
        "Lock" => AIcon.Lock,
        "Logout" => AIcon.Logout,
        "Exit" => AIcon.Exit,
        "Home" => AIcon.Home,
        "Preference" or "Setup" => AIcon.Preference,
        "Translate" => AIcon.Translate,
        "Customize" => AIcon.Customize,
        "Multi" or "MultiSelection" => AIcon.Multi,
        "Summary" => AIcon.Summary,
        "Note" or "Notes" or "AD_Note_ID" => AIcon.Note,
        "EMailSupport" or "SendMail" or "Mail" or "GetMail" => AIcon.Mail,
        "Calculator" => AIcon.Calculator,
        "Calendar" => AIcon.Calendar,
        "Editor" => AIcon.Editor,
        "ZoomIn" => AIcon.ZoomIn,
        //	Record navigation (Java First16/Previous16/Next16/Last16): chevrons and double chevrons.
        "First" => AIcon.First,
        "Previous" or "Prev" => AIcon.Previous,
        "Next" => AIcon.Next,
        "Last" => AIcon.Last,
        //	The remaining action names of the client (info windows, viewer and menu actions); without these they all fell back
        //	to the same info glyph.
        "About" => AIcon.Info,
        "Online" => AIcon.Help,
        "Script" => AIcon.Editor,
        "Report" => AIcon.Report,
        "ShowAllWindow" => AIcon.WindowSize,
        "Load" => AIcon.Refresh,
        "NextPage" => AIcon.PageNext,
        "PreviousPage" => AIcon.PagePrevious,
        "PageSetup" => AIcon.Print,
        "PrintCustomize" => AIcon.Customize,
        "SelectAll" => AIcon.SelectAll,
        "InfoProduct" or "InfoBPartner" or "InfoAccount" or "InfoSchedule" or "InfoMRP" or "InfoCRP" or "InfoOrder"
            or "InfoInvoice" or "InfoInOut" or "InfoPayment" or "InfoCashLine" or "InfoAssignment" or "InfoAsset" => AIcon.Query,
        _ => AIcon.Info,
    };

    /// <summary>The glyph an action maps to (diagnostics; mirrors <see cref="GetIcon"/>).</summary>
    /// <param name="name">the action name.</param>
    /// <returns>the glyph.</returns>
    internal static char GlyphFor(string name) => Glyph(name);
}