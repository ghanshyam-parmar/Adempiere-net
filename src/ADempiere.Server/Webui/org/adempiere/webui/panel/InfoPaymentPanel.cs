using Compiere.Model;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoPaymentPanel</c> (601 J, partial): the payment info panel.</summary>
public class InfoPaymentPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoPaymentPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoPaymentPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoPaymentPanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "p", "C_Payment_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public override void initInfo()
    {
    }

    //	Filter fields (Java InfoPaymentPanel fields; ZK widgets substituted by their values)
    /// <summary>Java fieldID.</summary>
    public int fieldID { get; set; }

    /// <summary>Java fDocumentNo.</summary>
    public Component.Textbox fDocumentNo { get; set; } = new();

    /// <summary>Java fAmtFrom.</summary>
    public decimal? fAmtFrom { get; set; }

    /// <summary>Java fAmtTo.</summary>
    public decimal? fAmtTo { get; set; }

    /// <summary>Java fBPartner_ID (WEditor value).</summary>
    public object? fBPartner_ID { get; set; }

    /// <summary>Java fBankAccount_ID (WEditor value).</summary>
    public object? fBankAccount_ID { get; set; }

    /// <summary>Java fDateFrom.</summary>
    public DateTime? fDateFrom { get; set; }

    /// <summary>Java fDateTo.</summary>
    public DateTime? fDateTo { get; set; }

    /// <summary>Java fCheckReceipt (Checkbox: only receipts).</summary>
    public bool fCheckReceipt { get; set; }

    /// <summary>Java fCheckPayment (Checkbox: only payments).</summary>
    public bool fCheckPayment { get; set; }

    /// <summary>Java <c>getSQLWhere()</c>: C_Payment filter clauses (ID / DocumentNo / BPartner / BankAccount / DateTrx from-to /
    /// PayAmt from-to / IsReceipt per the receipt/payment checks).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();

        //	=> ID
        if (fieldID != 0)
        {
            sql.Append(" AND p.C_Payment_ID = ?");
        }

        if (InfoPanel.isValidSQLText(fDocumentNo))
        {
            sql.Append(" AND UPPER(p.DocumentNo) LIKE ?");
        }

        if (fBPartner_ID is not null)
        {
            sql.Append(" AND p.C_BPartner_ID=?");
        }

        if (fBankAccount_ID is not null)
        {
            sql.Append(" AND p.C_BankAccount_ID=?");
        }

        if (fDateFrom is not null || fDateTo is not null)
        {
            if (fDateFrom is null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') <= ?");
            }
            else if (fDateFrom is not null && fDateTo is null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') >= ?");
            }
            else if (fDateFrom is not null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') BETWEEN ? AND ?");
            }
        }

        if (fAmtFrom is not null || fAmtTo is not null)
        {
            if (fAmtFrom is null && fAmtTo is not null)
            {
                sql.Append(" AND p.PayAmt <= ?");
            }
            else if (fAmtFrom is not null && fAmtTo is null)
            {
                sql.Append(" AND p.PayAmt >= ?");
            }
            else if (fAmtFrom is not null && fAmtTo is not null)
            {
                sql.Append(" AND p.PayAmt BETWEEN ? AND ?");
            }
        }

        if (fCheckReceipt && fCheckPayment)
        {
            Console.Error.WriteLine("[InfoPaymentPanel] Both Only Receipt and Only Payment selected at the same time.");
        }

        //	Static SQL
        if (fCheckReceipt)
        {
            sql.Append(" AND ");
            sql.Append("p.IsReceipt='Y'");
        }

        if (fCheckPayment)
        {
            sql.Append(" AND ");
            sql.Append("p.IsReceipt='N'");
        }

        return sql.ToString();
    }

    /// <summary>Java <c>zoom()</c>: zoom to C_Payment for the selected key (receipt or payment window per fCheckReceipt).</summary>
    public override void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var paymentId = Convert.ToInt32(key);
        var query = new MQuery("C_Payment");
        query.AddRestriction("C_Payment_ID", MQuery.EQUAL, paymentId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("C_Payment", fCheckReceipt);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    //	Old values of the plain-value filter fields (Java WEditor/WCheckBox oldValue) for change detection.
    private decimal? oldAmtFrom;
    private decimal? oldAmtTo;
    private object? oldBPartner_ID;
    private object? oldBankAccount_ID;
    private DateTime? oldDateFrom;
    private DateTime? oldDateTo;
    private bool oldCheckReceipt;
    private bool oldCheckPayment;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when a tracked filter field changed since the last query.</summary>
    protected override bool hasOutstandingChanges()
        => fDocumentNo.hasChanged()
           || !Equals(fBankAccount_ID, oldBankAccount_ID)
           || fCheckPayment != oldCheckPayment
           || fCheckReceipt != oldCheckReceipt
           || !Equals(fBPartner_ID, oldBPartner_ID)
           || fAmtFrom != oldAmtFrom
           || fAmtTo != oldAmtTo
           || fDateFrom != oldDateFrom
           || fDateTo != oldDateTo;

    /// <summary>Java <c>setFieldOldValues()</c>: records the current value of every tracked filter field as the old
    /// value.</summary>
    protected override void setFieldOldValues()
    {
        oldAmtFrom = fAmtFrom;
        oldAmtTo = fAmtTo;
        fDocumentNo.set_oldValue();
        oldBankAccount_ID = fBankAccount_ID;
        oldCheckPayment = fCheckPayment;
        oldCheckReceipt = fCheckReceipt;
        oldBPartner_ID = fBPartner_ID;
        oldDateFrom = fDateFrom;
        oldDateTo = fDateTo;
    }

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the WHERE parameters
    /// (the PreparedStatement binding is not ported, as in the other info panels).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }

    /// <summary>Java <c>onEvent(Event e)</c>: makes the Only Receipt / Only Payment checkboxes exclusive and passes the
    /// event to the base panel. The ZK Checkbox target is not ported: the checkbox name is passed as the event argument
    /// string ("OnlyReceipt" / "OnlyPayment").</summary>
    public override void onEvent(object? e)
    {
        if (!p_loadedOK)
        {
            return;
        }

        if (e is string name)
        {
            if (name == "OnlyReceipt" && fCheckReceipt)
            {
                fCheckPayment = false;
            }

            if (name == "OnlyPayment" && fCheckPayment)
            {
                fCheckReceipt = false;
            }
        }

        base.onEvent(e);
    }
}
