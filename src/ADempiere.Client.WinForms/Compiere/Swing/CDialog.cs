using System.Diagnostics.CodeAnalysis;

namespace Compiere.Swing;

/// <summary>
/// Convenience dialog: disposes itself on close, removes title mnemonics and installs the <c>Alt+Pause</c> dispose
/// shortcut. Port of <c>org.compiere.swing.CDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> â†’ <see cref="Form"/>; the content pane of a Swing dialog <i>is</i> the WinForms form, so the Java
/// <c>getContentPane()</c> work disappears.</item>
/// <item>Java has two constructor families (a <c>Frame</c> owner and a <c>Dialog</c> owner). WinForms has one window type,
/// so the two families collapse into the <see cref="Form"/>-owner constructors; the <c>GraphicsConfiguration</c> argument
/// has no counterpart and is accepted for signature parity only (the screen is chosen by
/// <see cref="Form.StartPosition"/>/the monitor).</item>
/// <item><c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> is WinForms' behaviour already (a closed form is disposed when
/// shown with <c>ShowDialog</c>); the <c>Alt+Pause</c> key stroke is installed with <see cref="Control.KeyDown"/> and
/// disposes the dialog.</item>
/// <item><c>ActionListener</c>/<c>MouseListener</c> are empty in Java; the port keeps the empty <c>ActionPerformed</c>/
/// <c>Mouse*</c> methods so subclasses can override the same names.</item>
/// <item><c>AbstractAction</c>/<c>KeyStroke</c> have no direct counterpart; <see cref="DialogAction"/> keeps the action
/// name and disposes the window it is raised from, and the key stroke is kept as the <see cref="DisposeKey"/>/
/// <see cref="DisposeRequiresAlt"/> pair.</item>
/// </list>
/// </remarks>
public class CDialog : Form
{
    /// <summary>
    /// Sizes the dialog to its content (Java <c>Window.pack()</c>): the client area becomes the preferred size of the content â€” the form's own
    /// preferred size when a layout manager is installed, otherwise the preferred size of the first child (the ported dialogs add one main
    /// panel), falling back to the current size when neither reports one.
    /// </summary>
    public void Pack()
    {
        var preferred = GetPreferredSize(Size.Empty);
        if (preferred.Width <= 0 || preferred.Height <= 0)
        {
            foreach (Control child in Controls)
            {
                preferred = child.GetPreferredSize(Size.Empty);
                break;
            }
        }

        if (preferred.Width > 0 && preferred.Height > 0)
        {
            ClientSize = preferred;
        }
    }

    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -1698027199524570661L;

    /// <summary>
    /// Action name of the dispose action (Java <c>ACTION_DISPOSE</c>; Java's <c>protected</c> is widened to
    /// <c>protected internal</c> so that same-package classes such as <see cref="CFrame"/> can use it, as Java's package
    /// access allowed).
    /// </summary>
    protected internal const string ACTION_DISPOSE = "CDialogDispose";

    /// <summary>The dispose action (Java <c>s_dialogAction</c>).</summary>
    protected static readonly DialogAction s_dialogAction = new(ACTION_DISPOSE);

    /// <summary>The dispose key (Java <c>s_disposeKeyStroke</c> is <c>ALT+PAUSE</c>; widened to <c>protected internal</c> for
    /// same-package classes such as <see cref="CFrame"/>).</summary>
    protected internal static readonly Keys DisposeKey = Keys.Pause;

    /// <summary>Whether the dispose key needs Alt (Java's <c>InputEvent.ALT_MASK</c>; <c>protected internal</c> as above).</summary>
    protected internal static readonly bool DisposeRequiresAlt = true;

    /// <summary>Creates a non-modal dialog without an owner (Java <c>CDialog()</c>).</summary>
    public CDialog()
        : this(null, false)
    {
    }

    /// <summary>Creates a non-modal dialog (Java <c>CDialog(Frame)</c>).</summary>
    /// <param name="owner">the owner.</param>
    public CDialog(Form? owner)
        : this(owner, false)
    {
    }

    /// <summary>Creates a dialog (Java <c>CDialog(Frame, boolean)</c>).</summary>
    /// <param name="owner">the owner.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    public CDialog(Form? owner, bool modal)
        : this(owner, null, modal)
    {
    }

    /// <summary>Creates a non-modal dialog with a title (Java <c>CDialog(Frame, String)</c>).</summary>
    /// <param name="owner">the owner.</param>
    /// <param name="title">the title.</param>
    public CDialog(Form? owner, string? title)
        : this(owner, title, false)
    {
    }

    /// <summary>Creates a dialog (Java <c>CDialog(Frame, String, boolean)</c>).</summary>
    /// <param name="owner">the owner.</param>
    /// <param name="title">the title.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    public CDialog(Form? owner, string? title, bool modal)
    {
        Owner = owner;
        Text = title ?? string.Empty;
        if (modal)
        {
            //	Java sets the modality type to DOCUMENT_MODAL, which WinForms' ShowDialog provides.
            ModalMode = true;
        }

        DialogInit();
    }

    /// <summary>
    /// Creates a dialog with a graphics configuration (Java <c>CDialog(Frame, String, boolean, GraphicsConfiguration)</c>).
    /// The graphics configuration has no WinForms counterpart; the screen follows the owner/start position.
    /// </summary>
    /// <param name="owner">the owner.</param>
    /// <param name="title">the title.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="graphicsConfiguration">unused.</param>
    public CDialog(Form? owner, string? title, bool modal, object? graphicsConfiguration)
        : this(owner, title, modal)
    {
        _ = graphicsConfiguration;
    }

    /// <summary>Whether the dialog was created as modal (the Java modality type).</summary>
    public bool ModalMode { get; }

    /// <summary>Dialog initialisation: dispose key and title (Java <c>dialogInit</c>).</summary>
    protected void DialogInit()
    {
        //	The Adempiere theme's "control" colour (secondary3, 205,215,231) is the background of every Swing dialog; without
        //	this the form kept WinForms' default grey (243,243,243) and the dialog did not look themed (Info window, ...).
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        //	Same resolution-scaled theme font as CFrame: Java's UIManager defaults applied to the dialog's control tree.
        //	Same resolution-scaled theme font as CFrame: Java's UIManager defaults applied to the dialog's control tree.
        Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Field();
        //	Every dialog carries the application window icon (Java gave CDialog the frame's icon image), so no dialog shows the
        //	generic WinForms icon in its title bar or task button.
        ApplyWindowIcon();
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == DisposeKey && (!DisposeRequiresAlt || e.Alt))
            {
                Dispose();
            }
        };
    }

    /// <summary>Sets the application window icon, keeping the current icon when the logo is unavailable.</summary>
    private void ApplyWindowIcon()
    {
        try
        {
            Icon ??= Compiere.Apps.EnvImages.WindowIcon();
        }
        catch (Exception)
        {
            //	No logo/icon resource: WinForms keeps the default application icon.
        }
    }

    /// <summary>The title without mnemonic (Java <c>setTitle</c> strips <c>&amp;</c>).</summary>
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            var title = value;
            if (title is not null)
            {
                var pos = title.IndexOf('&');
                if (pos != -1 && title.Length > pos + 1)
                {
                    title = title.Remove(pos, 1);
                }
            }

            base.Text = title ?? string.Empty;
        }
    }

    /// <summary>Empty action listener, as in Java (Java <c>actionPerformed</c>).</summary>
    /// <param name="e">the event.</param>
    public void ActionPerformed(EventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseClicked</c>).</summary>
    /// <param name="e">the event.</param>
    public void MouseClicked(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">the event.</param>
    public void MouseEntered(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseExited</c>).</summary>
    /// <param name="e">the event.</param>
    public void MouseExited(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mousePressed</c>).</summary>
    /// <param name="e">the event.</param>
    public void MousePressed(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">the event.</param>
    public void MouseReleased(MouseEventArgs e) => _ = e;

    /// <summary>
    /// The dispose action: disposes the window it is raised from. Port of <c>CDialog.DialogAction</c>
    /// (<c>AbstractAction</c>).
    /// </summary>
    public sealed class DialogAction
    {
        /// <summary>Creates the action with a command name (Java <c>DialogAction(String)</c>).</summary>
        /// <param name="actionName">the action name.</param>
        public DialogAction(string actionName)
        {
            ActionName = actionName;
            ActionCommand = actionName;
        }

        /// <summary>The action name (Java <c>getValue(NAME)</c>).</summary>
        public string ActionName { get; }

        /// <summary>The action command (Java <c>ACTION_COMMAND_KEY</c>).</summary>
        public string ActionCommand { get; }

        /// <summary>Executes the action against a source control (Java <c>actionPerformed</c>).</summary>
        /// <param name="source">the control that raised the action.</param>
        public void ActionPerformed(Control? source)
        {
            if (ActionCommand != ACTION_DISPOSE)
            {
                Console.WriteLine("Action: " + ActionCommand + " from " + source?.Name);
                return;
            }

            var current = source;
            while (current is not null)
            {
                if (current is Form form)
                {
                    form.Dispose();
                    return;
                }

                current = current.Parent;
            }
        }
    }
}