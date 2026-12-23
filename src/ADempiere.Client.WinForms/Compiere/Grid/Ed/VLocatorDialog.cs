using System.Globalization;
using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Dialog to enter warehouse locator info: shows the locator selected in the locator combo (warehouse name, X/Y/Z and value)
/// and lets the user create a new locator from warehouse plus coordinates. Port of
/// <c>org.compiere.grid.ed.VLocatorDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → <see cref="Form"/>-derived <see cref="CDialog"/> (already ported); <c>super(frame, title, true)</c>
/// keeps the Java owner/title/modal arguments. <c>setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE)</c> has no WinForms
/// counterpart: a form shown with <see cref="Form.ShowDialog()"/> is disposed when it closes (see <see cref="CDialog"/>).</item>
/// <item><c>implements ActionListener, KeyListener</c> → the ports' event/handler pattern: the Java
/// <c>actionPerformed(ActionEvent)</c> becomes <see cref="ActionPerformed(string, Control?)"/> (the signature of
/// <see cref="AppsAction.ActionListenerHandler"/>, so it can be passed to
/// <see cref="ConfirmPanel.AddActionListener"/>), and <c>keyPressed</c>/<c>keyReleased</c>/<c>keyTyped</c> become
/// <see cref="KeyPressed"/>/<see cref="KeyReleased"/>/<see cref="KeyTyped"/>, raised from the fields'
/// <see cref="Control.KeyDown"/>/<see cref="Control.KeyUp"/>/<see cref="Control.KeyPress"/> events.</item>
/// <item>The ported <see cref="ConfirmPanel"/> does not wire its own buttons, so the confirm panel is connected with
/// <see cref="ConfirmPanel.AddActionListener"/> (which also makes OK/Cancel the form's default buttons, because the
/// delegate target is this dialog) plus one <see cref="ConfirmPanel.WireButton"/> call per button, tagged with
/// <see cref="ConfirmPanel.A_OK"/>/<see cref="ConfirmPanel.A_CANCEL"/> exactly like the Java action commands.</item>
/// <item>A <c>JComboBox</c>/<c>JCheckBox</c> <c>ActionListener</c> fires on every selection/state change and carries the
/// Swing action command; WinForms raises <see cref="ListControl.SelectedIndexChanged"/> and
/// <see cref="CheckBox.CheckedChanged"/>, which are wired to <see cref="ActionPerformed"/> with
/// <see cref="ComboChangedCommand"/> (the Swing combo action command); for those sources Java only compares
/// <c>e.getSource()</c>, so the command value is not used.</item>
/// <item><c>BorderLayout</c>, <c>GridBagLayout</c> and the <c>panelLayout</c>/<c>southLayout</c>/<c>gridBagLayout</c> fields
/// have no WinForms counterpart and are omitted: the Java <c>BorderLayout</c> nesting (content pane → <c>panel</c>, centre
/// <c>mainPanel</c>, south <c>southPanel</c>, north <c>confirmPanel</c>) becomes docking (<see cref="DockStyle.Fill"/> for
/// the main panel, <see cref="DockStyle.Bottom"/> for the south panel, <see cref="DockStyle.Top"/> for the confirm panel),
/// the Fill child being added first so the bottom child keeps its edge space; the GridBagLayout row/column table becomes a
/// <see cref="TableLayoutPanel"/> with two columns and eight rows (one row per Java <c>GridBagConstraints</c> grid-y).</item>
/// <item><c>GridBagConstraints.anchor</c>/<c>fill</c> + <c>Insets</c> → <see cref="Control.Anchor"/> (labels right, fields
/// left+right) plus <see cref="Control.Margin"/>; <c>panelLayout.setHgap(5)</c>/<c>setVgap(10)</c> become the grid/label
/// margins and the ten-pixel bottom padding of the main panel.</item>
/// <item><c>pack()</c> → <see cref="Control.PerformLayout"/> (there is no pack in WinForms); because the ported
/// <see cref="AEnv.PositionCenterScreen"/> does not pack either, the client area is sized explicitly from the Java
/// preferred width/height of the packed dialog.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>setLabelFor</c> → <see cref="CLabel.SetLabelFor"/>;
/// <c>setText</c>/<c>getText</c> → <see cref="Control.Text"/>.</item>
/// <item><c>JCheckBox</c> → <see cref="CheckBox"/> (Java used the plain Swing class, not <c>CCheckBox</c>);
/// <c>setSelected</c>/<c>isSelected</c> → <see cref="CheckBox.Checked"/>.</item>
/// <item><c>CComboBox</c> → the ported <see cref="CComboBox"/>; <c>addItem(Object)</c> →
/// <see cref="CComboBox.AddElement"/> (a WinForms <c>Items.Add</c> would only change the visible list, not the reducible
/// model); <c>getItemCount</c>/<c>getItemAt</c> → <see cref="CComboBox.GetItemCount"/>/<see cref="CComboBox.GetItemAt"/>;
/// <c>getSelectedItem</c>/<c>setSelectedItem</c> → <see cref="ListControl.SelectedItem"/>/
/// <see cref="CComboBox.SetSelectedItem"/>; <c>setSelectedIndex</c> → <see cref="ComboBox.SelectedIndex"/>.</item>
/// <item><c>VComboBox</c> → the ported <see cref="VComboBox"/>; <c>setModel(ComboBoxModel)</c> →
/// <see cref="CComboBox.SetModel(IList{object})"/>. The Swing model/view split is gone, so the elements that
/// <c>MLocatorLookup.fillComboBox</c> just filled are copied out of the lookup (<c>getSize</c>/<c>getElementAt</c> → the
/// ported <c>Lookup.GetSize</c>/<c>Lookup.GetElementAt</c>) into the combo model; <c>setValue(Object)</c> → the ported
/// <c>VComboBox.SetValue(object)</c> with the boxed locator id, exactly as Java passes the
/// <c>Integer</c>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>setInt</c> → <c>DB.PrepareStatement(sql, parameters, null)</c> +
/// <c>SqlStatement.ExecuteReader()</c> with the <c>using</c> declarations replacing the Java <c>close()</c> calls; the JDBC
/// 1-based <c>getInt(1)</c>/<c>getString(2)</c> calls become the 0-based <see cref="JdbcRead"/> accessors (which keep JDBC's
/// NULL coercion). <c>SQLException</c> → <see cref="Exception"/> (the ADO.NET layer has no JDBC exception type).</item>
/// <item><c>MRole.getDefault().addAccessSQL(sql, "M_Warehouse", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)</c> →
/// <c>MRole.GetDefault().AddAccessSQL(...)</c> with the ported <c>bool</c> constants.</item>
/// <item><c>MLocator</c> accessors → the real ported members: <c>getM_Locator_ID()</c>/<c>getM_Warehouse_ID()</c> and
/// <c>getX()</c>/<c>getY()</c>/<c>getZ()</c>/<c>getValue()</c> are properties
/// (<see cref="MLocator.M_Locator_ID"/>, <see cref="MLocator.M_Warehouse_ID"/>, <see cref="MLocator.X"/>,
/// <see cref="MLocator.Y"/>, <see cref="MLocator.Z"/>, <see cref="MLocator.Value"/>),
/// <c>getWarehouseName()</c> → <see cref="MLocator.GetWarehouseName"/>, and
/// <c>MLocator.get(ctx, warehouseId, value, X, Y, Z)</c> → the ported static
/// <c>MLocator.Get(ctx, mWarehouseId, value, x, y, z)</c>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; Java string concatenation renders <see langword="null"/> as
/// <c>"null"</c>, so the warehouse separator (which can be a NULL column) is appended with the same
/// <c>"null"</c> fallback; the Java <c>new StringBuffer(null)</c> <c>NullPointerException</c> guard is a
/// <c>?? string.Empty</c> instead of a crash.</item>
/// <item><c>ADialog.error(WindowNo, Frame, String, String)</c> (message token plus a detail string) has no ported
/// counterpart: the ported <c>ADialog.Error(windowNo, parent, message)</c> takes one text, so the
/// <c>FillMandatory</c> token is formatted with the ported <c>Msg.GetMsg(ctx, message, args)</c> overload and that text is
/// passed.</item>
/// <item><c>m_M_WarehouseName</c>, <c>m_AD_Client_ID</c> and <c>m_AD_Org_ID</c> are read nowhere in Java either; they are
/// kept for field parity and CS0414 ("assigned but never used") is suppressed for them.</item>
/// <item>Java's own quirks are preserved: the <c>displayLocator</c> warehouse loop <c>continue</c>s instead of
/// <c>break</c>ing, and <c>actionPerformed</c> marks the dialog changed and disposes it after OK even when
/// <c>actionOK</c> reported missing mandatory fields.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</item>
/// </list>
/// </remarks>
public class VLocatorDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 4727764506935600690L;

    /// <summary>Swing combo-box action command, used for the combo/check-box events wired to the handler.</summary>
    private const string ComboChangedCommand = "comboBoxChanged";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VLocatorDialog));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Whether the dialog result changed (Java <c>m_change</c>).</summary>
    private bool m_change;

    /// <summary>The locator lookup (Java <c>m_mLocator</c>).</summary>
    private readonly MLocatorLookup m_mLocator;

    /// <summary>The locator id (Java <c>m_M_Locator_ID</c>).</summary>
    private int m_M_Locator_ID;

    /// <summary>Whether a locator is mandatory (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>Warehouse restriction, 0 for none (Java <c>m_only_Warehouse_ID</c>).</summary>
    private int m_only_Warehouse_ID;

    /// <summary>The current warehouse id (Java <c>m_M_Warehouse_ID</c>).</summary>
    private int m_M_Warehouse_ID;

#pragma warning disable CS0414 // Assigned from the warehouse query but never read, exactly as in Java.
    /// <summary>The current warehouse name (Java <c>m_M_WarehouseName</c>).</summary>
    private string? m_M_WarehouseName;

    /// <summary>The current warehouse client (Java <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>The current warehouse organization (Java <c>m_AD_Org_ID</c>).</summary>
    private int m_AD_Org_ID;
#pragma warning restore CS0414

    /// <summary>The current warehouse value (Java <c>m_M_WarehouseValue</c>).</summary>
    private string? m_M_WarehouseValue;

    /// <summary>The locator value separator (Java <c>m_Separator</c>).</summary>
    private string? m_Separator;

    /// <summary>Main panel, the dialog's content pane child (Java <c>panel</c>).</summary>
    private readonly CPanel panel = new();

    /// <summary>Center panel holding the grid (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>South panel holding the confirm panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>The confirm panel with OK and Cancel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The locator combo (Java <c>fLocator</c>).</summary>
    private readonly VComboBox fLocator = new();

    /// <summary>The warehouse combo (Java <c>fWarehouse</c>).</summary>
    private readonly CComboBox fWarehouse = new();

    /// <summary>Create-new check box (Java <c>fCreateNew</c>).</summary>
    private readonly CheckBox fCreateNew = new();

    /// <summary>X coordinate field (Java <c>fX</c>).</summary>
    private readonly CTextField fX = new();

    /// <summary>Y coordinate field (Java <c>fY</c>).</summary>
    private readonly CTextField fY = new();

    /// <summary>Z coordinate field (Java <c>fZ</c>).</summary>
    private readonly CTextField fZ = new();

    /// <summary>Locator label (Java <c>lLocator</c>).</summary>
    private readonly CLabel lLocator = new();

    /// <summary>Read-only warehouse info field (Java <c>fWarehouseInfo</c>).</summary>
    private readonly CTextField fWarehouseInfo = new();

    /// <summary>Locator value field (Java <c>fValue</c>).</summary>
    private readonly CTextField fValue = new();

    /// <summary>Warehouse info label (Java <c>lWarehouseInfo</c>).</summary>
    private readonly CLabel lWarehouseInfo = new();

    /// <summary>Warehouse label (Java <c>lWarehouse</c>).</summary>
    private readonly CLabel lWarehouse = new();

    /// <summary>X coordinate label (Java <c>lX</c>).</summary>
    private readonly CLabel lX = new();

    /// <summary>Y coordinate label (Java <c>lY</c>).</summary>
    private readonly CLabel lY = new();

    /// <summary>Z coordinate label (Java <c>lZ</c>).</summary>
    private readonly CLabel lZ = new();

    /// <summary>Locator value label (Java <c>lValue</c>).</summary>
    private readonly CLabel lValue = new();

    /// <summary>Creates the locator dialog (Java <c>VLocatorDialog(Frame, String, MLocatorLookup, int, boolean, int)</c>).</summary>
    /// <param name="frame">the owner form (Java <c>Frame</c>), or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="mLocator">the locator lookup model.</param>
    /// <param name="M_Locator_ID">the locator to select.</param>
    /// <param name="mandatory">whether a locator is mandatory.</param>
    /// <param name="only_Warehouse_ID">restricts the warehouses when not 0.</param>
    public VLocatorDialog(Form? frame, string? title, MLocatorLookup mLocator,
        int M_Locator_ID, bool mandatory, int only_Warehouse_ID)
        : base(frame, title, true)
    {
        m_WindowNo = Env.GetWindowNo(frame);
        try
        {
            JbInit();
            //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — WinForms disposes a closed form (see remarks).
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "VLocatorDialog", ex);
        }

        //
        m_mLocator = mLocator;
        m_M_Locator_ID = M_Locator_ID;
        m_mandatory = mandatory;
        m_only_Warehouse_ID = only_Warehouse_ID;
        //
        InitLocator();
        AEnv.PositionCenterScreen(this);
    }	//	VLocatorDialog

    /// <summary>
    /// Static layout (Java <c>jbInit()</c>): labels and fields, the create-new check box and the confirm panel.
    /// </summary>
    /// <remarks>
    /// The BorderLayout/GridBagLayout fields of Java are replaced by docking and a <see cref="TableLayoutPanel"/>; the
    /// <c>Insets</c> of every <c>GridBagConstraints</c> become <see cref="Control.Margin"/>. The Java <c>pack()</c> result is
    /// not available here, so the client area is sized explicitly from the packed dialog's preferred size.
    /// </remarks>
    private void JbInit()
    {
        //	Java: panel.setLayout(panelLayout); southPanel.setLayout(southLayout); mainPanel.setLayout(gridBagLayout);
        //	panelLayout.setHgap(5); panelLayout.setVgap(10) — see the class remarks for the WinForms mapping.
        fCreateNew.Text = Msg.GetMsg(Env.GetCtx(), "CreateNew");
        fX.SetColumns(15);
        fY.SetColumns(15);
        fZ.SetColumns(15);
        lLocator.SetLabelFor(fLocator);
        lLocator.Text = Msg.Translate(Env.GetCtx(), "M_Locator_ID");
        fWarehouseInfo.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        fWarehouseInfo.SetReadWrite(false);
        fWarehouseInfo.SetColumns(15);
        fValue.SetColumns(15);
        lWarehouseInfo.SetLabelFor(fWarehouseInfo);
        lWarehouseInfo.Text = Msg.Translate(Env.GetCtx(), "M_Warehouse_ID");
        lWarehouse.SetLabelFor(fWarehouse);
        lWarehouse.Text = Msg.Translate(Env.GetCtx(), "M_Warehouse_ID");
        lX.SetLabelFor(fX);
        lX.Text = Msg.GetElement(Env.GetCtx(), "X");
        lY.SetLabelFor(fY);
        lY.Text = Msg.GetElement(Env.GetCtx(), "Y");
        lZ.SetLabelFor(fZ);
        lZ.Text = Msg.GetElement(Env.GetCtx(), "Z");
        lValue.SetLabelFor(fValue);
        lValue.Text = Msg.Translate(Env.GetCtx(), "Value");

        //	Java: getContentPane().add(panel) — a WinForms form is its own content pane.
        Controls.Add(panel);
        panel.Dock = DockStyle.Fill;

        //	Java (VLocatorDialog.java: panel/mainPanel GridBagLayout): two columns — label column 0 (EAST) and field column 1
        //	(WEST/HORIZONTAL); rows 0..7 are the Java grid-y values. The port uses the ported GridBagLayout.
        var grid = new Compiere.Swing.Layout.GridBagLayout();
        mainPanel.SetLayout(grid);

        AddRow(grid, mainPanel, 0, lLocator, fLocator);
        //	Java: mainPanel.add(fCreateNew, GridBagConstraints(1, 1, ..., Insets(10, 0, 0, 5))).
        fCreateNew.AutoSize = true;
        grid.Add(mainPanel, fCreateNew, new Compiere.Swing.Layout.GridBagConstraints(1, 1, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5, 10, 0, 0), 0, 0));
        AddRow(grid, mainPanel, 2, lWarehouseInfo, fWarehouseInfo);
        AddRow(grid, mainPanel, 3, lWarehouse, fWarehouse);
        AddRow(grid, mainPanel, 4, lX, fX);
        AddRow(grid, mainPanel, 5, lY, fY);
        AddRow(grid, mainPanel, 6, lZ, fZ);
        AddRow(grid, mainPanel, 7, lValue, fValue);

        //	Java: panel.add(mainPanel, BorderLayout.CENTER); panel.add(southPanel, BorderLayout.SOUTH);
        //	southPanel.add(confirmPanel, BorderLayout.NORTH). The ported BorderLayout replaces the dock order.
        var panelLayout = new Compiere.Swing.Layout.BorderLayout(0, 10);
        panel.SetLayout(panelLayout);
        panelLayout.Add(panel, mainPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        panelLayout.Add(panel, southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        var southLayout = new Compiere.Swing.Layout.BorderLayout();
        southPanel.SetLayout(southLayout);
        southLayout.Add(southPanel, confirmPanel, Compiere.Swing.Layout.BorderLayout.NORTH);

        //	Java: confirmPanel.addActionListener(this).
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        //	Java passed the dialog itself as the confirm-panel listener, so ConfirmPanel also made OK/Cancel its default
        //	buttons; with a method-group listener the port sets them explicitly.
        AcceptButton = confirmPanel.GetOKButton();
        CancelButton = confirmPanel.GetCancelButton();

        //	Java's pack() in AEnv.positionCenterWindow has no counterpart: the packed size is set explicitly
        //	(eight grid rows with the Java insets, the ten-pixel vgap and the 32-pixel confirm bar).
        ClientSize = new Size(380, 320);
    }	//	JbInit

    /// <summary>
    /// Adds one label/field row of the GridBagLayout table (Java's EAST label and WEST/horizontal field constraints).
    /// </summary>
    /// <param name="grid">the grid.</param>
    /// <param name="row">the row (Java's grid-y).</param>
    /// <param name="label">the label.</param>
    /// <param name="field">the field.</param>
    private static void AddRow(Compiere.Swing.Layout.GridBagLayout grid, CPanel parent, int row, CLabel label, Control field)
    {
        label.AutoSize = true;
        label.TextAlign = ContentAlignment.MiddleRight;
        //	Java: Insets(top=5, left=5, bottom=0, right=5) on the label, EAST/NONE.
        grid.Add(parent, label, new Compiere.Swing.Layout.GridBagConstraints(0, row, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5, 5, 5, 0), 0, 0));

        //	Java: Insets(top=5, left=0, bottom=0, right=5) on the field, WEST/HORIZONTAL with weightx 1.
        grid.Add(parent, field, new Compiere.Swing.Layout.GridBagConstraints(1, row, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(0, 5, 5, 0), 0, 0));
    }

    /// <summary>
    /// Dynamic initialisation: loads the warehouses and the locators and fills the fields (Java <c>initLocator()</c>).
    /// </summary>
    /// <remarks>
    /// Java's <c>pack()</c> at the end is <see cref="Control.PerformLayout"/>. The lookup is filled with
    /// <c>fillComboBox(mandatory, true, true, false)</c> and its filled elements become the combo model, because the
    /// ported <see cref="CComboBox"/> has no Swing model to which the lookup itself could be attached.
    /// </remarks>
    private void InitLocator()
    {
        log.Fine("");

        //	Load Warehouse
        var sql = "SELECT M_Warehouse_ID, Name FROM M_Warehouse";
        if (m_only_Warehouse_ID != 0)
        {
            sql += " WHERE M_Warehouse_ID=" + m_only_Warehouse_ID.ToString(CultureInfo.InvariantCulture);
        }

        var SQL = MRole.GetDefault().AddAccessSQL(
                sql, "M_Warehouse", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)
            + " ORDER BY 2";
        try
        {
            using var pstmt = DB.PrepareStatement(SQL);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                fWarehouse.AddElement(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, SQL, e);
        }

        log.Fine("Warehouses=" + fWarehouse.GetItemCount());

        //	Load existing Locators
        m_mLocator.FillComboBox(m_mandatory, true, true, false);
        log.Fine(m_mLocator.ToString());
        var locators = new List<object?>(m_mLocator.GetSize());
        for (var index = 0; index < m_mLocator.GetSize(); index++)
        {
            locators.Add(m_mLocator.GetElementAt(index));
        }

        fLocator.SetModel(locators);
        fLocator.SetValue(m_M_Locator_ID);
        fLocator.SelectedIndexChanged += (_, _) => ActionPerformed(ComboChangedCommand, fLocator);
        DisplayLocator();
        //
        fCreateNew.Checked = false;
        fCreateNew.CheckedChanged += (_, _) => ActionPerformed(ComboChangedCommand, fCreateNew);
        EnableNew();
        //
        fWarehouse.SelectedIndexChanged += (_, _) => ActionPerformed(ComboChangedCommand, fWarehouse);
        AddKeyListener(fX);
        AddKeyListener(fY);
        AddKeyListener(fZ);

        //	Update UI (Java: pack()).
        PerformLayout();
    }	//	initLocator

    /// <summary>Registers the ported key listener on a field (Java <c>field.addKeyListener(this)</c>).</summary>
    /// <param name="field">the field.</param>
    private void AddKeyListener(CTextField field)
    {
        field.KeyDown += (_, e) => KeyPressed(e);
        field.KeyUp += (_, e) => KeyReleased(e);
        field.KeyPress += (_, e) => KeyTyped(e);
    }

    /// <summary>
    /// Handles every action of the dialog (Java <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <remarks>
    /// Java compares the action command for OK/Cancel and <c>e.getSource()</c> for the combo boxes and the check box; the
    /// port receives both the Java action command and the source control. As in Java, OK marks the dialog changed and
    /// disposes it even when <see cref="ActionOK"/> reported missing mandatory fields.
    /// </remarks>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (actionCommand.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            ActionOK();
            m_change = true;
            Dispose();
        }
        else if (actionCommand.Equals(ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            m_change = false;
            Dispose();
        }
        //	Locator Change
        else if (ReferenceEquals(source, fLocator))
        {
            DisplayLocator();
        }
        //	New Value Change
        else if (ReferenceEquals(source, fCreateNew))
        {
            EnableNew();
        }
        //	Entered/Changed data for Value
        else if (fCreateNew.Checked && ReferenceEquals(source, fWarehouse))
        {
            CreateValue();
        }
    }	//	actionPerformed

    /// <summary>Key listener — does nothing, as in Java (Java <c>keyPressed(KeyEvent)</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>
    /// Key listener: recreates the locator value when the create-new mode is active (Java <c>keyReleased(KeyEvent)</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        _ = e;
        if (fCreateNew.Checked)
        {
            CreateValue();
        }
    }

    /// <summary>Key listener — does nothing, as in Java (Java <c>keyTyped(KeyEvent)</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyTyped(KeyPressEventArgs e)
    {
        _ = e;
    }

    /// <summary>Displays the value of the currently selected locator (Java <c>displayLocator()</c>).</summary>
    private void DisplayLocator()
    {
        var l = fLocator.SelectedItem as MLocator;
        if (l is null)
        {
            return;
        }

        //
        m_M_Locator_ID = l.M_Locator_ID;
        fWarehouseInfo.Text = l.GetWarehouseName();
        fX.Text = l.X ?? string.Empty;
        fY.Text = l.Y ?? string.Empty;
        fZ.Text = l.Z ?? string.Empty;
        fValue.Text = l.Value ?? string.Empty;
        GetWarehouseInfo(l.M_Warehouse_ID);
        //	Set Warehouse
        var size = fWarehouse.GetItemCount();
        for (var index = 0; index < size; index++)
        {
            if (fWarehouse.GetItemAt(index) is not KeyNamePair pp)
            {
                continue;
            }

            if (pp.Key == l.M_Warehouse_ID)
            {
                //	Java continues the loop instead of breaking; kept as-is.
                fWarehouse.SelectedIndex = index;
                continue;
            }
        }
    }	//	displayLocator

    /// <summary>Enables/disables the new-data entry fields (Java <c>enableNew()</c>).</summary>
    /// <remarks>Java's <c>pack()</c> is <see cref="Control.PerformLayout"/>.</remarks>
    private void EnableNew()
    {
        var sel = fCreateNew.Checked;
        lWarehouse.Visible = sel;
        fWarehouse.Visible = sel;
        lWarehouseInfo.Visible = !sel;
        fWarehouseInfo.Visible = !sel;
        fX.SetReadWrite(sel);
        fY.SetReadWrite(sel);
        fZ.SetReadWrite(sel);
        fValue.SetReadWrite(sel);
        PerformLayout();
    }	//	enableNew

    /// <summary>Loads the warehouse defaults for the given warehouse (Java <c>getWarehouseInfo(int)</c>).</summary>
    /// <param name="M_Warehouse_ID">the warehouse id.</param>
    private void GetWarehouseInfo(int M_Warehouse_ID)
    {
        if (M_Warehouse_ID == m_M_Warehouse_ID)
        {
            return;
        }

        //	Defaults
        m_M_Warehouse_ID = 0;
        m_M_WarehouseName = string.Empty;
        m_M_WarehouseValue = string.Empty;
        m_Separator = ".";
        m_AD_Client_ID = 0;
        m_AD_Org_ID = 0;
        //
        var SQL = "SELECT M_Warehouse_ID, Value, Name, Separator, AD_Client_ID, AD_Org_ID "
                  + "FROM M_Warehouse WHERE M_Warehouse_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(SQL, [M_Warehouse_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_M_Warehouse_ID = JdbcRead.GetInt(rs, 0);
                m_M_WarehouseValue = JdbcRead.GetString(rs, 1);
                m_M_WarehouseName = JdbcRead.GetString(rs, 2);
                m_Separator = JdbcRead.GetString(rs, 3);
                m_AD_Client_ID = JdbcRead.GetInt(rs, 4);
                m_AD_Org_ID = JdbcRead.GetInt(rs, 5);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, SQL, e);
        }
    }	//	getWarehouseInfo

    /// <summary>Creates the locator value from warehouse value, separator and X/Y/Z (Java <c>createValue()</c>).</summary>
    private void CreateValue()
    {
        //	Get Warehouse Info
        if (fWarehouse.SelectedItem is not KeyNamePair pp)
        {
            return;
        }

        GetWarehouseInfo(pp.Key);
        //
        //	Java: new StringBuffer(m_M_WarehouseValue) — a null throws there, the port starts empty instead.
        var buf = new StringBuilder(m_M_WarehouseValue ?? string.Empty);
        //	Java string concatenation renders a null separator as "null"; StringBuilder.Append does not.
        buf.Append(m_Separator ?? "null").Append(fX.Text);
        buf.Append(m_Separator ?? "null").Append(fY.Text);
        buf.Append(m_Separator ?? "null").Append(fZ.Text);
        fValue.Text = buf.ToString();
    }	//	createValue

    /// <summary>
    /// OK — checks the entered values, creates the locator when needed (Java <c>actionOK()</c>).
    /// </summary>
    /// <remarks>
    /// The Java 4-argument <c>ADialog.error</c> (token plus detail) has no ported counterpart, so the formatted
    /// <c>FillMandatory</c> message text is passed to <see cref="ADialog.Error(int, IWin32Window?, string?)"/>.
    /// </remarks>
    private void ActionOK()
    {
        if (fCreateNew.Checked)
        {
            //	Get Warehouse Info
            if (fWarehouse.SelectedItem is KeyNamePair pp)
            {
                GetWarehouseInfo(pp.Key);
            }

            //	Check mandatory values
            var mandatoryFields = new StringBuilder();
            if (m_M_Warehouse_ID == 0)
            {
                mandatoryFields.Append(lWarehouse.Text).Append(" - ");
            }

            if (fValue.Text.Length == 0)
            {
                mandatoryFields.Append(lValue.Text).Append(" - ");
            }

            if (fX.Text.Length == 0)
            {
                mandatoryFields.Append(lX.Text).Append(" - ");
            }

            if (fY.Text.Length == 0)
            {
                mandatoryFields.Append(lY.Text).Append(" - ");
            }

            if (fZ.Text.Length == 0)
            {
                mandatoryFields.Append(lZ.Text).Append(" - ");
            }

            if (mandatoryFields.Length != 0)
            {
                var missing = mandatoryFields.ToString(0, mandatoryFields.Length - 3);
                ADialog.Error(m_WindowNo, this,
                    Msg.GetMsg(Env.GetCtx(), "FillMandatory", new object?[] { missing }));
                return;
            }

            var loc = MLocator.Get(Env.GetCtx(), m_M_Warehouse_ID, fValue.Text,
                fX.Text, fY.Text, fZ.Text);
            m_M_Locator_ID = loc.M_Locator_ID;
            fLocator.AddElement(loc);
            fLocator.SetSelectedItem(loc);
        }	//	createNew

        //
        log.Config("M_Locator_ID=" + m_M_Locator_ID.ToString(CultureInfo.InvariantCulture));
    }	//	actionOK

    /// <summary>The selected locator id (Java <c>getValue()</c>).</summary>
    /// <returns>the locator id as an <see cref="int"/>, or <see langword="null"/> when none is selected.</returns>
    public int? GetValue()
    {
        var l = fLocator.SelectedItem as MLocator;
        if (l is not null && l.M_Locator_ID != 0)
        {
            return l.M_Locator_ID;
        }

        return null;
    }	//	getValue

    /// <summary>Whether the dialog result changed (Java <c>isChanged()</c>).</summary>
    /// <returns>whether the locator changed.</returns>
    public bool IsChanged()
    {
        if (m_change)
        {
            var l = fLocator.SelectedItem as MLocator;
            if (l is not null)
            {
                return l.M_Locator_ID == m_M_Locator_ID;
            }
        }

        return m_change;
    }	//	getChange
}	//	VLocatorDialog
