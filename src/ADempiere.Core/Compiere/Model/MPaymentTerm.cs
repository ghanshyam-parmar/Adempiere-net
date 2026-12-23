using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Term Model.
/// Line-for-line port of <c>org.compiere.model.MPaymentTerm</c> (365 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Rebasing the callers that currently inline this model:</b> Java's callers are
/// <c>MInvoice.createPaySchedule()</c> (<c>new MPaymentTerm(ctx, getC_PaymentTerm_ID(), null).apply(this)</c>),
/// <c>CalloutInvoice.paymentTerm(...)</c> (<c>new MPaymentTerm(...).apply(C_Invoice_ID)</c> completed by
/// <c>IsPayScheduleValid</c>) and the <c>PaymentTermValidate</c> process (<c>new MPaymentTerm(getCtx(),
/// getRecord_ID(), get_TrxName())</c> + <c>validate()</c> + <c>saveEx()</c>). In this port
/// <see cref="MInvoice"/> is compiled with two documented substitutes — <c>createPaySchedule()</c> is a no-op returning
/// false because "MPaymentTerm is not ported", and no call-out/process of those two exists yet. With this file the
/// invoice can call <see cref="Apply(MInvoice?)"/> directly: it already ends in the ported
/// <c>MInvoice.validatePaySchedule()</c>, so no behaviour of the pay-schedule creation changes when the caller is
/// rebased. (Those call sites live in files that are out of scope here and are therefore not edited; this remark is
/// the hand-off.)</para>
/// <para><b>Absent dependency — <c>MPaySchedule</c> (and its parent link):</b> the payment-schedule model is not
/// ported, so <see cref="GetSchedule"/> loads the same <c>C_PaySchedule</c> rows through the generated
/// <see cref="X_C_PaySchedule"/> (identical SQL: active rows of this term ordered by <c>NetDays</c>) and returns
/// <c>X_C_PaySchedule[]</c> where Java returns <c>MPaySchedule[]</c>. Java's <c>ps.setParent(this)</c> has no
/// counterpart on the generated row (no parent field), and the <c>MPaySchedule.beforeSave/afterSave</c> hooks — which
/// mark the line invalid when <c>Percentage</c>/<c>IsActive</c> change and then call
/// <c>parent.validate()</c>/<c>parent.saveEx()</c> — are consequently not reproduced. <see cref="Validate"/> and
/// <see cref="BeforeDelete"/> update/delete those rows explicitly, which is what those hooks end in; a schedule row
/// saved elsewhere will not trigger a re-validation of the term.</para>
/// <para><b>Absent dependency — <c>MInvoicePaySchedule</c>:</b> not ported either, so
/// <see cref="ApplySchedule"/> creates the same <c>C_InvoicePaySchedule</c> rows through the generated
/// <see cref="X_C_InvoicePaySchedule"/> and reproduces Java's <c>MInvoicePaySchedule(invoice, paySchedule)</c>
/// constructor body: due amount (grand total × percentage ÷ 100), discount amount, due/discount dates from
/// <c>TimeUtil.AddDays(dateInvoiced, …)</c>, and <c>IsValid</c>. Two documented differences: the generated
/// <c>C_Invoice_ID</c>/<c>C_PaySchedule_ID</c> columns are getter-only, so they are written through the public
/// <see cref="PO.Set_ValueOfColumn(string, object?)"/> value layer; and the absent model's
/// <c>beforeSave</c>/<c>afterSave</c> (mark invalid on <c>DueAmt</c> change, then
/// <c>parent.validatePaySchedule()</c> + <c>saveEx</c>) are omitted — the final state is the same because
/// <see cref="ApplySchedule"/> ends with the ported <c>invoice.validatePaySchedule()</c>, which recomputes
/// <c>IsValid</c> on every row. <c>BigDecimal.divide(..., RoundingMode.HALF_UP)</c> → <see cref="Math.Round(decimal,
/// int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>; <c>MCurrency.getStdPrecision</c> →
/// <see cref="MCurrency.GetStdPrecision"/>.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>? with <c>Env.ZERO</c> -&gt;
/// <c>0m</c>; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Query.setParameters(true)</c> -&gt;
/// <c>SetParameters("Y")</c> (Java's <c>DB.setParameter</c> converts Boolean to <c>"Y"</c>/<c>"N"</c> before binding);
/// <c>IllegalArgument</c> exceptions -&gt; <see cref="AdempiereException"/>. The generated <c>C_PaymentTerm</c> flags
/// are <c>"Y"</c>/<c>"N"</c> strings where Java has boolean getters/setters.</para>
/// <para><b>SQL kept verbatim:</b> <see cref="DeleteInvoicePaySchedule"/> keeps Java's Oracle-style
/// <c>DELETE C_InvoicePaySchedule WHERE …</c> (no <c>FROM</c>), exactly as <c>MRequestProcessor.DeleteLog</c> keeps its
/// delete statement; a PostgreSQL deployment needs <c>DELETE FROM</c> (upstream Java has the same limitation).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the commented-out
/// <c>@Invalid@ @Count@</c> branch in <see cref="Validate"/> (a dead comment in the Java source as well).</para>
/// </remarks>
public class MPaymentTerm : X_C_PaymentTerm
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPaymentTerm));

    /// <summary>100.</summary>
    private const decimal HUNDRED = 100m;

    /// <summary>Payment Schedule children (substitute for <c>MPaySchedule[]</c>, see the type remarks).</summary>
    private X_C_PaySchedule[]? m_schedule;

    /// <summary>
    /// Get Payment Term by default.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Payment term.</returns>
    public static MPaymentTerm? GetPaymentTermByDefault(IDictionary<string, object?> ctx, string? trxName)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(I_C_PaymentTerm.COLUMNNAME_IsDefault).Append("=?");

        //	Java binds Boolean.TRUE; DB.setParameter stores it as "Y" (the column is CHAR(1)).
        return new Query(ctx, I_C_PaymentTerm.Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters("Y")
            .First<MPaymentTerm>();
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cPaymentTermId">C_PaymentTerm_ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaymentTerm(IDictionary<string, object?> ctx, int cPaymentTermId, string? trxName)
        : base(ctx, cPaymentTermId, trxName)
    {
        if (cPaymentTermId == 0)
        {
            AfterDelivery = "N";
            NetDays = 0;
            Discount = 0m;
            Discount2 = 0m;
            DiscountDays = 0;
            DiscountDays2 = 0;
            GraceDays = 0;
            IsDueFixed = "N";
            IsValid = "N";
        }
    } //	MPaymentTerm

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaymentTerm(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MPaymentTerm

    /// <summary>
    /// Get Payment Schedule.
    /// </summary>
    /// <param name="requery">If true re-query.</param>
    /// <returns>Array of schedule.</returns>
    /// <remarks>The returned type is <see cref="X_C_PaySchedule"/> where Java returns <c>MPaySchedule</c> — see the
    /// type remarks.</remarks>
    public X_C_PaySchedule[] GetSchedule(bool requery)
    {
        if (m_schedule is not null && !requery)
        {
            return m_schedule;
        }

        const string Sql = "SELECT * FROM C_PaySchedule WHERE C_PaymentTerm_ID=? AND IsActive='Y' ORDER BY NetDays";
        var list = new List<X_C_PaySchedule>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { C_PaymentTerm_ID }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                //	Java's MPaySchedule + ps.setParent(this); the generated row has no parent link.
                list.Add(new X_C_PaySchedule(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "getSchedule", e);
        }

        m_schedule = [.. list];
        return m_schedule;
    } //	getSchedule

    /// <summary>
    /// Validate Payment Term &amp; Schedule.
    /// </summary>
    /// <returns>Validation Message @OK@ or error.</returns>
    public string Validate()
    {
        var validMsg = Msg.ParseTranslation(GetCtx(), "@OK@");
        GetSchedule(true);
        var schedule = m_schedule ?? Array.Empty<X_C_PaySchedule>();
        if (schedule.Length == 0)
        {
            if (IsValid != "Y")
            {
                IsValid = "Y";
            }

            return validMsg;
        }

        if (schedule.Length == 1)
        {
            if (IsValid == "Y")
            {
                IsValid = "N";
            }
        }

        //	Add up
        var total = 0m;
        foreach (var line in schedule)
        {
            if (line.Percentage is { } percent)
            {
                total += percent;
            }
        }

        var valid = total.CompareTo(HUNDRED) == 0;
        if ((IsValid == "Y") != valid)
        {
            IsValid = valid ? "Y" : "N";
        }

        foreach (var line in schedule)
        {
            if ((line.IsValid == "Y") != valid)
            {
                line.IsValid = valid ? "Y" : "N";
                line.SaveEx();
            }
        }

        if (valid)
        {
            return validMsg;
        }

        var msg = "@Total@ = " + total + " - @Difference@ = " + (HUNDRED - total);
        return Msg.ParseTranslation(GetCtx(), msg);
    } //	validate

    /// <summary>
    /// Apply Payment Term to Invoice.
    /// </summary>
    /// <param name="cInvoiceId">Invoice.</param>
    /// <returns>True if payment schedule is valid.</returns>
    public bool Apply(int cInvoiceId)
    {
        var invoice = new MInvoice(GetCtx(), cInvoiceId, Get_TrxName());
        if (invoice.GetID() == 0)
        {
            Log.Log(LogLevel.Severe, "apply - Not valid C_Invoice_ID=" + cInvoiceId);
            return false;
        }

        return Apply(invoice);
    } //	apply

    /// <summary>
    /// Apply Payment Term to Invoice.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>True if payment schedule is valid.</returns>
    public bool Apply(MInvoice? invoice)
    {
        if (invoice is null || invoice.GetID() == 0)
        {
            Log.Log(LogLevel.Severe, "No valid invoice - " + invoice);
            return false;
        }

        if (IsValid != "Y")
        {
            return ApplyNoSchedule(invoice);
        }

        //
        GetSchedule(true);
        if ((m_schedule?.Length ?? 0) <= 1)
        {
            return ApplyNoSchedule(invoice);
        }

        //	only if valid
        return ApplySchedule(invoice);
    } //	apply

    /// <summary>
    /// Apply Payment Term without schedule to Invoice.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>False as no payment schedule.</returns>
    private bool ApplyNoSchedule(MInvoice invoice)
    {
        DeleteInvoicePaySchedule(invoice.C_Invoice_ID, invoice.Get_TrxName());
        //	updateInvoice
        if (invoice.C_PaymentTerm_ID != C_PaymentTerm_ID)
        {
            invoice.C_PaymentTerm_ID = C_PaymentTerm_ID;
        }

        if (invoice.IsPayScheduleValid == "Y")
        {
            invoice.setIsPayScheduleValid(false);
        }

        return false;
    } //	applyNoSchedule

    /// <summary>
    /// Apply Payment Term with schedule to Invoice.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>True if payment schedule is valid.</returns>
    private bool ApplySchedule(MInvoice invoice)
    {
        DeleteInvoicePaySchedule(invoice.C_Invoice_ID, invoice.Get_TrxName());
        //	Create Schedule
        X_C_InvoicePaySchedule? ips = null;
        var remainder = invoice.GrandTotal ?? 0m;
        var schedule = m_schedule ?? Array.Empty<X_C_PaySchedule>();
        foreach (var line in schedule)
        {
            ips = CreateInvoicePaySchedule(invoice, line);
            ips.Save(invoice.Get_TrxName());
            Log.Fine(ips.ToString());
            remainder -= ips.DueAmt ?? 0m;
        } //	for all schedules

        //	Remainder - update last
        if (remainder.CompareTo(0m) != 0 && ips is not null)
        {
            ips.DueAmt = (ips.DueAmt ?? 0m) + remainder;
            ips.Save(invoice.Get_TrxName());
            Log.Fine("Remainder=" + remainder + " - " + ips);
        }

        //	updateInvoice
        if (invoice.C_PaymentTerm_ID != C_PaymentTerm_ID)
        {
            invoice.C_PaymentTerm_ID = C_PaymentTerm_ID;
        }

        return invoice.validatePaySchedule();
    } //	applySchedule

    /// <summary>
    /// Creates one invoice pay schedule row.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <param name="paySchedule">Payment schedule.</param>
    /// <returns>The unsaved row (Java: <c>new MInvoicePaySchedule(invoice, paySchedule)</c>).</returns>
    /// <remarks>Substitute for the absent <c>MInvoicePaySchedule(MInvoice, MPaySchedule)</c> constructor; the body is
    /// the same as the Java constructor, see the type remarks.</remarks>
    private X_C_InvoicePaySchedule CreateInvoicePaySchedule(MInvoice invoice, X_C_PaySchedule paySchedule)
    {
        var ips = new X_C_InvoicePaySchedule(GetCtx(), 0, invoice.Get_TrxName());
        ips.SetClientOrg(invoice);
        //	The generated C_Invoice_ID/C_PaySchedule_ID columns are getter-only.
        ips.Set_ValueOfColumn(X_C_InvoicePaySchedule.COLUMNNAME_C_Invoice_ID, invoice.C_Invoice_ID);
        ips.Set_ValueOfColumn(X_C_InvoicePaySchedule.COLUMNNAME_C_PaySchedule_ID, paySchedule.C_PaySchedule_ID);

        //	Amounts
        var scale = MCurrency.GetStdPrecision(GetCtx(), invoice.C_Currency_ID);
        var due = invoice.GrandTotal ?? 0m;
        if (due.CompareTo(0m) == 0)
        {
            ips.DueAmt = 0m;
            ips.DiscountAmt = 0m;
            ips.IsValid = "N";
        }
        else
        {
            due = Math.Round(due * (paySchedule.Percentage ?? 0m) / HUNDRED, scale, MidpointRounding.AwayFromZero);
            ips.DueAmt = due;
            var discount = Math.Round(due * (paySchedule.Discount ?? 0m) / HUNDRED, scale,
                MidpointRounding.AwayFromZero);
            ips.DiscountAmt = discount;
            ips.IsValid = "Y";
        }

        //	Dates
        ips.DueDate = TimeUtil.AddDays(invoice.DateInvoiced, paySchedule.NetDays);
        ips.DiscountDate = TimeUtil.AddDays(invoice.DateInvoiced, paySchedule.DiscountDays);
        return ips;
    }

    /// <summary>
    /// Delete existing Invoice Payment Schedule.
    /// </summary>
    /// <param name="cInvoiceId">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    private void DeleteInvoicePaySchedule(int cInvoiceId, string? trxName)
    {
        var sql = "DELETE C_InvoicePaySchedule WHERE C_Invoice_ID=" + cInvoiceId;
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName);
        Log.Fine("C_Invoice_ID=" + cInvoiceId + " - #" + no);
    } //	deleteInvoicePaySchedule

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MPaymentTerm[");
        sb.Append(GetID()).Append("-").Append(Name)
            .Append(",Valid=").Append(IsValid == "Y")
            .Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsDueFixed == "Y")
        {
            var dd = FixMonthDay;
            if (dd < 1 || dd > 31)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Invalid@ @FixMonthDay@"));
                return false;
            }

            dd = FixMonthCutoff;
            if (dd < 1 || dd > 31)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Invalid@ @FixMonthCutoff@"));
                return false;
            }
        }

        if (NetDays < 0)
        {
            throw new AdempiereException(Msg.ParseTranslation(GetCtx(), "@NetDays@") + " " +
                                         Msg.ParseTranslation(GetCtx(), "@positive.number@"));
        }

        if (!newRecord || IsValid != "Y")
        {
            Validate();
        }

        return true;
    } //	beforeSave

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        foreach (var line in GetSchedule(true))
        {
            line.DeleteEx(true, Get_TrxName());
        }

        return true;
    }
} //	MPaymentTerm
