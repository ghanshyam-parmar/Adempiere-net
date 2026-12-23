using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Project Issue.
/// <para>Note: will load the default GL Category. Set up a document type to set the GL Category.</para>
/// Port of <c>org.compiere.acct.Doc_ProjectIssue</c> (<c>Doc_ProjectIssue.java</c>, 275 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>PreparedStatement</c> -&gt;
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> with <c>using</c> declarations instead of the Java
/// <c>finally DB.close(rs, pstmt)</c>; <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>? (costs) /
/// <see cref="decimal"/> (running total); <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>negate()</c> -&gt; unary minus;
/// <c>Timestamp</c> -&gt; <see cref="DateTime"/>?.</description></item>
/// <item><description>Java's <c>MProjectIssue</c> is not ported: the generated <see cref="X_C_ProjectIssue"/> record
/// (a <c>PO</c>) supplies <c>MovementDate</c>/<c>MovementQty</c>/<c>M_Product_ID</c>/<c>C_Project_ID</c>/
/// <c>M_InOutLine_ID</c>/<c>S_TimeExpenseLine_ID</c>/<c>Line</c>; <c>MProjectIssue.getParent()</c> becomes the
/// documented <c>C_Project_ID</c>-based read of <see cref="X_C_Project"/> in <see cref="GetDocumentNo"/>. No class is
/// invented.</description></item>
/// <item><description>Java's <c>MProject.getProjectCategory()</c> -&gt; <see cref="X_C_Project.ProjectCategory"/>, and
/// <c>MProject.PROJECTCATEGORY_AssetProject</c> is not emitted by the C# generator, so its Java value <c>"A"</c> is
/// declared in <see cref="PROJECTCATEGORY_AssetProject"/>.</description></item>
/// <item><description><c>ProductCost.ACCTTYPE_P_Asset</c>/<c>ACCTTYPE_P_Expense</c> -&gt; the documented local constants
/// <see cref="ACCTTYPE_P_Asset"/> / <see cref="ACCTTYPE_P_Expense"/> (<c>ProductCost</c> is not ported);
/// <c>Doc.ACCTTYPE_ProjectWIP</c>/<c>ACCTTYPE_ProjectAsset</c> come from the ported base class.</description></item>
/// <item><description><c>MProduct.get(ctx, id)</c> -&gt; <c>MProduct.Get(ctx, id)</c>
/// (returns <see cref="MProduct"/>?); <c>product.isService()</c> -&gt; <see cref="MProduct.IsService"/>.</description></item>
/// <item><description><c>MCostDetail.existsCost(cost)</c> -&gt; <see cref="MCostDetail.ExistsCost"/>,
/// <c>MCostDetail.getTotalCost(cost, as)</c> -&gt; <see cref="MCostDetail.GetTotalCost"/> (returns
/// <see cref="decimal"/>?). <c>ResultSet.getBigDecimal(1)</c> is reproduced by <see cref="GetBigDecimal"/>
/// (1-based Java index -&gt; 0-based reader ordinal, SQL NULL -&gt; <see langword="null"/>).</description></item>
/// <item><description><c>I_C_ProjectIssue.COLUMNNAME_MovementDate</c> -&gt;
/// <see cref="X_C_ProjectIssue.COLUMNNAME_MovementDate"/>; <c>Level.SEVERE</c> -&gt;
/// <see cref="LogLevel.Severe"/>; Java's <c>serialVersionUID</c> has no counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type passed here is <c>DOCTYPE_ProjectIssue</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>); <c>public virtual string? GetDocumentNo()</c> (Java's
/// <c>getDocumentNo</c>).</description></item>
/// <item><description><c>protected string? p_Error</c>; <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_ProjectIssue</c>, <c>ACCTTYPE_ProjectWIP</c>,
/// <c>ACCTTYPE_ProjectAsset</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>Get_ID()</c>,
/// <c>GetAD_Client_ID()</c>, <c>GetAD_Org_ID()</c>, <c>SetC_Currency_ID(int)</c>, <c>GetC_Currency_ID()</c>,
/// <c>SetDateDoc(DateTime?)</c>, <c>SetDateAcct(DateTime?)</c>, <c>GetAccount(int, MAcctSchema)</c>; the static
/// <c>Doc.GetDateAcctColumnName()</c> hidden by <c>GetDateAcctColumnName()</c>.</description></item>
/// <item><description><c>MAcctSchema.C_Currency_ID</c> (property).</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>,
/// <c>POST_Actual</c>; <c>Fact.CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>; <see cref="FactLine"/>
/// <c>SetQty(decimal?)</c>, <c>SetM_Locator_ID(int)</c>, <c>SetLocationFromLocator(int, bool)</c>;
/// <see cref="DocLine"/> ctor <c>(PO, Doc)</c>, <c>SetQty(decimal?, bool)</c>, <c>GetQty()</c>,
/// <c>GetM_Product_ID()</c>, <c>GetM_Locator_ID()</c>, <c>GetAccount(int, MAcctSchema)</c>,
/// <c>GetCostDetail(MAcctSchema, bool)</c>.</para>
/// <para>Omitted Java members (and why): none. (The Java <c>finally</c> blocks that close the statement/result set are
/// expressed by the <c>using</c> declarations.)</para>
/// </remarks>
public class Doc_ProjectIssue : Doc
{
    /// <summary>Creates the posting document for a C_ProjectIssue record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the C_ProjectIssue row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_ProjectIssue(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(X_C_ProjectIssue), rs, DOCTYPE_ProjectIssue, trxName)
    {
    } //	Doc_ProjectIssue

    /// <summary>Pseudo Line.</summary>
    private DocLine m_line = null!;

    /// <summary>Issue.</summary>
    private X_C_ProjectIssue m_issue = null!;

    /// <summary>
    /// Load Document Details.
    /// </summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        m_issue = (X_C_ProjectIssue)GetPO();
        SetDateDoc(m_issue.MovementDate);
        SetDateAcct(m_issue.MovementDate);

        //	Pseudo Line
        m_line = new DocLine(m_issue, this);
        m_line.SetQty(m_issue.MovementQty, true); //  sets Trx and Storage Qty

        //	Pseudo Line Check
        if (m_line.GetM_Product_ID() == 0)
        {
            log.Warning(m_line.ToString() + " - No Product");
        }

        log.Fine(m_line.ToString());
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Get DocumentNo.
    /// </summary>
    /// <returns>Document no.</returns>
    public override string? GetDocumentNo()
    {
        //	Java's MProjectIssue.getParent() returns the project only when C_Project_ID is set.
        var cProjectId = m_issue.C_Project_ID;
        if (cProjectId != 0)
        {
            var p = new X_C_Project(GetCtx(), cProjectId, GetTrxName());
            return p.Value + " #" + m_issue.Line;
        }

        return "(" + m_issue.GetID() + ")";
    } //	getDocumentNo

    /// <summary>
    /// Get Balance.
    /// </summary>
    /// <returns>Zero (always balanced).</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        return retValue;
    } //	getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for PJI.
    /// <code>
    /// Issue
    ///     ProjectWIP      DR
    ///     Inventory               CR
    /// </code>
    /// <para>Project Account is either Asset or WIP depending on Project Type.</para>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact list.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        //  create Fact Header
        var fact = new Fact(this, as_, Fact.POST_Actual);
        SetC_Currency_ID(as_.C_Currency_ID);

        var project = new X_C_Project(GetCtx(), m_issue.C_Project_ID, GetTrxName());
        var projectCategory = project.ProjectCategory;
        var product = MProduct.Get(GetCtx(), m_issue.M_Product_ID)!;

        //  Line pointers
        FactLine dr;
        FactLine cr;

        //  Issue Cost
        decimal? costs = null;
        var total = 0m; //	Env.ZERO
        if (m_issue.M_InOutLine_ID != 0)
        {
            costs = GetPOCost(as_);
        }
        else if (m_issue.S_TimeExpenseLine_ID != 0)
        {
            costs = GetLaborCost(as_);
        }

        if (costs == null) //	standard Product Costs
        {
            foreach (var cost in m_line.GetCostDetail(as_, false))
            {
                if (!MCostDetail.ExistsCost(cost))
                {
                    continue;
                }

                costs = MCostDetail.GetTotalCost(cost, as_);
                total += costs ?? 0m;
            }
        }

        if (total == 0m)
        {
            p_Error = "Resubmit - No Costs for " + product.Name;
            log.Log(LogLevel.Severe, p_Error!);
            return null;
        }

        //  Project         DR
        var acctType = Doc.ACCTTYPE_ProjectWIP;
        if (PROJECTCATEGORY_AssetProject.Equals(projectCategory, StringComparison.Ordinal))
        {
            acctType = Doc.ACCTTYPE_ProjectAsset;
        }

        dr = fact.CreateLine(m_line,
            GetAccount(acctType, as_), as_.C_Currency_ID, costs, null)!;
        dr.SetQty(-(m_line.GetQty() ?? 0m));

        //  Inventory               CR
        acctType = ACCTTYPE_P_Asset;
        if (product.IsService())
        {
            acctType = ACCTTYPE_P_Expense;
        }

        cr = fact.CreateLine(m_line,
            m_line.GetAccount(acctType, as_),
            as_.C_Currency_ID, null, costs)!;
        cr.SetM_Locator_ID(m_line.GetM_Locator_ID());
        cr.SetLocationFromLocator(m_line.GetM_Locator_ID(), true); //	from Loc
        //
        var facts = new List<Fact>();
        facts.Add(fact);
        return facts;
    } //	createFact

    /// <summary>
    /// Get PO Costs in Currency of AcctSchema.
    /// </summary>
    /// <param name="as_">Account Schema.</param>
    /// <returns>Unit PO Cost.</returns>
    private decimal? GetPOCost(MAcctSchema as_)
    {
        decimal? retValue = null;
        //	Uses PO Date
        var sql = "SELECT currencyConvert(ol.PriceActual, o.C_Currency_ID, ?, o.DateOrdered, o.C_ConversionType_ID, ?, ?) "
                  + "FROM C_OrderLine ol"
                  + " INNER JOIN M_InOutLine iol ON (iol.C_OrderLine_ID=ol.C_OrderLine_ID)"
                  + " INNER JOIN C_Order o ON (o.C_Order_ID=ol.C_Order_ID) "
                  + "WHERE iol.M_InOutLine_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                new object?[]
                {
                    as_.C_Currency_ID,
                    GetAD_Client_ID(),
                    GetAD_Org_ID(),
                    m_issue.M_InOutLine_ID
                }, GetTrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = GetBigDecimal(rs, 0);
                log.Fine("POCost = " + retValue);
            }
            else
            {
                log.Warning("Not found for M_InOutLine_ID=" + m_issue.M_InOutLine_ID);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
        //	Java's finally DB.close(rs, pstmt) is covered by the using declarations.

        return retValue;
    } //	getPOCost();

    /// <summary>
    /// Get Labor Cost from Expense Report.
    /// </summary>
    /// <param name="as_">Account Schema (unused in Java: the query is not currency-filtered).</param>
    /// <returns>Unit Labor Cost.</returns>
    private decimal GetLaborCost(MAcctSchema as_)
    {
        // Todor Lulov 30.01.2008
        var retValue = 0m; //	Env.ZERO
        var qty = 0m; //	Env.ZERO

        var sql = "SELECT ConvertedAmt, Qty FROM S_TimeExpenseLine "
                  + " WHERE S_TimeExpenseLine.S_TimeExpenseLine_ID = ?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                new object?[] { m_issue.S_TimeExpenseLine_ID }, GetTrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = GetBigDecimal(rs, 0) ?? 0m;
                qty = GetBigDecimal(rs, 1) ?? 0m;
                retValue = retValue * qty;
                log.Fine("ExpLineCost = " + retValue);
            }
            else
            {
                log.Warning("Not found for S_TimeExpenseLine_ID=" + m_issue.S_TimeExpenseLine_ID);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
        //	Java's finally DB.close(rs, pstmt) is covered by the using declarations.

        return retValue;
    } //	getLaborCost

    /// <summary>
    /// Reads a decimal column, mapping SQL <c>NULL</c> to <see langword="null"/> (Java's
    /// <c>ResultSet.getBigDecimal</c>).
    /// </summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">0-based column ordinal (Java's 1-based index minus one).</param>
    /// <returns>The column value, or <see langword="null"/>.</returns>
    private static decimal? GetBigDecimal(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);

    /// <summary>
    /// Returns the accounting-date column of C_ProjectIssue.
    /// </summary>
    /// <returns><c>MovementDate</c>.</returns>
    public static new string GetDateAcctColumnName()
    {
        return X_C_ProjectIssue.COLUMNNAME_MovementDate;
    }

    /// <summary>Project category "Asset Project" (<c>MProject.PROJECTCATEGORY_AssetProject</c> = "A").</summary>
    /// <remarks>The generated C# <see cref="X_C_Project"/> does not emit the Java <c>PROJECTCATEGORY_*</c> constants;
    /// the value is taken from the Java generated model.</remarks>
    private const string PROJECTCATEGORY_AssetProject = "A";

    /// <summary>Product cost account type: asset (<c>ProductCost.ACCTTYPE_P_Asset</c> = 3).</summary>
    private const int ACCTTYPE_P_Asset = 3;

    /// <summary>Product cost account type: expense (<c>ProductCost.ACCTTYPE_P_Expense</c> = 2).</summary>
    private const int ACCTTYPE_P_Expense = 2;
} //	DocProjectIssue
