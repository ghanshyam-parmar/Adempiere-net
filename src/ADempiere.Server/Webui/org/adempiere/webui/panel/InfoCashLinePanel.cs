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
/// Port of <c>org.adempiere.webui.panel.InfoCashLinePanel</c> (Java 687 lines): the cash-line info window. It filters
/// cash lines by ID / cash journal / cash book / bank account / charge / invoice-or-payment / statement-date range /
/// amount range (absolute per the ABS checkbox, equality when from == to) and shows the cash-line list (cash book,
/// cash, statement date, line, amount, invoice, payment, bank account, charge, discount, write-off, description).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c> and <c>EventListener</c>; the port
/// declares the webui <see cref="org.adempiere.webui.@event.ValueChangeListener"/> (the base
/// <see cref="InfoPanel.valueChange"/>).</item>
/// <item><c>DB.TO_CHAR(column, displayType, language)</c> in the invoice/payment column SQL is the ported
/// <see cref="DB.To_Char"/> result concatenated at layout-build time, as in Java.</item>
/// <item><c>Info_Column</c>/<c>ColumnInfo</c> → the ported <see cref="ColumnInfo"/>; the <c>WTableDirEditor</c>
/// component listeners/attributes/width go through its ported <see cref="Component.Combobox"/> component
/// (<c>getComponent()</c>).</item>
/// </list>
/// </remarks>
public class InfoCashLinePanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 3042929765363185887L;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>fAmtTo</c>.</summary>
    public Component.NumberBox fAmtTo { get; set; } = new(false);

    /// <summary>Java <c>fAmtFrom</c>.</summary>
    public Component.NumberBox fAmtFrom { get; set; } = new(false);

    /// <summary>Java <c>fCash_ID</c> (search editor).</summary>
    public WSearchEditor? fCash_ID { get; set; }

    /// <summary>Java <c>fCashBook_ID</c> (table-direct editor).</summary>
    public WTableDirEditor? fCashBook_ID { get; set; }

    /// <summary>Java <c>fInvoice_ID</c> (search editor).</summary>
    public WSearchEditor? fInvoice_ID { get; set; }

    /// <summary>Java <c>fPayment_ID</c> (search editor).</summary>
    public WSearchEditor? fPayment_ID { get; set; }

    /// <summary>Java <c>fCharge_ID</c> (table-direct editor).</summary>
    public WTableDirEditor? fCharge_ID { get; set; }

    /// <summary>Java <c>fBankAccount_ID</c> (table-direct editor).</summary>
    public WTableDirEditor? fBankAccount_ID { get; set; }

    /// <summary>Java <c>fDateFrom</c>.</summary>
    public Component.Datebox fDateFrom { get; set; } = new();

    /// <summary>Java <c>fDateTo</c>.</summary>
    public Component.Datebox fDateTo { get; set; } = new();

    /// <summary>Java <c>cbAbsolute</c> (checkbox: ABS(Amount)).</summary>
    public Component.Checkbox cbAbsolute { get; set; } = new();

    /// <summary>Java <c>lDateFrom</c>.</summary>
    private Component.Label lDateFrom = new(Msg.Translate(Env.GetCtx(), "StatementDate"));

    /// <summary>Java <c>lDateTo</c>.</summary>
    private Component.Label lDateTo = new("-");

    /// <summary>Java <c>lAmtFrom</c>.</summary>
    private Component.Label lAmtFrom = new(Msg.Translate(Env.GetCtx(), "Amount"));

    /// <summary>Java <c>lAmtTo</c>.</summary>
    private Component.Label lAmtTo = new("-");

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = "C_CashLine cl INNER JOIN C_Cash c ON (cl.C_Cash_ID=c.C_Cash_ID)";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = "2,3,cl.Line";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
        new(" ", "cl.C_CashLine_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_CashBook_ID"),
            "(SELECT cb.Name FROM C_CashBook cb WHERE cb.C_CashBook_ID=c.C_CashBook_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Cash_ID"), "c.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "StatementDate"), "c.StatementDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "Line"), "cl.Line", typeof(int)),
        new(Msg.Translate(Env.GetCtx(), "Amount"), "cl.Amount", typeof(decimal), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "C_Invoice_ID"),
            "(SELECT i.DocumentNo||'_'||" + DB.To_Char("i.DateInvoiced", DisplayType.Date, Env.GetAD_Language(Env.GetCtx()))
            + "||'_'||" + DB.To_Char("i.GrandTotal", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx()))
            + " FROM C_Invoice i WHERE i.C_Invoice_ID=cl.C_Invoice_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Payment_ID"),
            "(SELECT p.DocumentNo||'_'||" + DB.To_Char("p.DateTrx", DisplayType.Date, Env.GetAD_Language(Env.GetCtx()))
            + "||'_'||" + DB.To_Char("p.PayAmt", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx()))
            + " FROM C_Payment p WHERE p.C_Payment_ID=cl.C_Payment_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"),
            "(SELECT b.Name||' '||ba.AccountNo FROM C_Bank b, C_BankAccount ba WHERE b.C_Bank_ID=ba.C_Bank_ID AND ba.C_BankAccount_ID=cl.C_BankAccount_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Charge_ID"),
            "(SELECT ca.Name FROM C_Charge ca WHERE ca.C_Charge_ID=cl.C_Charge_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DiscountAmt"), "cl.DiscountAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "WriteOffAmt"), "cl.WriteOffAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "cl.Description", typeof(string)),
    ];

    /// <summary>Java deprecated ctor (Java <c>InfoCashLinePanel(int WindowNo, String value, boolean multiSelection,
    /// String whereClause)</c>).</summary>
    protected internal InfoCashLinePanel(int windowNo, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, 0, value, multiSelection, false, whereClause)
    {
    }

    /// <summary>Java compatibility ctor (Java <c>InfoCashLinePanel(int WindowNo, int record_id, String value, boolean
    /// multiSelection, String whereClause)</c>).</summary>
    protected internal InfoCashLinePanel(int windowNo, int recordId, string? value, bool multiSelection,
        string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, false, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showCashLine"/>.</summary>
    public InfoCashLinePanel(int windowNo, int recordId, string? value)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoCashLinePanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    protected internal InfoCashLinePanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "cl", "C_CashLine_ID", multiSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        log.Info("InfoCashLine");
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoCashLine"));
        //
        var where = new System.Text.StringBuilder("cl.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(Util.Replace(whereClause, "C_CashLine.", "cl."));
        }

        setWhereClause(where.ToString());
        setTableLayout(s_Layout);
        setFromClause(s_From);
        setOrderClause(s_Order);
        //
        setShowTotals(true);
        //
        statInit();
        initInfo(recordId, value, false);

        //  Auto query - no value field.
        if (autoQuery() || recordId != 0)
        {
            prepareAndExecuteQuery();
        }
        //
        p_loadedOK = true;
    }  //  InfoCashLinePanel

    /// <summary>Java <c>statInit()</c>: the date/number boxes, the search/table-direct editors, the ABS checkbox and the
    /// four criteria rows.</summary>
    private void statInit()
    {
        //  Format the dates and number boxes.
        fDateFrom.setWidth("97px");
        fDateTo.setWidth("97px");
        if (fAmtFrom.getDecimalbox() is Component.Decimalbox fromBox)
        {
            fromBox.setWidth("90px");
        }

        if (fAmtTo.getDecimalbox() is Component.Decimalbox toBox)
        {
            toBox.setWidth("90px");
        }

        fDateFrom.setAttribute("zk_component_ID", "Lookup_Criteria_DateFrom");
        fDateFrom.addEventListener("onChange", this);
        fDateTo.setAttribute("zk_component_ID", "Lookup_Criteria_DateTo");
        fDateTo.addEventListener("onChange", this);
        fAmtFrom.setAttribute("zk_component_ID", "Lookup_Criteria_AmtFrom");
        fAmtFrom.addEventListener("onChange", this);
        fAmtTo.setAttribute("zk_component_ID", "Lookup_Criteria_AmtTo");
        fAmtTo.addEventListener("onChange", this);

        var dateFormat = DisplayType.GetDateFormat(DisplayType.Date, AEnv.getLanguage(Env.GetCtx()));
        fDateFrom.setFormat(dateFormat.ToPattern());
        fDateTo.setFormat(dateFormat.ToPattern());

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

        //  Create the main criteria fields.

        //  5241 - C_Cash.C_Cash_ID
        fCash_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, p_TabNo,
                MColumn.GetColumn_ID(MCash.Table_Name, MCash.COLUMNNAME_C_Cash_ID),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "C_Cash_ID"), "", false, false, true);
        fCash_ID.addValueChangeListener(this);
        fCash_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_Cash_ID");

        //  5249 - C_Cash.C_CashBook_ID
        fCashBook_ID = new WTableDirEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCash.Table_Name, MCash.COLUMNNAME_C_CashBook_ID),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "C_CashBook_ID"), "", false, false, true);
        fCashBook_ID.getComponent().addEventListener("onChange", this);
        //  fCashBook_ID.addValueChangeListener(this);
        fCashBook_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_CashBook_ID");
        //  Width is set in WTableDirEditor to 200px.  Make it more flexible.
        fCashBook_ID.getComponent().setWidth("100%");

        //  5354 - C_CashLine.C_Invoice_ID
        fInvoice_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_Invoice_ID),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_Invoice_ID"), "", false, false, true);
        fInvoice_ID.addValueChangeListener(this);
        fInvoice_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_Invoice_ID");

        //  5296 - C_CashLine.C_Charge_ID (the payment field)
        fPayment_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_Payment_ID),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "C_Payment_ID"), "", false, false, true);
        fPayment_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_Payment_ID");

        //  5295 - C_CashLine.C_BankAccount_ID
        fBankAccount_ID = new WTableDirEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_BankAccount_ID),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"), "", false, false, true);
        fBankAccount_ID.getComponent().addEventListener("onChange", this);
        //  fBankAccount_ID.addValueChangeListener(this);
        fBankAccount_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BankAccount_ID");
        //  Width is set in WTableDirEditor to 200px.  Make it more flexible.
        fBankAccount_ID.getComponent().setWidth("100%");

        //  5296 - C_CashLine.C_Charge_ID
        fCharge_ID = new WTableDirEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_Charge_ID),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "C_Charge_ID"), "", false, false, true);
        fCharge_ID.getComponent().addEventListener("onChange", this);
        fCharge_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_Charge_ID");
        //  Width is set in WTableDirEditor to 200px.  Make it more flexible.
        fCharge_ID.getComponent().setWidth("100%");

        cbAbsolute.setLabel(Msg.Translate(Env.GetCtx(), "AbsoluteAmt"));
        cbAbsolute.addEventListener("onCheck", this);
        cbAbsolute.setAttribute("zk_component_ID", "Lookup_Criteria_AbsoluteAmt");

        //  Setup the criteria.  The rest of the panel is managed by the info.java class.
        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        if (fCashBook_ID.getLabel() is { } cashBookLabel)
        {
            row.appendChild(cashBookLabel.rightAlign());
        }

        row.appendChild(fCashBook_ID.getComponent());
        if (fCash_ID.getLabel() is { } cashLabel)
        {
            row.appendChild(cashLabel.rightAlign());
        }

        row.appendChild(fCash_ID.getComponent());

        row = new Component.Row();
        rows.appendChild(row);
        if (fInvoice_ID.getLabel() is { } invoiceLabel)
        {
            row.appendChild(invoiceLabel.rightAlign());
        }

        row.appendChild(fInvoice_ID.getComponent());
        if (fPayment_ID.getLabel() is { } paymentLabel)
        {
            row.appendChild(paymentLabel.rightAlign());
        }

        row.appendChild(fPayment_ID.getComponent());

        row = new Component.Row();
        rows.appendChild(row);
        if (fBankAccount_ID.getLabel() is { } bankLabel)
        {
            row.appendChild(bankLabel.rightAlign());
        }

        row.appendChild(fBankAccount_ID.getComponent());
        row.appendChild(lDateFrom.rightAlign());
        var hbox = new Component.Hbox();
        hbox.appendChild(fDateFrom);
        hbox.appendChild(lDateTo);
        hbox.appendChild(fDateTo);
        row.appendChild(hbox);

        row = new Component.Row();
        rows.appendChild(row);
        if (fCharge_ID.getLabel() is { } chargeLabel)
        {
            row.appendChild(chargeLabel.rightAlign());
        }

        row.appendChild(fCharge_ID.getComponent());
        row.appendChild(lAmtFrom.rightAlign());
        hbox = new Component.Hbox();
        hbox.appendChild(fAmtFrom);
        hbox.appendChild(lAmtTo);
        hbox.appendChild(fAmtTo);
        hbox.appendChild(cbAbsolute);
        row.appendChild(hbox);

        p_criteriaGrid.appendChild(rows);
        setSizes();
    }

    /// <summary>Java <c>initInfo()</c>: resets the criteria (reset=true).</summary>
    public override void initInfo() => initInfo(0, "", true);

    /// <summary>Java <c>initInfo(int record_id, String value, boolean reset)</c>.</summary>
    private void initInfo(int recordId, string? value, bool reset)
    {
        if (recordId != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + recordId + " - " + value);
        }

        //  In case of reset, clear all parameters to ensure we are at a known starting point.
        if (reset)
        {
            clearParameters();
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
                //  Have nothing to do with a value.
            }
            else
            {
                //  Try to find other criteria in the context.
                //  C_CashLine_ID - only if visible.
                var id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_CashLine_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var cashLineId) && cashLineId > 0)
                {
                    fieldID = cashLineId;
                }

                //  C_Cash_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Cash_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var cashId) && cashId > 0)
                {
                    fCash_ID?.setValue(cashId);
                }

                //  C_Invoice_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Invoice_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var invoiceId) && invoiceId > 0)
                {
                    fInvoice_ID?.setValue(invoiceId);
                }

                //  C_Payment_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Payment_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var paymentId) && paymentId > 0)
                {
                    fPayment_ID?.setValue(paymentId);
                }

                //  C_Cashbook_ID - general - as a default.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, "C_CashBook_ID");
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var cashBookId) && cashBookId > 0)
                {
                    fCashBook_ID?.setValue(cashBookId);
                }

                //  C_BankAccount_ID - window only.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BankAccount_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var bankAccountId) && bankAccountId > 0)
                {
                    fBankAccount_ID?.setValue(bankAccountId);
                }

                //  C_Charge_ID.
                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Charge_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, out var chargeId) && chargeId > 0)
                {
                    fCharge_ID?.setValue(chargeId);
                }
            }
        }
    }  //  initInfo

    /// <summary>Java <c>zoom()</c>: zooms to the C_Cash window with the C_CashLine query.</summary>
    public override void zoom()
    {
        log.Info("InfoCashLine.zoom");
        var C_CashLine_ID = getSelectedRowKey();
        if (C_CashLine_ID is null)
        {
            return;
        }

        var query = new MQuery("C_CashLine");
        query.SetZoomTableName("C_CashLine");
        query.SetZoomColumnName("C_CashLine_ID");
        query.SetZoomValue(C_CashLine_ID);
        query.AddRestriction("C_CashLine_ID", MQuery.EQUAL, C_CashLine_ID);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("C_Cash", true);  //  SO
        AEnv.zoom(AD_WindowNo, query);
    }  //  zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <inheritdoc />
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        //
        if (isResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            sql.Append(" AND cl.C_CashLine_ID = ?");
        }

        //
        if (fCash_ID?.getValue() is not null)
        {
            sql.Append(" AND c.C_Cash_ID=?");
        }

        //
        if (fCashBook_ID?.getValue() is not null)
        {
            sql.Append(" AND c.C_CashBook_ID=?");
        }

        //
        if (fBankAccount_ID?.getValue() is not null)
        {
            sql.Append(" AND cl.C_BankAccount_ID=?");
        }

        //
        if (fCharge_ID?.getValue() is not null)
        {
            sql.Append(" AND cl.C_Charge_ID=?");
        }

        //
        if (fInvoice_ID?.getValue() is not null && fPayment_ID?.getValue() is null)
        {
            sql.Append(" AND cl.C_Invoice_ID=?");
        }
        else if (fInvoice_ID?.getValue() is null && fPayment_ID?.getValue() is not null)
        {
            sql.Append(" AND cl.C_Payment_ID=?");
        }
        else if (fInvoice_ID?.getValue() is not null && fPayment_ID?.getValue() is not null)
        {
            sql.Append(" AND (cl.C_Invoice_ID=?");
            sql.Append(" OR cl.C_Payment_ID=?)");
        }

        //
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            if (from is null && to is not null)
            {
                sql.Append(" AND TRUNC(c.StatementDate, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND TRUNC(c.StatementDate, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND TRUNC(c.StatementDate, 'DD') BETWEEN ? AND ?");
            }
        }

        //
        if (fAmtFrom.getValue() is not null || fAmtTo.getValue() is not null)
        {
            var from = fAmtFrom.getValue();
            var to = fAmtTo.getValue();
            if (cbAbsolute.isSelected())
            {
                sql.Append(" AND ABS(cl.Amount)");
            }
            else
            {
                sql.Append(" AND cl.Amount");
            }

            //
            if (from is null && to is not null)
            {
                sql.Append(" <=?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" >=?");
            }
            else if (from is not null && to is not null)
            {
                if (from == to)
                {
                    sql.Append(" =?");
                }
                else
                {
                    sql.Append(" BETWEEN ? AND ?");
                }
            }
        }

        log.Fine(sql.ToString());
        return sql.ToString();
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the ID, cash/cash book,
    /// bank account, charge, invoice, payment, statement-date range and (absolute) amount range through
    /// <see cref="SqlParameterBinder"/>.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        _ = forCount;
        if (pstmt is not SqlStatement statement)
        {
            return;
        }

        var values = new List<object?>();
        if (fieldID != 0)
        {
            values.Add(fieldID);
        }

        //
        if (fCash_ID?.getValue() is not null)
        {
            var i = fCash_ID.getValue();
            values.Add(i);
            log.Fine("Cash Journal=" + i);
        }

        //
        if (fCashBook_ID?.getValue() is not null)
        {
            var i = fCashBook_ID.getValue();
            values.Add(i);
            log.Fine("CashBook=" + i);
        }

        //
        if (fBankAccount_ID?.getValue() is not null)
        {
            var i = fBankAccount_ID.getValue();
            values.Add(i);
            log.Fine("BankAccount=" + i);
        }

        //
        if (fCharge_ID?.getValue() is not null)
        {
            var i = fCharge_ID.getValue();
            values.Add(i);
            log.Fine("Charge=" + i);
        }

        //
        if (fInvoice_ID?.getValue() is not null)
        {
            var i = fInvoice_ID.getValue();
            values.Add(i);
            log.Fine("Invoice=" + i);
        }

        //
        if (fPayment_ID?.getValue() is not null)
        {
            var i = fPayment_ID.getValue();
            values.Add(i);
            log.Fine("Payment=" + i);
        }

        //
        if (asDate(fDateFrom.getValue()) is not null || asDate(fDateTo.getValue()) is not null)
        {
            var from = asDate(fDateFrom.getValue());
            var to = asDate(fDateTo.getValue());
            log.Fine("Date From=" + from + ", To=" + to);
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
            if (cbAbsolute.isSelected())
            {
                if (from is not null)
                {
                    from = Math.Abs(from.Value);
                }

                if (to is not null)
                {
                    to = Math.Abs(to.Value);
                }
            }

            log.Fine("Amt From=" + from + ", To=" + to + ", Absolute=" + cbAbsolute.isSelected());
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
                if (from == to)
                {
                    values.Add(from);
                }
                else
                {
                    values.Add(from);
                    values.Add(to);
                }
            }
        }

        var command = statement.Command;
        command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
    }  //  setParameters

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any tracked filter field changed since the last query.
    /// </summary>
    protected override bool hasOutstandingChanges()
        => fAmtFrom.hasChanged()
           || fAmtTo.hasChanged()
           || (fBankAccount_ID?.hasChanged() ?? false)
           || (fCash_ID?.hasChanged() ?? false)
           || (fCashBook_ID?.hasChanged() ?? false)
           || (fCharge_ID?.hasChanged() ?? false)
           || fDateFrom.hasChanged()
           || fDateTo.hasChanged()
           || (fInvoice_ID?.hasChanged() ?? false)
           || (fPayment_ID?.hasChanged() ?? false)
           || cbAbsolute.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: copies the current value to the old value of every tracked field.
    /// </summary>
    protected override void setFieldOldValues()
    {
        fAmtFrom.set_oldValue();
        fAmtTo.set_oldValue();
        fBankAccount_ID?.set_oldValue();
        fCash_ID?.set_oldValue();
        fCashBook_ID?.set_oldValue();
        fCharge_ID?.set_oldValue();
        fDateFrom.set_oldValue();
        fDateTo.set_oldValue();
        fInvoice_ID?.set_oldValue();
        fPayment_ID?.set_oldValue();
        cbAbsolute.set_oldValue();
    }

    /// <summary>Java <c>clearParameters()</c>: clears all fields and sets the default value in the checkbox.</summary>
    private void clearParameters()
    {
        //  Clear fields and set defaults.
        fAmtFrom.setValue((object?)null);
        fAmtTo.setValue((object?)null);
        fBankAccount_ID?.setValue(null);
        fCash_ID?.setValue(null);
        fCashBook_ID?.setValue(null);
        fCharge_ID?.setValue(null);
        fDateFrom.setValue(null);
        fDateTo.setValue(null);
        fInvoice_ID?.setValue(null);
        fPayment_ID?.setValue(null);
        cbAbsolute.setChecked(false);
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
