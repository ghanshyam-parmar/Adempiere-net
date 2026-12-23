using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate Not Realized Gain / Loss for Multi-Currency Account.
/// Port of <c>org.adempiere.process.GenerateNotRealizedGainLoss</c> (520 lines).
/// </summary>
/// <remarks>
/// The process takes the accounting records up to a closing date for all multi-currency balance accounts, converts the
/// balance in the transaction currency to the accounting-schema currency at the closing-date rate and records the
/// difference with the current account balance as a separate exchange gain/loss journal.
/// <para>
/// The Java class extends the generated <c>GenerateNotRealizedGainLossAbstract</c>. That abstract class is not on disk as
/// a separate type: its parameter constants, fields, getters/setters and <c>prepare()</c> body are folded into this
/// class, and <see cref="Prepare"/> reads the same parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/> - the convention the sibling port <c>Compiere.Process.InOutGenerate</c> established.
/// </para>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>BigDecimal.signum()</c> → comparison with <c>0m</c>; <c>BigDecimal.subtract/add</c> → <c>-</c>/<c>+</c>;
/// <c>BigDecimal.abs()</c> → <see cref="Math.Abs(decimal)"/>; <c>BigDecimal.ZERO</c> → <c>0m</c>.</item>
/// <item>The nested <c>groupingBy</c> / <c>reducing</c> pipelines of <see cref="ExchangeGainLoss"/> become nested
/// <see cref="Enumerable.GroupBy{TSource,TKey}(IEnumerable{TSource}, Func{TSource,TKey})"/> loops and
/// <see cref="Enumerable.Sum(IEnumerable{decimal})"/>; the Java <c>reducing(BigDecimal.ZERO, getter, add)</c> is the sum of
/// the getter over the group (a null getter value counts as zero here, where Java would throw on
/// <c>null.add(...)</c>).</item>
/// <item><c>AtomicInteger</c> line counters → a plain <see cref="int"/> passed by reference: the Java code only uses
/// them from the single-threaded stream pipeline, so no atomics are needed (the same substitution the sibling ports
/// document). Java's <c>getAndUpdate(no -&gt; no + 10)</c> returns the previous value, which is reproduced by reading the
/// counter and then advancing it.</item>
/// <item><c>java.util.Optional</c> → <see langword="null"/> checks, <c>??</c> and an explicit throw; the dead
/// <c>orElseGet</c> branches of <c>Optional.of(...)</c>/<c>Optional.ofNullable(int)</c> are documented as omitted
/// below.</item>
/// <item><c>Trx.run(trxName -&gt; ...)</c> → <see cref="Trx.Run(Action{string})"/>.</item>
/// <item><c>Query.getIDs()</c> → <see cref="Query.GetIDsAsList"/>; <c>Query.setParameters(List)</c> →
/// <see cref="Query.SetParameters(object?[])"/> with the list converted to an array.</item>
/// <item><c>DB.executeUpdate(sql, parameter, trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with the single parameter as an array. <c>DB.getKeyNamePairs(trxName, sql, false, params)</c>: the ported
/// <see cref="DB.GetKeyNamePairs(string, bool, object?[])"/> has no <c>trxName</c> overload, so the same statement is
/// read outside the process transaction - the ported helper always opens its own connection (documented gap of
/// <c>DB</c>).</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>; <c>Msg.parseTranslation</c> →
/// <see cref="Msg.ParseTranslation(IDictionary{string, object}, string?)"/>; <c>Msg.getElement(ctx, columnName)</c> →
/// <see cref="Msg.GetElement(IDictionary{string, object}, string?)"/>.</item>
/// <item>Currency codes: the ported models expose no <c>getC_Currency()</c> navigation, so
/// <c>accountingSchema.getC_Currency().getISO_Code()</c> and <c>factAcct.getC_Currency().getISO_Code()</c> are
/// <c>MCurrency.Get(ctx, ...).ISO_Code</c>.</item>
/// </list>
/// <para>Substitutions for members that are not on disk:</para>
/// <list type="bullet">
/// <item><c>X_T_InvoiceGL.APAR_ReceivablesPayables</c> is not declared by the ported generated class (only the column
/// name); the Java value <c>"A"</c> is declared as <see cref="APAR_ReceivablesPayables"/>.</item>
/// <item><c>X_C_ElementValue.ACCOUNTTYPE_Asset/Liability/OwnerSEquity</c> are not declared by the ported generated
/// class; <see cref="MElementValue"/> declares the same values ("A", "L", "O") and they are used instead.</item>
/// <item><c>MJournal.setC_AcctSchema_ID(int)</c> is a private helper of the ported <see cref="MJournal"/> (the generated
/// <c>C_AcctSchema_ID</c> property is read-only there) and <c>PO.setAD_Org_ID(int)</c> has no ported counterpart, so
/// both values are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/>, which stores the same columns the
/// Java generated setters store.</item>
/// <item>The generated <c>MJournalLine</c> setters for <c>AmtAcctDr</c>/<c>AmtAcctCr</c> are read-only in the ported
/// class, so those two amounts are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (the substitution
/// <c>ImportGLJournal</c> documents for the same columns). <c>MJournalLine.SetC_ValidCombination_ID(MAccount)</c> and the
/// writable <c>AmtSourceDr</c>/<c>AmtSourceCr</c> properties are used as in Java.</item>
/// <item><c>X_T_InvoiceGL.Fact_Acct_ID</c> is also read-only in the ported generated class, so that column is written
/// with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> like the two amounts above; every other column of the
/// exchange gain/loss row has a writable generated property.</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item>The <c>C_Currency_ID</c> parameter of the generated abstract class: the Java class reads it through
/// <c>getCurrencyId()</c> nowhere, so neither the field nor the getter is reproduced.</item>
/// <item><c>Optional.ofNullable(MGLCategory.getDefaultSystem(ctx).get_ID()).orElseGet(() -&gt;
/// documentType.getGL_Category_ID())</c>: <c>get_ID()</c> returns a primitive <see cref="int"/>, so the optional is
/// always present and the fallback (and the <c>MDocType documentType</c> local that only it uses) is unreachable. Only
/// <c>MGLCategory.getDefaultSystem(ctx).GetID()</c> is kept.</item>
/// <item><c>Optional.of(rate.toString()).orElseGet(() -&gt; " @NotFound@ ")</c>: an <c>Optional.of(...)</c> is likewise
/// always present, and <c>rate.toString()</c> would throw for a null rate; the value is appended directly, which renders
/// a null rate as the empty string instead of throwing.</item>
/// <item>The generated <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> helpers: nothing calls them, and
/// the two <c>Optional</c> comments above cover the other unreachable branches.</item>
/// <item><c>AccountBalance.accountSchemaId</c> is assigned by the Java code and never read afterwards; the field is kept
/// so the shape of the Java inner class is preserved (no compiler warning applies to a public field of a private
/// class).</item>
/// <item>The Java grouping-key remapping is preserved verbatim: <c>organizationId</c> is the accounting-schema key,
/// <c>accountSchemaId</c> and <c>accountId</c> are both the account key, and <c>MAcctSchema.get(...)</c> is called with
/// the organization key. Those are the keys the Java code passes; changing them would not be a line-for-line port.</item>
/// </list>
/// </remarks>
public class GenerateNotRealizedGainLoss : SvrProcess
{
    /// <summary>Parameter name for Accounting Schema.</summary>
    private const string C_ACCTSCHEMA_ID = "C_AcctSchema_ID";

    /// <summary>Parameter name for Revaluation Date.</summary>
    private const string DATEREVAL = "DateReval";

    /// <summary>Parameter name for Revaluation Conversion Type.</summary>
    private const string C_CONVERSIONTYPEREVAL_ID = "C_ConversionTypeReval_ID";

    /// <summary>Parameter name for Create New Journal.</summary>
    private const string ISCREATENEWJOURNAL = "IsCreateNewJournal";

    /// <summary>Parameter name for Revaluation Document Type.</summary>
    private const string C_DOCTYPEREVAL_ID = "C_DocTypeReval_ID";

    /// <summary>Parameter name for Batch Description.</summary>
    private const string BATCHDESCRIPTION = "BatchDescription";

    /// <summary>
    /// A/R and A/P "Receivables/Payables" (Java <c>X_T_InvoiceGL.APAR_ReceivablesPayables</c>, which the ported generated
    /// class does not declare).
    /// </summary>
    private const string APAR_ReceivablesPayables = "A";

    /// <summary>Exchange gain/loss report rows written by this run.</summary>
    private readonly List<X_T_InvoiceGL> exchangeGainLossList = [];

    /// <summary>Journal batches by accounting-schema ID.</summary>
    private readonly Dictionary<int, MJournalBatch> journalBatches = [];

    /// <summary>Journals by "organizationId+currencyId".</summary>
    private readonly Dictionary<string, MJournal> journals = [];

    /// <summary>Parameter Value for Accounting Schema.</summary>
    private int acctSchemaId;

    /// <summary>Parameter Value for Revaluation Date.</summary>
    private DateTime? dateReval;

    /// <summary>Parameter Value for Revaluation Conversion Type.</summary>
    private int conversionTypeRevalId;

    /// <summary>Parameter Value for Create New Journal.</summary>
    private string? isCreateNewJournal;

    /// <summary>Parameter Value for Revaluation Document Type.</summary>
    private int docTypeRevalId;

    /// <summary>Parameter Value for Batch Description.</summary>
    private string? batchDescription;

    /// <summary>Getter Parameter Value for Accounting Schema.</summary>
    private int GetAcctSchemaId() => acctSchemaId;

    /// <summary>Getter Parameter Value for Revaluation Date.</summary>
    private DateTime? GetDateReval() => dateReval;

    /// <summary>Getter Parameter Value for Revaluation Conversion Type.</summary>
    private int GetConversionTypeRevalId() => conversionTypeRevalId;

    /// <summary>Getter Parameter Value for Create New Journal.</summary>
    private string? GetIsCreateNewJournal() => isCreateNewJournal;

    /// <summary>Getter Parameter Value for Revaluation Document Type.</summary>
    private int GetDocTypeRevalId() => docTypeRevalId;

    /// <summary>Getter Parameter Value for Batch Description.</summary>
    private string? GetBatchDescription() => batchDescription;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        acctSchemaId = GetParameterAsInt(C_ACCTSCHEMA_ID);
        dateReval = GetParameterAsTimestamp(DATEREVAL);
        conversionTypeRevalId = GetParameterAsInt(C_CONVERSIONTYPEREVAL_ID);
        isCreateNewJournal = GetParameterAsString(ISCREATENEWJOURNAL);
        docTypeRevalId = GetParameterAsInt(C_DOCTYPEREVAL_ID);
        batchDescription = GetParameterAsString(BATCHDESCRIPTION);
    }

    /// <summary>
    /// Generate the not realized gain/loss report rows and, when requested, the exchange gain/loss journals.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        CleanTemporaryTable();
        foreach (var accountId in GetAccountsForeignCurrency())
        {
            foreach (var accountingSchema in GetAccountingSchemes())
            {
                foreach (var balanceCurrency in GetAccountBalanceByCurrency(accountingSchema.GetID(), accountId))
                {
                    foreach (var factAcctId in GetAccountRecordsByCurrency(accountingSchema, accountId,
                                 balanceCurrency.Key))
                    {
                        Trx.Run(trxName => CreateExchangeGainLossReport(accountingSchema, factAcctId, trxName));
                    }
                }
            }
        }

        if ("Y".Equals(GetIsCreateNewJournal(), StringComparison.Ordinal))
        {
            if (GetDocTypeRevalId() <= 0)
            {
                throw new AdempiereException("@C_ConversionTypeReval_ID@ @NotFound@");
            }

            Trx.Run(trxName => ExchangeGainLoss(trxName));
        }

        return "@Ok@";
    }

    /// <summary>
    /// Define Account Balance.
    /// </summary>
    private sealed class AccountBalance
    {
        /// <summary>Company.</summary>
        public int companyId;

        /// <summary>Accounting schema (the Java code assigns the account key here; see the type remarks).</summary>
        public int accountSchemaId;

        /// <summary>Organization (the Java code assigns the schema key here; see the type remarks).</summary>
        public int organizationId;

        /// <summary>Account.</summary>
        public int accountId;

        /// <summary>Currency.</summary>
        public int currencyId;

        /// <summary>Source balance.</summary>
        public decimal sourceBalance;

        /// <summary>Account balance.</summary>
        public decimal accountBalance;

        /// <summary>Debit difference.</summary>
        public decimal debit;

        /// <summary>Credit difference.</summary>
        public decimal credit;
    }

    /// <summary>
    /// Create Journal Batch.
    /// </summary>
    /// <param name="trxName">Transaction.</param>
    private void ExchangeGainLoss(string? trxName)
    {
        //grouping by Account id and grouping by Currency and create a Journal for each Currency with Exchange Gain Loss
        var lineNo = 10;
        foreach (var organizationEntry in exchangeGainLossList.GroupBy(gl => gl.C_AcctSchema_ID))
        {
            foreach (var accountSchemeEntry in organizationEntry.GroupBy(gl => gl.AD_Org_ID))
            {
                foreach (var accountEntry in accountSchemeEntry.GroupBy(gl => gl.Account_ID))
                {
                    foreach (var currencyEntry in accountEntry.GroupBy(gl => gl.C_Currency_ID))
                    {
                        var sourceAmountBalance = currencyEntry.Sum(gl => gl.AmtSourceBalance ?? 0m);
                        var accountAmountBalance = currencyEntry.Sum(gl => gl.AmtAcctBalance ?? 0m);

                        var debit = currencyEntry.Sum(gl => gl.AmtRevalDrDiff ?? 0m);
                        var credit = currencyEntry.Sum(gl => gl.AmtRevalCrDiff ?? 0m);
                        var accountBalance = new AccountBalance
                        {
                            companyId = GetAD_Client_ID(),
                            organizationId = organizationEntry.Key,
                            accountSchemaId = accountEntry.Key,
                            accountId = accountEntry.Key,
                            currencyId = currencyEntry.Key,
                            sourceBalance = sourceAmountBalance,
                            accountBalance = accountAmountBalance,
                            debit = debit,
                            credit = credit,
                        };
                        var accountBalances = new List<AccountBalance> { accountBalance };
                        foreach (var balance in accountBalances.Where(b => b.debit - b.credit != 0m))
                        {
                            var accountingSchema = MAcctSchema.Get(GetCtx(), accountSchemeEntry.Key);
                            var currency = MCurrency.Get(Env.GetCtx(), balance.currencyId);
                            var account = new MElementValue(GetCtx(), balance.accountId, trxName);
                            var journalBatch = CreateJournalBatch(accountingSchema, trxName);
                            var journal = CreateJournal(journalBatch, accountingSchema, currency,
                                balance.organizationId);
                            var rate = MConversionRate.GetRate(
                                balance.currencyId,
                                accountingSchema.C_Currency_ID,
                                GetDateReval(),
                                GetConversionTypeRevalId(),
                                balance.companyId,
                                balance.organizationId);
                            CreateJournalLine(journal, accountingSchema, account, balance, currency, rate, ref lineNo);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Create Journal Batch.
    /// </summary>
    /// <param name="accountingSchema">Accounting schema.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The journal batch.</returns>
    private MJournalBatch CreateJournalBatch(MAcctSchema accountingSchema, string? trxName)
    {
        if (journalBatches.TryGetValue(accountingSchema.GetID(), out var existingBatch))
        {
            return existingBatch;
        }

        var today = DateTime.Now;
        var journalBatch = new MJournalBatch(GetCtx(), 0, trxName);
        var journalBatchDescription = new StringBuilder();
        if (GetBatchDescription() is { } description)
        {
            journalBatchDescription.Append(description).Append(" ");
        }

        journalBatchDescription.Append(GetName()).Append(" @DateAcct@ ").Append(GetDateReval());
        journalBatch.SetDateAcct(GetDateReval());
        journalBatch.DateDoc = GetDateReval();
        journalBatch.Description = Msg.ParseTranslation(GetCtx(), journalBatchDescription.ToString());
        journalBatch.C_DocType_ID = GetDocTypeRevalId();
        journalBatch.DateDoc = today;
        journalBatch.SetDateAcct(GetDateReval());
        journalBatch.C_Currency_ID = accountingSchema.C_Currency_ID;
        journalBatch.SaveEx();
        journalBatches.Add(accountingSchema.GetID(), journalBatch);
        return journalBatch;
    }

    /// <summary>
    /// Create Journal.
    /// </summary>
    /// <param name="journalBatch">Journal batch.</param>
    /// <param name="accountingSchema">Accounting schema.</param>
    /// <param name="currency">Currency.</param>
    /// <param name="organizationId">Organization.</param>
    /// <returns>The journal.</returns>
    private MJournal CreateJournal(MJournalBatch journalBatch, MAcctSchema accountingSchema, MCurrency currency,
        int organizationId)
    {
        var key = organizationId + "+" + currency.GetID();
        if (journals.TryGetValue(key, out var existingJournal))
        {
            return existingJournal;
        }

        //  Java: Optional.ofNullable(MGLCategory.getDefaultSystem(getCtx()).get_ID())
        //            .orElseGet(() -> documentType.getGL_Category_ID())
        //  get_ID() is a primitive int in Java, so the optional is always present and the fallback is unreachable.
        var glCategoryId = MGLCategory.GetDefaultSystem(GetCtx()).GetID();
        var journal = new MJournal(journalBatch);
        journal.SetDateAcct(GetDateReval());
        journal.DateDoc = GetDateReval();
        //  The ported MJournal keeps its C_AcctSchema_ID setter private and exposes no SetAD_Org_ID, so the two
        //  columns are written with the generic setter.
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_C_AcctSchema_ID, accountingSchema.GetID());
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_AD_Org_ID, organizationId);
        journal.C_Currency_ID = accountingSchema.C_Currency_ID;
        journal.C_ConversionType_ID = GetConversionTypeRevalId();
        journal.GL_Category_ID = glCategoryId;
        journal.SetGL_JournalBatch_ID(journalBatch.GL_JournalBatch_ID);
        var journalDescription = new StringBuilder();
        journalDescription.Append("@C_AcctSchema_ID@ ").Append(accountingSchema.Name).Append(" @C_Currency_ID@ ")
            .Append(currency.ISO_Code);
        journal.Description = Msg.ParseTranslation(Env.GetCtx(), journalDescription.ToString());
        journal.SaveEx();
        journals.Add(key, journal);
        return journal;
    }

    /// <summary>
    /// Create Journal Line.
    /// </summary>
    /// <param name="journal">Journal.</param>
    /// <param name="accountingSchema">Accounting schema.</param>
    /// <param name="account">Account.</param>
    /// <param name="accountBalance">Account balance.</param>
    /// <param name="currency">Currency.</param>
    /// <param name="rate">Conversion rate.</param>
    /// <param name="lineNo">Line counter.</param>
    private void CreateJournalLine(
        MJournal journal,
        MAcctSchema accountingSchema,
        MElementValue account,
        AccountBalance accountBalance,
        MCurrency currency,
        decimal? rate,
        ref int lineNo)
    {
        var journalLine = new MJournalLine(journal);
        journalLine.Line = lineNo;
        lineNo += 10;
        journalLine.Account_ID = account.C_ElementValue_ID;
        var journalDescriptionLine = new StringBuilder();
        journalDescriptionLine.Append("@Account_ID@ ").Append(account.Name)
            .Append(" @C_Currency_ID@ ").Append(currency.ISO_Code).Append(" ")
            .Append(accountBalance.sourceBalance)
            .Append(" @C_Currency_ID@ ").Append(MCurrency.Get(GetCtx(), accountingSchema.C_Currency_ID).ISO_Code)
            .Append(" ").Append(accountBalance.accountBalance)
            .Append(" @C_Conversion_Rate_ID@ ").Append(rate);
        if (accountBalance.debit > accountBalance.credit)
        {
            var exchangeGain = accountBalance.debit - accountBalance.credit;
            journalLine.AmtSourceDr = Math.Abs(exchangeGain);
            //  The ported generated AmtAcctDr property is read-only; the Java generated setter writes the same column.
            journalLine.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, Math.Abs(exchangeGain));
            journalLine.AmtSourceCr = 0m;
            journalLine.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, 0m);
            journalDescriptionLine.Append(" @UnrealizedGain_Acct@ ").Append(Math.Abs(exchangeGain));
        }
        else if (accountBalance.credit > accountBalance.debit)
        {
            var exchangeLoss = accountBalance.credit - accountBalance.debit;
            journalLine.AmtSourceDr = 0m;
            journalLine.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, 0m);
            journalLine.AmtSourceCr = Math.Abs(exchangeLoss);
            journalLine.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, Math.Abs(exchangeLoss));
            journalDescriptionLine.Append(" @UnrealizedLoss_Acct@ ").Append(Math.Abs(exchangeLoss));
        }

        journalLine.Description = Msg.ParseTranslation(GetCtx(), journalDescriptionLine.ToString());
        journalLine.SaveEx();
        var accountSchemaDefault = MAcctSchemaDefault.Get(GetCtx(), accountingSchema.C_AcctSchema_ID)
                                   ?? throw new AdempiereException("@C_AcctSchema_Default@ @NotFound@");
        CreateExchangeGainLoss(accountSchemaDefault, journal, journalLine, ref lineNo);
    }

    /// <summary>
    /// Create Journal Line for Exchange Gain Loss.
    /// </summary>
    /// <param name="accountSchemaDefault">Accounting schema default accounts.</param>
    /// <param name="journal">Journal.</param>
    /// <param name="journalLine">Journal line.</param>
    /// <param name="lineNo">Line counter.</param>
    private void CreateExchangeGainLoss(
        MAcctSchemaDefault accountSchemaDefault,
        MJournal journal,
        MJournalLine journalLine,
        ref int lineNo)
    {
        if ((journalLine.AmtAcctDr ?? 0m) - (journalLine.AmtAcctCr ?? 0m) > 0m)
        {
            var exchangeGain = new MJournalLine(journal);
            exchangeGain.Line = lineNo;
            lineNo += 10;
            exchangeGain.Description = Msg.GetElement(GetCtx(), "UnrealizedGain_Acct");
            exchangeGain.SetC_ValidCombination_ID(GetUnrealizedGainLoss(accountSchemaDefault.UnrealizedGain_Acct,
                journalLine));
            var exchangeGainAmount = (journalLine.AmtAcctDr ?? 0m) - (journalLine.AmtAcctCr ?? 0m);
            exchangeGain.AmtSourceCr = Math.Abs(exchangeGainAmount);
            exchangeGain.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, Math.Abs(exchangeGainAmount));
            exchangeGain.SaveEx();
        }
        else if ((journalLine.AmtAcctCr ?? 0m) - (journalLine.AmtAcctDr ?? 0m) > 0m)
        {
            var exchangeLoss = new MJournalLine(journal);
            exchangeLoss.Line = lineNo;
            lineNo += 10;
            exchangeLoss.Description = Msg.GetElement(GetCtx(), "UnrealizedLoss_Acct");
            exchangeLoss.SetC_ValidCombination_ID(GetUnrealizedGainLoss(accountSchemaDefault.RealizedLoss_Acct,
                journalLine));
            var exchangeLossAmount = (journalLine.AmtAcctDr ?? 0m) - (journalLine.AmtAcctCr ?? 0m);
            exchangeLoss.AmtSourceDr = Math.Abs(exchangeLossAmount);
            exchangeLoss.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, Math.Abs(exchangeLossAmount));
            exchangeLoss.SaveEx();
        }
    }

    /// <summary>
    /// Create Exchange Gain or Loss Report.
    /// </summary>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <param name="factAcctId">Accounting fact.</param>
    /// <param name="trxName">Transaction.</param>
    private void CreateExchangeGainLossReport(MAcctSchema acctSchema, int factAcctId, string? trxName)
    {
        var factAcct = new MFactAcct(GetCtx(), factAcctId, trxName);
        if ((factAcct.AmtAcctDr ?? 0m) - (factAcct.AmtAcctCr ?? 0m) == 0m)
        {
            return;
        }

        var exchangeGainLoss = new X_T_InvoiceGL(GetCtx(), 0, trxName);
        exchangeGainLoss.AD_PInstance_ID = GetAD_PInstance_ID();
        exchangeGainLoss.AD_Org_ID = factAcct.AD_Org_ID;
        exchangeGainLoss.C_AcctSchema_ID = acctSchema.GetID();
        exchangeGainLoss.DateReval = GetDateReval();
        exchangeGainLoss.C_ConversionTypeReval_ID = GetConversionTypeRevalId();
        exchangeGainLoss.C_DocTypeReval_ID = GetDocTypeRevalId();
        exchangeGainLoss.Account_ID = factAcct.Account_ID;
        exchangeGainLoss.C_Currency_ID = factAcct.C_Currency_ID;
        //  The ported generated Fact_Acct_ID property is read-only; the Java generated setter writes the same column.
        exchangeGainLoss.Set_ValueOfColumn(X_T_InvoiceGL.COLUMNNAME_Fact_Acct_ID, factAcct.Fact_Acct_ID);
        exchangeGainLoss.APAR = APAR_ReceivablesPayables;
        exchangeGainLoss.AD_Table_ID = factAcct.AD_Table_ID;
        exchangeGainLoss.Record_ID = factAcct.Record_ID;
        exchangeGainLoss.AmtSourceBalance = (factAcct.AmtSourceDr ?? 0m) - (factAcct.AmtSourceCr ?? 0m);
        exchangeGainLoss.AmtAcctBalance = (factAcct.AmtAcctDr ?? 0m) - (factAcct.AmtAcctCr ?? 0m);
        decimal? debitRevaluation = null;
        decimal? creditRevaluation = null;
        if ((factAcct.AmtSourceDr ?? 0m) != 0m)
        {
            debitRevaluation = MConversionRate.Convert(GetCtx(),
                factAcct.AmtSourceDr,
                factAcct.C_Currency_ID,
                acctSchema.C_Currency_ID,
                GetDateReval(),
                GetConversionTypeRevalId(),
                GetAD_Client_ID(),
                factAcct.AD_Org_ID);
        }

        if ((factAcct.AmtSourceCr ?? 0m) != 0m)
        {
            creditRevaluation = MConversionRate.Convert(
                GetCtx(),
                factAcct.AmtSourceCr,
                factAcct.C_Currency_ID,
                acctSchema.C_Currency_ID,
                GetDateReval(),
                GetConversionTypeRevalId(),
                GetAD_Client_ID(),
                factAcct.AD_Org_ID);
        }

        if ((debitRevaluation ?? 0m) == 0m && (creditRevaluation ?? 0m) == 0m)
        {
            var errorMassage = new StringBuilder();
            var conversionType = new MConversionType(GetCtx(), GetConversionTypeRevalId(), trxName);
            errorMassage
                .Append(" @C_ConversionTypeReval_ID@ ").Append(conversionType.Name)
                .Append(" @C_Conversion_Rate_ID@ @From@ @C_Currency_ID@ ")
                .Append(MCurrency.Get(GetCtx(), factAcct.C_Currency_ID).ISO_Code)
                .Append(" @to@ @C_Currency_ID@ ")
                .Append(MCurrency.Get(GetCtx(), acctSchema.C_Currency_ID).ISO_Code)
                .Append(" @DateReval@ ").Append(GetDateReval())
                .Append(" @NotFound@");
            throw new AdempiereException(errorMassage.ToString());
        }

        exchangeGainLoss.AmtRevalDr = debitRevaluation ?? 0m;
        exchangeGainLoss.AmtRevalCr = creditRevaluation ?? 0m;
        exchangeGainLoss.AmtRevalDrDiff = (debitRevaluation ?? 0m) - (factAcct.AmtAcctDr ?? 0m);
        exchangeGainLoss.AmtRevalCrDiff = (creditRevaluation ?? 0m) - (factAcct.AmtAcctCr ?? 0m);
        exchangeGainLoss.SaveEx();
        exchangeGainLossList.Add(exchangeGainLoss);
    }

    /// <summary>
    /// Get Unrealized Gain or Loss.
    /// </summary>
    /// <param name="validCombinationId">Valid combination.</param>
    /// <param name="journalLine">Journal line.</param>
    /// <returns>The account combination.</returns>
    private MAccount GetUnrealizedGainLoss(int validCombinationId, MJournalLine journalLine)
    {
        var unrealizedGainLossBase =
            MAccount.GetValidCombination(GetCtx(), validCombinationId, journalLine.Get_TrxName());
        //  Java passes the result straight to the setter (a NullPointerException when the combination cannot be created).
        return MAccount.Get(GetCtx(),
            journalLine.GetAD_Client_ID(),
            journalLine.GetAD_Org_ID(),
            unrealizedGainLossBase.C_AcctSchema_ID,
            unrealizedGainLossBase.Account_ID,
            unrealizedGainLossBase.C_SubAcct_ID,
            unrealizedGainLossBase.M_Product_ID,
            unrealizedGainLossBase.C_BPartner_ID,
            unrealizedGainLossBase.AD_OrgTrx_ID,
            unrealizedGainLossBase.C_LocFrom_ID,
            unrealizedGainLossBase.C_LocTo_ID,
            unrealizedGainLossBase.C_SalesRegion_ID,
            unrealizedGainLossBase.C_Project_ID,
            unrealizedGainLossBase.C_Campaign_ID,
            unrealizedGainLossBase.C_Activity_ID,
            unrealizedGainLossBase.User1_ID,
            unrealizedGainLossBase.User2_ID,
            unrealizedGainLossBase.User3_ID,
            unrealizedGainLossBase.User4_ID,
            unrealizedGainLossBase.UserElement1_ID,
            unrealizedGainLossBase.UserElement2_ID,
            unrealizedGainLossBase.Get_TrxName())!;
    }

    /// <summary>
    /// Get Accounting Schemes.
    /// </summary>
    /// <returns>The accounting schemes to process.</returns>
    private List<MAcctSchema> GetAccountingSchemes()
    {
        List<MAcctSchema> accountingSchemes;
        if (GetAcctSchemaId() > 0)
        {
            accountingSchemes = [MAcctSchema.Get(GetCtx(), GetAcctSchemaId())];
        }
        else
        {
            accountingSchemes = [.. MAcctSchema.GetClientAcctSchema(GetCtx(), GetAD_Client_ID())];
        }

        return accountingSchemes;
    }

    /// <summary>
    /// Get Accounts Foreign Currency.
    /// </summary>
    /// <returns>The IDs of the foreign-currency balance accounts.</returns>
    private List<int> GetAccountsForeignCurrency()
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder();
        whereClause.Append(I_C_ElementValue.COLUMNNAME_IsForeignCurrency).Append("=? ")
            .Append(" AND ").Append(I_C_ElementValue.COLUMNNAME_AccountType)
            .Append(" IN('").Append(MElementValue.ACCOUNTTYPE_Asset)
            .Append("','").Append(MElementValue.ACCOUNTTYPE_Liability)
            .Append("','").Append(MElementValue.ACCOUNTTYPE_OwnerSEquity).Append("')");
        parameters.Add("Y");
        var ids = new Query(GetCtx(), I_C_ElementValue.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(parameters.ToArray())
            .SetOrderBy(I_C_ElementValue.COLUMNNAME_C_ElementValue_ID)
            .GetIDsAsList();
        return ids;
    }

    /// <summary>
    /// Get Key Name Pair Account Balance By Currency.
    /// </summary>
    /// <param name="accountSchemaId">Accounting schema.</param>
    /// <param name="accountId">Account.</param>
    /// <returns>The balance of each currency.</returns>
    /// <remarks>
    /// The balance is the second column of the key-name pair. The ported <see cref="KeyNamePair"/> stores the empty
    /// string where the database returned NULL, so Java's <c>getName() != null</c> test has no counterpart; the numeric
    /// parse fails at the same point Java's <c>new BigDecimal(name)</c> does for such a value.
    /// </remarks>
    private List<KeyNamePair> GetAccountBalanceByCurrency(int accountSchemaId, int accountId)
    {
        var parameters = new List<object?>();
        var sql = new StringBuilder(" SELECT C_Currency_ID , SUM ");
        sql.Append("(acctbalance(").Append(accountId).Append(", AmtSourceDr , 0 ) - acctbalance(").Append(accountId)
            .Append(", 0 , AmtSourceCr)) AS Balance FROM Fact_Acct WHERE ");
        sql.Append(I_Fact_Acct.COLUMNNAME_C_AcctSchema_ID).Append("=? ");
        parameters.Add(accountSchemaId);
        sql.Append(" AND ").Append(I_Fact_Acct.COLUMNNAME_Account_ID).Append("=?");
        parameters.Add(accountId);
        sql.Append(" AND ").Append(I_Fact_Acct.COLUMNNAME_DateAcct).Append("<=?");
        parameters.Add(GetDateReval());
        sql.Append(" GROUP BY Account_ID , C_Currency_ID ");
        var balances = DB.GetKeyNamePairs(sql.ToString(), false, parameters.ToArray())
            .Where(balanceCurrency =>
                decimal.Parse(balanceCurrency.Name, CultureInfo.InvariantCulture) != 0m)
            .ToList();
        return balances;
    }

    /// <summary>
    /// Get Account Records By Currency.
    /// </summary>
    /// <param name="accountingSchema">Accounting schema.</param>
    /// <param name="accountId">Account.</param>
    /// <param name="currencyId">Currency.</param>
    /// <returns>The accounting facts of the account in the currency.</returns>
    private List<int> GetAccountRecordsByCurrency(MAcctSchema accountingSchema, int accountId, int currencyId)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder();
        whereClause.Append(I_Fact_Acct.COLUMNNAME_C_AcctSchema_ID).Append("=? ");
        parameters.Add(accountingSchema.GetID());
        whereClause.Append(" AND ").Append(I_Fact_Acct.COLUMNNAME_Account_ID).Append("=?");
        parameters.Add(accountId);
        whereClause.Append(" AND ").Append(I_Fact_Acct.COLUMNNAME_C_Currency_ID).Append("=?");
        parameters.Add(currencyId);
        whereClause.Append(" AND ").Append(I_Fact_Acct.COLUMNNAME_C_Currency_ID).Append("<>?");
        parameters.Add(accountingSchema.C_Currency_ID);
        whereClause.Append(" AND ").Append(I_Fact_Acct.COLUMNNAME_DateAcct).Append("<=?");
        parameters.Add(GetDateReval());
        var ids = new Query(GetCtx(), I_Fact_Acct.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(parameters.ToArray())
            .SetOrderBy(I_Fact_Acct.COLUMNNAME_Account_ID + "," + I_Fact_Acct.COLUMNNAME_C_Currency_ID)
            .GetIDsAsList();
        return ids;
    }

    /// <summary>
    /// Clean Temporary Table.
    /// </summary>
    private void CleanTemporaryTable()
    {
        Trx.Run(trxName =>
        {
            var deleteStatement = new StringBuilder("DELETE FROM ");
            deleteStatement.Append(I_T_InvoiceGL.Table_Name).Append(" WHERE ")
                .Append(I_T_InvoiceGL.COLUMNNAME_AD_PInstance_ID).Append("=?");
            DB.ExecuteUpdate(deleteStatement.ToString(), new object?[] { GetAD_PInstance_ID() }, trxName);
        });
    }
}
