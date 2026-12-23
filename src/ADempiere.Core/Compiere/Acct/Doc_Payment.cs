using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Payment Documents.
/// <para>Table: C_Payment (335); Document Types: ARP, APP.</para>
/// Port of <c>org.compiere.acct.Doc_Payment</c> (<c>Doc_Payment.java</c>, 197 lines).
/// </summary>
/// <remarks>
/// <para>Staged by the accounting-posting batch: <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Acct/Post/**</c> from compilation until the batch is integrated; the file is written against the
/// peers and is not built yet.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> -&gt;
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c>; <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>.</description></item>
/// <item><description>Flag columns are <c>"Y"</c>/<c>"N"</c> strings, so Java's <c>isPrepayment()</c> /
/// <c>isUnidentifiedPayment()</c> become <c>IsPrepayment == "Y"</c> / <c>IsUnidentifiedPayment == "Y"</c> on the
/// generated <see cref="X_C_Payment"/> properties (the Java methods are generated getters there).</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/>; on an unknown document type the
/// Java code sets the fact to <c>null</c> and still adds it, which is written as <c>fact = null!</c> plus a plain
/// <c>facts.Add(fact)</c> (the posting engine maps a null Fact to STATUS_Error).</description></item>
/// <item><description><c>MBankAccount.get(ctx, id).getAD_Org_ID()</c>: <c>MBankAccount</c> is not ported, so
/// <see cref="GetBank_Org_ID"/> reads the organization through the generated <see cref="X_C_BankAccount"/>
/// persistent object (a plain column read - no invented class).</description></item>
/// <item><description><c>MCharge.getAccount(chargeId, as, amount)</c> -&gt; <c>MCharge.GetAccount(int, MAcctSchema?,
/// decimal?)</c> (returns <see cref="MAccount"/>?).</description></item>
/// </list>
/// <para>Base members relied on (<c>Compiere.Acct.Doc</c>; verified against the <c>Doc.cs</c>/<c>Doc.PartB.cs</c> on disk):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>;
/// <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>.</description></item>
/// <item><description><c>MAcctSchema[]</c> ctor argument; <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>,
/// <c>Get_ID()</c>, <c>GetAD_Client_ID()</c>, <c>GetDocumentType()</c>, <c>GetC_Currency_ID()</c>,
/// <c>GetC_Charge_ID()</c>, <c>GetAmount()</c>, <c>SetAmount(int, decimal?)</c>, <c>SetDateDoc(DateTime?)</c>,
/// <c>GetAccount(int, MAcctSchema)</c>.</description></item>
/// <item><description><c>protected string? p_Error</c>; <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>AMTTYPE_Gross</c>, <c>DOCTYPE_ARReceipt</c>, <c>DOCTYPE_APPayment</c>,
/// <c>ACCTTYPE_BankInTransit</c>, <c>ACCTTYPE_C_Prepayment</c>, <c>ACCTTYPE_V_Prepayment</c>,
/// <c>ACCTTYPE_BankUnidentified</c>, <c>ACCTTYPE_UnallocatedCash</c>, <c>ACCTTYPE_PaymentSelect</c>
/// (Java names kept, as the port keeps constant names).</description></item>
/// </list>
/// <para>Peer members relied on:</para>
/// <list type="bullet">
/// <item><description><c>Fact(Doc doc, MAcctSchema acctSchema, string postingType)</c>;
/// <c>FactLine? CreateLine(DocLine? docLine, MAccount? account, int cCurrencyId, decimal? debitAmt,
/// decimal? creditAmt)</c>; <c>POST_Actual</c>.</description></item>
/// <item><description><c>FactLine.SetAD_Org_ID(int)</c> (Java's inherited generated <c>setAD_Org_ID</c>; the generated
/// C# property is getter-only, so the peer is expected to expose the setter method).</description></item>
/// </list>
/// </remarks>
public class Doc_Payment : Doc
{
    /// <summary>Creates the posting document for a C_Payment record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the C_Payment row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Payment(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(MPayment), rs, null, trxName)
    {
    }

    /// <summary>Tender Type.</summary>
    private string? tenderType;

    /// <summary>Prepayment.</summary>
    private bool prepayment;

    /// <summary>Unidentified.</summary>
    private bool unidentified;

    /// <summary>Bank Account.</summary>
    private int bankAccountId;

    /// <inheritdoc />
    protected override string? LoadDocumentDetails()
    {
        var pay = (MPayment)GetPO();
        SetDateDoc(pay.DateTrx);
        tenderType = pay.TenderType;
        prepayment = pay.IsPrepayment == "Y";
        unidentified = pay.IsUnidentifiedPayment == "Y";
        bankAccountId = pay.C_BankAccount_ID;
        //	Amount
        SetAmount(Doc.AMTTYPE_Gross, pay.PayAmt);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Get Source Currency Balance - always zero.
    /// </summary>
    /// <returns>Zero (always balanced).</returns>
    public override decimal GetBalance() => 0m; //	Env.ZERO

    /// <summary>
    /// Create Facts (the accounting logic) for ARP, APP.
    /// <code>
    /// ARP
    ///     BankInTransit   DR
    ///     UnallocatedCash         CR
    ///     or Charge/C_Prepayment
    /// APP
    ///     PaymentSelect   DR
    ///     or Charge/V_Prepayment
    ///     BankInTransit           CR
    /// CashBankTransfer
    ///     -
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        //  create Fact Header
        Fact fact = new Fact(this, as_, Fact.POST_Actual);
        //	Cash Transfer
        if ("X".Equals(tenderType) && !MSysConfig.GetBooleanValue("CASH_AS_PAYMENT", true, GetAD_Client_ID()))
        {
            return [fact];
        }

        var adOrgId = GetBank_Org_ID(); //	Bank Account Org
        if (Doc.DOCTYPE_ARReceipt.Equals(GetDocumentType()))
        {
            //	Asset
            var fl = fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_BankInTransit, as_),
                GetC_Currency_ID(), GetAmount(), null);
            if (fl != null && adOrgId != 0)
            {
                fl.SetAD_Org_ID(adOrgId);
            }

            //
            MAccount? acct;
            if (GetC_Charge_ID() != 0)
            {
                acct = MCharge.GetAccount(GetC_Charge_ID(), as_, GetAmount());
            }
            else if (prepayment)
            {
                acct = GetAccount(Doc.ACCTTYPE_C_Prepayment, as_);
            }
            else if (unidentified)
            {
                acct = GetAccount(Doc.ACCTTYPE_BankUnidentified, as_);
            }
            else
            {
                acct = GetAccount(Doc.ACCTTYPE_UnallocatedCash, as_);
            }

            fl = fact.CreateLine(null, acct,
                GetC_Currency_ID(), null, GetAmount());
            if (fl != null && adOrgId != 0
                && GetC_Charge_ID() == 0) //	don't overwrite charge
            {
                fl.SetAD_Org_ID(adOrgId);
            }
        }
        //  APP
        else if (Doc.DOCTYPE_APPayment.Equals(GetDocumentType()))
        {
            MAccount? acct;
            if (GetC_Charge_ID() != 0)
            {
                acct = MCharge.GetAccount(GetC_Charge_ID(), as_, GetAmount());
            }
            else if (prepayment)
            {
                acct = GetAccount(Doc.ACCTTYPE_V_Prepayment, as_);
            }
            else if (unidentified)
            {
                acct = GetAccount(Doc.ACCTTYPE_BankUnidentified, as_);
            }
            else
            {
                acct = GetAccount(Doc.ACCTTYPE_PaymentSelect, as_);
            }

            var fl = fact.CreateLine(null, acct,
                GetC_Currency_ID(), GetAmount(), null);
            if (fl != null && adOrgId != 0
                && GetC_Charge_ID() == 0) //	don't overwrite charge
            {
                fl.SetAD_Org_ID(adOrgId);
            }

            //	Asset
            fl = fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_BankInTransit, as_),
                GetC_Currency_ID(), null, GetAmount());
            if (fl != null && adOrgId != 0)
            {
                fl.SetAD_Org_ID(adOrgId);
            }
        }
        else
        {
            p_Error = "DocumentType unknown: " + GetDocumentType();
            log.Log(LogLevel.Severe, p_Error!);
            fact = null!; //	Java sets the fact to null; the caller treats a null Fact as STATUS_Error
        }

        //
        var facts = new List<Fact>();
        facts.Add(fact);
        return facts;
    } //	createFact

    /// <summary>
    /// Get AD_Org_ID from Bank Account.
    /// </summary>
    /// <returns>AD_Org_ID or 0.</returns>
    private int GetBank_Org_ID()
    {
        if (bankAccountId == 0)
        {
            return 0;
        }

        //
        var ba = new X_C_BankAccount(GetCtx(), bankAccountId, GetTrxName());
        return ba.AD_Org_ID;
    } //	getBank_Org_ID
} //	Doc_Payment
