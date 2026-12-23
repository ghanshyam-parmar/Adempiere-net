using System.Globalization;
using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Maintains value preferences: shows the attribute and its current value, lets the user pick the scope (client,
/// organization, user, window) and saves or deletes the <c>AD_Preference</c> row. To delete a preference, select a
/// null value and save. Port of <c>org.compiere.grid.ed.ValuePreference</c>.
/// </summary>
/// <remarks>
/// <para><b>Self-showing constructor.</b> As in Java the constructor ends with <c>AEnv.showCenterScreen(this)</c>, so it
/// returns while the modal dialog is open. Note the difference that comes with WinForms: Java's
/// <c>setVisible(true)</c> on a <i>modal</i> dialog blocks until the user closes it, while the ported
/// <see cref="AEnv.ShowCenterScreen"/> only makes the form visible, so the constructor (and
/// <c>Start(GridField, object, string)</c>) return immediately. The port keeps Java's call instead of changing the
/// constructor contract; a caller that needs the blocking behaviour has to show the dialog with <c>ShowDialog</c>
/// (exactly as <see cref="Compiere.Apps.GroovyEditor"/> documents).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>Frame</c> → <see cref="Form"/>: the class extends the ported <see cref="CDialog"/> and the
/// constructor calls <c>base(frame, title, true)</c>, so <see cref="CDialog.ModalMode"/> records that the dialog was created
/// as modal. <c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> is already WinForms' behaviour for a dialog, and Java's
/// <c>getContentPane().add(...)</c> calls become <see cref="Control.Controls"/> adds on the form itself (a WinForms form is
/// its own content pane).</item>
/// <item><c>BorderLayout</c>/<c>GridBagLayout</c>/<c>GridBagConstraints</c>/<c>Insets</c> have no WinForms counterpart as
/// values. The Java layout-manager fields <c>setLayout</c> (GridBagLayout) and <c>currentLayout</c> (BorderLayout) are
/// therefore not ported (the same documented omission as <see cref="Compiere.Apps.GroovyEditor"/>); their arrangement is
/// reproduced by the control tree: the top panel is docked <see cref="DockStyle.Top"/>, the confirm panel
/// <see cref="DockStyle.Bottom"/>, and the six-column GridBag becomes the port-only <see cref="TableLayoutPanel"/>
/// <c>setGrid</c> (four percent columns between the two auto-sized label columns) with each <c>Insets(5,5,5,5)</c> mapped
/// to <see cref="Control.Margin"/>.</item>
/// <item><c>JTable</c> → the ported <see cref="CTable"/>; <c>JScrollPane</c> → the ported <see cref="CScrollPane"/>, whose
/// <c>getViewport()</c> returns the pane itself, so <c>scrollPane.getViewport().add(table, null)</c> becomes
/// <c>GetViewport().Controls.Add(table)</c>. Java's <c>currentPanel</c> (a titled border around that scroll pane) is built
/// but never added to the content pane — the Java <c>add</c> is commented out — and the port keeps that.</item>
/// <item><c>TitledBorder</c>/<c>BorderFactory.createEtchedBorder(Color, Color)</c> → the ported
/// <see cref="TitledBorder"/>/<see cref="BorderFactory"/>; <c>currentPanel.setBorder(...)</c> →
/// <see cref="CPanel.SetBorder"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> → <see cref="CTextField"/>; its <c>setEditable(false)</c>
/// → <see cref="TextBoxBase.ReadOnly"/> (the same substitution <see cref="Compiere.Apps.GroovyEditor"/> uses, so the
/// field keeps the normal colour Java gives an uneditable text field); <c>JButton</c> → <see cref="CButton"/>;
/// <c>setEnabled(false)</c> → <see cref="Control.Enabled"/>; <c>setSelected(true)</c> → <see cref="CheckBox.Checked"/>.</item>
/// <item><c>JCheckBox</c> → the ported <see cref="VCheckBox"/>; <c>addActionListener(this)</c> → a
/// <see cref="Control.Click"/> handler that calls <c>ActionPerformed(string, Control)</c>.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <c>ActionPerformed(string, Control)</c>: WinForms
/// events carry no action command, so the Java <c>e.getActionCommand()</c> and <c>e.getSource()</c> become explicit
/// parameters. The confirm panel raises the Java command through <see cref="AppsAction.ActionListenerHandler"/>, and the
/// Java <c>e.getSource() == bDelete</c> test is kept as
/// <c>object.ReferenceEquals</c> against the delete button.</item>
/// <item><c>ConfirmPanel(true)</c> (already ported) and <c>confirmPanel.addButton(ConfirmPanel.createDeleteButton(true))</c>:
/// the ported <see cref="ConfirmPanel"/> has no <c>addButton(CButton)</c> overload, so the button is created with the same
/// factory, added with <see cref="ConfirmPanel.AddComponent"/>, and wired with
/// <see cref="ConfirmPanel.WireButton"/>; <c>confirmPanel.addActionListener(this)</c> becomes
/// <see cref="ConfirmPanel.AddActionListener"/> plus explicit
/// <see cref="ConfirmPanel.WireButton"/> calls for OK and Cancel (the ported panel does not wire its own buttons — the same
/// idiom as <see cref="RecordInfo"/>).</item>
/// <item><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>
/// (<see cref="Env.GetCtx"/>); <c>Env.setContext(ctx, key, (String)null)</c> → the ported
/// <c>Env.SetContext</c>, which removes the key for a null/empty value,
/// exactly what Java's null did.</item>
/// <item><c>Icon</c>/<c>ImageIcon</c> → <see cref="Image"/>: the port ships no resource images, so the Java
/// <c>images/VPreference16.gif</c> becomes a Font Awesome glyph rendered by <c>AIcon.GetIcon</c>
/// (the same substitution <see cref="RecordInfo"/> and <see cref="ConfirmPanel"/> use). <see cref="AIcon"/> declares no
/// preference glyph and is not modified, so the <c>fa-gear</c> code point is declared here.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>, and <c>ActionListener</c> → the ported
/// <see cref="AppsAction.ActionListenerHandler"/>: the menu item keeps the Java action command
/// (<see cref="NAME"/>) in <see cref="ToolStripItem.Tag"/> because <c>ToolStripItem</c> has no action command.</item>
/// <item><c>Env.getWindow(WindowNo)</c> has no port in the ported <c>Env</c>, so the opened <see cref="AWindow"/> carrying
/// that window number is looked up in <see cref="Application.OpenForms"/> and <see cref="Form.ActiveForm"/> is the fallback
/// — the substitute <see cref="RecordInfo"/> already established.</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, "AD_Org_ID")</c>: the ported <c>Env</c> has no window-numbered
/// <c>GetContextAsInt</c>, so <see cref="GetWindowContextAsInt"/> reads
/// <c>Env.GetContext</c> and parses it with the same zero/error
/// behaviour as Java's method.</item>
/// <item><c>MRole.PREFERENCETYPE_Client</c> has no constant on the ported <see cref="MRole"/> (only
/// <see cref="MRole.PREFERENCETYPE_None"/> and <see cref="MRole.PREFERENCETYPE_Organization"/> exist), so the same value
/// (<c>"C"</c>) is declared as <see cref="PREFERENCETYPE_Client"/>; <c>getPreferenceType()</c> → the generated
/// <c>X_AD_Role.PreferenceType</c> property.</item>
/// <item><c>CLogMgt.isLevelFine()</c> → <see cref="CLogMgt.IsEnabled"/><c>(</c><see cref="LogLevel.Fine"/><c>)</c>: the
/// ported <see cref="CLogMgt"/> has <c>IsLevelFinest</c> only, and <c>IsEnabled(Fine)</c> is the same "FINE records are
/// written" test.</item>
/// <item><c>pack()</c> has no WinForms counterpart: the ported <see cref="AEnv.PositionCenterScreen"/> does not pack
/// either, so the client area is sized from the Java preferred sizes in <c>JbInit</c> and
/// <see cref="SetExplanation"/> re-lays the form out (<see cref="Control.PerformLayout"/>) instead of packing.</item>
/// <item><c>DB.executeUpdate(sql, null)</c> → <see cref="DB.ExecuteUpdate"/><c>(sql)</c> (the ported method defaults the
/// transactions/parameters); <c>DB.getNextID(ctx, table, null)</c> → <see cref="DB.GetNextID"/>; <c>DB.TO_STRING</c> →
/// <see cref="DB.To_String"/>.</item>
/// <item><c>ADialog.info(WindowNo, Component, AD_Message, String)</c> has no ported parameterised overload, so the message is
/// formatted first with <c>Msg.GetMsg(ctx, key, args)</c> and the three-argument
/// <c>ADialog.Info</c> then displays it (the ported <see cref="ADialog"/> passes a text
/// it cannot translate through <c>Msg.GetMsg</c> unchanged).</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Env.getLanguage(ctx).isBaseLanguage()</c> →
/// <see cref="Language.IsBaseLanguage"/>; <c>dispose()</c> → <see cref="Form.Dispose()"/>.</item>
/// </list>
/// </remarks>
public class ValuePreference : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -6718115525965508049L;

    /// <summary>The name of the editor (Java <c>NAME</c>), also used as the menu action command.</summary>
    public const string NAME = "ValuePreference";

    /// <summary>
    /// Preference type <c>Client</c> (Java <c>MRole.PREFERENCETYPE_Client</c>), which the ported <see cref="MRole"/> does
    /// not declare.
    /// </summary>
    private const string PREFERENCETYPE_Client = "C";

    /// <summary>
    /// The Font Awesome <c>fa-gear</c> code point used in place of the Java <c>images/VPreference16.gif</c> resource
    /// (port-only constant; <see cref="AIcon"/> declares no preference glyph and is not modified).
    /// </summary>
    private const char PreferenceGlyph = '\uf013';

    /// <summary>The menu icon (Java <c>s_icon</c>, the <c>VPreference16.gif</c> resource).</summary>
    private static readonly Image? s_icon = AIcon.GetIcon(PreferenceGlyph);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ValuePreference));

    /// <summary>The context (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Client id (Java <c>m_AD_Client_ID</c>).</summary>
    private readonly int m_AD_Client_ID;

    /// <summary>Organization id (Java <c>m_AD_Org_ID</c>).</summary>
    private readonly int m_AD_Org_ID;

    /// <summary>User id (Java <c>m_AD_User_ID</c>).</summary>
    private readonly int m_AD_User_ID;

    /// <summary>Window id (Java <c>m_AD_Window_ID</c>).</summary>
    private readonly int m_AD_Window_ID;

    /// <summary>Attribute (column) name (Java <c>m_Attribute</c>).</summary>
    private readonly string? m_Attribute;

    /// <summary>Attribute display name (Java <c>m_DisplayAttribute</c>).</summary>
    private readonly string? m_DisplayAttribute;

    /// <summary>The preference value (Java <c>m_Value</c>); <see cref="Insert"/> may substitute it.</summary>
    private string? m_Value;

    /// <summary>The value's display form (Java <c>m_DisplayValue</c>).</summary>
    private readonly string? m_DisplayValue;

    /// <summary>Display type of the attribute (Java <c>m_DisplayType</c>).</summary>
    private readonly int m_DisplayType;

    /// <summary>The role, which decides the allowed scope (Java <c>m_role</c>).</summary>
    private readonly MRole m_role;

    //  Display
    /// <summary>The panel with the attribute/value/scope rows (Java <c>setPanel</c>).</summary>
    private readonly CPanel setPanel = new();

    /// <summary>
    /// Grid that arranges the children of <see cref="setPanel"/> (port-only field replacing the omitted Java
    /// <c>setLayout</c>, a <c>GridBagLayout</c>).
    /// </summary>
    private readonly TableLayoutPanel setGrid = new();

    /// <summary>Attribute label (Java <c>lAttribute</c>).</summary>
    private readonly CLabel lAttribute = new();

    /// <summary>Attribute name field (Java <c>fAttribute</c>).</summary>
    private readonly CTextField fAttribute = new();

    /// <summary>Internal attribute-name label (Java <c>lAttributeValue</c>).</summary>
    private readonly CLabel lAttributeValue = new();

    /// <summary>Value label (Java <c>lValue</c>).</summary>
    private readonly CLabel lValue = new();

    /// <summary>Internal value label (Java <c>lValueValue</c>).</summary>
    private readonly CLabel lValueValue = new();

    /// <summary>Value field (Java <c>fValue</c>).</summary>
    private readonly CTextField fValue = new();

    /// <summary>"Set for" label (Java <c>lSetFor</c>).</summary>
    private readonly CLabel lSetFor = new();

    /// <summary>Client scope check box (Java <c>cbClient</c>).</summary>
    private readonly VCheckBox cbClient = new();

    /// <summary>Organization scope check box (Java <c>cbOrg</c>).</summary>
    private readonly VCheckBox cbOrg = new();

    /// <summary>User scope check box (Java <c>cbUser</c>).</summary>
    private readonly VCheckBox cbUser = new();

    /// <summary>Window scope check box (Java <c>cbWindow</c>).</summary>
    private readonly VCheckBox cbWindow = new();

    /// <summary>Explanation label (Java <c>lExplanation</c>).</summary>
    private readonly CLabel lExplanation = new();

    /// <summary>Panel around the current-settings grid (Java <c>currentPanel</c>; not added to the dialog, as in Java).</summary>
    private readonly CPanel currentPanel = new();

    /// <summary>The current-settings border (Java <c>titledBorder</c>), created in <see cref="JbInit"/>.</summary>
    private TitledBorder? titledBorder;

    /// <summary>Scroll pane around the table (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane scrollPane = new();

    /// <summary>Empty table of current settings (Java <c>table</c>); the ported <see cref="CTable"/> replaces <c>JTable</c>.</summary>
    private readonly CTable table = new();

    /// <summary>Confirm panel with OK and Cancel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The delete button, created in <see cref="DynInit"/> (Java <c>bDelete</c>).</summary>
    private CButton? bDelete;

    /// <summary>
    /// Creates the value-preference editor and shows it (Java
    /// <c>ValuePreference(Frame, int, int, int, int, int, String, String, String, String, int, int)</c>).
    /// </summary>
    /// <param name="frame">the owner window, or <see langword="null"/>.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="AD_Client_ID">the client id.</param>
    /// <param name="AD_Org_ID">the organization id.</param>
    /// <param name="AD_User_ID">the user id.</param>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="Attribute">the attribute (column) name.</param>
    /// <param name="DisplayAttribute">the attribute's display name.</param>
    /// <param name="Value">the value, or <see langword="null"/>.</param>
    /// <param name="DisplayValue">the value's display form, or <see langword="null"/>.</param>
    /// <param name="displayType">the display type of the attribute.</param>
    /// <param name="AD_Reference_ID">the reference id (unused, as in Java).</param>
    public ValuePreference(Form? frame, int WindowNo,
        int AD_Client_ID, int AD_Org_ID, int AD_User_ID, int AD_Window_ID,
        string? Attribute, string? DisplayAttribute, string? Value, string? DisplayValue,
        int displayType, int AD_Reference_ID)
        : base(frame, Msg.GetMsg(Env.GetCtx(), NAME) + " " + DisplayAttribute, true)
    {
        Log.Config("WindowNo=" + WindowNo
            + ", Client_ID=" + AD_Client_ID + ", Org_ID=" + AD_Org_ID + ", User_ID=" + AD_User_ID + ", Window_ID=" + AD_Window_ID
            + ",  Attribute=" + Attribute + "/" + DisplayAttribute + ",  Value=" + Value + "/" + DisplayValue
            + ",  DisplayType=" + displayType + ", Reference_ID=" + AD_Reference_ID);
        m_ctx = Env.GetCtx();
        m_WindowNo = WindowNo;
        m_AD_Client_ID = AD_Client_ID;
        m_AD_Org_ID = AD_Org_ID;
        m_AD_User_ID = AD_User_ID;
        m_AD_Window_ID = AD_Window_ID;
        m_Attribute = Attribute;
        m_DisplayAttribute = DisplayAttribute;
        m_Value = Value;
        m_DisplayValue = DisplayValue;
        m_DisplayType = displayType;
        //
        m_role = MRole.GetDefault();
        try
        {
            JbInit();
            DynInit();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }

        //	Java: AEnv.showCenterScreen(this) — the constructor returns while the dialog is open (see the class remarks).
        AEnv.ShowCenterScreen(this);
    }

    /// <summary>
    /// Factory for a field and value (Java <c>start(GridField, Object)</c>).
    /// </summary>
    /// <param name="mField">the field the preference belongs to.</param>
    /// <param name="aValue">the current value, or <see langword="null"/>.</param>
    /// <returns>the editor, or <see langword="null"/> when the field is not editable.</returns>
    public static ValuePreference? Start(GridField mField, object? aValue) => Start(mField, aValue, null);

    /// <summary>
    /// Factory for a field, value and display value (Java <c>start(GridField, Object, String)</c>).
    /// </summary>
    /// <param name="mField">the field the preference belongs to.</param>
    /// <param name="aValue">the current value, or <see langword="null"/>.</param>
    /// <param name="aDisplayValue">the value's display form, or <see langword="null"/> to use the value's text.</param>
    /// <returns>the editor, or <see langword="null"/> when the field is not editable.</returns>
    public static ValuePreference? Start(GridField mField, object? aValue, string? aDisplayValue)
    {
        if (!mField.IsEditable(false))
        {
            Log.Info("Field not editable (R/O)");
            return null;
        }

        //  Set Value/DisplayValue
        string? value = null;
        string? displayValue = null;
        if (aValue is not null)
        {
            value = aValue.ToString();
            displayValue = aDisplayValue ?? value;
        }

        //  Get from mField
        //  AD_Window_ID, DisplayAttribute, Attribute, DisplayType, AD_Referenece_ID
        var adWindowId = mField.GetAD_Window_ID();
        var attribute = mField.GetColumnName();
        var displayAttribute = mField.GetHeader();
        var displayType = mField.GetDisplayType();
        var adReferenceId = 0;
        var windowNo = mField.GetWindowNo();

        //  Get from Environment (WindowNo)
        //  AD_Client_ID, AD_Org_ID, AD_User_ID, Frame
        var ctx = Env.GetCtx();
        var adClientId = Env.GetAD_Client_ID(ctx);
        var adOrgId = GetWindowContextAsInt(ctx, windowNo, "AD_Org_ID");
        var adUserId = Env.GetAD_User_ID(ctx);
        var frame = FindWindow(windowNo);

        //  Create Editor
        var vp = new ValuePreference(frame, windowNo,
            adClientId, adOrgId, adUserId, adWindowId,
            attribute, displayAttribute, value, displayValue,
            displayType, adReferenceId);
        return vp;
    }

    /// <summary>
    /// Adds the value-preference menu item to a popup menu (Java <c>addMenu(ActionListener, JPopupMenu)</c>).
    /// </summary>
    /// <remarks>
    /// Java's usage note is kept: a field owner adds the item with
    /// <c>ValuePreference.addMenu(this, m_popupMenu)</c> and starts the editor from its action listener with
    /// <c>ValuePreference.start(m_mField, getValue(), DisplayValue)</c> when the command equals <see cref="NAME"/>.
    /// </remarks>
    /// <param name="l">the action listener, invoked with <see cref="NAME"/>.</param>
    /// <param name="popupMenu">the popup menu receiving the item.</param>
    /// <returns>the added menu item.</returns>
    public static CMenuItem AddMenu(AppsAction.ActionListenerHandler l, ContextMenuStrip popupMenu)
    {
        var text = Msg.GetMsg(Env.GetCtx(), NAME);
        //	Java: new CMenuItem(Msg.getMsg(...), s_icon) — without the icon font the text-only constructor is the equivalent.
        var icon = s_icon;
        var mi = icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
        //	Java: mi.setActionCommand(NAME) — a ToolStripMenuItem keeps it in Tag.
        mi.Tag = NAME;
        mi.Click += (_, _) => l(NAME, null);
        popupMenu.Items.Add(mi);
        return mi;
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>). Java declares it as <c>throws Exception</c>; C# has no checked exceptions, so the
    /// constructor keeps the try/catch instead.
    /// </summary>
    private void JbInit()
    {
        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — already the behaviour of a WinForms form.
        titledBorder = new TitledBorder(
            BorderFactory.CreateEtchedBorder(Color.White, Color.FromArgb(148, 145, 140)),
            Msg.GetMsg(m_ctx, "CurrentSettings"));
        //
        lAttribute.Text = Msg.Translate(m_ctx, "Attribute");
        lValue.Text = Msg.Translate(m_ctx, "Value");
        lSetFor.Text = Msg.GetMsg(m_ctx, "ValuePreferenceSetFor");
        cbClient.Text = Msg.Translate(m_ctx, "AD_Client_ID");
        cbOrg.Text = Msg.Translate(m_ctx, "AD_Org_ID");
        cbUser.Text = Msg.Translate(m_ctx, "AD_User_ID");
        cbUser.Checked = true;
        cbWindow.Text = Msg.Translate(m_ctx, "AD_Window_ID");
        cbWindow.Checked = true;
        //
        //	Java: setPanel.setLayout(setLayout) — the GridBagLayout is replaced by the port-only TableLayoutPanel.
        fAttribute.ReadOnly = true;
        fValue.ReadOnly = true;
        setPanel.Dock = DockStyle.Top;
        setPanel.AutoSize = true;
        setPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        setGrid.AutoSize = true;
        setGrid.Dock = DockStyle.Top;
        setGrid.ColumnCount = 6;
        setGrid.RowCount = 4;
        for (var column = 0; column < 6; column++)
        {
            //	Java's columns 1-4 hold the stretching fields, columns 0 and 5 the auto-sized labels.
            var columnStyle = column is 1 or 2 or 3 or 4
                ? new ColumnStyle(SizeType.Percent, 25F)
                : new ColumnStyle(SizeType.AutoSize);
            setGrid.ColumnStyles.Add(columnStyle);
        }

        for (var row = 0; row < 4; row++)
        {
            setGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        setPanel.Controls.Add(setGrid);
        AddRow(lAttribute, 0, 0);
        lAttribute.Anchor = AnchorStyles.Right;
        AddRow(fAttribute, 1, 0, 4);
        fAttribute.Dock = DockStyle.Fill;
        AddRow(lAttributeValue, 5, 0);
        lAttributeValue.Margin = Padding.Empty;
        AddRow(lValue, 0, 1);
        lValue.Anchor = AnchorStyles.Right;
        AddRow(fValue, 1, 1, 4);
        fValue.Dock = DockStyle.Fill;
        AddRow(lValueValue, 5, 1);
        lValueValue.Margin = Padding.Empty;
        AddRow(lSetFor, 0, 2);
        lSetFor.Anchor = AnchorStyles.Right;
        AddRow(cbClient, 1, 2);
        AddRow(cbOrg, 2, 2);
        AddRow(cbUser, 3, 2);
        AddRow(cbWindow, 4, 2);
        AddRow(lExplanation, 1, 3, 4);
        //
        currentPanel.SetBorder(titledBorder);
        //	Java: currentPanel.setLayout(currentLayout) — no layout-manager value in WinForms (see the class remarks).
        currentPanel.Controls.Add(scrollPane);
        scrollPane.Dock = DockStyle.Fill;
        //	Java: scrollPane.getViewport().add(table, null) — the ported pane is its own viewport.
        scrollPane.GetViewport().Controls.Add(table);
        table.Dock = DockStyle.Fill;
        //	Java: this.getContentPane().add(currentPanel, BorderLayout.CENTER) is commented out in Java, so it is not
        //	added here either; only the field and its children are built.
        Controls.Add(setPanel);
        Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;
        //	Java's pack() (inside AEnv's centring) has no counterpart: the client area is sized from the preferred sizes.
        ClientSize = new Size(520, 200);
    }

    /// <summary>
    /// Adds a control to a cell of <see cref="setGrid"/>, giving it the Java <c>Insets(5,5,5,5)</c> margin and the optional
    /// column span. Port-only helper for the GridBag constraints Java passed to <c>setPanel.add</c>.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    /// <param name="columnSpan">the number of columns to span.</param>
    private void AddRow(Control control, int column, int row, int columnSpan = 1)
    {
        control.Margin = new Padding(5);
        setGrid.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            setGrid.SetColumnSpan(control, columnSpan);
        }
    }

    /// <summary>
    /// Dynamic initialisation: fills the fields from the context and wires the listeners (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //  Set Attribute/Value
        fAttribute.Text = m_DisplayAttribute ?? string.Empty;
        lAttributeValue.Text = m_Attribute ?? string.Empty;
        fValue.Text = m_DisplayValue ?? string.Empty;
        lValueValue.Text = m_Value ?? string.Empty;
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            lAttributeValue.Visible = false;
            lValueValue.Visible = false;
        }

        //  ActionListener
        cbClient.Enabled = false;
        cbClient.Checked = true;

        //	Java: cbClient.addActionListener(this) is commented out.
        //	Can Change Org
        if (string.Equals(PREFERENCETYPE_Client, m_role.PreferenceType, StringComparison.Ordinal))
        {
            cbOrg.Click += OnCheckBoxClick;
        }
        else
        {
            cbOrg.Enabled = false;
            cbOrg.Checked = true;
        }

        //	Can Change User
        if (string.Equals(PREFERENCETYPE_Client, m_role.PreferenceType, StringComparison.Ordinal)
            || string.Equals(MRole.PREFERENCETYPE_Organization, m_role.PreferenceType, StringComparison.Ordinal))
        {
            cbUser.Click += OnCheckBoxClick;
        }
        else
        {
            cbUser.Enabled = false;
            cbUser.Checked = true;
        }

        //	Can change all/specific
        cbWindow.Click += OnCheckBoxClick;

        //  Other
        confirmPanel.AddActionListener(OnConfirmPanelAction);
        //	Java: bDelete = confirmPanel.addButton(ConfirmPanel.createDeleteButton(true)) — the ported panel adds the button
        //	with AddComponent and needs the explicit WireButton call for its action command.
        bDelete = ConfirmPanel.CreateDeleteButton(true);
        confirmPanel.AddComponent(bDelete);
        confirmPanel.WireButton(bDelete, ConfirmPanel.A_DELETE);
        //	The ported ConfirmPanel does not wire its own buttons (Java's addActionListener did it for all buttons).
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        SetExplanation();
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>). WinForms events carry no action command and no source, so
    /// the Java <c>e.getActionCommand()</c> and <c>e.getSource()</c> are explicit parameters.
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            Insert();
            Dispose();
        }
        else if (ReferenceEquals(source, bDelete))
        {
            var no = Delete();
            if (no == 0)
            {
                ADialog.Warn(m_WindowNo, this, "ValuePreferenceNotFound");
            }
            else
            {
                //	Java: ADialog.info(m_WindowNo, this, "ValuePreferenceDeleted", String.valueOf(no)).
                ADialog.Info(m_WindowNo, this,
                    Msg.GetMsg(Env.GetCtx(), "ValuePreferenceDeleted", new object?[] { no }));
            }

            Dispose();
        }
        else
        {
            SetExplanation();
        }
    }

    /// <summary>
    /// Sets the explanation text for the selected scope and re-lays the dialog out (Java <c>setExplanation</c>; Java's
    /// <c>pack()</c> becomes <see cref="Control.PerformLayout"/>).
    /// </summary>
    private void SetExplanation()
    {
        //	@todo translation (Java)
        var expl = new StringBuilder("For ");
        if (cbClient.Checked && cbOrg.Checked)
        {
            expl.Append("this Client and Organization");
        }
        else if (cbClient.Checked && !cbOrg.Checked)
        {
            expl.Append("all Organizations of this Client");
        }
        else if (!cbClient.Checked && cbOrg.Checked)
        {
            cbOrg.Checked = false;
            expl.Append("entire System");
        }
        else
        {
            expl.Append("entire System");
        }

        //
        if (cbUser.Checked)
        {
            expl.Append(", this User");
        }
        else
        {
            expl.Append(", all Users");
        }

        //
        if (cbWindow.Checked)
        {
            expl.Append(" and this Window");
        }
        else
        {
            expl.Append(" and all Windows");
        }

        //
        if (Env.GetLanguage(Env.GetCtx()).IsBaseLanguage())
        {
            lExplanation.Text = expl.ToString();
            PerformLayout();	//	Java: this.pack()
        }
    }

    /// <summary>
    /// Deletes the matching preference (Java <c>delete</c>).
    /// </summary>
    /// <returns>the number of rows deleted.</returns>
    public int Delete()
    {
        Log.Info(string.Empty);

        var sql = new StringBuilder("DELETE FROM AD_Preference WHERE ");
        sql.Append("AD_Client_ID=").Append(cbClient.Checked ? m_AD_Client_ID : 0);
        sql.Append(" AND AD_Org_ID=").Append(cbOrg.Checked ? m_AD_Org_ID : 0);
        if (cbUser.Checked)
        {
            sql.Append(" AND AD_User_ID=").Append(m_AD_User_ID);
        }
        else
        {
            sql.Append(" AND AD_User_ID IS NULL");
        }

        if (cbWindow.Checked)
        {
            sql.Append(" AND AD_Window_ID=").Append(m_AD_Window_ID);
        }
        else
        {
            sql.Append(" AND AD_Window_ID IS NULL");
        }

        sql.Append(" AND Attribute='").Append(m_Attribute).Append('\'');
        //
        Log.Fine(sql.ToString());
        var no = DB.ExecuteUpdate(sql.ToString());
        if (no > 0)
        {
            //	Java: Env.setContext(m_ctx, getContextKey(), (String)null) — a null value removes the key in this port.
            Env.SetContext(m_ctx, GetContextKey(), (string?)null);
        }

        return no;
    }

    /// <summary>The context key of the preference (Java <c>getContextKey</c>).</summary>
    /// <returns>the context key.</returns>
    private string GetContextKey()
    {
        if (cbWindow.Checked)
        {
            return "P" + m_AD_Window_ID + "|" + m_Attribute;
        }

        return "P|" + m_Attribute;
    }

    /// <summary>
    /// Saves the preference, after deleting the previous one (Java <c>insert</c>).
    /// </summary>
    public void Insert()
    {
        Log.Info(string.Empty);

        //  --- Delete first
        var no = Delete();

        //	Handle NULL
        if (string.IsNullOrEmpty(m_Value))
        {
            if (DisplayType.IsLookup(m_DisplayType))
            {
                m_Value = "-1";	//	 -1 may cause problems (BPartner - M_DiscountSchema
            }
            else if (DisplayType.IsDate(m_DisplayType))
            {
                m_Value = " ";
            }
            else
            {
                ADialog.Warn(m_WindowNo, this, "ValuePreferenceNotInserted");
                return;
            }
        }

        //  --- Inserting
        var Client_ID = cbClient.Checked ? m_AD_Client_ID : 0;
        var Org_ID = cbOrg.Checked ? m_AD_Org_ID : 0;
        var AD_Preference_ID = DB.GetNextID(m_ctx, "AD_Preference");
        //
        var sql = new StringBuilder("INSERT INTO AD_Preference ("
            + "AD_Preference_ID, AD_Client_ID, AD_Org_ID, IsActive, Created,CreatedBy,Updated,UpdatedBy,"
            + "AD_Window_ID, AD_User_ID, Attribute, Value) VALUES (");
        sql.Append(AD_Preference_ID).Append(',').Append(Client_ID).Append(',').Append(Org_ID)
            .Append(", 'Y',SysDate,").Append(m_AD_User_ID).Append(",SysDate,").Append(m_AD_User_ID).Append(", ");
        if (cbWindow.Checked)
        {
            sql.Append(m_AD_Window_ID).Append(',');
        }
        else
        {
            sql.Append("NULL,");
        }

        if (cbUser.Checked)
        {
            sql.Append(m_AD_User_ID).Append(',');
        }
        else
        {
            sql.Append("NULL,");
        }

        //
        sql.Append(DB.To_String(m_Attribute)).Append(',').Append(DB.To_String(m_Value)).Append(')');
        //
        Log.Fine(sql.ToString());
        no = DB.ExecuteUpdate(sql.ToString());
        if (no == 1)
        {
            Env.SetContext(m_ctx, GetContextKey(), m_Value);
            ADialog.Info(m_WindowNo, this, "ValuePreferenceInserted");
        }
        else
        {
            ADialog.Warn(m_WindowNo, this, "ValuePreferenceNotInserted");
        }
    }

    /// <summary>
    /// Handles a confirm-panel action (Java's <c>ActionListener</c> registration on <c>confirmPanel</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action.</param>
    private void OnConfirmPanelAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);

    /// <summary>
    /// Handles a check-box click, the port counterpart of Java's <c>addActionListener(this)</c> on the scope boxes; the
    /// empty action command is passed because a WinForms control has none.
    /// </summary>
    /// <param name="sender">the check box that was clicked.</param>
    /// <param name="e">the event arguments.</param>
    private void OnCheckBoxClick(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(string.Empty, sender as Control);
    }

    /// <summary>
    /// Returns the opened window carrying <paramref name="windowNo"/>, the substitute for Java's
    /// <c>Env.getWindow(WindowNo)</c> that <see cref="RecordInfo"/> established.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the owner form, or <see langword="null"/> when none is open.</returns>
    private static Form? FindWindow(int windowNo)
    {
        Form? frame = null;
        foreach (Form openForm in Application.OpenForms)
        {
            if (openForm is AWindow aWindow && aWindow.GetWindowNo() == windowNo)
            {
                frame = aWindow;
                break;
            }
        }

        frame ??= Form.ActiveForm;
        return frame;
    }

    /// <summary>
    /// Reads a window context value as an integer, the substitute for Java's
    /// <c>Env.getContextAsInt(ctx, WindowNo, context)</c> (the ported <c>Env</c> only has the global overload).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when it is absent or not a number.</returns>
    private static int GetWindowContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var value = Env.GetContext(ctx, windowNo, context);
        if (value.Length == 0)
        {
            return 0;
        }

        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        Log.Log(LogLevel.Severe, "(" + context + ") = " + value, null);
        return 0;
    }
}
