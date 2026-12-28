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
/// Port of <c>org.adempiere.webui.panel.InfoPaymentPanel</c> (Java 578 lines): the payment info window. It filters
/// payments by ID/document number/business partner/bank account/transaction-date range/pay-amount range and the
/// OnlyReceipt / OnlyPayment checkboxes and shows the payment list (bank account, partner, date, document no, receipt
/// flag, currency, pay amount, converted amount, discount, write-off, allocated and document status).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c>; the port declares the webui
/// <see cref="org.adempiere.webui.@event.ValueChangeListener"/> (the base <see cref="InfoPanel.valueChange"/>).</item>
/// <item><c>Info_Column</c>/<c>ColumnInfo</c> → the ported <see cref="ColumnInfo"/>; <c>MPayment.isReceipt()</c> →
/// <see cref="MPayment.IsReceipt"/> == "Y".</item>
/// <item>Java's <c>cb.getName() == "OnlyReceipt"</c> string identity comparison is reproduced with
/// <c>==</c> when the name literal was interned, but <see cref="string.Equals(string?, string?)"/> is used to be safe
/// (same result for the checkbox names).</item>
/// </list>
/// </remarks>
public class InfoPaymentPanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -7346527589727807179L;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>fDocumentNo</c>.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java <c>fAmtTo</c>.</summary>
    public Component.NumberBox fAmtTo { get; set; } = new(false);

    /// <summary>Java <c>fAmtFrom</c>.</summary>
    public Component.NumberBox fAmtFrom { get; set; } = new(false);

    /// <summary>Java <c>fBPartner_ID</c> (WEditor; the concrete ported WSearchEditor).</summary>
    public WSearchEditor? fBPartner_ID { get; set; }

    /// <summary>Java <c>fBankAccount_ID</c> (WEditor; the concrete ported WSearchEditor).</summary>
    public WSearchEditor? fBankAccount_ID { get; set; }

    /// <summary>Java <c>fDateTo</c>.</summary>
    public Component.Datebox fDateTo { get; set; } = new();

    /// <summary>Java <c>fDateFrom</c>.</summary>
    public Component.Datebox fDateFrom { get; set; } = new();

    /// <summary>Java <c>fCheckReceipt</c> (OnlyReceipt checkbox).</summary>
    public Component.Checkbox fCheckReceipt { get; set; } = new();

    /// <summary>Java <c>fCheckPayment</c> (OnlyPayment checkbox).</summary>
    public Component.Checkbox fCheckPayment { get; set; } = new();

    /// <summary>Java <c>lDocumentNo</c>.</summary>
    private Component.Label lDocumentNo = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Java <c>lDateFrom</c>.</summary>
    private Component.Label lDateFrom = new(Msg.Translate(Env.GetCtx(), "DateTrx"));

    /// <summary>Java <c>lDateTo</c>.</summary>
    private Component.Label lDateTo = new("-");

    /// <summary>Java <c>lAmtFrom</c>.</summary>
    private Component.Label lAmtFrom = new(Msg.Translate(Env.GetCtx(), "PayAmt"));

    /// <summary>Java <c>lAmtTo</c>.</summary>
    private Component.Label lAmtTo = new("-");

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = " C_Payment_v p";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = " p.DateTrx desc, p.DocumentNo";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
        new(" ", "p.C_Payment_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"),
            "(SELECT b.Name || ' ' || ba.AccountNo FROM C_Bank b, C_BankAccount ba WHERE b.C_Bank_ID=ba.C_Bank_ID AND ba.C_BankAccount_ID=p.C_BankAccount_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=p.C_BPartner_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DateTrx"), "p.DateTrx", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "p.DocumentNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "IsReceipt"), "p.IsReceipt", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=p.C_Currency_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "PayAmt"), "p.PayAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            "currencyBase(p.PayAmt,p.C_Currency_ID,p.DateTrx, p.AD_Client_ID,p.AD_Org_ID)", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "DiscountAmt"), "p.DiscountAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "WriteOffAmt"), "p.WriteOffAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "IsAllocated"), "p.IsAllocated", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "DocStatus"), "docstatus", typeof(string)),
    ];

    /// <summary>Java compatibility constructor (Java <c>InfoPaymentPanel(int WindowNo, int record_id, String value,
    /// boolean multiSelection, String whereClause)</c>).</summary>
    protected internal InfoPaymentPanel(int windowNo, int recordId, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showPayment"/>.</summary>
    public InfoPaymentPanel(int windowNo, int recordId, string? value)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoPaymentPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    protected internal InfoPaymentPanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "p", "C_Payment_ID", multiSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        log.Info("InfoPayment");
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoPayment"));
        //
        var where = new System.Text.StringBuilder("p.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(Util.Replace(whereClause, "C_Payment.", "p."));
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
    }  //  InfoPaymentPanel

    /// <summary>Java <c>statInit()</c>: the criteria textbox/date/number boxes, checkboxes, search editors and the
    /// three criteria rows.</summary>
    private void statInit()
    {
        fDocumentNo = new Component.Textbox();
        fDocumentNo.setWidth("100%");
        fDocumentNo.addEventListener("onChange", this);
        fDocumentNo.setAttribute("zk_component_ID", "Lookup_Criteria_fDocumentNo");
        fDocumentNo.addEventListener("onChange", this);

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
        fCheckReceipt = new Component.Checkbox();
        fCheckReceipt.setLabel(Msg.Translate(Env.GetCtx(), "OnlyReceipt"));
        fCheckReceipt.setName("OnlyReceipt");
        fCheckReceipt.addEventListener("onCheck", this);
        fCheckReceipt.setAttribute("zk_component_ID", "Lookup_Criteria_CheckReceipt");
        //
        fCheckPayment = new Component.Checkbox();
        fCheckPayment.setLabel(Msg.Translate(Env.GetCtx(), "OnlyPayment"));
        fCheckPayment.setName("OnlyPayment");
        fCheckPayment.addEventListener("onCheck", this);
        fCheckPayment.setAttribute("zk_component_ID", "Lookup_Criteria_CheckPayment");
        //
        fBPartner_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "", false, false, true);
        fBPartner_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fBPartner_ID.addValueChangeListener(this);

        fBankAccount_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_C_BankAccount_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"), "", false, false, true);
        fBankAccount_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BankAccount_ID");
        fBankAccount_ID.addValueChangeListener(this);

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(lDocumentNo.rightAlign());
        row.appendChild(fDocumentNo);
        if (fBPartner_ID?.getLabel() is { } bpartnerLabel)
        {
            row.appendChild(bpartnerLabel.rightAlign());
        }

        if (fBPartner_ID?.getComponent() is not null)
        {
            row.appendChild(fBPartner_ID.getComponent());
        }

        row.appendChild(fCheckReceipt);

        row = new Component.Row();
        rows.appendChild(row);
        if (fBankAccount_ID?.getLabel() is { } bankLabel)
        {
            row.appendChild(bankLabel.rightAlign());
        }

        if (fBankAccount_ID?.getComponent() is not null)
        {
            row.appendChild(fBankAccount_ID.getComponent());
        }

        row.appendChild(lDateFrom.rightAlign());
        var hbox = new Component.Hbox();
        hbox.appendChild(fDateFrom);
        hbox.appendChild(lDateTo);
        hbox.appendChild(fDateTo);
        row.appendChild(hbox);
        row.appendChild(fCheckPayment);

        row = new Component.Row();
        row.setSpans("3, 1");
        rows.appendChild(row);
        row.appendChild(lAmtFrom.rightAlign());
        hbox = new Component.Hbox();
        hbox.appendChild(fAmtFrom);
        hbox.appendChild(lAmtTo);
        hbox.appendChild(fAmtTo);
        row.appendChild(hbox);

        p_criteriaGrid.appendChild(rows);
        setSizes();
    }

    /// <inheritdoc />
    public override void initInfo() => initInfo(0, "");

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
            var trxName = Trx.CreateTrxName();
            var p = new MPayment(Env.GetCtx(), recordId, trxName);
            fCheckReceipt.setSelected(p.IsReceipt == "Y");
            fCheckPayment.setSelected(p.IsReceipt != "Y");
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

            //  The value passed in from the field.
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.setValue(value);
            }
            else
            {
                //  C_Payment_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Payment_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var paymentId) && paymentId > 0)
                {
                    fieldID = paymentId;
                    var trxName = Trx.CreateTrxName();
                    //  Java uses record_id here (which is 0 in this branch) - reproduced verbatim.
                    var p = new MPayment(Env.GetCtx(), recordId, trxName);
                    fCheckReceipt.setSelected(p.IsReceipt == "Y");
                    fCheckPayment.setSelected(p.IsReceipt != "Y");
                    Trx.Get(trxName, false)?.Close();
                }

                //  C_BankAccount_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BankAccount_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var bankAccountId) && bankAccountId > 0)
                {
                    fBankAccount_ID?.setValue(bankAccountId);
                }
            }
        }
    }  //  initInfo

    /// <summary>Java <c>onEvent(Event e)</c>: the OnlyReceipt / OnlyPayment checkboxes are made exclusive, then the
    /// event goes to the base panel.</summary>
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
                //  Make the checkboxes exclusive.
                if (string.Equals(cb.getName(), "OnlyReceipt", StringComparison.Ordinal))
                {
                    if (fCheckReceipt.isSelected())
                    {
                        fCheckPayment.setSelected(false);
                    }
                }

                if (string.Equals(cb.getName(), "OnlyPayment", StringComparison.Ordinal))
                {
                    if (fCheckPayment.isSelected())
                    {
                        fCheckReceipt.setSelected(false);
                    }
                }
            }
        }

        //
        base.onEvent(eventArg);
    }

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
            sql.Append(" AND p.C_Payment_ID = ?");
        }

        //
        if (isValidSQLText(fDocumentNo))
        {
            sql.Append(" AND UPPER(p.DocumentNo) LIKE ?");
        }

        //
        if (fBPartner_ID?.getValue() is not null)
        {
            sql.Append(" AND p.C_BPartner_ID=?");
        }

        //
        if (fBankAccount_ID?.getValue() is not null)
        {
            sql.Append(" AND p.C_BankAccount_ID=?");
        }

        //
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            log.Fine("Date From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') BETWEEN ? AND ?");
            }
        }

        //
        if (fAmtFrom.getValue() is not null || fAmtTo.getValue() is not null)
        {
            var from = fAmtFrom.getValue();
            var to = fAmtTo.getValue();
            if (from is null && to is not null)
            {
                sql.Append(" AND p.PayAmt <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND p.PayAmt >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND p.PayAmt BETWEEN ? AND ?");
            }
        }

        if (fCheckReceipt.isSelected() && fCheckPayment.isSelected())
        {
            log.Severe("Both Only Receipt and Only Payment selected at the same time.");
        }

        //  Static SQL.
        if (fCheckReceipt.isSelected())
        {
            sql.Append(" AND ");
            sql.Append("p.IsReceipt='Y'");
        }

        if (fCheckPayment.isSelected())
        {
            sql.Append(" AND ");
            sql.Append("p.IsReceipt='N'");
        }

        log.Fine(sql.ToString());
        return sql.ToString();
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds ID / DocumentNo / BPartner
    /// / BankAccount / date range / amount range through <see cref="SqlParameterBinder"/>.</summary>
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
        if (isValidSQLText(fDocumentNo))
        {
            values.Add(getSQLText(fDocumentNo));
        }

        //
        if (fBPartner_ID?.getValue() is not null)
        {
            var id = fBPartner_ID.getValue();
            values.Add(id);
            log.Fine("BPartner=" + id);
        }

        //
        if (fBankAccount_ID?.getValue() is not null)
        {
            var id = fBankAccount_ID.getValue();
            values.Add(id);
            log.Fine("BankAccount=" + id);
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

        var command = statement.Command;
        command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
    }  //  setParameters

    /// <summary>Java <c>zoom()</c>: zooms to the C_Payment window of the selected payment (receipt/PO window per the
    /// OnlyReceipt checkbox).</summary>
    public override void zoom()
    {
        log.Info("InfoPayment.zoom");
        var C_Payment_ID = getSelectedRowKey();
        if (C_Payment_ID is null)
        {
            return;
        }

        var query = new MQuery("C_Payment");
        query.AddRestriction("C_Payment_ID", MQuery.EQUAL, C_Payment_ID);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("C_Payment", fCheckReceipt.isSelected());
        AEnv.zoom(AD_WindowNo, query);
    }  //  zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any tracked filter field changed since the last query.
    /// </summary>
    protected override bool hasOutstandingChanges()
        => fDocumentNo.hasChanged()
           || (fBankAccount_ID?.hasChanged() ?? false)
           || fCheckPayment.hasChanged()
           || fCheckReceipt.hasChanged()
           || (fBPartner_ID?.hasChanged() ?? false)
           || fAmtFrom.hasChanged()
           || fAmtTo.hasChanged()
           || fDateFrom.hasChanged()
           || fDateTo.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: copies the current value to the old value of every tracked field.
    /// </summary>
    protected override void setFieldOldValues()
    {
        fAmtFrom.set_oldValue();
        fAmtTo.set_oldValue();
        fDocumentNo.set_oldValue();
        fBankAccount_ID?.set_oldValue();
        fCheckPayment.set_oldValue();
        fCheckReceipt.set_oldValue();
        fBPartner_ID?.set_oldValue();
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
