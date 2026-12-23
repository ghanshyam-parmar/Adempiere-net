using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// File/path selection editor: an editable text field showing the path plus a button that starts the file chooser. Port of
/// <c>org.compiere.grid.ed.VFile</c> (initial version Jirimuto; Teo Sarca).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <see cref="VEditor"/>, <c>ActionListener</c>, <c>KeyListener</c> and
/// <c>FocusListener</c>. The port extends the ported <see cref="CPanel"/> (the port's <c>JComponent</c> stand-in, as
/// <c>VLocation</c>/<c>VLocator</c> do) and implements <see cref="VEditor"/> — which already extends
/// <see cref="CEditor"/> — plus the listener methods as <see cref="ActionPerformed"/>,
/// <see cref="KeyPressed"/>/<see cref="KeyTyped"/>/<see cref="KeyReleased"/> and
/// <see cref="FocusGained"/>/<see cref="FocusLost"/>. Every Java field, both constructors, every method and the (empty)
/// nested mouse adapter are carried over, including the dialog-type/selection-mode derivation from the column name and the
/// truncation to the column length on focus loss.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/>; <c>setLayout(new BorderLayout())</c> has no WinForms counterpart as a
/// value, so the arrangement is docking: the text field is <see cref="DockStyle.Fill"/> (Java <c>CENTER</c>) and the button
/// <see cref="DockStyle.Right"/> (Java <c>EAST</c>); the fill child is added before the edge child (WinForms dock-layout
/// order). <c>setPreferredSize</c> is read-only, so the size is kept and returned from <see cref="GetPreferredSize"/>.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> → <see cref="BorderSupport.Apply"/> with the line border
/// the sibling editors install.</item>
/// <item><c>CTextField</c> → the ported <see cref="CTextField"/> (Java uses its own class here);
/// <c>setBorder(null)</c> → <see cref="CTextField.SetBorder"/>; <c>setEditable(true)</c>/<c>setFocusable(true)</c> →
/// <see cref="CTextField.IsReadWrite"/>/<see cref="Control.TabStop"/>; <c>setReadWrite</c> →
/// <see cref="CTextField.SetReadWrite"/>.</item>
/// <item><c>CButton</c> → the ported <see cref="CButton"/>; <c>setIcon(Env.getImageIcon("Open16.gif"))</c> →
/// <see cref="AIcon.TreeOpen"/> (the port ships no GIF resources; the folder-open glyph is the closest of the declared
/// ones); <c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Padding.Empty"/>;
/// <c>setPreferredSize(new Dimension(height, height))</c> → the docked width and <see cref="Control.MinimumSize"/>.</item>
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/>/<see cref="SaveFileDialog"/>/<see cref="FolderBrowserDialog"/>:
/// Java's <c>FILES_ONLY</c>/<c>FILES_AND_DIRECTORIES</c> selection modes and its <c>OPEN_DIALOG</c> type are the
/// <see cref="OpenFileDialog"/>; <c>SAVE_DIALOG</c> is the <see cref="SaveFileDialog"/>; <c>CUSTOM_DIALOG</c> (the Java type
/// used when the column name contains neither <c>open</c>/<c>load</c> nor <c>save</c>) is the
/// <see cref="SaveFileDialog"/> too, because a custom chooser lets the user name a path; <c>DIRECTORIES_ONLY</c> is the
/// <see cref="FolderBrowserDialog"/>. A directory-only chooser cannot offer files in WinForms and
/// <see cref="FolderBrowserDialog"/> cannot offer a file, so <c>FILES_AND_DIRECTORIES</c> is offered as a file chooser and a
/// directory is entered by typing it — a documented fidelity gap of the chooser, not of this editor.
/// <c>setDialogTitle</c> → <see cref="CommonDialog.Title"/>; <c>setMultiSelectionEnabled(false)</c> is the WinForms default;
/// <c>showSaveDialog/showOpenDialog/showDialog</c> → <see cref="CommonDialog.ShowDialog()"/> returned
/// <see cref="DialogResult"/> against Java's <c>APPROVE_OPTION</c>; <c>getSelectedFile().getAbsolutePath()</c> →
/// <see cref="FileDialog.FileName"/>/<see cref="FolderBrowserDialog.SelectedPath"/>. Java's custom approve-button text (the
/// field name) has no counterpart on <see cref="SaveFileDialog"/> and is not faked.</item>
/// <item><c>JFileChooser</c>'s <c>FILES_ONLY</c>/<c>DIRECTORIES_ONLY</c>/<c>FILES_AND_DIRECTORIES</c> and
/// <c>OPEN_DIALOG</c>/<c>SAVE_DIALOG</c>/<c>CUSTOM_DIALOG</c> constants are not ported (the class itself is not), so they are
/// declared as private constants with their Java values and documented at their declarations.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>;
/// <c>m_button.addActionListener(this)</c> → the button's <see cref="ToolStripItem.Click"/> handler; a WinForms text box
/// fires no action event, so Java's <c>addActionListener(listener)</c> (which attached to the text field, i.e. to ENTER) is
/// an explicit listener list raised on ENTER.</item>
/// <item><c>KeyListener</c> → the public <see cref="KeyPressed"/>/<see cref="KeyTyped"/>/<see cref="KeyReleased"/> wired to the
/// text field's <see cref="Control.KeyDown"/>/<see cref="Control.KeyPress"/>/<see cref="Control.KeyUp"/>;
/// <c>KeyEvent.VK_ESCAPE</c> → <see cref="Keys.Escape"/> and <c>KeyEvent.CHAR_UNDEFINED</c> has no WinForms counterpart
/// (a <see cref="KeyEventArgs"/> always carries a defined <see cref="KeyEventArgs.KeyCode"/>), which is recorded rather than
/// emulated.</item>
/// <item><c>FocusListener</c> → the text field's <see cref="Control.Enter"/>/<see cref="Control.Leave"/> events calling
/// <see cref="FocusGained"/>/<see cref="FocusLost"/>; there is no WinForms <c>FocusEvent</c>, so both take
/// <see cref="EventArgs"/>.</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> → an explicit list of
/// <see cref="IVetoableChangeListener"/> raised through the ported <see cref="PropertyChangeEvent"/>; a listener may still
/// reject the change with <see cref="PropertyVetoException"/> (Java's empty catch keeps the old text).
/// <c>PropertyChangeListener.propertyChange</c> → <see cref="PropertyChange"/>.</item>
/// <item><c>Msg.getElement(Env.getCtx(), columnName)</c> → <see cref="Msg.GetElement(IDictionary{string,object?}, string?)"/>;
/// <c>GridField.getHeader</c> → <see cref="GridField.GetHeader"/>.</item>
/// <item><c>dispose()</c> (Java nulls the fields) → a <see cref="Control.Dispose(bool)"/> override that clears them.</item>
/// <item><c>addValueChangeListener</c> is an empty method in Java (a leftover <c>TODO</c>) and stays empty, documented rather
/// than invented.</item>
/// </list>
/// </remarks>
public class VFile : CPanel, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -4665930745414194731L;

    /// <summary><c>JFileChooser.FILES_ONLY</c> (0): only files can be selected (Java constant, the class is not ported).</summary>
    private const int FILES_ONLY = 0;

    /// <summary><c>JFileChooser.DIRECTORIES_ONLY</c> (1): only directories can be selected.</summary>
    private const int DIRECTORIES_ONLY = 1;

    /// <summary><c>JFileChooser.FILES_AND_DIRECTORIES</c> (2): either can be selected.</summary>
    private const int FILES_AND_DIRECTORIES = 2;

    /// <summary><c>JFileChooser.OPEN_DIALOG</c> (0): an open chooser.</summary>
    private const int OPEN_DIALOG = 0;

    /// <summary><c>JFileChooser.SAVE_DIALOG</c> (1): a save chooser.</summary>
    private const int SAVE_DIALOG = 1;

    /// <summary><c>JFileChooser.CUSTOM_DIALOG</c> (2): a chooser with a custom approve button.</summary>
    private const int CUSTOM_DIALOG = 2;

    /// <summary>
    /// Mouse listener for the text field. Port of the Java inner class <c>VFile_mouseAdapter</c>, whose
    /// <c>mouseClicked</c> body is empty in Java; the empty handler is kept so the Java wiring has a counterpart.
    /// </summary>
    private sealed class VFile_mouseAdapter
    {
        /// <summary>Creates the adapter for a file editor (Java <c>VFile_mouseAdapter(VFile)</c>).</summary>
        /// <param name="adaptee">the file editor.</param>
        public VFile_mouseAdapter(VFile adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VFile m_adaptee;

        /// <summary>
        /// Does nothing, as in Java (Java <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source (the text field), or <see langword="null"/>.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            _ = sender;
            _ = e;
            _ = m_adaptee;
        }
    }

    /// <summary>The text field (Java <c>m_text</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CTextField? m_text = new(VLookup.DISPLAY_LENGTH);

    /// <summary>The chooser button (Java <c>m_button</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CButton? m_button = new();

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text last set from the value, used as the veto event's old value (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The text the editor started with, restored by ESC (Java <c>m_initialText</c>).</summary>
    private string m_initialText = string.Empty;

    /// <summary>The maximum text length (Java <c>m_fieldLength</c>).</summary>
    private readonly int m_fieldLength;

    /// <summary>Whether the value is being set here, so the focus loss does not fire again (Java <c>m_setting</c>, volatile).</summary>
    private volatile bool m_setting;

    /// <summary>The chooser selection mode (Java <c>m_selectionMode</c>; <c>JFileChooser.DIRECTORIES_ONLY</c> by default).</summary>
    private readonly int m_selectionMode = DIRECTORIES_ONLY;

    /// <summary>The chooser dialog type (Java <c>m_dialogType</c>; <c>JFileChooser.CUSTOM_DIALOG</c> by default).</summary>
    private readonly int m_dialogType = CUSTOM_DIALOG;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VFile));

    /// <summary>The field of the editor, or <see langword="null"/> (Java <c>m_field</c>).</summary>
    private GridField? m_field;

    /// <summary>Registered vetoable-change listeners (replaces Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>Creates the editor for files only or directories only (Java <c>VFile(String, boolean, boolean, boolean, int, boolean)</c>).</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="fieldLength">the maximum text length.</param>
    /// <param name="files">whether files are selected (otherwise directories only).</param>
    public VFile(string columnName, bool mandatory, bool isReadOnly, bool isUpdateable, int fieldLength, bool files)
        : this(columnName, mandatory, isReadOnly, isUpdateable, fieldLength, false, files)
    {
    }

    /// <summary>Creates the editor (Java's main constructor).</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="fieldLength">the maximum text length.</param>
    /// <param name="pathOrFile">whether either a directory or a file can be selected.</param>
    /// <param name="files">whether files are selected (otherwise directories only); ignored when
    /// <paramref name="pathOrFile"/> is <see langword="true"/>.</param>
    public VFile(string columnName, bool mandatory, bool isReadOnly, bool isUpdateable, int fieldLength,
        bool pathOrFile, bool files)
    {
        Name = columnName;		//	Java: super.setName(columnName).
        m_columnName = columnName;
        m_fieldLength = fieldLength;
        if (pathOrFile)
        {
            m_selectionMode = FILES_AND_DIRECTORIES;
        }
        else if (files)		//	default Directories
        {
            m_selectionMode = FILES_ONLY;
        }

        var col = columnName.ToLowerInvariant();
        if (col.Contains("open", StringComparison.Ordinal) || col.Contains("load", StringComparison.Ordinal))
        {
            m_dialogType = OPEN_DIALOG;
        }
        else if (col.Contains("save", StringComparison.Ordinal))
        {
            m_dialogType = SAVE_DIALOG;
        }

        //
        //	Java: LookAndFeel.installBorder(this, "TextField.border"); this.setLayout(new BorderLayout()).
        BorderSupport.Apply(this, BorderFactory.CreateLineBorder(SystemColors.ControlDark));
        //	Size.
        var textSize = m_text!.GetPreferredSize(Size.Empty);
        m_preferredSize = textSize;		//	causes r/o to be the same length
        var height = textSize.Height;

        //	***	Button & Text	***
        m_text.SetBorder(null);
        m_text.TabStop = true;			//	Java: setFocusable(true).
        m_text.Font = AdempierePLAF.GetFont_Field();
        m_text.ForeColor = AdempierePLAF.GetTextColor_Normal();
        m_text.MouseClick += new VFile_mouseAdapter(this).MouseClicked;
        m_text.KeyDown += OnTextKeyDown;
        m_text.KeyPress += OnTextKeyPress;
        m_text.KeyUp += OnTextKeyUp;
        m_text.Enter += OnTextEnter;
        m_text.Leave += OnTextLeave;
        m_text.Dock = DockStyle.Fill;
        Controls.Add(m_text);

        //	Button
        m_button!.Image = AIcon.GetIcon(AIcon.TreeOpen, 10);	//	Java: Env.getImageIcon("Open16.gif").
        m_button.Padding = Padding.Empty;			//	Java: setMargin(new Insets(0,0,0,0)).
        m_button.MinimumSize = new Size(height, height);
        m_button.Width = height;
        m_button.Dock = DockStyle.Right;
        m_button.Click += OnButtonClick;
        Controls.Add(m_button);

        //	Editable
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        SetMandatory(mandatory);
    }

    /// <summary>Releases the Java-parity fields (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_field = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Returns the size computed at construction (Java's <c>setPreferredSize</c>: read-only to a WinForms control, so it is
    /// kept and returned).
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize == Size.Empty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>Enables/disables the editor (Java <c>setReadWrite</c>).</summary>
    /// <param name="value">whether the field is read-write.</param>
    public void SetReadWrite(bool value)
    {
        m_button?.SetReadWrite(value);
        if (m_button is not null && m_button.Visible != value)
        {
            m_button.Visible = value;
        }

        m_text?.SetReadWrite(value);
        SetBackground(false);
    }

    /// <summary>Whether the field is read-write (Java <c>isReadWrite</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsReadWrite() => m_button?.IsReadWrite() ?? false;

    /// <summary>Sets the mandatory state and the background (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether the field is mandatory.</param>
    public void SetMandatory(bool mandatory)
    {
        m_button?.SetMandatory(mandatory);
        SetBackground(false);
    }

    /// <summary>Whether the field is mandatory (Java <c>isMandatory</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsMandatory() => m_button?.IsMandatory() ?? false;

    /// <summary>Sets the text field background (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color)
    {
        if (m_text is not null && !color.Equals(m_text.BackColor))
        {
            m_text.BackColor = color;
        }
    }

    /// <summary>Sets the background from the field state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">whether the field has an error.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Error());
        }
        else if (!IsReadWrite())
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Inactive());
        }
        else if (IsMandatory())
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());
        }
        else
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Normal());
        }
    }

    /// <summary>Sets the text field foreground (Java <c>setForeground</c>).</summary>
    /// <param name="fg">the colour.</param>
    public void SetForeground(Color fg)
    {
        if (m_text is not null)
        {
            m_text.ForeColor = fg;
        }
    }

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value)
    {
        m_oldText = value?.ToString() ?? string.Empty;

        //	only set when not updated here
        if (m_setting)
        {
            return;
        }

        if (m_text is not null)
        {
            m_text.Text = m_oldText;
        }

        m_initialText = m_oldText;
    }

    /// <summary>Reacts to a field property change (Java <c>propertyChange</c>).</summary>
    /// <param name="evt">the property-change event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>Gets the editor value (Java <c>getValue</c>: the text).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => m_text?.Text ?? string.Empty;

    /// <summary>Gets the display text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text?.Text ?? string.Empty;

    /// <summary>
    /// Starts the file chooser and reports the selected path (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (unused: Java's only source here is the button).</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        _ = actionCommand;
        _ = source;

        var m_value = m_text?.Text ?? string.Empty;
        //
        Log.Config(m_value);
        //
        var fieldName = m_field is not null
            ? m_field.GetHeader()
            : Msg.GetElement(Env.GetCtx(), m_columnName);

        //	Java: JFileChooser chooser = new JFileChooser(m_value) — the current path pre-selects the file.
        var selectedPath = ShowChooser(m_value, fieldName);
        if (selectedPath is null)
        {
            return;
        }

        if (m_text is not null)
        {
            m_text.Text = selectedPath;
        }

        //	Data Binding
        try
        {
            FireVetoableChange(m_columnName, m_oldText, m_text?.Text ?? string.Empty);
        }
        catch (PropertyVetoException)
        {
            //	Java's empty catch: a vetoing listener keeps the previous value.
        }
    }

    /// <summary>
    /// Shows the chooser matching the selection mode and the dialog type and returns the selected absolute path, or
    /// <see langword="null"/> when the user cancelled (Java's <c>showSaveDialog</c>/<c>showOpenDialog</c>/<c>showDialog</c>
    /// block for the same result).
    /// </summary>
    /// <param name="currentValue">the current text, used to pre-select the file or directory.</param>
    /// <param name="fieldName">the dialog title (Java: <c>setDialogTitle(fieldName)</c>).</param>
    /// <returns>the selected path, or <see langword="null"/>.</returns>
    private string? ShowChooser(string currentValue, string fieldName)
    {
        if (m_selectionMode == DIRECTORIES_ONLY)
        {
            using var folder = new FolderBrowserDialog
            {
                Description = fieldName,
                ShowNewFolderButton = true,
            };
            if (currentValue.Length > 0)
            {
                folder.SelectedPath = currentValue;
            }

            return folder.ShowDialog(this) == DialogResult.OK ? folder.SelectedPath : null;
        }

        //	OPEN_DIALOG is the open chooser; SAVE_DIALOG and CUSTOM_DIALOG let the user name the file.
        if (m_dialogType == OPEN_DIALOG)
        {
            using var open = new OpenFileDialog
            {
                Title = fieldName,
                CheckFileExists = false,
                CheckPathExists = false,
                Multiselect = false,		//	Java: setMultiSelectionEnabled(false)
            };
            if (currentValue.Length > 0)
            {
                open.FileName = currentValue;
            }

            return open.ShowDialog(this) == DialogResult.OK ? open.FileName : null;
        }

        using var save = new SaveFileDialog
        {
            Title = fieldName,
            CheckPathExists = false,
            OverwritePrompt = m_dialogType == SAVE_DIALOG,
        };
        if (currentValue.Length > 0)
        {
            save.FileName = currentValue;
        }

        return save.ShowDialog(this) == DialogResult.OK ? save.FileName : null;
    }

    /// <summary>Registers an action listener; the listeners are raised by the text field's ENTER (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>Removes an action listener (Java <c>removeActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(EventHandler listener) => _ = m_actionListeners.Remove(listener);

    /// <summary>Sets the field (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField) => m_field = mField;

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_field;

    /// <summary>Key pressed — empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e) => _ = e;

    /// <summary>Key typed — empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyTyped(KeyPressEventArgs e) => _ = e;

    /// <summary>
    /// Key released: ESC restores the initial text and keys that do not alter the text are ignored
    /// (Java <c>keyReleased</c>).
    /// </summary>
    /// <param name="e">the key event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        if (CLogMgt.IsLevelFinest())
        {
            Log.Finest("Key=" + (int)e.KeyCode + " -> " + (m_text?.Text ?? string.Empty));
        }

        //	ESC
        if (e.KeyCode == Keys.Escape)
        {
            if (m_text is not null)
            {
                m_text.Text = m_initialText;
            }
        }

        //	Java's `else if (e.getKeyChar() == KeyEvent.CHAR_UNDEFINED) return;` has no WinForms counterpart: a
        //	KeyEventArgs always carries a defined key code (see the type remarks).
    }

    /// <summary>Focus gained — nothing, as in Java (Java <c>focusGained</c>).</summary>
    /// <param name="e">the event arguments (Java's <c>FocusEvent</c> has no WinForms counterpart).</param>
    public void FocusGained(EventArgs e) => _ = e;

    /// <summary>Focus lost: data binding to the grid controller (Java <c>focusLost</c>).</summary>
    /// <param name="e">the event arguments (Java's <c>FocusEvent</c> has no WinForms counterpart).</param>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        m_setting = true;
        try
        {
            var clear = m_text?.Text ?? string.Empty;
            if (clear.Length > m_fieldLength)
            {
                clear = clear[..m_fieldLength];
            }

            FireVetoableChange(m_columnName, m_oldText, clear);
        }
        catch (PropertyVetoException)
        {
            //	Java's empty catch: a vetoing listener keeps the previous value.
        }

        m_setting = false;
    }

    /// <summary>
    /// Empty in Java too (a leftover <c>TODO</c>): the file editor dispatches the value through the vetoable change instead
    /// of publishing it.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => _ = m_vetoableChangeListeners.Remove(listener);

    /// <summary>Gets the control name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the control name (Java <c>setName</c>).</summary>
    /// <param name="columnName">the column name.</param>
    public void SetName(string? columnName) => Name = columnName;

    /// <summary>Sets the font; forwards it to the text field (Java <c>setFont</c>, required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font)
    {
        base.Font = font;
        if (m_text is not null)
        {
            m_text.Font = font;
        }
    }

    /// <summary>Sets the border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public new void SetBorder(Border? border) => base.SetBorder(border);

    /// <summary>Raises the vetoable-change event (Java <c>fireVetoableChange</c>).</summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the old value.</param>
    /// <param name="newValue">the new value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners)
        {
            listener.VetoableChange(evt);
        }
    }

    /// <summary>Raises the action event to the registered listeners (Java's <c>m_text.addActionListener</c> on ENTER).</summary>
    private void FireActionPerformed()
    {
        foreach (var listener in m_actionListeners)
        {
            listener(this, EventArgs.Empty);
        }
    }

    /// <summary>Handles the chooser button (Java <c>m_button.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, m_button);
    }

    /// <summary>Forwards the text field's key-down to <see cref="KeyPressed"/> (Java <c>m_text.addKeyListener(this)</c>).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyPressed(e);
    }

    /// <summary>Forwards the text field's key-press to <see cref="KeyTyped"/> (Java <c>m_text.addKeyListener(this)</c>).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyPress(object? sender, KeyPressEventArgs e)
    {
        _ = sender;
        KeyTyped(e);
    }

    /// <summary>
    /// Forwards the text field's key-up to <see cref="KeyReleased"/> and raises the registered action listeners on ENTER
    /// (Java's text-field action).
    /// </summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyUp(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
        if (e.KeyCode == Keys.Enter)
        {
            FireActionPerformed();
        }
    }

    /// <summary>Forwards the text field's focus gain to <see cref="FocusGained"/> (Java <c>m_text.addFocusListener(this)</c>).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextEnter(object? sender, EventArgs e)
    {
        _ = sender;
        FocusGained(e);
    }

    /// <summary>Forwards the text field's focus loss to <see cref="FocusLost"/> (Java <c>m_text.addFocusListener(this)</c>).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextLeave(object? sender, EventArgs e)
    {
        _ = sender;
        FocusLost(e);
    }
}
