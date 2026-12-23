using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Combined aging line (amount buckets by due-date range).
/// Port of <c>org.compiere.model.MCombinedAging</c>.
/// </summary>
public class MCombinedAging : X_T_CombinedAging
{
    private int m_noItems;
    private int m_daysDueSum;

    /// <summary>Loads an aging line by ID, with all buckets at zero for a new line.</summary>
    public MCombinedAging(IDictionary<string, object?> ctx, int tCombinedAgingId, string? trxName = null)
        : base(ctx, tCombinedAgingId, trxName)
    {
        if (tCombinedAgingId == 0)
        {
            SetAmt("DueAmt", 0m);
            SetAmt("Due0", 0m);
            SetAmt("Due0_7", 0m);
            SetAmt("Due0_30", 0m);
            SetAmt("Due1_7", 0m);
            SetAmt("Due31_60", 0m);
            SetAmt("Due31_Plus", 0m);
            SetAmt("Due61_90", 0m);
            SetAmt("Due61_Plus", 0m);
            SetAmt("Due8_30", 0m);
            SetAmt("Due91_Plus", 0m);
            //
            SetAmt("PastDueAmt", 0m);
            SetAmt("PastDue1_7", 0m);
            SetAmt("PastDue1_30", 0m);
            SetAmt("PastDue31_60", 0m);
            SetAmt("PastDue31_Plus", 0m);
            SetAmt("PastDue61_90", 0m);
            SetAmt("PastDue61_Plus", 0m);
            SetAmt("PastDue8_30", 0m);
            SetAmt("PastDue91_Plus", 0m);
            //
            SetAmt("OpenAmt", 0m);
            SetAmt("TrxAmt", 0m);
            //
            Set_ValueNoCheck("ListSources", "N");
            Set_ValueNoCheck("IsSOTrx", "N");
        }
    }

    /// <summary>Creates an aging line for a statement.</summary>
    public MCombinedAging(IDictionary<string, object?> ctx, int adPInstanceId, DateTime? statementDate,
        int cBPartnerId, int cCurrencyId, int cInvoiceId, int cPaymentId, int cInvoicePayScheduleId,
        int cBpGroupId, int adOrgId, DateTime? dueDate, bool isSoTrx, string? trxName)
        : this(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_PInstance_ID", adPInstanceId);
        Set_ValueNoCheck("StatementDate", statementDate);
        //
        Set_ValueNoCheck("C_BPartner_ID", cBPartnerId);
        Set_ValueNoCheck("C_Currency_ID", cCurrencyId);
        Set_ValueNoCheck("C_BP_Group_ID", cBpGroupId);
        Set_ValueNoCheck("AD_Org_ID", adOrgId);
        Set_ValueNoCheck("IsSOTrx", isSoTrx ? "Y" : "N");

        // Optional.
        Set_ValueNoCheck("C_Invoice_ID", cInvoiceId);
        Set_ValueNoCheck("C_Payment_ID", cPaymentId);
        Set_ValueNoCheck("C_InvoicePaySchedule_ID", cInvoicePayScheduleId);
        Set_ValueNoCheck("ListSources", cInvoiceId != 0 || cPaymentId != 0 ? "Y" : "N");
        //
        Set_ValueNoCheck("DueDate", dueDate); // Only sensible if listing invoices
    }

    /// <summary>Creates an aging line from the current reader row.</summary>
    public MCombinedAging(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Adds an open item to the buckets.</summary>
    public void Add(DateTime? dueDate, int daysDue, decimal? invoicedAmt, decimal? openAmt)
    {
        invoicedAmt ??= 0m;
        SetAmt("TrxAmt", (TrxAmt ?? 0m) + invoicedAmt.Value);

        openAmt ??= 0m;
        SetAmt("OpenAmt", (OpenAmt ?? 0m) + openAmt.Value);

        // Days due.
        m_noItems++;
        m_daysDueSum += daysDue;
        Set_ValueNoCheck("DaysDue", m_daysDueSum / m_noItems);

        // Due date.
        var currentDueDate = Get_ValueAsDateTime(GetColumnIndex("DueDate"));
        if (currentDueDate is null || currentDueDate.Value > dueDate)
        {
            Set_ValueNoCheck("DueDate", dueDate); // Earliest
        }

        var amt = openAmt.Value;

        // Not due - negative.
        if (daysDue <= 0)
        {
            AddTo("DueAmt", amt);
            if (daysDue == 0)
            {
                AddTo("Due0", amt);
            }

            if (daysDue >= -7)
            {
                AddTo("Due0_7", amt);
            }

            if (daysDue >= -30)
            {
                AddTo("Due0_30", amt);
            }

            if (daysDue <= -1 && daysDue >= -7)
            {
                AddTo("Due1_7", amt);
            }

            if (daysDue <= -8 && daysDue >= -30)
            {
                AddTo("Due8_30", amt);
            }

            if (daysDue <= -31 && daysDue >= -60)
            {
                AddTo("Due31_60", amt);
            }

            if (daysDue <= -31)
            {
                AddTo("Due31_Plus", amt);
            }

            if (daysDue <= -61 && daysDue >= -90)
            {
                AddTo("Due61_90", amt);
            }

            if (daysDue <= -61)
            {
                AddTo("Due61_Plus", amt);
            }

            if (daysDue <= -91)
            {
                AddTo("Due91_Plus", amt);
            }
        }
        else // Due = positive (> 1)
        {
            AddTo("PastDueAmt", amt);

            if (daysDue <= 7)
            {
                AddTo("PastDue1_7", amt);
            }

            if (daysDue <= 30)
            {
                AddTo("PastDue1_30", amt);
            }

            if (daysDue >= 8 && daysDue <= 30)
            {
                AddTo("PastDue8_30", amt);
            }

            if (daysDue >= 31 && daysDue <= 60)
            {
                AddTo("PastDue31_60", amt);
            }

            if (daysDue >= 31)
            {
                AddTo("PastDue31_Plus", amt);
            }

            if (daysDue >= 61 && daysDue <= 90)
            {
                AddTo("PastDue61_90", amt);
            }

            if (daysDue >= 61)
            {
                AddTo("PastDue61_Plus", amt);
            }

            if (daysDue >= 91)
            {
                AddTo("PastDue91_Plus", amt);
            }
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => "MCombinedAging[" + "AD_PInstance_ID=" + Get_ValueAsInt(GetColumnIndex("AD_PInstance_ID"))
           + ",C_BPartner_ID=" + Get_ValueAsInt(GetColumnIndex("C_BPartner_ID"))
           + ",C_Currency_ID=" + Get_ValueAsInt(GetColumnIndex("C_Currency_ID"))
           + ",C_Invoice_ID=" + Get_ValueAsInt(GetColumnIndex("C_Invoice_ID"))
           + "]";

    private void SetAmt(string column, decimal value) => Set_ValueNoCheck(column, value);

    private void AddTo(string column, decimal amount)
        => Set_ValueNoCheck(column, (Get_ValueAsDecimal(GetColumnIndex(column)) ?? 0m) + amount);
}
