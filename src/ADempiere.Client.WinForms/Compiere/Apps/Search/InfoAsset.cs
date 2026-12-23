using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Asset information window: finds <c>A_Asset</c> records by value, name, business partner and product, and zooms to the
/// asset window. Port of <c>org.compiere.apps.search.InfoAsset</c>.
/// </summary>
/// <remarks>
/// <para>The Java window extends the ported <see cref="Info"/> dialog and contributes the four criteria fields it adds to
/// <see cref="Info.p_criteriaGrid"/>, the nine-column asset table layout, and the SQL where/parameter pair. It is one of the
/// concrete info windows the ported <see cref="Info.Create"/> and <see cref="Info.ShowAsset"/> factories were waiting for
/// (see the gaps those members documented).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="Info"/> (a <see cref="Form"/>); <c>setTitle</c> →
/// <see cref="Form.Text"/>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>CTextField</c>, <c>VLookup</c> →
/// the ported editors of the same names. <c>p_criteriaGrid.setLayout(new ALayout())</c> (done by Java's
/// <c>Info.jbInit</c>) has no counterpart on a constructed <see cref="Control"/>, so the class installs the ported
/// <see cref="ALayout"/> on a panel docked to fill <see cref="Info.p_criteriaGrid"/> and adds the criteria there
/// (<see cref="AddCriteria"/>), exactly as the ported <see cref="InfoInvoice"/> does.</item>
/// <item><c>addActionListener(this)</c> on a text field → <see cref="AddEnterAction"/> (a <see cref="Control.KeyDown"/>
/// handler), because a WinForms text field has no Swing action event; the lookups use their
/// <c>AddActionListener(EventHandler)</c>.</item>
/// <item><c>BigDecimal</c>/<c>Timestamp</c> are not used by this class; <c>Integer</c> → <see cref="int"/>,
/// <c>String</c> stays. <c>isValidSQLText</c>/<c>getSQLText</c> are the ported static members of <see cref="Info"/>.</item>
/// <item><c>Env.TAB_INFO</c> is the ported constant of <see cref="Env"/> and is used directly for the
/// <c>saveSelectionDetail</c> context write.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterWindow"/>, the ported
/// owner-relative centring (screen-centred when there is no owner) — the same call the ported <see cref="Info.Create"/>
/// makes).</item>
/// <item>Java's <c>public void saveSelectionDetail()</c> widens to <see langword="public"/> in Java but the ported base
/// declares it <see langword="protected"/> virtual, so the override keeps <see langword="protected"/>.</item>
/// <item><c>I_A_Asset</c>/<c>I_C_BPartner</c>/<c>I_M_Product</c> are ported as generated interfaces in
/// <c>Adempiere.Core.Domains.Models</c> and are used for the table/column name constants.</item>
/// </list>
/// <para><b>Port gaps:</b> none. The only behaviour Java declares and this window cannot repeat is the base class's
/// documented <c>p_TabNo = 0</c> gap, which does not affect this window (it reads window context only).</para>
/// </remarks>
public class InfoAsset : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 6014685562933753813L;

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static readonly string s_From = "A_ASSET a"
        + " LEFT OUTER JOIN M_Product p ON (a.M_Product_ID=p.M_Product_ID)"
        + " LEFT OUTER JOIN C_BPartner bp ON (a.C_BPartner_ID=bp.C_BPartner_ID)"
        + " LEFT OUTER JOIN AD_User u ON (a.AD_User_ID=u.AD_User_ID)";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly Info_Column[] s_Layout =
    {
        new(" ", "a.A_Asset_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "Value"), "a.Value", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Name"), "a.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "M_Product_ID"), "p.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "bp.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AD_User_ID"), "u.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AssetServiceDate"), "a.AssetServiceDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "GuaranteeDate"), "a.GuaranteeDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "VersionNo"), "a.VersionNo", typeof(string)),
    };

    /// <summary>The criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout, docked to fill <c>p_criteriaGrid</c>.</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>Value label (Java <c>labelValue</c>); its text is set in <see cref="StatInit"/>.</summary>
    private readonly CLabel labelValue = new();

    /// <summary>Value field (Java <c>fieldValue</c>).</summary>
    private readonly CTextField fieldValue = new(10);

    /// <summary>Name label (Java <c>labelName</c>); its text is set in <see cref="StatInit"/>.</summary>
    private readonly CLabel labelName = new();

    /// <summary>Name field (Java <c>fieldName</c>).</summary>
    private readonly CTextField fieldName = new(10);

    /// <summary>Business partner label (Java <c>lBPartner_ID</c>).</summary>
    private readonly CLabel lBPartner_ID = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Business partner lookup (Java <c>fBPartner_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fBPartner_ID = null!;

    /// <summary>Product label (Java <c>lProduct_ID</c>).</summary>
    private readonly CLabel lProduct_ID = new(Msg.Translate(Env.GetCtx(), "Product"));

    /// <summary>Product lookup (Java <c>fProduct_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fProduct_ID = null!;

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoAsset(Frame, boolean, int, int, String, boolean, String)</c>,
    /// deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="aAssetId">asset id (ignored, as in Java).</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    public InfoAsset(Form? frame, bool modal, int windowNo, int aAssetId, string? value,
        bool multiSelection, string? whereClause)
        : this(frame, modal, windowNo, 0, value, multiSelection, true, whereClause)
    {
        _ = aAssetId;
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoAsset(Frame, boolean, int, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    public InfoAsset(Form? frame, bool modal, int windowNo, int record_id, string? value,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "a", "A_Asset_ID", multiSelection, saveResults, whereClause)
    {
        log.Info(value + ", ID=" + record_id + ", WHERE=" + whereClause);
        Text = Msg.GetMsg(Env.GetCtx(), "InfoAsset");
        //
        var where = new StringBuilder();
        _ = where.Append("a.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = where.Append(" AND ").Append(whereClause);
        }

        SetWhereClause(where.ToString());
        SetTableLayout(s_Layout);
        SetFromClause(s_From);
        SetOrderClause("a.Value");
        //
        StatInit();
        InitInfo(record_id, value);

        //  To get the focus after the table update
        m_heldLastFocus = fieldValue;

        //  AutoQuery
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoAsset

    /// <summary>Static setup: creates the criteria fields and adds them to the criteria grid (Java <c>statInit</c>).</summary>
    private void StatInit()
    {
        //  Java: Info.jbInit installs a new ALayout() on p_criteriaGrid — see the type remarks.
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //
        labelValue.Text = Msg.GetMsg(Env.GetCtx(), "Value");
        fieldValue.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldValue);
        labelName.Text = Msg.GetMsg(Env.GetCtx(), "Name");
        fieldName.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldName);
        //  From A_Asset.
        fBPartner_ID = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(I_A_Asset.Table_Name, I_C_BPartner.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));
        lBPartner_ID.SetLabelFor(fBPartner_ID);
        fBPartner_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fBPartner_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fBPartner_ID));

        fProduct_ID = new VLookup("M_Product_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(I_A_Asset.Table_Name, I_M_Product.COLUMNNAME_M_Product_ID),
                DisplayType.Search));
        lProduct_ID.SetLabelFor(fProduct_ID);
        fProduct_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fProduct_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fProduct_ID));
        //
        AddCriteria(labelValue, new ALayoutConstraint(0, 0));
        AddCriteria(fieldValue, null);
        AddCriteria(lBPartner_ID, null);
        AddCriteria(fBPartner_ID, null);
        //
        AddCriteria(labelName, new ALayoutConstraint(1, 0));
        AddCriteria(fieldName, null);
        AddCriteria(lProduct_ID, null);
        AddCriteria(fProduct_ID, null);
    }   //  statInit

    /// <summary>Dynamic init: pre-fills the criteria from the record or the context (Java <c>initInfo</c>).</summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value to search for.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        //  Set Value and boolean criteria (if any)
        if (record_id != 0)
        {
            fieldID = record_id;
        }
        else
        {
            //  Use the value if any
            if (!string.IsNullOrEmpty(value))
            {
                fieldValue.SetValue(value);
            }
            else
            {
                //  Try to find the context - A_Asset_ID
                var aid = Env.GetContext(Env.GetCtx(), p_WindowNo, "A_Asset_ID");
                if (aid.Length != 0
                    && int.TryParse(aid, NumberStyles.Integer, CultureInfo.InvariantCulture, out var assetId))
                {
                    fieldID = assetId;
                }

                //  C_BPartner_ID
                var bp = Env.GetContext(Env.GetCtx(), p_WindowNo, "C_BPartner_ID");
                if (bp.Length != 0
                    && int.TryParse(bp, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bpartnerId))
                {
                    fBPartner_ID.SetValue(bpartnerId);
                }

                //  M_Product_ID
                var pid = Env.GetContext(Env.GetCtx(), p_WindowNo, "M_Product_ID");
                if (pid.Length != 0
                    && int.TryParse(pid, NumberStyles.Integer, CultureInfo.InvariantCulture, out var productId))
                {
                    fProduct_ID.SetValue(productId);
                }
            }
        }
    }   //  initInfo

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
            _ = sql.Append(" AND a.A_Asset_ID = ?");
        }

        //  => Value
        if (IsValidSQLText(fieldValue))
        {
            _ = sql.Append(" AND UPPER(a.Value) LIKE ?");
        }

        //  => Name
        if (IsValidSQLText(fieldName))
        {
            _ = sql.Append(" AND UPPER(a.Name) LIKE ?");
        }

        //  C_BPartner_ID
        if (fBPartner_ID.GetValue() is int bpartnerId)
        {
            _ = sql.Append(" AND a.C_BPartner_ID=").Append(bpartnerId);
        }

        //  M_Product_ID
        if (fProduct_ID.GetValue() is int productId)
        {
            _ = sql.Append(" AND a.M_Product_ID=").Append(productId);
        }

        //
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
            log.Fine("Record_ID: " + fieldID);
        }

        //  => Value
        if (IsValidSQLText(fieldValue))
        {
            parameters.Add(GetSQLText(fieldValue));
            log.Fine("Value: " + fieldValue.Text);
        }

        //  => Name
        if (IsValidSQLText(fieldName))
        {
            parameters.Add(GetSQLText(fieldName));
            log.Fine("Name: " + fieldName.Text);
        }

        return parameters;
    }   //  setParameters

    /// <summary>
    /// Saves the selected asset in the context for the callouts to read (Java <c>saveSelectionDetail</c>).
    /// </summary>
    protected override void SaveSelectionDetail()
    {
        if (p_table is null || p_table.GetSelectedRow() == -1)
        {
            return;
        }

        //  publish for Callout to read
        var id = GetSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "A_Asset_ID",
            id is null ? "0" : id.Value.ToString(CultureInfo.InvariantCulture));
    }   //  saveSelectionDetail

    /*************************************************************************/

    /// <summary>Shows the history (Java <c>showHistory</c>: logs only).</summary>
    /// <param name="record_id">the record to show.</param>
    protected override void ShowHistory(int record_id)
    {
        _ = record_id;
        log.Info("InfoAsset.showHistory");
    }   //  showHistory

    /// <summary>Whether the dialog has a history (Java <c>hasHistory</c>).</summary>
    /// <returns><see langword="false"/>.</returns>
    protected override bool HasHistory() => false;

    /// <summary>Zooms to the asset window (Java <c>zoom</c>).</summary>
    /// <param name="record_id">the record id to zoom to.</param>
    protected override void Zoom(int record_id)
    {
        log.Info("InfoAsset.zoom");
        var assetId = record_id;
        var query = new MQuery("A_Asset");
        query.AddRestriction("A_Asset_ID", MQuery.EQUAL, assetId);
        query.SetRecordCount(1);
        var adWindowNo = GetAD_Window_ID("A_Asset", true);
        Zoom(adWindowNo, query);
    }   //  zoom

    /// <summary>Whether the dialog has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;

    /// <summary>Shows the customize dialog (Java <c>customize</c>: logs only).</summary>
    protected override void Customize()
    {
        log.Info("InfoAsset.customize");
    }   //  customize

    /// <summary>Whether the dialog has a customize (Java <c>hasCustomize</c>).</summary>
    /// <returns><see langword="false"/>.</returns>
    protected override bool HasCustomize() => false;

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => fieldValue.HasChanged()
            || fieldName.HasChanged()
            || fProduct_ID.HasChanged()
            || fBPartner_ID.HasChanged();

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fieldValue.Set_oldValue();
        fieldName.Set_oldValue();
        fProduct_ID.Set_oldValue();
        fBPartner_ID.Set_oldValue();
    }

    /// <summary>Clears all fields (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        fieldValue.SetValue("");
        fieldName.SetValue("");
        fProduct_ID.SetValue(null);
        fBPartner_ID.SetValue(null);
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

    /// <summary>
    /// Installs the ENTER action on a criteria text field (Java <c>addActionListener(this)</c>): a WinForms text field has
    /// no action event, so the key is trapped instead.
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
}   //  InfoAsset
