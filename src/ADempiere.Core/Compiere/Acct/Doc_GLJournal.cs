using System.Data.Common;
using System.Text;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post GL Journal Documents.
/// <para>Table: GL_Journal (224); Document Types: GLJ.</para>
/// Port of <c>org.compiere.acct.Doc_GLJournal</c> (<c>Doc_GLJournal.java</c>, 173 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>? (line amounts) / <see cref="decimal"/> (balance); <c>Env.ZERO</c> -&gt;
/// <c>0m</c>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>.</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/> of
/// <see cref="Fact"/>.</description></item>
/// <item><description>GL_Journal/GL_JournalLine are ported as <see cref="MJournal"/> /
/// <see cref="MJournalLine"/> (they are <c>X_GL_Journal</c>/<c>X_GL_JournalLine</c> subclasses), so Java's
/// <c>MJournal.getPostingType()/getC_AcctSchema_ID()/getLines(false)</c> become the generated properties
/// <c>PostingType</c>, <c>C_AcctSchema_ID</c> and <see cref="MJournal.GetLines(bool)"/>; the line amounts are the
/// generated properties <c>AmtSourceDr</c>/<c>AmtSourceCr</c>/<c>AmtAcctDr</c>/<c>AmtAcctCr</c>/<c>Qty</c> and the
/// account is <see cref="MJournalLine.GetAccount_Combi"/>.</description></item>
/// <item><description>The <c>FactLine</c> returned by <c>fact.createLine(...)</c> is unused in Java (the call exists for
/// its side effect of adding the line to the fact), so the result is not assigned and no unused local is
/// produced.</description></item>
/// <item><description><c>Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; Java's <c>serialVersionUID</c> has no
/// counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type is passed as <see langword="null"/> (taken from
/// C_DocType).</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>DOCTYPE_GLJournal</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetDocumentType()</c>, <c>GetC_Currency_ID()</c>,
/// <c>ToString()</c>.</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>;
/// <c>Fact.CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>; <see cref="DocLine"/> ctor
/// <c>(PO, Doc)</c> and <c>SetAmount(decimal?, decimal?)</c>, <c>SetConvertedAmt(int, decimal?, decimal?)</c>,
/// <c>SetQty(decimal?, bool)</c>, <c>SetAccount(MAccount?)</c>, <c>GetAccount()</c>, <c>GetAmtSource()</c>,
/// <c>GetAmtSourceDr()</c>, <c>GetAmtSourceCr()</c>, <c>GetC_AcctSchema_ID()</c>.</para>
/// <para>Omitted Java members (and why): none.</para>
/// </remarks>
public class Doc_GLJournal : Doc
{
    /// <summary>Creates the posting document for a GL_Journal record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the GL_Journal row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_GLJournal(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(MJournal), rs, null, trxName)
    {
    } //	Doc_GL_Journal

    /// <summary>Posting Type.</summary>
    private string? m_PostingType = null;

    /// <summary>Accounting Schema of the journal.</summary>
    private int m_C_AcctSchema_ID = 0;

    /// <summary>
    /// Load Specific Document Details.
    /// </summary>
    /// <returns><see langword="null"/> (or an error message).</returns>
    protected override string? LoadDocumentDetails()
    {
        var journal = (MJournal)GetPO();
        m_PostingType = journal.PostingType;
        m_C_AcctSchema_ID = journal.C_AcctSchema_ID;

        //	Contained Objects
        var lines = LoadLines(journal);
        p_lines = lines;
        log.Fine("Lines=" + lines.Length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Journal Lines.
    /// </summary>
    /// <param name="journal">Journal.</param>
    /// <returns>DocLine array.</returns>
    private DocLine[] LoadLines(MJournal journal)
    {
        var list = new List<DocLine>();
        var lines = journal.GetLines(false);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var docLine = new DocLine(line, this);
            //  --  Source Amounts
            docLine.SetAmount(line.AmtSourceDr, line.AmtSourceCr);
            //  --  Converted Amounts
            docLine.SetConvertedAmt(m_C_AcctSchema_ID, line.AmtAcctDr, line.AmtAcctCr);
            //  --  Qty
            docLine.SetQty(line.Qty, false);
            //  --  Account
            var account = line.GetAccount_Combi();
            docLine.SetAccount(account);
            //	--	Organization of Line was set to Org of Account
            list.Add(docLine);
        }

        //	Return Array
        var size = list.Count;
        var dls = new DocLine[size];
        list.CopyTo(dls);
        return dls;
    } //	loadLines

    /// <summary>
    /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
    /// </summary>
    /// <returns>Positive amount, if total invoice is bigger than lines.</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        var sb = new StringBuilder(" [");
        //  Lines
        var pLines = p_lines!;
        for (var i = 0; i < pLines.Length; i++)
        {
            retValue += pLines[i].GetAmtSource();
            sb.Append('+').Append(pLines[i].GetAmtSource());
        }

        sb.Append(']');
        //
        log.Fine(ToString() + " Balance=" + retValue + sb.ToString());
        return retValue;
    } //	getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for GLJ.
    /// (only for the accounting scheme, it was created)
    /// <code>
    ///     account     DR          CR
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact list (empty for another accounting schema).</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        var facts = new List<Fact>();
        //	Other Acct Schema
        if (as_.C_AcctSchema_ID != m_C_AcctSchema_ID)
            return facts;

        //  create Fact Header
        var fact = new Fact(this, as_, m_PostingType);

        //  GLJ
        if (GetDocumentType()!.Equals(DOCTYPE_GLJournal, StringComparison.Ordinal))
        {
            //  account     DR      CR
            var pLines = p_lines!;
            for (var i = 0; i < pLines.Length; i++)
            {
                if (pLines[i].GetC_AcctSchema_ID() == as_.C_AcctSchema_ID)
                {
                    //	The fact line is not used, as in Java.
                    fact.CreateLine(pLines[i],
                        pLines[i].GetAccount(),
                        GetC_Currency_ID(),
                        pLines[i].GetAmtSourceDr(),
                        pLines[i].GetAmtSourceCr());
                }
            } //	for all lines
        }
        else
        {
            p_Error = "DocumentType unknown: " + GetDocumentType();
            log.Log(LogLevel.Severe, p_Error!);
            fact = null!;
        }

        //
        facts.Add(fact);
        return facts;
    } //	createFact
} //	Doc_GLJournal
