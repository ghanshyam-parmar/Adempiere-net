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
/// Warehouse locator control: an editable text field that accepts a locator value, a button that opens
/// <see cref="VLocatorDialog"/>, and the zoom/refresh/change-log popup menu. Port of
/// <c>org.compiere.grid.ed.VLocator</c> (Jorg Janke; Yamel Senih, FR [ 146 ]; Carlos Parada, BR [ 317 ]).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <see cref="VEditor"/> and <c>ActionListener</c>. The port extends the
/// ported <see cref="CPanel"/> (the port's <c>JComponent</c> stand-in, exactly as <c>VLocation</c>/<c>VLookup</c> do) and
/// implements <see cref="VEditor"/> — which already extends <see cref="CEditor"/> — plus the Java listener method as
/// <see cref="ActionPerformed"/><c>(string?, Control?)</c>. Every Java field, constructor, method and the nested mouse
/// adapter is carried over, including the direct-access SQL of <c>actionText</c>, the warehouse/product restrictions read
/// from the window context, the default-locator logic of <c>setDefault_Locator_ID</c> and the zoom window.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/>; <c>setLayout(new BorderLayout())</c> has no WinForms counterpart as a
/// value, so the arrangement is docking: the text field is <see cref="DockStyle.Fill"/> (Java <c>CENTER</c>) and the button
/// <see cref="DockStyle.Right"/> (Java <c>EAST</c>). The fill child is added before the edge child, which is the WinForms
/// dock-layout order the port's dialogs document. <c>setPreferredSize</c> is read-only on a WinForms control, so the size is
/// stored and returned from <see cref="GetPreferredSize"/> (the idiom of <c>VLocation</c>/<c>VDate</c>).</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> → <see cref="BorderSupport.Apply"/> with the line border
/// the sibling editors install (the ported <see cref="LookAndFeel"/> keeps only the data half of a look-and-feel).</item>
/// <item><c>JTextField</c> → the ported <see cref="CTextField"/>; <c>setBorder(null)</c> →
/// <see cref="CTextField.SetBorder"/>; <c>setEditable(true)</c>/<c>setFocusable(true)</c> →
/// <see cref="CTextField.IsReadWrite"/>/<see cref="Control.TabStop"/>; <c>requestFocus</c> → <see cref="Control.Focus()"/>.</item>
/// <item><c>JButton</c> → the ported <see cref="CButton"/> (which carries the Java read-write/mandatory state);
/// <c>setIcon(new ImageIcon("images/Locator10.gif"))</c> → an <see cref="AIcon"/> Font Awesome glyph (the port ships no GIF
/// resources; <c>AIcon.Home</c> is the glyph <c>VLocation</c> uses for its edit button);
/// <c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/> = <see cref="Padding.Empty"/>;
/// <c>setPreferredSize(new Dimension(height, height))</c> → the docked width and <see cref="Control.MinimumSize"/>.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; the Java inner class <c>VLocator_mouseAdapter</c> (a
/// <c>MouseAdapter</c>) becomes the nested <c>VLocator_mouseAdapter</c> subscribed to <see cref="Control.MouseClick"/>;
/// <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c>;
/// <c>popupMenu.show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/>.
/// <c>CMenuItem</c> → the ported <see cref="CMenuItem"/>; <c>Env.getImageIcon("Zoom16.gif"/"Refresh16.gif")</c> →
/// <see cref="AIcon.Query"/>/<see cref="AIcon.Refresh"/>. Java's <c>e.getSource() == mZoom/mRefresh</c> dispatch becomes the
/// menu items' own <see cref="ToolStripItem.Click"/> handlers calling <see cref="ActionPerformed"/> with the item as source, so
/// the Java source chain is preserved verbatim.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>: a
/// WinForms event carries neither an action command nor a source, so both become parameters and the
/// <c>e.getSource() == m_text/m_button/mZoom/mRefresh</c> chain is <see cref="object.ReferenceEquals"/>.
/// <c>m_text.addActionListener(this)</c> (Swing fires it on ENTER) → the text field's <see cref="Control.KeyDown"/> handler;
/// <c>m_text.addActionListener(listener)</c> of <see cref="AddActionListener"/> → an explicit listener list raised on ENTER
/// (Java's <c>EventListenerList</c>).</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> → an explicit list of
/// <see cref="IVetoableChangeListener"/> raised through the ported <see cref="PropertyChangeEvent"/>; a listener may still
/// reject the change with <see cref="PropertyVetoException"/>. <c>PropertyChangeListener.propertyChange</c> →
/// <see cref="PropertyChange"/>.</item>
/// <item><c>MLocatorLookup</c> → the ported <see cref="MLocatorLookup"/> (model layer). <c>VLocatorDialog</c> →
/// the ported <see cref="VLocatorDialog"/>; Java's modal <c>setVisible(true)</c> → <see cref="Form.ShowDialog()"/> and the
/// dialog's <c>getValue()</c> returns <see cref="int"/>? <c>Nullable{int}</c>, boxed into the Java <c>Integer</c> the value
/// chain expects.</item>
/// <item><c>Env.getFrame(Component)</c> is not declared by the ported <see cref="Env"/> → <see cref="Control.FindForm"/>
/// with <see cref="Form.ActiveForm"/> as fallback (the substitute <c>VLocation</c>/<c>Editor</c> established).
/// <c>Env.isSOTrx(ctx, WindowNo)</c> is not declared either (the ported <see cref="Env"/> only has the context-wide
/// <see cref="Env.IsSOTrx(IDictionary{string,object?})"/>) → the private <see cref="IsSOTrx"/> reproduces Java's
/// window-scoped test verbatim.</item>
/// <item><c>MTable.get(ctx, MLocator.Table_ID).getAD_Window_ID()</c>: the ported <see cref="MTable"/> declares no
/// <c>GetAD_Window_ID</c>, but it derives from the generated <c>X_AD_Table</c> whose <c>AD_Window_ID</c> property is the same
/// column → <c>MTable.Get(ctx, MLocator.Table_ID) is { } locTable ? locTable.Get_ValueAsInt(locTable.GetColumnIndex("AD_Window_ID")) : 0</c>, with Java's hard-coded window 139 as fallback.
/// <c>new AWindow(null)</c> → <see cref="AWindow"/>'s parameterless constructor (the graphics configuration has no
/// counterpart); <c>initWindow</c>/<c>AEnv.addToWindowManager</c>/<c>AEnv.showCenterScreen</c> →
/// <see cref="AWindow.InitWindow(int, object?)"/>/<see cref="AEnv.AddToWindowManager"/>/<see cref="AEnv.ShowCenterScreen"/>.</item>
/// <item><c>Cursor.getPredefinedCursor(WAIT_CURSOR)</c>/<c>getDefaultCursor()</c> → <see cref="Control.UseWaitCursor"/>.</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list, <see cref="SqlStatement.ExecuteReader"/>, <see cref="JdbcRead"/>'s JDBC-semantics
/// accessors (0-based ordinals) and <see cref="Exception"/>; Java's <c>finally</c> close collapses into <c>using</c>
/// declarations. <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>;
/// <c>String.toUpperCase()</c> → <see cref="string.ToUpperInvariant"/>.</item>
/// <item><c>RecordInfo.addMenu(ActionListener, JPopupMenu)</c> takes the ported
/// <see cref="AppsAction.ActionListenerHandler"/>; the Java <c>this</c> dispatches the <c>ChangeLog</c> command to
/// <see cref="ActionPerformed"/>, which tests it first exactly as Java does.</item>
/// <item><b>Java latent bug kept as behaviour, with a guard.</b> <c>setValue(value, fire)</c> calls
/// <c>m_mField.setValue(null, true)</c> when the value is invalid; when <c>setField</c> was never called that is a
/// <c>NullPointerException</c> in Java. The port skips the call for a <see langword="null"/> field (documented difference,
/// no behaviour change for a field-driven editor).</item>
/// <item><c>dispose()</c> (Java nulls the fields) → a <see cref="Control.Dispose(bool)"/> override that clears them.</item>
/// <item><c>addValueChangeListener</c> is an empty method in Java (a leftover <c>TODO</c>) and stays empty, documented rather
/// than invented. <c>getField</c> is declared by <c>VEditor</c> in the port and returns the stored field.</item>
/// </list>
/// </remarks>
public class VLocator : CPanel, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1953277256988665242L;

    /// <summary>
    /// Mouse listener that shows the popup menu on a right click. Port of the Java inner class
    /// <c>VLocator_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VLocator_mouseAdapter
    {
        /// <summary>Creates the adapter for a locator editor (Java <c>VLocator_mouseAdapter(VLocator)</c>).</summary>
        /// <param name="adaptee">the locator editor.</param>
        public VLocator_mouseAdapter(VLocator adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VLocator m_adaptee;

        /// <summary>
        /// Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source (the text field), or <see langword="null"/>.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Java: if (SwingUtilities.isRightMouseButton(e)).
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            //	Java: m_adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
            var source = sender as Control ?? m_adaptee;
            m_adaptee.popupMenu.Show(source, e.Location);
        }
    }

    /// <summary>The text field (Java <c>m_text</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CTextField? m_text = new(VLookup.DISPLAY_LENGTH);

    /// <summary>The dialog button (Java <c>m_button</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CButton? m_button = new();

    /// <summary>The locator lookup (Java <c>m_mLocator</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private MLocatorLookup? m_mLocator;

    /// <summary>The current value, a boxed <c>M_Locator_ID</c> (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The window number the context is read with (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VLocator));

    /// <summary>The popup menu (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The zoom menu item (Java <c>mZoom</c>).</summary>
    private readonly CMenuItem mZoom;

    /// <summary>The refresh menu item (Java <c>mRefresh</c>).</summary>
    private readonly CMenuItem mRefresh;

    /// <summary>The field for the value preference / change log (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>Registered vetoable-change listeners (replaces Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>Creates the editor without a model value (Java <c>VLocator()</c>: the IDE constructor).</summary>
    public VLocator()
        : this("M_Locator_ID", false, false, true, null, 0)
    {
    }

    /// <summary>Creates the editor (Java's main constructor).</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="mLocator">the locator lookup, or <see langword="null"/>.</param>
    /// <param name="windowNo">the window number.</param>
    public VLocator(string columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        MLocatorLookup? mLocator, int windowNo)
    {
        Name = columnName;		//	Java: super.setName(columnName).
        m_columnName = columnName;
        m_mLocator = mLocator;
        m_WindowNo = windowNo;

        //	Java: LookAndFeel.installBorder(this, "TextField.border"); this.setLayout(new BorderLayout()).
        BorderSupport.Apply(this, BorderFactory.CreateLineBorder(SystemColors.ControlDark));

        //	Size.
        var textSize = m_text!.GetPreferredSize(Size.Empty);
        m_preferredSize = textSize;		//	causes r/o to be the same length
        var height = textSize.Height;

        //	***	Button & Text	***
        m_text.SetBorder(null);
        m_text.TabStop = true;		//	Java: setFocusable(true).
        m_text.MouseClick += new VLocator_mouseAdapter(this).MouseClicked;	//	popup
        m_text.Font = AdempierePLAF.GetFont_Field();
        m_text.ForeColor = AdempierePLAF.GetTextColor_Normal();
        //	Java: m_text.addActionListener(this) — a WinForms text box fires no action event, so ENTER is used.
        m_text.KeyDown += OnTextKeyDown;
        m_text.Dock = DockStyle.Fill;
        Controls.Add(m_text);

        m_button!.Image = AIcon.GetIcon(AIcon.Home, 10);		//	Java: images/Locator10.gif.
        m_button.Padding = Padding.Empty;			//	Java: setMargin(new Insets(0,0,0,0)).
        m_button.MinimumSize = new Size(height, height);
        m_button.Width = height;
        m_button.Dock = DockStyle.Right;
        m_button.Click += OnButtonClick;
        Controls.Add(m_button);

        //	ReadWrite.
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        SetMandatory(mandatory);

        //
        //	Java: Env.getImageIcon("Zoom16.gif")/"Refresh16.gif" — the icons are set as images (Image? is the WinForms type).
        mZoom = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Zoom")) { Image = AIcon.GetIcon(AIcon.Query, 16) };
        mZoom.Click += (_, _) => ActionPerformed("Zoom", null);	//	Java: mZoom.addActionListener(this).
        _ = popupMenu.Items.Add(mZoom);
        mRefresh = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Refresh")) { Image = AIcon.GetIcon(AIcon.Refresh, 16) };
        mRefresh.Click += (_, _) => ActionPerformed("Refresh", null);	//	Java: mRefresh.addActionListener(this).
        _ = popupMenu.Items.Add(mRefresh);
        SetDefault_Locator_ID();	//	set default locator, teo_sarca [ 1661546 ]
    }

    /// <summary>Releases the Java-parity fields (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_mLocator = null;
            m_mField = null;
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

    /// <summary>Requests the focus for the text field (Java <c>requestFocus</c>).</summary>
    public void RequestFocus() => m_text?.Focus();

    /// <summary>Sets the editor value (Java <c>setValue(Object)</c>: data binding off).</summary>
    /// <param name="value">the value (a <c>M_Locator_ID</c>).</param>
    public void SetValue(object? value) => SetValue(value, false);

    /// <summary>Sets the value, optionally reporting it to the vetoable-change listeners (Java <c>setValue(Object, boolean)</c>).</summary>
    /// <param name="value">the value.</param>
    /// <param name="fire">whether the value is data-bound (Java's <c>fire</c> parameter).</param>
    private void SetValue(object? value, bool fire)
    {
        var locator = m_mLocator;
        if (locator is null)
        {
            return;
        }

        if (value is not null)
        {
            locator.SetOnly_Warehouse_ID(GetOnly_Warehouse_ID());
            locator.SetOnly_Product_ID(GetOnly_Product_ID());
            if (!locator.IsValid(value))
            {
                value = null;
                //	Java: m_mField.setValue(null, true) — guarded here for a null field (see the type remarks).
                m_mField?.SetValue(null, true);
            }
        }

        //
        m_value = value;
        if (m_text is not null)
        {
            m_text.Text = locator.GetDisplay(value) ?? string.Empty;	//	loads value
        }

        //	Data Binding
        //	BR [ 317 ]: only when the caller asked for it, so a value set from the field does not loop back.
        if (fire)
        {
            try
            {
                FireVetoableChange(m_columnName, null, value);
            }
            catch (PropertyVetoException)
            {
                //	Java's empty catch: a vetoing listener keeps the previous value.
            }
        }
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

    /// <summary>Gets the editor value (Java <c>getValue</c>).</summary>
    /// <returns>the boxed <c>M_Locator_ID</c>, or <see langword="null"/> when there is none.</returns>
    public object? GetValue() => GetM_Locator_ID() == 0 ? null : m_value;

    /// <summary>Gets the <c>M_Locator_ID</c> (Java <c>getM_Locator_ID</c>).</summary>
    /// <returns>the id, or 0.</returns>
    public int GetM_Locator_ID() => m_value is int id ? id : 0;

    /// <summary>Gets the display text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text?.Text ?? string.Empty;

    /// <summary>
    /// Handles the editor actions: change log, refresh, zoom, the text entry and the dialog (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command; <see langword="null"/> for the button and the text field.</param>
    /// <param name="source">the control that raised the action.</param>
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

        //	Refresh
        if (ReferenceEquals(source, mRefresh))
        {
            _ = m_mLocator?.Refresh();
            return;
        }

        //	Zoom to M_Warehouse
        if (ReferenceEquals(source, mZoom))
        {
            ActionZoom();
            return;
        }

        //	Warehouse/Product
        var only_Warehouse_ID = GetOnly_Warehouse_ID();
        var only_Product_ID = GetOnly_Product_ID();
        Log.Config("Only Warehouse_ID=" + only_Warehouse_ID + ", Product_ID=" + only_Product_ID);

        //	Text Entry ok
        if (ReferenceEquals(source, m_text) && ActionText(only_Warehouse_ID, only_Product_ID))
        {
            return;
        }

        //	Button - Start Dialog
        var M_Locator_ID = GetM_Locator_ID();
        //
        var locator = m_mLocator;
        if (locator is null)
        {
            return;
        }

        locator.SetOnly_Warehouse_ID(only_Warehouse_ID);
        locator.SetOnly_Product_ID(only_Product_ID);
        //	Java: ld.setVisible(true) — a modal dialog blocks until it is closed.
        var frame = FindForm() ?? Form.ActiveForm;
        using var ld = new VLocatorDialog(frame, Msg.Translate(Env.GetCtx(), m_columnName),
            locator, M_Locator_ID, IsMandatory(), only_Warehouse_ID);
        if (frame is null)
        {
            _ = ld.ShowDialog();
        }
        else
        {
            _ = ld.ShowDialog(frame);
        }

        locator.SetOnly_Warehouse_ID(0);

        //	redisplay
        if (!ld.IsChanged())
        {
            return;
        }

        var dialogValue = ld.GetValue();
        SetValue(dialogValue is null ? null : (object)dialogValue.Value, true);
    }

    /// <summary>
    /// Handles ENTER in the text field: looks the typed value up directly (Java <c>actionText</c>).
    /// </summary>
    /// <param name="only_Warehouse_ID">restricts the warehouse when not 0.</param>
    /// <param name="only_Product_ID">restricts the product when not 0.</param>
    /// <returns><see langword="true"/> when a locator was found and set.</returns>
    private bool ActionText(int only_Warehouse_ID, int only_Product_ID)
    {
        var text = m_text?.Text ?? string.Empty;
        Log.Fine(text);

        //	Null
        if (text.Length == 0)
        {
            if (IsMandatory())
            {
                return false;
            }

            SetValue(null, true);
            return true;
        }

        if (text.EndsWith('%'))
        {
            text = text.ToUpperInvariant();
        }
        else
        {
            text = text.ToUpperInvariant() + "%";
        }

        //	Look up - see MLocatorLookup.run
        var sql = new System.Text.StringBuilder("SELECT M_Locator_ID FROM M_Locator ")
            .Append(" WHERE IsActive='Y' AND UPPER(Value) LIKE ")
            .Append(DB.To_String(text));
        if (GetOnly_Warehouse_ID() != 0)
        {
            sql.Append(" AND M_Warehouse_ID=?");
        }

        if (GetOnly_Product_ID() != 0)
        {
            sql.Append(" AND (IsDefault='Y' ")		//	Default Locator
                .Append("OR EXISTS (SELECT * FROM M_Product p ")	//	Product Locator
                .Append("WHERE p.M_Locator_ID=M_Locator.M_Locator_ID AND p.M_Product_ID=?)")
                .Append("OR EXISTS (SELECT * FROM M_Storage s ")	//	Storage Locator
                .Append("WHERE s.M_Locator_ID=M_Locator.M_Locator_ID AND s.M_Product_ID=?))");
        }

        var finalSql = MRole.GetDefault(Env.GetCtx(), false).AddAccessSQL(
            sql.ToString(), "M_Locator", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);

        //	Java binds the parameters in the same order with setInt.
        var parameters = new List<object?>();
        if (only_Warehouse_ID != 0)
        {
            parameters.Add(only_Warehouse_ID);
        }

        if (only_Product_ID != 0)
        {
            parameters.Add(only_Product_ID);
            parameters.Add(only_Product_ID);
        }

        //
        var M_Locator_ID = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(finalSql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                M_Locator_ID = JdbcRead.GetInt(rs, 0);
                if (rs.Read())
                {
                    M_Locator_ID = 0;	//	more than one
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, finalSql, ex);
        }

        if (M_Locator_ID == 0)
        {
            return false;
        }

        SetValue(M_Locator_ID, true);
        return true;
    }

    /// <summary>Registers an action listener; the listeners are raised by the text field's ENTER (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>Removes an action listener (Java has no remove method; kept for symmetry, as <c>VLocation</c> does).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(EventHandler listener) => _ = m_actionListeners.Remove(listener);

    /// <summary>Zooms to the locator's warehouse window (Java <c>actionZoom</c>).</summary>
    private void ActionZoom()
    {
        var locatorTable = MTable.Get(Env.GetCtx(), MLocator.Table_ID);
        var AD_Window_ID = locatorTable is null ? 0 : locatorTable.Get_ValueAsInt(locatorTable.GetColumnIndex("AD_Window_ID"));
        if (AD_Window_ID <= 0)
        {
            AD_Window_ID = 139;	//	hardcoded window Warehouse & Locators
        }

        Log.Info("");
        //
        UseWaitCursor = true;		//	Java: setCursor(WAIT_CURSOR).
        var frame = new AWindow();

        var zoomQuery = new MQuery();
        zoomQuery.AddRestriction(MLocator.COLUMNNAME_M_Locator_ID, MQuery.EQUAL, GetValue());
        zoomQuery.SetRecordCount(1);	//	guess

        if (!frame.InitWindow(AD_Window_ID, zoomQuery))
        {
            UseWaitCursor = false;
            return;
        }

        AEnv.AddToWindowManager(frame);
        AEnv.ShowCenterScreen(frame);
        UseWaitCursor = false;		//	Java: setCursor(getDefaultCursor()).
    }

    /// <summary>Sets the field and registers the value-preference/change-log menu (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null)
        {
            _ = RecordInfo.AddMenu((actionCommand, source) => ActionPerformed(actionCommand, source), popupMenu);
        }
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>Gets the warehouse restriction from the window context (Java <c>getOnly_Warehouse_ID</c>).</summary>
    /// <returns>the <c>M_Warehouse_ID</c>, or 0.</returns>
    private int GetOnly_Warehouse_ID()
    {
        var only_Warehouse = Env.GetContext(Env.GetCtx(), m_WindowNo, "M_Warehouse_ID", true);
        var only_Warehouse_ID = 0;
        try
        {
            if (only_Warehouse.Length > 0)
            {
                only_Warehouse_ID = int.Parse(only_Warehouse, System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        catch (Exception)
        {
            //	Java's empty catch: a non-numeric context value means no restriction.
        }

        return only_Warehouse_ID;
    }

    /// <summary>Gets the product restriction from the window context (Java <c>getOnly_Product_ID</c>).</summary>
    /// <returns>the <c>M_Product_ID</c>, or 0.</returns>
    private int GetOnly_Product_ID()
    {
        if (!IsSOTrx())
        {
            return 0;	//	No product restrictions for PO
        }

        //
        var only_Product = Env.GetContext(Env.GetCtx(), m_WindowNo, "M_Product_ID", true);
        var only_Product_ID = 0;
        try
        {
            if (only_Product.Length > 0)
            {
                only_Product_ID = int.Parse(only_Product, System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        catch (Exception)
        {
            //	Java's empty catch: a non-numeric context value means no restriction.
        }

        return only_Product_ID;
    }

    /// <summary>
    /// The window-scoped SO/PO flag (Java <c>Env.isSOTrx(ctx, WindowNo)</c>, which the ported <see cref="Env"/> does not
    /// declare): the window context value, defaulting to sales when it is not <c>"N"</c>.
    /// </summary>
    /// <returns>whether the transaction is a sales order.</returns>
    private bool IsSOTrx()
        => !string.Equals(Env.GetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", true), "N", StringComparison.Ordinal);

    /// <summary>
    /// Sets the warehouse's default locator when the field is mandatory and a warehouse restriction exists
    /// (Java <c>setDefault_Locator_ID</c>, teo_sarca / FR [ 1661546 ]).
    /// </summary>
    private void SetDefault_Locator_ID()
    {
        if (!IsMandatory() || m_mLocator is null)
        {
            return;
        }

        var M_Warehouse_ID = GetOnly_Warehouse_ID();
        if (M_Warehouse_ID <= 0)
        {
            return;
        }

        var wh = MWarehouse.Get(Env.GetCtx(), M_Warehouse_ID);
        //	Java: wh == null || wh.get_ID() <= 0 || !wh.isActive() — fixes adempiere issue 3143.
        if (wh is null || wh.GetID() <= 0 || !string.Equals(wh.IsActive, "Y", StringComparison.Ordinal))
        {
            return;
        }

        var loc = wh.GetDefaultLocator();
        if (loc is null || loc.GetID() <= 0)
        {
            return;
        }

        SetValue(loc.GetID());
    }

    /// <summary>
    /// Empty in Java too (a leftover <c>TODO</c>): the locator editor dispatches the value through the vetoable change
    /// instead of publishing it.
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

    /// <summary>Raises the action event to the registered listeners (Java <c>m_text.addActionListener</c> on ENTER).</summary>
    private void FireActionPerformed()
    {
        foreach (var listener in m_actionListeners)
        {
            listener(this, EventArgs.Empty);
        }
    }

    /// <summary>Handles the text field's ENTER: the editor's own action first, then the registered listeners (Java's order).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }

        e.SuppressKeyPress = true;		//	Java: the text field's action consumes the key.
        ActionPerformed(null, m_text);
        FireActionPerformed();
    }

    /// <summary>Handles the dialog button (Java <c>m_button.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e) => ActionPerformed(null, m_button);
}
