using System.Globalization;
using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Account editor: a read-only text field showing the account combination (valid combination), a button that opens
/// <see cref="VAccountDialog"/>, and the change-log popup. The field also resolves a typed alias/combination on ENTER and on
/// focus loss. Port of <c>org.compiere.grid.ed.VAccount</c> (503 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/> (the sibling editors' stand-in): Java's <c>BorderLayout</c> becomes docking
/// (text field <see cref="DockStyle.Fill"/>, button <see cref="DockStyle.Right"/>), with the fill control added first so the
/// docked edge keeps its space.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/>; <c>CButton</c> → the ported <see cref="CButton"/> (Java's
/// read-write/mandatory state); <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; the Java inner class
/// <c>VAccount_mouseAdapter</c> becomes the nested <c>VAccount_mouseAdapter</c> subscribed to
/// <see cref="Control.MouseClick"/>, <c>SwingUtilities.isRightMouseButton</c> → <see cref="MouseEventArgs.Button"/> and
/// <c>popupMenu.show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control?,int,int)"/>.</item>
/// <item><c>LookAndFeel.installBorder</c> → <see cref="BorderSupport"/>; <c>setPreferredSize</c> → the stored size returned
/// from <see cref="GetPreferredSize"/> (a WinForms control's preferred size is read-only); <c>setMargin(Insets)</c> →
/// <see cref="Control.Padding"/>; <c>setFocusable</c> → <see cref="Control.TabStop"/>.</item>
/// <item><c>Env.getImageIcon("Account10.gif")</c> → a Font Awesome glyph through <see cref="AIcon"/> (the port ships no GIF
/// resources); <see cref="AIcon"/> declares no account glyph and is not modified, so the code point is declared in
/// <see cref="AccountGlyph"/> (the <c>VLocationDialog.OnlineGlyph</c> precedent).</item>
/// <item><c>setToolTipText(String)</c> → <see cref="ToolTip.SetToolTip"/> (a WinForms <see cref="TextBox"/> has no tooltip
/// property); <c>setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c>/<c>getDefaultCursor()</c> →
/// <see cref="Cursors.WaitCursor"/>/<see cref="Cursors.Default"/>.</item>
/// <item><c>addActionListener(this)</c> on the text field → the <see cref="Control.KeyDown"/> handler for <c>ENTER</c> calling
/// <see cref="ActionPerformed"/>, because a WinForms text box has no action event (the substitution
/// <see cref="VString"/> documents). Java's <c>FocusListener</c> pair becomes the <see cref="Control.GotFocus"/>/
/// <see cref="Control.LostFocus"/> events calling the same-named Java methods.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>: WinForms
/// events carry neither an action command nor a source, so both are parameters; Java's <c>e.getSource() == m_text</c> becomes
/// then <see cref="object.ReferenceEquals"/>. A <see cref="CMenuItem"/> is a <see cref="ToolStripMenuItem"/>, not a
/// <see cref="Control"/>, so the change-log item's click passes <see langword="null"/> as source — exactly the outcome of
/// Java's source test for that item.</item>
/// <item><c>MAccountLookup</c> → the ported <see cref="MAccountLookup"/> (model/lookup layer); <c>MRole.getDefault()</c> and
/// the <c>SQL_*</c> flags → the ported <see cref="MRole"/> and its booleans.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>
/// with the positional parameter list, a <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/> (JDBC's
/// nullable coercion); <c>DB.close</c> → the <c>using</c> declarations. <c>setInt</c>/<c>setString</c> → the parameter array;
/// <c>text.toUpperCase()</c> → <see cref="string.ToUpperInvariant"/> (the Java call is locale-sensitive, the port is not).</item>
/// <item><c>VAccountDialog</c> is ported: Java's constructor shows the modal dialog and blocks; the ported dialog is shown with
/// <see cref="Form.ShowDialog()"/>, which is the same blocking contract.</item>
/// <item><c>fireVetoableChange</c>/<c>VetoableChangeSupport</c> → an explicit listener list raised through
/// <see cref="PropertyChangeEvent"/> (the sibling editors' idiom); a listener may still reject the change with
/// <see cref="PropertyVetoException"/>.</item>
/// <item><c>RecordInfo.addMenu</c> takes the ported <see cref="AppsAction.ActionListenerHandler"/>; the change-log command
/// arrives at <see cref="ActionPerformed"/>, where Java compared <c>e.getActionCommand()</c>.</item>
/// <item><c>dispose()</c> (Java nulls the fields) → a <see cref="Control.Dispose(bool)"/> override that clears them.</item>
/// <item><c>addValueChangeListener</c> is an empty method in Java (a leftover <c>TODO</c>) and stays empty, documented rather
/// than invented.</item>
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose, as
/// <c>VString</c> does, so a <see cref="CEditor"/> cast reaches this class's <see cref="SetValue(object?)"/>/
/// <see cref="GetValue"/> rather than a base-control member.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET); Java's
/// <c>final</c> on the class is not carried over (the port's editors are subclassable).</item>
/// </list>
/// </remarks>
public class VAccount : CPanel, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -4177614835777620089L;

    /// <summary>
    /// The Font Awesome <c>fa-book</c> code point used in place of Java's <c>images/Account10.gif</c> (port-only constant;
    /// <see cref="AIcon"/> declares no account glyph and is not modified).
    /// </summary>
    private const char AccountGlyph = '\uf02d';

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VAccount));

    /// <summary>The text field (Java <c>m_text</c>).</summary>
    private CTextField? m_text = new(VLookup.DISPLAY_LENGTH);

    /// <summary>The dialog button (Java <c>m_button</c>).</summary>
    private CButton? m_button = new();

    /// <summary>The account lookup (Java <c>m_mAccount</c>).</summary>
    private MAccountLookup? m_mAccount;

    /// <summary>The current value (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>The dialog title (Java <c>m_title</c>).</summary>
    private readonly string? m_title;

    /// <summary>The window number, used for the context lookups (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The column name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

    /// <summary>The grid field (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>Guards the text resolution against re-entry (Java <c>m_cmdTextRunning</c>).</summary>
    private bool m_cmdTextRunning;

    /// <summary>The field tooltip (the WinForms counterpart of Java's <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Registered vetoable-change listeners (replaces Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (Java forwards them to the text field).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>
    /// Creates the account editor (Java <c>VAccount(String, boolean, boolean, boolean, MAccountLookup, String)</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="mAccount">the account lookup.</param>
    /// <param name="title">the dialog title.</param>
    public VAccount(string columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        MAccountLookup mAccount, string? title)
    {
        var text = m_text!;
        var button = m_button!;

        Name = columnName;
        m_columnName = columnName;
        m_mAccount = mAccount;
        m_title = title;
        //
        //	Java: LookAndFeel.installBorder(this, "TextField.border"); setLayout(new BorderLayout()).
        BorderSupport.Apply(this, BorderFactory.CreateLineBorder(global::Adempiere.Plaf.AdempierePLAF.GetSecondary2()));
        //	Size.
        m_preferredSize = text.GetPreferredSize(Size.Empty);		//	causes r/o to be the same length
        var height = m_preferredSize.Height;

        //	***	Button & Text	***
        text.SetBorder(null);
        //	Java: m_text.addActionListener(this) — a WinForms text box fires no action event, so ENTER is handled here.
        text.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                RaiseActionListeners();
                ActionPerformed(string.Empty, text);
            }
        };
        //	Java: m_text.addFocusListener(this).
        text.GotFocus += (_, _) => FocusGained(EventArgs.Empty);
        text.LostFocus += (_, _) => FocusLost(EventArgs.Empty);
        text.Font = AdempierePLAF.GetFont_Field();
        text.ForeColor = AdempierePLAF.GetTextColor_Normal();
        text.MouseClick += new VAccount_mouseAdapter(this).MouseClicked;

        button.Image = AIcon.GetIcon(AccountGlyph, 10);
        button.Padding = Padding.Empty;		//	Java: setMargin(new Insets(0, 0, 0, 0))
        button.Size = new Size(height, height);
        button.Click += (_, _) => ActionPerformed(string.Empty, button);
        button.TabStop = false;			//	Java: setFocusable(false)

        //	Layout (Java: this.add(m_text, BorderLayout.CENTER); this.add(m_button, BorderLayout.EAST)).
        Controls.Add(text);
        text.Dock = DockStyle.Fill;
        Controls.Add(button);
        button.Dock = DockStyle.Right;

        //	Editable.
        SetReadWrite(!isReadOnly && isUpdateable);
        SetMandatory(mandatory);
    }	//	VAccount

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize == Size.Empty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>
    /// Releases the Java-parity fields (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_mAccount = null;
            m_toolTip.Dispose();
        }

        base.Dispose(disposing);
    }   //  dispose

    /// <summary>
    /// Mouse listener of the text field (Java <c>VAccount_mouseAdapter</c>): a right click shows the change-log popup.
    /// </summary>
    private sealed class VAccount_mouseAdapter
    {
        /// <summary>The editor this adapter serves (Java <c>m_adaptee</c>).</summary>
        private readonly VAccount m_adaptee;

        /// <summary>Creates the adapter (Java <c>VAccount_mouseAdapter(VAccount)</c>).</summary>
        /// <param name="adaptee">the editor.</param>
        public VAccount_mouseAdapter(VAccount adaptee) => m_adaptee = adaptee;

        /// <summary>Handles the click (Java <c>mouseClicked</c>).</summary>
        /// <param name="sender">the text field.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	popup menu.
            if (e.Button == MouseButtons.Right)
            {
                m_adaptee.m_popupMenu.Show(sender as Control ?? m_adaptee, e.Location);
            }
        }	//	mouseClicked
    }

    /// <summary>Enables/disables the button and text field (Java <c>setReadWrite</c>).</summary>
    /// <param name="value">whether the field is read-write.</param>
    public void SetReadWrite(bool value)
    {
        m_button?.SetReadWrite(value);
        m_text?.SetReadWrite(value);
        if (m_button is not null && m_button.Visible != value)
        {
            m_button.Visible = value;
        }

        SetBackground(false);
    }	//	setReadWrite

    /// <summary>Whether the field is read-write (Java <c>isReadWrite</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsReadWrite() => m_button?.IsReadWrite() ?? false;

    /// <summary>Sets the mandatory state and the background (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether the field is mandatory.</param>
    public void SetMandatory(bool mandatory)
    {
        m_button?.SetMandatory(mandatory);
        SetBackground(false);
    }	//	setMandatory

    /// <summary>Whether the field is mandatory (Java <c>isMandatory</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsMandatory() => m_button?.IsMandatory() ?? false;

    /// <summary>Sets the text field background (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color)
    {
        if (m_text is not null)
        {
            m_text.BackColor = color;
        }
    }	//	setBackground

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
    }   //  setBackground

    /// <summary>Sets the text field foreground (Java <c>setForeground</c>).</summary>
    /// <param name="fg">the colour.</param>
    public void SetForeground(Color fg)
    {
        if (m_text is not null)
        {
            m_text.ForeColor = fg;
        }
    }   //  setForeground

    /// <summary>
    /// Sets the editor value (Java <c>setValue</c>): the valid-combination id is resolved through
    /// <see cref="MAccountLookup.GetDisplay"/> and its description becomes the tooltip.
    /// </summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value)
    {
        var text = m_text;
        var account = m_mAccount;
        if (text is null || account is null)
        {
            return;
        }

        m_value = value;
        text.Text = account.GetDisplay(value) ?? string.Empty;	//	loads value
        m_toolTip.SetToolTip(text, account.GetDescription());
    }	//	setValue

    /// <summary>Requests the focus (Java <c>requestFocus</c>).</summary>
    public void RequestFocus() => _ = m_text?.Focus();

    /// <summary>Reacts to a field property change (Java <c>propertyChange</c>).</summary>
    /// <param name="evt">the property-change event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }   //  propertyChange

    /// <summary>Returns the editor value (Java <c>getValue</c>): the lookup's <c>C_ValidCombination_ID</c>.</summary>
    /// <returns>the value.</returns>
    public object? GetValue() => m_mAccount?.C_ValidCombination_ID ?? 0;

    /// <summary>Returns the displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text?.Text ?? string.Empty;

    /// <summary>
    /// Handles the change-log command, the button and ENTER on the text field (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command, or <see cref="string.Empty"/> for the field/button.</param>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            if (m_mField is not null)
            {
                RecordInfo.Start(m_mField);
            }

            return;
        }

        if (ReferenceEquals(source, m_text))
        {
            CmdText();
        }
        else
        {
            CmdButton();
        }
    }	//	actionPerformed

    /// <summary>Button — starts the dialog (Java <c>cmd_button</c>).</summary>
    private void CmdButton()
    {
        Cursor = Cursors.WaitCursor;
        var C_AcctSchema_ID = GetContextAsInt(m_WindowNo, "C_AcctSchema_ID", false);
        //	Try to get C_AcctSchema_ID from global context - teo_sarca BF [ 1830531 ]
        if (C_AcctSchema_ID <= 0)
        {
            C_AcctSchema_ID = Env.GetContextAsInt(Env.GetCtx(), "$C_AcctSchema_ID");
        }

        using var dialog = new VAccountDialog(FindForm(), m_title, m_mAccount!, C_AcctSchema_ID);
        //	Java's constructor disposes the dialog when the account window cannot be loaded; the port keeps that, so the
        //	caller must not try to show it (a disposed form cannot be shown).
        if (!dialog.IsDisposed)
        {
            _ = dialog.ShowDialog();
        }

        Cursor = Cursors.Default;
        //
        var newValue = dialog.GetValue();
        //	if (newValue == null)
        //		return;

        //	set & redisplay
        SetValue(newValue);

        //	Data Binding
        try
        {
            FireVetoableChange(m_columnName, null, newValue);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto here too.
        }
    }	//	cmd_button

    /// <summary>Text — tries to find the alias or combination and otherwise starts the dialog (Java <c>cmd_text</c>).</summary>
    private void CmdText()
    {
        if (m_cmdTextRunning)
        {
            return;
        }

        m_cmdTextRunning = true;

        var text = m_text?.Text ?? string.Empty;
        log.Info("Text=" + text);
        if (text.Length == 0 || string.Equals(text, "%", StringComparison.Ordinal))
        {
            CmdButton();
            m_cmdTextRunning = false;
            return;
        }

        if (!text.EndsWith('%'))
        {
            text += "%";
        }

        //
        var sql = "SELECT C_ValidCombination_ID FROM C_ValidCombination "
            + "WHERE C_AcctSchema_ID=?"
            + " AND (UPPER(Alias) LIKE ? OR UPPER(Combination) LIKE ?)";
        sql = MRole.GetDefault().AddAccessSQL(sql,
            "C_ValidCombination", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var C_AcctSchema_ID = GetContextAsInt(m_WindowNo, "C_AcctSchema_ID", false);
        //
        var C_ValidCombination_ID = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                new object?[] { C_AcctSchema_ID, text.ToUpperInvariant(), text.ToUpperInvariant() }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                C_ValidCombination_ID = JdbcRead.GetInt(rs, 0);
                if (rs.Read())		//	only one
                {
                    C_ValidCombination_ID = 0;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	We have a Value
        if (C_ValidCombination_ID > 0)
        {
            var newValue = C_ValidCombination_ID;

            //	set & redisplay
            SetValue(newValue);

            //	Data Binding
            try
            {
                FireVetoableChange(m_columnName, null, newValue);
            }
            catch (PropertyVetoException)
            {
                //	Java swallows the veto here too.
            }
        }
        else
        {
            CmdButton();
        }

        m_cmdTextRunning = false;
    }	//	cmd_text

    /// <summary>Registers an action listener (Java <c>addActionListener</c>, forwarded to the text field).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>Raises the registered action listeners (Java's text-field action event on ENTER).</summary>
    private void RaiseActionListeners()
    {
        foreach (var listener in m_actionListeners)
        {
            listener(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Set the field/window number for the context lookups and register the change-log menu (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        if (mField is not null)
        {
            m_WindowNo = mField.GetWindowNo();
        }

        m_mField = mField;
        if (m_mField is not null)
        {
            _ = RecordInfo.AddMenu((_, _) => ActionPerformed(RecordInfo.CHANGE_LOG_COMMAND, null), m_popupMenu);
        }
    }   //  setField

    /// <summary>Gets the grid field (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString() => "VAccount[" + m_value + "]";	//	toString

    /// <summary>Empty, as in Java (Java <c>focusGained</c>).</summary>
    /// <param name="e">the event.</param>
    public void FocusGained(EventArgs e)
    {
        _ = e;
    }

    /// <summary>
    /// Resolves the typed text when the focus is lost (Java <c>focusLost</c>): if the text differs from the displayed
    /// account, the alias/combination lookup runs.
    /// </summary>
    /// <param name="e">the event.</param>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        var text = m_text;
        var account = m_mAccount;
        if (text is null)
        {
            return;		//	Java: already disposed (arhipac: teo_sarca)
        }

        //	New text
        var newText = text.Text ?? string.Empty;
        //	Actual text
        var actualText = account?.GetDisplay(m_value) ?? string.Empty;
        //	If text was modified, try to resolve the valid combination
        if (!string.Equals(newText, actualText, StringComparison.Ordinal))
        {
            CmdText();
        }
    }

    /// <summary>
    /// Empty in Java too (a leftover <c>TODO</c>): the account editor dispatches the value instead of publishing it.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Registers a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => _ = m_vetoableChangeListeners.Remove(listener);

    /// <summary>Gets the control name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the control name (Java <c>setName</c>).</summary>
    /// <param name="columnName">the column name.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>Sets the font (Java <c>setFont</c>, required by <see cref="VEditor"/>); forwards it to the text field.</summary>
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
    public new void SetBorder(Border? border) => BorderSupport.Apply(this, border);

    /// <summary>
    /// Returns a window context value as an integer (Java <c>Env.getContextAsInt(Properties, int, String, boolean)</c>):
    /// the ported <see cref="Env"/> only exposes the string context reader for a window, so the parse is done here.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <param name="onlyWindow">whether only the window (not the global/default) context is searched.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(int windowNo, string context, bool onlyWindow)
    {
        var value = Env.GetContext(Env.GetCtx(), windowNo, context, onlyWindow);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    /// <summary>
    /// Raises the vetoable-change event (Java <c>fireVetoableChange</c>).
    /// </summary>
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
}	//	VAccount
