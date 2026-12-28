using Compiere.Model;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoCashLinePanel</c> (710 J, partial): the cash-line info panel.</summary>
public class InfoCashLinePanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoCashLinePanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>InfoCashLinePanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoCashLinePanel(int windowNo, bool modal, int recordId, string? value, bool multipleSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "cl", "C_CashLine_ID", multipleSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        _ = recordId;
        _ = value;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public override void initInfo()
    {
    }

    //	Filter fields (Java InfoCashLinePanel fields; ZK widgets substituted by their values)
    /// <summary>Java fieldID.</summary>
    public int fieldID { get; set; }

    /// <summary>Java fAmtFrom.</summary>
    public decimal? fAmtFrom { get; set; }

    /// <summary>Java fAmtTo.</summary>
    public decimal? fAmtTo { get; set; }

    /// <summary>Java fCash_ID (WSearchEditor value).</summary>
    public object? fCash_ID { get; set; }

    /// <summary>Java fCashBook_ID (WSearchEditor value).</summary>
    public object? fCashBook_ID { get; set; }

    /// <summary>Java fBankAccount_ID (WSearchEditor value).</summary>
    public object? fBankAccount_ID { get; set; }

    /// <summary>Java fCharge_ID (WSearchEditor value).</summary>
    public object? fCharge_ID { get; set; }

    /// <summary>Java fInvoice_ID (WSearchEditor value).</summary>
    public object? fInvoice_ID { get; set; }

    /// <summary>Java fPayment_ID (WSearchEditor value).</summary>
    public object? fPayment_ID { get; set; }

    /// <summary>Java fDateFrom.</summary>
    public DateTime? fDateFrom { get; set; }

    /// <summary>Java fDateTo.</summary>
    public DateTime? fDateTo { get; set; }

    /// <summary>Java cbAbsolute (Checkbox: ABS(Amount)).</summary>
    public bool cbAbsolute { get; set; }

    /// <summary>Java <c>getSQLWhere()</c>: C_CashLine filter clauses (ID / Cash / CashBook / BankAccount / Charge /
    /// Invoice+Payment (either or both) / StatementDate from-to / Amount from-to, ABS per cbAbsolute, equality when from==to).</summary>
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        if (fieldID != 0)
        {
            sql.Append(" AND cl.C_CashLine_ID = ?");
        }

        if (fCash_ID is not null)
        {
            sql.Append(" AND c.C_Cash_ID=?");
        }

        if (fCashBook_ID is not null)
        {
            sql.Append(" AND c.C_CashBook_ID=?");
        }

        if (fBankAccount_ID is not null)
        {
            sql.Append(" AND cl.C_BankAccount_ID=?");
        }

        if (fCharge_ID is not null)
        {
            sql.Append(" AND cl.C_Charge_ID=?");
        }

        if (fInvoice_ID is not null && fPayment_ID is null)
        {
            sql.Append(" AND cl.C_Invoice_ID=?");
        }
        else if (fInvoice_ID is null && fPayment_ID is not null)
        {
            sql.Append(" AND cl.C_Payment_ID=?");
        }
        else if (fInvoice_ID is not null && fPayment_ID is not null)
        {
            sql.Append(" AND (cl.C_Invoice_ID=?");
            sql.Append(" OR cl.C_Payment_ID=?)");
        }

        if (fDateFrom is not null || fDateTo is not null)
        {
            if (fDateFrom is null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(c.StatementDate, 'DD') <= ?");
            }
            else if (fDateFrom is not null && fDateTo is null)
            {
                sql.Append(" AND TRUNC(c.StatementDate, 'DD') >= ?");
            }
            else if (fDateFrom is not null && fDateTo is not null)
            {
                sql.Append(" AND TRUNC(c.StatementDate, 'DD') BETWEEN ? AND ?");
            }
        }

        if (fAmtFrom is not null || fAmtTo is not null)
        {
            if (cbAbsolute)
            {
                sql.Append(" AND ABS(cl.Amount)");
            }
            else
            {
                sql.Append(" AND cl.Amount");
            }

            if (fAmtFrom is null && fAmtTo is not null)
            {
                sql.Append(" <=?");
            }
            else if (fAmtFrom is not null && fAmtTo is null)
            {
                sql.Append(" >=?");
            }
            else if (fAmtFrom is not null && fAmtTo is not null)
            {
                if (fAmtFrom.Value.CompareTo(fAmtTo.Value) == 0)
                {
                    sql.Append(" =?");
                }
                else
                {
                    sql.Append(" BETWEEN ? AND ?");
                }
            }
        }

        return sql.ToString();
    }

    /// <summary>Java <c>zoom()</c>: zoom to C_CashLine for the selected key (SO window of C_Cash, zoom table/column/value set).</summary>
    public override void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var cashLineId = Convert.ToInt32(key);
        var query = new MQuery("C_CashLine");
        query.SetZoomTableName("C_CashLine");
        query.SetZoomColumnName("C_CashLine_ID");
        query.SetZoomValue(cashLineId);
        query.AddRestriction("C_CashLine_ID", MQuery.EQUAL, cashLineId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("C_Cash", true);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    //	Old values of the plain-value filter fields (Java WEditor/WCheckBox oldValue) for change detection.
    private decimal? oldAmtFrom;
    private decimal? oldAmtTo;
    private object? oldCash_ID;
    private object? oldCashBook_ID;
    private object? oldBankAccount_ID;
    private object? oldCharge_ID;
    private object? oldInvoice_ID;
    private object? oldPayment_ID;
    private DateTime? oldDateFrom;
    private DateTime? oldDateTo;
    private bool oldCbAbsolute;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when a tracked filter field changed since the last query.</summary>
    protected override bool hasOutstandingChanges()
        => fAmtFrom != oldAmtFrom
           || fAmtTo != oldAmtTo
           || !Equals(fBankAccount_ID, oldBankAccount_ID)
           || !Equals(fCash_ID, oldCash_ID)
           || !Equals(fCashBook_ID, oldCashBook_ID)
           || !Equals(fCharge_ID, oldCharge_ID)
           || fDateFrom != oldDateFrom
           || fDateTo != oldDateTo
           || !Equals(fInvoice_ID, oldInvoice_ID)
           || !Equals(fPayment_ID, oldPayment_ID)
           || cbAbsolute != oldCbAbsolute;

    /// <summary>Java <c>setFieldOldValues()</c>: records the current value of every tracked filter field as the old
    /// value.</summary>
    protected override void setFieldOldValues()
    {
        oldAmtFrom = fAmtFrom;
        oldAmtTo = fAmtTo;
        oldBankAccount_ID = fBankAccount_ID;
        oldCash_ID = fCash_ID;
        oldCashBook_ID = fCashBook_ID;
        oldCharge_ID = fCharge_ID;
        oldDateFrom = fDateFrom;
        oldDateTo = fDateTo;
        oldInvoice_ID = fInvoice_ID;
        oldPayment_ID = fPayment_ID;
        oldCbAbsolute = cbAbsolute;
    }

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the WHERE parameters
    /// (the PreparedStatement binding is not ported, as in the other info panels).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
    }
}
