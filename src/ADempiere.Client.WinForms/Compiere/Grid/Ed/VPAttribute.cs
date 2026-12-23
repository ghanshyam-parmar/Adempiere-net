using System.Globalization;
using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Product attribute set instance editor: a read-only text field showing the attribute set instance description, a small
/// button that opens <see cref="VPAttributeDialog"/> (or the info attribute dialog when the editor is used for searching)
/// and the change-log/zoom popup. Port of <c>org.compiere.grid.ed.VPAttribute</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/> (the same stand-in the sibling editors use, e.g. <see cref="VLocation"/>):
/// Java installs a <c>BorderLayout</c> panel with the text field in the centre and the button in the east; the port adds the
/// text first (<see cref="DockStyle.Fill"/>) and the button with <see cref="DockStyle.Right"/>, which is the WinForms
/// equivalent of that BorderLayout nesting.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/>; <c>CButton</c> → the ported <see cref="CButton"/> (which carries the
/// Java read-write/mandatory state); <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported
/// <see cref="CMenuItem"/>.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> → <see cref="BorderSupport"/> with a
/// <see cref="BorderFactory"/> line border, exactly as <see cref="VLocation"/> does.</item>
/// <item><c>setPreferredSize(...)</c> → the stored size returned from <see cref="GetPreferredSize"/> (a WinForms control's
/// preferred size is read-only). Java sets it from the text field so read-only and read-write editors have the same
/// length.</item>
/// <item><c>setEditable(false)</c>/<c>setFocusable(false)</c>/<c>setBorder(null)</c> →
/// <see cref="TextBoxBase.ReadOnly"/>/<see cref="Control.TabStop"/>/<see cref="CTextField.SetBorder"/> with
/// <see langword="null"/>; <c>setHorizontalAlignment(JTextField.LEADING)</c> → <see cref="TextBox.TextAlign"/>.</item>
/// <item><c>Env.getImageIcon("PAttribute10.gif")</c> and <c>Env.getImageIcon("Zoom16.gif")</c> → Font Awesome glyphs through
/// <see cref="AIcon"/> (the port ships no GIF resources; <see cref="AIcon"/> declares no attribute glyph, so the local
/// <see cref="AttributeGlyph"/> <c>fa-tags</c> stands in for <c>PAttribute10.gif</c> and <see cref="ZoomGlyph"/>
/// <c>fa-magnifying-glass-plus</c> for <c>Zoom16.gif</c>).</item>
/// <item><c>MouseAdapter.mouseClicked</c> → <see cref="Control.MouseClick"/>; <c>e.getClickCount() &gt; 1</c> →
/// <see cref="MouseEventArgs.Clicks"/>; <c>SwingUtilities.isRightMouseButton</c> → <see cref="MouseEventArgs.Button"/>
/// compared with <see cref="MouseButtons.Right"/>.</item>
/// <item><c>ActionListener</c>/<c>actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>(command, source), the
/// signature of <see cref="AppsAction.ActionListenerHandler"/>; the Swing action command is carried explicitly (the Java
/// <c>ActionEvent</c> object itself has no counterpart). The button, the popup menu item and the record-info menu item are
/// wired through <see cref="Control.Click"/>.</item>
/// <item><c>fireVetoableChange</c>/<c>VetoableChangeSupport</c> → an explicit listener list raised through
/// <see cref="PropertyChangeEvent"/>, the idiom of the sibling editors; a listener may still reject the change with
/// <see cref="PropertyVetoException"/>.</item>
/// <item><c>RecordInfo.addMenu(ActionListener, JPopupMenu)</c> takes the ported <see cref="AppsAction.ActionListenerHandler"/>,
/// so the change-log command arrives at <see cref="ActionPerformed"/>; <c>RecordInfo.start</c> is
/// <see cref="RecordInfo.Start"/>.</item>
/// <item><c>Env.getFrame(Component)</c> → <see cref="Control.FindForm"/>.</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo[, TabNo], name)</c> is ported and used directly;
/// <c>Env.isSOTrx(ctx, WindowNo)</c> is not (only the global <see cref="Env.IsSOTrx(IDictionary{string,object?})"/> exists):
/// <see cref="IsSOTrx"/> is a behaviour-verbatim private copy (delete it once <see cref="Env"/> gains the member).</item>
/// <item><c>MColumn.getTable_ID(ctx, AD_Column_ID, trxName)</c> is not ported: <see cref="GetTable_ID"/> is the same
/// <c>SELECT AD_Table_ID FROM AD_Column ...</c> query, and <c>DB.getSQLValue</c> is <see cref="DB.GetSQLValueEx"/> (whose
/// <c>-1</c> failure result Java also returned).</item>
/// <item><c>Integer NO_INSTANCE = Integer.valueOf(0)</c> → the <see cref="NO_INSTANCE"/> constant plus
/// <see cref="IsNoInstance"/>; Java's identity-free <c>equals</c> test is the same value comparison.</item>
/// <item><c>Env.ZERO</c>/<c>BigDecimal</c>/<c>Timestamp</c>/<c>Integer</c> are not used by this class; the value is kept as
/// <see cref="object"/> exactly as in Java (it is the boxed <c>M_AttributeSetInstance_ID</c>).</item>
/// <item><see cref="GridField.PROPERTY"/> replaces <c>org.compiere.model.GridField.PROPERTY</c>;
/// <c>PropertyChangeEvent.NewValue</c> is the ported <see cref="PropertyChangeEvent"/>.</item>
/// <item><c>dispose()</c> (Java nulls the fields) → a <see cref="Control.Dispose(bool)"/> override that clears them; the
/// lookup is disposed through <see cref="MPAttributeLookup.Dispose()"/> as in Java.</item>
/// <item><c>addValueChangeListener</c> is empty in Java (a leftover <c>TODO</c>) and stays empty, documented rather than
/// invented.</item>
/// <item><b>Parallel-wave dependency (compile risk):</b> the <c>isSearchOnly</c> branch walks the parent chain to the
/// <c>InfoProduct</c> window, opens <c>InfoPAttribute</c> (Java <c>new InfoPAttribute((CDialog) me)</c>, whose constructor shows
/// it; the port calls <see cref="Form.ShowDialog()"/> like <c>VLookup.ShowInfoWindow</c> does), reads its
/// <c>getWhereClause()</c>/<c>getDisplay()</c> and calls <c>InfoProduct.actionPerformed</c> with the Java command
/// <c>"updated"</c> and the text field as source. Both classes are <b>not in the tree yet</b> — <c>InfoProduct</c> lands with
/// the Info-product wave and <c>InfoPAttribute</c> has no port in flight — so they are named as normal types (no placeholder
/// is created) and this file compiles only together with those ports, the treatment <c>Compiere.Apps.Search.Info</c>
/// documents for its own subclasses. The call sites assume the ported <c>InfoPAttribute</c> keeps Java's
/// <c>InfoPAttribute(Form)</c> constructor plus <c>GetWhereClause()</c>/<c>GetDisplay()</c>, and that
/// <c>InfoProduct.ActionPerformed(string?, Control?)</c> is the ported <c>actionPerformed</c>.</item>
/// </list>
/// <para><b>Preserved Java behaviour:</b> the <c>getValue</c> cast guard, the exact <c>hasChanged</c>/<c>set_oldValue</c>
/// comparison logic, the <c>popupMenu</c> shown by the mouse adapter, and the sequence of the <c>actionPerformed</c>
/// steps (including the re-query of the display through a dummy <see cref="object"/> value) are unchanged. The Java fields
/// are set to <see langword="null"/> by <c>dispose</c>, so the port captures them in locals where Java would have hit a
/// <c>NullPointerException</c>; the behaviour is the same.</para>
/// </remarks>
public class VPAttribute : CPanel, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -1823370077523962901L;

    /// <summary>No instance key (Java <c>NO_INSTANCE</c>, the <c>Integer</c> zero).</summary>
    private const int NO_INSTANCE = 0;

    /// <summary>The Font Awesome <c>fa-tags</c> code point used in place of the Java <c>images/PAttribute10.gif</c> resource.</summary>
    private const char AttributeGlyph = '\uf02c';

    /// <summary>The Font Awesome <c>fa-magnifying-glass-plus</c> code point used in place of the Java <c>images/Zoom16.gif</c>.</summary>
    private const char ZoomGlyph = '\uf00e';

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VPAttribute));

    /// <summary>Data value (Java <c>value</c>); a boxed <c>M_AttributeSetInstance_ID</c>.</summary>
    private object? m_value = new object();

    /// <summary>Attribute where clause (Java <c>attributeWhere</c>).</summary>
    private string? m_attributeWhere;

    /// <summary>Column name - fixed (Java <c>columnName</c>).</summary>
    private readonly string m_columnName = "M_AttributeSetInstance_ID";

    /// <summary>The attribute lookup (Java <c>attributeLookup</c>).</summary>
    private MPAttributeLookup? m_attributeLookup;

    /// <summary>The text field (Java <c>text</c>).</summary>
    private CTextField? m_text = new();

    /// <summary>The button (Java <c>button</c>).</summary>
    private CButton? m_button = new();

    /// <summary>The popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

#pragma warning disable CS0414 // Kept as a Java field: the popup item list holds the only reference (as in Java).
    /// <summary>The popup editor menu item (Java <c>menuEditor</c>).</summary>
    private CMenuItem? m_menuEditor;
#pragma warning restore CS0414

    /// <summary>Whether the editor is read-write (Java <c>isReadWrite</c>).</summary>
    private bool m_isReadWrite;

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    private bool m_isMandatory;

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>The business partner (Java <c>partnerId</c>).</summary>
    private readonly int m_partnerId;

    /// <summary>Whether the editor is only used to search instances (Java <c>isSearchOnly</c>).</summary>
    private readonly bool m_isSearchOnly;

    /// <summary>The grid tab, used for the callout (Java <c>gridTabAttribute</c>).</summary>
    private GridTab? m_gridTabAttribute;

    /// <summary>The grid field, used for the callout (Java <c>gridFieldAttribute</c>).</summary>
    private GridField? m_gridFieldAttribute;

    /// <summary>The calling window's column id (Java <c>columnId</c>).</summary>
    private int m_columnId;

    /// <summary>The old value retained for comparisons (Java <c>oldValue</c>).</summary>
    private int? m_oldValue = 0;

    /// <summary>The old text retained for comparisons (Java <c>oldText</c>).</summary>
    private string? m_oldText = string.Empty;

    /// <summary>The old where clause retained for comparisons (Java <c>oldWhere</c>).</summary>
    private string? m_oldWhere = string.Empty;

    /// <summary>The tooltip provider for the text field (WinForms keeps tooltips in a component, not on the control).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Registered vetoable-change listeners (replaces Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (Java <c>text.addActionListener</c> target list).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The mouse adapter shared by the text field (Java's <c>VPAttribute_mouseAdapter</c>).</summary>
    private readonly VPAttribute_mouseAdapter m_mouseAdapter;

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>Mouse listener for the popup menu (Java <c>VPAttribute_mouseAdapter</c>).</summary>
    /// <remarks>
    /// Ported as a nested class that is given its owning editor explicitly, because C# nested classes do not capture their
    /// outer instance; the double click forwards to the owner's <see cref="ActionPerformed"/> with the Java action command
    /// <c>"Mouse"</c>.
    /// </remarks>
    private sealed class VPAttribute_mouseAdapter
    {
        /// <summary>The owning editor (Java's implicit outer instance).</summary>
        private readonly VPAttribute m_attribute;

        /// <summary>Creates the adapter for an editor (Java <c>VPAttribute_mouseAdapter(VPAttribute)</c>).</summary>
        /// <param name="attribute">the editor.</param>
        public VPAttribute_mouseAdapter(VPAttribute attribute)
        {
            m_attribute = attribute;
        }

        /// <summary>Handles the mouse click: double click opens the dialog, right click shows the popup menu.</summary>
        /// <param name="sender">the text field that raised the event.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Double Click
            if (e.Clicks > 1)
            {
                m_attribute.ActionPerformed("Mouse", sender as Control);
            }

            //	popup menu
            if (e.Button == MouseButtons.Right && sender is Control control)
            {
                m_attribute.m_popupMenu.Show(control, e.Location);
            }
        }
    }

    /// <summary>Creates the IDE-bean editor (Java <c>VPAttribute()</c>).</summary>
    public VPAttribute()
        : this(null, false, false, true, 0, null, false)
    {
    }

    /// <summary>Creates the editor without a grid tab (Java <c>VPAttribute(boolean, boolean, boolean, int, MPAttributeLookup, boolean)</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdated">whether the field is updateable.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="lookup">the product-attribute lookup.</param>
    /// <param name="searchOnly">whether the editor is only used to search instances.</param>
    public VPAttribute(bool mandatory, bool isReadOnly, bool isUpdated, int WindowNo, MPAttributeLookup? lookup,
        bool searchOnly)
        : this(null, mandatory, isReadOnly, isUpdated, WindowNo, lookup, searchOnly)
    {
    }

    /// <summary>Creates the product attribute set instance editor (Java's main constructor).</summary>
    /// <param name="gridTab">the grid tab, or <see langword="null"/>.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdatable">whether the field is updateable.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="lookup">the product-attribute lookup, or <see langword="null"/>.</param>
    /// <param name="searchOnly">whether the editor is only used to search instances.</param>
    public VPAttribute(GridTab? gridTab, bool mandatory, bool isReadOnly, bool isUpdatable, int windowNo,
        MPAttributeLookup? lookup, bool searchOnly)
    {
        //	Java: super.setName(columnName).
        m_mouseAdapter = new VPAttribute_mouseAdapter(this);
        Name = m_columnName;
        var text = m_text!;
        var button = m_button!;
        text.Name = "VPAttribute Text - " + m_columnName;
        button.Name = "VPAttribute Button - " + m_columnName;
        m_value = 0;
        m_gridTabAttribute = gridTab;	//	added for processCallout
        m_windowNo = windowNo;
        m_attributeLookup = lookup;
        m_partnerId = Env.GetContextAsInt(Env.GetCtx(), windowNo, "C_BPartner_ID");
        m_isSearchOnly = searchOnly;

        //	Java: LookAndFeel.installBorder(this, "TextField.border"); this.setLayout(new BorderLayout()).
        BorderSupport.Apply(this, BorderFactory.CreateLineBorder(SystemColors.ControlDark));

        //	Size
        var textSize = text.GetPreferredSize(Size.Empty);
        m_preferredSize = textSize;
        var height = textSize.Height;

        //	***	Text	***
        text.ReadOnly = true;		//	Java: setEditable(false)
        text.TabStop = false;		//	Java: setFocusable(false)
        text.SetBorder(null);
        text.TextAlign = HorizontalAlignment.Left;	//	Java: JTextField.LEADING
        text.Dock = DockStyle.Fill;
        text.MouseClick += m_mouseAdapter.MouseClicked;
        text.KeyDown += OnTextKeyDown;
        Controls.Add(text);

        //	Background
        SetMandatory(mandatory);

        //	***	Button	***
        button.Image = AIcon.GetIcon(AttributeGlyph, 10);
        button.Padding = Padding.Empty;		//	Java: setMargin(new Insets(0, 0, 0, 0))
        button.Size = new Size(height, height);	//	Java: setPreferredSize(new Dimension(height, height))
        button.Dock = DockStyle.Right;
        button.Click += (_, _) => ActionPerformed(null, button);
        button.TabStop = true;			//	Java: setFocusable(true)
        Controls.Add(button);

        //	ReadWrite
        if (isReadOnly || !isUpdatable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        //	Popup
        var menuEditor = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "PAttribute"), AIcon.GetIcon(ZoomGlyph, 16)!);
        m_menuEditor = menuEditor;
        menuEditor.Click += (_, _) => ActionPerformed(null, null);
        _ = m_popupMenu.Items.Add(menuEditor);

        Set_oldValue();
    }

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize == Size.Empty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>Releases the Java-parity fields (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_attributeLookup?.Dispose();
            m_attributeLookup = null;
            m_gridFieldAttribute = null;
            m_gridTabAttribute = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    public void SetMandatory(bool mandatory)
    {
        m_isMandatory = mandatory;
        m_button?.SetMandatory(mandatory);
        SetBackground(false);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_isMandatory;

    /// <summary>Sets the read-write state (Java <c>setReadWrite</c>).</summary>
    /// <param name="rw">whether data can be entered.</param>
    public void SetReadWrite(bool rw)
    {
        m_isReadWrite = rw;
        m_button?.SetReadWrite(rw);
        SetBackground(false);
    }

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_isReadWrite;

    /// <summary>Sets the text field foreground (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color)
    {
        if (m_text is not null)
        {
            m_text.ForeColor = color;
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
        else if (!m_isReadWrite)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Inactive());
        }
        else if (m_isMandatory)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());
        }
        else
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Normal());
        }
    }

    /// <summary>Sets the text field background (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color)
    {
        if (m_text is not null && !color.Equals(m_text.BackColor))
        {
            m_text.BackColor = color;
        }
    }

    /// <summary>Sets the value, looking up the display text (Java <c>setValue</c>).</summary>
    /// <param name="value">the value; a boxed <c>M_AttributeSetInstance_ID</c>.</param>
    public void SetValue(object? value)
    {
        var text = m_text;
        if (value is null || IsNoInstance(value))
        {
            if (text is not null)
            {
                text.Text = string.Empty;
            }

            m_value = value;
            m_attributeWhere = "";
            return;
        }

        //	The same
        if (value.Equals(m_value))
        {
            return;
        }

        //	new value
        Log.Fine("Value=" + value);
        m_value = value;
        if (text is not null)
        {
            text.Text = m_attributeLookup?.GetDisplay(value) ?? string.Empty;	//	loads value
            //	The text can be long. Use the tooltip to help display the info.
            m_toolTip.SetToolTip(text, text.Text);
        }

        m_attributeWhere = "EXISTS (SELECT * FROM M_Storage s "
                           + "WHERE s.M_AttributeSetInstance_ID=" + value
                           + " AND s.M_Product_ID=p.M_Product_ID)";
    }

    /// <summary>Gets the value (Java <c>getValue</c>).</summary>
    /// <returns>the <c>M_AttributeSetInstance_ID</c> as a boxed <see cref="int"/>, or <see langword="null"/>.</returns>
    public object? GetValue()
    {
        object? temp = null;
        if (m_value is not null || IsNoInstance(m_value))
        {
            //	Java: (Integer) m_value inside try/catch(ClassCastException) — a cast that fails yields null.
            temp = m_value as int?;
        }

        return temp;
    }

    /// <summary>Gets the attribute where clause (Java <c>getAttributeWhere</c>).</summary>
    /// <returns>the where clause, or <see langword="null"/>.</returns>
    public string? GetAttributeWhere() => m_attributeWhere;

    /// <summary>Gets the display text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text?.GetDisplay() ?? string.Empty;

    /// <summary>Sets the grid field, recording its column and registering the change-log menu (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        //	To determine behaviour
        m_columnId = mField.GetAD_Column_ID();
        m_gridFieldAttribute = mField;

        if (m_gridFieldAttribute is not null)
        {
            _ = RecordInfo.AddMenu((_, _) => ActionPerformed(RecordInfo.CHANGE_LOG_COMMAND, null), m_popupMenu);
        }
    }

    /// <summary>Gets the grid field (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_gridFieldAttribute;

    /// <summary>Registers an action listener (Java <c>addActionListener</c>; Java attaches it to the text field).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>
    /// Handles the button, popup items and the mouse adapter — and starts <see cref="VPAttributeDialog"/> (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/> for a button click.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            if (m_gridFieldAttribute is not null)
            {
                RecordInfo.Start(m_gridFieldAttribute);
            }

            return;
        }

        var text = m_text;
        var button = m_button;
        if (button is null || text is null || !button.Enabled)
        {
            return;
        }

        button.Enabled = false;
        //
        var oldValueInt = GetValue() is int oldValue ? oldValue : 0;
        var attributeSetInstanceId = oldValueInt;
        int productId;
        int productBomId;
        if (m_gridTabAttribute is not null)
        {
            productId = Env.GetContextAsInt(Env.GetCtx(), m_windowNo, m_gridTabAttribute.GetTabNo(), "M_Product_ID");
            productBomId = Env.GetContextAsInt(Env.GetCtx(), m_windowNo, m_gridTabAttribute.GetTabNo(), "M_ProductBOM_ID");
        }
        else
        {
            productId = Env.GetContextAsInt(Env.GetCtx(), m_windowNo, "M_Product_ID");
            productBomId = Env.GetContextAsInt(Env.GetCtx(), m_windowNo, "M_ProductBOM_ID");
        }

        var locatorId = -1;

        Log.Config("M_Product_ID=" + productId + "/" + productBomId
                   + ",M_AttributeSetInstance_ID=" + attributeSetInstanceId
                   + ", AD_Column_ID=" + m_columnId);

        //	M_Product.M_AttributeSetInstance_ID = 8418
        var productWindow = m_columnId == MColumn.GetColumn_ID(MProduct.Table_Name,
            MProduct.COLUMNNAME_M_AttributeSetInstance_ID);

        //	Exclude ability to enter ASI
        var exclude = false;

        if (productId != 0)
        {
            var product = MProduct.Get(Env.GetCtx(), productId)!;
            var attributeSetId = product.M_AttributeSet_ID;
            if (attributeSetId != 0)
            {
                var tableId = GetTable_ID(m_columnId);
                var attributeSet = MAttributeSet.Get(Env.GetCtx(), attributeSetId)!;
                exclude = attributeSet.ExcludeEntry(tableId, IsSOTrx(Env.GetCtx(), m_windowNo));
            }
        }

        var changed = false;
        if (productBomId != 0)	//	Use BOM Component
        {
            productId = productBomId;
        }

        //	If the VPAttribute component is in a dialog, use the search
        if (m_isSearchOnly)
        {
            //	The component is an element in the search panel of the InfoProduct window; Java walks the Swing
            //	Container.getParent() chain up to that window.
            var me = Parent;
            while (me is not null)
            {
                if (me is InfoProduct)
                {
                    break;
                }

                me = me.Parent;
            }

            using var infoAttribute = new InfoPAttribute(me as CDialog);
            _ = infoAttribute.ShowDialog();
            m_attributeWhere = infoAttribute.GetWhereClause();
            text.Text = infoAttribute.GetDisplay();
            //	The text can be long. Use the tooltip to help display the info.
            m_toolTip.SetToolTip(text, text.Text);
            //	Java: ((InfoProduct) me).actionPerformed(new ActionEvent(text, 1001, "updated")).
            ((InfoProduct)me!).ActionPerformed("updated", text);
        }
        else if (!productWindow && (productId == 0 || exclude))
        {
            changed = true;
            text.Text = string.Empty;		//	Java: setText(null)
            attributeSetInstanceId = 0;
        }
        else
        {
            //	Java's constructor shows the dialog itself (AEnv.showCenterWindow); the port's dialogs are shown by their
            //	caller (see VPAttributeDialog remarks), so it is shown modally here. Java's constructor disposes the dialog
            //	when the attribute setup fails, and a disposed form cannot be shown, hence the IsDisposed guard.
            using var dialog = new VPAttributeDialog(FindForm(), attributeSetInstanceId, productId, m_partnerId,
                productWindow, m_columnId, m_windowNo, IsReadWrite());
            if (!dialog.IsDisposed)
            {
                _ = dialog.ShowDialog();
            }
            if (dialog.IsChanged())
            {
                text.Text = dialog.GetM_AttributeSetInstanceName() ?? string.Empty;
                //	The text can be long. Use the tooltip to help display the info.
                m_toolTip.SetToolTip(text, text.Text);
                attributeSetInstanceId = dialog.GetM_AttributeSetInstance_ID();
                if (!productWindow && dialog.GetM_Locator_ID() > 0)
                {
                    locatorId = dialog.GetM_Locator_ID();
                }

                changed = true;
            }
        }

        //	Set Value
        if (changed)
        {
            Log.Finest("Changed M_AttributeSetInstance_ID=" + attributeSetInstanceId);
            m_value = new object();				//	force re-query display
            if (attributeSetInstanceId == 0)
            {
                SetValue(null);
            }
            else
            {
                SetValue(attributeSetInstanceId);
            }

            //	Change Locator
            if (m_gridTabAttribute is not null && locatorId > 0)
            {
                Log.Finest("Change M_Locator_ID=" + locatorId);
                _ = m_gridTabAttribute.SetValue("M_Locator_ID", locatorId);
            }

            //
            try
            {
                var columnName = "M_AttributeSetInstance_ID";
                if (m_gridFieldAttribute is not null)
                {
                    columnName = m_gridFieldAttribute.GetColumnName();
                }

                FireVetoableChange(columnName, new object(), GetValue());
            }
            catch (PropertyVetoException pve)
            {
                Log.Log(LogLevel.Severe, "", pve);
            }

            if (attributeSetInstanceId == oldValueInt && m_gridTabAttribute is not null
                && m_gridFieldAttribute is not null)
            {
                //	force Change - user does not realize that embedded object is already saved.
                _ = m_gridTabAttribute.ProcessFieldChange(m_gridFieldAttribute);
            }
        }	//	change

        button.Enabled = true;
        RequestFocus();
    }

    /// <summary>Requests the focus (Java <c>requestFocus</c>, inherited from <c>JComponent</c>); forwards it to the text field.</summary>
    public void RequestFocus() => m_text?.Focus();

    /// <summary>Reacts to a field property change (Java <c>propertyChange</c>).</summary>
    /// <param name="evt">the property-change event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Records the current value as the old value, for later comparisons (Java <c>set_oldValue</c>); the old value is only
    /// set through this call.
    /// </summary>
    public void Set_oldValue()
    {
        m_oldValue = GetValue() is not null ? GetValue() as int? : null;
        m_oldText = m_text is not null ? m_text.GetDisplay() : string.Empty;
        m_oldWhere = m_attributeWhere;
    }

    /// <summary>Gets the old value recorded by <see cref="Set_oldValue"/> (Java <c>get_oldValue</c>).</summary>
    /// <returns>the old value, or <see langword="null"/>.</returns>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Whether the field changed since <see cref="Set_oldValue"/> (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    /// <remarks>
    /// The comparison is text based in Java (a test of the value is commented out in the Java source because the value is
    /// never set internally); the same two-step test of the text and then the where clause is kept.
    /// </remarks>
    public bool HasChanged()
    {
        //	Both or either could be null.
        if (m_text is not null)
        {
            if (m_oldText is not null)
            {
                return !m_oldText.Equals(m_text.GetDisplay(), StringComparison.Ordinal);
            }

            return true;
        }

        //	m_text is null
        if (m_oldText is not null)
        {
            return true;
        }

        if (m_attributeWhere is not null)
        {
            if (m_oldWhere is not null)
            {
                return !m_oldWhere.Equals(m_attributeWhere, StringComparison.Ordinal);
            }

            return true;
        }

        //	m_pAttributeWhere is null
        if (m_oldWhere is not null)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Empty in Java too (a leftover <c>TODO</c>): the editor dispatches the value instead of publishing it.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Registers a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => _ = m_vetoableChangeListeners.Remove(listener);

    /// <summary>Gets the control name, the fixed column name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the control name (Java <c>setName</c>); a <see langword="null"/> name becomes the empty name WinForms uses.</summary>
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

    /// <summary>
    /// Raises the action event (Java's <c>text.addActionListener</c> target, which Swing fires on ENTER).
    /// </summary>
    private void FireActionPerformed()
    {
        foreach (var listener in m_actionListeners)
        {
            listener(this, EventArgs.Empty);
        }
    }

    /// <summary>Forwards ENTER on the text field to the registered action listeners (Java's text action event).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            FireActionPerformed();
        }
    }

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

    /// <summary>Whether a value is the Java <c>NO_INSTANCE</c> integer zero.</summary>
    /// <param name="value">the value.</param>
    /// <returns>the flag.</returns>
    private static bool IsNoInstance(object? value) => value is int intValue && intValue == NO_INSTANCE;

    /// <summary>
    /// Whether the window is a sales transaction (the private copy of the unported <c>Env.isSOTrx(ctx, WindowNo)</c>:
    /// only the window-scoped <c>IsSOTrx</c> is read, default <see langword="true"/>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the flag.</returns>
    private static bool IsSOTrx(IDictionary<string, object?> ctx, int windowNo)
        => !string.Equals(Env.GetContext(ctx, windowNo, "IsSOTrx", onlyWindow: true), "N", StringComparison.Ordinal);

    /// <summary>
    /// Reads the table id of a column (the private copy of the unported <c>MColumn.getTable_ID(ctx, AD_Column_ID, trxName)</c>).
    /// </summary>
    /// <param name="adColumnId">the <c>AD_Column_ID</c>.</param>
    /// <returns>the <c>AD_Table_ID</c>, or <c>-1</c> on a SQL failure.</returns>
    private static int GetTable_ID(int adColumnId)
        => DB.GetSQLValueEx(null, "SELECT AD_Table_ID FROM AD_Column WHERE AD_Column_ID=?", adColumnId);
}
