namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A checkbox with four states: UNCHECKED, CHECKED, GREY_CHECKED and GREY_UNCHECKED.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution (state-only).</b> Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.QuadristateCheckbox</c>.
/// Java extends <c>javax.swing.JCheckBox</c> and produces the greyed rendering with a visualisation hack (the model
/// stays <c>armed</c>); the port keeps the state/flags API, the model substitution and the rotation
/// (<see cref="NextState"/>), and drops the drawing. <see cref="GetPreferredSize"/> and <see cref="GetBounds"/> are kept
/// as the interface the renderer uses, but they carry no font metrics and are assigned by the UI layer — this is the
/// documented drawing gap.
/// </para>
/// <para>
/// <b>Omitted Swing members and why.</b>
/// <list type="bullet">
/// <item><description>Java overrides <c>init(String, Icon)</c> to substitute the button model before the superclass
/// constructor runs; in the port the model field initializer already does that, so the override folds into the
/// constructor.</description></item>
/// <item><description><c>addMouseListener</c> is overridden in Java to swallow Swing's own registration; there is no AWT
/// mouse subsystem here, and the state rotation is exposed as <see cref="NextState"/>.</description></item>
/// <item><description>The UI <c>ActionMap</c> replacement for the keyboard "pressed"/"released" actions and
/// <c>grabFocus()</c> are pure Swing input/focus plumbing, not ported.</description></item>
/// <item><description>The deprecated <c>setModel(ButtonModel)</c> overload has no portable counterpart.</description></item>
/// </list>
/// </para>
/// </remarks>
public class QuadristateCheckbox
{
    private QuadristateButtonModel m_model = new();
    private string? m_text;
    private object? m_icon;
    private bool m_enabled = true;
    private TreeColor? m_background;
    private TreeRowBounds m_bounds;

    /// <summary>Creates the checkbox with a text, an icon and an initial state (Java three-argument constructor).</summary>
    /// <param name="text">The label text, or <c>null</c>.</param>
    /// <param name="icon">The icon, or <c>null</c>.</param>
    /// <param name="state">The initial quadristate.</param>
    public QuadristateCheckbox(string? text, object? icon, QuadristateButtonModel.State state)
    {
        m_text = text;
        m_icon = icon;
        // Java registers a MouseAdapter that calls grabFocus() and getModel().nextState(); the port exposes that body as
        // NextState() because there is no AWT event dispatch (documented substitution).
        SetState(state);
    }

    /// <summary>Creates the checkbox with a text and an initial state (Java two-argument constructor).</summary>
    /// <param name="text">The label text.</param>
    /// <param name="initial">The initial quadristate.</param>
    public QuadristateCheckbox(string? text, QuadristateButtonModel.State initial)
        : this(text, null, initial)
    {
    }

    /// <summary>Creates the checkbox with a text, initially unchecked (Java one-argument constructor).</summary>
    /// <param name="text">The label text.</param>
    public QuadristateCheckbox(string? text)
        : this(text, QuadristateButtonModel.State.Unchecked)
    {
    }

    /// <summary>Creates an unlabelled, unchecked checkbox (Java no-argument constructor).</summary>
    public QuadristateCheckbox()
        : this(null)
    {
    }

    /// <summary>The button model, always a <see cref="QuadristateButtonModel"/> (Java <c>getModel</c>).</summary>
    public QuadristateButtonModel GetModel() => m_model;

    /// <summary>Replaces the button model (Java <c>setModel(QuadristateButtonModel)</c>).</summary>
    /// <param name="model">The new model.</param>
    public void SetModel(QuadristateButtonModel model)
        => m_model = model ?? throw new ArgumentNullException(nameof(model));

    /// <summary>Sets the state through the model (Java <c>setState</c>).</summary>
    /// <param name="state">The new state.</param>
    public void SetState(QuadristateButtonModel.State state) => GetModel().SetState(state);

    /// <summary>The current state, read from the model (Java <c>getState</c>).</summary>
    public QuadristateButtonModel.State GetState() => GetModel().GetState();

    /// <summary>
    /// Rotates to the next of the four states; this is the body of Java's <c>mousePressed</c> handler without the
    /// <c>grabFocus()</c> call, which is a focus/drawing concern.
    /// </summary>
    public void NextState() => GetModel().NextState();

    /// <summary>Enables or disables the checkbox (Java <c>Component.setEnabled</c>; a state flag only).</summary>
    /// <param name="enabled">The new enabled state.</param>
    public void SetEnabled(bool enabled) => m_enabled = enabled;

    /// <summary>Whether the checkbox is enabled (Java <c>Component.isEnabled</c>).</summary>
    public bool IsEnabled() => m_enabled;

    /// <summary>Sets the background colour (Java <c>Component.setBackground</c>; no painting in the port).</summary>
    /// <param name="color">The colour, or <c>null</c> to inherit.</param>
    public void SetBackground(TreeColor? color) => m_background = color;

    /// <summary>The background colour (Java <c>Component.getBackground</c>).</summary>
    public TreeColor? GetBackground() => m_background;

    /// <summary>
    /// The bounds assigned by the layout. Java reads it through <c>Component.getBounds</c>; the port cannot compute it
    /// (no layout manager), so the UI layer assigns it through <see cref="SetBounds"/> (documented drawing gap).
    /// </summary>
    public TreeRowBounds GetBounds() => m_bounds;

    /// <summary>Assigns the bounds used by the hotspot hit test (Java <c>Component.setBounds</c>, called by the layout).</summary>
    /// <param name="bounds">The new bounds.</param>
    public void SetBounds(TreeRowBounds bounds) => m_bounds = bounds;

    /// <summary>The label text (Java <c>getText</c>).</summary>
    public string? GetText() => m_text;

    /// <summary>The icon (Java <c>getIcon</c>; an icon is an opaque object in the port).</summary>
    public object? GetIcon() => m_icon;

    /// <summary>
    /// The preferred size. Java asks the Look-and-Feel for the box plus the text; the port has no font or icon metrics and
    /// therefore reports an empty size (documented drawing gap).
    /// </summary>
    public TreeSize GetPreferredSize() => new(0, 0);
}
