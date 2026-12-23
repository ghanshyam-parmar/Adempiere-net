using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Apps;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Lookup visual field: read-only shows a label, a stable (list/table-direct) lookup shows a combo box, anything else opens
/// the selection dialog of the <c>Info</c> family. Port of <c>org.compiere.grid.ed.VLookup</c> (Jorg Janke, Teo Sarca,
/// Michael Judd, hengsin, Michael McKay, Yamel Senih; feature request ADEMPIERE-72 and issue 611).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <c>VEditor</c>, <c>ActionListener</c> and <c>FocusListener</c>. The
/// port extends the ported <see cref="CPanel"/> (the port's <c>JComponent</c> stand-in, exactly as <c>VNumber</c> does, so
/// the border field and the composite layout keep their role) and implements <see cref="VEditor"/> â€” which already extends
/// <see cref="CEditor"/> â€” plus the Java listener methods as <see cref="ActionPerformed"/>/<see cref="FocusGained"/>/
/// <see cref="FocusLost"/>. Every Java field, constructor, method and the nested mouse adapter is carried over, including the
/// full data-binding cycle (<c>setValue</c> â†’ combo/text, <c>actionCombo</c> â†’ vetoable change, the special handling of
/// <c>&lt;key&gt;</c> "not found" displays and the direct-access SQL of <c>actionText</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> â†’ <see cref="CPanel"/>; <c>setLayout(new BorderLayout())</c> has no WinForms counterpart as a
/// value, so the arrangement is docking: the text field is <see cref="DockStyle.Fill"/> (Java <c>CENTER</c>), the button
/// <see cref="DockStyle.Right"/> (Java <c>EAST</c>) and the combo <see cref="DockStyle.Bottom"/> (Java <c>SOUTH</c>, where
/// Java only attached it so it has a parent). The components are added in Java's order. <c>setPreferredSize</c> is
/// read-only on a WinForms control, so the Java sizes are kept in <see cref="GetPreferredSize"/> and in the controls'
/// <see cref="Control.MinimumSize"/> (the idiom <c>VNumber</c> documents).</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> has no counterpart (the ported <see cref="LookAndFeel"/>
/// keeps only the data half of a look-and-feel, and a WinForms text field draws its own border), so the call is not
/// reproduced; the field border is the native one.</item>
/// <item><c>JTextField</c> â†’ the ported <see cref="CTextField"/>; <c>getText</c>/<c>setText</c> â†’
/// <see cref="Control.Text"/>; <c>getDisplay</c>/<c>setDisplay</c> â†’ <see cref="CTextField.GetDisplay"/>;
/// <c>getCaretPosition</c>/<c>setCaretPosition</c> â†’ <see cref="TextBoxBase.SelectionStart"/>;
/// <c>setBorder(null)</c> â†’ <see cref="CTextField.SetBorder"/>; <c>requestFocus</c> â†’ <see cref="Control.Focus"/>;
/// <c>getPreferredSize</c> â†’ <see cref="Control.GetPreferredSize"/>; <see cref="Size"/> replaces <c>Dimension</c>.</item>
/// <item><c>JButton</c> â†’ the ported <see cref="CButton"/>; <c>setIcon(Env.getImageIcon("BPartner10.gif"))</c> etc. â†’
/// <see cref="Control.Image"/> from an <see cref="AIcon"/> Font Awesome glyph (the port ships no GIF resources, so the
/// missing ones are declared here as private code points â€” the same substitution <c>VString</c>/<c>VNumber</c> use);
/// <c>setMargin(new Insets(0,0,0,0))</c> â†’ <see cref="Control.Padding"/> = <see cref="Padding.Empty"/>;
/// <c>setFocusable(false)</c> â†’ <see cref="Control.TabStop"/> = <see langword="false"/>.</item>
/// <item><c>JComboBox</c> â†’ the ported <see cref="VComboBox"/> (Java's own type); <c>setModel(lookup)</c> has no
/// model/view counterpart, so <see cref="SyncComboModel"/> copies the lookup's elements into the combo's reducible model
/// after every fill â€” Java's live model binding becomes an explicit re-sync at the same points.
/// <c>getEditor().getEditorComponent()</c> (the combo's inner text component) â†’ the combo box itself, which owns its edit
/// area in WinForms; <c>getSelectedItem</c>/<c>setSelectedItem</c> â†’ <see cref="ComboBox.SelectedItem"/>/
/// <see cref="VComboBox.SetSelectedItem(object?)"/>; <c>getItemCount</c> â†’ <see cref="VComboBox.GetItemCount"/>;
/// <c>addItem</c> â†’ <see cref="CComboBox.AddElement"/>; <c>isPopupVisible</c>/<c>hidePopup</c>/<c>showPopup</c> â†’
/// <see cref="ComboBox.DroppedDown"/>; <c>setSelectedIndex</c> â†’ <see cref="ComboBox.SelectedIndex"/>.</item>
/// <item><c>JPopupMenu</c> â†’ <see cref="ContextMenuStrip"/>; the Java inner class <c>VLookup_mouseAdapter</c> (a
/// <c>MouseAdapter</c>) becomes the nested <c>VLookup_mouseAdapter</c> subscribed to <see cref="Control.MouseClick"/>;
/// <c>SwingUtilities.isRightMouseButton(e)</c> â†’ <c>e.Button == MouseButtons.Right</c>;
/// <c>popupMenu.show(Component, x, y)</c> â†’ <see cref="ContextMenuStrip.Show(Control, Point)"/> and a non-right click
/// hides it (<see cref="ToolStripDropDown.Close()"/>). <c>CMenuItem</c> â†’ the ported <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>, not a <see cref="Control"/>), so Java's <c>e.getSource() == mInfo</c> dispatch becomes
/// the item's own click handler (<see cref="OnInfoClick"/> and the siblings).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> â†’ <see cref="ActionPerformed"/><c>(string?, Control?)</c>: WinForms
/// events carry neither an action command nor a source, so both become parameters and the <c>e.getSource() == m_combo</c>
/// chain is <see cref="object.ReferenceEquals"/>. <c>m_text.addActionListener(this)</c> (Swing fires it on ENTER) â†’ the
/// text field's <see cref="Control.KeyDown"/> handler; <c>m_combo.addActionListener(this)</c> â†’
/// <see cref="ListControl.SelectedIndexChanged"/>.</item>
/// <item><c>FocusListener</c> â†’ the <see cref="Control.Enter"/>/<see cref="Control.Leave"/> events calling
/// <see cref="FocusGained"/>/<see cref="FocusLost"/>; there is no WinForms <c>FocusEvent</c>, so both take
/// <see cref="EventArgs"/> and Java's <c>isTemporary()</c> guard has no counterpart (a WinForms focus transition is never
/// temporary), which is recorded as a documented difference.</item>
/// <item><c>processKeyBinding(KeyStroke, KeyEvent, int, boolean)</c> (a protected <c>JComponent</c> hook) â†’ the protected
/// <see cref="ProcessKeyBinding"/>, which keeps the source guard and reports that no additional Swing input-map binding
/// matched (WinForms controls own their key events; there is no <c>InputMap</c>/<c>ActionMap</c> to resolve, which is
/// Java's <see langword="false"/> result when the map has no binding either).</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> â†’ an explicit <see cref="List{T}"/> of
/// <see cref="IVetoableChangeListener"/> raised through the ported <see cref="PropertyChangeEvent"/> (the idiom
/// <c>VString</c>/<c>VNumber</c> use); a listener may still reject the change with <see cref="PropertyVetoException"/>.
/// <c>EventListenerList</c> action listeners â†’ an explicit list of <see cref="EventHandler"/> raised from the text field's
/// ENTER and the combo's selection change with the Java sources (the text field and the combo), so
/// <c>VCellEditor</c>'s <c>e.getSource() == m_editor</c> guard behaves exactly as in Java.</item>
/// <item><c>ItemListener</c> â†’ <see cref="AddItemListener"/><c>(EventHandler)</c> subscribed to the combo's
/// <see cref="ListControl.SelectedIndexChanged"/> (the port has no item-event type).</item>
/// <item><c>Env.getFrame(Component)</c> is not part of the ported <see cref="Env"/> â†’ <see cref="Control.FindForm"/>
/// with <see cref="Form.ActiveForm"/> as fallback (the substitute <c>VNumber</c>/<c>RecordInfo</c> established).
/// <c>Env.getImageIcon</c> â†’ <see cref="AIcon"/> glyphs. <c>Env.TAB_INFO</c> is the ported constant;
/// <c>Env.getContextAsInt(ctx, windowNo, TAB_INFO, name)</c> is not used â€” <see cref="ResetTabInfo"/> only <i>writes</i>
/// the tab context, which <see cref="Env.SetContext(IDictionary{string,object?},int,int,string?,string?)"/> supports.
/// <c>Env.parseContext(...)</c> is missing â†’ the local <see cref="ParseContext"/> (the same verbatim substitute
/// <c>Browser</c>/<c>GenericZoomProvider</c> use).</item>
/// <item><c>UIManager</c>/<c>LookAndFeel</c>/<c>Cursor</c>/<c>Ini</c>: the wait cursor becomes
/// <see cref="Cursors.WaitCursor"/> and the default one <see cref="Cursors.Default"/>; <c>Ini.isPropertyBool</c> â†’
/// <see cref="Ini.IsPropertyBool"/>. <c>ValuePreference.addMenu</c>/<c>RecordInfo.addMenu</c> take the ported
/// <see cref="AppsAction.ActionListenerHandler"/> instead of an <c>ActionListener</c>.</item>
/// <item><c>setToolTipText(String)</c> â†’ a <see cref="ToolTip"/> provider that is applied to this editor and to its three
/// controls (a WinForms control has no tooltip property of its own), plus the text stored in
/// <see cref="GetToolTipText"/>.</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> â†’ <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list, <see cref="SqlStatement.ExecuteReader"/>, the JDBC-semantics accessors of
/// <see cref="JdbcRead"/> (0-based ordinals) and <see cref="Exception"/>; Java's <c>finally { DB.close(rs, pstmt); }</c>
/// collapses into <c>using</c> declarations. <c>String.matches(".*\\D+.*")</c> â†’ <see cref="Regex.IsMatch(string,string)"/>;
/// <c>StringBuffer</c> â†’ <see cref="StringBuilder"/>; <c>String.indexOf</c>/<c>lastIndexOf</c> â†’
/// <see cref="string.IndexOf(string,StringComparison)"/>/<see cref="string.LastIndexOf(string,StringComparison)"/> with
/// <see cref="StringComparison.Ordinal"/>.</item>
/// <item><b>Absent dependencies â€” documented gaps, not stubs.</b> The <c>Info</c> family lives in this same namespace and is
/// being ported in parallel: <c>Info</c> and <c>InfoFactory</c> have already landed in this wave, while
/// <c>InfoBPartner</c>/<c>InfoProduct</c> (referenced by <c>Info.create</c> too) are still on their way. Every reference is
/// written as a normal type name and is not stubbed. The Java windows are modal dialogs, so their <c>setVisible(true)</c> is
/// the port's <see cref="Form.ShowDialog()"/> through <see cref="ShowInfoWindow"/> â€” the same modality
/// (<c>ModalMode</c>) the ported <c>Info</c> itself tests. <c>MColumn.getTable_ID(ctx, AD_Column_ID, trxName)</c> is not
/// declared by the ported <see cref="MColumn"/> â†’ the local <see cref="GetTableId"/> reads <c>AD_Column.AD_Table_ID</c> with
/// <see cref="DB.GetSQLValueEx"/>.</item>
/// <item><b>Missing member dispatch of the ported <see cref="Lookup"/>.</b> Java's <c>MLookup</c> overrides
/// <c>isValidated</c>/<c>hasInactive</c>/<c>getValidation</c>/<c>getZoom</c>/<c>getZoom(MQuery)</c>/<c>getZoomQuery</c>/
/// <c>refresh</c>/<c>removeAllElements</c>/<c>getInfoFactoryClass</c>, but the ported base declares them non-virtual and
/// <see cref="MLookup"/> hides them with <c>new</c>, so a call through the <see cref="Lookup"/> type would answer the base
/// constants (no zoom, always validated, no factory class). The private <c>Lookup*</c> helpers
/// (<see cref="LookupIsValidated"/> and its siblings) reproduce Java's virtual dispatch with the concrete type test â€” the
/// same idiom <see cref="GridField"/> uses for these very members. Reported as a gap of the ported lookup, not of this
/// editor.</item>
/// <item><c>FocusEvent.getSource()</c> has no WinForms counterpart (a focus event carries no source), so the two editors
/// record the control they came from in <see cref="m_focusSource"/> before calling <see cref="FocusGained"/>/
/// <see cref="FocusLost"/>; Java's <c>isTemporary()</c> test has no counterpart because a WinForms focus transition is never
/// temporary.</item>
/// <item><c>((Number)currentValue).intValue()</c> (resolving the record id of the current value) â†’ an explicit pattern match
/// over the numeric boxed types; a non-numeric value raises <see cref="InvalidCastException"/> where Java raised
/// <c>ClassCastException</c>, caught at the same place.</item>
/// <item><c>setValue(Object)</c>/<c>getValue()</c>/<c>getDisplay()</c>/<c>setBackground(boolean)</c> etc. are declared
/// <c>new</c> where they would otherwise hide the <see cref="CPanel"/> members (<c>SetBackground(Color)</c> is an overload);
/// the class re-lists no interface for that, as <see cref="VEditor"/> already maps every member onto this class.</item>
/// <item><c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/>; Java's <c>final</c>/<c>volatile</c> modifiers are not
/// carried over (a WinForms editor is single-threaded by contract; the flags stay plain <see langword="bool"/> fields).
/// </item>
/// </list>
/// </remarks>
public class VLookup : CPanel, VEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1307112072890929329L;

    /// <summary>Display length for lookups (Java <c>DISPLAY_LENGTH</c> = 15).</summary>
    public const int DISPLAY_LENGTH = 15;

    /// <summary>Field height, captured from the text field in <see cref="SetUI"/> (Java <c>FIELD_HIGHT</c>).</summary>
    public static int FIELD_HIGHT;

    /// <summary>The <c>fa-user</c> glyph (Java <c>images/BPartner10.gif</c>).</summary>
    private const char BPartnerGlyph = '\uf007';

    /// <summary>The <c>fa-box</c> glyph (Java <c>images/Product10.gif</c>).</summary>
    private const char ProductGlyph = '\uf466';

    /// <summary>The <c>fa-folder-open</c> glyph (Java <c>images/PickOpen10.gif</c>).</summary>
    private const char PickOpenGlyph = '\uf07c';

    /// <summary>The <c>fa-circle-info</c> glyph (Java <c>images/Info16.gif</c>).</summary>
    private const char InfoGlyph = '\uf05a';

    /// <summary>The <c>fa-magnifying-glass-plus</c> glyph (Java <c>images/Zoom16.gif</c>).</summary>
    private const char ZoomGlyph = '\uf00e';

    /// <summary>The <c>fa-address-card</c> glyph (Java <c>images/InfoBPartner16.gif</c>).</summary>
    private const char InfoBPartnerGlyph = '\uf2bb';

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VLookup));

    /// <summary>The editable search text field (Java <c>m_text</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CTextField m_text = new(DISPLAY_LENGTH);

    /// <summary>The button that opens the selection dialog (Java <c>m_button</c>).</summary>
    private CButton m_button = new();

    /// <summary>The combo box of a non-search lookup (Java <c>m_combo</c>).</summary>
    private VComboBox m_combo = new();

    /// <summary>Guards re-entrancy while a value is being set (Java <c>m_settingValue</c>).</summary>
    private bool m_settingValue;

    /// <summary>Guards re-entrancy while the focus is being handled (Java <c>m_settingFocus</c>).</summary>
    private bool m_settingFocus;

    /// <summary>Whether the lookup has the focus (Java <c>m_haveFocus</c>).</summary>
    private bool m_haveFocus;

    /// <summary>Whether a value is being inserted (Java <c>m_inserting</c>).</summary>
    private bool m_inserting;

    /// <summary>
    /// The control the current focus event came from â€” the port's stand-in for Java's FocusEvent.getSource(), because a
    /// WinForms focus event carries no source and the two editors subscribe separate handlers.
    /// </summary>
    private Control? m_focusSource;

    /// <summary>The last display text shown (Java <c>m_lastDisplay</c>).</summary>
    private string m_lastDisplay = "";

    /// <summary>The column name, used as the control name and as the vetoed property (Java <c>m_columnName</c>).</summary>
    private string m_columnName;

    /// <summary>The lookup, or <see langword="null"/> for a plain editor (Java <c>m_lookup</c>).</summary>
    private Lookup? m_lookup;

    /// <summary>Whether the combo is the active component (Java <c>m_comboActive</c>).</summary>
    private bool m_comboActive = true;

    /// <summary>The value (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>The value at some point in the past, for comparison (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue;

    /// <summary>Whether a button is displayed (Java <c>m_hasButton</c>).</summary>
    private bool m_hasButton;

    /// <summary>Whether the sales-transaction context is overridden (Java <c>m_isSOTrxEnvOverride</c>).</summary>
    private bool m_isSOTrxEnvOverride;

    /// <summary>Context for sales transactions, default <see langword="true"/> (Java <c>m_isSOTrx</c>).</summary>
    private bool m_isSOTrx = true;

    /// <summary>Whether the selected record matches the context (Java <c>m_isSOMatch</c>).</summary>
    private bool m_isSOMatch = true;

    /// <summary>Whether edits were stopped by the cell editor (Java <c>m_stopediting</c>).</summary>
    private bool m_stopediting;

    /// <summary>The popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The "Info" popup item, or <see langword="null"/> (Java <c>mInfo</c>).</summary>
    private CMenuItem? mInfo;

    /// <summary>The "Zoom" popup item, or <see langword="null"/> (Java <c>mZoom</c>).</summary>
    private CMenuItem? mZoom;

    /// <summary>The "Refresh" popup item, or <see langword="null"/> (Java <c>mRefresh</c>).</summary>
    private CMenuItem? mRefresh;

    /// <summary>The "New" business-partner popup item, or <see langword="null"/> (Java <c>mBPartnerNew</c>).</summary>
    private CMenuItem? mBPartnerNew;

    /// <summary>The "Update" business-partner popup item, or <see langword="null"/> (Java <c>mBPartnerUpd</c>).</summary>
    private CMenuItem? mBPartnerUpd;

    /// <summary>The mouse adapter that opens the popup (Java <c>mouseAdapter</c>).</summary>
    private readonly VLookup_mouseAdapter mouseAdapter;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The table name resolved for the search dialog (Java <c>m_tableName</c>).</summary>
    private string? m_tableName;

    /// <summary>The key column name resolved for the search dialog (Java <c>m_keyColumnName</c>).</summary>
    private string? m_keyColumnName;

    /// <summary>The preferred size computed by <see cref="SetUI"/> (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>The tooltip text (Java <c>setToolTipText</c>).</summary>
    private string m_toolTipText = string.Empty;

    /// <summary>The tooltip provider of the editor and its controls (a WinForms control has no tooltip property).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click and hides it otherwise. Port of the Java inner class
    /// <c>VLookup_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VLookup_mouseAdapter
    {
        /// <summary>Creates the adapter for an editor (Java <c>VLookup_mouseAdapter(VLookup)</c>).</summary>
        /// <param name="adaptee">the editor.</param>
        public VLookup_mouseAdapter(VLookup adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VLookup m_adaptee;

        /// <summary>
        /// Shows the popup menu for a right-button click and hides it for any other click (Java
        /// <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source, or <see langword="null"/>.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                //	Java: popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
                var source = sender as Control ?? m_adaptee;
                m_adaptee.popupMenu.Show(source, e.Location);
            }
            else
            {
                //	Hide the popup if not right click â€” teo_sarca [ 1734802 ].
                m_adaptee.popupMenu.Close();
            }
        }
    }

    /// <summary>
    /// Creates the optional business-partner search lookup for a window (Java <c>createBPartner(int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <returns>the lookup, or <see langword="null"/> when the column could not be resolved.</returns>
    public static VLookup? CreateBPartner(int WindowNo)
    {
        const int AD_Column_ID = 3499; //	C_Invoice.C_BPartner_ID
        try
        {
            Lookup lookup = MLookupFactory.Get(Env.GetCtx(), WindowNo, 0, AD_Column_ID, DisplayType.Search);
            return new VLookup("C_BPartner_ID", false, false, true, lookup);
        }
        catch (Exception exception)
        {
            log.Log(LogLevel.Severe, "", exception);
        }

        return null;
    }

    /// <summary>
    /// Creates the optional product search lookup for a window (Java <c>createProduct(int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <returns>the lookup, or <see langword="null"/> when the column could not be resolved.</returns>
    public static VLookup? CreateProduct(int WindowNo)
    {
        const int AD_Column_ID = 3840; //	C_InvoiceLine.M_Product_ID
        try
        {
            Lookup lookup = MLookupFactory.Get(Env.GetCtx(), WindowNo, 0, AD_Column_ID, DisplayType.Search);
            return new VLookup("M_Product_ID", false, false, true, lookup);
        }
        catch (Exception exception)
        {
            log.Log(LogLevel.Severe, "", exception);
        }

        return null;
    }

    /// <summary>
    /// Creates the optional user search lookup for a window (Java <c>createUser(int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <returns>the lookup, or <see langword="null"/> when the column could not be resolved.</returns>
    public static VLookup? CreateUser(int WindowNo)
    {
        const int AD_Column_ID = 10443; //	AD_WF_Activity.AD_User_UD
        try
        {
            Lookup lookup = MLookupFactory.Get(Env.GetCtx(), WindowNo, 0, AD_Column_ID, DisplayType.Search);
            return new VLookup("AD_User_ID", false, false, true, lookup);
        }
        catch (Exception exception)
        {
            log.Log(LogLevel.Severe, "", exception);
        }

        return null;
    }

    /// <summary>
    /// Creates the detail editor for a column (Java
    /// <c>VLookup(String, boolean, boolean, boolean, Lookup)</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="lookup">the lookup, or <see langword="null"/> for a plain editor.</param>
    public VLookup(string columnName, bool mandatory, bool isReadOnly, bool isUpdateable, Lookup? lookup)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName;

        var windowNo = 0;
        var text = m_text!;
        var button = m_button!;
        var combo = m_combo!;
        text.Name = "VLookup Text - " + columnName;
        button.Name = "VLookup Button - " + columnName;
        combo.Name = "VLookup Combo - " + columnName;
        SetMandatory(mandatory);
        m_lookup = lookup;
        if (m_lookup is not null)
        {
            m_lookup.SetMandatory(mandatory);
            windowNo = m_lookup.GetWindowNo();
        }

        //	Set default m_isSOTrx from context.
        if (string.Equals(Env.GetContext(Env.GetCtx(), windowNo, "IsSOTrx"), "N", StringComparison.Ordinal))
        {
            m_isSOTrx = false;
        }

        //
        //	Java: setLayout(new BorderLayout()) â€” docking instead (see the type remarks).
        mouseAdapter = new VLookup_mouseAdapter(this); //	popup

        //	***	Text & Button	***
        //	Java: m_text.addActionListener(this) â€” a WinForms text box fires no action event, so ENTER is used.
        text.KeyDown += OnTextKeyDown;
        text.Enter += OnTextEnter;
        text.Leave += OnTextLeave;
        text.MouseClick += mouseAdapter.MouseClicked;
        //	Button
        button.Click += OnButtonClick;
        button.MouseClick += mouseAdapter.MouseClicked;
        button.TabStop = false; //	don't focus when tabbing
        button.Padding = Padding.Empty; //	Java: setMargin(new Insets(0, 0, 0, 0))
        button.Image = AIcon.GetIcon(columnName switch
        {
            "C_BPartner_ID" => BPartnerGlyph,
            "M_Product_ID" => ProductGlyph,
            _ => PickOpenGlyph,
        });

        //	*** VComboBox	***
        if (m_lookup is not null && m_lookup.GetDisplayType() != DisplayType.Search) //	No Search
        {
            combo.Name = "VLookup Combo";
            //	Don't have to fill up the combobox if it is readonly.
            if (!isReadOnly && isUpdateable)
            {
                m_lookup.FillComboBox(IsMandatory(), true, true, false);
            }

            //	Java: m_combo.setModel(m_lookup) â€” copy the lookup's elements (see the type remarks).
            SyncComboModel();
            combo.SelectedIndexChanged += OnComboSelectionChanged;
            combo.MouseClick += mouseAdapter.MouseClicked; //	popup
            //	FocusListener to refresh selection before opening.
            combo.Enter += OnComboEnter;
            combo.Leave += OnComboLeave;
        }

        //	Setup the user interface display.
        SetUI(true);

        //	ReadWrite - decides what components to show.
        if (isReadOnly || !isUpdateable || m_lookup is null)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        //	If mandatory, make sure something is selected.
        if (IsMandatory() && combo.GetItemCount() > 0)
        {
            combo.SelectedIndex = 0;
        }

        //	Create the Popup Menu.
        if (m_lookup is not null)
        {
            if ((m_lookup.GetDisplayType() == DisplayType.List
                 && Env.GetContextAsInt(Env.GetCtx(), "#AD_Role_ID") == 0)
                || m_lookup.GetDisplayType() != DisplayType.List) //	only system admins can change lists
            {
                if (!m_hasButton) //	Enable the info window from the pop-up menu if there is no button.
                {
                    mInfo = CreateMenuItem("Info", InfoGlyph);
                    mInfo.Click += OnInfoClick;
                    _ = popupMenu.Items.Add(mInfo);
                }

                mZoom = CreateMenuItem("Zoom", ZoomGlyph);
                mZoom.Click += OnZoomClick;
                _ = popupMenu.Items.Add(mZoom);
            }

            mRefresh = CreateMenuItem("Refresh", AIcon.Refresh);
            mRefresh.Click += OnRefreshClick;
            _ = popupMenu.Items.Add(mRefresh);
        }

        //	VBPartner quick entry link.
        if (columnName == "C_BPartner_ID")
        {
            mBPartnerNew = CreateMenuItem("New", InfoBPartnerGlyph);
            mBPartnerNew.Click += OnBPartnerNewClick;
            mBPartnerNew.Visible = IsReadWrite(); //	visible only if the field is editable â€” teo_sarca [ 1721710 ]
            _ = popupMenu.Items.Add(mBPartnerNew);
            mBPartnerUpd = CreateMenuItem("Update", InfoBPartnerGlyph);
            mBPartnerUpd.Click += OnBPartnerUpdateClick;
            _ = popupMenu.Items.Add(mBPartnerUpd);
        }

        //
        if (m_lookup is not null && LookupGetZoom() == 0 && mZoom is not null)
        {
            mZoom.Enabled = false;
        }

        Set_oldValue();
    }

    /// <summary>
    /// Disposes the editor: the components and the lookup are dropped and the combo is unbound (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Control.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null!;
            m_button = null!;
            m_lookup = null;
            m_mField = null;
            //
            if (m_combo is not null)
            {
                //	Java removes the focus/mouse listeners from the editor component and from the combo.
                m_combo.Enter -= OnComboEnter;
                m_combo.Leave -= OnComboLeave;
                m_combo.SelectedIndexChanged -= OnComboSelectionChanged;
                m_combo.MouseClick -= mouseAdapter.MouseClicked;
                //	Java: setModel(new DefaultComboBoxModel()) â€” remove reference.
                m_combo.SetModel(new List<object?>());
                m_combo = null!;
            }
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Sets the content and the size of the components (Java <c>setUI</c>).
    /// </summary>
    /// <param name="initial">whether the sizes and margins are computed.</param>
    private void SetUI(bool initial)
    {
        var text = m_text!;
        var button = m_button!;
        var combo = m_combo!;

        if (initial)
        {
            var size = text.GetPreferredSize(Size.Empty);
            m_preferredSize = size; //	causes r/o to be the same length
            combo.MinimumSize = size;
            MinimumSize = new Size(30, size.Height);
            FIELD_HIGHT = size.Height;
            //
            text.SetBorder(null);
            var buttonSize = new Size(size.Height, size.Height);
            button.MinimumSize = buttonSize;
            button.Size = buttonSize;
            m_button.Width = buttonSize.Width;
        }

        //	What to show â€” Java (VLookup.java:484-532) removes and re-adds the components in a BorderLayout: m_text CENTER, m_combo SOUTH
        //	(or m_combo CENTER for a non-search combo), m_button EAST. The port uses the ported BorderLayout, which keeps the editor in
        //	CENTER and the button in its natural (square) EAST width.
        Controls.Remove(m_combo); //	Need to attach m_combo to a parent for event processing in info panels.
        Controls.Remove(m_button);
        Controls.Remove(m_text);

        var editorLayout = m_editorLayout ??= CreateEditorLayout();
        //
        if (!IsReadWrite())
        {
            //	r/o â€” show text & button only
            editorLayout.Add(this, m_text, Compiere.Swing.Layout.BorderLayout.CENTER);
            editorLayout.Add(this, m_combo, Compiere.Swing.Layout.BorderLayout.SOUTH);
            if (m_lookup is null || m_lookup.GetDisplayType() == DisplayType.Search)
            {
                editorLayout.Add(this, m_button, Compiere.Swing.Layout.BorderLayout.EAST);
                m_hasButton = true;
            }

            m_combo.Visible = false;

            m_text.SetReadWrite(false);
            m_combo.SetReadWrite(false);
            m_comboActive = false;
        }
        else if (m_lookup is not null && m_lookup.GetDisplayType() != DisplayType.Search) //	show m_combo if not Search
        {
            SetBorder(null);
            editorLayout.Add(this, m_combo, Compiere.Swing.Layout.BorderLayout.CENTER);
            m_combo.Visible = true;
            m_comboActive = true;
        }
        else //	Search or unstable â€” show m_text & m_button
        {
            editorLayout.Add(this, m_text, Compiere.Swing.Layout.BorderLayout.CENTER);
            editorLayout.Add(this, m_button, Compiere.Swing.Layout.BorderLayout.EAST);
            m_hasButton = true;
            //
            m_text.SetReadWrite(true);
            m_combo.Visible = false;
            m_comboActive = false;
            editorLayout.Add(this, m_combo, Compiere.Swing.Layout.BorderLayout.SOUTH);
        }

        //	Keep the editor at the field height: a WinForms ComboBox derives its height from its font and can be a few pixels
        //	taller than the text field (33 vs 31 in the tree dump), which made it bleed into the neighbouring row.
        if (FIELD_HIGHT > 0 && m_combo.Height != FIELD_HIGHT)
        {
            m_combo.Height = FIELD_HIGHT;
        }

    }

    /// <summary>The editor's layout manager (Java's <c>BorderLayout</c> set in <see cref="SetUI"/>).</summary>
    private Compiere.Swing.Layout.BorderLayout? m_editorLayout;

    /// <summary>Creates the BorderLayout the editor's m_text/m_button/m_combo are placed in (Java <c>setLayout(new BorderLayout())</c>).</summary>
    /// <returns>the layout, docked to fill this panel.</returns>
    private Compiere.Swing.Layout.BorderLayout CreateEditorLayout()
    {
        var layout = new Compiere.Swing.Layout.BorderLayout();
        SetLayout(layout);
        return layout;
    }

    /// <summary>
    /// Returns the size <see cref="SetUI"/> computed for this editor (Java's <c>setPreferredSize</c>); before the first
    /// computation the normal one applies.
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    /// <remarks>A WinForms <see cref="Control.PreferredSize"/> is read-only, so Java's <c>setPreferredSize</c> is carried
    /// out by overriding this member â€” the value a parent layout asks the control for.</remarks>
    public override Size GetPreferredSize(Size proposedSize)
        //	A WinForms ComboBox cannot be shorter than its font allows (33 px vs the 31 px text field at 200 % DPI), so the editor's
        //	preferred height must be the taller of the two - otherwise the combo overflowed its 31 px row and touched the row below.
        => m_preferredSize.IsEmpty
            ? base.GetPreferredSize(proposedSize)
            : new Size(m_preferredSize.Width, Math.Max(m_preferredSize.Height, m_combo.Height));

    /// <summary>Sets the read-write state and re-lays the components (Java <c>setReadWrite</c>).</summary>
    /// <param name="value">whether data can be entered.</param>
    public void SetReadWrite(bool value)
    {
        var combo = m_combo!;
        var readWrite = value;
        if (m_lookup is null)
        {
            readWrite = false;
        }

        if (combo.IsReadWrite() != value)
        {
            combo.SetReadWrite(readWrite);
            SetUI(false);
            if (value && m_comboActive)
            {
                m_settingValue = true; //	disable actions
                Refresh();
                m_settingValue = false;
            }

            if (m_comboActive)
            {
                SetValue(m_value);
            }
        }

        //	If the field is readonly the BPartner new option should be hidden â€” teo_sarca [ 1721710 ].
        if (mBPartnerNew is not null)
        {
            mBPartnerNew.Visible = value;
        }
    }

    /// <summary>Whether the lookup is read-write (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_combo?.IsReadWrite() ?? false;

    /// <summary>Sets the mandatory state of the combo and of the text field (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    public void SetMandatory(bool mandatory)
    {
        m_combo?.SetMandatory(mandatory);
        m_text?.SetMandatory(mandatory);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_combo?.IsMandatory() ?? false;

    /// <summary>Whether a value is currently being set (Java <c>isValueBeingSet</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsValueBeingSet() => m_settingValue;

    /// <summary>Sets the background colour of the text field and of the combo (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color)
    {
        if (m_text is not null)
        {
            m_text.BackColor = color;
        }

        if (m_combo is not null)
        {
            m_combo.BackColor = color;
        }
    }

    /// <summary>Sets the background according to the error state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">whether the value is in error.</param>
    public void SetBackground(bool error)
    {
        m_text?.SetBackground(error);
        m_combo?.SetBackground(error);
    }

    /// <summary>Sets the foreground colour of the text field and of the combo (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color)
    {
        if (m_text is not null)
        {
            m_text.ForeColor = color;
        }

        if (m_combo is not null)
        {
            m_combo.ForeColor = color;
        }
    }

    /// <summary>Requests the focus for the active component (Java <c>requestFocus</c>).</summary>
    public void RequestFocus()
    {
        if (m_lookup is not null && m_lookup.GetDisplayType() != DisplayType.Search)
        {
            _ = m_combo!.Focus();
        }
        else
        {
            _ = m_text!.Focus();
        }
    }

    /// <summary>
    /// Sets the editor to a value, resolving its display text through the lookup (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the new value.</param>
    public void SetValue(object? value)
    {
        log.Fine(m_columnName + "=" + value);
        var text = m_text!;
        var combo = m_combo!;
        m_settingValue = true; //	disable actions
        m_value = value;

        //	Set both for switching.
        if (value is null)
        {
            combo.SetValue(value);
            text.Text = string.Empty;
            m_lastDisplay = "";
            m_settingValue = false;
            return;
        }

        if (m_lookup is null)
        {
            combo.SetValue(value);
            text.Text = value.ToString() ?? string.Empty;
            m_lastDisplay = value.ToString() ?? string.Empty;
            m_settingValue = false;
            return;
        }

        //	must call m_combo.setValue after m_lookup as loading of combo data might happen in m_lookup.getDisplay.
        m_lastDisplay = m_lookup.GetDisplay(value) ?? string.Empty;
        combo.SetValue(value);

        if (m_lastDisplay == "<-1>")
        {
            m_lastDisplay = "";
            m_value = null;
        }

        var notFound = m_lastDisplay.StartsWith('<') && m_lastDisplay.EndsWith('>');
        text.Text = m_lastDisplay;
        text.SelectionStart = 0; //	show beginning

        //	Nothing showing in Combo and should be showing.
        if (combo.SelectedItem is null
            && (m_comboActive || (m_inserting && m_lookup.GetDisplayType() != DisplayType.Search)))
        {
            //	lookup found nothing too
            if (notFound)
            {
                log.Finest(m_columnName + "=" + value + ": Not found - " + m_lastDisplay);
                //	we may have a new value
                _ = LookupRefresh();
                combo.SetValue(value);
                m_lastDisplay = m_lookup.GetDisplay(value) ?? string.Empty;
                text.Text = m_lastDisplay;
                text.SelectionStart = 0; //	show beginning
                notFound = m_lastDisplay.StartsWith('<') && m_lastDisplay.EndsWith('>');
            }

            if (notFound) //	<key>
            {
                m_value = null;
                ActionCombo(null); //	data binding
                log.Fine(m_columnName + "=" + value + ": Not found");
            }
            //	we have lookup
            else if (combo.SelectedItem is null)
            {
                var pair = m_lookup.Get(value);
                if (pair is not null)
                {
                    log.Fine(m_columnName + " added to combo - " + pair);
                    //	Add to Combo
                    combo.AddElement(pair);
                    combo.SetValue(value);
                }
            }

            //	Not in Lookup â€” set to Null.
            if (combo.SelectedItem is null)
            {
                log.Info(m_columnName + "=" + value + ": not in Lookup - set to NULL");
                ActionCombo(null); //	data binding (calls setValue again)
                m_value = null;
            }
        }

        m_settingValue = false;
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> sets the new value and records whether it is
    /// an insertion (Java <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (m_stopediting)
        {
            return;
        }

        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            m_inserting = string.Equals(evt.OldValue?.ToString(), GridField.INSERTING, StringComparison.Ordinal);
            SetValue(evt.NewValue);
            m_inserting = false;
        }
    }

    /// <summary>Returns the editor value â€” the combo's value while the combo is active, otherwise the held value (Java
    /// <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetValue() => m_comboActive ? m_combo!.GetValue() : m_value;

    /// <summary>The combo box while it is the active component, otherwise <see langword="null"/> (Java <c>getCombo</c>).</summary>
    /// <returns>the combo, or <see langword="null"/>.</returns>
    public object? GetCombo() => m_comboActive ? m_combo : null;

    /// <summary>The display text of the value (Java <c>getDisplay</c>).</summary>
    /// <returns>the display text.</returns>
    public string GetDisplay()
    {
        string? retValue;
        if (m_comboActive)
        {
            retValue = m_combo!.GetDisplay();
        }
        //	check lookup
        else if (m_lookup is null)
        {
            retValue = m_value?.ToString();
        }
        else
        {
            retValue = m_lookup.GetDisplay(m_value);
        }

        return retValue ?? string.Empty;
    }

    /// <summary>
    /// Sets the field and, when the lookup supports it, enables the auto completion and adds the value-preference and
    /// record-info menu entries (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null && MRole.GetDefault().IsShowPreference())
        {
            _ = ValuePreference.AddMenu(OnPopupMenuAction, popupMenu);
        }

        if (m_mField is not null)
        {
            _ = RecordInfo.AddMenu(OnPopupMenuAction, popupMenu);
        }

        if (mField is not null && mField.IsAutocomplete()
            && m_lookup is MLookup
            && m_lookup.GetDisplayType() == DisplayType.Search)
        {
            EnableLookupAutocomplete();
        }
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>
    /// Action listener â€” data binding (Java <c>actionPerformed</c>): the preference/record-info commands, the combo selection,
    /// the button, the text entry and the popup items.
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (m_settingValue || m_settingFocus || m_stopediting)
        {
            return;
        }

        log.Config(m_columnName + " - " + actionCommand + ", ComboValue=" + m_combo!.SelectedItem
                   + ", TextValue=" + m_text!.GetDisplay());

        //	Preference
        if (string.Equals(actionCommand, ValuePreference.NAME, StringComparison.Ordinal))
        {
            if (MRole.GetDefault().IsShowPreference())
            {
                _ = ValuePreference.Start(m_mField!, GetValue(), GetDisplay());
            }

            return;
        }

        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            RecordInfo.Start(m_mField!);
            return;
        }

        //	Combo Selection
        if (ReferenceEquals(source, m_combo))
        {
            var value = GetValue();
            var selected = m_combo.SelectedItem;
            if (selected is not null)
            {
                var text = selected.ToString() ?? string.Empty;
                //	don't allow selection of inactive
                if (text.StartsWith(MLookup.INACTIVE_S, StringComparison.Ordinal)
                    && text.EndsWith(MLookup.INACTIVE_E, StringComparison.Ordinal))
                {
                    log.Info(m_columnName + " - selection inactive set to NULL");
                    value = null;
                }
            }

            ActionCombo(value); //	data binding
        }
        //	Button pressed
        else if (ReferenceEquals(source, m_button))
        {
            ActionButton("");
        }
        //	Text entered
        else if (ReferenceEquals(source, m_text))
        {
            ActionText();
        }
    }

    /// <summary>
    /// Registers an action listener on the text field and the combo (Java <c>addActionListener</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>
    /// Registers an item listener on the combo (Java <c>addItemListener</c>); a WinForms combo has one selection event, so the
    /// handler is subscribed to <see cref="ListControl.SelectedIndexChanged"/>.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddItemListener(EventHandler listener)
    {
        if (m_combo is not null)
        {
            m_combo.SelectedIndexChanged += listener;
        }
    }

    /// <summary>
    /// Action â€” combo: reports the new value to the vetoable-change listeners and, when the value actually changed outside
    /// a bound grid, sets it (Java <c>actionCombo</c>, the documented data-binding cycle).
    /// </summary>
    /// <param name="value">the new value.</param>
    /// <remarks>
    /// Java's <c>protected</c> method is widened to <c>protected internal</c> because the same-namespace
    /// <c>VLookupAutoCompleter</c> is not a subclass (the widening <c>CDialog</c> also documents).
    /// </remarks>
    protected internal void ActionCombo(object? value)
    {
        log.Fine("Value=" + value);
        try
        {
            //	-> GridController.vetoableChange
            FireVetoableChange(m_columnName, m_value, value);
        }
        catch (PropertyVetoException exception)
        {
            log.Log(LogLevel.Severe, m_columnName, exception);
            return;
        }

        //	is the value updated ?
        var updated = false;

        var updatedValue = value;
        if (updatedValue is object?[] array && array.Length > 0)
        {
            updatedValue = array[0];
        }

        if (updatedValue is null && m_value is null)
        {
            updated = true;
        }
        else if (updatedValue is not null && updatedValue.Equals(m_value))
        {
            updated = true;
        }

        if (!updated)
        {
            //	happens if VLookup is used outside of APanel/GridController (no property listener)
            log.Fine(m_columnName + " - Value explicitly set - new=" + updatedValue + ", old=" + m_value);
            SetValue(updatedValue);
        }
    }

    /// <summary>
    /// Action â€” button: opens the selection dialog of the lookup and applies its result (Java <c>actionButton</c>).
    /// </summary>
    /// <param name="queryValue">the initial query value.</param>
    private void ActionButton(string queryValue)
    {
        m_button!.Enabled = false; //	disable double click
        if (m_lookup is null)
        {
            return; //	leave button disabled
        }

        _ = m_text!.Focus(); //	closes other editors
        var frame = FindForm() ?? Form.ActiveForm;

        /*
         *  Three return options:
         *  - Value Selected & OK pressed   => store result => result has value
         *  - Cancel pressed                => store null   => result == null && cancelled
         *  - Window closed                 -> ignore       => result == null && !cancelled
         */
        object[]? result = null;
        var cancelled = false;
        var multipleSelection = false;
        var record_id = 0;
        //
        var col = m_lookup.GetColumnName() ?? string.Empty; //	fully qualified name
        if (col.IndexOf('.') != -1)
        {
            col = col[(col.IndexOf('.') + 1)..];
        }

        //	Zoom / Validation
        var whereClause = GetWhereClause();
        //
        log.Fine(col
                 + ", Zoom=" + LookupGetZoom()
                 + " (" + whereClause + ")");
        //
        //	If the record has a value (ID) find the name.  The displayed text could be different.
        if (queryValue.Length == 0 && GetValue() is not null && !GetValue()!.Equals(""))
        {
            var currentValue = GetValue();
            try
            {
                //	Java: ((Number)currentValue).intValue() â€” every numeric boxed type is accepted.
                record_id = currentValue switch
                {
                    int intValue => intValue,
                    short shortValue => shortValue,
                    long longValue => (int)longValue,
                    decimal decimalValue => (int)decimalValue,
                    double doubleValue => (int)doubleValue,
                    _ => throw new InvalidCastException("Not a number: " + currentValue),
                };
                queryValue = "";
            }
            catch (Exception)
            {
                //	Can't cast the string "" to a number.
            }
        }

        //
        var resetValue = false; //	reset value so that is always treated as new entry
        var infoFactoryClass = LookupGetInfoFactoryClass();
        if (!string.IsNullOrWhiteSpace(infoFactoryClass))
        {
            try
            {
                //	Java: loadClass(infoFactoryClass).newInstance() â€” the port creates the ported factory by name.
                var factoryType = Type.GetType(infoFactoryClass, true)!;
                var factory = (InfoFactory)Activator.CreateInstance(factoryType)!;
                if (m_tableName is null)
                {
                    //	sets table name & key column
                    var rsql = GetDirectAccessSql("*");
                    if (string.IsNullOrEmpty(rsql))
                    {
                        m_button.Enabled = false;
                        return;
                    }
                }

                //	multipleSelection assumed false for custom info windows
                var customInfo = factory.Create(frame, true, m_lookup.GetWindowNo(),
                    m_tableName!, m_keyColumnName!, record_id, queryValue, multipleSelection, whereClause);
                cancelled = ShowInfoWindow(frame, customInfo);
                result = customInfo.GetSelectedKeys();
            }
            catch (Exception exception)
            {
                log.Log(LogLevel.Severe, "Failed to load custom InfoFactory - " + exception.Message, exception);
            }
        }
        else if (col == "M_Product_ID")
        {
            //	Reset
            ResetTabInfo();
            //
            var M_Warehouse_ID = GetContextAsInt(m_lookup.GetWindowNo(), "M_Warehouse_ID");
            var M_PriceList_ID = GetContextAsInt(m_lookup.GetWindowNo(), "M_PriceList_ID");
            //
            if (m_mField is not null)
            {
                var AD_Table_ID = GetTableId(m_mField.GetAD_Column_ID());
                //	TODO hard-coded â€” add to AD_Column?
                multipleSelection = MOrderLine.Table_ID == AD_Table_ID
                                    || MInvoiceLine.Table_ID == AD_Table_ID
                                    || I_PP_Product_BOMLine.Table_ID == AD_Table_ID
                                    || MProductPrice.Table_ID == AD_Table_ID;
            }

            //	Show Info
            var ip = new InfoProduct(frame, true, m_lookup.GetWindowNo(),
                M_Warehouse_ID, M_PriceList_ID, record_id, queryValue, multipleSelection, true, whereClause);
            cancelled = ShowInfoWindow(frame, ip);
            result = ip.GetSelectedKeys();
            resetValue = true;
        }
        else if (col == "C_BPartner_ID")
        {
            ResetTabInfo();
            //
            SetIsSOTrx(m_isSOTrxEnvOverride, false);
            //	If we have a record id, set isSOMatch
            if (record_id > 0)
            {
                var trxName = Trx.CreateTrxName();
                var bp = new MBPartner(Env.GetCtx(), record_id, trxName);
                m_isSOMatch = (m_isSOTrx && bp.IsCustomer == "Y") || (!m_isSOTrx && bp.IsVendor == "Y");
                Trx.Get(trxName, false)?.Close();
            }

            //
            var ip = new InfoBPartner(frame, true, m_lookup.GetWindowNo(), record_id,
                queryValue, m_isSOTrx, m_isSOMatch, multipleSelection, true, whereClause);
            cancelled = ShowInfoWindow(frame, ip);
            result = ip.GetSelectedKeys();
        }
        else //	General Info
        {
            if (m_tableName is null)
            {
                //	sets table name & key column
                var rsql = GetDirectAccessSql("*");
                if (string.IsNullOrEmpty(rsql))
                {
                    m_button.Enabled = false;
                    return;
                }
            }

            //
            var generalInfo = Info.Create(frame, true, m_lookup.GetWindowNo(), m_tableName!,
                m_keyColumnName!, record_id, queryValue, multipleSelection, true, whereClause);
            cancelled = ShowInfoWindow(frame, generalInfo);
            result = generalInfo.GetSelectedKeys();
        }

        if (IsReadWrite())
        {
            //	Result
            if (result is not null && result.Length > 0)
            {
                log.Config(m_columnName + " - Result = " + result + " (" + result.GetType().Name + ")");
                //	make sure that value is in cache
                _ = m_lookup.GetDirect(result[0], false, true);
                if (resetValue)
                {
                    ActionCombo(null);
                }

                //	juddm added logic for multi-select handling
                if (result.Length > 1)
                {
                    ActionCombo(result); //	data binding
                }
                else
                {
                    ActionCombo(result[0]);
                }
            }
            else if (cancelled)
            {
                log.Config(m_columnName + " - Result = null (cancelled)");
                ActionCombo(null);
            }
            else
            {
                log.Config(m_columnName + " - Result = null (not cancelled)");
                SetValue(m_value); //	to re-display value
            }

            //
            _ = m_text!.Focus();
        }
        else
        {
            log.Config(m_columnName + " - Field not writable.  No change.");
        }

        m_button.Enabled = true;
    }

    /// <summary>
    /// Combines the lookup's zoom query and validation into the where clause of the selection dialog (Java
    /// <c>getWhereClause</c>).
    /// </summary>
    /// <returns>the where clause, or "".</returns>
    private string GetWhereClause()
    {
        var whereClause = "";
        if (m_lookup is null)
        {
            return "";
        }

        if (LookupGetZoomQuery() is not null)
        {
            whereClause = LookupGetZoomQuery()!.GetWhereClause();
        }

        var validation = LookupGetValidation();
        if (whereClause.Length == 0)
        {
            whereClause = validation;
        }
        else if (validation.Length > 0)
        {
            whereClause += " AND " + validation;
        }

        if (whereClause.IndexOf('@') != -1)
        {
            var validated = ParseContext(Env.GetCtx(), m_lookup.GetWindowNo(), whereClause, false);
            if (validated.Length == 0)
            {
                log.Severe(m_columnName + " - Cannot Parse=" + whereClause);
            }
            else
            {
                log.Fine(m_columnName + " - Parsed: " + validated);
                return validated;
            }
        }

        return whereClause;
    }

    /// <summary>
    /// Action â€” text: resolves the typed text to a unique ID, otherwise opens the selection dialog (Java <c>actionText</c>).
    /// </summary>
    private void ActionText()
    {
        var text = m_text!.Text;
        //	Nothing entered, just pressing enter again => ignore â€” teo_sarca BF [ 1834399 ].
        if (text is not null && text.Length > 0 && text.Equals(m_lastDisplay, StringComparison.Ordinal))
        {
            log.Finest("Nothing entered [SKIP]");
            return;
        }

        //	Nothing entered
        if (text is null || text.Length == 0 || text == "%")
        {
            ActionButton(text ?? string.Empty);
            return;
        }

        text = text.ToUpperInvariant();
        log.Config(m_columnName + " - " + text);

        //	Exact first
        var rSQL = GetDirectAccessSql(text);
        if (string.IsNullOrEmpty(rSQL))
        {
            //	Search should have been disabled for this field.
            log.Severe("Search enabled on field " + m_columnName + ". Associated table has no standard/identifier columns.");
            return;
        }

        var finalSQL = Msg.ParseTranslation(Env.GetCtx(), rSQL);
        var id = -3;
        try
        {
            using var pstmt = DB.PrepareStatement(finalSQL);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                id = JdbcRead.GetInt(rs, 0); //	first
                if (rs.Read())
                {
                    id = -1; //	only if unique
                }
            }
        }
        catch (Exception exception)
        {
            log.Log(LogLevel.Severe, finalSQL, exception);
            id = -2;
        }

        //	Try like
        if (id == -3)
        {
            rSQL = GetDirectAccessSql(Info.GetSQLText(text));
            if (string.IsNullOrEmpty(rSQL))
            {
                //	Search should have been disabled for this field.
                log.Severe("Search enabled on field " + m_columnName + ". Associated table has no standard/identifier columns.");
                return;
            }

            finalSQL = Msg.ParseTranslation(Env.GetCtx(), rSQL);
            try
            {
                using var pstmt = DB.PrepareStatement(finalSQL);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    id = JdbcRead.GetInt(rs, 0); //	first
                    if (rs.Read())
                    {
                        id = -1; //	only if unique
                    }
                }
            }
            catch (Exception exception)
            {
                log.Log(LogLevel.Severe, finalSQL, exception);
                id = -2;
            }
        }

        //	No (unique) result
        if (id <= 0)
        {
            if (id == -3)
            {
                log.Fine(m_columnName + " - Not Found - " + finalSQL);
            }
            else
            {
                log.Fine(m_columnName + " - Not Unique - " + finalSQL);
            }

            m_value = null; //	force re-display
            ActionButton(m_text.Text);
            return;
        }

        log.Fine(m_columnName + " - Unique ID=" + id);
        m_value = null; //	forces re-display if value is unchanged but text updated and still unique
        ResetTabInfo();
        ActionCombo(id); //	data binding
        //
        //	Don't request focus if value was solved â€” teo_sarca [ 2552901 ].
        if (id <= 0)
        {
            _ = m_text.Focus();
        }
    }

    /// <summary>
    /// Generates the access SQL that resolves the typed text to the ID of the value (Java <c>getDirectAccessSQL</c>): the
    /// hard-coded table cases, the table reference of the lookup and the well-known identifier columns of a table-direct
    /// reference, each restricted by the where clause and the role's access SQL.
    /// </summary>
    /// <param name="text">the upper-case text for the LIKE comparison.</param>
    /// <returns>the SQL, or "" when the table has no standard/identifier columns.</returns>
    private string GetDirectAccessSql(string text)
    {
        //	Load Table and key Column
        m_tableName = MQuery.GetZoomTableName(m_columnName);
        m_keyColumnName = MQuery.GetZoomColumnName(m_columnName);

        var sql = new StringBuilder();
        //
        if (m_columnName == "M_Product_ID")
        {
            _ = sql.Append("SELECT M_Product_ID FROM M_Product WHERE (");
            if (text.StartsWith('@') && text.EndsWith('@'))
            {
                _ = sql.Append("UPPER(Name) LIKE  ")
                    .Append(DB.To_String(text[1..^1])).Append(')');
            }
            else
            {
                _ = sql.Append("UPPER(Value) LIKE ").Append(DB.To_String(text))
                    .Append(" OR UPPER(Name) LIKE ").Append(DB.To_String(text))
                    .Append(" OR UPPER(SKU) LIKE ").Append(DB.To_String(text))
                    .Append(" OR UPPER(UPC) LIKE ").Append(DB.To_String(text)).Append(')');
            }
        }
        else if (m_columnName == "C_BPartner_ID")
        {
            _ = sql.Append("SELECT C_BPartner_ID FROM C_BPartner WHERE (");
            //	Put query string in Name if not fully numeric.
            if (!Regex.IsMatch(text, "\\D")) //	If text has no non-digit characters ...
            {
                //	search against the Value field
                _ = sql.Append("UPPER(Value) LIKE ").Append(DB.To_String(text));
            }
            else
            {
                //	A few non-digit characters might be in the name. E.g. 451Group, 1st Choice, ...
                _ = sql.Append("UPPER(Name) LIKE ").Append(DB.To_String(text));
            }

            _ = sql.Append(')');
        }
        else if (m_columnName == "C_Order_ID")
        {
            _ = sql.Append("SELECT C_Order_ID FROM C_Order WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (m_columnName == "C_Invoice_ID")
        {
            _ = sql.Append("SELECT C_Invoice_ID FROM C_Invoice WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (m_columnName == "M_InOut_ID")
        {
            _ = sql.Append("SELECT M_InOut_ID FROM M_InOut WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (m_columnName == "C_Payment_ID")
        {
            _ = sql.Append("SELECT C_Payment_ID FROM C_Payment WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (m_columnName == "GL_JournalBatch_ID")
        {
            _ = sql.Append("SELECT GL_JournalBatch_ID FROM GL_JournalBatch WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (m_columnName == "SalesRep_ID")
        {
            _ = sql.Append("SELECT AD_User_ID FROM AD_User WHERE UPPER(Name) LIKE ")
                .Append(DB.To_String(text));
            m_tableName = "AD_User";
            m_keyColumnName = "AD_User_ID";
        }

        //	Predefined
        if (sql.Length > 0)
        {
            var wc = GetWhereClause();
            if (wc.Length > 0)
            {
                _ = sql.Append(" AND ").Append(wc);
            }

            _ = sql.Append(" AND IsActive='Y'");
            //	***
            log.Finest(m_columnName + " (predefined) " + sql);
            return MRole.GetDefault().AddAccessSQL(sql.ToString(),
                m_tableName!, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        }

        //	Check if it is a Table Reference
        if (m_lookup is MLookup mLookup)
        {
            var AD_Reference_ID = mLookup.GetAD_Reference_Value_ID();
            if (AD_Reference_ID != 0)
            {
                const string query = "SELECT kc.ColumnName, dc.ColumnName, t.TableName "
                                     + "FROM AD_Ref_Table rt"
                                     + " INNER JOIN AD_Column kc ON (rt.AD_Key=kc.AD_Column_ID)"
                                     + " INNER JOIN AD_Column dc ON (rt.AD_Display=dc.AD_Column_ID)"
                                     + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID) "
                                     + "WHERE rt.AD_Reference_ID=?";
                string? displayColumnName = null;
                try
                {
                    using var pstmt = DB.PrepareStatement(query, new List<object?> { AD_Reference_ID });
                    using var rs = pstmt.ExecuteReader();
                    if (rs.Read())
                    {
                        m_keyColumnName = JdbcRead.GetString(rs, 0);
                        displayColumnName = JdbcRead.GetString(rs, 1);
                        m_tableName = JdbcRead.GetString(rs, 2);
                    }
                }
                catch (Exception exception)
                {
                    log.Log(LogLevel.Severe, query, exception);
                }

                if (displayColumnName is not null)
                {
                    sql = new StringBuilder();
                    _ = sql.Append("SELECT ").Append(m_keyColumnName)
                        .Append(" FROM ").Append(m_tableName)
                        .Append(" WHERE UPPER(").Append(displayColumnName)
                        .Append(") LIKE ").Append(DB.To_String(text))
                        .Append(" AND IsActive='Y'");
                    var wc = GetWhereClause();
                    if (wc.Length > 0)
                    {
                        _ = sql.Append(" AND ").Append(wc);
                    }

                    //	***
                    log.Finest(m_columnName + " (Table) " + sql);
                    return MRole.GetDefault().AddAccessSQL(sql.ToString(),
                        m_tableName!, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
                }
            } //	Table Reference
        } //	MLookup

        //	Check Well Known Columns of Table â€” assumes TableDir
        const string tableQuery = "SELECT t.TableName, c.ColumnName "
                                  + "FROM AD_Column c "
                                  + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID AND t.IsView='N') "
                                  + "WHERE (c.ColumnName IN ('DocumentNo', 'Value', 'Name') OR c.IsIdentifier='Y')"
                                  + " AND c.AD_Reference_ID IN (10,14)"
                                  + " AND EXISTS (SELECT * FROM AD_Column cc WHERE cc.AD_Table_ID=t.AD_Table_ID"
                                  + " AND cc.IsKey='Y' AND cc.ColumnName=?)";
        sql = new StringBuilder();
        try
        {
            using var pstmt = DB.PrepareStatement(tableQuery, new List<object?> { m_keyColumnName });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                if (sql.Length != 0)
                {
                    _ = sql.Append(" OR ");
                }

                m_tableName = JdbcRead.GetString(rs, 0);
                _ = sql.Append("UPPER(").Append(JdbcRead.GetString(rs, 1)).Append(") LIKE ").Append(DB.To_String(text));
            }
        }
        catch (Exception exception)
        {
            log.Log(LogLevel.Severe, tableQuery, exception);
        }

        //	Return null if nothing found.
        if (sql.Length == 0)
        {
            log.Finest(m_columnName + " (TableDir) - no standard/identifier columns");
            return "";
        }

        //
        var retValue = new StringBuilder("SELECT ")
            .Append(m_columnName).Append(" FROM ").Append(m_tableName)
            .Append(" WHERE (").Append(sql).Append(')')
            .Append(" AND IsActive='Y'");
        var where = GetWhereClause();
        if (where.Length > 0)
        {
            _ = retValue.Append(" AND ").Append(where);
        }

        //	***
        log.Finest(m_columnName + " (TableDir) " + sql);
        return MRole.GetDefault().AddAccessSQL(retValue.ToString(),
            m_tableName!, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
    }

    /// <summary>
    /// Action â€” special BPartner screen (Java <c>actionBPartner</c>).
    /// </summary>
    /// <param name="newRecord">whether a new record should be created.</param>
    private void ActionBPartner(bool newRecord)
    {
        var lookup = m_lookup!;
        var vbp = new VBPartner(FindForm() ?? Form.ActiveForm, lookup.GetWindowNo());
        var BPartner_ID = 0;
        //	if update, get current value
        if (!newRecord)
        {
            if (m_value is int intValue)
            {
                BPartner_ID = intValue;
            }
            else if (m_value is not null)
            {
                BPartner_ID = int.Parse(m_value.ToString() ?? "0", CultureInfo.InvariantCulture);
            }
        }

        _ = vbp.LoadBPartner(BPartner_ID);
        var owner = FindForm() ?? Form.ActiveForm;
        if (owner is null)
        {
            vbp.ShowDialog();
        }
        else
        {
            vbp.ShowDialog(owner);
        }
        //	get result
        var result = vbp.GetC_BPartner_ID();
        if (result == 0 //	0 = not saved
            && result == BPartner_ID) //	the same
        {
            return;
        }

        //	Maybe new BPartner â€” put in cache
        _ = lookup.GetDirect(result, false, true);

        ActionCombo(result); //	data binding
    }

    /// <summary>
    /// Action â€” zoom: builds the zoom query of the value and opens the target window (Java <c>actionZoom</c>).
    /// </summary>
    /// <param name="selectedItem">the selected combo item.</param>
    private void ActionZoom(object? selectedItem)
    {
        if (m_lookup is null)
        {
            return;
        }

        //
        var zoomQuery = LookupGetZoomQuery();
        var value = GetValue();
        if (value is null)
        {
            value = selectedItem;
        }

        //	If not already exist or exact value
        if (zoomQuery is null || value is not null)
        {
            zoomQuery = new MQuery(); //	ColumnName might be changed in MTab.validateQuery
            string? keyTableName = null;
            string? keyColumnName = null;
            //	Check if it is a Table Reference
            if (m_lookup is MLookup mLookup)
            {
                var AD_Reference_ID = mLookup.GetAD_Reference_Value_ID();
                if (DisplayType.List == m_lookup.GetDisplayType())
                {
                    keyColumnName = "AD_Ref_List_ID";
                    keyTableName = "AD_Ref_List";
                    value = DB.GetSQLValue(null, "SELECT AD_Ref_List_ID FROM AD_Ref_List WHERE AD_Reference_ID=? AND Value=?",
                        AD_Reference_ID, value);
                }
                else
                {
                    if (AD_Reference_ID != 0)
                    {
                        const string query = "SELECT kc.ColumnName, kt.TableName"
                                             + " FROM AD_Ref_Table rt"
                                             + " INNER JOIN AD_Column kc ON (rt.AD_Key=kc.AD_Column_ID)"
                                             + " INNER JOIN AD_Table kt ON (rt.AD_Table_ID=kt.AD_Table_ID)"
                                             + " WHERE rt.AD_Reference_ID=?";
                        try
                        {
                            using var pstmt = DB.PrepareStatement(query, new List<object?> { AD_Reference_ID });
                            using var rs = pstmt.ExecuteReader();
                            if (rs.Read())
                            {
                                keyColumnName = JdbcRead.GetString(rs, 0);
                                keyTableName = JdbcRead.GetString(rs, 1);
                            }
                        }
                        catch (Exception exception)
                        {
                            log.Log(LogLevel.Severe, query, exception);
                        }
                    } //	Table Reference
                }
            } //	MLookup

            if (!string.IsNullOrEmpty(keyColumnName))
            {
                zoomQuery.AddRestriction(keyColumnName!, MQuery.EQUAL, value);
                zoomQuery.SetZoomColumnName(keyColumnName);
                zoomQuery.SetZoomTableName(keyTableName);
            }
            else
            {
                zoomQuery.AddRestriction(m_columnName, MQuery.EQUAL, value);
                if (m_columnName.IndexOf('.') > 0)
                {
                    zoomQuery.SetZoomColumnName(m_columnName[(m_columnName.IndexOf('.') + 1)..]);
                    zoomQuery.SetZoomTableName(m_columnName[..m_columnName.IndexOf('.')]);
                }
                else
                {
                    zoomQuery.SetZoomColumnName(m_columnName);
                    //	remove _ID to get table name
                    zoomQuery.SetZoomTableName(m_columnName[..^3]);
                }
            }

            zoomQuery.SetZoomValue(value);

            zoomQuery.SetRecordCount(1); //	guess
        }

        var AD_Window_ID = LookupGetZoom(zoomQuery);
        //
        log.Info(m_columnName + " - AD_Window_ID=" + AD_Window_ID
                 + " - Query=" + zoomQuery + " - Value=" + value);
        //
        Cursor = Cursors.WaitCursor;
        //
        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, zoomQuery, false))
        {
            Cursor = Cursors.Default;
            var pp = CLogger.RetrieveError();
            var message = pp is null ? "AccessTableNoView" : pp.Value;
            ADialog.Error(m_lookup.GetWindowNo(), this, message);
        }
        else
        {
            AEnv.AddToWindowManager(frame);
            if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
            {
                AEnv.ShowMaximized(frame);
            }
            else
            {
                AEnv.ShowCenterScreen(frame);
            }
        }

        //	async window â€” not able to get feedback
        frame = null!;
        //
        Cursor = Cursors.Default;
    }

    /// <summary>
    /// Action â€” refresh: reloads the lookup and re-selects the previous item (Java <c>actionRefresh</c>).
    /// </summary>
    private void ActionRefresh()
    {
        var combo = m_combo!;
        if (m_lookup is null)
        {
            return;
        }

        //
        Cursor = Cursors.WaitCursor;
        //
        var obj = combo.SelectedItem;
        log.Info(m_columnName + " #" + m_lookup.GetSize() + ", Selected=" + obj);
        //	no need to refresh readonly lookup, just remove direct cache
        if (!IsReadWrite())
        {
            m_settingValue = true; //	disable actions
            LookupRemoveAllElements();
            m_lastDisplay = m_lookup.GetDisplay(m_value) ?? string.Empty;
            m_text!.Text = m_lastDisplay;
            m_text.SelectionStart = 0;
            m_settingValue = false;
        }
        else
        {
            _ = LookupRefresh();
            m_lookup.FillComboBox(IsMandatory(), true, true, false);
            SyncComboModel();
            combo.SetSelectedItem(obj);
        }

        //
        Cursor = Cursors.Default;
        log.Info(m_columnName + " #" + m_lookup.GetSize() + ", Selected=" + combo.SelectedItem);
    }

    /// <summary>
    /// Focus gained: re-fills the combo and restores the selection (Java <c>focusGained</c>).
    /// </summary>
    /// <param name="e">the event arguments.</param>
    public void FocusGained(EventArgs e)
    {
        _ = e;
        var combo = m_combo;
        if (combo is null)
        {
            return;
        }

        //	Java: e.getSource() != m_combo && e.getSource() != combo editor component â€” WinForms delivers the event from the
        //	control itself; the isTemporary()/m_haveFocus/m_lookup guards are kept.
        if (!ReferenceEquals(m_focusSource, combo))
        {
            return;
        }

        //	Java: e.isTemporary()/m_haveFocus/m_lookup guards.
        if (m_haveFocus || m_lookup is null)
        {
            return;
        }

        //	avoid repeated query
        if (LookupIsValidated() && m_lookup.IsLoaded())
        {
            m_haveFocus = true;
            return;
        }

        //
        m_haveFocus = true; //	prevents calling focus gained twice
        m_settingFocus = true; //	prevents actionPerformed
        //
        var obj = m_lookup.GetSelectedItem();
        log.Config(m_columnName
                   + " - Start    Count=" + combo.GetItemCount() + ", Selected=" + obj);
        var popupVisible = combo.DroppedDown;
        m_lookup.FillComboBox(IsMandatory(), true, true, false); //	only validated & active
        SyncComboModel();
        if (popupVisible)
        {
            //	refresh
            combo.DroppedDown = false;
            combo.DroppedDown = true;
        }

        log.Config(m_columnName
                   + " - Update   Count=" + combo.GetItemCount() + ", Selected=" + m_lookup.GetSelectedItem());
        m_lookup.SetSelectedItem(obj);
        log.Config(m_columnName
                   + " - Selected Count=" + combo.GetItemCount() + ", Selected=" + m_lookup.GetSelectedItem());
        //
        m_settingFocus = false;
    }

    /// <summary>
    /// Focus lost: re-displays the text entry and restores the combo selection (Java <c>focusLost</c>).
    /// </summary>
    /// <param name="e">the event arguments.</param>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        var combo = m_combo;
        if (m_lookup is null || combo is null || m_button is null || !m_button.Enabled) //	set by actionButton
        {
            return;
        }

        //	Text Lost focus
        if (ReferenceEquals(m_focusSource, m_text))
        {
            var text = m_text!.Text;
            log.Config(m_columnName + " (Text) " + m_columnName + " = " + m_value + " - " + text);
            m_haveFocus = false;
            //	Skip if empty
            if (m_value is null && m_text.Text.Length == 0)
            {
                return;
            }

            if (m_lastDisplay == text)
            {
                return;
            }

            //
            ActionText(); //	re-display
            return;
        }

        //	Advise listeners of the change.
        RaiseActionListeners(this, EventArgs.Empty);

        //	Combo lost focus â€” Java: m_lookup.isValidated() && !m_lookup.hasInactive().
        if (LookupIsValidated() && !LookupHasInactive())
        {
            m_haveFocus = false;
            return;
        }

        //
        m_settingFocus = true; //	prevents actionPerformed
        //
        log.Config(m_columnName + " = " + combo.SelectedItem);
        var obj = combo.SelectedItem;
        //	Set value
        if (obj is not null)
        {
            combo.SetSelectedItem(obj);
            //	original model may not have item
            if (!Equals(combo.SelectedItem, obj))
            {
                log.Fine(m_columnName + " - added to combo - " + obj);
                combo.AddElement(obj);
                combo.SetSelectedItem(obj);
            }
        }

        m_settingFocus = false;
        m_haveFocus = false; //	can gain focus again
    }

    /// <summary>
    /// Sets the tooltip text on this editor and on its controls (Java <c>setToolTipText</c>).
    /// </summary>
    /// <param name="text">the tooltip text, or <see langword="null"/>.</param>
    public void SetToolTipText(string? text)
    {
        m_toolTipText = text ?? string.Empty;
        m_toolTip.SetToolTip(this, m_toolTipText);
        if (m_button is not null)
        {
            m_toolTip.SetToolTip(m_button, m_toolTipText);
            m_button.ToolTipText = text ?? string.Empty;
        }

        if (m_text is not null)
        {
            m_toolTip.SetToolTip(m_text, m_toolTipText);
        }

        if (m_combo is not null)
        {
            m_toolTip.SetToolTip(m_combo, m_toolTipText);
        }
    }

    /// <summary>The stored tooltip text (Java <c>getToolTipText</c>).</summary>
    /// <returns>the text, or "".</returns>
    public string GetToolTipText() => m_toolTipText;

    /// <summary>
    /// Resets the <see cref="Env"/> tab-info context variables of the lookup's table (Java <c>resetTabInfo</c>).
    /// </summary>
    private void ResetTabInfo()
    {
        if (m_lookup is null)
        {
            return;
        }

        //
        var col = m_lookup.GetColumnName() ?? string.Empty; //	fully qualified name
        if (col.IndexOf('.') != -1)
        {
            col = col[(col.IndexOf('.') + 1)..];
        }

        //	TODO: hard-coded.
        string[] infoNames;
        if (col == "M_Product_ID")
        {
            infoNames = ["M_Product_ID", "M_AttributeSetInstance_ID", "M_Locator_ID", "M_Lookup_ID"];
        }
        else if (col == "C_BPartner_ID")
        {
            infoNames = ["C_BPartner_ID", "AD_User_ID", "C_BPartner_Location_ID"];
        }
        else
        {
            infoNames = [];
        }

        foreach (var name in infoNames)
        {
            Env.SetContext(Env.GetCtx(), m_lookup.GetWindowNo(), Env.TAB_INFO, name, null);
        }
    }

    /// <summary>
    /// Refreshes the lookup query (Java <c>refresh</c>). Declared <c>new</c> because it hides
    /// <see cref="Control.Refresh"/> (a WinForms repaint) with Java's differently-typed member.
    /// </summary>
    /// <returns>the number of refreshed records, or -1 when there is no lookup.</returns>
    public new int Refresh()
    {
        if (m_lookup is null)
        {
            return -1;
        }

        //	no need to refresh readonly lookup, just remove direct cache
        if (!IsReadWrite())
        {
            LookupRemoveAllElements();
            return 0;
        }

        return m_lookup.Refresh();
    }

    /// <summary>
    /// Tells the editor that editing is off so that data binding is not invoked (Java <c>setStopEditing</c>).
    /// </summary>
    /// <param name="stopediting">the flag.</param>
    public void SetStopEditing(bool stopediting) => m_stopediting = stopediting;

    /// <summary>
    /// Sets the old value of the field to the current value, for future comparisons (Java <c>set_oldValue</c>).
    /// </summary>
    public void Set_oldValue() => m_oldValue = GetValue();

    /// <summary>The old value captured by <see cref="Set_oldValue"/> (Java <c>get_oldValue</c>).</summary>
    /// <returns>the old value.</returns>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Whether the value differs from the old value (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasChanged()
    {
        //	Both or either could be null.
        if (GetValue() is { } current)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>
    /// Enables the auto completion of the lookup's search field (Java <c>enableLookupAutocomplete</c>, ADEMPIERE-191).
    /// </summary>
    public void EnableLookupAutocomplete()
    {
        if (m_lookup is MLookup mLookup && m_lookup.GetDisplayType() == DisplayType.Search)
        {
            _ = new VLookupAutoCompleter(m_text!, this, mLookup);
        }
    }

    /// <summary>
    /// Sets the sales-transaction context, either overridden or from the environment (Java <c>setIsSOTrx</c>).
    /// </summary>
    /// <param name="overrideEnv">whether to override the environment.</param>
    /// <param name="trx">the <c>m_isSOTrx</c> to set when overriding.</param>
    public void SetIsSOTrx(bool overrideEnv, bool trx)
    {
        m_isSOTrxEnvOverride = overrideEnv;
        if (m_isSOTrxEnvOverride)
        {
            m_isSOTrx = trx;
        }
        else if (string.Equals(Env.GetContext(Env.GetCtx(), m_lookup!.GetWindowNo(), "IsSOTrx"), "N", StringComparison.Ordinal))
        {
            m_isSOTrx = false;
        }
        else
        {
            m_isSOTrx = true;
        }
    }

    /// <summary>
    /// Registers a value-change listener â€” a no-op, as in Java (Java <c>addValueChangeListener</c> has an empty body with a
    /// <c>TODO</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>); the port keeps the listeners so
    /// <see cref="ActionCombo"/> can raise the event.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>Sets the column name (Java inherits <c>Component.setName</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>Returns the column name (Java inherits <c>Component.getName</c>; required by <see cref="VEditor"/>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>
    /// Sets the table editor border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public new void SetBorder(Border? border) => base.SetBorder(border);

    /// <summary>
    /// Java's protected <c>processKeyBinding</c> override: the editor's own components keep their base handling, keys coming
    /// from another component are routed to the inner editor through the Swing input map.
    /// </summary>
    /// <param name="source">the component that raised the key event.</param>
    /// <param name="keyStroke">the key.</param>
    /// <param name="keyEvent">the key event.</param>
    /// <param name="condition">the Swing input-map condition (unused; there is no input map).</param>
    /// <param name="pressed">whether the key was pressed (unused; there is no input map).</param>
    /// <returns><see langword="true"/> when the editor's own component handled the key (Java's
    /// <c>super.processKeyBinding</c> path), <see langword="false"/> when no binding matched â€” Java's result for an empty
    /// action map.</returns>
    protected bool ProcessKeyBinding(object? source, Keys keyStroke, KeyEventArgs keyEvent, int condition, bool pressed)
    {
        _ = keyStroke;
        _ = condition;
        _ = pressed;
        if (ReferenceEquals(source, m_combo) || ReferenceEquals(source, m_text) || ReferenceEquals(source, this))
        {
            //	Java: return super.processKeyBinding(ks, e, condition, pressed) â€” the component's own dispatch.
            //	WinForms has no input map; the component's own key handling has already run, so the key counts as handled.
            _ = keyEvent;
            return true;
        }

        //	Java resolves the key in the inner editor's InputMap/ActionMap; the port's controls own their key events, so no
        //	additional binding can match.
        return false;
    }

    /// <summary>
    /// Returns whether the lookup is validated through its concrete implementation (the ported <see cref="Lookup"/> base
    /// declares <c>IsValidated</c> non-virtual while <see cref="MLookup"/> hides it with <c>new</c>, so a call through the
    /// base type would answer the base constant â€” the dispatch idiom <see cref="GridField"/> documents for the same
    /// members).
    /// </summary>
    /// <returns>the flag.</returns>
    private bool LookupIsValidated() => m_lookup is MLookup lookup ? lookup.IsValidated() : m_lookup?.IsValidated() ?? true;

    /// <summary>Returns whether the lookup contains inactive records through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <returns>the flag.</returns>
    private bool LookupHasInactive() => m_lookup is MLookup lookup ? lookup.HasInactive() : m_lookup?.HasInactive() ?? false;

    /// <summary>Returns the lookup's validation code through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <returns>the validation code.</returns>
    private string LookupGetValidation()
        => m_lookup is MLookup lookup ? lookup.GetValidation() : m_lookup?.GetValidation() ?? "";

    /// <summary>Returns the lookup's zoom window through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <returns>the zoom window id, or 0.</returns>
    private int LookupGetZoom() => m_lookup is MLookup lookup ? lookup.GetZoom() : m_lookup?.GetZoom() ?? 0;

    /// <summary>Returns the zoom window of a query through the lookup's concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <param name="query">the query.</param>
    /// <returns>the zoom window id, or 0.</returns>
    private int LookupGetZoom(MQuery? query)
        => m_lookup is MLookup lookup ? lookup.GetZoom(query) : m_lookup?.GetZoom(query) ?? 0;

    /// <summary>Returns the lookup's zoom query through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <returns>the zoom query, or <see langword="null"/>.</returns>
    private MQuery? LookupGetZoomQuery()
        => m_lookup is MLookup lookup ? lookup.GetZoomQuery() : m_lookup?.GetZoomQuery();

    /// <summary>Refreshes the lookup through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <returns>the number of refreshed records.</returns>
    private int LookupRefresh() => m_lookup is MLookup lookup ? lookup.Refresh() : m_lookup?.Refresh() ?? 0;

    /// <summary>Returns the lookup's info-factory class through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    /// <returns>the class name, or "".</returns>
    private string LookupGetInfoFactoryClass()
        => m_lookup is MLookup lookup ? lookup.GetInfoFactoryClass() : m_lookup?.GetInfoFactoryClass() ?? "";

    /// <summary>Removes every lookup element through its concrete implementation (see
    /// <see cref="LookupIsValidated"/> for the dispatch gap).</summary>
    private void LookupRemoveAllElements()
    {
        if (m_lookup is MLookup lookup)
        {
            lookup.RemoveAllElements();
            return;
        }

        m_lookup?.RemoveAllElements();
    }

    /// <summary>
    /// Copies the lookup elements into the combo's reducible model (the substitute for Java's
    /// <c>m_combo.setModel(m_lookup)</c>, see the type remarks).
    /// </summary>
    private void SyncComboModel()    {
        if (m_lookup is null || m_combo is null)
        {
            return;
        }

        var items = new List<object?>(m_lookup.GetSize());
        for (var index = 0; index < m_lookup.GetSize(); index++)
        {
            items.Add(m_lookup.GetElementAt(index));
        }

        m_combo.SetModel(items);
    }

    /// <summary>
    /// Raises a vetoable change (Java's inherited <c>fireVetoableChange</c>): every listener is called with the same event and
    /// may reject the change by throwing <see cref="PropertyVetoException"/>.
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

    /// <summary>Raises the action event to the registered listeners (Java's <c>fireActionPerformed</c>).</summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void RaiseActionListeners(object? sender, EventArgs e)
    {
        for (var index = m_actionListeners.Count - 1; index >= 0; index--)
        {
            m_actionListeners[index](sender, e);
        }
    }

    /// <summary>Creates a popup item with a translated message and a Font Awesome glyph (Java <c>new CMenuItem(msg, icon)</c>).
    /// </summary>
    /// <param name="message">the message token.</param>
    /// <param name="glyph">the glyph.</param>
    /// <returns>the menu item.</returns>
    private static CMenuItem CreateMenuItem(string message, char glyph)
    {
        var text = Msg.GetMsg(Env.GetCtx(), message);
        var icon = AIcon.GetIcon(glyph);
        return icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
    }

    /// <summary>Shows an Info window and returns its cancelled state (the substitute for Java's <c>setVisible(true)</c>).
    /// </summary>
    /// <param name="frame">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the Info window.</param>
    /// <returns>whether the window was cancelled, as Java's <c>isCancelled()</c> reports it.</returns>
    private static bool ShowInfoWindow(Form? frame, Info window)
    {
        //	Java: ig.setVisible(true) â€” a modal dialog; ShowDialog is the port's modal show.
        if (frame is null)
        {
            _ = window.ShowDialog();
        }
        else
        {
            _ = window.ShowDialog(frame);
        }

        return window.IsCancelled();
    }

    /// <summary>
    /// Returns a window-scoped context value as an integer (local substitute for the missing
    /// <c>Env.getContextAsInt(ctx, WindowNo, context)</c>), the same implementation <c>Calculator</c> uses.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when unset or unparsable.</returns>
    private static int GetContextAsInt(int windowNo, string context)
    {
        var text = Env.GetContext(Env.GetCtx(), windowNo, context);
        if (text.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(text, CultureInfo.InvariantCulture);
        }
        catch (FormatException exception)
        {
            log.Log(LogLevel.Severe, "(" + context + ") = " + text, exception);
            return 0;
        }
    }

    /// <summary>
    /// Reads a column's table id (local substitute for the missing <c>MColumn.getTable_ID(ctx, AD_Column_ID, trxName)</c>).
    /// </summary>
    /// <param name="adColumnId">the column.</param>
    /// <returns>the <c>AD_Table_ID</c>, or 0.</returns>
    private static int GetTableId(int adColumnId)
        => DB.GetSQLValueEx(null, "SELECT AD_Table_ID FROM AD_Column WHERE AD_Column_ID=?", adColumnId);

    /// <summary>
    /// Local substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow, ignoreUnparsable)</c>: a
    /// verbatim copy of the behaviour of the same substitute already used by
    /// <c>Browser</c>/<c>GenericZoomProvider</c>/<c>MRelationType</c>. Delete it once <see cref="Env"/> gains
    /// <c>ParseContext</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">value.</param>
    /// <param name="onlyWindow">only window context.</param>
    /// <returns>the parsed value.</returns>
    private static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //	jobriant: an odd number of '@' may be an email address.
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            _ = outStr.Append(inStr[..i]); //	up to @
            inStr = inStr[(i + 1)..]; //	from first @

            var j = inStr.IndexOf('@'); //	next @
            if (j < 0)
            {
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); //	get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); //	get global context
            }

            if (ctxInfo.Length == 0)
            {
                //	Java's ignoreUnparsable is false for this call: an unknown token makes the parse fail.
                return "";
            }

            _ = outStr.Append(ctxInfo); //	replace context with context

            inStr = inStr[(j + 1)..]; //	from second @
            i = inStr.IndexOf('@');
        }

        _ = outStr.Append(inStr); //	add the rest of the string

        return outStr.ToString();
    }

    /// <summary>Forwards a text-field key-down: ENTER is the Java action (Java's <c>m_text.addActionListener(this)</c>).
    /// </summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode == Keys.Enter)
        {
            RaiseActionListeners(m_text, EventArgs.Empty);
            ActionPerformed(string.Empty, m_text);
        }
    }

    /// <summary>Forwards a text-field focus gain to <see cref="FocusGained"/>.</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextEnter(object? sender, EventArgs e)
    {
        _ = sender;
        m_focusSource = m_text;
        FocusGained(e);
    }

    /// <summary>Forwards a text-field focus loss to <see cref="FocusLost"/>.</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextLeave(object? sender, EventArgs e)
    {
        _ = sender;
        m_focusSource = m_text;
        FocusLost(e);
    }

    /// <summary>Forwards the combo's selection change to <see cref="ActionPerformed"/> (Java's combo action listener).</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnComboSelectionChanged(object? sender, EventArgs e)
    {
        _ = sender;
        RaiseActionListeners(m_combo, EventArgs.Empty);
        ActionPerformed(string.Empty, m_combo);
    }

    /// <summary>Forwards the combo's focus gain to <see cref="FocusGained"/>.</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnComboEnter(object? sender, EventArgs e)
    {
        _ = sender;
        m_focusSource = m_combo;
        FocusGained(e);
    }

    /// <summary>Forwards the combo's focus loss to <see cref="FocusLost"/>.</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnComboLeave(object? sender, EventArgs e)
    {
        _ = sender;
        m_focusSource = m_combo;
        FocusLost(e);
    }

    /// <summary>The button click: Java's <c>e.getSource() == m_button</c> branch.</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(string.Empty, m_button);
    }

    /// <summary>The "Info" popup click: Java's <c>e.getSource() == mInfo</c> branch opens the selection dialog.</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnInfoClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionButton("");
    }

    /// <summary>The "Zoom" popup click: Java's <c>e.getSource() == mZoom</c> branch.</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnZoomClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionZoom(m_combo!.SelectedItem);
    }

    /// <summary>The "Refresh" popup click: Java's <c>e.getSource() == mRefresh</c> branch.</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnRefreshClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionRefresh();
    }

    /// <summary>The "New" business-partner popup click: Java's <c>e.getSource() == mBPartnerNew</c> branch.</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnBPartnerNewClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionBPartner(true);
    }

    /// <summary>The "Update" business-partner popup click: Java's <c>e.getSource() == mBPartnerUpd</c> branch.</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnBPartnerUpdateClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionBPartner(false);
    }

    /// <summary>
    /// Adapts the ported popup-menu handler to the editor's action listener (Java passed <c>this</c> as the
    /// <c>ActionListener</c>; the menu items carry their Java action command).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnPopupMenuAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);
}