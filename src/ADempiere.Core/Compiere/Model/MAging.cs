using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Aging row (temporary analysis table <c>T_Aging</c>).
/// Port of <c>org.compiere.model.MAging</c>.
/// </summary>
public class MAging : X_T_Aging
{
    private int m_noItems;
    private int m_daysDueSum;

    /// <summary>Creates an empty aging row.</summary>
    public MAging(IDictionary<string, object?> ctx, int tAgingId, string? trxName = null)
        : base(ctx, tAgingId, trxName)
    {
        if (tAgingId == 0)
        {
            DueAmt = 0m;
            Due0 = 0m;
            Due0_7 = 0m;
            Due0_30 = 0m;
            Due1_7 = 0m;
            Due31_60 = 0m;
            Due31_Plus = 0m;
            Due61_90 = 0m;
            Due61_Plus = 0m;
            Due8_30 = 0m;
            Due91_Plus = 0m;
            //
            PastDueAmt = 0m;
            PastDue1_7 = 0m;
            PastDue1_30 = 0m;
            PastDue31_60 = 0m;
            PastDue31_Plus = 0m;
            PastDue61_90 = 0m;
            PastDue61_Plus = 0m;
            PastDue8_30 = 0m;
            PastDue91_Plus = 0m;
            //
            OpenAmt = 0m;
            InvoicedAmt = 0m;
            //
            IsListInvoices = "N";
            IsSOTrx = "N";
        }
    }

    /// <summary>Creates an aging row from the current reader row.</summary>
    public MAging(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an aging row for a statement.</summary>
    public MAging(
        IDictionary<string, object?> ctx,
        int adPInstanceId,
        DateTime? statementDate,
        int cBPartnerId,
        int cCurrencyId,
        int cInvoiceId,
        int cInvoicePayScheduleId,
        int cBpGroupId,
        int adOrgId,
        DateTime? dueDate,
        bool isSoTrx,
        string? trxName = null)
        : this(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_PInstance_ID", adPInstanceId);
        StatementDate = statementDate;
        //
        Set_ValueNoCheck("C_BPartner_ID", cBPartnerId);
        Set_ValueNoCheck("C_Currency_ID", cCurrencyId);
        Set_ValueNoCheck("C_BP_Group_ID", cBpGroupId);
        Set_ValueNoCheck("AD_Org_ID", adOrgId);
        IsSOTrx = isSoTrx ? "Y" : "N";

        // Optional.
        Set_ValueNoCheck("C_Invoice_ID", cInvoiceId);            // May be zero.
        Set_Value("C_InvoicePaySchedule_ID", cInvoicePayScheduleId); // May be zero.
        IsListInvoices = cInvoiceId != 0 ? "Y" : "N";
        //
        DueDate = dueDate; // Only sensible if listing invoices.
    }

    /// <summary>Creates an aging row for a statement with a bank account.</summary>
    public MAging(
        IDictionary<string, object?> ctx,
        int adPInstanceId,
        DateTime? statementDate,
        int cBankAccountId,
        int cBPartnerId,
        int cCurrencyId,
        int cInvoiceId,
        int cInvoicePayScheduleId,
        int cBpGroupId,
        int adOrgId,
        DateTime? dueDate,
        bool isSoTrx,
        string? trxName = null)
        : this(ctx, adPInstanceId, statementDate, cBPartnerId, cCurrencyId, cInvoiceId, cInvoicePayScheduleId,
            cBpGroupId, adOrgId, dueDate, isSoTrx, trxName)
    {
        if (cBankAccountId > 0)
        {
            Set_ValueNoCheck("C_BankAccount_ID", cBankAccountId);
        }
    }

    /// <summary>Creates an aging row for a statement (no organization).</summary>
    public MAging(
        IDictionary<string, object?> ctx,
        int adPInstanceId,
        DateTime? statementDate,
        int cBPartnerId,
        int cCurrencyId,
        int cInvoiceId,
        int cInvoicePayScheduleId,
        int cBpGroupId,
        DateTime? dueDate,
        bool isSoTrx,
        string? trxName = null)
        : this(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_PInstance_ID", adPInstanceId);
        StatementDate = statementDate;
        //
        Set_ValueNoCheck("C_BPartner_ID", cBPartnerId);
        Set_ValueNoCheck("C_Currency_ID", cCurrencyId);
        Set_ValueNoCheck("C_BP_Group_ID", cBpGroupId);
        IsSOTrx = isSoTrx ? "Y" : "N";

        // Optional.
        Set_ValueNoCheck("C_Invoice_ID", cInvoiceId);            // May be zero.
        Set_Value("C_InvoicePaySchedule_ID", cInvoicePayScheduleId); // May be zero.
        IsListInvoices = cInvoiceId != 0 ? "Y" : "N";
        //
        DueDate = dueDate; // Only sensible if listing invoices.
    }

    /// <summary>Adds an invoice amount to this aging row.</summary>
    public void Add(DateTime? dueDate, int daysDue, decimal? invoicedAmt, decimal? openAmt)
    {
        invoicedAmt ??= 0m;
        InvoicedAmt = (InvoicedAmt ?? 0m) + invoicedAmt;
        openAmt ??= 0m;
        OpenAmt = (OpenAmt ?? 0m) + openAmt;

        // Days due.
        m_noItems++;
        m_daysDueSum += daysDue;
        DaysDue = m_daysDueSum / m_noItems;

        // Due date: earliest.
        if (dueDate is not null && (DueDate is null || DueDate.Value > dueDate.Value))
        {
            DueDate = dueDate;
        }

        var amt = openAmt.Value;

        if (daysDue <= 0)
        {
            // Not due - negative.
            DueAmt = (DueAmt ?? 0m) + amt;
            if (daysDue == 0)
            {
                Due0 = (Due0 ?? 0m) + amt;
            }

            if (daysDue >= -7)
            {
                Due0_7 = (Due0_7 ?? 0m) + amt;
            }

            if (daysDue >= -30)
            {
                Due0_30 = (Due0_30 ?? 0m) + amt;
            }

            if (daysDue is <= -1 and >= -7)
            {
                Due1_7 = (Due1_7 ?? 0m) + amt;
            }

            if (daysDue is <= -8 and >= -14)
            {
                Due8_14 = (Due8_14 ?? 0m) + amt;
            }

            if (daysDue is <= -15 and >= -30)
            {
                Due15_30 = (Due15_30 ?? 0m) + amt;
            }

            if (daysDue is <= -8 and >= -30)
            {
                Due8_30 = (Due8_30 ?? 0m) + amt;
            }

            if (daysDue is <= -31 and >= -60)
            {
                Due31_60 = (Due31_60 ?? 0m) + amt;
            }

            if (daysDue <= -31)
            {
                Due31_Plus = (Due31_Plus ?? 0m) + amt;
            }

            if (daysDue is <= -61 and >= -90)
            {
                Due61_90 = (Due61_90 ?? 0m) + amt;
            }

            if (daysDue <= -61)
            {
                Due61_Plus = (Due61_Plus ?? 0m) + amt;
            }

            if (daysDue <= -91)
            {
                Due91_Plus = (Due91_Plus ?? 0m) + amt;
            }
        }
        else
        {
            // Due = positive (> 1).
            PastDueAmt = (PastDueAmt ?? 0m) + amt;
            if (daysDue <= 7)
            {
                PastDue1_7 = (PastDue1_7 ?? 0m) + amt;
            }

            if (daysDue <= 30)
            {
                PastDue1_30 = (PastDue1_30 ?? 0m) + amt;
            }

            if (daysDue is >= 8 and <= 14)
            {
                PastDue8_14 = (PastDue8_14 ?? 0m) + amt;
            }

            if (daysDue is >= 15 and <= 30)
            {
                PastDue15_30 = (PastDue15_30 ?? 0m) + amt;
            }

            if (daysDue is >= 8 and <= 30)
            {
                PastDue8_30 = (PastDue8_30 ?? 0m) + amt;
            }

            if (daysDue is >= 31 and <= 60)
            {
                PastDue31_60 = (PastDue31_60 ?? 0m) + amt;
            }

            if (daysDue >= 31)
            {
                PastDue31_Plus = (PastDue31_Plus ?? 0m) + amt;
            }

            if (daysDue is >= 61 and <= 90)
            {
                PastDue61_90 = (PastDue61_90 ?? 0m) + amt;
            }

            if (daysDue >= 61)
            {
                PastDue61_Plus = (PastDue61_Plus ?? 0m) + amt;
            }

            if (daysDue >= 91)
            {
                PastDue91_Plus = (PastDue91_Plus ?? 0m) + amt;
            }

            if (daysDue is >= 91 and <= 120)
            {
                PastDue90_120 = (PastDue90_120 ?? 0m) + amt;
            }

            if (daysDue is >= 121 and <= 180)
            {
                PastDue120_180 = (PastDue120_180 ?? 0m) + amt;
            }

            if (daysDue is >= 181 and <= 360)
            {
                PastDue180_360 = (PastDue180_360 ?? 0m) + amt;
            }

            if (daysDue >= 361)
            {
                PastDue360_Plus = (PastDue360_Plus ?? 0m) + amt;
            }
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => "MAging[AD_PInstance_ID=" + Get_ValueAsInt(GetColumnIndex("AD_PInstance_ID"))
           + ",C_BPartner_ID=" + Get_ValueAsInt(GetColumnIndex("C_BPartner_ID"))
           + ",C_Currency_ID=" + Get_ValueAsInt(GetColumnIndex("C_Currency_ID"))
           + ",C_Invoice_ID=" + Get_ValueAsInt(GetColumnIndex("C_Invoice_ID")) + "]";
}
