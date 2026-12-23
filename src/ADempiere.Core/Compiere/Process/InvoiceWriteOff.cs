using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Write-off Open Invoices.
/// Line-for-line port of <c>org.compiere.process.InvoiceWriteOff</c> (317 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions (port-wide conventions):</b></para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>List&lt;Object&gt;</c> → <see cref="List{T}"/> of <see cref="object"/>?.</item>
/// <item><c>PreparedStatement</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>; the Java
/// <c>DB.setParameters(pstmt, parameters)</c> binds the same positional list at prepare time, the substitution the
/// ported <see cref="SvrProcess"/> and the model classes use. <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// the JDBC-typed reads (<c>getInt</c>/<c>getString</c>/<c>getTimestamp</c>/<c>getBigDecimal</c>) are the ported
/// <see cref="JdbcRead"/> accessors, which keep JDBC's NULL coercion.</item>
/// <item><c>Env.ZERO</c> → <c>0m</c>; <c>BigDecimal.signum() == 0</c> → comparison with <c>0m</c>;
/// <c>BigDecimal.abs()</c> → <see cref="Math.Abs(decimal)"/>; <c>negate()</c> → unary minus.</item>
/// <item><c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>log.info</c>/<c>log.finer</c> →
/// <see cref="CLogger.Info"/>/<see cref="CLogger.Finer"/>; <c>addLog(...)</c> → <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>.</item>
/// <item><c>DocAction.ACTION_Complete</c> → <see cref="DocAction.ACTION_Complete"/>; the Java <c>processIt(...)</c> is the
/// ported <c>ProcessIt(string)</c> of <c>MAllocationHdr</c>/<c>MPayment</c>.</item>
/// <item>The generated setters of the C# domain rows are properties, so <c>setDateTrx</c>/<c>setDateAcct</c>/
/// <c>setDescription</c>/<c>setC_BPartner_ID</c>/<c>setC_Currency_ID</c>/<c>setTenderType</c> become the corresponding
/// generated properties, and <c>setIsReceipt(true)</c> becomes the <c>"Y"</c> flag assignment (flags are stored as
/// <c>"Y"</c>/<c>"N"</c> strings throughout the port).</item>
/// <item><c>setAD_Org_ID(...)</c> on the allocation header and the payment: the generated C# <c>AD_Org_ID</c> property is
/// getter-only for those rows, so the column is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> — the
/// public equivalent of the Java generated setter (the same substitution <c>AllocationAuto</c>/<c>DunningRunCreate</c>
/// document for the same columns).</item>
/// <item><c>getName()</c>/<c>getProcessInfo().getTitle()</c> → <c>GetName()</c>/<c>GetProcessInfo().GetTitle()</c>.
/// Java's <c>String + null</c> renders <c>"null"</c>; C# string concatenation renders the empty string. This can only
/// differ in the diagnostic log line and in the document description, exactly where Java would print/receive
/// <c>"null"</c>; the same note applies to the <c>Timestamp.toString()</c>/<c>DateTime.ToString()</c> text of that log
/// line and to <c>Boolean.toString()</c> (<c>true</c>/<c>false</c> in Java, <c>True</c>/<c>False</c> here).</item>
/// <item>Java's checked <c>Exception</c> has no counterpart; the <c>catch</c> blocks catch <see cref="Exception"/>, as
/// the port does everywhere.</item>
/// </list>
/// <para><b>Folded generated parent:</b> the Java class extends the generated <c>InvoiceWriteOffAbstract</c> (261 lines),
/// which is not on disk as a C# type. As with the sibling port <c>InvoiceGenerate</c>, its parameter-name constants,
/// fields, getters and <c>prepare()</c> body are folded into this class, and <see cref="Prepare"/> reads the same
/// parameters with the ported <c>GetParameterAs*</c>/<c>GetParameterToAs*</c> accessors of <see cref="SvrProcess"/>.
/// The generated setters that the Java class never calls, and the <c>getProcessId</c>/<c>getProcessValue</c>/
/// <c>getProcessName</c> helpers (no caller in either file), are omitted because unused.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization) and the second, defensive
/// <c>try { pstmt.close(); }</c> block in <c>doIt</c> (the C# <c>using</c> declaration disposes the statement exactly
/// once, so the double-close guard has no counterpart).</para>
/// </remarks>
public class InvoiceWriteOff : SvrProcess
{
    /// <summary>AP only (Java <c>ONLY_AP</c>).</summary>
    private const string ONLY_AP = "P";

    /// <summary>AR only (Java <c>ONLY_AR</c>).</summary>
    private const string ONLY_AR = "R";

    /// <summary>Parameter name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter name for Business Partner Group.</summary>
    private const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter name for Invoice.</summary>
    private const string C_INVOICE_ID = "C_Invoice_ID";

    /// <summary>Parameter name for Collection Status.</summary>
    private const string INVOICECOLLECTIONTYPE = "InvoiceCollectionType";

    /// <summary>Parameter name for Dunning Level.</summary>
    private const string C_DUNNINGLEVEL_ID = "C_DunningLevel_ID";

    /// <summary>Parameter name for Maximum write-off per Invoice.</summary>
    private const string MAXINVWRITEOFFAMT = "MaxInvWriteOffAmt";

    /// <summary>Parameter name for AP - AR.</summary>
    private const string APAR = "APAR";

    /// <summary>Parameter name for Date Invoiced.</summary>
    private const string DATEINVOICED = "DateInvoiced";

    /// <summary>Parameter name for Simulation.</summary>
    private const string ISSIMULATION = "IsSimulation";

    /// <summary>Parameter name for Create Payment.</summary>
    private const string CREATEPAYMENT = "CreatePayment";

    /// <summary>Parameter name for Account Date.</summary>
    private const string DATEACCT = "DateAcct";

    /// <summary>Parameter name for Bank Account.</summary>
    private const string C_BANKACCOUNT_ID = "C_BankAccount_ID";

    /// <summary>Allocation Header.</summary>
    private MAllocationHdr? allocation;

    /// <summary>Payment.</summary>
    private MPayment? payment;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Invoice.</summary>
    private int invoiceId;

    /// <summary>Parameter Value for Collection Status.</summary>
    private string? invoiceCollectionType;

    /// <summary>Parameter Value for Dunning Level.</summary>
    private int dunningLevelId;

    /// <summary>Parameter Value for Maximum write-off per Invoice.</summary>
    private decimal? maxInvWriteOffAmt;

    /// <summary>Parameter Value for AP - AR.</summary>
    private string? aPAR;

    /// <summary>Parameter Value for Date Invoiced.</summary>
    private DateTime? dateInvoiced;

    /// <summary>Parameter Value for Date Invoiced(To).</summary>
    private DateTime? dateInvoicedTo;

    /// <summary>Parameter Value for Simulation.</summary>
    private bool isSimulation;

    /// <summary>Parameter Value for Create Payment.</summary>
    private bool isCreatePayment;

    /// <summary>Parameter Value for Account Date.</summary>
    private DateTime? dateAcct;

    /// <summary>Parameter Value for Bank Account.</summary>
    private int bankAccountId;

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization.</returns>
    private int GetOrgId() => orgId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    /// <returns>Business partner.</returns>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Getter Parameter Value for Business Partner Group.</summary>
    /// <returns>Business partner group.</returns>
    private int GetBPGroupId() => bPGroupId;

    /// <summary>Getter Parameter Value for Invoice.</summary>
    /// <returns>Invoice.</returns>
    private int GetInvoiceId() => invoiceId;

    /// <summary>Getter Parameter Value for Collection Status.</summary>
    /// <returns>Collection status.</returns>
    private string? GetInvoiceCollectionType() => invoiceCollectionType;

    /// <summary>Getter Parameter Value for Dunning Level.</summary>
    /// <returns>Dunning level.</returns>
    private int GetDunningLevelId() => dunningLevelId;

    /// <summary>Getter Parameter Value for Maximum write-off per Invoice.</summary>
    /// <returns>Maximum write-off amount.</returns>
    private decimal? GetMaxInvWriteOffAmt() => maxInvWriteOffAmt;

    /// <summary>Getter Parameter Value for AP - AR.</summary>
    /// <returns>AP - AR.</returns>
    private string? GetAPAR() => aPAR;

    /// <summary>Getter Parameter Value for Date Invoiced.</summary>
    /// <returns>Date invoiced.</returns>
    private DateTime? GetDateInvoiced() => dateInvoiced;

    /// <summary>Getter Parameter Value for Date Invoiced(To).</summary>
    /// <returns>Date invoiced to.</returns>
    private DateTime? GetDateInvoicedTo() => dateInvoicedTo;

    /// <summary>Getter Parameter Value for Simulation.</summary>
    /// <returns>Simulation.</returns>
    private bool IsSimulation() => isSimulation;

    /// <summary>Getter Parameter Value for Create Payment.</summary>
    /// <returns>Create payment.</returns>
    private bool IsCreatePayment() => isCreatePayment;

    /// <summary>Getter Parameter Value for Account Date.</summary>
    /// <returns>Account date.</returns>
    private DateTime? GetDateAcct() => dateAcct;

    /// <summary>Getter Parameter Value for Bank Account.</summary>
    /// <returns>Bank account.</returns>
    private int GetBankAccountId() => bankAccountId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    /// <remarks>Java's <c>prepare()</c> only calls <c>super.prepare()</c>; the folded generated parent provides the body,
    /// see the type remarks.</remarks>
    protected override void Prepare()
    {
        orgId = GetParameterAsInt(AD_ORG_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        invoiceId = GetParameterAsInt(C_INVOICE_ID);
        invoiceCollectionType = GetParameterAsString(INVOICECOLLECTIONTYPE);
        dunningLevelId = GetParameterAsInt(C_DUNNINGLEVEL_ID);
        maxInvWriteOffAmt = GetParameterAsBigDecimal(MAXINVWRITEOFFAMT);
        aPAR = GetParameterAsString(APAR);
        dateInvoiced = GetParameterAsTimestamp(DATEINVOICED);
        dateInvoicedTo = GetParameterToAsTimestamp(DATEINVOICED);
        isSimulation = GetParameterAsBoolean(ISSIMULATION);
        isCreatePayment = GetParameterAsBoolean(CREATEPAYMENT);
        dateAcct = GetParameterAsTimestamp(DATEACCT);
        bankAccountId = GetParameterAsInt(C_BANKACCOUNT_ID);
    }	//	prepare

    /// <summary>
    /// Execute.
    /// </summary>
    /// <returns>Info message.</returns>
    protected override string? DoIt()
    {
        var parameters = new List<object?>();
        log.Info("C_BPartner_ID=" + GetBPartnerId()
                                          + ", C_BP_Group_ID=" + GetBPGroupId()
                                          + ", C_Invoice_ID=" + GetInvoiceId()
                                          + ", InvoiceCollectionType=" + GetInvoiceCollectionType()
                                          + ", C_DunningLevel_ID=" + GetDunningLevelId()
                                          + "; APAR=" + GetAPAR()
                                          + ", " + GetDateInvoiced() + " - " + GetDateInvoicedTo()
                                          + "; CreatePayment=" + IsCreatePayment()
                                          + ", C_BankAccount_ID=" + GetBankAccountId());

        var sql = new StringBuilder(
            "SELECT C_Invoice_ID,DocumentNo,DateInvoiced,"
            + " C_Currency_ID,GrandTotal, invoiceOpen(C_Invoice_ID, 0) AS OpenAmt "
            + "FROM C_Invoice WHERE ");

        if (GetOrgId() > 0)
        {
            sql.Append("AD_Org_ID=? AND ");
            parameters.Add(GetOrgId());
        }

        if (GetInvoiceId() > 0)
        {
            sql.Append("C_Invoice_ID=? AND ");
            parameters.Add(GetInvoiceId());
        }
        else
        {
            if (GetBPartnerId() > 0)
            {
                sql.Append("C_BPartner_ID=? AND ");
                parameters.Add(GetBPartnerId());
            }
            else if (GetBPGroupId() > 0)
            {
                sql.Append("EXISTS (SELECT * FROM C_BPartner bp WHERE C_Invoice.C_BPartner_ID=bp.C_BPartner_ID AND bp.C_BP_Group_ID=?) AND ");
                parameters.Add(GetBPGroupId());
            }
            //
            if (ONLY_AR == GetAPAR())
            {
                sql.Append("IsSOTrx=? AND ");
                parameters.Add("Y");
            }
            else if (ONLY_AP == GetAPAR())
            {
                sql.Append("IsSOTrx=? AND ");
                parameters.Add("N");
            }

            if (GetInvoiceCollectionType() is not null)
            {
                sql.Append(" InvoiceCollectionType=? AND ");
                parameters.Add(GetInvoiceCollectionType());
            }

            if (GetDunningLevelId() > 0)
            {
                sql.Append(" C_DunningLevel_ID=? AND ");
                parameters.Add(GetDunningLevelId());
            }
            //
            if (GetDateInvoiced() is DateTime invoicedFrom && GetDateInvoicedTo() is DateTime invoicedTo)
            {
                sql.Append(" TRUNC(DateInvoiced, 'DD') BETWEEN ")
                    .Append(DB.To_Date(invoicedFrom, true))
                    .Append(" AND ")
                    .Append(DB.To_Date(invoicedTo, true))
                    .Append(" AND ");
            }
            else if (GetDateInvoiced() is DateTime invoicedFromOnly)
            {
                sql.Append(" TRUNC(DateInvoiced, 'DD') >= ")
                    .Append(DB.To_Date(invoicedFromOnly, true))
                    .Append(" AND ");
            }
            else if (GetDateInvoicedTo() is DateTime invoicedToOnly)
            {
                sql.Append("  TRUNC(DateInvoiced, 'DD') <= ")
                    .Append(DB.To_Date(invoicedToOnly, true))
                    .Append(" AND ");
            }
        }
        sql.Append(" IsPaid='N' ORDER BY C_Currency_ID, C_BPartner_ID, DateInvoiced");

        var finalSql = MRole.GetDefault(GetCtx(), false).AddAccessSQL(sql.ToString(), "C_Invoice",
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        log.Finer(finalSql);
        //
        var counter = 0;
        try
        {
            using var preparedStatement = DB.PrepareStatement(finalSql, parameters, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                if (WriteOff(JdbcRead.GetInt(resultSet, 0), JdbcRead.GetString(resultSet, 1),
                        JdbcRead.GetTimestamp(resultSet, 2), JdbcRead.GetInt(resultSet, 3),
                        JdbcRead.GetDecimal(resultSet, 5)))
                {
                    counter++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        //	Java's second try/catch only closed the statement a second time; the using declarations above do that once.
        //	final
        ProcessPayment();
        ProcessAllocation();
        return "#" + counter;
    }	//	doIt

    /// <summary>
    /// Write Off.
    /// </summary>
    /// <param name="invoiceId">Invoice.</param>
    /// <param name="documentNo">Document number.</param>
    /// <param name="dateInvoiced">Date invoiced.</param>
    /// <param name="currencyId">Currency.</param>
    /// <param name="openAmt">Open amount.</param>
    /// <returns><see langword="true"/> if written off.</returns>
    private bool WriteOff(int invoiceId, string? documentNo, DateTime? dateInvoiced,
        int currencyId, decimal? openAmt)
    {
        //	Nothing to do
        if (openAmt is not decimal amount)
        {
            return false;
        }

        if (amount == 0m)
        {
            return false;
        }

        if (Math.Abs(amount) >= (GetMaxInvWriteOffAmt() ?? 0m))
        {
            return false;
        }
        //
        if (IsSimulation())
        {
            AddLog("@IsSimulation@");
            AddLog(invoiceId, dateInvoiced, amount, documentNo);
            return true;
        }

        //	Invoice
        var invoice = new MInvoice(GetCtx(), invoiceId, Get_TrxName());
        if (!invoice.isSOTrx())
        {
            amount = -amount;
        }

        //	Allocation
        if (allocation is null || currencyId != allocation.C_Currency_ID)
        {
            ProcessAllocation();
            allocation = new MAllocationHdr(GetCtx(), true,
                GetDateAcct(), currencyId,
                GetProcessInfo().GetTitle() + " #" + GetAD_PInstance_ID(), Get_TrxName());
            allocation.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, invoice.AD_Org_ID);
            if (!allocation.Save())
            {
                log.Log(LogLevel.Severe, "Cannot create allocation header");
                return false;
            }
        }
        //	Payment
        if (IsCreatePayment()
            && (payment is null
                || invoice.C_BPartner_ID != payment.C_BPartner_ID
                || currencyId != payment.C_Currency_ID))
        {
            ProcessPayment();
            payment = new MPayment(GetCtx(), 0, Get_TrxName());
            payment.Set_ValueOfColumn(X_C_Payment.COLUMNNAME_AD_Org_ID, invoice.AD_Org_ID);
            payment.SetC_BankAccount_ID(GetBankAccountId());
            payment.TenderType = MPayment.TENDERTYPE_Check;
            payment.DateTrx = GetDateAcct();
            payment.DateAcct = GetDateAcct();
            payment.Description = GetProcessInfo().GetTitle() + " #" + GetAD_PInstance_ID();
            payment.C_BPartner_ID = invoice.C_BPartner_ID;
            payment.IsReceipt = "Y";	//	payments are negative
            payment.C_Currency_ID = currencyId;
            if (!payment.Save())
            {
                log.Log(LogLevel.Severe, "Cannot create payment");
                return false;
            }
        }

        //	Line
        MAllocationLine allocationLine;
        if (IsCreatePayment())
        {
            allocationLine = new MAllocationLine(allocation!, amount,
                0m, 0m, 0m);
            //	Java dereferences the payment here; it was created above when isCreatePayment() is true.
            var currentPayment = payment!;
            currentPayment.SetPayAmt((currentPayment.PayAmt ?? 0m) + amount);
            allocationLine.SetC_Payment_ID(currentPayment.C_Payment_ID);
        }
        else
        {
            allocationLine = new MAllocationLine(allocation!, 0m,
                0m, amount, 0m);
        }

        allocationLine.SetC_Invoice_ID(invoiceId);
        if (allocationLine.Save())
        {
            AddLog(invoiceId, dateInvoiced, amount, documentNo);
            return true;
        }
        //	Error
        log.Log(LogLevel.Severe, "Cannot create allocation line for C_Invoice_ID=" + invoiceId);
        return false;
    }	//	writeOff

    /// <summary>
    /// Process Allocation.
    /// </summary>
    /// <returns><see langword="true"/> if processed.</returns>
    private bool ProcessAllocation()
    {
        if (allocation is null)
        {
            return true;
        }

        ProcessPayment();
        //	Process It
        if (allocation.ProcessIt(DocAction.ACTION_Complete) && allocation.Save())
        {
            allocation = null;
            return true;
        }
        //
        allocation = null;
        return false;
    }	//	processAllocation

    /// <summary>
    /// Process Payment.
    /// </summary>
    /// <returns><see langword="true"/> if processed.</returns>
    private bool ProcessPayment()
    {
        if (payment is null)
        {
            return true;
        }

        //	Process It
        if (payment.ProcessIt(DocAction.ACTION_Complete) && payment.Save())
        {
            payment = null;
            return true;
        }
        //
        payment = null;
        return false;
    }	//	processPayment
}	//	InvoiceWriteOff
