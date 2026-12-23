using System.Globalization;
using System.Text;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Resource assignment dialog: shows/creates one <c>S_ResourceAssignment</c> record (resource, date, quantity, UOM, name,
/// description), lets the user update, delete or zoom into the resource schedule and saves it on OK. Port of
/// <c>org.compiere.grid.ed.VAssignmentDialog</c> (355 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/>; <c>super(frame, title, true)</c> keeps the Java owner/title/modal
/// arguments. Java's <c>setDefaultCloseOperation(WindowConstants.DISPOSE_ON_CLOSE)</c> is WinForms' behaviour for a form shown
/// with <see cref="Form.ShowDialog()"/> (see <see cref="CDialog"/>), so the call has no separate counterpart.</item>
/// <item><c>implements ActionListener</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>, the signature of
/// <see cref="AppsAction.ActionListenerHandler"/> (so it can be passed to <see cref="ConfirmPanel.AddActionListener"/>). Java's
/// single <c>actionPerformed(ActionEvent)</c> compares both <c>e.getActionCommand()</c> and <c>e.getSource()</c>, so both
/// arrive as parameters; the OK/Cancel/Zoom buttons are connected with <see cref="ConfirmPanel.WireButton"/> (the ported
/// confirm panel does not wire its own buttons) and their clicks pass the Java action command.</item>
/// <item><c>VComboBox.addActionListener(this)</c> (the resource combo) → <see cref="ComboBox.SelectionChangeCommitted"/>
/// wired with the <see cref="ComboChangedCommand"/> value. Java only compares <c>e.getSource() == fResource</c>, so the
/// command value is unused — the same substitution <see cref="VLocationDialog"/> documents.</item>
/// <item><c>JButton delete = ConfirmPanel.createDeleteButton(true)</c> → the ported <see cref="CButton"/>;
/// <c>confirmPanel.addButton(delete)</c> → <see cref="ConfirmPanel.AddComponent"/> and the button's own click raises
/// <see cref="ConfirmPanel.A_DELETE"/>, because a WinForms control carries no action command.</item>
/// <item><c>GridBagLayout</c> with explicit <c>GridBagConstraints</c>: the Java layout manager has no WinForms value
/// counterpart, so <c>mainPanel</c> hosts the port-only <see cref="TableLayoutPanel"/> <c>m_grid</c> with three columns (label,
/// field, UOM) and one row per Java <c>gridy</c>. <c>Insets</c> → <see cref="Padding"/> (left, top, right, bottom order) and
/// <c>GridBagConstraints.EAST</c>/<c>WEST</c> → <see cref="AnchorStyles.Right"/>/<see cref="AnchorStyles.Left"/>;
/// <c>fill = HORIZONTAL</c> → <see cref="AnchorStyles.Left"/> | <see cref="AnchorStyles.Right"/>.</item>
/// <item><c>AEnv.showCenterScreen(this)</c> is keep-and-pack in Java (<c>pack()</c> then centre then show). The ported
/// <see cref="AEnv.PositionCenterScreen"/> does not pack and does not show either, so <see cref="JbInit"/> ends with the
/// local <see cref="PackDialog"/> (client size computed from the grid and the confirm bar — the substitution
/// <see cref="VLocationDialog"/> documents) and <see cref="AEnv.PositionCenterScreen"/> positions the dialog; the caller
/// shows it with <see cref="Form.ShowDialog()"/>.</item>
/// <item><c>m_mAssignment.setS_Resource_ID/setAssignDateFrom/setAssignDateTo/setQty</c>: the generated
/// <see cref="Adempiere.Core.Domains.Models.X_S_ResourceAssignment"/> exposes those columns as read-only properties, and
/// <see cref="PO.Set_Value"/> is protected, so the public <see cref="PO.Set_ValueOfColumn(string,object?)"/> of the ported
/// <see cref="PO"/> writes them (same column, same value). <c>m_mAssignment.isConfirmed()</c> is
/// <see cref="IsConfirmed"/> compared with <c>"Y"</c> (the generated property is the raw flag).
/// <c>m_mAssignment.getName()/getDescription()</c> and their setters are the generated properties.</item>
/// <item><c>HashMap&lt;KeyNamePair,KeyNamePair&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> (the ported
/// <see cref="KeyNamePair"/> overrides <see cref="object.Equals(object)"/> and <see cref="object.GetHashCode"/> for value
/// semantics); <c>keySet().toArray(...)</c> → <see cref="Dictionary{TKey,TValue}.Keys"/> plus
/// <see cref="Array.Copy(Array,Array,int)"/>; <c>Arrays.sort(...)</c> → <see cref="Array.Sort{T}(T[])"/> (the ported
/// <see cref="NamePair"/> implements <see cref="IComparable"/>).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,string?)"/> plus
/// a <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/> for the JDBC nullable coercion;
/// <c>DB.close</c> → the <c>using</c> declarations. The statement keeps its <c>SqlStatement</c> for the dialog's lifetime
/// where Java kept a field.</item>
/// <item><c>BigDecimal</c> → <see langword="decimal"/>; <see cref="VNumber.GetValue"/> returns a boxed
/// <see langword="decimal"/>, so the Java cast becomes <see cref="ToDecimal"/>.</item>
/// <item><c>InfoSchedule</c> (the zoom target) is <b>not ported yet</b> (it is one of the remaining classes of
/// <c>org.compiere.apps.search</c>), so the zoom branch reports the port's documented <c>NotPortedFeature</c> message through
/// <see cref="ADialog.Info"/> instead of referencing the class; the assignment and the dialog are left as they are. When
/// <c>InfoSchedule</c> lands, Java's branch creates it with <c>(m_frame, m_mAssignment, true)</c>, shows it, and — when it
/// returns an assignment — replaces <see cref="m_mAssignment"/> and disposes this dialog.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public class VAssignmentDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 4130085811212412204L;

    /// <summary>Swing combo-box action command used for the resource combo event (Java's <c>comboBoxChanged</c>).</summary>
    private const string ComboChangedCommand = "comboBoxChanged";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VAssignmentDialog));

    /// <summary>The assignment shown/edited (Java <c>m_mAssignment</c>); <see langword="null"/> after a delete.</summary>
    private MResourceAssignment? m_mAssignment;

#pragma warning disable CS0414 // Kept for Java parity: only the unported InfoSchedule branch reads it.
    /// <summary>The parent frame passed to the schedule window (Java <c>m_frame</c>).</summary>
    private readonly Form? m_frame;
#pragma warning restore CS0414

    /// <summary>Guards the action handler while the fields are filled (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>Resource name → UOM pair (Java <c>m_lookup</c>).</summary>
    private readonly Dictionary<KeyNamePair, KeyNamePair> m_lookup = new();

    /// <summary>The dialog panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The port-only replacement of Java's GridBagLayout (see the type remarks).</summary>
    private readonly TableLayoutPanel m_grid = new();

    /// <summary>Resource label (Java <c>lResource</c>).</summary>
    private readonly CLabel lResource = new(Msg.Translate(Env.GetCtx(), "S_Resource_ID"));

    /// <summary>Resource combo, filled in the constructor (Java <c>fResource</c>).</summary>
    private readonly VComboBox fResource;

    /// <summary>Date label (Java <c>lDate</c>).</summary>
    private readonly CLabel lDate = new(Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Date editor (Java <c>fDateFrom</c>).</summary>
    private readonly VDate fDateFrom = new(DisplayType.DateTime);

    /// <summary>Quantity label (Java <c>lQty</c>).</summary>
    private readonly CLabel lQty = new(Msg.Translate(Env.GetCtx(), "Qty"));

    /// <summary>Quantity editor (Java <c>fQty</c>).</summary>
    private readonly VNumber fQty = new();

    /// <summary>The UOM of the selected resource (Java <c>lUOM</c>).</summary>
    private readonly CLabel lUOM = new();

    /// <summary>Name label (Java <c>lName</c>).</summary>
    private readonly CLabel lName = new(Msg.Translate(Env.GetCtx(), "Name"));

    /// <summary>Description label (Java <c>lDescription</c>).</summary>
    private readonly CLabel lDescription = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Name field (Java <c>fName</c>).</summary>
    private readonly CTextField fName = new(30);

    /// <summary>Description field (Java <c>fDescription</c>).</summary>
    private readonly CTextField fDescription = new(30);

    /// <summary>The confirm bar (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true, false, false, false, false, true, true);

    /// <summary>The delete button (Java <c>delete</c>).</summary>
    private readonly CButton delete = ConfirmPanel.CreateDeleteButton(true);

    /// <summary>
    /// Creates the resource-assignment dialog (Java <c>VAssignmentDialog(Frame, MResourceAssignment, boolean, boolean)</c>).
    /// </summary>
    /// <param name="frame">the parent frame, or <see langword="null"/>.</param>
    /// <param name="mAssignment">the assignment to show.</param>
    /// <param name="allowZoom">whether the zoom (resource schedule) button is shown.</param>
    /// <param name="allowDelete">whether the delete button is shown.</param>
    public VAssignmentDialog(Form? frame, MResourceAssignment mAssignment, bool allowZoom, bool allowDelete)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "VAssignmentDialog"), true)
    {
        log.Config(mAssignment.ToString());
        m_mAssignment = mAssignment;
        m_frame = frame;

        //	Java: private VComboBox fResource = new VComboBox(getResources()); — a C# field initializer cannot call an
        //	instance method, so the combo is created here, before the layout is built (the lookup is filled on first call).
        fResource = new VComboBox(GetResources());
        try
        {
            JbInit();
            if (confirmPanel.GetZoomButton() is { } zoomButton)
            {
                zoomButton.Visible = allowZoom;
            }

            delete.Visible = allowDelete;
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "VAssignmentDialog", e);
        }

        SetDisplay();   //	from mAssignment
        AEnv.PositionCenterScreen(this);
    }	//	VAssignmentDialog

    /// <summary>
    /// Static component init (Java <c>jbInit</c>): the grid of labels/fields and the confirm bar.
    /// </summary>
    /// <remarks>
    /// The Java body declares <c>throws Exception</c>; the ported constructors it uses do not throw, so the port method does
    /// not either. The constructor keeps Java's <c>try/catch</c>.
    /// </remarks>
    private void JbInit()
    {
        //	Java: fResource.addActionListener(this); delete.addActionListener(this);
        fResource.SelectionChangeCommitted += (_, _) => ActionPerformed(ComboChangedCommand, fResource);
        delete.Click += (_, _) => ActionPerformed(ConfirmPanel.A_DELETE, delete);
        confirmPanel.AddComponent(delete);
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        if (confirmPanel.GetZoomButton() is { } zoomButton)
        {
            confirmPanel.WireButton(zoomButton, ConfirmPanel.A_ZOOM);
        }

        //	Java: mainPanel.setLayout(mainLayout) — the GridBagLayout becomes the port-only table (see the type remarks).
        m_grid.ColumnCount = 3;
        m_grid.RowCount = 0;
        m_grid.AutoSize = true;
        m_grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_grid.Dock = DockStyle.Top;
        m_grid.BackColor = Color.Transparent;
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        //	Row 0: resource. Java Insets(8, 8, 4, 4) on the label, Insets(8, 0, 4, 4) on the combo.
        AddLabel(lResource, 0, new Padding(8, 8, 4, 4));
        AddField(fResource, 1, new Padding(0, 8, 4, 4), AnchorStyles.Left);
        //	Row 1: date. Java Insets(2, 8, 4, 4) / Insets(2, 0, 4, 8); the field spans two columns.
        AddLabel(lDate, 1, new Padding(8, 2, 4, 4));
        AddField(fDateFrom, 1, new Padding(0, 2, 8, 4), AnchorStyles.Left, columnSpan: 2);
        //	Row 2: quantity + UOM. Java Insets(2, 8, 4, 4), (2, 0, 4, 4), (2, 4, 4, 8).
        AddLabel(lQty, 2, new Padding(8, 2, 4, 4));
        AddField(fQty, 2, new Padding(0, 2, 4, 4), AnchorStyles.Left | AnchorStyles.Right);
        AddGridControl(lUOM, 2, 2, new Padding(4, 2, 8, 4), AnchorStyles.Left);
        //	Row 3: name. Java Insets(2, 8, 4, 4) / Insets(2, 0, 4, 8); the field spans two columns.
        AddLabel(lName, 3, new Padding(8, 2, 4, 4));
        AddField(fName, 3, new Padding(0, 2, 8, 4), AnchorStyles.Left, columnSpan: 2);
        //	Row 4: description. Java Insets(2, 8, 8, 4) / Insets(2, 0, 8, 8); the field spans two columns.
        AddLabel(lDescription, 4, new Padding(8, 2, 4, 8));
        AddField(fDescription, 4, new Padding(0, 2, 8, 8), AnchorStyles.Left, columnSpan: 2);

        mainPanel.Controls.Add(m_grid);

        //	Java: this.getContentPane().add(mainPanel, BorderLayout.CENTER); add(confirmPanel, BorderLayout.SOUTH).
        //	The fill control is added first so that the docked bottom edge keeps its space (WinForms docks by z-order).
        Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;

        //	Java: AEnv.showCenterScreen(this) — pack() (the caller shows the dialog, see the type remarks).
        PackDialog();
    }	//	jbInit

    /// <summary>Adds a right-aligned label in the first column (Java's <c>GridBagConstraints.EAST</c>).</summary>
    /// <param name="label">the label.</param>
    /// <param name="row">the row index.</param>
    /// <param name="margin">the Java insets as a padding.</param>
    private void AddLabel(CLabel label, int row, Padding margin)
    {
        label.TextAlign = ContentAlignment.MiddleRight;
        label.AutoSize = true;
        AddGridControl(label, row, 0, margin, AnchorStyles.Right);
    }

    /// <summary>Adds a west-aligned field in the second column (Java's <c>GridBagConstraints.WEST</c>).</summary>
    /// <param name="field">the field.</param>
    /// <param name="row">the row index.</param>
    /// <param name="margin">the Java insets as a padding.</param>
    /// <param name="anchor">the horizontal anchor (Java's fill/anchor).</param>
    /// <param name="columnSpan">the number of columns the field spans.</param>
    private void AddField(Control field, int row, Padding margin, AnchorStyles anchor, int columnSpan = 1)
        => AddGridControl(field, row, 1, margin, anchor, columnSpan);

    /// <summary>Adds one control to the port-only grid and makes sure the row exists.</summary>
    /// <param name="control">the control.</param>
    /// <param name="row">the row index.</param>
    /// <param name="column">the column index.</param>
    /// <param name="margin">the Java insets as a padding.</param>
    /// <param name="anchor">the anchor.</param>
    /// <param name="columnSpan">the number of columns spanned.</param>
    private void AddGridControl(Control control, int row, int column, Padding margin, AnchorStyles anchor,
        int columnSpan = 1)
    {
        while (m_grid.RowCount <= row)
        {
            m_grid.RowCount++;
            m_grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        control.Margin = margin;
        control.Anchor = anchor;
        m_grid.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            m_grid.SetColumnSpan(control, columnSpan);
        }
    }

    /// <summary>
    /// Sizes the dialog from the grid and the confirm bar (Java's <c>pack()</c>, called by <c>AEnv.showCenterScreen</c>).
    /// </summary>
    private void PackDialog()
    {
        PerformLayout();
        var gridSize = m_grid.GetPreferredSize(Size.Empty);
        ClientSize = new Size(Math.Max(360, gridSize.Width + 20), gridSize.Height + Math.Max(32, confirmPanel.Height) + 20);
    }

    /// <summary>
    /// Initializes the components and the values from the assignment (Java <c>setDisplay</c>).
    /// </summary>
    private void SetDisplay()
    {
        m_setting = true;
        var assignment = m_mAssignment;
        if (assignment is null)
        {
            m_setting = false;
            return;
        }

        //	Set Resource.
        var S_Resource_ID = assignment.S_Resource_ID;
        var resources = new KeyNamePair[m_lookup.Count];
        m_lookup.Keys.CopyTo(resources, 0);
        for (var i = 0; i < resources.Length; i++)
        {
            if (resources[i].Key == S_Resource_ID)
            {
                fResource.SetSelectedItem(resources[i]);
                break;
            }
        }

        var check = fResource.SelectedItem as KeyNamePair;
        if (check is null || check.Key != S_Resource_ID)
        {
            if (assignment.S_ResourceAssignment_ID == 0)   //	new record select first
            {
                fResource.SetSelectedItem(fResource.SelectedItem);	//	initiates UOM display
            }
            else
            {
                log.Log(LogLevel.Severe, "Resource not found ID=" + S_Resource_ID.ToString(CultureInfo.InvariantCulture));
            }
        }

        //	Set Date, Qty.
        fDateFrom.SetValue(assignment.AssignDateFrom);
        fQty.SetValue(assignment.Qty);

        //	Name, Description.
        fName.SetValue(assignment.Name);
        fDescription.SetValue(assignment.Description);

        //	Set Editor to R/O if confirmed.
        var readWrite = !IsConfirmed(assignment);
        confirmPanel.GetCancelButton().Visible = readWrite;
        fResource.SetReadWrite(readWrite);
        fDateFrom.SetReadWrite(readWrite);
        fQty.SetReadWrite(readWrite);

        m_setting = false;
    }	//	dynInit

    /// <summary>
    /// Handles every action of the dialog (Java <c>actionPerformed(ActionEvent)</c>): the field changes write into the
    /// assignment, the resource selection shows its UOM, and Zoom/Cancel/Delete/OK close the dialog.
    /// </summary>
    /// <param name="actionCommand">the Java action command (or <see cref="ComboChangedCommand"/> for the combo event).</param>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (m_setting)
        {
            return;
        }

        var assignment = m_mAssignment;
        if (assignment is null)
        {
            //	The Java field is only nulled just before disposal, so this is unreachable there; it keeps the port
            //	nullable-safe without changing the flows (the delete branch disposes the dialog).
            return;
        }

        //	Update Assignment.
        if (fResource.SelectedItem is KeyNamePair resourcePair)
        {
            assignment.Set_ValueOfColumn("S_Resource_ID", resourcePair.Key);
        }

        var assignDateFrom = fDateFrom.GetTimestamp();
        if (assignDateFrom is not null)
        {
            assignment.Set_ValueOfColumn("AssignDateFrom", assignDateFrom);
        }

        if (ToDecimal(fQty.GetValue()) is { } qty)
        {
            assignment.Set_ValueOfColumn("Qty", qty);
        }

        assignment.Name = fName.GetValue()?.ToString();
        assignment.Description = fDescription.GetValue()?.ToString();

        //	Resource - Look up UOM.
        if (ReferenceEquals(source, fResource))
        {
            if (fResource.SelectedItem is KeyNamePair selected && m_lookup.TryGetValue(selected, out var uom))
            {
                lUOM.Text = uom.ToString();
            }
            else
            {
                lUOM.Text = " ? ";
            }
        }

        //	Zoom - InfoResource.
        else if (string.Equals(actionCommand, ConfirmPanel.A_ZOOM, StringComparison.Ordinal))
        {
            using var infoSchedule = new InfoSchedule(m_frame, m_mAssignment, true);
            _ = infoSchedule.ShowDialog();
            var scheduled = infoSchedule.GetMResourceAssignment();
            if (scheduled is not null)
            {
                m_mAssignment = scheduled;
                Dispose();
            }
        }

        //	cancel - return.
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
        }

        //	delete - delete and return.
        else if (string.Equals(actionCommand, ConfirmPanel.A_DELETE, StringComparison.Ordinal))
        {
            if (assignment.Delete(true))
            {
                m_mAssignment = null;
                Dispose();
            }
            else
            {
                ADialog.Error(0, this, "ResourceAssignmentNotDeleted");
            }
        }

        //	OK - Save.
        else if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            if (CmdSave())
            {
                Dispose();
            }
        }
    }	//	actionPerformed

    /// <summary>
    /// The assignment shown/edited (Java <c>getMResourceAssignment</c>).
    /// </summary>
    /// <returns>the assignment, or <see langword="null"/> after a delete.</returns>
    public MResourceAssignment? GetMResourceAssignment() => m_mAssignment;

    /// <summary>
    /// Checks the availability and saves the assignment (Java <c>cmd_save</c>): computes the end date from the quantity
    /// converted to minutes.
    /// </summary>
    /// <returns>whether the record was saved.</returns>
    private bool CmdSave()
    {
        log.Config("");
        var assignment = m_mAssignment;
        if (assignment is null)
        {
            return false;
        }

        //	Set AssignDateTo.
        var assignDateFrom = fDateFrom.GetTimestamp();
        var qty = ToDecimal(fQty.GetValue());
        KeyNamePair? uom = null;
        if (fResource.SelectedItem is KeyNamePair selected && m_lookup.TryGetValue(selected, out var foundUom))
        {
            uom = foundUom;
        }

        //	Java dereferences the UOM pair unguarded; the port uses 0 as the missing key (no conversion) instead of throwing.
        var minutes = MUOMConversion.ConvertToMinutes(Env.GetCtx(), uom?.Key ?? 0, qty);
        var assignDateTo = TimeUtil.AddMinutess(assignDateFrom, minutes);
        assignment.Set_ValueOfColumn("AssignDateTo", assignDateTo);
        //
        //	m_mAssignment.dump();
        return assignment.Save();
    }	//	cmdSave

    /// <summary>
    /// Loads the resources and their UOMs (Java <c>getResources</c>), called from the constructor through the combo.
    /// </summary>
    /// <returns>the resources, sorted by name.</returns>
    private KeyNamePair[] GetResources()
    {
        if (m_lookup.Count == 0)
        {
            var sql = MRole.GetDefault().AddAccessSQL(
                "SELECT r.S_Resource_ID, r.Name, r.IsActive,"	//	1..3
                + "uom.C_UOM_ID,uom.UOMSymbol "					//	4..5
                + "FROM S_Resource r, S_ResourceType rt, C_UOM uom "
                + "WHERE r.S_ResourceType_ID=rt.S_ResourceType_ID AND rt.C_UOM_ID=uom.C_UOM_ID",
                "r", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
            try
            {
                using var pstmt = DB.PrepareStatement(sql);
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    var sb = new StringBuilder(JdbcRead.GetString(rs, 1) ?? string.Empty);
                    if (!string.Equals(JdbcRead.GetString(rs, 2), "Y", StringComparison.Ordinal))
                    {
                        _ = sb.Insert(0, '~').Append('~');	//	inactive marker
                    }

                    //	Key		S_Resource_ID/Name
                    var key = new KeyNamePair(JdbcRead.GetInt(rs, 0), sb.ToString());
                    //	Value	C_UOM_ID/Name
                    var value = new KeyNamePair(JdbcRead.GetInt(rs, 3), JdbcRead.GetString(rs, 4)?.Trim());
                    m_lookup[key] = value;
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
        }

        //	Convert to Array.
        var retValue = new KeyNamePair[m_lookup.Count];
        m_lookup.Keys.CopyTo(retValue, 0);
        Array.Sort(retValue);
        return retValue;
    }	//	getResources

    /// <summary>
    /// Whether the assignment is confirmed (Java <c>m_mAssignment.isConfirmed()</c>): the generated property is the raw
    /// flag, so it is compared with <c>"Y"</c>.
    /// </summary>
    /// <param name="assignment">the assignment.</param>
    /// <returns>the flag.</returns>
    private static bool IsConfirmed(MResourceAssignment assignment)
        => string.Equals(assignment.IsConfirmed, "Y", StringComparison.Ordinal);

    /// <summary>
    /// Converts a <see cref="VNumber"/> value to <see langword="decimal"/> (Java cast the value to <c>BigDecimal</c>).
    /// </summary>
    /// <param name="value">the value returned by <see cref="VNumber.GetValue"/>.</param>
    /// <returns>the decimal, or <see langword="null"/> for an empty field.</returns>
    private static decimal? ToDecimal(object? value)
        => value switch
        {
            decimal amount => amount,
            int number => number,
            _ => null,
        };
}	//	VAssignmentDialog
