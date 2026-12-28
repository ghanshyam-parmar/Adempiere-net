using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.editor;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoInOutPanel</c> (Java 453 lines): the shipment/receipt info window. It
/// filters shipments by ID/document number/description/PO reference/business partner/shipper/movement-date range/
/// IsSOTrx and shows the shipment list (partner, movement date, document no, description, PO reference, shipper, ship
/// date, tracking no, drop-ship flag/partner, document status).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c> and <c>EventListener</c>; the port
/// declares the webui <see cref="org.adempiere.webui.@event.ValueChangeListener"/> (the base
/// <see cref="InfoPanel.valueChange"/>).</item>
/// <item><c>Info_Column</c>/<c>ColumnInfo</c> → the ported <see cref="ColumnInfo"/>; the document textboxes use
/// <c>getText()</c>/<c>hasChanged()</c> as in Java; <c>fBPartner_ID.getDisplay() != ""</c> is the ported
/// <see cref="WEditor.getDisplay()"/> comparison; <c>fShipper_ID.getValue() != null</c> its value.</item>
/// </list>
/// </remarks>
public class InfoInOutPanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -3927370377224858985L;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>fDocumentNo</c>.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java <c>fBPartner_ID</c> (WEditor; the concrete ported WSearchEditor).</summary>
    public WSearchEditor? fBPartner_ID { get; set; }

    /// <summary>Java <c>fShipper_ID</c> (WEditor; the concrete ported WSearchEditor).</summary>
    public WSearchEditor? fShipper_ID { get; set; }

    /// <summary>Java <c>fDescription</c>.</summary>
    public Component.Textbox fDescription { get; set; } = new();

    /// <summary>Java <c>fPOReference</c>.</summary>
    public Component.Textbox fPOReference { get; set; } = new();

    /// <summary>Java <c>fDateFrom</c>.</summary>
    public Component.Datebox fDateFrom { get; set; } = new();

    /// <summary>Java <c>fDateTo</c>.</summary>
    public Component.Datebox fDateTo { get; set; } = new();

    /// <summary>Java <c>fIsSOTrx</c> (checkbox).</summary>
    public Component.Checkbox fIsSOTrx { get; set; } = new();

    /// <summary>Java <c>lDocumentNo</c>.</summary>
    private Component.Label lDocumentNo = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Java <c>lDescription</c>.</summary>
    private Component.Label lDescription = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Java <c>lPOReference</c>.</summary>
    private Component.Label lPOReference = new(Msg.Translate(Env.GetCtx(), "POReference"));

    /// <summary>Java <c>lDateFrom</c>.</summary>
    private Component.Label lDateFrom = new(Msg.Translate(Env.GetCtx(), "MovementDate"));

    /// <summary>Java <c>lDateTo</c>.</summary>
    private Component.Label lDateTo = new("-");

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = " M_InOut i";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = " i.MovementDate desc, i.DocumentNo";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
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
    ];

    /// <summary>Java compatibility constructor (Java <c>InfoInOutPanel(int WindowNo, int record_id, String value,
    /// boolean multiSelection, String whereClause)</c>).</summary>
    protected internal InfoInOutPanel(int windowNo, int recordId, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showInOut"/>.</summary>
    public InfoInOutPanel(int windowNo, int recordId, string? value)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoInOutPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    protected internal InfoInOutPanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "i", "M_InOut_ID", multiSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        log.Info("InfoInOut");
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoInOut"));
        //
        var where = new System.Text.StringBuilder("i.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(Util.Replace(whereClause, "M_InOut.", "i."));
        }

        setWhereClause(where.ToString());
        setTableLayout(s_Layout);
        setFromClause(s_From);
        setOrderClause(s_Order);
        //
        statInit();
        initInfo(recordId, value);
        //
        if (autoQuery() || recordId != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }

        //
        p_loadedOK = true;
    }  //  InfoInOutPanel

    /// <summary>Java <c>statInit()</c>: the criteria textboxes/dates/checkbox/search editors and the three criteria rows.
    /// </summary>
    private void statInit()
    {
        fDocumentNo.setWidth("100%");
        fDocumentNo.addEventListener("onChange", this);
        fDocumentNo.setAttribute("zk_component_ID", "Lookup_Criteria_DocumentNo");
        fDescription.setWidth("100%");
        fDescription.addEventListener("onChange", this);
        fDescription.setAttribute("zk_component_ID", "Lookup_Criteria_Description");
        fPOReference.setWidth("100%");
        fPOReference.addEventListener("onChange", this);
        fPOReference.setAttribute("zk_component_ID", "Lookup_Criteria_POReference");

        //  Format the dates and number boxes.
        fDateFrom = new Component.Datebox();
        fDateFrom.setWidth("97px");
        fDateFrom.setAttribute("zk_component_ID", "Lookup_Criteria_DateFrom");
        fDateFrom.addEventListener("onChange", this);
        //
        fDateTo = new Component.Datebox();
        fDateTo.setWidth("97px");
        fDateTo.setAttribute("zk_component_ID", "Lookup_Criteria_DateTo");
        fDateTo.addEventListener("onChange", this);
        //
        var dateFormat = DisplayType.GetDateFormat(DisplayType.Date, AEnv.getLanguage(Env.GetCtx()));
        fDateFrom.setFormat(dateFormat.ToPattern());
        fDateTo.setFormat(dateFormat.ToPattern());

        fIsSOTrx.setLabel(Msg.Translate(Env.GetCtx(), "IsSOTrx"));
        fIsSOTrx.setName("IsSOTrx");
        fIsSOTrx.setAttribute("zk_component_ID", "Lookup_Criteria_IsSoTrx");
        fIsSOTrx.addActionListener(this);
        fIsSOTrx.setChecked(!"N".Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx")));

        fBPartner_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInOut.Table_Name, MInOut.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "", false, false, true);
        fBPartner_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fBPartner_ID.addValueChangeListener(this);
        //
        fShipper_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInOut.Table_Name, MInOut.COLUMNNAME_M_Shipper_ID),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "M_Shipper_ID"), "", false, false, true);
        fShipper_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_Shipper_ID");
        fShipper_ID.addValueChangeListener(this);

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(lDocumentNo.rightAlign());
        row.appendChild(fDocumentNo);
        if (fBPartner_ID.getLabel() is { } bpartnerLabel)
        {
            row.appendChild(bpartnerLabel.rightAlign());
        }

        row.appendChild(fBPartner_ID.getComponent());
        row.appendChild(fIsSOTrx);

        row = new Component.Row();
        row.setSpans("1, 1, 1, 2");
        rows.appendChild(row);
        row.appendChild(lDescription.rightAlign());
        row.appendChild(fDescription);
        row.appendChild(lDateFrom.rightAlign());
        var hbox = new Component.Hbox();
        hbox.appendChild(fDateFrom);
        hbox.appendChild(lDateTo);
        hbox.appendChild(fDateTo);
        row.appendChild(hbox);

        row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(lPOReference.rightAlign());
        row.appendChild(fPOReference);
        if (fShipper_ID.getLabel() is { } shipperLabel)
        {
            row.appendChild(shipperLabel.rightAlign());
        }

        row.appendChild(fShipper_ID.getComponent());
        row.appendChild(new Component.Label());

        p_criteriaGrid.appendChild(rows);
        setSizes();
    }

    /// <summary>Java <c>initInfo(int record_id, String value)</c>.</summary>
    private void initInfo(int recordId, string? value)
    {
        if (recordId != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + recordId + " - " + value);
        }

        //  Set values.
        if (recordId != 0)  //  A record is defined.
        {
            fieldID = recordId;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.setValue(value);
            }
            else
            {
                //  Try to find other criteria in the context.
                //  M_InOut_ID.
                var id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "M_InOut_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var inOutId) && inOutId > 0)
                {
                    fieldID = inOutId;
                }

                //  C_BPartner_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var bpartnerId) && bpartnerId > 0)
                {
                    fBPartner_ID?.setValue(bpartnerId);
                }

                //  M_Shipper_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "M_Shipper_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var shipperId) && shipperId > 0)
                {
                    fShipper_ID?.setValue(shipperId);
                }
            }
        }
    }  //  initInfo

    /// <inheritdoc />
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();

        //  => ID
        if (isResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            sql.Append(" AND i.M_InOut_ID = ?");
        }

        //
        if ((fDocumentNo.getText() ?? string.Empty).Length > 0)
        {
            sql.Append(" AND UPPER(i.DocumentNo) LIKE ?");
        }

        //
        if ((fDescription.getText() ?? string.Empty).Length > 0)
        {
            sql.Append(" AND UPPER(i.Description) LIKE ?");
        }

        //
        if ((fPOReference.getText() ?? string.Empty).Length > 0)
        {
            sql.Append(" AND UPPER(i.POReference) LIKE ?");
        }

        //
        if (fBPartner_ID?.getDisplay() != "")
        {
            sql.Append(" AND i.C_BPartner_ID=?");
        }

        //
        if (fShipper_ID?.getValue() is not null)
        {
            sql.Append(" AND i.M_Shipper_ID=?");
        }

        //
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            log.Fine("Date From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                sql.Append(" AND TRUNC(i.MovementDate, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND TRUNC(i.MovementDate, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND TRUNC(i.MovementDate, 'DD') BETWEEN ? AND ?");
            }
        }

        sql.Append(" AND i.IsSOTrx=?");
        return sql.ToString();
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the ID, texts, partner,
    /// shipper, date range and IsSOTrx through <see cref="SqlParameterBinder"/>.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        _ = forCount;
        if (pstmt is not SqlStatement statement)
        {
            return;
        }

        var values = new List<object?>();

        //  => ID
        if (fieldID != 0)
        {
            values.Add(fieldID);
        }

        //
        if ((fDocumentNo.getText() ?? string.Empty).Length > 0)
        {
            values.Add(getSQLText(fDocumentNo));
        }

        //
        if ((fDescription.getText() ?? string.Empty).Length > 0)
        {
            values.Add(getSQLText(fDescription));
        }

        //
        if ((fPOReference.getText() ?? string.Empty).Length > 0)
        {
            values.Add(getSQLText(fPOReference));
        }

        //
        if (fBPartner_ID?.getDisplay() != "")
        {
            var bp = fBPartner_ID?.getValue();
            values.Add(bp);
            log.Fine("BPartner=" + bp);
        }

        //
        if (fShipper_ID?.getValue() is not null)
        {
            var bp = fShipper_ID.getValue();
            values.Add(bp);
            log.Fine("Shipper=" + bp);
        }

        //
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            if (from is null && to is not null)
            {
                values.Add(to);
            }
            else if (from is not null && to is null)
            {
                values.Add(from);
            }
            else if (from is not null && to is not null)
            {
                values.Add(from);
                values.Add(to);
            }
        }

        values.Add(fIsSOTrx.isChecked() ? "Y" : "N");

        var command = statement.Command;
        command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
    }  //  setParameters

    /// <summary>Java <c>zoom()</c>: zooms to the M_InOut window of the selected record (SO/PO window per IsSOTrx).
    /// </summary>
    public override void zoom()
    {
        log.Info("InfoInOut.zoom");
        var M_InOut_ID = getSelectedRowKey();
        if (M_InOut_ID is null)
        {
            return;
        }

        var query = new MQuery("M_InOut");
        query.AddRestriction("M_InOut_ID", MQuery.EQUAL, M_InOut_ID);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("M_InOut", fIsSOTrx.isSelected());
        AEnv.zoom(AD_WindowNo, query);
    }  //  zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any tracked filter field changed since the last query.
    /// </summary>
    protected override bool hasOutstandingChanges()
        => fDocumentNo.hasChanged()
           || fDescription.hasChanged()
           || fPOReference.hasChanged()
           || fIsSOTrx.hasChanged()
           || (fBPartner_ID?.hasChanged() ?? false)
           || (fShipper_ID?.hasChanged() ?? false)
           || fDateFrom.hasChanged()
           || fDateTo.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: copies the current value to the old value of every tracked field.
    /// </summary>
    protected override void setFieldOldValues()
    {
        fDocumentNo.set_oldValue();
        fDescription.set_oldValue();
        fPOReference.set_oldValue();
        fIsSOTrx.set_oldValue();
        fBPartner_ID?.set_oldValue();
        fShipper_ID?.set_oldValue();
        fDateFrom.set_oldValue();
        fDateTo.set_oldValue();
    }

    /// <summary>Reads a <see cref="Component.Datebox"/> value as <see cref="DateTime"/>? (Java <c>Timestamp</c>).
    /// </summary>
    private static DateTime? asDate(object? value) => value switch
    {
        DateTime dateTime => dateTime,
        DateTimeOffset offset => offset.DateTime,
        null => null,
        _ => DateTime.TryParse(value.ToString(), System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var parsed) ? parsed : null,
    };
}
