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
/// Port of <c>org.adempiere.webui.panel.InfoInvoicePanel</c> (Java 628 lines): the invoice info window. It filters
/// invoices by ID/document number/description/business partner/order/date range/grand-total range/IsPaid/IsSOTrx, shows
/// the invoice list (partner, date, currency, totals, converted amount, open amount, payment term, paid/SO flags,
/// description, PO reference, document status) and, for the selected invoice, the payment-schedule rows in the
/// collapsible south region.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c>; the port declares the webui
/// <see cref="org.adempiere.webui.@event.ValueChangeListener"/>, whose <c>valueChange(ValueChangeEvent)</c> is the base
/// <see cref="InfoPanel.valueChange"/> (it turns a search/attribute editor change into an "onChange" event).</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <see cref="SqlStatement"/> + <see cref="DbDataReader"/>;
/// the positional parameters are bound via <see cref="SqlParameterBinder.Bind"/> on the statement command.</item>
/// <item><c>Timestamp</c>/<c>BigDecimal</c>/<c>Boolean</c> → <see cref="DateTime"/>?/<see cref="decimal"/>?/<see
/// cref="bool"/>; <c>Datebox.getValue()</c> returns <see cref="object"/>? and is converted by <see cref="AsDate"/>.</item>
/// <item><c>MInvoice.isPaid()</c>/<c>isSOTrx()</c> → <see cref="MInvoice.IsPaid"/> == "Y" and
/// <see cref="MInvoice.IsSOTrx"/> == "Y" (the generated properties).</item>
/// <item>ZK's <c>Row.setSpans</c>, <c>Hbox</c>, <c>Label.rightAlign()</c>, <c>Datebox.setFormat</c>,
/// <c>NumberBox.getDecimalbox()</c> (ported <see cref="Component.Decimalbox"/>) are the ported component members.</item>
/// </list>
/// </remarks>
public class InfoInvoicePanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 5632526399922930978L;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>lblDocumentNo</c>.</summary>
    private Component.Label lblDocumentNo = new();

    /// <summary>Java <c>lblDescription</c>.</summary>
    private Component.Label lblDescription = new();

    /// <summary>Java <c>lblDateInvoiced</c>.</summary>
    private Component.Label lblDateInvoiced = new();

    /// <summary>Java <c>lblGrandTotal</c>.</summary>
    private Component.Label lblGrandTotal = new();

    /// <summary>Java <c>fDocumentNo</c>.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java <c>fDescription</c>.</summary>
    public Component.Textbox fDescription { get; set; } = new();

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

    /// <summary>Java <c>fOrder_ID</c> (search editor).</summary>
    public WSearchEditor? fOrder_ID { get; set; }

    /// <summary>Java <c>fIsSOTrx</c> (checkbox).</summary>
    public Component.Checkbox fIsSOTrx { get; set; } = new();

    /// <summary>Java <c>fIsPaid</c> (checkbox).</summary>
    public Component.Checkbox fIsPaid { get; set; } = new();

    /// <summary>Java <c>scheduleTbl</c> (the payment schedule table).</summary>
    public Component.WListbox scheduleTbl { get; set; } = new();

    /// <summary>Java <c>m_sqlSchedule</c>.</summary>
    private string? m_sqlSchedule;

    /// <summary>Java <c>m_C_Invoice_ID</c>.</summary>
    private int m_C_Invoice_ID;

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = " C_Invoice i";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = " i.DateInvoiced desc, i.DocumentNo";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
        new(" ", "i.C_Invoice_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=i.C_BPartner_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DateInvoiced"), "i.DateInvoiced", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "i.DocumentNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=i.C_Currency_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "GrandTotal"), "i.GrandTotal", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            "currencyBase(i.GrandTotal, i.C_Currency_ID, i.DateAcct, i.AD_Client_ID, i.AD_Org_ID)", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "OpenAmt"), "invoiceOpen(C_Invoice_ID,0)", typeof(decimal), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "C_PaymentTerm_ID"),
            "(SELECT pt.Name FROM C_PaymentTerm pt WHERE pt.C_PaymentTerm_ID = i.C_PaymentTerm_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "IsPaid"), "i.IsPaid", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "IsSOTrx"), "i.IsSOTrx", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "i.Description", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "POReference"), "i.POReference", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DocStatus"), "i.docstatus", typeof(string)),
    ];

    /// <summary>Payment schedule from clause (Java <c>s_subFrom</c>).</summary>
    private const string s_subFrom = " C_Invoice_v i";

    /// <summary>Payment schedule where clause (Java <c>s_subWhere</c>).</summary>
    private const string s_subWhere = "i.C_Invoice_ID = ?";

    /// <summary>Array of column info of the payment schedule (Java <c>s_subLayout</c>).</summary>
    private static readonly ColumnInfo[] s_subLayout =
    [
        new(" ", "i.C_InvoicePaySchedule_ID", typeof(IDColumn)),
        new(Msg.GetMsg(Env.GetCtx(), "Payment #"), "(SELECT ((SELECT COUNT(C_Invoice_ID) AS payno"
            + " FROM C_Invoice_V"
            + " WHERE C_Invoice_ID = civ.C_Invoice_ID"
            + " AND duedate <= civ.duedate"
            + " GROUP BY C_Invoice_ID) || ' / ' ||"
            + " (SELECT COUNT(C_Invoice_ID) as numpmts"
            + " FROM C_Invoice_V"
            + " WHERE C_Invoice_ID = civ.C_Invoice_ID"
            + " GROUP BY C_Invoice_ID)) as numpaymts"
            + " FROM C_Invoice_v civ WHERE i.C_Invoice_ID=civ.C_Invoice_ID"
            + " AND (i.C_InvoicePaySchedule_ID IS NULL"
            + " OR i.C_InvoicePaySchedule_ID = civ.C_InvoicePaySchedule_ID))", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DueDate"), "i.DueDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=i.C_Currency_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "GrandTotal"), "i.GrandTotal", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            "currencyBase(i.GrandTotal, i.C_Currency_ID, i.DateAcct, i.AD_Client_ID, i.AD_Org_ID)", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "OpenAmt"), "invoiceOpen(C_Invoice_ID,C_InvoicePaySchedule_ID)",
            typeof(decimal), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "IsPaid"),
            "CASE WHEN invoiceOpen(C_Invoice_ID,C_InvoicePaySchedule_ID) <= 0 THEN 'Y' ELSE 'N' END", typeof(bool)),
    ];

    /// <summary>Java compatibility constructor (Java <c>InfoInvoicePanel(int WindowNo, int record_id, String value,
    /// boolean multiSelection, String whereClause)</c>).</summary>
    protected internal InfoInvoicePanel(int windowNo, int recordId, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showInvoice"/>.</summary>
    public InfoInvoicePanel(int windowNo, int recordId, string? value)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoInvoicePanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    protected internal InfoInvoicePanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "i", "C_Invoice_ID", multiSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoInvoice"));
        //
        var where = new System.Text.StringBuilder("i.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(Util.Replace(whereClause, "C_Invoice.", "i."));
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

        //
        p_loadedOK = true;
    }

    /// <summary>Java <c>initComponents()</c>: the criteria labels, textboxes, date/number boxes, checkboxes and search
    /// editors with their listeners/attributes/formats.</summary>
    private void initComponents()
    {
        lblDocumentNo = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "DocumentNo")));
        lblDescription = new Component.Label(Msg.Translate(Env.GetCtx(), "Description"));
        lblDateInvoiced = new Component.Label(Msg.Translate(Env.GetCtx(), "DateInvoiced"));
        lblGrandTotal = new Component.Label(Msg.Translate(Env.GetCtx(), "GrandTotal"));
        //
        fDocumentNo = new Component.Textbox();
        fDocumentNo.addEventListener("onChange", this);
        fDocumentNo.setAttribute("zk_component_ID", "Lookup_Criteria_DocumentNo");
        fDescription = new Component.Textbox();
        fDescription.addEventListener("onChange", this);
        fDescription.setAttribute("zk_component_ID", "Lookup_Criteria_Description");
        //  Format the dates and number boxes.
        fDateFrom = new Component.Datebox();
        fDateTo = new Component.Datebox();
        fDateFrom.setWidth("97px");
        fDateTo.setWidth("97px");
        //
        fDateFrom.setAttribute("zk_component_ID", "Lookup_Criteria_DateFrom");
        fDateFrom.addEventListener("onChange", this);
        fDateTo.setAttribute("zk_component_ID", "Lookup_Criteria_DateTo");
        fDateTo.addEventListener("onChange", this);
        //
        var dateFormat = DisplayType.GetDateFormat(DisplayType.Date, AEnv.getLanguage(Env.GetCtx()));
        fDateFrom.setFormat(dateFormat.ToPattern());
        fDateTo.setFormat(dateFormat.ToPattern());
        //
        var format = DisplayType.GetNumberFormat(DisplayType.Amount, AEnv.getLanguage(Env.GetCtx()));
        fAmtFrom = new Component.NumberBox(false);
        if (fAmtFrom.getDecimalbox() is Component.Decimalbox amountFromBox)
        {
            amountFromBox.setWidth("90px");
            amountFromBox.setFormat(format.Pattern);
            amountFromBox.setStyle("text-align:right; " + amountFromBox.getStyle());
        }

        fAmtFrom.setAttribute("zk_component_ID", "Lookup_Criteria_AmtFrom");
        fAmtFrom.addEventListener("onChange", this);
        fAmtTo = new Component.NumberBox(false);
        if (fAmtTo.getDecimalbox() is Component.Decimalbox amountToBox)
        {
            amountToBox.setWidth("90px");
            amountToBox.setFormat(format.Pattern);
            amountToBox.setStyle("text-align:right; " + amountToBox.getStyle());
        }

        fAmtTo.setAttribute("zk_component_ID", "Lookup_Criteria_AmtTo");
        fAmtTo.addEventListener("onChange", this);
        //
        fIsPaid = new Component.Checkbox();
        fIsPaid.setLabel(Msg.Translate(Env.GetCtx(), "IsPaid"));
        fIsPaid.setAttribute("zk_component_ID", "Lookup_Criteria_IsPaid");
        fIsPaid.addActionListener(this);
        //
        fIsSOTrx = new Component.Checkbox();
        fIsSOTrx.setLabel(Msg.Translate(Env.GetCtx(), "IsSOTrx"));
        fIsSOTrx.setAttribute("zk_component_ID", "Lookup_Criteria_IsSoTrx");
        fIsSOTrx.addActionListener(this);
        //
        fBPartner_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInvoice.Table_Name, MInvoice.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "", false, false, true);
        fBPartner_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fBPartner_ID.addValueChangeListener(this);
        //
        fOrder_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInvoice.Table_Name, MInvoice.COLUMNNAME_C_Order_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_Order_ID"), "", false, false, true);
        fOrder_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_Order_ID");
        fOrder_ID.addValueChangeListener(this);
    }

    /// <summary>Java <c>statInit()</c>: builds the criteria rows and the payment-schedule table in the collapsible south
    /// region.</summary>
    private void statInit()
    {
        initComponents();

        fDocumentNo.setWidth("100%");
        fDescription.setWidth("100%");
        fDateFrom.setWidth("165px");
        fDateTo.setWidth("165px");
        if (fAmtFrom.getDecimalbox() is Component.Decimalbox amountFromBox)
        {
            amountFromBox.setWidth("155px");
        }

        if (fAmtTo.getDecimalbox() is Component.Decimalbox amountToBox)
        {
            amountToBox.setWidth("155px");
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
        row.appendChild(fIsPaid);

        row = new Component.Row();
        row.setSpans("1, 1, 1, 3");
        rows.appendChild(row);
        row.appendChild(lblDescription.rightAlign());
        row.appendChild(fDescription);
        row.appendChild(lblDateInvoiced.rightAlign());
        var hbox = new Component.Hbox();
        hbox.appendChild(fDateFrom);
        hbox.appendChild(new Component.Label("-"));
        hbox.appendChild(fDateTo);
        row.appendChild(hbox);

        row = new Component.Row();
        row.setSpans("1, 1, 1, 3");
        rows.appendChild(row);
        if (fOrder_ID?.getLabel() is { } orderLabel)
        {
            row.appendChild(orderLabel.rightAlign());
        }

        if (fOrder_ID?.getComponent() is not null)
        {
            row.appendChild(fOrder_ID.getComponent());
        }

        row.appendChild(lblGrandTotal.rightAlign());
        hbox = new Component.Hbox();
        hbox.appendChild(fAmtFrom);
        hbox.appendChild(new Component.Label("-"));
        hbox.appendChild(fAmtTo);
        row.appendChild(hbox);

        p_criteriaGrid.appendChild(rows);

        scheduleTbl = new Component.WListbox();
        m_sqlSchedule = scheduleTbl.prepareTable(s_subLayout, s_subFrom, s_subWhere, false, "i");
        scheduleTbl.setMultiSelection(false);
        scheduleTbl.autoSize();
        scheduleTbl.setAttribute("zk_component_ID", "Lookup_Data_Schedule");
        scheduleTbl.setShowTotals(true);

        p_centerSouth.appendChild(scheduleTbl);
        p_centerSouth.setTitle(Msg.Translate(Env.GetCtx(), "C_InvoicePaySchedule_ID"));
        p_centerSouth.setTooltiptext(Msg.Translate(Env.GetCtx(), "C_InvoicePaySchedule_ID"));

        setSizes();
    }

    /// <inheritdoc />
    public override void initInfo() => initInfo(0, "");

    /// <summary>Java <c>initInfo(int record_id, String value)</c>: with a record id selects the invoice's IsPaid/IsSOTrx
    /// flags; otherwise takes the business partner, order, IsSOTrx and document number from the context / value (or the
    /// invoice id from the context).</summary>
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

            //  Have to set isPaid and isSOTrx to match or the query will return no results.
            var trxName = Trx.CreateTrxName();
            var mi = new MInvoice(Env.GetCtx(), recordId, trxName);
            fIsPaid.setSelected(mi.IsPaid == "Y");
            fIsSOTrx.setSelected(mi.IsSOTrx == "Y");
            Trx.Get(trxName, false)?.Close();
        }
        else  //  Try to find other criteria in the context.
        {
            //  C_BPartner_ID.
            var id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", true);
            if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var bpartnerId) && bpartnerId > 0)
            {
                fBPartner_ID?.setValue(bpartnerId);
            }

            //  C_Order_ID.
            id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Order_ID", true);
            if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var orderId) && orderId > 0)
            {
                fOrder_ID?.setValue(orderId);
            }

            //  IsSOTrx - Window context.
            id = Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx", true);
            if (id == "Y" || id == "N")
            {
                fIsSOTrx.setSelected(id == "Y");
            }

            //  The value passed in from the field.
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.setValue(value);
            }
            else
            {
                //  C_Invoice_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Invoice_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var invoiceId) && invoiceId > 0)
                {
                    fieldID = invoiceId;

                    //  Have to set isPaid and isSOTrx to match or the query will return no results.
                    var trxName = Trx.CreateTrxName();
                    //  Java uses record_id here (which is 0 in this branch) - reproduced verbatim.
                    var mi = new MInvoice(Env.GetCtx(), recordId, trxName);
                    fIsPaid.setSelected(mi.IsPaid == "Y");
                    fIsSOTrx.setSelected(mi.IsSOTrx == "Y");
                    Trx.Get(trxName, false)?.Close();
                }
            }
        }
    }  //  initInfo

    /// <summary>Java <c>getSQLWhere()</c>: the C_Invoice filter clauses (ID / DocumentNo / Description / BPartner / Order
    /// / DateInvoiced from-to / GrandTotal from-to / IsPaid / IsSOTrx), each with its parameter placeholder.</summary>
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
            sql.Append(" AND i.C_Invoice_ID = ?");
        }

        //
        if (isValidSQLText(fDocumentNo))
        {
            sql.Append(" AND UPPER(i.DocumentNo) LIKE ?");
        }

        //
        if (isValidSQLText(fDescription))
        {
            sql.Append(" AND UPPER(i.Description) LIKE ?");
        }

        //
        if (fBPartner_ID?.getValue() is not null)
        {
            sql.Append(" AND i.C_BPartner_ID=?");
        }

        //
        if (fOrder_ID?.getValue() is not null)
        {
            sql.Append(" AND i.C_Order_ID=?");
        }

        //  Date range.
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            if (from is null && to is not null)
            {
                sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') BETWEEN ? AND ?");
            }
        }

        //  Amount range.
        if (fAmtFrom.getValue() is not null || fAmtTo.getValue() is not null)
        {
            var from = fAmtFrom.getValue();
            var to = fAmtTo.getValue();
            if (from is null && to is not null)
            {
                sql.Append(" AND i.GrandTotal <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND i.GrandTotal >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND i.GrandTotal BETWEEN ? AND ?");
            }
        }

        //
        sql.Append(" AND i.IsPaid=? AND i.IsSOTrx=?");
        return sql.ToString();
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds ID / texts / partner /
    /// order / date range / amount range / IsPaid / IsSOTrx through the ported <see cref="SqlParameterBinder"/>.
    /// </summary>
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

        //
        if (fBPartner_ID?.getValue() is not null)
        {
            var bp = fBPartner_ID.getValue();
            values.Add(bp);
            log.Fine("BPartner=" + bp);
        }

        //
        if (fOrder_ID?.getValue() is not null)
        {
            var order = fOrder_ID.getValue();
            values.Add(order);
            log.Fine("Order=" + order);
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

        values.Add(fIsPaid.isSelected() ? "Y" : "N");
        values.Add(fIsSOTrx.isSelected() ? "Y" : "N");

        var command = statement.Command;
        command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
    }  //  setParameters

    /// <summary>Java <c>recordSelected(int key)</c>: refreshes the payment schedule when the selected invoice changed and
    /// opens the south region when rows are selected.</summary>
    protected override void recordSelected(int key)
    {
        //  Found and selected the same record or selected the first record.
        if (m_C_Invoice_ID != key)
        {
            refresh();
        }

        p_centerSouth.setOpen(p_table.getSelectedIndices().Length > 0);
    }

    /// <summary>Java <c>noRecordSelected()</c>: nothing selected - clears the invoice id and closes the south region.
    /// </summary>
    protected override void noRecordSelected()
    {
        //  Nothing was selected, or the query is empty - close the panel.
        m_C_Invoice_ID = 0;
        if (p_centerLayout.getSouth() is Component.South south)
        {
            south.setOpen(false);
        }
    }

    /// <summary>Java <c>refresh()</c>: for a new lead row key, loads the payment-schedule rows of the invoice into
    /// <see cref="scheduleTbl"/> using the prepared schedule SQL.</summary>
    protected override void refresh()
    {
        var leadRowKey = p_table.getLeadRowKey();

        if (m_C_Invoice_ID != leadRowKey)
        {
            m_C_Invoice_ID = leadRowKey;

            //  Payment schedule table.
            var sql = m_sqlSchedule ?? string.Empty;
            log.Finest(sql);
            try
            {
                var values = new object?[] { m_C_Invoice_ID };
                using var pstmt = DB.PrepareStatement(sql, values);
                using var rs = pstmt.ExecuteReader();
                scheduleTbl.loadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Warning, sql, e);
            }
        }
    }  //  refresh

    /// <summary>Java <c>zoom()</c>: zooms to the C_Invoice window of the selected invoice (SO/PO window per IsSOTrx).
    /// </summary>
    public override void zoom()
    {
        log.Info("InfoInvoice.zoom");
        var C_Invoice_ID = getSelectedRowKey();
        if (C_Invoice_ID is null)
        {
            return;
        }

        var query = new MQuery("C_Invoice");
        query.AddRestriction("C_Invoice_ID", MQuery.EQUAL, C_Invoice_ID);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("C_Invoice", fIsSOTrx.isSelected());
        AEnv.zoom(AD_WindowNo, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <inheritdoc />
    public override void saveSelectionDetail()
    {
        //  Publish for Callout to read.
        var ID = getSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_Invoice_ID",
            ID is null ? "0" : ID.Value.ToString());
        //
        var C_InvoicePaySchedule_ID = scheduleTbl.getSelectedRowKey();
        if (C_InvoicePaySchedule_ID is null || C_InvoicePaySchedule_ID.Value <= 0)  //  Not selected.
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID", "0");
        }
        else
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID",
                C_InvoicePaySchedule_ID.Value.ToString());
        }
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
