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
/// Port of <c>org.adempiere.webui.panel.InfoOrderPanel</c> (Java 552 lines): the order info window. It filters orders
/// by ID/document number/description/PO reference/business partner/date ordered range/grand-total range/IsSOTrx/
/// IsDelivered and shows the order list (partner, date, currency, grand total, converted amount, SO flag, description,
/// PO reference, delivered/received, document status).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c>; the port declares the webui
/// <see cref="org.adempiere.webui.@event.ValueChangeListener"/> whose <c>valueChange</c> is the base
/// <see cref="InfoPanel.valueChange"/>.</item>
/// <item><c>Info_Column</c> → the ported <see cref="ColumnInfo"/>; <c>MOrder.isSOTrx()</c> → <see cref="MOrder.isSOTrx"/>
/// and <c>isDelivered()</c> → <see cref="MOrder.IsDelivered"/> == "Y".</item>
/// <item><c>Writeable</c> to <c>PreparedStatement</c>: positional parameters are bound with
/// <see cref="SqlParameterBinder.Bind"/> on the statement's command (as in the other ported info panels).</item>
/// </list>
/// </remarks>
public class InfoOrderPanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 8725276769956103867L;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>lblDocumentNo</c>.</summary>
    private Component.Label lblDocumentNo = new();

    /// <summary>Java <c>lblDescription</c>.</summary>
    private Component.Label lblDescription = new();

    /// <summary>Java <c>lblDateOrdered</c>.</summary>
    private Component.Label lblDateOrdered = new();

    /// <summary>Java <c>lblOrderRef</c>.</summary>
    private Component.Label lblOrderRef = new();

    /// <summary>Java <c>lblGrandTotal</c>.</summary>
    private Component.Label lblGrandTotal = new();

    /// <summary>Java <c>fDocumentNo</c>.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java <c>fDescription</c>.</summary>
    public Component.Textbox fDescription { get; set; } = new();

    /// <summary>Java <c>fPOReference</c>.</summary>
    public Component.Textbox fPOReference { get; set; } = new();

    /// <summary>Java <c>fDateFrom</c>.</summary>
    public Component.Datebox fDateFrom { get; set; } = new();

    /// <summary>Java <c>fDateTo</c>.</summary>
    public Component.Datebox fDateTo { get; set; } = new();

    /// <summary>Java <c>fAmtFrom</c>.</summary>
    public Component.NumberBox fAmtFrom { get; set; } = new(false);

    /// <summary>Java <c>fAmtTo</c>.</summary>
    public Component.NumberBox fAmtTo { get; set; } = new(false);

    /// <summary>Java <c>fBPartner_ID</c> (search editor).</summary>
    public WSearchEditor? fBPartner_ID { get; set; }

    /// <summary>Java <c>fIsSOTrx</c> (checkbox).</summary>
    public Component.Checkbox fIsSOTrx { get; set; } = new();

    /// <summary>Java <c>fIsDelivered</c> (checkbox).</summary>
    public Component.Checkbox fIsDelivered { get; set; } = new();

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = " C_Order o";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = " o.DateOrdered desc, o.DocumentNo";

    /// <summary>Array of column info (Java <c>s_Layout</c>, built by <see cref="getTableLayout"/>).</summary>
    private static ColumnInfo[]? s_Layout;

    /// <summary>Java compatibility constructor (Java <c>InfoOrderPanel(int WindowNo, int record_id, String value,
    /// boolean multiSelection, String whereClause)</c>).</summary>
    protected internal InfoOrderPanel(int windowNo, int recordId, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showOrder"/>.</summary>
    public InfoOrderPanel(int windowNo, int recordId, string? value)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoOrderPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    protected internal InfoOrderPanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "o", "C_Order_ID", multiSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        log.Info("InfoOrder");
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoOrder"));
        //
        var where = new System.Text.StringBuilder("o.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(Util.Replace(whereClause, "C_Order.", "o."));
        }

        setWhereClause(where.ToString());
        setTableLayout(s_Layout);
        setFromClause(s_From);
        setOrderClause(s_Order);
        //
        setShowTotals(true);
        //
        statInit();
        initInfo(recordId, value);

        //  AutoQuery.
        if (autoQuery() || recordId != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }

        p_loadedOK = true;
    }

    /// <summary>Java <c>initComponents()</c>: the criteria labels, textboxes, date/number boxes, checkboxes and the
    /// business-partner search editor.</summary>
    public void initComponents()
    {
        lblDocumentNo = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "DocumentNo")));
        lblDescription = new Component.Label(Msg.Translate(Env.GetCtx(), "Description"));
        lblDateOrdered = new Component.Label(Msg.Translate(Env.GetCtx(), "DateOrdered"));
        lblOrderRef = new Component.Label(Msg.Translate(Env.GetCtx(), "POReference"));
        lblGrandTotal = new Component.Label(Msg.Translate(Env.GetCtx(), "GrandTotal"));

        fDocumentNo = new Component.Textbox();
        fDocumentNo.addEventListener("onChange", this);
        fDocumentNo.setAttribute("zk_component_ID", "Lookup_Criteria_DocumentNo");
        fDescription = new Component.Textbox();
        fDescription.addEventListener("onChange", this);
        fDescription.setAttribute("zk_component_ID", "Lookup_Criteria_Description");
        fPOReference = new Component.Textbox();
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
        //
        fAmtFrom = new Component.NumberBox(false);
        if (fAmtFrom.getDecimalbox() is Component.Decimalbox fromBox)
        {
            fromBox.setWidth("90px");
        }

        fAmtFrom.setAttribute("zk_component_ID", "Lookup_Criteria_AmtFrom");
        fAmtFrom.addEventListener("onChange", this);
        //
        fAmtTo = new Component.NumberBox(false);
        if (fAmtTo.getDecimalbox() is Component.Decimalbox toBox)
        {
            toBox.setWidth("90px");
        }

        fAmtTo.setAttribute("zk_component_ID", "Lookup_Criteria_AmtTo");
        fAmtTo.addEventListener("onChange", this);
        //
        var format = DisplayType.GetNumberFormat(DisplayType.Amount, AEnv.getLanguage(Env.GetCtx()));
        if (fAmtFrom.getDecimalbox() is Component.Decimalbox amountFromBox)
        {
            amountFromBox.setFormat(format.Pattern);
            amountFromBox.setStyle("text-align:right; " + amountFromBox.getStyle());
        }

        if (fAmtTo.getDecimalbox() is Component.Decimalbox amountToBox)
        {
            amountToBox.setFormat(format.Pattern);
            amountToBox.setStyle("text-align:right; " + amountToBox.getStyle());
        }

        //
        fIsSOTrx = new Component.Checkbox();
        fIsSOTrx.setLabel(Msg.Translate(Env.GetCtx(), "IsSOTrx"));
        fIsSOTrx.setName("IsSOTrx");
        fIsSOTrx.setAttribute("zk_component_ID", "Lookup_Criteria_IsSoTrx");
        fIsSOTrx.setAttribute("IsDynamic", "True");
        fIsSOTrx.addActionListener(this);

        fIsDelivered = new Component.Checkbox();
        fIsDelivered.setLabel(Msg.Translate(Env.GetCtx(), "IsDelivered"));
        fIsDelivered.setName("IsDelivered");
        fIsDelivered.setAttribute("zk_component_ID", "Lookup_Criteria_IsDelivered");
        fIsDelivered.addActionListener(this);

        fBPartner_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MOrder.Table_Name, MOrder.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "", false, false, true);
        fBPartner_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fBPartner_ID.addValueChangeListener(this);
    }

    /// <summary>Java <c>statInit()</c>: builds the three criteria rows into the base criteria grid.</summary>
    public void statInit()
    {
        initComponents();

        fDocumentNo.setWidth("100%");
        fDescription.setWidth("100%");
        fPOReference.setWidth("100%");
        fDateFrom.setWidth("165px");
        fDateTo.setWidth("165px");
        if (fAmtFrom.getDecimalbox() is Component.Decimalbox fromBox)
        {
            fromBox.setWidth("155px");
        }

        if (fAmtTo.getDecimalbox() is Component.Decimalbox toBox)
        {
            toBox.setWidth("155px");
        }

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(lblDocumentNo.rightAlign());
        row.appendChild(fDocumentNo);
        if (fBPartner_ID?.getLabel() is { } bpartnerLabel)
        {
            row.appendChild(bpartnerLabel.rightAlign());
        }

        if (fBPartner_ID?.getComponent() is not null)
        {
            row.appendChild(fBPartner_ID.getComponent());
        }

        row.appendChild(fIsSOTrx);

        row = new Component.Row();
        row.setSpans("1, 1, 1, 2");
        rows.appendChild(row);
        row.appendChild(lblDescription.rightAlign());
        row.appendChild(fDescription);
        row.appendChild(lblDateOrdered.rightAlign());
        var hbox = new Component.Hbox();
        hbox.appendChild(fDateFrom);
        hbox.appendChild(new Component.Label("-"));
        hbox.appendChild(fDateTo);
        hbox.appendChild(fIsDelivered);
        row.appendChild(hbox);

        row = new Component.Row();
        row.setSpans("1, 1, 1, 2");
        rows.appendChild(row);
        row.appendChild(lblOrderRef.rightAlign());
        row.appendChild(fPOReference);
        row.appendChild(lblGrandTotal.rightAlign());
        hbox = new Component.Hbox();
        hbox.appendChild(fAmtFrom);
        hbox.appendChild(new Component.Label("-"));
        hbox.appendChild(fAmtTo);
        row.appendChild(hbox);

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

        //
        if (recordId != 0)
        {
            fieldID = recordId;

            //  Have to set boolean fields in query.
            var trxName = Trx.CreateTrxName();
            var o = new MOrder(Env.GetCtx(), recordId, trxName);
            fIsSOTrx.setSelected(o.isSOTrx());
            fIsDelivered.setSelected(o.IsDelivered == "Y");
            Trx.Get(trxName, false)?.Close();
        }
        else  //  Try to find other criteria in the context.
        {
            //  C_BPartner_ID - restrict the search to the current BPartner.
            var id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", true);
            if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var bpartnerId) && bpartnerId > 0)
            {
                fBPartner_ID?.setValue(bpartnerId);
            }

            //  The value passed in from the field.
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.setValue(value);
            }
            else
            {
                //  C_Order_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Order_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var orderId) && orderId > 0)
                {
                    fieldID = orderId;

                    //  Have to set boolean fields in query.
                    var trxName = Trx.CreateTrxName();
                    //  Java uses record_id here (which is 0 in this branch) - reproduced verbatim.
                    var o = new MOrder(Env.GetCtx(), recordId, trxName);
                    fIsSOTrx.setSelected(o.isSOTrx());
                    fIsDelivered.setSelected(o.IsDelivered == "Y");
                    Trx.Get(trxName, false)?.Close();
                }
            }
        }
    }  //  initInfo

    /// <summary>Java <c>getTableLayout()</c>: builds the order info columns (key, partner, date ordered, document no,
    /// currency, grand total, converted amount, SO flag, description, PO reference, delivered/received and doc status),
    /// stores them in <c>s_Layout</c> and returns them.</summary>
    protected override ColumnInfo[]? getTableLayout()
    {
        var list = new List<ColumnInfo>
        {
            new(" ", "o.C_Order_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
                "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=o.C_BPartner_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "DateOrdered"), "o.DateOrdered", typeof(DateTime)),
            new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "o.DocumentNo", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
                "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=o.C_Currency_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "GrandTotal"), "o.GrandTotal", typeof(decimal)),
            new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
                "currencyBase(o.GrandTotal,o.C_Currency_ID,o.DateAcct, o.AD_Client_ID,o.AD_Org_ID)", typeof(decimal)),
            new(Msg.Translate(Env.GetCtx(), "IsSOTrx"), "o.IsSOTrx", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "Description"), "o.Description", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "POReference"), "o.POReference", typeof(string)),
        };
        if (fIsSOTrx.isChecked())
        {
            list.Add(new ColumnInfo(Msg.Translate(Env.GetCtx(), "IsDelivered"), "o.IsDelivered", typeof(bool)));
        }
        else
        {
            list.Add(new ColumnInfo(Msg.Translate(Env.GetCtx(), "Received"), "o.IsDelivered", typeof(bool)));
        }

        list.Add(new ColumnInfo(Msg.Translate(Env.GetCtx(), "DocStatus"), "o.docstatus", typeof(string)));
        //
        s_Layout = [.. list];
        //
        return s_Layout;
    }  //  getTableLayout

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
            sql.Append(" AND o.C_Order_ID = ?");
        }

        //
        if (isValidSQLText(fDocumentNo))
        {
            sql.Append(" AND UPPER(o.DocumentNo) LIKE ?");
        }

        //
        if (isValidSQLText(fDescription))
        {
            sql.Append(" AND UPPER(o.Description) LIKE ?");
        }

        //
        if (isValidSQLText(fPOReference))
        {
            sql.Append(" AND UPPER(o.POReference) LIKE ?");
        }

        //
        if (fBPartner_ID?.getValue() is not null)
        {
            sql.Append(" AND o.C_BPartner_ID=?");
        }

        //
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            log.Fine("Date From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                sql.Append(" AND TRUNC(o.DateOrdered, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND TRUNC(o.DateOrdered, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND TRUNC(o.DateOrdered, 'DD') BETWEEN ? AND ?");
            }
        }

        //
        if (fAmtFrom.getValue() is not null || fAmtTo.getValue() is not null)
        {
            var from = fAmtFrom.getValue();
            var to = fAmtTo.getValue();
            if (from is null && to is not null)
            {
                sql.Append(" AND o.GrandTotal <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND o.GrandTotal >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND o.GrandTotal BETWEEN ? AND ?");
            }
        }

        sql.Append(" AND o.IsSOTrx=?");
        sql.Append(" AND o.IsDelivered=?");

        log.Finer(sql.ToString());
        return sql.ToString();
    }

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the ID, text, partner, date
    /// range, amount range, IsSOTrx and IsDelivered values through <see cref="SqlParameterBinder"/>.</summary>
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

        if (isValidSQLText(fDocumentNo))
        {
            values.Add(getSQLText(fDocumentNo));
        }

        if (isValidSQLText(fDescription))
        {
            values.Add(getSQLText(fDescription));
        }

        if (isValidSQLText(fPOReference))
        {
            values.Add(getSQLText(fPOReference));
        }

        //
        if (fBPartner_ID?.getValue() is not null)
        {
            var bp = fBPartner_ID.getValue();
            values.Add(bp);
            log.Fine("BPartner=" + bp);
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

        //
        if (fAmtFrom.getValue() is not null || fAmtTo.getValue() is not null)
        {
            var from = fAmtFrom.getValue();
            var to = fAmtTo.getValue();
            log.Fine("Amt From=" + from + ", To=" + to);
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

        values.Add(fIsSOTrx.isSelected() ? "Y" : "N");
        values.Add(fIsDelivered.isSelected() ? "Y" : "N");

        var command = statement.Command;
        command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
    }

    /// <summary>Java <c>onEvent(Event e)</c>: the IsSOTrx checkbox relabels the delivery checkbox (IsDelivered /
    /// Received) and passes the event to the base panel.</summary>
    public override void onEvent(object? eventArg)
    {
        //  Handle specific actions if possible or pass the event to the parent class.
        if (!p_loadedOK)
        {
            return;
        }

        var component = (eventArg as org.adempiere.webui.@event.ZkEvent)?.getTarget() ?? eventArg;

        if (component is not null)
        {
            if (component is Component.Checkbox cb)
            {
                //  ShowDetail check box.
                if (cb.getName() == "IsSOTrx")
                {
                    if (cb.isChecked())
                    {
                        fIsDelivered.setLabel(Msg.Translate(Env.GetCtx(), "IsDelivered"));
                    }
                    else
                    {
                        fIsDelivered.setLabel(Msg.Translate(Env.GetCtx(), "Received"));
                    }
                }
            }
        }

        //
        base.onEvent(eventArg);
    }

    /// <summary>Java <c>zoom()</c>: zooms to the C_Order window of the selected order (SO/PO window per IsSOTrx).
    /// </summary>
    public override void zoom()
    {
        log.Info("");
        var C_Order_ID = getSelectedRowKey();
        if (C_Order_ID is null)
        {
            return;
        }

        var query = new MQuery("C_Order");
        query.AddRestriction("C_Order_ID", MQuery.EQUAL, C_Order_ID);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("C_Order", fIsSOTrx.isSelected());
        AEnv.zoom(AD_WindowNo, query);
    }  //  zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any tracked filter field changed since the last query.
    /// </summary>
    protected override bool hasOutstandingChanges()
        => fAmtFrom.hasChanged()
           || fAmtTo.hasChanged()
           || (fBPartner_ID?.hasChanged() ?? false)
           || fDescription.hasChanged()
           || fDocumentNo.hasChanged()
           || fDateFrom.hasChanged()
           || fDateTo.hasChanged()
           || fIsDelivered.hasChanged()
           || fIsSOTrx.hasChanged()
           || fPOReference.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: copies the current value to the old value of every tracked field.
    /// </summary>
    protected override void setFieldOldValues()
    {
        fAmtFrom.set_oldValue();
        fAmtTo.set_oldValue();
        fBPartner_ID?.set_oldValue();
        fDescription.set_oldValue();
        fDocumentNo.set_oldValue();
        fDateFrom.set_oldValue();
        fDateTo.set_oldValue();
        fIsDelivered.set_oldValue();
        fIsSOTrx.set_oldValue();
        fPOReference.set_oldValue();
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
