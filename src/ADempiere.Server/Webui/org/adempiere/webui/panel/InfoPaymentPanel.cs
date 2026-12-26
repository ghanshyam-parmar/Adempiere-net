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

    /// <summary>Java <c>hasOutstandingChanges()</c>.</summary>
    protected override bool hasOutstandingChanges() => false;
}
