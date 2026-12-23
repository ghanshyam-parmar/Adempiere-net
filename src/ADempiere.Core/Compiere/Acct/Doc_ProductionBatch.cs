using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;

namespace Compiere.Acct;

/// <summary>
/// Post Order Documents.
/// <para>Table: M_ProductionBatch; Document Types: MPO (ProductionBatch).</para>
/// Port of <c>org.compiere.acct.Doc_ProductionBatch</c> (<c>Doc_ProductionBatch.java</c>, 117 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>; <c>Env.ZERO</c> -&gt; <c>0m</c> (the ported <c>Env</c> declares no arithmetic
/// constants).</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/> of
/// <see cref="Fact"/>.</description></item>
/// <item><description>The Java document model <c>MProductionBatch</c> is not ported; the generated
/// <see cref="X_M_ProductionBatch"/> persistent object (a <c>PO</c>) supplies every column the document reads
/// (<c>MovementDate</c>), exactly like the Java model's generated base class. No class is
/// invented.</description></item>
/// <item><description><c>I_M_ProductionBatch.COLUMNNAME_MovementDate</c> -&gt;
/// <see cref="X_M_ProductionBatch.COLUMNNAME_MovementDate"/> (same column name).</description></item>
/// <item><description><c>serialVersionUID</c> and the Java import list have no C# counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type passed here is <c>DOCTYPE_ManufacturingPlannedOrder</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c> (Java <c>p_lines</c>).</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_ManufacturingPlannedOrder</c>,
/// <c>AMTTYPE_Gross</c>, <c>AMTTYPE_Net</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>SetC_Currency_ID(int)</c>, <c>SetDateDoc(DateTime?)</c>,
/// <c>SetDateAcct(DateTime?)</c>, <c>SetAmount(int, decimal?)</c>, and the static
/// <c>Doc.GetDateAcctColumnName()</c> hidden by <c>GetDateAcctColumnName()</c>.</description></item>
/// </list>
/// <para>Omitted Java members (and why): nothing is omitted; the class has no lines and creates no facts, exactly as
/// in Java.</para>
/// </remarks>
public class Doc_ProductionBatch : Doc
{
    /// <summary>Creates the posting document for a M_ProductionBatch record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the M_ProductionBatch row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_ProductionBatch(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(X_M_ProductionBatch), rs, DOCTYPE_ManufacturingPlannedOrder, trxName)
    {
    } //	Doc_ProductionBatch

    /// <summary>
    /// Load Specific Document Details.
    /// Only dates, amounts = zero.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        var pb = (X_M_ProductionBatch)GetPO();
        SetDateDoc(pb.MovementDate);
        SetDateAcct(pb.MovementDate);
        // Amounts
        SetAmount(Doc.AMTTYPE_Gross, 0m); //	Env.ZERO
        SetAmount(Doc.AMTTYPE_Net, 0m); //	Env.ZERO
        // Contained Objects
        p_lines = LoadLines(pb);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Lines.
    /// </summary>
    /// <param name="pb">Production batch (unused: Java always returns the empty array).</param>
    /// <returns>Empty DocLine array.</returns>
    private static DocLine[] LoadLines(X_M_ProductionBatch pb)
    {
        var list = new List<DocLine>();

        // Return Array
        var dls = new DocLine[list.Count];
        list.CopyTo(dls);
        return dls;
    } //	loadLines

    /// <summary>
    /// Get Source Currency Balance.
    /// </summary>
    /// <returns>Zero.</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        return retValue;
    } //	getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for MPO.
    /// <para>No facts.</para>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Empty fact list.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        var facts = new List<Fact>();

        return facts;
    } //	createFacts

    /// <summary>
    /// Returns the accounting-date column of M_ProductionBatch.
    /// </summary>
    /// <returns><c>MovementDate</c>.</returns>
    public static new string GetDateAcctColumnName()
    {
        return X_M_ProductionBatch.COLUMNNAME_MovementDate;
    }
} //	Doc_ProductionBatch
