using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Balances expense/income account to a selected account.
/// Port of <c>org.adempiere.process.YearEndClosing</c> (182 Java lines); Java package
/// <c>org.adempiere.process</c> → C# namespace <c>Adempiere.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para>Ported together with its generated abstract <see cref="YearEndClosingAbstract"/> (the Java child extends it),
/// as required for this parent/child pair.</para>
/// <para>Line-for-line port: the same <c>closingAccountId</c> field, the same <c>prepare()</c> (which only delegates to
/// the generated abstract), the same <c>doIt()</c> (schema, closing account, early empty return, journal-batch header
/// writes, element-value query, per-account balance loop, <c>@Created@</c> message), the same <c>createAccount()</c>,
/// <c>createJournal()</c>, <c>createLines()</c> (revenue branch and default branch) and <c>searchBalance()</c> bodies, in
/// the same order.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>new MAcctSchema(...)</c>/<c>new MJournalBatch(...)</c>/<c>new MJournal(journalBatch)</c>/
/// <c>new MJournalLine(journal)</c> → the ported constructors with the same arguments; <c>get_ID()</c> →
/// <see cref="PO.GetID"/>; <c>acctSchema.getC_Currency_ID()</c> → the generated <c>C_Currency_ID</c> property.</item>
/// <item><c>MJournalBatch.setAD_Org_ID(...)</c> and <c>MJournalBatch.setDocumentNo(...)</c>: the ported generated
/// <c>X_GL_JournalBatch</c> exposes those two properties read-only, so the same columns are set through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> on the same instance (house rule: no cross-instance
/// <c>Set_ValueNoCheck</c>). <c>journalBatch.setDateAcct(...)</c> keeps calling the ported
/// <see cref="MJournalBatch.SetDateAcct"/> override (it also derives the period), not the raw property.</item>
/// <item><c>journal.setC_AcctSchema_ID(...)</c>/<c>journal.setDocumentNo(...)</c>: same read-only-property case on the
/// ported <c>X_GL_Journal</c>; set with <c>Set_ValueOfColumn</c> on the same instance.</item>
/// <item><b>Documented gap</b>: <c>DB.getDocumentNo(AD_Client_ID, MJournal.Table_Name, trxName)</c> is not ported (the
/// ported <c>MJournal</c>/<c>MJournalBatch</c> both record the same gap), so the journal's document number stays unset -
/// the same state Java's own <c>MJournal</c> constructor leaves it in (<c>// setDocumentNo (null)</c>); no number
/// generator is invented. The same gap was already recorded in the port when <c>MJournal</c> itself was written.</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> (no C# field on the ported
/// <see cref="Env"/>) → <c>0m</c>; <c>BigDecimal.signum() == 0</c>/<c>BigDecimal.equals(Env.ZERO)</c> → the lifted
/// <c>balance == 0m</c> test; <c>balance.negate()</c> → the lifted unary negation <c>-balance</c> (both keep the
/// nullable <c>decimal?</c> that <see cref="DB.GetSQLValueBDEx"/> returns, without any nullable <c>.Value</c>
/// access).</item>
/// <item><c>DB.getSQLValueEx</c> → <see cref="DB.GetSQLValueEx(string?, string, object?[])"/>; <c>DB.getSQLValueBDEx</c>
/// with an <c>ArrayList&lt;Object&gt;</c> → <see cref="DB.GetSQLValueBDEx(string?, string, object?[])"/> with the same
/// parameters spread; <c>Query.setClient_ID/setParameters/setOrderBy/list</c> →
/// <see cref="Query.SetClient_ID"/>/<see cref="Query.SetParameters(object?[])"/>/<see cref="Query.SetOrderBy(string?)"/>/
/// <see cref="Query.List{T}()"/>.</item>
/// <item><c>Msg.translate(Env.getCtx(), ...)</c> → <see cref="Msg.Translate(IDictionary{string, object?}, string?)"/>;
/// <c>getDateAcct().toString()</c> → <see cref="Nullable{T}.ToString"/> (a null date renders as an empty suffix instead
/// of Java's <c>"null"</c>); <c>log.info</c> → <see cref="CLogger.Info"/>; <c>save()</c> → <see cref="PO.Save"/> (the Java
/// return value is ignored, and it stays ignored here).</item>
/// <item><c>Boolean</c> boxed return type of <c>createJournal()</c>/<c>createLines()</c> → <see cref="bool"/>; the stored
/// <c>MAccount</c> is nullable in the port, so the <c>account == null</c> test becomes <c>account is null</c>.</item>
/// </list>
/// </remarks>
public class YearEndClosing : YearEndClosingAbstract
{
    private int closingAccountId = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        var acctSchema = new MAcctSchema(GetCtx(), GetAcctSchemaId(), Get_TrxName());
        closingAccountId = CreateAccount(GetElementValueId());
        if (closingAccountId == 0)
        {
            return "";
        }

        var journalBatch = new MJournalBatch(GetCtx(), 0, Get_TrxName());

        decimal? balance = 0m;
        var documentNo = Msg.Translate(Env.GetCtx(), "Closing") + "_" + GetDateAcct().ToString();
        journalBatch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_AD_Org_ID, GetOrgId());
        journalBatch.SetDateAcct(GetDateAcct());
        journalBatch.DateDoc = GetDateAcct();
        journalBatch.Description = documentNo;
        journalBatch.C_DocType_ID = GetDocTypeId();
        journalBatch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_DocumentNo, documentNo);
        journalBatch.GL_Category_ID = GetCategoryId();
        journalBatch.ControlAmt = 0m;
        journalBatch.C_Currency_ID = acctSchema.C_Currency_ID;
        journalBatch.Save();

        var whereClause = "accounttype IN ('E', 'R')  AND ISSUMMARY = 'N' AND c_Element_ID=?";
        var elementId = DB.GetSQLValueEx(
            Get_TrxName(),
            "SELECT C_Element_ID FROM C_AcctSchema_Element WHERE elementtype = 'AC' AND C_AcctSchema_ID=?",
            GetAcctSchemaId());
        var elementValues = new Query(GetCtx(), MElementValue.Table_Name, whereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(elementId)
            .SetOrderBy("value")
            .List<MElementValue>();
        foreach (var elementValue in elementValues)
        {
            log.Info(elementValue.Value ?? "");
            balance = SearchBalance(elementValue.C_ElementValue_ID);
            if (balance == 0m)
            {
                continue;
            }

            CreateJournal(elementValue, journalBatch, acctSchema, balance);
        }

        return "@Created@: " + journalBatch.GetDocumentNo();
    }

    /// <summary>
    /// Creates (or reuses) the closing account combination.
    /// </summary>
    /// <param name="elementValueId">Account element value id.</param>
    /// <returns>AD_ValidCombination_ID, or 0.</returns>
    private int CreateAccount(int elementValueId)
    {
        var account = MAccount.Get(
            GetCtx(),
            GetAD_Client_ID(),
            GetOrgId(),
            GetAcctSchemaId(),
            elementValueId,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            Get_TrxName());
        if (account is null)
        {
            return 0;
        }

        return account.GetID();
    }

    /// <summary>
    /// Creates and saves one closing journal for <paramref name="elementValue"/>.
    /// </summary>
    /// <param name="elementValue">Account element value to close.</param>
    /// <param name="journalBatch">Parent journal batch.</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <param name="balance">Balance to close.</param>
    /// <returns><see langword="true"/> when the lines were created.</returns>
    private bool CreateJournal(MElementValue elementValue, MJournalBatch journalBatch,
        MAcctSchema acctSchema, decimal? balance)
    {
        var journal = new MJournal(journalBatch);
        var accountId = CreateAccount(elementValue.C_ElementValue_ID);
        log.Info(elementValue.Value ?? "");
        journal.C_Currency_ID = acctSchema.C_Currency_ID;
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_C_AcctSchema_ID, acctSchema.GetID());
        journal.C_ConversionType_ID = MConversionType.GetDefault(GetAD_Client_ID());
        journal.Description = Msg.Translate(Env.GetCtx(), "Closing") + " " + elementValue.Value + " " + elementValue.Name;
        // Gap: DB.getDocumentNo(GetAD_Client_ID(), MJournal.Table_Name, Get_TrxName()) is not ported (see MJournal's
        // remarks); the journal No stays unset, exactly as MJournal's own constructor leaves it.
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_DocumentNo, null);
        journal.GL_Category_ID = GetCategoryId();
        journal.Save();
        if (!CreateLines(accountId, journal, elementValue, balance))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Creates the debit and credit journal lines.
    /// </summary>
    /// <param name="accountID">Account combination to close.</param>
    /// <param name="journal">Parent journal.</param>
    /// <param name="elementValue">Account element value to close.</param>
    /// <param name="balance">Balance to close.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool CreateLines(int accountID, MJournal journal,
        MElementValue elementValue, decimal? balance)
    {
        var accountType = elementValue.AccountType;
        var journalLine_debit = new MJournalLine(journal);
        var journalLine_credit = new MJournalLine(journal);
        if (balance == 0m)
        {
            return true;
        }

        if (accountType == MElementValue.ACCOUNTTYPE_Revenue)
        {
            journalLine_debit.C_ValidCombination_ID = closingAccountId;
            journalLine_debit.AmtSourceDr = -balance;
            journalLine_debit.Save();
            journalLine_credit.C_ValidCombination_ID = accountID;
            journalLine_credit.AmtSourceCr = -balance;
            journalLine_credit.Save();
        }
        else
        {
            journalLine_debit.C_ValidCombination_ID = closingAccountId;
            journalLine_debit.AmtSourceDr = balance;
            journalLine_debit.Save();
            journalLine_credit.C_ValidCombination_ID = accountID;
            journalLine_credit.AmtSourceCr = balance;
            journalLine_credit.Save();
        }

        return true;
    }

    /// <summary>
    /// Reads the account balance between the first period of the year and the accounting date.
    /// </summary>
    /// <param name="elementValueId">Account element value id.</param>
    /// <returns>Balance, or <see langword="null"/>.</returns>
    private decimal? SearchBalance(int elementValueId)
    {
        var parameters = new List<object?>();
        parameters.Add(MPeriod.GetFirstInYear(GetCtx(), GetDateAcct(), 0)!.StartDate);
        parameters.Add(GetDateAcct());
        parameters.Add(elementValueId);
        var sql = " SELECT COALESCE(sum(amtacctDr - amtacctCr), 0) FROM fact_acct f" +
            " WHERE (dateacct BETWEEN ? AND ? )" +
            " AND f.account_ID = ? ";
        var balance = DB.GetSQLValueBDEx(Get_TrxName(), sql, [.. parameters]);
        return balance;
    }
}
