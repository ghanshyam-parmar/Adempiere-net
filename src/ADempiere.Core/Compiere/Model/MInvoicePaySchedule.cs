using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Invoice Payment Schedule Model.
/// Line-for-line port of <c>org.compiere.model.MInvoicePaySchedule</c> (254 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>SQL</b>: <c>DB.prepareStatement(sql, trxName)</c> plus <c>setInt</c>/<c>executeQuery</c> is the
/// ported <see cref="DB.PrepareStatement(string, string?)"/> overload with positional parameters and
/// <see cref="SqlStatement.ExecuteReader"/>; the Java <c>finally</c>-style second <c>close()</c> block collapses into the
/// <c>using</c> scope (same effect, no behaviour change).</description></item>
/// <item><description><b><c>Env.ZERO</c></b> is not a member of the ported <see cref="Env"/>, so
/// <see cref="decimal.Zero"/> is used (same value); <c>RoundingMode.HALF_UP</c> is
/// <see cref="MidpointRounding.AwayFromZero"/> through <see cref="Math.Round(decimal, int, MidpointRounding)"/>, which
/// is applied to the exact <c>due * percentage / 100</c> quotient (the Java <c>divide(..., scale, HALF_UP)</c>
/// contract).</description></item>
/// <item><description><b>Generated row</b>: <c>C_Invoice_ID</c>/<c>C_PaySchedule_ID</c> are read-only on
/// <see cref="X_C_InvoicePaySchedule"/>, so they are written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>; <c>setIsValid(boolean)</c> and <c>is_ValueChanged("DueAmt")</c>
/// become the "Y"/"N" flag setter and <see cref="PO.Is_ValueChanged(string?)"/> with the generated column constant.
/// <c>setClientOrg(invoice)</c> is the ported <see cref="PO.SetClientOrg(PO)"/>; <c>getC_Currency_ID()</c>,
/// <c>getGrandTotal()</c> and <c>getDateInvoiced()</c> are the generated <c>C_Currency_ID</c>, <c>GrandTotal</c> and
/// <c>DateInvoiced</c> properties.</description></item>
/// <item><description><b>Logger</b>: Java declares the static <c>s_log</c> and uses the inherited instance <c>PO.log</c>
/// in the lifecycle overrides; the port has no instance logger, so the same per-type static <see cref="CLogger"/> is
/// used for both.</description></item>
/// <item><description><b><c>MInvoice.validatePaySchedule()</c></b> is ported (same name, returns <see cref="bool"/>), and
/// <c>MPaySchedule</c> is ported, so the parent constructor and the after-save recalculation keep their Java
/// call chains. <c>serialVersionUID</c> does not exist in C#.</description></item>
/// </list>
/// <para>No Java member was omitted (<c>getInvoicePaySchedule</c>, the three constructors, <c>getParent</c>/<c>setParent</c>,
/// <c>toString</c>, <c>beforeSave</c> and <c>afterSave</c> are ported).</para>
/// </remarks>
public class MInvoicePaySchedule : X_C_InvoicePaySchedule
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MInvoicePaySchedule));

    /// <summary>100.</summary>
    private static readonly decimal HUNDRED = 100m;

    /// <summary>Parent.</summary>
    private MInvoice? m_parent;

    /// <summary>
    /// Get Payment Schedule of the invoice.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_Invoice_ID">invoice id (direct).</param>
    /// <param name="C_InvoicePaySchedule_ID">id (indirect).</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>array of schedule.</returns>
    public static MInvoicePaySchedule[] GetInvoicePaySchedule(IDictionary<string, object?> ctx,
        int C_Invoice_ID, int C_InvoicePaySchedule_ID, string? trxName)
    {
        var sql = "SELECT * FROM C_InvoicePaySchedule ips ";
        if (C_Invoice_ID != 0)
        {
            sql += "WHERE C_Invoice_ID=? ";
        }
        else
        {
            sql += "WHERE EXISTS (SELECT * FROM C_InvoicePaySchedule x"
                + " WHERE x.C_InvoicePaySchedule_ID=? AND ips.C_Invoice_ID=x.C_Invoice_ID) ";
        }

        sql += "ORDER BY DueDate";
        //
        var list = new List<MInvoicePaySchedule>();
        try
        {
            var parameter = C_Invoice_ID != 0 ? C_Invoice_ID : C_InvoicePaySchedule_ID;
            using var pstmt = DB.PrepareStatement(sql, [parameter], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MInvoicePaySchedule(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "getInvoicePaySchedule", e);
        }

        return list.ToArray();
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_InvoicePaySchedule_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MInvoicePaySchedule(IDictionary<string, object?> ctx, int C_InvoicePaySchedule_ID, string? trxName)
        : base(ctx, C_InvoicePaySchedule_ID, trxName)
    {
        if (C_InvoicePaySchedule_ID == 0)
        {
            //	setC_Invoice_ID (0);
            //	setDiscountAmt (Env.ZERO);
            //	setDiscountDate (new Timestamp(System.currentTimeMillis()));
            //	setDueAmt (Env.ZERO);
            //	setDueDate (new Timestamp(System.currentTimeMillis()));
            IsValid = "N";    //	setIsValid (false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MInvoicePaySchedule(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="invoice">invoice.</param>
    /// <param name="paySchedule">payment schedule.</param>
    public MInvoicePaySchedule(MInvoice invoice, MPaySchedule paySchedule)
        : base(invoice.GetCtx(), 0, invoice.Get_TrxName())
    {
        m_parent = invoice;
        SetClientOrg(invoice);
        Set_ValueOfColumn(COLUMNNAME_C_Invoice_ID, invoice.C_Invoice_ID);
        Set_ValueOfColumn(COLUMNNAME_C_PaySchedule_ID, paySchedule.C_PaySchedule_ID);

        //	Amounts
        var scale = MCurrency.GetStdPrecision(GetCtx(), invoice.C_Currency_ID);
        var due = invoice.GrandTotal ?? 0m;
        if (due.CompareTo(decimal.Zero) == 0)
        {
            DueAmt = decimal.Zero;        //	Env.ZERO
            DiscountAmt = decimal.Zero;   //	Env.ZERO
            IsValid = "N";                //	setIsValid(false)
        }
        else
        {
            due = Math.Round(due * (paySchedule.Percentage ?? 0m) / HUNDRED, scale, MidpointRounding.AwayFromZero);
            DueAmt = due;
            var discount = Math.Round(due * (paySchedule.Discount ?? 0m) / HUNDRED, scale,
                MidpointRounding.AwayFromZero);
            DiscountAmt = discount;
            IsValid = "Y";                //	setIsValid(true)
        }

        //	Dates
        DueDate = TimeUtil.AddDays(invoice.DateInvoiced, paySchedule.NetDays);
        DiscountDate = TimeUtil.AddDays(invoice.DateInvoiced, paySchedule.DiscountDays);
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent invoice.</returns>
    public MInvoice GetParent()
    {
        if (m_parent == null)
        {
            m_parent = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
        }

        return m_parent;
    }

    /// <summary>
    /// Set Parent.
    /// </summary>
    /// <param name="parent">parent invoice.</param>
    public void SetParent(MInvoice parent)
    {
        m_parent = parent;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MInvoicePaySchedule[");
        sb.Append(GetID()).Append("-Due=" + DueDate + "/" + DueAmt)
            .Append(";Discount=").Append(DiscountDate + "/" + DiscountAmt)
            .Append("]");
        return sb.ToString();
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Is_ValueChanged(COLUMNNAME_DueAmt))
        {
            s_log.Fine("beforeSave");
            IsValid = "N";    //	setIsValid (false)
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (Is_ValueChanged(COLUMNNAME_DueAmt))
        {
            s_log.Fine("afterSave");
            GetParent();
            m_parent!.validatePaySchedule();
            m_parent.SaveEx();
        }

        return success;
    }
}
