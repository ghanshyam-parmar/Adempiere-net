using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Shipment / material receipt search window: finds <c>M_InOut</c> records by document number, description, PO reference,
/// business partner, shipper, movement-date range and the sales-order flag. Port of
/// <c>org.compiere.apps.search.InfoInOut</c>.
/// </summary>
/// <remarks>
/// <para>The Java window extends the ported <see cref="Info"/> dialog and contributes the criteria fields it adds to
/// <see cref="Info.p_criteriaGrid"/>, the fixed invoice-style table layout, and the SQL where/parameter pair.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="Info"/> (a <see cref="Form"/>); <c>setTitle</c> → <see cref="Form.Text"/>,
/// whose ported override strips the mnemonic marker exactly like Java's <c>setTitle</c>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>CTextField</c>,
/// <c>VLookup</c>, <c>VDate</c> and <c>VCheckBox</c> → the ported editors of the same names; <c>setBackground(Color)</c> on
/// a text field → <see cref="Control.BackColor"/> (the ported <see cref="CTextField"/> has no
/// <c>setBackground(Color)</c>; its <c>SetBackground(bool)</c> is the error state); <c>setToolTipText</c> on a date editor
/// → the ported <see cref="ToolTip"/> provider, because a <c>VDate</c> is a composite panel with no tooltip property (the
/// same substitution the ported <see cref="Info"/> makes for its auto-refresh check box).</item>
/// <item><c>p_criteriaGrid.add(field, new ALayoutConstraint(row, col))</c>: <see cref="Info"/> creates its
/// <c>p_criteriaGrid</c> as a plain <see cref="CPanel"/> and its own remarks record that Java's
/// <c>p_criteriaGrid.setLayout(new ALayout())</c> (done by <c>Info.jbInit</c> in Java) has no port counterpart - a
/// <see cref="Control"/>'s layout engine cannot be replaced after construction. This class therefore installs the ported
/// <see cref="ALayout"/> on a <see cref="CPanel"/> that is docked to fill <c>p_criteriaGrid</c> and adds the criteria there
/// (<see cref="AddCriteria"/>): the same manager, the same <see cref="ALayoutConstraint"/> row/column values and the same
/// arrangement as Java. The composite date panel Java also gives an <c>ALayout(0, 0, true)</c> is constructed <i>with</i> its engine (<see cref="AddField"/>).</item>
/// <item><c>ActionListener</c> → the ported editors' action events: <c>addActionListener</c> on
/// <c>VLookup</c>/<c>VDate</c>/<c>VCheckBox</c> is <c>AddActionListener(EventHandler)</c>, and on a <c>CTextField</c> (a
/// WinForms text field has no action event) the Swing "action on ENTER" is reproduced by <see cref="AddEnterAction"/> (a <c>KeyDown</c> handler); all of them call
/// <see cref="Info.ActionPerformed"/>(command, source), the port's counterpart of <c>actionPerformed(ActionEvent)</c>. Java
/// does not override <c>actionPerformed</c> in this class.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Class&lt;?&gt;</c> → <see cref="Type"/> (<c>String.class</c> → <see cref="string"/>,
/// <c>Timestamp.class</c> → <see cref="DateTime"/>, <c>Boolean.class</c> → <see cref="bool"/>,
/// <c>IDColumn.class</c> → <see cref="IDColumn"/>).</item>
/// <item><c>PreparedStatement</c> → the ported <see cref="DB"/> API; the Java abstract
/// <c>setParameters(PreparedStatement, boolean)</c> becomes <see cref="SetParameters"/>(<c>bool forCount</c>) returning the
/// positional parameter list (see <see cref="Info"/>'s remarks).</item>
/// <item><c>Env.getContext(ctx, WindowNo, TabNo, context, onlyTab)</c> is ported, so the context reads use
/// <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,int,int,string?)"/> directly (a <c>Env.TAB_INFO</c> key
/// never falls back — teo_sarca BF [ 2017987 ] — and the call sites pass <c>onlyTab = true</c>, so there is no
/// window/global fallback).</item>
/// <item><c>Util.replace</c> → the ported <c>Compiere.Util.Util.Replace</c> (spelled with its full name because
/// <c>Util</c> is also a namespace of the enclosing <c>Compiere</c> namespace).</item>
/// <item>Java's <c>protected</c> constructors are widened to <c>protected internal</c> so that the same-namespace
/// <see cref="Info.Create"/> factory can construct the window — Java's <c>protected</c> also grants package access — the
/// same widening the ported <c>CDialog</c> and <c>VLookup</c> record.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterWindow"/>, the ported
/// owner-relative centring (screen-centred when there is no owner) — the same call the ported <see cref="Info.Create"/>
/// makes for the same Java method.</item>
/// </list>
/// <para><b>Kept Java behaviour and port gaps:</b></para>
/// <list type="bullet">
/// <item><c>getSQLWhere</c>/<c>setParameters</c> test the text with <c>getText().length() &gt; 0</c> instead of the
/// <c>isValidSQLText</c> helper the other info windows use; that is kept verbatim (the parameters are still produced with
/// <see cref="Info.GetSQLText(CTextField)"/>).</item>
/// <item>The <c>M_InOut_ID</c>, <c>C_BPartner_ID</c> and <c>M_Shipper_ID</c> context lookups read tab
/// <see cref="Info.p_TabNo"/>, which the ported <see cref="Info"/> cannot determine (it is 0 — a documented gap of the base
/// class), so those criteria are normally not pre-filled.</item>
/// <item><c>Integer M_InOut_ID = record_ID; if (M_InOut_ID == null) return;</c> in <c>zoom</c> can never fire — the parameter
/// is a primitive <c>int</c> — so the dead test is not carried over.</item>
/// </list>
/// </remarks>
public class InfoInOut : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2066307179999903184L;

    /// <summary>The "AND" criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout (docked to fill <c>p_criteriaGrid</c>; see the type
    /// remarks).</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>Tooltip provider for the composite editors, which have no tooltip property of their own (Java
    /// <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_criteriaToolTip = new();

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>, declared package-private there).</summary>
    private int fieldID;

    /// <summary>Document number label (Java <c>lDocumentNo</c>).</summary>
    private readonly CLabel lDocumentNo = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Document number field (Java <c>fDocumentNo</c>).</summary>
    private readonly CTextField fDocumentNo = new(10);

    /// <summary>Description label (Java <c>lDescription</c>).</summary>
    private readonly CLabel lDescription = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Description field (Java <c>fDescription</c>).</summary>
    private readonly CTextField fDescription = new(10);

    /// <summary>PO reference label (Java <c>lPOReference</c>).</summary>
    private readonly CLabel lPOReference = new(Msg.Translate(Env.GetCtx(), "POReference"));

    /// <summary>PO reference field (Java <c>fPOReference</c>).</summary>
    private readonly CTextField fPOReference = new(10);

    /// <summary>Business partner label (Java <c>lBPartner_ID</c>).</summary>
    private readonly CLabel lBPartner_ID = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Business partner lookup (Java <c>fBPartner_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fBPartner_ID = null!;

    /// <summary>Shipper label (Java <c>lShipper_ID</c>).</summary>
    private readonly CLabel lShipper_ID = new(Msg.Translate(Env.GetCtx(), "Shipper"));

    /// <summary>Shipper lookup (Java <c>fShipper_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fShipper_ID = null!;

    /// <summary>Movement-date from label (Java <c>lDateFrom</c>).</summary>
    private readonly CLabel lDateFrom = new(Msg.Translate(Env.GetCtx(), "MovementDate"));

    /// <summary>Movement-date from editor (Java <c>fDateFrom</c>).</summary>
    private readonly VDate fDateFrom = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Range separator label (Java <c>lDateTo</c>).</summary>
    private readonly CLabel lDateTo = new("- ");

    /// <summary>Movement-date to editor (Java <c>fDateTo</c>).</summary>
    private readonly VDate fDateTo = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Sales-order check box (Java <c>fIsSOTrx</c>).</summary>
    private readonly VCheckBox fIsSOTrx = new("IsSOTrx", false, false, true, Msg.Translate(Env.GetCtx(), "IsSOTrx"), "",
        false);

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static readonly string s_From = " M_InOut i";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private static readonly string s_Order = " i.MovementDate desc, i.DocumentNo";

    /// <summary>Column info array (Java <c>s_Layout</c>).</summary>
    private static readonly Info_Column[] s_Layout =
    {
        new(" ", "i.M_InOut_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=i.C_BPartner_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "MovementDate"), "i.MovementDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "i.DocumentNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "i.Description", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "POReference"), "i.POReference", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "M_Shipper_ID"),
            "(SELECT Name FROM M_Shipper ms WHERE ms.M_Shipper_ID = i.M_Shipper_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "ShipDate"), "i.ShipDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "TrackingNo"), "i.TrackingNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "IsDropShip"), "i.IsDropShip", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "DropShip_BPartner_ID"),
            "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=i.DropShip_BPartner_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DocStatus"), "i.docstatus", typeof(string)),
    };

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoInOut(Frame, boolean, int, String, boolean, String)</c>,
    /// deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    protected internal InfoInOut(Form? frame, bool modal, int windowNo, string? value, bool multiSelection,
        string? whereClause)
        : this(frame, modal, windowNo, 0, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoInOut(Frame, boolean, int, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    protected internal InfoInOut(Form? frame, bool modal, int windowNo, int record_id, string? value,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "i", "M_InOut_ID", multiSelection, saveResults, whereClause)
    {
        log.Info("InfoInOut");
        Text = Msg.GetMsg(Env.GetCtx(), "InfoInOut");
        //
        var where = new StringBuilder("i.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = where.Append(" AND ").Append(Compiere.Util.Util.Replace(whereClause, "M_InOut.", "i."));
        }

        SetWhereClause(where.ToString());
        SetTableLayout(s_Layout);
        SetFromClause(s_From);
        SetOrderClause(s_Order);
        StatInit();
        InitInfo(record_id, value);

        //  To get the focus after the table update
        m_heldLastFocus = fDocumentNo;

        //	AutoQuery
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoInOut

    /// <summary>Static setup: creates the criteria fields and adds them to the parameter panel (Java
    /// <c>statInit</c>).</summary>
    private void StatInit()
    {
        //  Setup the Grid (Java: Info.jbInit installs a new ALayout() on p_criteriaGrid - see the type remarks)
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //
        lDocumentNo.SetLabelFor(fDocumentNo);
        fDocumentNo.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fDocumentNo);
        lDescription.SetLabelFor(fDescription);
        fDescription.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fDescription);
        lPOReference.SetLabelFor(fPOReference);
        fPOReference.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fPOReference);
        fIsSOTrx.Checked = !string.Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx"), "N",
            StringComparison.Ordinal);
        fIsSOTrx.AddActionListener((_, _) => ActionPerformed(string.Empty, fIsSOTrx));
        //
        fBPartner_ID = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInOut.Table_Name, MInOut.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));
        lBPartner_ID.SetLabelFor(fBPartner_ID);
        fBPartner_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fBPartner_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fBPartner_ID));
        //
        fShipper_ID = new VLookup("M_Shipper_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInOut.Table_Name, MInOut.COLUMNNAME_M_Shipper_ID),
                DisplayType.TableDir));
        lShipper_ID.SetLabelFor(fShipper_ID);
        fShipper_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fShipper_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fShipper_ID));
        //
        lDateFrom.SetLabelFor(fDateFrom);
        fDateFrom.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fDateFrom, Msg.Translate(Env.GetCtx(), "DateFrom"));
        fDateFrom.AddActionListener((_, _) => ActionPerformed(string.Empty, fDateFrom));
        lDateTo.SetLabelFor(fDateTo);
        fDateTo.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fDateTo, Msg.Translate(Env.GetCtx(), "DateTo"));
        fDateTo.AddActionListener((_, _) => ActionPerformed(string.Empty, fDateTo));
        //
        var dateLayout = new ALayout(0, 0, true);
        var datePanel = new CPanel(dateLayout);
        AddField(dateLayout, datePanel, fDateFrom, new ALayoutConstraint(0, 0));
        AddField(dateLayout, datePanel, lDateTo, null);
        AddField(dateLayout, datePanel, fDateTo, null);
        //  First Row
        AddCriteria(lDocumentNo, new ALayoutConstraint(0, 0));
        AddCriteria(fDocumentNo, null);
        AddCriteria(lBPartner_ID, null);
        AddCriteria(fBPartner_ID, null);
        AddCriteria(fIsSOTrx, new ALayoutConstraint(0, 5));
        //  2nd Row
        AddCriteria(lDescription, new ALayoutConstraint(1, 0));
        AddCriteria(fDescription, null);
        AddCriteria(lDateFrom, null);
        AddCriteria(datePanel, null);
        //  3rd Row
        AddCriteria(lPOReference, new ALayoutConstraint(2, 0));
        AddCriteria(fPOReference, null);
        AddCriteria(lShipper_ID, null);
        AddCriteria(fShipper_ID, null);

    }   //  statInit

    /// <summary>General init: pre-fills the criteria from the record or the context (Java <c>initInfo</c>).</summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value to search for.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        //  Set values
        if (record_id != 0)     //  A record is defined
        {
            fieldID = record_id;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.SetValue(value);
            }
            else
            {
                //  Try to find other criteria in the context
                //  M_InOut_ID
                var inOutId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "M_InOut_ID");
                if (inOutId > 0)
                {
                    fieldID = inOutId;
                }

                //  C_BPartner_ID
                var bpartnerId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID");
                if (bpartnerId > 0)
                {
                    fBPartner_ID.SetValue(bpartnerId);
                }

                //  M_Shipper_ID
                var shipperId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "M_Shipper_ID");
                if (shipperId > 0)
                {
                    fShipper_ID.SetValue(shipperId);
                }
            }
        }
    }   //  initInfo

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
            _ = sql.Append(" AND i.M_InOut_ID = ?");
        }

        //
        if (fDocumentNo.Text.Length > 0)
        {
            _ = sql.Append(" AND UPPER(i.DocumentNo) LIKE ?");
        }

        //
        if (fDescription.Text.Length > 0)
        {
            _ = sql.Append(" AND UPPER(i.Description) LIKE ?");
        }

        //
        if (fPOReference.Text.Length > 0)
        {
            _ = sql.Append(" AND UPPER(i.POReference) LIKE ?");
        }

        //
        if (fBPartner_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND i.C_BPartner_ID=?");
        }

        //
        if (fShipper_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND i.M_Shipper_ID=?");
        }

        //
        if (fDateFrom.GetValue() is not null || fDateTo.GetValue() is not null)
        {
            var from = fDateFrom.GetTimestamp();
            var to = fDateTo.GetTimestamp();
            if (from is null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(i.MovementDate, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" AND TRUNC(i.MovementDate, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(i.MovementDate, 'DD') BETWEEN ? AND ?");
            }
        }

        _ = sql.Append(" AND i.IsSOTrx=?");

        return sql.ToString();
    }   //  getSQLWhere

    /// <summary>
    /// Returns the positional parameters of <see cref="GetSQLWhere"/>, in placeholder order (Java <c>setParameters</c>).
    /// </summary>
    /// <param name="forCount">whether the count statement is being bound (unused, as in Java).</param>
    /// <returns>the parameter list.</returns>
    protected override IReadOnlyList<object?> SetParameters(bool forCount)
    {
        _ = forCount;   //  Java ignores the flag too
        var parameters = new List<object?>();
        //  => ID
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
        }

        //
        if (fDocumentNo.Text.Length > 0)
        {
            parameters.Add(GetSQLText(fDocumentNo));
        }

        if (fDescription.Text.Length > 0)
        {
            parameters.Add(GetSQLText(fDescription));
        }

        if (fPOReference.Text.Length > 0)
        {
            parameters.Add(GetSQLText(fPOReference));
        }

        //
        var bpartnerValue = fBPartner_ID.GetValue();
        if (bpartnerValue is not null)
        {
            var bpartner = (int)bpartnerValue;
            parameters.Add(bpartner);
            log.Fine("BPartner=" + bpartner);
        }

        //
        var shipperValue = fShipper_ID.GetValue();
        if (shipperValue is not null)
        {
            var shipper = (int)shipperValue;
            parameters.Add(shipper);
            log.Fine("Shipper=" + shipper);
        }

        //
        if (fDateFrom.GetValue() is not null || fDateTo.GetValue() is not null)
        {
            var from = fDateFrom.GetTimestamp();
            var to = fDateTo.GetTimestamp();
            log.Fine("Date From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                parameters.Add(to);
            }
            else if (from is not null && to is null)
            {
                parameters.Add(from);
            }
            else if (from is not null && to is not null)
            {
                parameters.Add(from);
                parameters.Add(to);
            }
        }

        parameters.Add(fIsSOTrx.Checked ? "Y" : "N");
        return parameters;
    }   //  setParameters

    /// <summary>Zooms to the shipment of a record (Java <c>zoom</c>).</summary>
    /// <param name="record_id">the record id to zoom to.</param>
    protected override void Zoom(int record_id)
    {
        log.Info("InfoInOut.zoom");
        //  Java: Integer M_InOut_ID = record_ID; if (M_InOut_ID == null) return; — the parameter is a primitive int, so the
        //  dead null test is not carried over.
        var query = new MQuery("M_InOut");
        query.AddRestriction("M_InOut_ID", MQuery.EQUAL, record_id);
        query.SetRecordCount(1);
        var adWindowNo = GetAD_Window_ID("M_InOut", fIsSOTrx.Checked);
        Zoom(adWindowNo, query);
    }   //  zoom

    /// <summary>Whether the dialog has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => fDocumentNo.HasChanged()
            || fDescription.HasChanged()
            || fPOReference.HasChanged()
            || fIsSOTrx.HasChanged()
            || fBPartner_ID.HasChanged()
            || fShipper_ID.HasChanged()
            || fDateFrom.HasChanged()
            || fDateTo.HasChanged();

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fDocumentNo.Set_oldValue();
        fDescription.Set_oldValue();
        fPOReference.Set_oldValue();
        fIsSOTrx.Set_oldValue();
        fBPartner_ID.Set_oldValue();
        fShipper_ID.Set_oldValue();
        fDateFrom.Set_oldValue();
        fDateTo.Set_oldValue();
    }

    /// <summary>Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        fDocumentNo.SetValue("");
        fDescription.SetValue("");
        fPOReference.SetValue("");
        fBPartner_ID.SetValue(null);
        fShipper_ID.SetValue(null);
        fDateFrom.SetValue(null);
        fDateTo.SetValue(null);
        fIsSOTrx.Checked = !string.Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx"), "N",
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Adds a criteria field to <see cref="Info.p_criteriaGrid"/> at a Java <c>ALayoutConstraint</c> position (Java
    /// <c>p_criteriaGrid.add(comp, constraint)</c>).
    /// </summary>
    /// <param name="control">the field or label.</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append to the last row (as in Java).</param>
    private void AddCriteria(Control control, ALayoutConstraint? constraint)
    {
        //  The constraint is registered before the control is added so that the engine does not also append a
        //  constraint-less entry for it (the layout's component check).
        m_criteriaLayout.AddLayoutComponent(control, constraint);
        m_criteriaPanel.Controls.Add(control);
    }

    /// <summary>
    /// Adds a field to one of the composite criteria panels the same way (Java
    /// <c>panel.add(field, new ALayoutConstraint(row, col))</c> on a panel that has its own <c>ALayout</c>).
    /// </summary>
    /// <param name="layout">the layout engine of the panel.</param>
    /// <param name="panel">the panel.</param>
    /// <param name="field">the field or label.</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append.</param>
    private static void AddField(ALayout layout, CPanel panel, Control field, ALayoutConstraint? constraint)
    {
        layout.AddLayoutComponent(field, constraint);
        panel.Controls.Add(field);
    }

    /// <summary>
    /// Wires a criteria text field's ENTER key to the base class's action analysis (Java
    /// <c>fDocumentNo.addActionListener(this)</c>): a WinForms text field has no action event, so the key is trapped
    /// instead. Java's <c>JTextField</c> reports its text as the action command; the action is delivered without a command
    /// here so that a document number equal to a confirm-panel command cannot act as that button.
    /// </summary>
    /// <param name="field">the text field.</param>
    private void AddEnterAction(CTextField field)
    {
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(string.Empty, field);
            }
        };
    }

    /// <summary>Disposes the criteria tooltip provider the port created outside the control tree (see
    /// <see cref="Info.DisposePortComponents"/>).</summary>
    protected override void DisposePortComponents() => m_criteriaToolTip.Dispose();
}
