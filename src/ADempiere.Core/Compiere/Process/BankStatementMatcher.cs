using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Bank Statement Matching.
/// Port of <c>org.compiere.process.BankStatementMatcher</c> (171 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.compiere.process</c> → C# namespace <c>Compiere.Process</c>, so its eventual home is
/// <c>Compiere\Process\BankStatementMatcher.cs</c>.</para>
/// <para><b>Type substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see
/// cref="object"/>? (through the <see cref="SvrProcess"/> accessors); <c>String</c> → <see cref="string"/>?;
/// <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/> (the port's house rule for that Java type); <c>String.valueOf(int)</c> →
/// <see cref="object.ToString()"/>.</item>
/// <item>The Java field and loop-array type <c>MBankStatementMatcher[]</c> is the ported model
/// <see cref="MBankStatementMatcher"/>; <c>getMatchers(ctx, trxName)</c> → <see
/// cref="MBankStatementMatcher.GetMatchers"/>, which is nullable exactly where Java's array may be null (the
/// <c>length == 0</c> check is kept as Java writes it).</item>
/// <item><c>MBankStatementMatcher.getMatcher()</c> returns the ported <c>Compiere.Impexp.BankStatementMatcherInterface</c>?
/// now that the interface exists; <see cref="MBankStatementMatcher.IsMatcherValid"/> guarantees a non-null instance before
/// the call, so the matcher is null-forgiven (<c>!</c>) and <c>findMatch(...)</c> is the interface's
/// <see cref="Compiere.Impexp.BankStatementMatcherInterface.FindMatch(MBankStatementLine, List{int}?, List{int}?)"/> over
/// <see cref="MBankStatementLine"/> and <see cref="X_I_BankStatement"/>, called with Java's <c>null, null</c> lists (no
/// payment restriction). The result is the nullable <see cref="BankStatementMatchInfo"/> from <c>Compiere.Model</c>.</item>
/// <item><c>new X_I_BankStatement/getCtx()/get_TrxName()/getTable_ID()/getRecord_ID()</c> → the generated
/// <see cref="X_I_BankStatement"/> and the ported <see cref="SvrProcess"/> accessors; Java's generated
/// <c>getC_Payment_ID</c>/<c>getC_Invoice_ID</c>/<c>getC_BPartner_ID</c> setters and getters are the generated
/// properties, and <c>saveEx()</c> is <see cref="PO.SaveEx()"/>.</item>
/// <item><c>MBankStatement</c>/<c>MBankStatementLine</c>/<c>MBankStatementMatcher</c> are the ported models (the
/// statement model lives in <c>Compiere.Model.Documents</c>); the table ids are the generated
/// <c>Table_ID</c> constants (<c>I_BankStatement</c> = 600, <c>C_BankStatement</c> = 392,
/// <c>C_BankStatementLine</c> = 393).</item>
/// </list>
/// <para><b>Generated-row substitution in <see cref="MatchBankStatement"/></b>: Java's
/// <c>MBankStatement.getLines(boolean)</c> returns <c>MBankStatementLine[]</c>, but the ported
/// <see cref="MBankStatement.GetLines"/> still returns the generated <see cref="X_C_BankStatementLine"/> rows (its own
/// documented "line model is not ported" note is stale — the model exists now). The Java loop therefore became the same
/// loop over the generated rows: each row with no payment is loaded as the model by its
/// <c>C_BankStatementLine_ID</c> and matched, which is the same record, table and <c>Line</c> order the Java
/// <c>getLines</c> returns (plus the same <c>Set_TrxName</c> effect), so the behaviour is unchanged.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). The Java method comments keep their text in
/// the ported doc comments.</para>
/// </remarks>
public class BankStatementMatcher : SvrProcess
{
    /// <summary>Matchers.</summary>
    private MBankStatementMatcher[]? m_matchers = null;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            // Java skips a parameter whose value is null with an empty statement; the same test is written as the
            // non-null branch so the port has no empty if/else pair.
            if (para[i].GetParameter() is not null)
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        m_matchers = MBankStatementMatcher.GetMatchers(GetCtx(), Get_TrxName());
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    /// <remarks>Java declares <c>throws Exception</c>; C# has no checked exceptions.</remarks>
    protected override string? DoIt()
    {
        var tableId = GetTable_ID();
        var recordId = GetRecord_ID();
        if (m_matchers is null || m_matchers.Length == 0)
        {
            throw new InvalidOperationException("No Matchers found");
        }

        //
        log.Info("doIt - Table_ID=" + tableId + ", Record_ID=" + recordId + ", Matchers=" + m_matchers.Length);

        if (tableId == X_I_BankStatement.Table_ID)
        {
            return MatchImportBankStatement(new X_I_BankStatement(GetCtx(), recordId, Get_TrxName()));
        }

        if (tableId == MBankStatement.Table_ID)
        {
            return MatchBankStatement(new MBankStatement(GetCtx(), recordId, Get_TrxName()));
        }

        if (tableId == MBankStatementLine.Table_ID)
        {
            return MatchBankStatementLine(new MBankStatementLine(GetCtx(), recordId, Get_TrxName()));
        }

        return "??";
    } //	doIt

    /// <summary>
    /// Perform Match.
    /// </summary>
    /// <param name="ibs">import bank statement line.</param>
    /// <returns>Message.</returns>
    private string MatchImportBankStatement(X_I_BankStatement ibs)
    {
        if (m_matchers is null || ibs is null || ibs.C_Payment_ID != 0)
        {
            return "--";
        }

        log.Fine("" + ibs);
        BankStatementMatchInfo? info = null;
        for (var i = 0; i < m_matchers.Length; i++)
        {
            if (m_matchers[i].IsMatcherValid())
            {
                info = m_matchers[i].GetMatcher()!.FindMatch(ibs, null, null);
                if (info is not null && info.IsMatched())
                {
                    if (info.GetC_Payment_ID() > 0)
                    {
                        ibs.C_Payment_ID = info.GetC_Payment_ID();
                    }

                    if (info.GetC_Invoice_ID() > 0)
                    {
                        ibs.C_Invoice_ID = info.GetC_Invoice_ID();
                    }

                    if (info.GetC_BPartner_ID() > 0)
                    {
                        ibs.C_BPartner_ID = info.GetC_BPartner_ID();
                    }

                    ibs.SaveEx();
                    return "OK";
                }
            }
        } //	for all matchers

        return "--";
    }

    /// <summary>
    /// Perform Match.
    /// </summary>
    /// <param name="bsl">bank statement line.</param>
    /// <returns>Message.</returns>
    private string MatchBankStatementLine(MBankStatementLine bsl)
    {
        if (m_matchers is null || bsl is null || bsl.C_Payment_ID != 0)
        {
            return "--";
        }

        log.Fine("match - " + bsl);
        BankStatementMatchInfo? info = null;
        for (var i = 0; i < m_matchers.Length; i++)
        {
            if (m_matchers[i].IsMatcherValid())
            {
                info = m_matchers[i].GetMatcher()!.FindMatch(bsl, null, null);
                if (info is not null && info.IsMatched())
                {
                    if (info.GetC_Payment_ID() > 0)
                    {
                        bsl.C_Payment_ID = info.GetC_Payment_ID();
                    }

                    if (info.GetC_Invoice_ID() > 0)
                    {
                        bsl.C_Invoice_ID = info.GetC_Invoice_ID();
                    }

                    if (info.GetC_BPartner_ID() > 0)
                    {
                        bsl.C_BPartner_ID = info.GetC_BPartner_ID();
                    }

                    bsl.SaveEx();
                    return "OK";
                }
            }
        } //	for all matchers

        return "--";
    }

    /// <summary>
    /// Perform Match.
    /// </summary>
    /// <param name="bs">bank statement.</param>
    /// <returns>Message.</returns>
    private string MatchBankStatement(MBankStatement bs)
    {
        if (m_matchers is null || bs is null)
        {
            return "--";
        }

        log.Fine("match - " + bs);
        var count = 0;
        //	See the type remarks: the ported MBankStatement.GetLines still hands back the generated rows, so the Java
        //	MBankStatementLine[] is loaded from the same ids.
        var lines = bs.GetLines(false);
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].C_Payment_ID == 0)
            {
                MatchBankStatementLine(
                    new MBankStatementLine(GetCtx(), lines[i].C_BankStatementLine_ID, Get_TrxName()));
                count++;
            }
        }

        return count.ToString();
    }
} //	BankStatementMatcher
