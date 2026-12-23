using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank Statement Line Model.
/// Line-for-line port of <c>org.compiere.model.MBankStatementLine</c> (371 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage9</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage9/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>I_ZERO</c> -&gt; <c>0</c>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>;
/// <c>DB.getSQLValue</c> -&gt; <see cref="DB.GetSQLValue(string?, string, object?[])"/>;
/// <c>DB.executeUpdate</c> -&gt; <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>;
/// <c>RoundingMode.HALF_UP</c> -&gt; <see cref="MidpointRounding.AwayFromZero"/> through
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_BankStatementLine"/> cannot be edited):</para>
/// <list type="bullet">
/// <item><description>Java overrides the generated setter <c>setStatementLineDate(Timestamp)</c> so that the valuta and
/// accounting dates follow. C# property setters are not virtual, so the override is exposed as
/// <see cref="SetStatementLineDate"/> (same three assignments, same order) and every internal call site uses it. Java's
/// commented-out defaults of the standard constructor stay commented out.</description></item>
/// <item><description>The generated <c>C_BankStatement_ID</c> is getter-only in the port, so Java's generated
/// <c>setC_BankStatement_ID</c> is written through the protected <see cref="PO.Set_Value(string, object?)"/> on this
/// instance. Flags are the <c>"Y"</c>/<c>"N"</c> strings; <c>setIsReversal(false)</c> is <c>IsReversal = "N"</c>.</description></item>
/// <item><description>The Java generated reference-list constants are not emitted by the C# generator; no such constant
/// is needed here.</description></item>
/// </list>
/// <para><b>Absent dependencies — documented substitutions:</b></para>
/// <list type="bullet">
/// <item><description><c>MBankAccount</c> is not ported. <c>MBankAccount.get(ctx, id)</c> is replaced by
/// <see cref="GetBankAccount"/>, which loads the same <c>C_BankAccount</c> row through <see cref="Query"/> as the
/// generated <see cref="X_C_BankAccount"/> (null when the row does not exist — exactly the condition Java's
/// <c>account == null</c> tests). The model cache is not reproduced. The bank-account currency/precision columns used
/// by <c>setPayment</c> (<c>C_Currency_ID</c>) are on the generated row; Java's
/// <c>currency.getStdPrecision()</c> maps to the generated <see cref="X_C_Currency.StdPrecision"/> property because the
/// ported <see cref="MCurrency"/> only exposes the static <c>GetStdPrecision(ctx, id)</c>.</description></item>
/// <item><description><c>MCurrency.get(ctx, id)</c> -&gt; <see cref="MCurrency.Get(IDictionary{string,object?}, int)"/>
/// (the ported non-null overload) and <c>currency.getISO_Code()</c> -&gt; the generated <c>ISO_Code</c> property.</description></item>
/// <item><description><c>Optional.ofNullable(MConversionRate.getRate(...)).orElseThrow(...)</c> -&gt; the ported
/// <see cref="MConversionRate.GetRate(int, int, DateTime?, int, int, int)"/> returning <see cref="decimal"/>? combined
/// with the null-coalescing throw operator, i.e. the same <see cref="AdempiereException"/> with the same message.</description></item>
/// <item><description><c>AtomicReference&lt;BigDecimal&gt;.updateAndGet(...)</c> -&gt; a plain <see cref="decimal"/>
/// local (same value, no concurrency in the Java body).</description></item>
/// <item><description><c>DisplayType.getDateFormat(DisplayType.Date).format(ConversionDate)</c> needs a non-null
/// timestamp; Java throws <c>NullPointerException</c> on a null statement date, the port renders the empty string
/// instead of crashing (the statement date is set by every constructor, so the branch is unreachable in practice).</description></item>
/// <item><description><c>Optional.ofNullable(getDescription())</c> in <c>beforeSave</c> is written as a
/// <see langword="null"/>-check on the <c>Description</c> property, keeping Java's concatenation order and its
/// "duplicate document info" result verbatim. <c>MBPartner.get(ctx, id)</c> is the ported method; <c>getValue</c>/
/// <c>getName</c> are the generated <c>Value</c>/<c>Name</c> properties. <c>MPayment.getDocumentInfo()</c> and
/// <c>MInvoice.getDocumentInfo()</c>/<c>getOpenAmt()</c> exist in the ported document models.</description></item>
/// <item><description><c>BigDecimal.signum()</c> is a comparison against zero; <c>getChargeAmt()</c>/<c>getTrxAmt()</c>/
/// <c>getInterestAmt()</c> are nullable decimals in the port, so they are read with <c>?? 0m</c> where Java's
/// <c>signum()</c> would raise a <c>NullPointerException</c> on a null amount.</description></item>
/// </list>
/// <para><b>Java bug preserved</b>: the "Un-link Payment if TrxAmt is zero" block (teo_sarca BF [ 1896880 ]) writes
/// <c>setC_Invoice_ID(I_ZERO)</c>, not <c>setC_Payment_ID</c>; the port keeps <c>C_Invoice_ID = 0</c> with that
/// comment.</para>
/// <para><b>Rebase note</b>: <c>MBankStatement</c> currently returns/creates the generated
/// <see cref="X_C_BankStatementLine"/> for <c>getLines</c>/<c>addDescription</c> and omits <c>addPayment(MBankStatementLine)</c>
/// as a documented gap, and <c>MPayment.getBankStatementLine</c> returns the generated row. With this model ported those
/// members can be rebased onto <see cref="MBankStatementLine"/>; the persisted columns do not change. The already
/// compiled callers were not edited by this port.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in the port).</para>
/// </remarks>
public class MBankStatementLine : X_C_BankStatementLine
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MBankStatementLine));

    /// <summary>Parent.</summary>
    private MBankStatement? m_parent;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_BankStatementLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementLine(IDictionary<string, object?> ctx, int C_BankStatementLine_ID, string? trxName)
        : base(ctx, C_BankStatementLine_ID, trxName)
    {
        if (C_BankStatementLine_ID == 0)
        {
            //	setC_BankStatement_ID (0);		//	Parent
            //	setC_Charge_ID (0);
            //	setC_Currency_ID (0);	//	Bank Acct Currency
            //	setLine (0);	// @SQL=SELECT NVL(MAX(Line),0)+10 ...
            StmtAmt = 0m; //	setStmtAmt(Env.ZERO)
            TrxAmt = 0m; //	setTrxAmt(Env.ZERO)
            InterestAmt = 0m; //	setInterestAmt(Env.ZERO)
            ChargeAmt = 0m; //	setChargeAmt(Env.ZERO)
            IsReversal = "N"; //	setIsReversal(false)
            //	setValutaDate (new Timestamp(System.currentTimeMillis()));	// @StatementDate@
            //	setDateAcct (new Timestamp(System.currentTimeMillis()));	// @StatementDate@
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="statement">bank statement that the line is part of.</param>
    public MBankStatementLine(MBankStatement statement)
        : this(statement.GetCtx(), 0, statement.Get_TrxName())
    {
        SetClientOrg(statement);
        Set_Value(COLUMNNAME_C_BankStatement_ID, statement.C_BankStatement_ID);
        SetStatementLineDate(statement.StatementDate);
    }

    /// <summary>
    /// Create from import.
    /// </summary>
    /// <param name="statement">bank statement that the line is part of.</param>
    /// <param name="imp">import row (Java <c>X_I_BankStatement</c>).</param>
    /// <param name="lineNo">line number.</param>
    /// <exception cref="AdempiereException">The bank account of the statement does not exist.</exception>
    public MBankStatementLine(MBankStatement statement, X_I_BankStatement imp, int lineNo)
        : this(statement)
    {
        //	Parent values
        var account = GetBankAccount(GetCtx(), statement.C_BankAccount_ID);
        if (account is null)
        {
            throw new AdempiereException("@C_BankAccount_ID@ @NotFound@");
        }

        //	set import values
        ReferenceNo = imp.ReferenceNo;
        Description = imp.LineDescription;
        SetStatementLineDate(imp.StatementLineDate);
        DateAcct = imp.StatementLineDate;
        if (imp.ValutaDate is not null)
        {
            ValutaDate = imp.ValutaDate;
        }

        IsReversal = imp.IsReversal == "Y" ? "Y" : "N"; //	imp.isReversal()
        if (imp.C_Currency_ID != 0)
        {
            C_Currency_ID = imp.C_Currency_ID;
        }
        else
        {
            C_Currency_ID = account.C_Currency_ID;
        }

        TrxAmt = imp.TrxAmt;
        StmtAmt = imp.StmtAmt;
        if (imp.C_Charge_ID != 0)
        {
            C_Charge_ID = imp.C_Charge_ID;
        }

        InterestAmt = imp.InterestAmt;
        ChargeAmt = imp.ChargeAmt;
        Memo = imp.Memo;
        if (imp.C_Payment_ID != 0)
        {
            C_Payment_ID = imp.C_Payment_ID;
        }

        //	Copy statement line reference data
        EftTrxID = imp.EftTrxID;
        EftTrxType = imp.EftTrxType;
        EftCheckNo = imp.EftCheckNo;
        EftReference = imp.EftReference;
        EftMemo = imp.EftMemo;
        EftPayee = imp.EftPayee;
        EftPayeeAccount = imp.EftPayeeAccount;
        EftStatementLineDate = imp.EftStatementLineDate;
        EftValutaDate = imp.EftValutaDate;
        EftCurrency = imp.EftCurrency;
        EftAmt = imp.EftAmt;
        Line = lineNo;
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="statement">bank statement that the line is part of.</param>
    /// <param name="lineNo">position of the line within the statement.</param>
    public MBankStatementLine(MBankStatement statement, int lineNo)
        : this(statement)
    {
        Line = lineNo;
    }

    /// <summary>
    /// Set Statement Line Date and all other dates (Valuta, Acct).
    /// </summary>
    /// <param name="statementLineDate">date.</param>
    /// <remarks>Java overrides the generated setter <c>setStatementLineDate(Timestamp)</c>; C# property setters are
    /// not virtual, so the override is exposed as this method (same three assignments, same order).</remarks>
    public void SetStatementLineDate(DateTime? statementLineDate)
    {
        StatementLineDate = statementLineDate;
        ValutaDate = statementLineDate;
        DateAcct = statementLineDate;
    }

    /// <summary>
    /// Set Payment.
    /// </summary>
    /// <param name="payment">payment.</param>
    /// <exception cref="AdempiereException">No conversion rate between the payment and bank-account currencies.</exception>
    public void SetPayment(MPayment payment)
    {
        var paymentAmount = payment.GetPayAmt(true) ?? 0m;
        //
        var bankAccount = GetBankAccount(GetCtx(), GetParent().C_BankAccount_ID)!;
        if (bankAccount.C_Currency_ID != payment.C_Currency_ID)
        {
            // Get Currency Info
            var currency = MCurrency.Get(GetCtx(), payment.C_Currency_ID);
            var currencyTo = MCurrency.Get(GetCtx(), bankAccount.C_Currency_ID);
            var conversionDate = GetParent().StatementDate;
            //	Java formats the statement date with DisplayType; a null date throws there, the port writes "" instead.
            var conversionDateText = conversionDate is { } statementDate
                ? DisplayType.GetDateFormat(DisplayType.Date).Format(statementDate)
                : "";
            var errorMessage = new StringBuilder()
                .Append(" @C_Conversion_Rate_ID@ @From@ @C_Currency_ID@ ")
                .Append(currency.ISO_Code)
                .Append(" @to@ @C_Currency_ID@ ")
                .Append(currencyTo.ISO_Code)
                .Append(" @StatementDate@ ").Append(conversionDateText).Append(" @NotFound@");
            // Get Currency Rate
            var currencyRate = MConversionRate.GetRate(payment.C_Currency_ID,
                    bankAccount.C_Currency_ID, conversionDate, payment.C_ConversionType_ID,
                    payment.GetAD_Client_ID(), payment.GetAD_Org_ID())
                ?? throw new AdempiereException(errorMessage.ToString());
            //	Set convert amount
            paymentAmount = Math.Round(paymentAmount * currencyRate, currencyTo.StdPrecision,
                MidpointRounding.AwayFromZero);
        }

        C_Payment_ID = payment.C_Payment_ID;
        C_Currency_ID = bankAccount.C_Currency_ID;

        var chargeAmt = ChargeAmt ?? 0m;
        var interestAmt = InterestAmt ?? 0m;
        TrxAmt = paymentAmount;
        StmtAmt = paymentAmount + chargeAmt + interestAmt;
        //
        Description = payment.Description;
    }

    /// <summary>
    /// Add to Description.
    /// </summary>
    /// <param name="description">text.</param>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true/false.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "C_BankStatementLine"));
            return false;
        }

        if ((ChargeAmt ?? 0m) != 0m && C_Charge_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "C_Charge_ID"));
            return false;
        }

        // Un-link Payment if TrxAmt is zero - teo_sarca BF [ 1896880 ]
        if ((TrxAmt ?? 0m) == 0m && C_Payment_ID > 0)
        {
            //	Java bug preserved: setC_Invoice_ID (I_ZERO) - it writes the invoice, not the payment.
            C_Invoice_ID = 0;
        }

        //	Set Line No
        if (Line == 0)
        {
            const string LineSql = "SELECT COALESCE(MAX(Line),0)+10 AS DefaultValue FROM C_BankStatementLine WHERE C_BankStatement_ID=?";
            var line = DB.GetSQLValue(Get_TrxName(), LineSql, C_BankStatement_ID);
            Line = line;
        }

        //	Set References
        if (C_Payment_ID != 0 && C_BPartner_ID == 0)
        {
            var payment = new MPayment(GetCtx(), C_Payment_ID, Get_TrxName());
            C_BPartner_ID = payment.C_BPartner_ID;
            if (payment.C_Invoice_ID != 0)
            {
                C_Invoice_ID = payment.C_Invoice_ID;
            }

            var partner = MBPartner.Get(payment.GetCtx(), payment.C_BPartner_ID);
            var partnerDescription = partner is not null
                ? " - " + partner.Value + " - " + partner.Name
                : "";
            Description = (Description ?? payment.GetDocumentInfo() + " - " + partnerDescription)
                          + payment.GetDocumentInfo() + " - " + partnerDescription;
        }

        if (C_Invoice_ID != 0 && C_BPartner_ID == 0)
        {
            var invoice = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
            C_BPartner_ID = invoice.C_BPartner_ID;
            Description = (Description ?? invoice.GetDocumentInfo() + " - " + invoice.getOpenAmt())
                          + " - " + invoice.GetDocumentInfo() + " - " + invoice.getOpenAmt();
        }

        //	Calculate Charge = Statement - trx - Interest
        var amt = StmtAmt ?? 0m;
        amt -= TrxAmt ?? 0m;
        amt -= InterestAmt ?? 0m;
        if (amt != (ChargeAmt ?? 0m))
        {
            ChargeAmt = amt;
        }

        //
        return true;
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent.</returns>
    public MBankStatement GetParent()
    {
        m_parent ??= new MBankStatement(GetCtx(), C_BankStatement_ID, Get_TrxName());
        return m_parent;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeader();
    }

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeader();
    }

    /// <summary>
    /// Update Header (statement difference and ending balance).
    /// </summary>
    /// <returns>true if success.</returns>
    private bool UpdateHeader()
    {
        var sql = "UPDATE C_BankStatement bs"
                  + " SET StatementDifference=(SELECT COALESCE(SUM(StmtAmt),0) FROM C_BankStatementLine bsl "
                  + "WHERE bsl.C_BankStatement_ID=bs.C_BankStatement_ID AND bsl.IsActive='Y') "
                  + "WHERE C_BankStatement_ID=" + C_BankStatement_ID;
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("StatementDifference #" + no);
            return false;
        }

        sql = "UPDATE C_BankStatement bs"
              + " SET EndingBalance=BeginningBalance+StatementDifference "
              + "WHERE C_BankStatement_ID=" + C_BankStatement_ID;
        no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("Balance #" + no);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the bank account (Java <c>MBankAccount.get(ctx, id)</c>; <c>MBankAccount</c> is not ported).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="cBankAccountId">bank account id.</param>
    /// <returns>the generated <see cref="X_C_BankAccount"/> row, or <see langword="null"/> when it does not exist.</returns>
    private static X_C_BankAccount? GetBankAccount(IDictionary<string, object?> ctx, int cBankAccountId)
    {
        //	Java's MBankAccount.get has no transaction name either.
        return new Query(ctx, X_C_BankAccount.Table_Name,
                X_C_BankAccount.COLUMNNAME_C_BankAccount_ID + "=?", null)
            .SetParameters(cBankAccountId)
            .First<X_C_BankAccount>();
    }
}
