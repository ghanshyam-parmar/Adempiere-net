using Adempiere.Exceptions;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Binary editor: opens and saves binary data through a pair of buttons. Port of
/// <c>org.compiere.grid.ed.VBinary</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <c>VEditor</c> and <c>ActionListener</c>; the port extends
/// <see cref="CPanel"/> (the port's documented <c>JComponent</c> → <see cref="Control"/> mapping, using the same
/// <see cref="CPanel"/> base its sibling editors such as <see cref="VNumber"/> use) and implements the ported
/// <see cref="VEditor"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/>: Java's base is a bare component, but the class builds a child panel and
/// adds it with <c>BorderLayout.CENTER</c>, so a container is required. <c>BorderLayout</c>/<c>GridLayout(1, 2)</c> →
/// <see cref="DockStyle.Fill"/> plus a two-column <see cref="TableLayoutPanel"/> with 50%-wide columns (a
/// <see cref="TableLayoutPanel"/> is the port's established replacement for the AWT layout managers).</item>
/// <item><c>buttonPanel.setPreferredSize(new Dimension(500, 25))</c> → <see cref="Control.MinimumSize"/> of the button
/// panel, which is how the port keeps a Java preferred size (the same substitution as <c>RecordInfo</c>); WinForms has no
/// preferred-size property.</item>
/// <item><c>Env.getImageIcon("Open16.gif")</c>/<c>Env.getImageIcon("Save16.gif")</c>: the ported <c>Env</c> has no
/// <c>getImageIcon</c> (it is a partial port), so the private <see cref="GetImageIcon"/> helper resolves the two names to
/// the client's Font Awesome glyphs (see <c>Compiere.Apps.AIcon</c>) — the repository's GIF → glyph policy. A name without
/// a glyph returns <see langword="null"/>, exactly as a missing Java image resource did.</item>
/// <item><c>setToolTipText(...)</c> → the ported <see cref="CButton"/>'s <see cref="CButton.ToolTipText"/> property, which
/// stores the text (a WinForms control shows a tooltip only through a <see cref="ToolTip"/> provider; the same documented
/// policy as the ported <see cref="CButton"/> and <see cref="VCheckBox"/>).</item>
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/>/<see cref="SaveFileDialog"/>. Java builds one chooser and calls
/// <c>showOpenDialog</c>/<c>showSaveDialog</c>; the port creates the matching dialog in each branch.
/// <c>setMultiSelectionEnabled(false)</c> → <see cref="FileDialog.Multiselect"/> = <see langword="false"/>,
/// <c>FILES_ONLY</c> → <see cref="OpenFileDialog.CheckFileExists"/>/<see cref="FileDialog.ValidateNames"/>,
/// <c>APPROVE_OPTION</c> → <see cref="DialogResult.OK"/>, and <c>getSelectedFile</c> →
/// <see cref="FileDialog.FileName"/>. Java's chooser is constructed with the empty string as its <i>current directory</i>
/// (not a title); that has no WinForms counterpart, so the dialogs start in their default directory.</item>
/// <item><c>FileOutputStream</c>/<c>FileInputStream</c>/<c>ByteArrayOutputStream</c> with the 8 kB copy loop →
/// <see cref="File.WriteAllBytes(string, byte[])"/> and <see cref="File.ReadAllBytes(string)"/> (the same substitution
/// <c>VImageDialog</c> documents); the log messages keep Java's text and byte count.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed(object?)"/> with the event
/// <i>source</i> as the parameter (Java compares <c>e.getSource()</c> with the two buttons);
/// <c>m_OpenButton.addActionListener(this)</c> → the buttons' <see cref="Control.Click"/> event.</item>
/// <item><c>fireVetoableChange(m_columnName, null, m_data)</c> is inherited from Java's bean support
/// (<c>JComponent</c>'s <c>VetoableChangeSupport</c>, whose <c>addVetoableChangeListener</c>/<c>removeVetoableChangeListener</c>
/// Java does not override — its own overrides are commented out). The port has no <c>VetoableChangeSupport</c>, so the
/// listeners are kept in an explicit list and raised by <see cref="FireVetoableChange"/>.</item>
/// <item><c>CLogger.getCLogger(VBinary.class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>Level.WARNING</c> →
/// <see cref="LogLevel.Warning"/>.</item>
/// <item><c>dispose()</c> (which clears <c>m_data</c>) → an override of <see cref="Control.Dispose(bool)"/>, so the
/// <see cref="VEditor.Dispose"/> path (<see cref="Control.Dispose()"/>) and normal control disposal both release the
/// data.</item>
/// <item>Java's <c>setVisible</c>, <c>getName</c>, <c>setName</c>, <c>addActionListener</c>, <c>setFont</c>,
/// <c>setBorder</c>, <c>setForeground</c> and <c>addValueChangeListener</c> are empty <c>// TODO Auto-generated method
/// stub</c> overrides; the port keeps every one of them as the same no-op so the class behaves identically (a caller can
/// register no action or value-change listener, as in Java). Two consequences are documented rather than "fixed":
/// <see cref="GetName"/> returns the empty string where Java returns <see langword="null"/> (because
/// <see cref="VEditor.GetName"/> is non-nullable in this port), and the constructor still stores the column name in
/// <see cref="Control.Name"/> because Java calls <c>super.setName(columnName)</c>, which bypasses the no-op override.
/// <c>setVisible</c> is not part of the ported <see cref="CEditor"/> (every WinForms control already has
/// <see cref="Control.Visible"/>), so Java's empty override is kept as the Java-named method <see cref="SetVisible"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public class VBinary : CPanel, VEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 298576564679201761L;

    /// <summary>The open button (Java <c>m_OpenButton</c>).</summary>
    private readonly CButton m_OpenButton = new();

    /// <summary>The save button (Java <c>m_SaveButton</c>).</summary>
    private readonly CButton m_SaveButton = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VBinary));

    /// <summary>Column name, used as the vetoed property (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The binary data, or <see langword="null"/> (Java <c>m_data</c>).</summary>
    private object? m_data;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Registered vetoable-change listeners (the port replacement for Java's inherited
    /// <c>VetoableChangeSupport</c>, see the type remarks).
    /// </summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>
    /// Creates the binary editor (Java <c>VBinary(String, int)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="windowNo">the window number; Java does not use it either.</param>
    public VBinary(string? columnName, int windowNo)
    {
        _ = windowNo;	//	Java does not use the window number in this constructor.

        //	Java: super.setName(columnName) — a direct super call, so it bypasses the no-op setName override.
        Name = columnName ?? string.Empty;
        m_columnName = columnName ?? string.Empty;

        //	Java (VBinary.java:74-79): setLayout(new BorderLayout()); add(buttonPanel, CENTER). The ported BorderLayout places the button
        //	panel in the editor's CENTER band (Java's buttonPanel had a 500x25 preferred size).
        var buttonPanel = new CPanel { Name = "buttonPanel", MinimumSize = new Size(500, 25) };
        var buttonLayout = new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.LEFT, 0, 0);
        buttonPanel.SetLayout(buttonLayout);
        var editorLayout = new Compiere.Swing.Layout.BorderLayout();
        SetLayout(editorLayout);
        editorLayout.Add(this, buttonPanel, Compiere.Swing.Layout.BorderLayout.CENTER);

        // Configure the Open Button.
        m_OpenButton.Image = GetImageIcon("Open16.gif");
        m_OpenButton.Click += OnButtonClick;	//	Java: m_OpenButton.addActionListener(this).
        m_OpenButton.ToolTipText = Msg.Translate(Env.GetCtx(), "Upload");
        buttonLayout.Add(buttonPanel, m_OpenButton);

        // Configure the Save button.
        m_SaveButton.Image = GetImageIcon("Save16.gif");
        m_SaveButton.Click += OnButtonClick;	//	Java: m_SaveButton.addActionListener(this).
        m_SaveButton.ToolTipText = Msg.Translate(Env.GetCtx(), "Download");
        buttonLayout.Add(buttonPanel, m_SaveButton);
    }

    /// <summary>
    /// Releases the binary data (Java <c>dispose()</c>, which only sets <c>m_data</c> to <see langword="null"/>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_data = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>Sets the value — Java <c>setValue</c> logs it and enables the save button when it is not <see langword="null"/>.</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value)
    {
        log.Config("=" + value);
        m_data = value;

        m_SaveButton.Enabled = value is not null;
    }

    /// <summary>The value (Java <c>getValue</c>).</summary>
    /// <returns>the binary data, or <see langword="null"/>.</returns>
    public object? GetValue() => m_data;

    /// <summary>
    /// The display value: the data length as <c>#nnn</c> (Java <c>getDisplay</c>).
    /// </summary>
    /// <returns>the display text; the empty string when there is no data, because <see cref="CEditor.GetDisplay"/> is
    /// non-nullable in this port (Java returns <see langword="null"/>).</returns>
    public string GetDisplay()
    {
        if (m_data is null)
        {
            return string.Empty;
        }

        //	Java: "#" + ((byte[])m_data).length.
        return "#" + ((byte[])m_data).Length;
    }

    /// <summary>Enables or disables the editor (Java <c>setReadWrite</c>).</summary>
    /// <param name="rw">whether data can be entered.</param>
    public void SetReadWrite(bool rw)
    {
        if (Enabled != rw)
        {
            Enabled = rw;
        }
    }

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>: the component's enabled state).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => Enabled;

    /// <summary>Sets the mandatory state — a no-op, as in Java (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required (ignored).</param>
    public void SetMandatory(bool mandatory)
    {
        _ = mandatory;
    }

    /// <summary>Whether a value is required: always <see langword="false"/>, as in Java (Java <c>isMandatory</c>).</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsMandatory() => false;

    /// <summary>Sets the background colour — a no-op, as in Java (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour (ignored).</param>
    public void SetBackground(Color color)
    {
        _ = color;
    }

    /// <summary>Sets the background — a no-op, as in Java (Java's no-argument <c>setBackground()</c> override).</summary>
    public void SetBackground()
    {
    }

    /// <summary>Sets the background according to the error state — a no-op, as in Java (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state (ignored).</param>
    public void SetBackground(bool error)
    {
        _ = error;
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        log.Info(evt.ToString());
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Action listener — opens the file chooser and loads or saves the data (Java
    /// <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="source">the button that raised the action (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(object? source)
    {
        //	Java: JFileChooser with FILES_ONLY and no multi-selection; the port creates the matching WinForms dialog below.
        var save = false;
        var approved = false;
        string? fileName = null;

        if (ReferenceEquals(source, m_OpenButton))
        {
            log.Fine("Open Button");
            // Show open dialog.
            using var dialog = new OpenFileDialog
            {
                Multiselect = false,
                CheckFileExists = true,
                CheckPathExists = true,
                ValidateNames = true,
            };
            approved = dialog.ShowDialog(this) == DialogResult.OK;
            fileName = approved ? dialog.FileName : null;
            save = false;
        }

        if (ReferenceEquals(source, m_SaveButton))
        {
            log.Fine("Save Button");
            // Show save dialog.
            using var dialog = new SaveFileDialog
            {
                OverwritePrompt = true,
                ValidateNames = true,
            };
            approved = dialog.ShowDialog(this) == DialogResult.OK;
            fileName = approved ? dialog.FileName : null;
            save = true;
        }

        if (!approved)
        {
            return;
        }

        //	Java: if (file == null) return.
        if (string.IsNullOrEmpty(fileName))
        {
            return;
        }

        //
        log.Info(fileName);
        try
        {
            if (save)
            {
                var buffer = (byte[])m_data!;
                File.WriteAllBytes(fileName, buffer);
                log.Config("Save to " + fileName + " #" + buffer.Length);
            }
            else // load
            {
                var data = File.ReadAllBytes(fileName);
                m_data = data;
                log.Config("Load from " + fileName + " #" + data.Length);
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Warning, "Save=" + save, ex);
        }

        try
        {
            FireVetoableChange(m_columnName, null, m_data);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>Sets the field this editor shows (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField) => m_mField = mField;

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>
    /// Sets visibility — a no-op, as in Java (Java's <c>setVisible(boolean)</c> override is an empty stub). The WinForms
    /// visibility is <see cref="Control.Visible"/>; see the type remarks for why the Java-named method is kept.
    /// </summary>
    /// <param name="visible">the requested visibility (ignored).</param>
    public void SetVisible(bool visible)
    {
        _ = visible;
    }

    /// <summary>
    /// Returns the column name — Java's <c>getName</c> override is an empty stub that returns <see langword="null"/>; the
    /// port returns the empty string because <see cref="VEditor.GetName"/> is non-nullable.
    /// </summary>
    /// <returns>the empty string.</returns>
    public string GetName() => string.Empty;

    /// <summary>Sets the column name — a no-op, as in Java (Java's <c>setName</c> override is an empty stub).</summary>
    /// <param name="columnName">the name (ignored).</param>
    public void SetName(string? columnName)
    {
        _ = columnName;
    }

    /// <summary>Registers an action listener — a no-op, as in Java (Java's <c>addActionListener</c> override is a stub).</summary>
    /// <param name="listener">the listener (ignored).</param>
    public void AddActionListener(EventHandler listener)
    {
        _ = listener;
    }

    /// <summary>Sets the font — a no-op, as in Java (Java's <c>setFont</c> override is a stub).</summary>
    /// <param name="font">the font (ignored).</param>
    public void SetFont(Font font)
    {
        _ = font;
    }

    /// <summary>Sets the border — a no-op, as in Java (Java's <c>setBorder</c> override is a stub).</summary>
    /// <param name="border">the border (ignored).</param>
    /// <remarks>The base <see cref="CPanel.SetBorder"/> is shadowed because Java's own override is a no-op: no border is
    /// ever stored or painted, exactly as Java's empty method never reached <c>JComponent.setBorder</c>.</remarks>
    public new void SetBorder(Border? border)
    {
        _ = border;
    }

    /// <summary>Sets the foreground colour — a no-op, as in Java (Java's <c>setForeground</c> override is a stub).</summary>
    /// <param name="color">the colour (ignored).</param>
    public void SetForeground(Color color)
    {
        _ = color;
    }

    /// <summary>
    /// Registers a vetoable-change listener (required by <see cref="CEditor"/>; Java inherits the registration from
    /// <c>JComponent</c>, so the port keeps the listeners and raises them from <see cref="FireVetoableChange"/>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>
    /// Removes a vetoable-change listener (required by <see cref="VEditor"/>; Java inherits it from <c>JComponent</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>
    /// Registers a value-change listener — a no-op, as in Java (Java's <c>addValueChangeListener</c> override is a stub).
    /// </summary>
    /// <param name="listener">the listener (ignored).</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>
    /// The click handler Java installed on both buttons; it reports the sending button, which is what Java's
    /// <c>e.getSource()</c> comparisons use.
    /// </summary>
    /// <param name="sender">the button that was clicked.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(sender);
    }

    /// <summary>
    /// Resolves a Java image name to a client glyph (the private replacement for Java's
    /// <c>Env.getImageIcon</c>, which the ported <c>Env</c> does not have — see the type remarks).
    /// </summary>
    /// <param name="name">the Java image file name.</param>
    /// <returns>the image, or <see langword="null"/> when the icon font is unavailable or the name has no glyph.</returns>
    private static Image? GetImageIcon(string name) => name switch
    {
        //	Java's Open16.gif (open folder).
        "Open16.gif" => AIcon.GetIcon(AIcon.TreeOpen),
        //	Java's Save16.gif (floppy disk).
        "Save16.gif" => AIcon.GetIcon(AIcon.Save),
        _ => null,
    };

    /// <summary>
    /// Raises a vetoable change (Java's inherited <c>fireVetoableChange</c>): every listener is called with the same event
    /// and may reject the change by throwing <see cref="PropertyVetoException"/>.
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the previous value.</param>
    /// <param name="newValue">the proposed value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        if (m_vetoableChangeListeners.Count == 0)
        {
            return;
        }

        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners.ToArray())
        {
            listener.VetoableChange(evt);
        }
    }
}
