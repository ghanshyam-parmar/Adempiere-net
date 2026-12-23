using System.Text;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Accounting Fact.
/// Port of <c>org.compiere.acct.Fact</c> (base/src/org/compiere/acct/Fact.java, 1,039 lines).
/// A <see cref="Fact"/> holds the <see cref="FactLine"/> entries of one document / accounting schema /
/// posting type combination and balances them.
/// </summary>
/// <remarks>
/// <para><b>Public surface</b> (Java member name, C# member name):</para>
/// <list type="bullet">
/// <item>Fact(Doc document, MAcctSchema acctSchema, String defaultPostingType) -> Fact(Doc, MAcctSchema, string?)</item>
/// <item>POST_Actual, POST_Budget, POST_Commitment, POST_Reservation -> const string (declared here, see substitutions)</item>
/// <item>dispose() -> Dispose()</item>
/// <item>createLine(DocLine, MAccount, int, BigDecimal, BigDecimal) -> CreateLine(DocLine?, MAccount?, int, decimal?, decimal?) : FactLine?</item>
/// <item>createLine(DocLine, MAccount accountDr, MAccount accountCr, int, BigDecimal) -> CreateLine(DocLine?, MAccount?, MAccount?, int, decimal) : FactLine?</item>
/// <item>createLine(DocLine, MAccount, int, BigDecimal) -> CreateLine(DocLine?, MAccount?, int, decimal) : FactLine?</item>
/// <item>add(FactLine) -> Add(FactLine); remove(FactLine) -> Remove(FactLine)</item>
/// <item>isPostingType(String) -> IsPostingType(string?); isConverted() -> IsConverted()</item>
/// <item>getAcctSchema() -> GetAcctSchema() : MAcctSchema</item>
/// <item>isSourceBalanced() -> IsSourceBalanced(); getSourceBalance() -> GetSourceBalance() : decimal</item>
/// <item>balanceSource() -> BalanceSource() : FactLine?</item>
/// <item>isSegmentBalanced() / isSegmentBalanced(String) -> IsSegmentBalanced() / IsSegmentBalanced(string?)</item>
/// <item>balanceSegments() -> BalanceSegments(); balanceSegment(String) -> private BalanceSegment(string?)</item>
/// <item>isAcctBalanced() -> IsAcctBalanced(); getAcctBalance() -> GetAcctBalance() : decimal</item>
/// <item>balanceAccounting() -> BalanceAccounting() : FactLine?</item>
/// <item>checkAccounts() -> CheckAccounts() : bool</item>
/// <item>toString() -> ToString(); getLines() -> GetLines() : FactLine[]</item>
/// <item>save(String) -> Save(string?) : bool; get_TrxName() -> Get_TrxName() : string?</item>
/// <item>Fact.Balance (inner class) -> nested public Fact.Balance with DR, CR, Add, GetBalance, GetPostBalance,
/// IsZeroBalance, IsReversal, ToString</item>
/// <item>getDocument() -> GetDocument() : Doc</item>
/// </list>
/// <para><b>Java -> C# substitutions used by this port:</b></para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> -> <see langword="decimal"/>; <c>BigDecimal</c> parameters that Java may pass as
/// <see langword="null"/> (amounts, quantities) -> <see langword="decimal"/>?; <c>signum()</c> comparisons ->
/// comparisons against <see cref="decimal.Zero"/>; <c>abs()</c> -> <see cref="Math.Abs"/>;
/// <c>negate()</c> -> <see cref="decimal.Negate"/>.</item>
/// <item><c>Env.ZERO</c> -> <see cref="decimal.Zero"/> (the ported <see cref="Env"/> declares no ZERO constant).</item>
/// <item><c>MFactAcct.POSTINGTYPE_Actual/Budget/Commitment/Reservation</c> -> the four public <c>POST_*</c>
/// constants declared here with the Java values ("A", "B", "E", "R"), because the ported <c>MFactAcct</c> does
/// not declare them.</item>
/// <item>Java instance logger <c>log = CLogger.getCLogger(getClass())</c> -> static
/// <c>s_log = CLogger.GetCLogger(typeof(Fact))</c> (house convention).</item>
/// <item><c>ArrayList&lt;FactLine&gt;</c> -> <c>List&lt;FactLine&gt;</c>; <c>HashMap&lt;Integer, BigDecimal&gt;</c> ->
/// <c>Dictionary&lt;int, decimal&gt;</c>; <c>HashMap&lt;Integer, Balance&gt;</c> -> <c>Dictionary&lt;int, Balance&gt;</c>;
/// <c>StringBuffer</c> -> <see cref="StringBuilder"/>; <c>Properties</c> -> <see cref="IDictionary{TKey,TValue}"/>
/// with <see langword="string"/> keys and <see langword="object"/>? values.</item>
/// <item><c>Doc.p_Error = value</c> (Java package-protected field assignment) -> <c>Doc.SetError(value)</c>, the
/// public setter of the Java class (C# has no package-visible protected access).</item>
/// <item><c>protected getSourceBalance()/getAcctBalance()</c> -> <c>public</c>: C# forbids new protected members in a
/// sealed class, and Java package visibility is wider than private (Doc_MatchInv uses <c>fact.getSourceBalance()</c>).</item>
/// </list>
/// <para><b>Omitted members (with reasons):</b></para>
/// <list type="bullet">
/// <item><c>distribute()</c> - needs <c>org.compiere.model.MDistribution</c> and <c>MDistributionLine</c>
/// (<c>MDistribution.get(...)</c>, <c>getLines</c>, <c>getPercentTotal</c>, <c>isCreateReversal</c>,
/// <c>distribute(...)</c>, <c>FactLine.reverse/addDescription/setLine_ID/getC_Campaign_ID/...</c>) and
/// <c>I_C_BankStatement.Table_ID</c>; none of those classes exists in the C# port and the task forbids inventing
/// them. NOTE: <c>Doc.post()</c> calls <c>fact.distribute()</c> (Doc.java:924), so the Doc port needs a decision
/// here (port MDistribution, or provide a stub) before posting compiles.</item>
/// <item><c>set_TrxName(String)</c> - <c>private</c> and unused even in Java (<c>@SuppressWarnings("unused")</c>).</item>
/// <item><c>serialVersionUID</c> - Java serialization artifact; no equivalent.</item>
/// <item>Java import <c>MDocType</c> - imported but never used in Java (the document supplies the doc type).</item>
/// </list>
/// <para><b>Assumed surface of the classes ported in parallel (no other class is invented here):</b></para>
/// <list type="bullet">
/// <item><c>Compiere.Acct.FactLine</c>: ctor (IDictionary&lt;string, object?&gt; ctx, int AD_Table_ID, int Record_ID,
/// int Line_ID, string? trxName); SetDocumentInfo(Doc?, DocLine?); SetPostingType(string?); SetAccount(MAcctSchema,
/// MAccount); SetAmtSource(int C_Currency_ID, decimal? AmtSourceDr, decimal? AmtSourceCr) : bool; SetAmtAcct(decimal?,
/// decimal?); Convert() : bool; GetSourceBalance(), GetAcctBalance() : decimal; IsBalanceSheet(), IsDrSourceBalance() :
/// bool; CurrencyCorrect(decimal); GetAccount() : MAccount?; GetAD_Org_ID() : int; SetAD_Org_ID(int); Save(string?) :
/// bool; ToString(). Amount DR/CR are read through the generated X_Fact_Acct properties <c>AmtSourceDr</c>/
/// <c>AmtSourceCr</c> (decimal?) because the generated column accessors are the only certain getters.</item>
/// <item><c>Compiere.Acct.Doc</c>: GetCtx() : IDictionary&lt;string, object?&gt;; Get_Table_ID(), Get_ID() : int;
/// GetTrxName() : string?; GetC_Currency_ID() : int; IsMultiCurrency() : bool; SetError(string?) (Java <c>setError</c>);
/// ToString().</item>
/// <item><c>Compiere.Acct.DocLine</c>: Get_ID() : int; GetQty() : decimal?; GetAmtAcctDr(), GetAmtAcctCr() : decimal?;
/// ToString().</item>
/// </list>
/// <para><b>Version note:</b> this source version of Fact.java has <c>createLine</c>/<c>add</c>/<c>remove</c>/
/// <c>getLines</c>/<c>balanceSource</c>/<c>balanceAccounting</c>; it has no <c>create()</c>, <c>addLine()</c>,
/// <c>balance()</c>, <c>getBalance()</c>, <c>getDocumentNo()</c>, <c>getDateAcct()</c>, <c>getPostingType()</c>,
/// <c>getDescription()</c>, <c>getC_AcctSchema_ID()</c>, <c>getC_Currency_ID()</c> or <c>getAD_Org_ID()</c> - those
/// members come from FactLine/X_Fact_Acct in the Java class hierarchy and are not part of this class.</para>
/// </remarks>
public sealed class Fact
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(Fact));

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="document">pointer to document</param>
    /// <param name="acctSchema">Account Schema to create accounts</param>
    /// <param name="defaultPostingType">the default Posting type (actual,..) for this posting</param>
    public Fact(Doc document, MAcctSchema acctSchema, string? defaultPostingType)
    {
        m_doc = document;
        m_acctSchema = acctSchema;
        m_postingType = defaultPostingType;
        // Fix [ 1884676 ] Fact not setting transaction
        m_trxName = document.GetTrxName();
        //
        s_log.Config(ToString());
    }   //	Fact

    /// <summary>Document.</summary>
    private readonly Doc m_doc;

    /// <summary>Accounting Schema.</summary>
    private readonly MAcctSchema m_acctSchema;

    /// <summary>Transaction.</summary>
    private string? m_trxName;

    /// <summary>Posting Type.</summary>
    private readonly string? m_postingType;

    /// <summary>Actual Balance Type.</summary>
    public const string POST_Actual = "A";

    /// <summary>Budget Balance Type.</summary>
    public const string POST_Budget = "B";

    /// <summary>Encumbrance Posting.</summary>
    public const string POST_Commitment = "E";

    /// <summary>Encumbrance Posting.</summary>
    public const string POST_Reservation = "R";


    /// <summary>Is converted (Java <c>m_converted</c>).</summary>
    private bool m_converted = false;

    /// <summary>Lines.</summary>
    private List<FactLine> m_lines = new();

    /// <summary>
    /// Dispose.
    /// </summary>
    public void Dispose()
    {
        m_lines.Clear();
        m_lines = null!;
    }   //  dispose

    /// <summary>
    /// Create and convert Fact Line.
    /// Used to create a DR and/or CR entry.
    /// </summary>
    /// <param name="docLine">the document line or null</param>
    /// <param name="account">if null, line is not created</param>
    /// <param name="C_Currency_ID">the currency</param>
    /// <param name="debitAmt">debit amount, can be null</param>
    /// <param name="creditAmt">credit amount, can be null</param>
    /// <returns>Fact Line</returns>
    public FactLine? CreateLine(DocLine? docLine, MAccount? account,
        int C_Currency_ID, decimal? debitAmt, decimal? creditAmt)
    {
        //	s_log.Fine("createLine - " + account	+ " - Dr=" + debitAmt + ", Cr=" + creditAmt);

        //  Data Check
        if (account is null)
        {
            s_log.Info("No account for " + docLine
                + ": Amt=" + debitAmt + "/" + creditAmt
                + " - " + ToString());
            return null;
        }
        //
        var line = new FactLine(m_doc.GetCtx(), m_doc.Get_Table_ID(),
            m_doc.Get_ID(),
            docLine is null ? 0 : docLine.Get_ID(), m_trxName);
        //  Set Info & Account
        line.SetDocumentInfo(m_doc, docLine);
        line.SetPostingType(m_postingType);
        line.SetAccount(m_acctSchema, account);

        //  Amounts - one needs to not zero
        if (!line.SetAmtSource(C_Currency_ID, debitAmt, creditAmt))
        {
            decimal? qty = docLine?.GetQty();
            if (docLine is null || qty is null || qty == decimal.Zero)
            {
                s_log.Fine("Both amounts & qty = 0/Null - " + docLine
                    + " - " + ToString());
                return null;
            }
            s_log.Fine("Both amounts = 0/Null, Qty=" + docLine.GetQty() + " - " + docLine
                + " - " + ToString());
        }
        //  Convert
        line.Convert();
        //  Optionally overwrite Acct Amount
        if (docLine is not null
            && (docLine.GetAmtAcctDr() is not null || docLine.GetAmtAcctCr() is not null))
            line.SetAmtAcct(docLine.GetAmtAcctDr(), docLine.GetAmtAcctCr());
        //
        s_log.Fine(line.ToString());
        Add(line);
        return line;
    }	//	createLine

    /// <summary>
    /// Add Fact Line.
    /// </summary>
    /// <param name="line">fact line</param>
    public void Add(FactLine line)
    {
        m_lines.Add(line);
    }   //  add

    /// <summary>
    /// Remove Fact Line.
    /// </summary>
    /// <param name="line">fact line</param>
    public void Remove(FactLine line)
    {
        m_lines.Remove(line);
    }   //  remove

    /// <summary>
    /// Create and convert Fact Line.
    /// Used to create either a DR or CR entry.
    /// </summary>
    /// <param name="docLine">Document Line or null</param>
    /// <param name="accountDr">Account to be used if Amt is DR balance</param>
    /// <param name="accountCr">Account to be used if Amt is CR balance</param>
    /// <param name="C_Currency_ID">Currency</param>
    /// <param name="Amt">if negative Cr else Dr</param>
    /// <returns>FactLine</returns>
    public FactLine? CreateLine(DocLine? docLine, MAccount? accountDr, MAccount? accountCr,
        int C_Currency_ID, decimal Amt)
    {
        if (Amt < decimal.Zero)
            return CreateLine(docLine, accountCr, C_Currency_ID, null, Math.Abs(Amt));
        else
            return CreateLine(docLine, accountDr, C_Currency_ID, Amt, null);
    }   //  createLine

    /// <summary>
    /// Create and convert Fact Line.
    /// Used to create either a DR or CR entry.
    /// </summary>
    /// <param name="docLine">Document line or null</param>
    /// <param name="account">Account to be used</param>
    /// <param name="C_Currency_ID">Currency</param>
    /// <param name="Amt">if negative Cr else Dr</param>
    /// <returns>FactLine</returns>
    public FactLine? CreateLine(DocLine? docLine, MAccount? account,
        int C_Currency_ID, decimal Amt)
    {
        if (Amt < decimal.Zero)
            return CreateLine(docLine, account, C_Currency_ID, null, Math.Abs(Amt));
        else
            return CreateLine(docLine, account, C_Currency_ID, Amt, null);
    }   //  createLine

    /// <summary>
    /// Is Posting Type.
    /// </summary>
    /// <param name="postingType">see POST_*</param>
    /// <returns>true if document is posting type</returns>
    public bool IsPostingType(string? postingType)
    {
        return string.Equals(m_postingType, postingType, StringComparison.Ordinal);
    }   //  isPostingType

    /// <summary>
    /// Is converted.
    /// </summary>
    /// <returns>true if converted</returns>
    public bool IsConverted()
    {
        return m_converted;
    }	//	isConverted

    /// <summary>
    /// Get AcctSchema.
    /// </summary>
    /// <returns>AcctSchema</returns>
    public MAcctSchema GetAcctSchema()
    {
        return m_acctSchema;
    }	//	getAcctSchema


    /**************************************************************************
     *	Are the lines Source Balanced
     *  @return true if source lines balanced
     */
    /// <summary>
    /// Are the lines Source Balanced.
    /// </summary>
    /// <returns>true if source lines balanced</returns>
    public bool IsSourceBalanced()
    {
        //AZ Goodwill
        //  Multi-Currency documents are source balanced by definition
        //  No lines -> balanced
        if (m_lines.Count == 0 || m_doc.IsMultiCurrency())
            return true;
        decimal balance = GetSourceBalance();
        bool retValue = balance == decimal.Zero;
        if (retValue)
            s_log.Finer(ToString());
        else
            s_log.Warning("NO - Diff=" + balance + " - " + ToString());
        return retValue;
    }	//	isSourceBalanced

    /// <summary>
    /// Return Source Balance.
    /// </summary>
    /// <returns>source balance</returns>
    public decimal GetSourceBalance()
    {
        decimal result = decimal.Zero;
        for (int i = 0; i < m_lines.Count; i++)
        {
            FactLine line = m_lines[i];
            result = result + line.GetSourceBalance();
        }
        //	s_log.Fine("getSourceBalance - " + result.ToString());
        return result;
    }	//	getSourceBalance

    /// <summary>
    /// Create Source Line for Suspense Balancing.
    /// Only if Suspense Balancing is enabled and not a multi-currency document
    /// (double check as otherwise the rule should not have fired).
    /// If not balanced create balancing entry in currency of the document.
    /// </summary>
    /// <returns>FactLine</returns>
    public FactLine? BalanceSource()
    {
        if (!m_acctSchema.IsSuspenseBalancing() || m_doc.IsMultiCurrency())
            return null;
        decimal diff = GetSourceBalance();
        s_log.Finer("Diff=" + diff);

        //  new line
        var line = new FactLine(m_doc.GetCtx(), m_doc.Get_Table_ID(),
            m_doc.Get_ID(), 0, m_trxName);
        line.SetDocumentInfo(m_doc, null);
        line.SetPostingType(m_postingType);

        //	Account
        line.SetAccount(m_acctSchema, m_acctSchema.GetSuspenseBalancing_Acct());

        //  Amount
        if (diff < decimal.Zero)   //  negative balance => DR
            line.SetAmtSource(m_doc.GetC_Currency_ID(), Math.Abs(diff), decimal.Zero);
        else                                //  positive balance => CR
            line.SetAmtSource(m_doc.GetC_Currency_ID(), decimal.Zero, diff);

        //  Convert
        line.Convert();
        //
        s_log.Fine(line.ToString());
        m_lines.Add(line);
        return line;
    }   //  balancingSource


    /**************************************************************************
     *  Are all segments balanced
     *  @return true if segments are balanced
     */
    /// <summary>
    /// Are all segments balanced.
    /// </summary>
    /// <returns>true if segments are balanced</returns>
    public bool IsSegmentBalanced()
    {
        //AZ Goodwill
        //  Multi-Currency documents are source balanced by definition
        //  No lines -> balanced
        if (m_lines.Count == 0 || m_doc.IsMultiCurrency())
            return true;

        MAcctSchemaElement[] elements = m_acctSchema.GetAcctSchemaElements();
        //  check all balancing segments
        for (int i = 0; i < elements.Length; i++)
        {
            MAcctSchemaElement ase = elements[i];
            if ("Y".Equals(ase.IsBalanced, StringComparison.Ordinal) && !IsSegmentBalanced(ase.ElementType))
                return false;
        }
        return true;
    }   //  isSegmentBalanced

    /// <summary>
    /// Is Source Segment balanced.
    /// Implemented only for Org.
    /// Other sensible candidates are Project, User1/2.
    /// </summary>
    /// <param name="segmentType">see AcctSchemaElement.SEGMENT_*</param>
    /// <returns>true if segments are balanced</returns>
    public bool IsSegmentBalanced(string? segmentType)
    {
        if (string.Equals(segmentType, MAcctSchemaElement.ELEMENTTYPE_Organization, StringComparison.Ordinal))
        {
            var map = new Dictionary<int, decimal>();
            //  Add up values by key
            for (int i = 0; i < m_lines.Count; i++)
            {
                FactLine line = m_lines[i];
                int key = line.GetAD_Org_ID();
                decimal bal = line.GetSourceBalance();
                if (map.TryGetValue(key, out decimal oldBal))
                    bal = bal + oldBal;
                map[key] = bal;
                //	System.out.println("Add Key=" + key + ", Bal=" + bal + " <- " + line);
            }
            //  check if all keys are zero
            foreach (decimal bal in map.Values)
            {
                if (bal != decimal.Zero)
                {
                    map.Clear();
                    s_log.Warning("(" + segmentType + ") NO - " + ToString() + ", Balance=" + bal);
                    return false;
                }
            }
            map.Clear();
            s_log.Finer("(" + segmentType + ") - " + ToString());
            return true;
        }
        s_log.Finer("(" + segmentType + ") (not checked) - " + ToString());
        return true;
    }   //  isSegmentBalanced

    /// <summary>
    /// Balance all segments.
    /// - For all balancing segments
    ///     - For all segment values
    ///         - If balance is not 0 create dueTo/dueFrom line
    ///             overwriting the segment value
    /// </summary>
    public void BalanceSegments()
    {
        MAcctSchemaElement[] elements = m_acctSchema.GetAcctSchemaElements();
        //  check all balancing segments
        for (int i = 0; i < elements.Length; i++)
        {
            MAcctSchemaElement ase = elements[i];
            if ("Y".Equals(ase.IsBalanced, StringComparison.Ordinal))
                BalanceSegment(ase.ElementType);
        }
    }   //  balanceSegments

    /// <summary>
    /// Balance Source Segment.
    /// </summary>
    /// <param name="elementType">segment element type</param>
    private void BalanceSegment(string? elementType)
    {
        //  no lines -> balanced
        if (m_lines.Count == 0)
            return;

        s_log.Fine("(" + elementType + ") - " + ToString());

        //  Org
        if (string.Equals(elementType, MAcctSchemaElement.ELEMENTTYPE_Organization, StringComparison.Ordinal))
        {
            var map = new Dictionary<int, Balance>();
            //  Add up values by key
            for (int i = 0; i < m_lines.Count; i++)
            {
                FactLine line = m_lines[i];
                int key = line.GetAD_Org_ID();
                //	BigDecimal balance = line.getSourceBalance();
                if (!map.TryGetValue(key, out Balance? oldBalance))
                {
                    oldBalance = new Balance(line.AmtSourceDr ?? decimal.Zero, line.AmtSourceCr ?? decimal.Zero);
                    map[key] = oldBalance;
                }
                else
                    oldBalance.Add(line.AmtSourceDr ?? decimal.Zero, line.AmtSourceCr ?? decimal.Zero);
                //	s_log.Info("Key=" + key + ", Balance=" + balance + " - " + line);
            }

            //  Create entry for non-zero element
            foreach (KeyValuePair<int, Balance> entry in map)
            {
                int key = entry.Key;
                Balance difference = entry.Value;
                s_log.Info(elementType + "=" + key + ", " + difference);
                //
                if (!difference.IsZeroBalance())
                {
                    //  Create Balancing Entry
                    var line = new FactLine(m_doc.GetCtx(), m_doc.Get_Table_ID(),
                        m_doc.Get_ID(), 0, m_trxName);
                    line.SetDocumentInfo(m_doc, null);
                    line.SetPostingType(m_postingType);
                    //  Amount & Account
                    if (difference.GetBalance() < decimal.Zero)
                    {
                        if (difference.IsReversal())
                        {
                            line.SetAccount(m_acctSchema, m_acctSchema.GetDueTo_Acct(elementType));
                            line.SetAmtSource(m_doc.GetC_Currency_ID(), decimal.Zero, difference.GetPostBalance());
                        }
                        else
                        {
                            line.SetAccount(m_acctSchema, m_acctSchema.GetDueFrom_Acct(elementType));
                            line.SetAmtSource(m_doc.GetC_Currency_ID(), difference.GetPostBalance(), decimal.Zero);
                        }
                    }
                    else
                    {
                        if (difference.IsReversal())
                        {
                            line.SetAccount(m_acctSchema, m_acctSchema.GetDueFrom_Acct(elementType));
                            line.SetAmtSource(m_doc.GetC_Currency_ID(), difference.GetPostBalance(), decimal.Zero);
                        }
                        else
                        {
                            line.SetAccount(m_acctSchema, m_acctSchema.GetDueTo_Acct(elementType));
                            line.SetAmtSource(m_doc.GetC_Currency_ID(), decimal.Zero, difference.GetPostBalance());
                        }
                    }
                    line.Convert();
                    line.SetAD_Org_ID(key);
                    //
                    m_lines.Add(line);
                    s_log.Fine("(" + elementType + ") - " + line);
                }
            }
            map.Clear();
        }
    }   //  balanceSegment


    /**************************************************************************
     *	Are the lines Accounting Balanced
     *  @return true if accounting lines are balanced
     */
    /// <summary>
    /// Are the lines Accounting Balanced.
    /// </summary>
    /// <returns>true if accounting lines are balanced</returns>
    public bool IsAcctBalanced()
    {
        //  no lines -> balanced
        if (m_lines.Count == 0)
            return true;
        decimal balance = GetAcctBalance();
        bool retValue = balance == decimal.Zero;
        if (retValue)
            s_log.Finer(ToString());
        else
            s_log.Warning("NO - Diff=" + balance + " - " + ToString());
        return retValue;
    }	//	isAcctBalanced

    /// <summary>
    /// Return Accounting Balance.
    /// </summary>
    /// <returns>true if accounting lines are balanced</returns>
    public decimal GetAcctBalance()
    {
        decimal result = decimal.Zero;
        for (int i = 0; i < m_lines.Count; i++)
        {
            FactLine line = m_lines[i];
            result = result + line.GetAcctBalance();
        }
        //	s_log.Fine(result.ToString());
        return result;
    }	//	getAcctBalance

    /// <summary>
    /// Balance Accounting Currency.
    /// If the accounting currency is not balanced,
    ///     if Currency balancing is enabled
    ///         create a new line using the currency balancing account with zero source balance
    ///     or
    ///         adjust the line with the largest balance sheet account
    ///         or if no balance sheet account exist, the line with the largest amount
    /// </summary>
    /// <returns>FactLine</returns>
    public FactLine? BalanceAccounting()
    {
        decimal diff = GetAcctBalance();		//	DR-CR
        s_log.Fine("Balance=" + diff
            + ", CurrBal=" + m_acctSchema.IsCurrencyBalancing()
            + " - " + ToString());
        FactLine? line = null;

        decimal BSamount = decimal.Zero;
        FactLine? BSline = null;
        decimal PLamount = decimal.Zero;
        FactLine? PLline = null;

        //  Find line biggest BalanceSheet or P&L line
        for (int i = 0; i < m_lines.Count; i++)
        {
            FactLine l = m_lines[i];
            decimal amt = Math.Abs(l.GetAcctBalance());
            if (l.IsBalanceSheet() && amt > BSamount)
            {
                BSamount = amt;
                BSline = l;
            }
            else if (!l.IsBalanceSheet() && amt > PLamount)
            {
                PLamount = amt;
                PLline = l;
            }
        }

        //  Create Currency Balancing Entry
        if (m_acctSchema.IsCurrencyBalancing())
        {
            line = new FactLine(m_doc.GetCtx(), m_doc.Get_Table_ID(),
                m_doc.Get_ID(), 0, m_trxName);
            line.SetDocumentInfo(m_doc, null);
            line.SetPostingType(m_postingType);
            line.SetAccount(m_acctSchema, m_acctSchema.GetCurrencyBalancing_Acct());

            //  Amount
            line.SetAmtSource(m_doc.GetC_Currency_ID(), decimal.Zero, decimal.Zero);
            line.Convert();
            //	Accounted
            decimal drAmt = decimal.Zero;
            decimal crAmt = decimal.Zero;
            bool isDR = diff < decimal.Zero;
            decimal difference = Math.Abs(diff);
            if (isDR)
                drAmt = difference;
            else
                crAmt = difference;
            //	Switch sides
            bool switchIt = BSline is not null
                && ((BSline.IsDrSourceBalance() && isDR)
                    || (!BSline.IsDrSourceBalance() && !isDR));
            if (switchIt)
            {
                drAmt = decimal.Zero;
                crAmt = decimal.Zero;
                if (isDR)
                    crAmt = decimal.Negate(difference);
                else
                    drAmt = decimal.Negate(difference);
            }
            line.SetAmtAcct(drAmt, crAmt);
            s_log.Fine(line.ToString());
            m_lines.Add(line);
        }
        else	//  Adjust biggest (Balance Sheet) line amount
        {
            if (BSline is not null)
                line = BSline;
            else
                line = PLline;
            if (line is null)
                s_log.Severe("No Line found");
            else
            {
                s_log.Fine("Adjusting Amt=" + diff + "; Line=" + line);
                line.CurrencyCorrect(diff);
                s_log.Fine(line.ToString());
            }
        }   //  correct biggest amount

        return line;
    }   //  balanceAccounting

    /// <summary>
    /// Check Accounts of Fact Lines.
    /// </summary>
    /// <returns>true if success</returns>
    public bool CheckAccounts()
    {
        //  no lines -> nothing to distribute
        if (m_lines.Count == 0)
            return true;

        //	For all fact lines
        for (int i = 0; i < m_lines.Count; i++)
        {
            FactLine line = m_lines[i];
            MAccount? account = line.GetAccount();
            if (account is null)
            {
                s_log.Warning("No Account for " + line);
                return false;
            }
            MElementValue? ev = account.GetAccount();
            if (ev is null)
            {
                s_log.Warning("No Element Value for " + account
                    + ": " + line);
                m_doc.SetError(account.ToString());
                return false;
            }
            if ("Y".Equals(ev.IsSummary, StringComparison.Ordinal))
            {
                s_log.Warning("Cannot post to Summary Account " + ev
                    + ": " + line);
                m_doc.SetError(ev.ToString());
                return false;
            }
            if (!"Y".Equals(ev.IsActive, StringComparison.Ordinal))
            {
                s_log.Warning("Cannot post to Inactive Account " + ev
                    + ": " + line);
                m_doc.SetError(ev.ToString());
                return false;
            }

        }	//	for all lines

        return true;
    }	//	checkAccounts

    //	NOTE: Java's distribute() is omitted - it needs the unported MDistribution/MDistributionLine and
    //	I_C_BankStatement.Table_ID. See the type remarks. Doc.post() (Doc.java:924) calls it.

    /**************************************************************************
     * String representation
     * @return String
     */
    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>info</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("Fact[");
        sb.Append(m_doc.ToString());
        sb.Append(',').Append(m_acctSchema.ToString());
        sb.Append(",PostType=").Append(m_postingType);
        sb.Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Get Lines.
    /// </summary>
    /// <returns>FactLine Array</returns>
    public FactLine[] GetLines()
    {
        FactLine[] temp = new FactLine[m_lines.Count];
        m_lines.CopyTo(temp);
        return temp;
    }	//	getLines

    /// <summary>
    /// Save Fact.
    /// </summary>
    /// <param name="trxName">transaction</param>
    /// <returns>true if all lines were saved</returns>
    public bool Save(string? trxName)
    {
        m_trxName = trxName;
        //  save Lines
        for (int i = 0; i < m_lines.Count; i++)
        {
            FactLine fl = m_lines[i];
            //	s_log.Fine("save - " + fl);
            if (!fl.Save(trxName))  //  abort on first error
                return false;
        }
        return true;
    }   //  commit

    /// <summary>
    /// Get Transaction.
    /// </summary>
    /// <returns>trx</returns>
    public string? Get_TrxName()
    {
        return m_trxName;
    }	//	getTrxName

    //	NOTE: Java's private, unused set_TrxName(String) is omitted (dead code, @SuppressWarnings("unused")).

    /// <summary>
    /// Fact Balance Utility.
    /// </summary>
    public class Balance
    {
        /// <summary>
        /// New Balance.
        /// </summary>
        /// <param name="dr">DR</param>
        /// <param name="cr">CR</param>
        public Balance(decimal dr, decimal cr)
        {
            DR = dr;
            CR = cr;
        }

        /// <summary>DR Amount.</summary>
        public decimal DR = decimal.Zero;

        /// <summary>CR Amount.</summary>
        public decimal CR = decimal.Zero;

        /// <summary>
        /// Add.
        /// </summary>
        /// <param name="dr">DR</param>
        /// <param name="cr">CR</param>
        public void Add(decimal dr, decimal cr)
        {
            DR = DR + dr;
            CR = CR + cr;
        }

        /// <summary>
        /// Get Balance.
        /// </summary>
        /// <returns>balance</returns>
        public decimal GetBalance()
        {
            return DR - CR;
        }	//	getBalance

        /// <summary>
        /// Get Post Balance.
        /// </summary>
        /// <returns>absolute balance - negative if reversal</returns>
        public decimal GetPostBalance()
        {
            decimal bd = Math.Abs(GetBalance());
            if (IsReversal())
                return decimal.Negate(bd);
            return bd;
        }	//	getPostBalance

        /// <summary>
        /// Zero Balance.
        /// </summary>
        /// <returns>true if 0</returns>
        public bool IsZeroBalance()
        {
            return GetBalance() == decimal.Zero;
        }	//	isZeroBalance

        /// <summary>
        /// Reversal.
        /// </summary>
        /// <returns>true if both DR/CR are negative or zero</returns>
        public bool IsReversal()
        {
            return DR <= decimal.Zero && CR <= decimal.Zero;
        }	//	isReversal

        /// <summary>
        /// String Representation.
        /// </summary>
        /// <returns>info</returns>
        public override string ToString()
        {
            var sb = new StringBuilder("Balance[");
            sb.Append("DR=").Append(DR)
                .Append("-CR=").Append(CR)
                .Append(" = ").Append(GetBalance())
                .Append(']');
            return sb.ToString();
        } //	toString

    }	//	Balance

    /// <summary>
    /// get Document.
    /// </summary>
    /// <returns>document</returns>
    public Doc GetDocument()
    {
        return m_doc;
    }


    /// <summary>
    /// GL Distribution of Fact Lines (Java's <c>distribute</c>).
    /// </summary>
    /// <returns>true if success</returns>
    /// <remarks>
    /// Documented substitution: <c>I_C_BankStatement.Table_ID</c> (generated interface absent) is read from
    /// <c>X_C_BankStatement.Table_ID</c>, the same dictionary value.
    /// </remarks>
    public bool Distribute()
    {
        // No lines -> nothing to distribute.
        if (m_lines.Count == 0)
        {
            return true;
        }

        var newLines = new List<FactLine>();
        // For all fact lines.
        for (var i = 0; i < m_lines.Count; i++)
        {
            var factLineSource = m_lines[i];
            var distributions = MDistribution.Get(
                factLineSource.GetCtx(),
                factLineSource.GetC_AcctSchema_ID(),
                m_postingType, m_doc.GetC_DocType_ID(),
                factLineSource.GetAD_Org_ID(), factLineSource.GetAccount_ID(),
                factLineSource.GetM_Product_ID(), factLineSource.GetC_BPartner_ID(),
                factLineSource.GetC_Project_ID(),
                factLineSource.GetC_Campaign_ID(), factLineSource.GetC_Activity_ID(),
                factLineSource.GetAD_OrgTrx_ID(),
                factLineSource.GetC_SalesRegion_ID(), factLineSource.GetC_LocTo_ID(),
                factLineSource.GetC_LocFrom_ID(),
                factLineSource.GetUser1_ID(), factLineSource.GetUser2_ID(),
                factLineSource.GetUser3_ID(), factLineSource.GetUser4_ID(),
                factLineSource.GetDateAcct() ?? DateTime.MinValue);
            if (distributions is null || distributions.Count == 0)
            {
                continue;
            }

            // End AZ.
            // Just the first.
            if (distributions.Count > 1)
            {
                s_log.Warning("More then one Distributiion for " + factLineSource.GetAccount());
                // throw new AdempiereException("More then one Distribution for " + dLine.getAccount());
            }

            var distribution = distributions[0];
            // Set the transaction name based on posting document, if not a null trx name is used based on the cache
            // causing the lock database.
            distribution.Set_TrxName(Get_TrxName());
            var distributionLines = distribution.GetLines(false);
            if ((distribution.PercentTotal ?? 0m) != 0m)
            {
                // FR 2685367 - GL Distribution delete line instead reverse.
                if (distribution.IsCreateReversal == "Y")
                {
                    // Add Reversal.
                    var reversal = factLineSource.Reverse(distribution.Name);
                    s_log.Info("Reversal=" + reversal);
                    newLines.Add(reversal); // saved in postCommit
                }
                else
                {
                    var distributionLine = distributionLines.FirstOrDefault();
                    if (distributionLine is not null
                        && distributionLine.OverwritePostingType == "Y"
                        && distributionLine.PostingType is not null
                        && distribution.PostingType is not null
                        && !distribution.PostingType.Equals(distributionLine.PostingType)
                        && (distributionLine.Percent ?? 0m) == 0m)
                    {
                        // Java's empty statement: keep the line.
                    }
                    else
                    {
                        // Delete the line being distributed.
                        m_lines.RemoveAt(i); // or it could be m_lines.remove(dLine);
                        i--;
                    }
                }
            }

            // Prepare.
            distribution.Distribute(factLineSource.GetAccount()!, factLineSource.GetSourceBalance(),
                factLineSource.GetQty(), factLineSource.GetC_Currency_ID(), Math.Sign(m_doc.GetAmount()));
            foreach (var distributionLine in distributionLines)
            {
                var factLine = new FactLine(m_doc.GetCtx(), m_doc.Get_Table_ID(), m_doc.Get_ID(), 0, m_trxName);
                // Set Info & Account.
                factLine.SetDocumentInfo(m_doc, factLineSource.GetDocLine());
                factLine.SetAccount(m_acctSchema, distributionLine.GetAccount()!);
                if (factLine.GetLine_ID() <= 0 && factLineSource.GetLine_ID() > 0)
                {
                    factLine.SetLine_ID(factLineSource.GetLine_ID());
                }

                if (factLine.GetAD_OrgTrx_ID() <= 0 && factLineSource.GetAD_OrgTrx_ID() > 0)
                {
                    factLine.SetAD_OrgTrx_ID(factLineSource.GetAD_OrgTrx_ID());
                }

                if (factLine.GetC_Campaign_ID() <= 0 && factLineSource.GetC_Campaign_ID() > 0)
                {
                    factLine.SetC_Campaign_ID(factLineSource.GetC_Campaign_ID());
                }

                if (factLine.GetC_Project_ID() <= 0 && factLineSource.GetC_Project_ID() > 0)
                {
                    factLine.SetC_Project_ID(factLineSource.GetC_Project_ID());
                }

                if (factLine.GetC_ProjectPhase_ID() <= 0 && factLineSource.GetC_ProjectPhase_ID() > 0)
                {
                    factLine.SetC_ProjectPhase_ID(factLineSource.GetC_ProjectPhase_ID());
                }

                if (factLine.GetC_ProjectTask_ID() <= 0 && factLineSource.GetC_ProjectTask_ID() > 0)
                {
                    factLine.SetC_ProjectTask_ID(factLineSource.GetC_ProjectTask_ID());
                }

                if (factLine.GetC_Activity_ID() <= 0 && factLineSource.GetC_Activity_ID() > 0)
                {
                    factLine.SetC_Activity_ID(factLineSource.GetC_Activity_ID());
                }

                if (factLine.GetC_SalesRegion_ID() <= 0 && factLineSource.GetC_SalesRegion_ID() > 0)
                {
                    factLine.SetC_SalesRegion_ID(factLineSource.GetC_SalesRegion_ID());
                }

                if (factLine.GetUser1_ID() <= 0 && factLineSource.GetUser1_ID() > 0)
                {
                    factLine.SetUser1_ID(factLineSource.GetUser1_ID());
                }

                if (factLine.GetUser2_ID() <= 0 && factLineSource.GetUser2_ID() > 0)
                {
                    factLine.SetUser2_ID(factLineSource.GetUser2_ID());
                }

                if (factLine.GetUser3_ID() <= 0 && factLineSource.GetUser3_ID() > 0)
                {
                    factLine.SetUser3_ID(factLineSource.GetUser3_ID());
                }

                if (factLine.GetUser4_ID() <= 0 && factLineSource.GetUser4_ID() > 0)
                {
                    factLine.SetUser4_ID(factLineSource.GetUser4_ID());
                }

                if (factLine.GetUserElement1_ID() <= 0 && factLineSource.GetUserElement1_ID() > 0)
                {
                    factLine.SetUserElement1_ID(factLineSource.GetUserElement1_ID());
                }

                if (factLine.GetUserElement2_ID() <= 0 && factLineSource.GetUserElement2_ID() > 0)
                {
                    factLine.SetUserElement2_ID(factLineSource.GetUserElement2_ID());
                }

                if (factLine.GetC_LocFrom_ID() <= 0 && factLineSource.GetC_LocFrom_ID() > 0)
                {
                    factLine.SetC_LocFrom_ID(factLineSource.GetC_LocFrom_ID());
                }

                if (factLine.GetC_LocTo_ID() <= 0 && factLineSource.GetC_LocTo_ID() > 0)
                {
                    factLine.SetC_LocTo_ID(factLineSource.GetC_LocTo_ID());
                }

                if (factLine.GetC_Tax_ID() <= 0 && factLineSource.GetC_Tax_ID() > 0)
                {
                    factLine.SetC_Tax_ID(factLineSource.GetC_Tax_ID());
                }

                factLine.SetPostingType(m_postingType);
                if (distributionLine.OverwritePostingType == "Y"
                    && distributionLine.PostingType is not null
                    && !(distribution.PostingType ?? "").Equals(distributionLine.PostingType)
                    && (distributionLine.Percent ?? 0m) == 0m)
                {
                    factLine.SetPostingType(distributionLine.PostingType);
                }

                if (distributionLine.OverwriteOrg == "Y") // set Org explicitly
                {
                    factLine.SetAD_Org_ID(distributionLine.Org_ID);
                }

                // Silvano - freepath - F3P - Bug#2904994 Fact distribtution only overwriting Org.
                if (distributionLine.OverwriteAcct == "Y")
                {
                    factLine.SetAccount_ID(distributionLine.Account_ID);
                }

                if (distributionLine.OverwriteActivity == "Y")
                {
                    factLine.SetC_Activity_ID(distributionLine.C_Activity_ID);
                }

                if (distributionLine.OverwriteBPartner == "Y")
                {
                    factLine.SetC_BPartner_ID(distributionLine.C_BPartner_ID);
                }

                if (distributionLine.OverwriteCampaign == "Y")
                {
                    factLine.SetC_Campaign_ID(distributionLine.C_Campaign_ID);
                }

                if (distributionLine.OverwriteLocFrom == "Y")
                {
                    factLine.SetC_LocFrom_ID(distributionLine.C_LocFrom_ID);
                }

                if (distributionLine.OverwriteLocTo == "Y")
                {
                    factLine.SetC_LocTo_ID(distributionLine.C_LocTo_ID);
                }

                if (distributionLine.OverwriteOrgTrx == "Y")
                {
                    factLine.SetAD_OrgTrx_ID(distributionLine.AD_OrgTrx_ID);
                }

                if (distributionLine.OverwriteProduct == "Y")
                {
                    factLine.SetM_Product_ID(distributionLine.M_Product_ID);
                }

                if (distributionLine.OverwriteProject == "Y")
                {
                    factLine.SetC_Project_ID(distributionLine.C_Project_ID);
                }

                if (distributionLine.OverwriteSalesRegion == "Y")
                {
                    factLine.SetC_SalesRegion_ID(distributionLine.C_SalesRegion_ID);
                }

                if (distributionLine.OverwriteUser1 == "Y")
                {
                    factLine.SetUser1_ID(distributionLine.User1_ID);
                }

                if (distributionLine.OverwriteUser2 == "Y")
                {
                    factLine.SetUser2_ID(distributionLine.User2_ID);
                }

                if (distributionLine.OverwriteUser3 == "Y")
                {
                    factLine.SetUser3_ID(distributionLine.User3_ID);
                }

                if (distributionLine.OverwriteUser4 == "Y")
                {
                    factLine.SetUser4_ID(distributionLine.User4_ID);
                }

                // F3P end.
                var amt = distributionLine.GetAmt() ?? 0m;
                var qty = distributionLine.GetQty() ?? 0m;
                if (distributionLine.InvertAccountSign == "Y")
                {
                    // Original document with inverse accounting sign.
                    if (amt < 0m && qty <= 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), null, -amt);
                    }

                    // Original document with inverse accounting sign with negative amount and positive quantity or
                    // positive amount and negative quantity.
                    if (amt < 0m && qty > 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), null, -amt);
                    }

                    // Reversal document with inverse accounting sign.
                    if ((amt > 0m && qty > 0m) || (amt > 0m && qty < 0m))
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), null, -amt);
                    }

                    if (global::Adempiere.Core.Domains.Models.X_C_BankStatement.Table_ID == m_doc.Get_Table_ID() && amt > 0m && qty == 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), amt, null);
                    }
                    else if (amt > 0m && qty == 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), null, -amt);
                    }
                }
                else
                {
                    // Original document without inverse accounting sign.
                    if (amt > 0m && qty >= 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), amt, null);
                    }

                    // Original document without inverse accounting sign with negative amount and positive quantity or
                    // positive amount and negative quantity.
                    if ((amt > 0m && qty < 0m) || (amt < 0m && qty > 0m))
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), amt, null);
                    }

                    // Reversal document without inverse accounting sign.
                    if (amt < 0m && qty < 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), amt, null);
                    }

                    if (global::Adempiere.Core.Domains.Models.X_C_BankStatement.Table_ID == m_doc.Get_Table_ID() && amt < 0m && qty == 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), null, -amt);
                    }
                    else if (amt < 0m && qty == 0m)
                    {
                        factLine.SetAmtSource(factLineSource.GetC_Currency_ID(), amt, null);
                    }
                }

                factLine.SetQty(distributionLine.GetQty());
                // Convert.
                factLine.Convert();
                //
                var description = (distribution.Name ?? "") + " #" + distributionLine.Line;
                if (distributionLine.Description is not null)
                {
                    description += " - " + distributionLine.Description;
                }

                factLine.AddDescription(description);
                //
                s_log.Info(factLine.ToString());
                newLines.Add(factLine);
            }
        } // for all lines.

        // Add Lines.
        foreach (var newLine in newLines)
        {
            m_lines.Add(newLine);
        }

        return true;
    }
}   //  Fact
