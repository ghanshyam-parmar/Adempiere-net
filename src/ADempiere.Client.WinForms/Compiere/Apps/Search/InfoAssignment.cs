using System.Globalization;
using System.Text;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// View resource assignments and optionally create new ones: finds <c>S_ResourceAssignment</c> records by resource type,
/// resource and date range. Port of <c>org.compiere.apps.search.InfoAssignment</c>.
/// </summary>
/// <remarks>
/// <para>The Java window extends the ported <see cref="Info"/> dialog and contributes the four criteria fields it adds to
/// <see cref="Info.p_criteriaGrid"/>, the eight-column assignment table layout, and the SQL where/parameter pair. It is one
/// of the concrete info windows the ported <see cref="Info.Create"/> and <see cref="Info.ShowAssignment"/> factories were
/// waiting for (see the gaps those members documented).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="Info"/> (a <see cref="Form"/>); <c>setTitle</c> →
/// <see cref="Form.Text"/>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>VLookup</c>/<c>VDate</c> → the ported
/// editors of the same names. Java's <c>p_criteriaGrid.setLayout(new ALayout())</c> has no counterpart on a constructed
/// <see cref="Control"/>, so the class installs the ported <see cref="ALayout"/> on a panel docked to fill
/// <see cref="Info.p_criteriaGrid"/> and adds the criteria there (<see cref="AddCriteria"/>), exactly as the ported
/// <see cref="InfoInvoice"/> does.</item>
/// <item><c>actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>(command, source). Java overrides it only to
/// delegate to <c>super</c>; the delegated body is ported as the same-named <c>new</c> method (the ported base member is
/// not virtual), and the call sites pass it as the listener.</item>
/// <item><c>BigDecimal</c> is not used; <c>Timestamp</c> → <see cref="DateTime"/>? (the editors' <c>GetTimestamp</c>);
/// <c>DB.TO_DATE(ts, false)</c> → <see cref="DB.To_Date(DateTime, bool)"/>. <c>isResetRecordID</c>/<c>isValidSQLText</c>
/// are the ported <see cref="Info"/> members.</item>
/// <item><c>Env.getContext(ctx, WindowNo, name)</c> is ported as <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/>;
/// a non-numeric value reads as 0 where Java's <c>Integer.valueOf</c> would throw (the call sites only compare to 0).</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterWindow"/>, the ported
/// owner-relative centring (screen-centred when there is no owner).</item>
/// </list>
/// <para><b>Port gaps:</b> none. Java's commented-out <c>bNew</c> button is not carried (it is dead code there too).</para>
/// </remarks>
public class InfoAssignment : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 5017170699571459745L;

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static readonly string s_From =
        "S_ResourceAssignment ra, S_ResourceType rt, S_Resource r, C_UOM uom";

    /// <summary>Where clause (Java <c>s_Where</c>).</summary>
    private static readonly string s_Where =
        "ra.IsActive='Y' AND ra.S_Resource_ID=r.S_Resource_ID "
        + "AND r.S_ResourceType_ID=rt.S_ResourceType_ID AND rt.C_UOM_ID=uom.C_UOM_ID";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private static readonly string s_Order = "rt.Name, r.Name";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly Info_Column[] s_Layout =
    {
        new(" ", "ra.S_ResourceAssignment_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "S_ResourceType_ID"), "rt.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "S_Resource_ID"), "r.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AssignDateFrom"), "ra.AssignDateFrom", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "Qty"), "ra.Qty", typeof(double)),
        new(Msg.Translate(Env.GetCtx(), "C_UOM_ID"), "uom.UOMSymbol", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AssignDateTo"), "ra.AssignDateTo", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "IsConfirmed"), "ra.IsConfirmed", typeof(bool)),
    };

    /// <summary>The criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout, docked to fill <c>p_criteriaGrid</c>.</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>Resource-type label (Java <c>labelResourceType</c>).</summary>
    private readonly CLabel labelResourceType = new(Msg.Translate(Env.GetCtx(), "S_ResourceType_ID"));

    /// <summary>Resource-type lookup (Java <c>fieldResourceType</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fieldResourceType = null!;

    /// <summary>Resource label (Java <c>labelResource</c>).</summary>
    private readonly CLabel labelResource = new(Msg.Translate(Env.GetCtx(), "S_Resource_ID"));

    /// <summary>Resource lookup (Java <c>fieldResource</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fieldResource = null!;

    /// <summary>Date-from label (Java <c>labelFrom</c>).</summary>
    private readonly CLabel labelFrom = new(Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Date-from editor (Java <c>fieldFrom</c>).</summary>
    private readonly VDate fieldFrom = new(DisplayType.Date);

    /// <summary>Date-to label (Java <c>labelTo</c>).</summary>
    private readonly CLabel labelTo = new(Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Date-to editor (Java <c>fieldTo</c>).</summary>
    private readonly VDate fieldTo = new(DisplayType.Date);

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoAssignment(Frame, boolean, int, String, boolean, String)</c>,
    /// deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    public InfoAssignment(Form? frame, bool modal, int windowNo, string? value,
        bool multiSelection, string? whereClause)
        : this(frame, modal, windowNo, 0, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoAssignment(Frame, boolean, int, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    public InfoAssignment(Form? frame, bool modal, int windowNo, int record_id,
        string? value, bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "ra", "S_ResourceAssigment_ID",
            multiSelection, saveResults, whereClause)
    {
        log.Info(value ?? string.Empty);
        Text = Msg.GetMsg(Env.GetCtx(), "InfoAssignment");
        //
        var where = new StringBuilder(s_Where);
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = where.Append(" AND ").Append(whereClause);
        }

        SetWhereClause(where.ToString());
        SetTableLayout(s_Layout);
        SetFromClause(s_From);
        SetOrderClause(s_Order);
        //
        StatInit();
        InitInfo(record_id, value);

        //  To get the focus after the table update
        m_heldLastFocus = fieldResourceType;

        //  AutoQuery
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoAssignment

    /// <summary>
    /// Static setup — adds the fields to the parameter panel (Java <c>statInit</c>).
    /// <pre>
    ///     ResourceType  Resource  DateTimeFrom  DateTimeTo  New
    /// </pre>
    /// </summary>
    private void StatInit()
    {
        fieldResourceType = new VLookup("S_ResourceType_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MResourceType.Table_Name, MResourceType.COLUMNNAME_S_ResourceType_ID),
                DisplayType.TableDir));
        fieldResourceType.AddActionListener((_, _) => ActionPerformed(string.Empty, fieldResourceType));
        fieldResource = new VLookup("S_Resource_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MResource.Table_Name, MResource.COLUMNNAME_S_Resource_ID),
                DisplayType.TableDir));
        fieldResource.AddActionListener((_, _) => ActionPerformed(string.Empty, fieldResource));
        //
        fieldFrom.AddActionListener((_, _) => ActionPerformed(string.Empty, fieldFrom));
        fieldTo.AddActionListener((_, _) => ActionPerformed(string.Empty, fieldTo));
        //
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        AddCriteria(labelResourceType, new ALayoutConstraint(0, 0));
        AddCriteria(fieldResourceType, null);
        AddCriteria(labelResource, null);
        AddCriteria(fieldResource, null);
        //
        AddCriteria(labelFrom, new ALayoutConstraint(1, 0));
        AddCriteria(fieldFrom, null);
        AddCriteria(labelTo, null);
        AddCriteria(fieldTo, null);
    }   //  statInit

    /// <summary>Dynamic init: prepares the table and pre-fills the criteria (Java <c>initInfo</c>).</summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value to search for.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        //
        PrepareTable(GetTableLayout()!, GetFromClause(), GetWhereClause(), GetOrderClause());
        //
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        if (record_id != 0)     //  A record is defined
        {
            fieldID = record_id;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                //  Nowhere to use the value in this info dialog
            }
            else
            {
                //  Try to find the fieldID from the context
                var sra = Env.GetContext(Env.GetCtx(), p_WindowNo, "S_ResourceAssignment_ID");
                if (sra.Length != 0
                    && int.TryParse(sra, NumberStyles.Integer, CultureInfo.InvariantCulture, out var assignmentId))
                {
                    fieldID = assignmentId;
                }

                //  Find the criteria in the context
                //  S_Resource_Type_ID
                var srt = Env.GetContext(Env.GetCtx(), p_WindowNo, "S_ResourceType_ID");
                if (srt.Length > 0
                    && int.TryParse(srt, NumberStyles.Integer, CultureInfo.InvariantCulture, out var resourceTypeId))
                {
                    fieldResourceType.SetValue(resourceTypeId);
                }

                //  S_Resource_ID
                var sr = Env.GetContext(Env.GetCtx(), p_WindowNo, "S_Resource_ID");
                if (sr.Length > 0
                    && int.TryParse(sr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var resourceId))
                {
                    fieldResource.SetValue(resourceId);
                }
            }
        }
    }   //  initInfo

    /*************************************************************************/

    /// <summary>
    /// Action listener (Java <c>actionPerformed</c>): delegates to the inherited handler, as Java did.
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public new void ActionPerformed(string actionCommand, Control? source)
        => base.ActionPerformed(actionCommand, source);

    /*************************************************************************/

    /// <summary>
    /// Builds the dynamic where clause, including the leading AND (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <returns>the SQL where clause.</returns>
    protected override string GetSQLWhere()
    {
        var sql = new StringBuilder();
        //  => ID
        if (IsResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            _ = sql.Append(" AND ra.S_ResourceAssignment_ID=").Append(fieldID);
        }

        //
        if (fieldResourceType.GetValue() is int resourceTypeId)
        {
            _ = sql.Append(" AND rt.S_ResourceType_ID=").Append(resourceTypeId);
        }

        //
        if (fieldResource.GetValue() is int resourceId)
        {
            _ = sql.Append(" AND r.S_Resource_ID=").Append(resourceId);
        }

        //
        var ts = fieldFrom.GetTimestamp();
        if (ts is not null)
        {
            _ = sql.Append(" AND TRUNC(ra.AssignDateFrom, 'DD')>=").Append(DB.To_Date(ts.Value, false));
        }

        //
        ts = fieldTo.GetTimestamp();
        if (ts is not null)
        {
            _ = sql.Append(" AND TRUNC(ra.AssignDateTo, 'DD')<=").Append(DB.To_Date(ts.Value, false));
        }

        return sql.ToString();
    }   //  getSQLWhere

    /// <summary>
    /// Returns the positional parameters of <see cref="GetSQLWhere"/> (Java <c>setParameters</c>): the where clause binds
    /// its values inline, so the list is empty.
    /// </summary>
    /// <param name="forCount">whether the count statement is being bound (unused, as in Java).</param>
    /// <returns>an empty list.</returns>
    protected override IReadOnlyList<object?> SetParameters(bool forCount)
    {
        _ = forCount;
        return Array.Empty<object?>();
    }

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => fieldFrom.HasChanged()
            || fieldResource.HasChanged()
            || fieldResourceType.HasChanged()
            || fieldTo.HasChanged();

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fieldFrom.Set_oldValue();
        fieldResource.Set_oldValue();
        fieldResourceType.Set_oldValue();
        fieldTo.Set_oldValue();
    }

    /// <summary>Clears all fields (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        fieldFrom.SetValue(null);
        fieldResource.SetValue(null);
        fieldResourceType.SetValue(null);
        fieldTo.SetValue(null);
    }

    /// <summary>
    /// Adds a criteria field to the criteria panel at a Java <c>ALayoutConstraint</c> position (Java
    /// <c>p_criteriaGrid.add(comp, constraint)</c>).
    /// </summary>
    /// <param name="control">the field or label.</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append to the last row (as in Java).</param>
    private void AddCriteria(Control control, ALayoutConstraint? constraint)
    {
        m_criteriaLayout.AddLayoutComponent(control, constraint);
        m_criteriaPanel.Controls.Add(control);
    }
}   //  InfoAssignment
