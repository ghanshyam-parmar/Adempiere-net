using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Accounting Fact Entry.
/// <para>Line-for-line port of <c>org.compiere.acct.FactLine</c> (Java lines 1-1273).</para>
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>
/// over <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>; <c>Env.ZERO</c> → <c>0m</c> (the port's <see cref="Env"/> declares no constant);
/// <c>RoundingMode.HALF_UP</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/> with
/// <see cref="MidpointRounding.AwayFromZero"/>; <c>BigDecimal.scale()</c> → <see cref="DecimalScale"/>.</para>
/// <para><b>Public surface</b> (Java names, PascalCase; the lead can reconcile the sibling Fact/Doc/Doc_* ports against it):</para>
/// <list type="bullet">
/// <item>Ctor: <c>FactLine(IDictionary&lt;string, object?&gt; ctx, int AD_Table_ID, int Record_ID, int Line_ID, string? trxName)</c></item>
/// <item>Java FactLine methods: <c>FactLine Reverse(string?)</c>, <c>FactLine Accrue(string?)</c>,
/// <c>void SetAccount(MAcctSchema, MAccount)</c>, <c>bool SetAmtSource(int, decimal?, decimal?)</c>,
/// <c>void SetAmtAcct(decimal?, decimal?)</c>, <c>void SetAmtAcct(int, decimal?, decimal?)</c>,
/// static <c>SetSourceAmount(MAcctSchema, X_Fact_Acct, decimal?, decimal?)</c>,
/// static <c>SetAccountingAmount(MAcctSchema, X_Fact_Acct, decimal?, decimal?)</c>,
/// static <c>SetAmount(MAcctSchema, X_Fact_Acct, decimal, decimal, bool)</c>,
/// <c>void SetDocumentInfo(Doc?, DocLine?)</c>, <c>DocLine? GetDocLine()</c>, <c>void AddDescription(string?)</c>,
/// <c>void SetM_Locator_ID(int)</c>, <c>void SetLocation(int, bool)</c>, <c>void SetLocationFromLocator(int, bool)</c>,
/// <c>void SetLocationFromBPartner(int, bool)</c>, <c>void SetLocationFromOrg(int, bool)</c>,
/// <c>decimal GetSourceBalance()</c>, <c>bool IsDrSourceBalance()</c>, <c>decimal GetAcctBalance()</c>,
/// <c>bool IsBalanceSheet()</c>, <c>void CurrencyCorrect(decimal)</c>, <c>bool Convert()</c>,
/// <c>MAccount? GetAccount()</c>, <c>override string ToString()</c>, <c>new int GetAD_Org_ID()</c>,
/// <c>int GetC_SalesRegion_ID()</c>, <c>protected override bool BeforeSave(bool)</c>,
/// <c>bool UpdateReverseLine(int, int, int, decimal?, decimal?)</c>.</item>
/// <item>Inherited Fact_Acct column accessors re-exposed as Java-style methods (see next paragraph):
/// <c>Get/Set</c> for AD_Table_ID, Record_ID (int), Line_ID, AD_Client_ID, AD_Org_ID, C_AcctSchema_ID, Account_ID,
/// C_SubAcct_ID, AmtSourceDr, AmtSourceCr, AmtAcctDr, AmtAcctCr, C_Currency_ID, DateAcct, DateTrx, C_Period_ID,
/// C_Tax_ID, C_UOM_ID, GL_Budget_ID, GL_Category_ID, M_Locator_ID, M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID,
/// C_Project_ID, C_ProjectPhase_ID, C_ProjectTask_ID, C_Campaign_ID, C_Activity_ID, C_LocFrom_ID, C_LocTo_ID,
/// C_SalesRegion_ID, User1_ID..User4_ID, UserElement1_ID, UserElement2_ID, Qty (decimal?), Description (string?),
/// PostingType (string?), plus <c>GetA_Asset_ID()</c> (<c>A_Asset_ID</c> stays a writable generated property).
/// <c>GetAD_Client_ID()</c> is inherited unchanged from <see cref="PO"/>.</item>
/// </list>
/// <para><b>Return-value nullability the sibling ports must match:</b> <c>GetSourceBalance()</c> and
/// <c>GetAcctBalance()</c> return non-nullable <see cref="decimal"/> because the Java methods first coerce a null
/// amount to <c>Env.ZERO</c> and therefore never return null (the same house rule as <c>DocLine.GetAmtSource()</c>);
/// call sites that write <c>?? 0m</c> on them are redundant and will not compile against this class.
/// <c>GetAmtSourceDr/Cr()</c>, <c>GetAmtAcctDr/Cr()</c> and <c>GetQty()</c> do stay <see cref="decimal"/>? as Java's
/// raw generated getters are nullable.</para>
/// <para><b>Why the column accessors live here:</b> Java's <c>X_Fact_Acct</c> emits a getter *and* a setter for every
/// column, and the whole posting package calls them on <c>FactLine</c>. The repository's generated
/// <see cref="X_Fact_Acct"/> only emits writable properties for the columns <c>AD_Column.IsUpdateable='Y'</c>
/// (A_Asset_ID, C_SubAcct_ID, Description, User3_ID, User4_ID, UUID); the remaining Fact_Acct columns are getter-only.
/// The Java members are therefore reproduced as methods (the same substitution <c>MAccount.SetAccount_ID</c> and the
/// documented <c>MConversionRate</c> note use): getters read the generated property, setters call
/// <c>Set_Value(COLUMNNAME_x, value)</c>, and <c>AD_Client_ID</c>/<c>AD_Org_ID</c> use <c>Set_ValueNoCheck</c> exactly
/// like Java's generated setters. <c>A_Asset_ID</c>, <c>Fact_Acct_ID</c>, <c>IsActive</c>, <c>Created</c>/<c>Updated</c>
/// and <c>UUID</c> keep their generated properties (no FactLine code touches them).</para>
/// <para><b>Deviations / assumptions:</b></para>
/// <list type="bullet">
/// <item>Java's <c>final class</c> is not <c>sealed</c> here: the class must override the protected
/// <see cref="PO.BeforeSave(bool)"/> (Java's <c>beforeSave</c>), and a protected member in a sealed type is rejected by
/// the repository's "no protected in sealed" rule.</item>
/// <item>Java's <c>getAD_Org_ID()</c> override cannot be a C# override (<see cref="PO.GetAD_Org_ID"/> is not virtual),
/// so it is <c>new</c>; <c>super.getAD_Org_ID()</c> becomes <c>base.GetAD_Org_ID()</c>.</item>
/// <item><c>log</c> (the inherited static <c>PO</c> logger) is not exposed by the port's <see cref="PO"/>; the class
/// logger <c>s_log</c> is used instead (house pattern).</item>
/// <item><c>MMovement</c> is not ported, so <c>MMovement.Table_ID</c> is read from the generated
/// <see cref="X_M_Movement"/>.Table_ID (the value Java inherits: 323); <c>MMatchInv.Table_ID</c> is available because
/// <c>MMatchInv</c> is ported.</item>
/// <item><c>MRevenueRecognitionPlan</c>'s generated columns are getter-only and that class declares no
/// <c>Set…</c> methods, so the plan is filled through the public <c>PO.Set_ValueOfColumn</c> (the same call the Java
/// generated setters make); the Java 20-argument <c>@Deprecated</c> <c>createRevenueRecognition</c> overload is dead code
/// (no caller in Java either) and is omitted as an unused private member.</item>
/// <item>The unchanged/static <c>setAmount</c> writes on a *foreign* <see cref="X_Fact_Acct"/> via the public
/// <c>PO.Set_ValueOfColumn</c> because <c>Set_Value</c> is protected; Java accepts any <c>X_Fact_Acct</c> there
/// (<c>Doc.generateReverseWithOriginalAccounting</c> passes an <c>MFactAcct</c>), so the parameter stays
/// <see cref="X_Fact_Acct"/>.</item>
/// <item><c>Doc</c>, <c>DocLine</c> and <c>Fact</c> are ported in parallel into <c>Compiere.Acct</c>. Every member
/// this file calls has been cross-checked against the written <c>Doc.cs</c>/<c>Doc.PartB.cs</c>/<c>DocLine.cs</c>/
/// <c>Fact.cs</c>: <c>Doc.NO_CURRENCY</c> (-2), <c>Doc.DOCTYPE_GLJournal</c> ("GLJ"), <c>Doc.DOCTYPE_ARInvoice</c>,
/// <c>Doc.GetAD_Client_ID/GetAD_Org_ID/GetDateDoc/GetDateAcct (DateTime)/GetC_Period_ID/GetDocumentType/GetDocumentNo/
/// GetDescription/GetGL_Budget_ID/GetGL_Category_ID/GetM_Product_ID/GetQty/GetC_LocFrom_ID/GetC_LocTo_ID/
/// GetC_BPartner_ID/GetAD_OrgTrx_ID/GetC_Project_ID/GetC_ProjectPhase_ID/GetC_ProjectTask_ID/GetC_Campaign_ID/
/// GetC_Activity_ID/GetUser1_ID..GetUser4_ID/GetUserElement1_ID/GetUserElement2_ID/GetC_SalesRegion_ID/
/// GetBP_C_SalesRegion_ID/SetBP_C_SalesRegion_ID/GetC_BPartner_Location_ID/GetSalesRep_ID/GetC_ConversionType_ID/
/// GetValue(string)</c> and the matching <c>DocLine</c> getters plus <c>Get_ID()</c>, <c>GetLine()</c>,
/// <c>GetValue(string)</c>.</item>
/// <item>Scalar Java exceptions are mapped to <see cref="Exception"/> catches around the JDBC blocks (Java
/// <c>SQLException</c>), matching the already-ported document classes; <c>DB.close</c> is the <c>using</c> of the
/// statement and reader. <c>serialVersionUID</c> has no counterpart and is omitted.</item>
/// </list>
/// </remarks>
public class FactLine : X_Fact_Acct
{
    /// <summary>Class logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(FactLine));

    /// <summary>Account.</summary>
    private MAccount m_acct = null!;

    /// <summary>Accounting Schema.</summary>
    private MAcctSchema m_acctSchema = null!;

    /// <summary>Document Header.</summary>
    private Doc m_doc = null!;

    /// <summary>Document Line.</summary>
    private DocLine? m_docLine = null;

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context</param>
    /// <param name="AD_Table_ID">Table of Document Source</param>
    /// <param name="Record_ID">Record of document</param>
    /// <param name="Line_ID">Optional line id</param>
    /// <param name="trxName">transaction</param>
    public FactLine(IDictionary<string, object?> ctx, int AD_Table_ID, int Record_ID, int Line_ID, string? trxName)
        : base(ctx, 0, trxName)
    {
        SetAD_Client_ID(0); //	do not derive
        SetAD_Org_ID(0); //	do not derive
        //
        SetAmtAcctCr(0m); //	Env.ZERO
        SetAmtAcctDr(0m);
        SetAmtSourceCr(0m);
        SetAmtSourceDr(0m);
        //	Log.trace(this,Log.l1_User, "FactLine " + AD_Table_ID + ":" + Record_ID);
        SetAD_Table_ID(AD_Table_ID);
        SetRecord_ID(Record_ID);
        SetLine_ID(Line_ID);
    } //	FactLine

    /// <summary>
    /// Create Reversal (negate DR/CR) of the line.
    /// </summary>
    /// <param name="description">new description</param>
    /// <returns>reversal line</returns>
    public FactLine Reverse(string? description)
    {
        var reversal = new FactLine(GetCtx(), GetAD_Table_ID(), GetRecord_ID(), GetLine_ID(), Get_TrxName());
        reversal.SetClientOrg(this); //	needs to be set explicitly
        reversal.SetDocumentInfo(m_doc, m_docLine);
        reversal.SetAccount(m_acctSchema, m_acct);
        reversal.SetPostingType(GetPostingType());
        //
        reversal.SetAmtSource(GetC_Currency_ID(), Negate(GetAmtSourceDr()), Negate(GetAmtSourceCr()));
        reversal.SetQty(Negate(GetQty()));
        reversal.Convert();
        reversal.SetDescription(description);
        return reversal;
    } //	reverse

    /// <summary>
    /// Create Accrual (flip CR/DR) of the line.
    /// </summary>
    /// <param name="description">new description</param>
    /// <returns>accrual line</returns>
    public FactLine Accrue(string? description)
    {
        var accrual = new FactLine(GetCtx(), GetAD_Table_ID(), GetRecord_ID(), GetLine_ID(), Get_TrxName());
        accrual.SetClientOrg(this); //	needs to be set explicitly
        accrual.SetDocumentInfo(m_doc, m_docLine);
        accrual.SetAccount(m_acctSchema, m_acct);
        accrual.SetPostingType(GetPostingType());
        //
        accrual.SetAmtSource(GetC_Currency_ID(), GetAmtSourceCr(), GetAmtSourceDr());
        accrual.Convert();
        accrual.SetDescription(description);
        return accrual;
    } //	reverse

    /// <summary>
    /// Set Account Info.
    /// </summary>
    /// <param name="acctSchema">account schema</param>
    /// <param name="acct">account</param>
    public void SetAccount(MAcctSchema acctSchema, MAccount acct)
    {
        m_acctSchema = acctSchema;
        SetC_AcctSchema_ID(acctSchema.C_AcctSchema_ID);
        //
        m_acct = acct;
        if (GetAD_Client_ID() == 0)
            SetAD_Client_ID(m_acct.AD_Client_ID);
        SetAccount_ID(m_acct.Account_ID);
        SetC_SubAcct_ID(m_acct.C_SubAcct_ID);

        //	User Defined References
        var acctSchemaElement1 = m_acctSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserElement1);
        if (acctSchemaElement1 is not null)
        {
            var columnName1 = acctSchemaElement1.GetDisplayColumnName();
            if (columnName1 is not null)
            {
                var userElement1Id = 0;
                if (m_docLine is not null)
                    userElement1Id = m_docLine.GetValue(columnName1);
                if (userElement1Id == 0)
                {
                    if (m_doc is null)
                        throw new ArgumentException("Document not set yet");
                    userElement1Id = m_doc.GetValue(columnName1);
                }
                if (userElement1Id == 0 && acct.UserElement1_ID > 0)
                    userElement1Id = acct.UserElement1_ID;
                if (userElement1Id != 0)
                    SetUserElement1_ID(userElement1Id);
            }
        }
        var acctSchemaElement2 = m_acctSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserElement2);
        if (acctSchemaElement2 is not null)
        {
            var columnName2 = acctSchemaElement2.GetDisplayColumnName();
            if (columnName2 is not null)
            {
                var userElement2Id = 0;
                if (m_docLine is not null)
                    userElement2Id = m_docLine.GetValue(columnName2);
                if (userElement2Id == 0)
                {
                    if (m_doc is null)
                        throw new ArgumentException("Document not set yet");
                    userElement2Id = m_doc.GetValue(columnName2);
                }
                if (userElement2Id == 0 && acct.UserElement2_ID > 0)
                    userElement2Id = acct.UserElement2_ID;

                if (userElement2Id != 0)
                    SetUserElement2_ID(userElement2Id);
            }
        }
    } //	setAccount

    /// <summary>
    /// Set Source Amounts.
    /// </summary>
    /// <param name="C_Currency_ID">currency</param>
    /// <param name="AmtSourceDr">source amount dr</param>
    /// <param name="AmtSourceCr">source amount cr</param>
    /// <returns>true, if any if the amount is not zero</returns>
    public bool SetAmtSource(int C_Currency_ID, decimal? AmtSourceDr, decimal? AmtSourceCr)
    {
        SetSourceAmount(m_acctSchema, this, AmtSourceDr, AmtSourceCr);

        AmtSourceDr = GetAmtSourceDr();
        AmtSourceCr = GetAmtSourceCr();

        SetC_Currency_ID(C_Currency_ID);
        if (AmtSourceDr is not null)
            SetAmtSourceDr(AmtSourceDr);
        if (AmtSourceCr is not null)
            SetAmtSourceCr(AmtSourceCr);

        //  one needs to be non zero
        //if (getAmtSourceDr().compareTo(Env.ZERO)==0 && getAmtSourceCr().compareTo(Env.ZERO)==0)
        //	return false;

        //	Currency Precision
        var precision = MCurrency.GetStdPrecision(GetCtx(), C_Currency_ID);
        if (AmtSourceDr is { } amtSourceDr && DecimalScale(amtSourceDr) > precision)
        {
            var amtSourceDr1 = Math.Round(amtSourceDr, precision, MidpointRounding.AwayFromZero);
            if (amtSourceDr1 != amtSourceDr)
                s_log.Warning("Source DR Precision " + amtSourceDr + " -> " + amtSourceDr1);
            SetAmtSourceDr(amtSourceDr1);
        }
        if (AmtSourceCr is { } amtSourceCr && DecimalScale(amtSourceCr) > precision)
        {
            var amtSourceCr1 = Math.Round(amtSourceCr, precision, MidpointRounding.AwayFromZero);
            if (amtSourceCr1 != amtSourceCr)
                s_log.Warning("Source CR Precision " + amtSourceCr + " -> " + amtSourceCr1);
            SetAmtSourceCr(amtSourceCr1);
        }
        return true;
    } //	setAmtSource

    /// <summary>
    /// Set Accounted Amounts (alternative: call convert).
    /// </summary>
    /// <param name="AmtAcctDr">acct amount dr</param>
    /// <param name="AmtAcctCr">acct amount cr</param>
    public void SetAmtAcct(decimal? AmtAcctDr, decimal? AmtAcctCr)
    {
        SetAccountingAmount(m_acctSchema, this, AmtAcctDr, AmtAcctCr);
    } //	setAmtAcct

    /// <summary>
    /// Set Accounted Amounts rounded by currency.
    /// </summary>
    /// <param name="C_Currency_ID">currency</param>
    /// <param name="AmtAcctDr">acct amount dr</param>
    /// <param name="AmtAcctCr">acct amount cr</param>
    public void SetAmtAcct(int C_Currency_ID, decimal? AmtAcctDr, decimal? AmtAcctCr)
    {
        SetAccountingAmount(m_acctSchema, this, AmtAcctDr, AmtAcctCr);

        AmtAcctDr = GetAmtAcctDr();
        AmtAcctCr = GetAmtAcctCr();

        //	Currency Precision
        var precision = MCurrency.GetStdPrecision(GetCtx(), C_Currency_ID);
        if (AmtAcctDr is { } amtAcctDr && DecimalScale(amtAcctDr) > precision)
        {
            var amtAcctDr1 = Math.Round(amtAcctDr, precision, MidpointRounding.AwayFromZero);
            if (amtAcctDr1 != amtAcctDr)
                s_log.Warning("Accounted DR Precision " + amtAcctDr + " -> " + amtAcctDr1);
            SetAmtAcctDr(amtAcctDr1);
        }
        if (AmtAcctCr is { } amtAcctCr && DecimalScale(amtAcctCr) > precision)
        {
            var amtAcctCr1 = Math.Round(amtAcctCr, precision, MidpointRounding.AwayFromZero);
            if (amtAcctCr1 != amtAcctCr)
                s_log.Warning("Accounted CR Precision " + amtAcctCr + " -> " + amtAcctCr1);
            SetAmtAcctCr(amtAcctCr1);
        }
    } //	setAmtAcct

    /// <summary>
    /// Set Source Amount.
    /// </summary>
    public static void SetSourceAmount(MAcctSchema as_, X_Fact_Acct fact, decimal? AmtDr, decimal? AmtCr)
    {
        SetAmount(as_, fact, AmtDr ?? 0m, AmtCr ?? 0m, true); //	Optional.ofNullable(..).orElse(Env.ZERO)
    }

    /// <summary>
    /// Set Accounting Amount.
    /// </summary>
    public static void SetAccountingAmount(MAcctSchema as_, X_Fact_Acct fact, decimal? AmtDr, decimal? AmtCr)
    {
        SetAmount(as_, fact, AmtDr ?? 0m, AmtCr ?? 0m, false); //	Optional.ofNullable(..).orElse(Env.ZERO)
    }

    /// <summary>
    /// Set Amount Source or Accounting.
    /// </summary>
    public static void SetAmount(MAcctSchema as_, X_Fact_Acct fact, decimal AmtDr, decimal AmtCr, bool isSource)
    {
        if (as_.IsAllowNegativePosting != "Y")
        {
            // begin Victor Perez e-evolution 30.08.2005
            // fix Debit & Credit
            if (AmtDr < 0m)
            {
                AmtCr = Math.Abs(AmtDr);
                AmtDr = 0m;
            }
            if (AmtCr < 0m)
            {
                AmtDr = Math.Abs(AmtCr);
                AmtCr = 0m;
            }
            // end Victor Perez e-evolution 30.08.2005
        }

        if (isSource)
        {
            fact.Set_ValueOfColumn(COLUMNNAME_AmtSourceDr, AmtDr);
            fact.Set_ValueOfColumn(COLUMNNAME_AmtSourceCr, AmtCr);
        }
        else
        {
            fact.Set_ValueOfColumn(COLUMNNAME_AmtAcctDr, AmtDr);
            fact.Set_ValueOfColumn(COLUMNNAME_AmtAcctCr, AmtCr);
        }
    }

    /// <summary>
    /// Set Document Info.
    /// </summary>
    /// <param name="doc">document</param>
    /// <param name="docLine">doc line</param>
    public void SetDocumentInfo(Doc? doc, DocLine? docLine)
    {
        m_doc = doc!; //	Java dereferences m_doc unconditionally below
        m_docLine = docLine;
        //	reset
        SetAD_Org_ID(0);
        SetC_SalesRegion_ID(0);
        if (docLine is not null)
            SetLine_ID(docLine.Get_ID());
        //	Client
        if (GetAD_Client_ID() == 0)
            SetAD_Client_ID(m_doc.GetAD_Client_ID());
        //	Date Trx
        SetDateTrx(m_doc.GetDateDoc());
        if (m_docLine is not null && m_docLine.GetDateDoc() is not null)
            SetDateTrx(m_docLine.GetDateDoc());
        //	Date Acct
        SetDateAcct(m_doc.GetDateAcct());
        if (m_docLine is not null && m_docLine.GetDateAcct() is not null)
            SetDateAcct(m_docLine.GetDateAcct());
        //	Period, Tax
        if (m_docLine is not null && m_docLine.GetC_Period_ID() != 0)
            SetC_Period_ID(m_docLine.GetC_Period_ID());
        else
            SetC_Period_ID(m_doc.GetC_Period_ID());
        if (m_docLine is not null)
            SetC_Tax_ID(m_docLine.GetC_Tax_ID());
        //	Description
        var description = new StringBuilder(m_doc.GetDocumentNo());
        if (m_docLine is not null)
        {
            description.Append(" #").Append(m_docLine.GetLine());
            if (m_docLine.GetDescription() is not null)
                description.Append(" (").Append(m_docLine.GetDescription()).Append(')');
            else if (m_doc.GetDescription() is { Length: > 0 })
                description.Append(" (").Append(m_doc.GetDescription()).Append(')');
        }
        else if (m_doc.GetDescription() is { Length: > 0 })
            description.Append(" (").Append(m_doc.GetDescription()).Append(')');
        SetDescription(description.ToString());
        //	Journal Info
        SetGL_Budget_ID(m_doc.GetGL_Budget_ID());
        SetGL_Category_ID(m_doc.GetGL_Category_ID());

        //	Product
        if (m_docLine is not null)
            SetM_Product_ID(m_docLine.GetM_Product_ID());
        if (GetM_Product_ID() == 0)
            SetM_Product_ID(m_doc.GetM_Product_ID());
        //	UOM
        if (m_docLine is not null)
            SetC_UOM_ID(m_docLine.GetC_UOM_ID());
        //	Qty
        if (Get_Value("Qty") is null) // not previously set
        {
            SetQty(m_doc.GetQty()); //	neg = outgoing
            if (m_docLine is not null)
                SetQty(m_docLine.GetQty());
        }

        //	Loc From (maybe set earlier)
        if (GetC_LocFrom_ID() == 0 && m_docLine is not null)
            SetC_LocFrom_ID(m_docLine.GetC_LocFrom_ID());
        if (GetC_LocFrom_ID() == 0)
            SetC_LocFrom_ID(m_doc.GetC_LocFrom_ID());
        //	Loc To (maybe set earlier)
        if (GetC_LocTo_ID() == 0 && m_docLine is not null)
            SetC_LocTo_ID(m_docLine.GetC_LocTo_ID());
        if (GetC_LocTo_ID() == 0)
            SetC_LocTo_ID(m_doc.GetC_LocTo_ID());
        //	BPartner
        if (m_docLine is not null)
            SetC_BPartner_ID(m_docLine.GetC_BPartner_ID());
        if (GetC_BPartner_ID() == 0)
            SetC_BPartner_ID(m_doc.GetC_BPartner_ID());
        //	Sales Region from BPLocation/Sales Rep
        //	Trx Org
        if (m_docLine is not null)
            SetAD_OrgTrx_ID(m_docLine.GetAD_OrgTrx_ID());
        if (GetAD_OrgTrx_ID() == 0)
            SetAD_OrgTrx_ID(m_doc.GetAD_OrgTrx_ID());
        //	Project
        if (m_docLine is not null)
            SetC_Project_ID(m_docLine.GetC_Project_ID());
        if (GetC_Project_ID() == 0)
            SetC_Project_ID(m_doc.GetC_Project_ID());
        if (m_docLine is not null)
            SetC_ProjectPhase_ID(m_docLine.GetC_ProjectPhase_ID());
        if (GetC_ProjectPhase_ID() == 0)
            SetC_ProjectPhase_ID(m_doc.GetC_ProjectPhase_ID());
        if (m_docLine is not null)
            SetC_ProjectTask_ID(m_docLine.GetC_ProjectTask_ID());
        if (GetC_ProjectTask_ID() == 0)
            SetC_ProjectTask_ID(m_doc.GetC_ProjectTask_ID());
        //	Campaign
        if (m_docLine is not null)
            SetC_Campaign_ID(m_docLine.GetC_Campaign_ID());
        if (GetC_Campaign_ID() == 0)
            SetC_Campaign_ID(m_doc.GetC_Campaign_ID());
        //	Activity
        if (m_docLine is not null)
            SetC_Activity_ID(m_docLine.GetC_Activity_ID());
        if (GetC_Activity_ID() == 0)
            SetC_Activity_ID(m_doc.GetC_Activity_ID());
        //	User List 1
        if (m_docLine is not null)
            SetUser1_ID(m_docLine.GetUser1_ID());
        if (GetUser1_ID() == 0)
            SetUser1_ID(m_doc.GetUser1_ID());
        //	User List 2
        if (m_docLine is not null)
            SetUser2_ID(m_docLine.GetUser2_ID());
        if (GetUser2_ID() == 0)
            SetUser2_ID(m_doc.GetUser2_ID());
        //	User List 3
        if (m_docLine is not null)
            SetUser3_ID(m_docLine.GetUser3_ID());
        if (GetUser3_ID() == 0)
            SetUser3_ID(m_doc.GetUser3_ID());
        //	User List 4
        if (m_docLine is not null)
            SetUser4_ID(m_docLine.GetUser4_ID());
        if (GetUser4_ID() == 0)
            SetUser4_ID(m_doc.GetUser4_ID());
        if (m_docLine is not null)
            SetUserElement1_ID(m_docLine.GetUserElement1_ID());
        if (GetUserElement1_ID() == 0)
            SetUserElement1_ID(m_doc.GetUserElement1_ID());
        //	User List 2
        if (m_docLine is not null)
            SetUserElement2_ID(m_docLine.GetUserElement2_ID());
        if (GetUserElement2_ID() == 0)
            SetUserElement2_ID(m_doc.GetUserElement2_ID());
        //	References in setAccount
    } //	setDocumentInfo

    /// <summary>
    /// Get Document Line.
    /// </summary>
    /// <returns>doc line</returns>
    public DocLine? GetDocLine()
    {
        return m_docLine;
    } //	getDocLine

    /// <summary>
    /// Set Description.
    /// </summary>
    /// <param name="description">description</param>
    public void AddDescription(string? description)
    {
        if (description is null)
            return;

        var original = GetDescription();
        if (original is null || original.Trim().Length == 0)
            SetDescription(description);
        else
            SetDescription(original + " - " + description);
    } //	addDescription

    /// <summary>
    /// Set Warehouse Locator. - will overwrite Organization -
    /// </summary>
    /// <param name="M_Locator_ID">locator</param>
    public void SetM_Locator_ID(int M_Locator_ID)
    {
        Set_Value(COLUMNNAME_M_Locator_ID, M_Locator_ID);
        SetAD_Org_ID(0); //	reset
    } //	setM_Locator_ID

    /// <summary>
    /// Set Location.
    /// </summary>
    /// <param name="C_Location_ID">location</param>
    /// <param name="isFrom">from</param>
    public void SetLocation(int C_Location_ID, bool isFrom)
    {
        if (isFrom)
            SetC_LocFrom_ID(C_Location_ID);
        else
            SetC_LocTo_ID(C_Location_ID);
    } //	setLocator

    /// <summary>
    /// Set Location from Locator.
    /// </summary>
    /// <param name="M_Locator_ID">locator</param>
    /// <param name="isFrom">from</param>
    public void SetLocationFromLocator(int M_Locator_ID, bool isFrom)
    {
        if (M_Locator_ID == 0)
            return;
        var C_Location_ID = 0;
        const string Sql = "SELECT w.C_Location_ID FROM M_Warehouse w, M_Locator l "
            + "WHERE w.M_Warehouse_ID=l.M_Warehouse_ID AND l.M_Locator_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [M_Locator_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
                C_Location_ID = JdbcRead.GetInt(rs, 0);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
            return;
        }
        if (C_Location_ID != 0)
            SetLocation(C_Location_ID, isFrom);
    } //	setLocationFromLocator

    /// <summary>
    /// Set Location from Busoness Partner Location.
    /// </summary>
    /// <param name="C_BPartner_Location_ID">bp location</param>
    /// <param name="isFrom">from</param>
    public void SetLocationFromBPartner(int C_BPartner_Location_ID, bool isFrom)
    {
        if (C_BPartner_Location_ID == 0)
            return;
        var C_Location_ID = 0;
        const string Sql = "SELECT C_Location_ID FROM C_BPartner_Location WHERE C_BPartner_Location_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_BPartner_Location_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
                C_Location_ID = JdbcRead.GetInt(rs, 0);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
            return;
        }
        if (C_Location_ID != 0)
            SetLocation(C_Location_ID, isFrom);
    } //	setLocationFromBPartner

    /// <summary>
    /// Set Location from Organization.
    /// </summary>
    /// <param name="AD_Org_ID">org</param>
    /// <param name="isFrom">from</param>
    public void SetLocationFromOrg(int AD_Org_ID, bool isFrom)
    {
        if (AD_Org_ID == 0)
            return;
        var C_Location_ID = 0;
        const string Sql = "SELECT C_Location_ID FROM AD_OrgInfo WHERE AD_Org_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [AD_Org_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
                C_Location_ID = JdbcRead.GetInt(rs, 0);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
            return;
        }
        if (C_Location_ID != 0)
            SetLocation(C_Location_ID, isFrom);
    } //	setLocationFromOrg

    /// <summary>
    /// Returns Source Balance of line.
    /// </summary>
    /// <returns>source balance</returns>
    public decimal GetSourceBalance()
    {
        if (GetAmtSourceDr() is null)
            SetAmtSourceDr(0m);
        if (GetAmtSourceCr() is null)
            SetAmtSourceCr(0m);
        //
        return (GetAmtSourceDr() ?? 0m) - (GetAmtSourceCr() ?? 0m);
    } //	getSourceBalance

    /// <summary>
    /// Is Debit Source Balance.
    /// </summary>
    /// <returns>true if DR source balance</returns>
    public bool IsDrSourceBalance()
    {
        return GetSourceBalance() >= 0m; //	BigDecimal.signum() != -1
    } //	isDrSourceBalance

    /// <summary>
    /// Get Accounted Balance.
    /// </summary>
    /// <returns>accounting balance</returns>
    public decimal GetAcctBalance()
    {
        if (GetAmtAcctDr() is null)
            SetAmtAcctDr(0m);
        if (GetAmtAcctCr() is null)
            SetAmtAcctCr(0m);
        return (GetAmtAcctDr() ?? 0m) - (GetAmtAcctCr() ?? 0m);
    } //	getAcctBalance

    /// <summary>
    /// Is Account on Balance Sheet.
    /// </summary>
    /// <returns>true if account is a balance sheet account</returns>
    public bool IsBalanceSheet()
    {
        return m_acct.IsBalanceSheet();
    } //	isBalanceSheet

    /// <summary>
    /// Currect Accounting Amount.
    /// <pre>
    /// Example:    1       -1      1       -1
    /// Old         100/0   100/0   0/100   0/100
    /// New         99/0    101/0   0/99    0/101
    /// </pre>
    /// </summary>
    /// <param name="deltaAmount">delta amount</param>
    public void CurrencyCorrect(decimal deltaAmount)
    {
        var negative = deltaAmount < 0m; //	compareTo(Env.ZERO) < 0
        var adjustDr = Math.Abs(GetAmtAcctDr() ?? 0m) > Math.Abs(GetAmtAcctCr() ?? 0m);

        s_log.Fine(deltaAmount.ToString()
            + "; Old-AcctDr=" + GetAmtAcctDr() + ",AcctCr=" + GetAmtAcctCr()
            + "; Negative=" + negative + "; AdjustDr=" + adjustDr);

        if (adjustDr)
        {
            if (negative)
                SetAmtAcctDr((GetAmtAcctDr() ?? 0m) - deltaAmount);
            else
                SetAmtAcctDr((GetAmtAcctDr() ?? 0m) - deltaAmount);
        }
        else
        {
            if (negative)
                SetAmtAcctCr((GetAmtAcctCr() ?? 0m) + deltaAmount);
            else
                SetAmtAcctCr((GetAmtAcctCr() ?? 0m) + deltaAmount);
        }

        s_log.Fine("New-AcctDr=" + GetAmtAcctDr() + ",AcctCr=" + GetAmtAcctCr());
    } //	currencyCorrect

    /// <summary>
    /// Convert to Accounted Currency.
    /// </summary>
    /// <returns>true if converted</returns>
    public bool Convert()
    {
        //  Document has no currency
        if (GetC_Currency_ID() == Doc.NO_CURRENCY)
            SetC_Currency_ID(m_acctSchema.C_Currency_ID);

        if (m_acctSchema.C_Currency_ID == GetC_Currency_ID())
        {
            SetAmtAcctDr(GetAmtSourceDr());
            SetAmtAcctCr(GetAmtSourceCr());
            return true;
        }
        //	Get Conversion Type from Line or Header
        var cConversionTypeId = 0;
        var adOrgId = 0;
        if (m_docLine is not null) //	get from line
        {
            cConversionTypeId = m_docLine.GetC_ConversionType_ID();
            adOrgId = m_docLine.GetAD_Org_ID();
        }
        if (cConversionTypeId == 0) //	get from header
        {
            if (m_doc is null)
            {
                s_log.Severe("No Document VO");
                return false;
            }
            cConversionTypeId = m_doc.GetC_ConversionType_ID();
            if (adOrgId == 0)
                adOrgId = m_doc.GetAD_Org_ID();
        }
        SetAmtAcctDr(MConversionRate.Convert(GetCtx(),
            GetAmtSourceDr(), GetC_Currency_ID(), m_acctSchema.C_Currency_ID,
            GetDateAcct(), cConversionTypeId, m_doc.GetAD_Client_ID(), adOrgId));
        if (GetAmtAcctDr() is null)
            return false;
        SetAmtAcctCr(MConversionRate.Convert(GetCtx(),
            GetAmtSourceCr(), GetC_Currency_ID(), m_acctSchema.C_Currency_ID,
            GetDateAcct(), cConversionTypeId, m_doc.GetAD_Client_ID(), adOrgId));
        return true;
    } //	convert

    /// <summary>
    /// Get Account.
    /// </summary>
    /// <returns>account</returns>
    public MAccount? GetAccount()
    {
        return m_acct;
    } //	getAccount

    /// <summary>
    /// To String.
    /// </summary>
    /// <returns>String</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("FactLine=[");
        sb.Append(GetAD_Table_ID()).Append(':').Append(GetRecord_ID())
            .Append(',').Append(m_acct)
            .Append(",Cur=").Append(GetC_Currency_ID())
            .Append(", DR=").Append(GetAmtSourceDr()).Append('|').Append(GetAmtAcctDr())
            .Append(", CR=").Append(GetAmtSourceCr()).Append('|').Append(GetAmtAcctCr())
            .Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Get AD_Org_ID (balancing segment). (if not set directly - from document line, document, account, locator)
    /// <para>Note that Locator needs to be set before - otherwise segment balancing might produce the wrong results.</para>
    /// </summary>
    /// <returns>AD_Org_ID</returns>
    public new int GetAD_Org_ID()
    {
        if (base.GetAD_Org_ID() != 0) //  set earlier
            return base.GetAD_Org_ID();
        //	Prio 1 - get from locator - if exist
        if (GetM_Locator_ID() != 0)
        {
            const string Sql = "SELECT AD_Org_ID FROM M_Locator WHERE M_Locator_ID=? AND AD_Client_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(Sql, [GetM_Locator_ID(), GetAD_Client_ID()], Get_TrxName());
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    SetAD_Org_ID(JdbcRead.GetInt(rs, 0));
                    s_log.Finer("AD_Org_ID=" + base.GetAD_Org_ID() + " (1 from M_Locator_ID=" + GetM_Locator_ID() + ")");
                }
                else
                {
                    s_log.Log(LogLevel.Severe, "AD_Org_ID - Did not find M_Locator_ID=" + GetM_Locator_ID());
                }
            }
            catch (Exception e)
            {
                s_log.Log(LogLevel.Severe, Sql, e);
            }
        } //  M_Locator_ID != 0

        //	Prio 2 - get from doc line - if exists (document context overwrites)
        if (m_docLine is not null && base.GetAD_Org_ID() == 0)
        {
            SetAD_Org_ID(m_docLine.GetAD_Org_ID());
            s_log.Finer("AD_Org_ID=" + base.GetAD_Org_ID() + " (2 from DocumentLine)");
        }
        //	Prio 3 - get from doc - if not GL
        if (m_doc is not null && base.GetAD_Org_ID() == 0)
        {
            if (Doc.DOCTYPE_GLJournal.Equals(m_doc.GetDocumentType()))
            {
                SetAD_Org_ID(m_acct.AD_Org_ID); //	inter-company GL
                s_log.Finer("AD_Org_ID=" + base.GetAD_Org_ID() + " (3 from Acct)");
            }
            else
            {
                SetAD_Org_ID(m_doc.GetAD_Org_ID());
                s_log.Finer("AD_Org_ID=" + base.GetAD_Org_ID() + " (3 from Document)");
            }
        }
        //	Prio 4 - get from account - if not GL
        if (m_doc is not null && base.GetAD_Org_ID() == 0)
        {
            if (Doc.DOCTYPE_GLJournal.Equals(m_doc.GetDocumentType()))
            {
                SetAD_Org_ID(m_doc.GetAD_Org_ID());
                s_log.Finer("AD_Org_ID=" + base.GetAD_Org_ID() + " (4 from Document)");
            }
            else
            {
                SetAD_Org_ID(m_acct.AD_Org_ID);
                s_log.Finer("AD_Org_ID=" + base.GetAD_Org_ID() + " (4 from Acct)");
            }
        }
        return base.GetAD_Org_ID();
    } //  setAD_Org_ID

    /// <summary>
    /// Get/derive Sales Region.
    /// </summary>
    /// <returns>Sales Region</returns>
    public int GetC_SalesRegion_ID()
    {
        if (C_SalesRegion_ID != 0)
            return C_SalesRegion_ID;
        //
        if (m_docLine is not null)
            SetC_SalesRegion_ID(m_docLine.GetC_SalesRegion_ID());
        if (m_doc is not null)
        {
            if (C_SalesRegion_ID == 0)
                SetC_SalesRegion_ID(m_doc.GetC_SalesRegion_ID());
            if (C_SalesRegion_ID == 0 && m_doc.GetBP_C_SalesRegion_ID() > 0)
                SetC_SalesRegion_ID(m_doc.GetBP_C_SalesRegion_ID());
            //	derive SalesRegion if AcctSegment
            if (C_SalesRegion_ID == 0
                && m_doc.GetC_BPartner_Location_ID() != 0
                && m_doc.GetBP_C_SalesRegion_ID() == -1) //	never tried
            //	&& m_acctSchema.isAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_SalesRegion))
            {
                const string BpLocationSql = "SELECT COALESCE(C_SalesRegion_ID,0) FROM C_BPartner_Location WHERE C_BPartner_Location_ID=?";
                SetC_SalesRegion_ID(DB.GetSQLValue(null,
                    BpLocationSql, m_doc.GetC_BPartner_Location_ID()));
                if (C_SalesRegion_ID != 0) //	save in VO
                {
                    m_doc.SetBP_C_SalesRegion_ID(C_SalesRegion_ID);
                    s_log.Fine("C_SalesRegion_ID=" + C_SalesRegion_ID + " (from BPL)");
                }
                else //	From Sales Rep of Document -> Sales Region
                {
                    const string SalesRepSql = "SELECT COALESCE(MAX(C_SalesRegion_ID),0) FROM C_SalesRegion WHERE SalesRep_ID=?";
                    SetC_SalesRegion_ID(DB.GetSQLValue(null,
                        SalesRepSql, m_doc.GetSalesRep_ID()));
                    if (C_SalesRegion_ID != 0) //	save in VO
                    {
                        m_doc.SetBP_C_SalesRegion_ID(C_SalesRegion_ID);
                        s_log.Fine("C_SalesRegion_ID=" + C_SalesRegion_ID + " (from SR)");
                    }
                    else
                        m_doc.SetBP_C_SalesRegion_ID(-2); //	don't try again
                }
            }
            if (m_acct != null && C_SalesRegion_ID == 0)
                SetC_SalesRegion_ID(m_acct.C_SalesRegion_ID);
        }
        //
        //	log.fine("C_SalesRegion_ID=" + super.getC_SalesRegion_ID()
        //		+ ", C_BPartner_Location_ID=" + m_docVO.C_BPartner_Location_ID
        //		+ ", BP_C_SalesRegion_ID=" + m_docVO.BP_C_SalesRegion_ID
        //		+ ", SR=" + m_acctSchema.isAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_SalesRegion));
        return C_SalesRegion_ID;
    } //	getC_SalesRegion_ID

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new</param>
    /// <returns>true</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord)
        {
            s_log.Fine(ToString());
            //
            GetAD_Org_ID();
            GetC_SalesRegion_ID();
            //  Set Default Account Info
            if (GetM_Product_ID() == 0)
                SetM_Product_ID(m_acct.M_Product_ID);
            if (GetC_LocFrom_ID() == 0)
                SetC_LocFrom_ID(m_acct.C_LocFrom_ID);
            if (GetC_LocTo_ID() == 0)
                SetC_LocTo_ID(m_acct.C_LocTo_ID);
            if (GetC_BPartner_ID() == 0)
                SetC_BPartner_ID(m_acct.C_BPartner_ID);
            if (GetAD_OrgTrx_ID() == 0)
                SetAD_OrgTrx_ID(m_acct.AD_OrgTrx_ID);
            if (GetC_Project_ID() == 0)
                SetC_Project_ID(m_acct.C_Project_ID);
            if (GetC_Campaign_ID() == 0)
                SetC_Campaign_ID(m_acct.C_Campaign_ID);
            if (GetC_Activity_ID() == 0)
                SetC_Activity_ID(m_acct.C_Activity_ID);
            if (GetUser1_ID() == 0)
                SetUser1_ID(m_acct.User1_ID);
            if (GetUser2_ID() == 0)
                SetUser2_ID(m_acct.User2_ID);
            if (GetUser3_ID() == 0)
                SetUser3_ID(m_acct.User3_ID);
            if (GetUser4_ID() == 0)
                SetUser4_ID(m_acct.User4_ID);

            //  Revenue Recognition for AR Invoices
            if (Doc.DOCTYPE_ARInvoice.Equals(m_doc.GetDocumentType())
                && m_docLine is not null
                && m_docLine.GetC_RevenueRecognition_ID() != 0)
            {
                var AD_User_ID = 0;
                SetAccount_ID(
                    CreateRevenueRecognition(
                        m_docLine.GetC_RevenueRecognition_ID(), m_docLine.Get_ID(),
                        GetAD_Client_ID(), GetAD_Org_ID(), AD_User_ID,
                        GetAccount_ID(), GetC_SubAcct_ID(),
                        GetM_Product_ID(), GetC_BPartner_ID(), GetAD_OrgTrx_ID(),
                        GetC_LocFrom_ID(), GetC_LocTo_ID(),
                        GetC_SalesRegion_ID(), GetC_Project_ID(),
                        GetC_Campaign_ID(), GetC_Activity_ID(),
                        GetUser1_ID(), GetUser2_ID(), GetUser3_ID(), GetUser3_ID(),
                        GetUserElement1_ID(), GetUserElement2_ID()));
            }
        }
        return true;
    } //	beforeSave

    /// <summary>
    /// Revenue Recognition. Called from FactLine.save
    /// <para>Create Revenue recognition plan and return Unearned Revenue account to be used instead of Revenue Account.
    /// If not found, it returns the revenue account.</para>
    /// </summary>
    /// <returns>Account_ID for Unearned Revenue or Revenue Account if not found</returns>
    private int CreateRevenueRecognition(
        int C_RevenueRecognition_ID, int C_InvoiceLine_ID,
        int AD_Client_ID, int AD_Org_ID, int AD_User_ID,
        int Account_ID, int C_SubAcct_ID,
        int M_Product_ID, int C_BPartner_ID, int AD_OrgTrx_ID,
        int C_LocFrom_ID, int C_LocTo_ID, int C_SRegion_ID, int C_Project_ID,
        int C_Campaign_ID, int C_Activity_ID,
        int User1_ID, int User2_ID, int User3_ID, int User4_ID, int UserElement1_ID, int UserElement2_ID)
    {
        s_log.Fine("From Accout_ID=" + Account_ID);
        //  get VC for P_Revenue (from Product)
        var revenue = MAccount.Get(GetCtx(),
            AD_Client_ID, AD_Org_ID, GetC_AcctSchema_ID(), Account_ID, C_SubAcct_ID,
            M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID, C_LocFrom_ID, C_LocTo_ID, C_SRegion_ID,
            C_Project_ID, C_Campaign_ID, C_Activity_ID,
            User1_ID, User2_ID, User3_ID, User4_ID, UserElement1_ID, UserElement2_ID, null);
        if (revenue is not null && revenue.GetID() == 0)
            revenue.SaveEx();
        if (revenue is null || revenue.GetID() == 0)
        {
            s_log.Severe("Revenue_Acct not found");
            return Account_ID;
        }
        var P_Revenue_Acct = revenue.GetID();

        //  get Unearned Revenue Acct from BPartner Group
        var UnearnedRevenue_Acct = 0;
        var new_Account_ID = 0;
        const string Sql = "SELECT ga.UnearnedRevenue_Acct, vc.Account_ID "
            + "FROM C_BP_Group_Acct ga, C_BPartner p, C_ValidCombination vc "
            + "WHERE ga.C_BP_Group_ID=p.C_BP_Group_ID"
            + " AND ga.UnearnedRevenue_Acct=vc.C_ValidCombination_ID"
            + " AND ga.C_AcctSchema_ID=? AND p.C_BPartner_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [GetC_AcctSchema_ID(), C_BPartner_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                UnearnedRevenue_Acct = JdbcRead.GetInt(rs, 0);
                new_Account_ID = JdbcRead.GetInt(rs, 1);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }
        if (new_Account_ID == 0)
        {
            s_log.Severe("UnearnedRevenue_Acct not found");
            return Account_ID;
        }

        var plan = new MRevenueRecognitionPlan(GetCtx(), 0, null);
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_C_RevenueRecognition_ID, C_RevenueRecognition_ID);
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_C_AcctSchema_ID, GetC_AcctSchema_ID());
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_C_InvoiceLine_ID, C_InvoiceLine_ID);
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_UnEarnedRevenue_Acct, UnearnedRevenue_Acct);
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_P_Revenue_Acct, P_Revenue_Acct);
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_C_Currency_ID, GetC_Currency_ID());
        plan.Set_ValueOfColumn(X_C_RevenueRecognition_Plan.COLUMNNAME_TotalAmt, GetAcctBalance());
        if (!plan.Save(Get_TrxName()))
        {
            s_log.Severe("Plan NOT created");
            return Account_ID;
        }
        s_log.Fine("From Acctount_ID=" + Account_ID + " to " + new_Account_ID
            + " - Plan from UnearnedRevenue_Acct=" + UnearnedRevenue_Acct + " to Revenue_Acct=" + P_Revenue_Acct);
        return new_Account_ID;
    } //  createRevenueRecognition

    /// <summary>
    /// Update Line with reversed Original Amount in Accounting Currency.
    /// Also copies original dimensions like Project, etc. Called from Doc_MatchInv.
    /// </summary>
    /// <param name="AD_Table_ID">table</param>
    /// <param name="Record_ID">record</param>
    /// <param name="Line_ID">line</param>
    /// <param name="quantity">Line</param>
    /// <param name="multiplier">targetQty/documentQty</param>
    /// <returns>true if success</returns>
    public bool UpdateReverseLine(int AD_Table_ID, int Record_ID, int Line_ID, decimal? quantity, decimal? multiplier)
    {
        var success = false;

        var sql = "SELECT * "
            + "FROM Fact_Acct "
            + "WHERE C_AcctSchema_ID=? AND AD_Table_ID=? AND Record_ID=?"
            + " AND Line_ID=? AND Account_ID=? AND Qty=?";
        // MZ Goodwill
        // for Inventory Move
        if (X_M_Movement.Table_ID == AD_Table_ID)
            sql += " AND M_Locator_ID=?";
        // end MZ
        try
        {
            var parameters = new List<object?>
            {
                GetC_AcctSchema_ID(),
                AD_Table_ID,
                Record_ID,
                Line_ID,
                m_acct.Account_ID,
                Negate(quantity), // Negate quantity to get the credit account fact
            };
            // MZ Goodwill
            // for Inventory Move
            if (X_M_Movement.Table_ID == AD_Table_ID)
                parameters.Add(GetM_Locator_ID());
            // end MZ
            using var pstmt = DB.PrepareStatement(sql, parameters, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                var fact = new MFactAcct(GetCtx(), rs, Get_TrxName());
                //  Accounted Amounts - reverse
                var dr = fact.AmtAcctDr;
                var cr = fact.AmtAcctCr;

                if (MMatchInv.Table_ID == GetAD_Table_ID())
                {
                    dr = fact.AmtAcctCr;
                    cr = fact.AmtAcctDr;
                }

                // setAmtAcctDr (cr.multiply(multiplier));
                // setAmtAcctCr (dr.multiply(multiplier));
                SetAmtAcct(fact.C_Currency_ID, dr * multiplier, cr * multiplier);
                //
                //  Bayu Sistematika - Source Amounts
                //  Fixing source amounts
                var drSourceAmt = fact.AmtSourceDr;
                var crSourceAmt = fact.AmtSourceCr;

                if (MMatchInv.Table_ID == GetAD_Table_ID())
                {
                    drSourceAmt = fact.AmtSourceCr;
                    crSourceAmt = fact.AmtSourceDr;
                }

                SetAmtSource(fact.C_Currency_ID, drSourceAmt * multiplier, crSourceAmt * multiplier);
                //  end Bayu Sistematika
                //
                success = true;
                s_log.Fine("(Table=" + AD_Table_ID
                    + ",Record_ID=" + Record_ID
                    + ",Line=" + Record_ID
                    + ", Account=" + m_acct
                    + ",dr=" + dr + ",cr=" + cr
                    + ") - DR=" + GetAmtSourceDr() + "|" + GetAmtAcctDr()
                    + ", CR=" + GetAmtSourceCr() + "|" + GetAmtAcctCr());
                //	Dimensions
                SetAD_OrgTrx_ID(fact.AD_OrgTrx_ID);
                SetC_Project_ID(fact.C_Project_ID);
                SetC_ProjectPhase_ID(fact.C_ProjectPhase_ID);
                SetC_ProjectTask_ID(fact.C_ProjectTask_ID);
                SetC_Activity_ID(fact.C_Activity_ID);
                SetC_Campaign_ID(fact.C_Campaign_ID);
                SetC_SalesRegion_ID(fact.C_SalesRegion_ID);
                SetC_LocFrom_ID(fact.C_LocFrom_ID);
                SetC_LocTo_ID(fact.C_LocTo_ID);
                SetM_Product_ID(fact.M_Product_ID);
                SetM_Locator_ID(fact.M_Locator_ID);
                SetUser1_ID(fact.User1_ID);
                SetUser2_ID(fact.User2_ID);
                SetUser3_ID(fact.User3_ID);
                SetUser4_ID(fact.User4_ID);
                SetC_UOM_ID(fact.C_UOM_ID);
                SetC_Tax_ID(fact.C_Tax_ID);
                //	Org for cross charge
                SetAD_Org_ID(fact.AD_Org_ID);
            }
            else
            {
                s_log.Warning("Not Found (try later) "
                    + ",C_AcctSchema_ID=" + GetC_AcctSchema_ID()
                    + ", AD_Table_ID=" + AD_Table_ID
                    + ",Record_ID=" + Record_ID
                    + ",Line_ID=" + Line_ID
                    + ", Account_ID=" + m_acct.Account_ID);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
        return success;
    } //  updateReverseLine

    /// <summary>Returns the scale (digits after the decimal point) of a <see cref="decimal"/> (Java
    /// <c>BigDecimal.scale()</c>).</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Negates a nullable amount (Java <c>BigDecimal.negate()</c> on a non-null value).</summary>
    private static decimal Negate(decimal? value) => -(value ?? 0m);

    /// <summary>Asset id (Java's generated getter; <c>A_Asset_ID</c> itself is also a writable property).</summary>
    public int GetA_Asset_ID() => A_Asset_ID;

    /// <summary>AD_Table_ID of the source document.</summary>
    public int GetAD_Table_ID() => AD_Table_ID;

    /// <summary>Sets AD_Table_ID (Java's generated setter).</summary>
    public void SetAD_Table_ID(int adTableId) => Set_Value(COLUMNNAME_AD_Table_ID, adTableId);

    /// <summary>Record_ID of the source document (Java getter, <c>int</c>).</summary>
    public int GetRecord_ID() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Record_ID));

    /// <summary>Sets Record_ID (Java's generated setter).</summary>
    public void SetRecord_ID(int recordId) => Set_Value(COLUMNNAME_Record_ID, recordId);

    /// <summary>Line_ID of the source document line.</summary>
    public int GetLine_ID() => Line_ID;

    /// <summary>Sets Line_ID (Java's generated setter).</summary>
    public void SetLine_ID(int lineId) => Set_Value(COLUMNNAME_Line_ID, lineId);

    /// <summary>Sets AD_Client_ID without derivation (Java's generated setter).</summary>
    public void SetAD_Client_ID(int adClientId)
    {
        if (adClientId < 0)
        {
            throw new ArgumentException("AD_Client_ID is negative");
        }

        Set_ValueNoCheck(COLUMNNAME_AD_Client_ID, adClientId);
    }

    /// <summary>Sets AD_Org_ID without derivation (Java's generated setter).</summary>
    public void SetAD_Org_ID(int adOrgId)
    {
        if (adOrgId < 0)
        {
            throw new ArgumentException("AD_Org_ID is negative");
        }

        Set_ValueNoCheck(COLUMNNAME_AD_Org_ID, adOrgId);
    }

    /// <summary>Accounting schema id.</summary>
    public int GetC_AcctSchema_ID() => C_AcctSchema_ID;

    /// <summary>Sets C_AcctSchema_ID.</summary>
    public void SetC_AcctSchema_ID(int cAcctSchemaId) => Set_Value(COLUMNNAME_C_AcctSchema_ID, cAcctSchemaId);

    /// <summary>Account id.</summary>
    public int GetAccount_ID() => Account_ID;

    /// <summary>Sets Account_ID.</summary>
    public void SetAccount_ID(int accountId) => Set_Value(COLUMNNAME_Account_ID, accountId);

    /// <summary>Sub-account id.</summary>
    public int GetC_SubAcct_ID() => C_SubAcct_ID;

    /// <summary>Sets C_SubAcct_ID.</summary>
    public void SetC_SubAcct_ID(int cSubAcctId) => Set_Value(COLUMNNAME_C_SubAcct_ID, cSubAcctId);

    /// <summary>Source amount debit.</summary>
    public decimal? GetAmtSourceDr() => AmtSourceDr;

    /// <summary>Sets AmtSourceDr.</summary>
    public void SetAmtSourceDr(decimal? amtSourceDr) => Set_Value(COLUMNNAME_AmtSourceDr, amtSourceDr);

    /// <summary>Source amount credit.</summary>
    public decimal? GetAmtSourceCr() => AmtSourceCr;

    /// <summary>Sets AmtSourceCr.</summary>
    public void SetAmtSourceCr(decimal? amtSourceCr) => Set_Value(COLUMNNAME_AmtSourceCr, amtSourceCr);

    /// <summary>Accounted amount debit.</summary>
    public decimal? GetAmtAcctDr() => AmtAcctDr;

    /// <summary>Sets AmtAcctDr.</summary>
    public void SetAmtAcctDr(decimal? amtAcctDr) => Set_Value(COLUMNNAME_AmtAcctDr, amtAcctDr);

    /// <summary>Accounted amount credit.</summary>
    public decimal? GetAmtAcctCr() => AmtAcctCr;

    /// <summary>Sets AmtAcctCr.</summary>
    public void SetAmtAcctCr(decimal? amtAcctCr) => Set_Value(COLUMNNAME_AmtAcctCr, amtAcctCr);

    /// <summary>Currency id.</summary>
    public int GetC_Currency_ID() => C_Currency_ID;

    /// <summary>Sets C_Currency_ID.</summary>
    public void SetC_Currency_ID(int cCurrencyId) => Set_Value(COLUMNNAME_C_Currency_ID, cCurrencyId);

    /// <summary>Accounting date.</summary>
    public DateTime? GetDateAcct() => DateAcct;

    /// <summary>Sets DateAcct.</summary>
    public void SetDateAcct(DateTime? dateAcct) => Set_Value(COLUMNNAME_DateAcct, dateAcct);

    /// <summary>Sets DateTrx.</summary>
    public void SetDateTrx(DateTime? dateTrx) => Set_Value(COLUMNNAME_DateTrx, dateTrx);

    /// <summary>Period id.</summary>
    public int GetC_Period_ID() => C_Period_ID;

    /// <summary>Sets C_Period_ID.</summary>
    public void SetC_Period_ID(int cPeriodId) => Set_Value(COLUMNNAME_C_Period_ID, cPeriodId);

    /// <summary>Tax id.</summary>
    public int GetC_Tax_ID() => C_Tax_ID;

    /// <summary>Sets C_Tax_ID.</summary>
    public void SetC_Tax_ID(int cTaxId) => Set_Value(COLUMNNAME_C_Tax_ID, cTaxId);

    /// <summary>UOM id.</summary>
    public int GetC_UOM_ID() => C_UOM_ID;

    /// <summary>Sets C_UOM_ID.</summary>
    public void SetC_UOM_ID(int cUomId) => Set_Value(COLUMNNAME_C_UOM_ID, cUomId);

    /// <summary>Budget id.</summary>
    public int GetGL_Budget_ID() => GL_Budget_ID;

    /// <summary>Sets GL_Budget_ID.</summary>
    public void SetGL_Budget_ID(int glBudgetId) => Set_Value(COLUMNNAME_GL_Budget_ID, glBudgetId);

    /// <summary>GL category id.</summary>
    public int GetGL_Category_ID() => GL_Category_ID;

    /// <summary>Sets GL_Category_ID.</summary>
    public void SetGL_Category_ID(int glCategoryId) => Set_Value(COLUMNNAME_GL_Category_ID, glCategoryId);

    /// <summary>Locator id.</summary>
    public int GetM_Locator_ID() => M_Locator_ID;

    /// <summary>Product id.</summary>
    public int GetM_Product_ID() => M_Product_ID;

    /// <summary>Sets M_Product_ID.</summary>
    public void SetM_Product_ID(int mProductId) => Set_Value(COLUMNNAME_M_Product_ID, mProductId);

    /// <summary>Business partner id.</summary>
    public int GetC_BPartner_ID() => C_BPartner_ID;

    /// <summary>Sets C_BPartner_ID.</summary>
    public void SetC_BPartner_ID(int cBPartnerId) => Set_Value(COLUMNNAME_C_BPartner_ID, cBPartnerId);

    /// <summary>Transaction organization id.</summary>
    public int GetAD_OrgTrx_ID() => AD_OrgTrx_ID;

    /// <summary>Sets AD_OrgTrx_ID.</summary>
    public void SetAD_OrgTrx_ID(int adOrgTrxId) => Set_Value(COLUMNNAME_AD_OrgTrx_ID, adOrgTrxId);

    /// <summary>Project id.</summary>
    public int GetC_Project_ID() => C_Project_ID;

    /// <summary>Sets C_Project_ID.</summary>
    public void SetC_Project_ID(int cProjectId) => Set_Value(COLUMNNAME_C_Project_ID, cProjectId);

    /// <summary>Project phase id.</summary>
    public int GetC_ProjectPhase_ID() => C_ProjectPhase_ID;

    /// <summary>Sets C_ProjectPhase_ID.</summary>
    public void SetC_ProjectPhase_ID(int cProjectPhaseId) => Set_Value(COLUMNNAME_C_ProjectPhase_ID, cProjectPhaseId);

    /// <summary>Project task id.</summary>
    public int GetC_ProjectTask_ID() => C_ProjectTask_ID;

    /// <summary>Sets C_ProjectTask_ID.</summary>
    public void SetC_ProjectTask_ID(int cProjectTaskId) => Set_Value(COLUMNNAME_C_ProjectTask_ID, cProjectTaskId);

    /// <summary>Campaign id.</summary>
    public int GetC_Campaign_ID() => C_Campaign_ID;

    /// <summary>Sets C_Campaign_ID.</summary>
    public void SetC_Campaign_ID(int cCampaignId) => Set_Value(COLUMNNAME_C_Campaign_ID, cCampaignId);

    /// <summary>Activity id.</summary>
    public int GetC_Activity_ID() => C_Activity_ID;

    /// <summary>Sets C_Activity_ID.</summary>
    public void SetC_Activity_ID(int cActivityId) => Set_Value(COLUMNNAME_C_Activity_ID, cActivityId);

    /// <summary>Location from id.</summary>
    public int GetC_LocFrom_ID() => C_LocFrom_ID;

    /// <summary>Sets C_LocFrom_ID.</summary>
    public void SetC_LocFrom_ID(int cLocFromId) => Set_Value(COLUMNNAME_C_LocFrom_ID, cLocFromId);

    /// <summary>Location to id.</summary>
    public int GetC_LocTo_ID() => C_LocTo_ID;

    /// <summary>Sets C_LocTo_ID.</summary>
    public void SetC_LocTo_ID(int cLocToId) => Set_Value(COLUMNNAME_C_LocTo_ID, cLocToId);

    /// <summary>Sets C_SalesRegion_ID.</summary>
    public void SetC_SalesRegion_ID(int cSalesRegionId) => Set_Value(COLUMNNAME_C_SalesRegion_ID, cSalesRegionId);

    /// <summary>User element 1 id.</summary>
    public int GetUser1_ID() => User1_ID;

    /// <summary>Sets User1_ID.</summary>
    public void SetUser1_ID(int user1Id) => Set_Value(COLUMNNAME_User1_ID, user1Id);

    /// <summary>User element 2 id.</summary>
    public int GetUser2_ID() => User2_ID;

    /// <summary>Sets User2_ID.</summary>
    public void SetUser2_ID(int user2Id) => Set_Value(COLUMNNAME_User2_ID, user2Id);

    /// <summary>User element 3 id.</summary>
    public int GetUser3_ID() => User3_ID;

    /// <summary>Sets User3_ID.</summary>
    public void SetUser3_ID(int user3Id) => Set_Value(COLUMNNAME_User3_ID, user3Id);

    /// <summary>User element 4 id.</summary>
    public int GetUser4_ID() => User4_ID;

    /// <summary>Sets User4_ID.</summary>
    public void SetUser4_ID(int user4Id) => Set_Value(COLUMNNAME_User4_ID, user4Id);

    /// <summary>User defined element 1 id.</summary>
    public int GetUserElement1_ID() => UserElement1_ID;

    /// <summary>Sets UserElement1_ID.</summary>
    public void SetUserElement1_ID(int userElement1Id) => Set_Value(COLUMNNAME_UserElement1_ID, userElement1Id);

    /// <summary>User defined element 2 id.</summary>
    public int GetUserElement2_ID() => UserElement2_ID;

    /// <summary>Sets UserElement2_ID.</summary>
    public void SetUserElement2_ID(int userElement2Id) => Set_Value(COLUMNNAME_UserElement2_ID, userElement2Id);

    /// <summary>Quantity.</summary>
    public decimal? GetQty() => Qty;

    /// <summary>Sets Qty.</summary>
    public void SetQty(decimal? qty) => Set_Value(COLUMNNAME_Qty, qty);

    /// <summary>Description.</summary>
    public string? GetDescription() => Description;

    /// <summary>Sets Description (Java's generated setter).</summary>
    public void SetDescription(string? description) => Set_Value(COLUMNNAME_Description, description);

    /// <summary>Posting type ("A" actual, "B" budget, ...).</summary>
    public string? GetPostingType() => PostingType;

    /// <summary>Sets PostingType.</summary>
    public void SetPostingType(string? postingType) => Set_Value(COLUMNNAME_PostingType, postingType);
}
