using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Cost;

/// <summary>
/// Cost detail model: one line of the material cost ledger, keyed by accounting schema, cost type, cost element and
/// the document line or material transaction that produced it.
/// Port of <c>org.compiere.model.MCostDetail</c> (1,118 lines).
/// </summary>
/// <remarks>
/// <para>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Cost</c> together with the rest of the costing closure. <c>ADempiere.Core.csproj</c> currently
/// excludes <c>Compiere/Model/Cost/**</c> from compilation ("the costing closure MCost &lt;-&gt; MCostDetail/MCostQueue
/// is staged here until complete"), so this file is staged rather than built.</para>
/// <para>General substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> → the provider-neutral
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> statement over <see cref="DbDataReader"/>;
/// <c>Env.ZERO</c>/<c>BigDecimal.ZERO</c> → <see cref="decimal.Zero"/> (the port has no <c>Env.ZERO</c>);
/// <c>StringBuffer</c>/<c>StringBuilder</c> → <see cref="StringBuilder"/>; <c>Level.SEVERE</c> →
/// <see langword="LogLevel.Severe"/>; <c>DB.close(rs, pstmt)</c> → <see langword="using"/>; <c>SQLException</c> →
/// <see cref="Exception"/> (ADO.NET raises provider-specific exceptions).</para>
/// <para>Unported neighbour classes and how they are handled:</para>
/// <list type="bullet">
/// <item><c>MTransaction</c> is not ported. Every signature that takes one takes the generated
/// <see cref="X_M_Transaction"/> instead, which exposes all the columns the Java code reads.
/// <c>MTransaction.getM_Warehouse_ID()</c> (which resolves the locator's warehouse) is reproduced by
/// <see cref="GetWarehouseID"/>; <c>MTransaction.getDocumentLine()</c> — which needs the unported document line
/// classes — is reproduced for the only two values this class consumes (<c>DateAcct</c> and <c>C_DocType_ID</c>) by
/// <see cref="GetTransactionDocumentValues"/>, which joins the transaction's <c>*_Line_ID</c> to its document header
/// for the in-out, inventory, movement, production, project-issue and PP cost collector cases and returns
/// <c>(null, 0)</c> otherwise.</item>
/// <item><c>MMatchPO</c>, <c>MMatchInv</c> and <c>MLandedCostAllocation</c> are not ported and their <c>instanceof</c>
/// tests are reproduced by comparing <see cref="IDocumentLine.Get_TableName"/> with the table name. Their
/// class-specific getters that are not part of <see cref="IDocumentLine"/> (<c>MMatchPO.getC_OrderLine_ID()</c>,
/// <c>MMatchInv.getC_InvoiceLine_ID()</c>) are read generically from the <c>C_OrderLine_ID</c>/<c>C_InvoiceLine_ID</c>
/// columns through <see cref="PO"/> (0 when the model is not a <see cref="PO"/>); see
/// <see cref="GetModelColumn"/>.</item>
/// <item><c>CostEngine.getIDColumnName(IDocumentLine)</c> is not ported; <see cref="GetIDColumnName"/> reproduces it
/// (the <c>MMatchPO</c>/<c>MMatchInv</c> special cases are detected by table name).</item>
/// <item><c>DocLine</c> (the <c>getByDocLine</c> parameter) is not ported; the closest available abstraction,
/// <see cref="IDocumentLine"/>, is used. The Java methods it calls — <c>getTableName</c>, <c>getCtx</c>,
/// <c>getTrxName</c>, <c>getAD_Client_ID</c>, <c>getM_Product_ID</c>, <c>get_ID</c> — all exist on that interface.</item>
/// <item><c>MInvoiceLine</c> and <c>MInOutLine</c> (the <c>getByDocLineMatchInv</c> parameters) are not ported; the
/// generated <see cref="X_C_InvoiceLine"/> and <see cref="X_M_InOutLine"/> are used, which expose every column the
/// method reads. <c>MLandedCostAllocation</c> is likewise represented by <see cref="X_C_LandedCostAllocation"/> in
/// <see cref="GetByDocLineLandedCost"/>.</item>
/// <item><c>Query.sum(String)</c> and <c>Query.aggregate(String, AGGREGATE_SUM)</c> are not ported (the port's
/// <see cref="Query"/> has no aggregate support); <see cref="SumAggregate"/> builds the same
/// <c>SELECT SUM(...)</c> and executes it through <c>DB.GetSQLValueBDEx</c>. <c>Query.list</c>/<c>Query.first</c> become
/// <c>Query.List&lt;T&gt;()</c>/<c>Query.First&lt;T&gt;()</c>.</item>
/// <item><c>MClientInfo.getMAcctSchema1()</c> is ported but currently returns <see langword="null"/> (its own
/// documented gap), so the optional <c>C_AcctSchema_ID</c> filter of the deprecated <see cref="Get(IDictionary{string, object?}, string?, int, int, string?)"/>
/// is never added here.</item>
/// <item>The generated <see cref="X_M_CostDetail"/> exposes getter-only properties for the non-updateable columns
/// (<c>AD_Client_ID</c>, <c>AD_Org_ID</c>, <c>C_AcctSchema_ID</c>, <c>M_AttributeSetInstance_ID</c>,
/// <c>M_CostElement_ID</c>, <c>M_Product_ID</c>, <c>M_Warehouse_ID</c>). The writes that Java performs through the
/// generated setters go through <c>PO.Set_ValueNoCheck</c> with the generated <c>COLUMNNAME_*</c> constants — exactly
/// the call the Java generated setters make — and are always applied to <see langword="this"/>.</item>
/// <item>Java's <c>setAmt</c>/<c>setQty</c> overrides (null → zero) are expressed as <see langword="new"/> properties
/// <see cref="Amt"/>/<see cref="Qty"/>, and the <c>getM_Warehouse_ID</c> override as the <see langword="new"/>
/// property <see cref="M_Warehouse_ID"/>. Property hiding is not virtual dispatch, so code that holds an
/// <see cref="X_M_CostDetail"/> reference sees the generated member, as in Java only for <c>getM_Warehouse_ID</c>
/// (which is genuinely overridden there).</item>
/// <item>Java's <c>getM_CostType()</c> override only forwards to the generated getter with a TODO; the port exposes
/// <see cref="GetM_CostType"/> through the cached <c>MCostType.Get</c> accessor.</item>
/// <item>Flag columns (<c>Processed</c>, <c>IsSOTrx</c>, <c>Processing</c>) are <see cref="string"/> "Y"/"N" in this
/// port; Java's <c>setProcessed(false)</c> becomes <c>Set_ValueNoCheck("Processed", "N")</c> and the boolean
/// <c>Processing</c> query parameter becomes <c>"N"</c>.</item>
/// <item><c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// warnings-as-errors rule); the commented-out setters in the standard constructor are not repeated.</item>
/// <item>Nullable <see cref="DateTime"/> values are compared with the null-propagating <c>==</c> operator instead of
/// Java's <c>compareTo</c> (which would throw on null); <c>DB.TO_DATE(null)</c> is written as the SQL literal
/// <c>NULL</c> by <see cref="ToDateLiteral"/> (Java's formatter does the same).</item>
/// <item><c>rePosted()</c> is not called anywhere in the Java class either; it is kept for line-for-line fidelity and
/// its unported table IDs are taken from the generated <c>X_*</c> classes.</item>
/// </list>
/// </remarks>
public class MCostDetail : X_M_CostDetail
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCostDetail));

    /// <summary>
    /// Gets the summed <c>Amt + AmtLL</c> of the cost details of a document line for a cost dimension.
    /// </summary>
    /// <remarks>
    /// Java's <c>Query.sum</c> is not ported; <see cref="SumAggregate"/> executes the equivalent
    /// <c>SELECT SUM((Amt+AmtLL))</c> with the query's client filter. The <c>CostEngine.getIDColumnName</c> dispatch of
    /// the Java code is reproduced by <see cref="GetIDColumnName"/> (table-name based).
    /// </remarks>
    /// <param name="accountSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <param name="model">Document line.</param>
    /// <returns>The summed amount, or <see langword="null"/> when no row matches or the query fails.</returns>
    public static decimal? GetCostByModel(int accountSchemaId, int costTypeId, int costElementId, IDocumentLine model)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        whereClause.Append(GetIDColumnName(model)).Append("=? ");

        return SumAggregate(
            "(" + COLUMNNAME_Amt + "+" + COLUMNNAME_AmtLL + ")",
            whereClause.ToString(),
            [accountSchemaId, costTypeId, costElementId, model.GetID()],
            onlyClientId: true,
            model.GetCtx(),
            model.Get_TrxName());
    }

    /// <summary>
    /// Gets the quantity on hand of an attribute-set instance and cost dimension up to a sequence number.
    /// </summary>
    /// <remarks>Java's <c>Query.sum</c> is replaced by <see cref="SumAggregate"/>; no client filter is applied, as in
    /// Java.</remarks>
    /// <param name="context">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance.</param>
    /// <param name="seqNo">Highest sequence number to include.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The summed quantity, or <see langword="null"/> when no row matches or the query fails.</returns>
    public static decimal? GetQtyOnHandByASIAndSeqNo(IDictionary<string, object?> context, int productId,
        int costTypeId, int costElementId, int attributeSetInstanceId, int seqNo, string? trxName)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        parameters.Add(productId);
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        parameters.Add(costTypeId);
        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        parameters.Add(costElementId);
        whereClause.Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ");
        parameters.Add(attributeSetInstanceId);
        whereClause.Append(COLUMNNAME_SeqNo).Append("<=?");
        parameters.Add(seqNo);
        return SumAggregate(COLUMNNAME_Qty, whereClause.ToString(), parameters, onlyClientId: false, context, trxName);
    }

    /// <summary>
    /// Gets the cost details of a material transaction for a cost dimension, ordered by sequence number.
    /// </summary>
    /// <remarks>
    /// <c>MTransaction</c> is not ported; the generated <see cref="X_M_Transaction"/> is used instead.
    /// </remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="accountSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <returns>The matching cost details; empty when none match.</returns>
    public static List<MCostDetail> GetByTransaction(X_M_Transaction transaction, int accountSchemaId,
        int costTypeId, int costElementId)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_Transaction_ID).Append("=?");

        return new Query(transaction.GetCtx(), Table_Name, whereClause.ToString(), transaction.Get_TrxName())
            .SetParameters(accountSchemaId, costTypeId, costElementId, transaction.M_Transaction_ID)
            .SetOrderBy(COLUMNNAME_SeqNo)
            .List<MCostDetail>();
    }

    /// <summary>
    /// Gets whether the cost (amounts plus adjustments, in both currencies) is different from zero.
    /// </summary>
    /// <remarks>Java calls <c>signum()</c> on non-null <c>BigDecimal</c>s; the port's columns are nullable, so null
    /// amounts are treated as zero instead of throwing.</remarks>
    /// <param name="cost">Cost detail.</param>
    /// <returns><see langword="true"/> when the summed cost is not zero.</returns>
    public static bool ExistsCost(MCostDetail cost)
        => (cost.CostAmt ?? decimal.Zero)
           + (cost.CostAdjustment ?? decimal.Zero)
           + (cost.CostAmtLL ?? decimal.Zero)
           + (cost.CostAdjustmentLL ?? decimal.Zero) != decimal.Zero;

    /// <summary>
    /// Gets the total cost (amounts plus adjustments, in both currencies) rounded to the schema costing precision.
    /// </summary>
    /// <remarks><c>BigDecimal.setScale(precision, RoundingMode.HALF_UP)</c> becomes
    /// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>; null
    /// amounts are treated as zero.</remarks>
    /// <param name="costDetail">Cost detail.</param>
    /// <param name="acctSchema">Accounting schema (supplies the costing precision).</param>
    /// <returns>The rounded total cost.</returns>
    public static decimal? GetTotalCost(MCostDetail costDetail, MAcctSchema acctSchema)
    {
        var total = (costDetail.CostAmt ?? decimal.Zero)
                    + (costDetail.CostAdjustment ?? decimal.Zero)
                    + (costDetail.CostAmtLL ?? decimal.Zero)
                    + (costDetail.CostAdjustmentLL ?? decimal.Zero);
        return Math.Round(total, acctSchema.GetCostingPrecision(), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Gets the last cost detail of a material transaction and cost dimension at or before an accounting date,
    /// restricted to the given costing level.
    /// </summary>
    /// <remarks>
    /// Substitutions: <c>MTransaction</c> → <see cref="X_M_Transaction"/>; the two reads of
    /// <c>transaction.getDocumentLine()</c> (<c>DateAcct</c> and <c>C_DocType_ID</c>) go through
    /// <see cref="GetTransactionDocumentValues"/> because the document line classes are not ported. The
    /// <c>MMatchInv</c>/<c>MLandedCostAllocation</c> instance tests are table-name comparisons. The <c>Processing</c>
    /// parameter is the flag string <c>"N"</c> (Java passes the boolean <c>false</c>).
    /// </remarks>
    /// <param name="model">Document line that is being costed.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="dateAcct">Accounting date upper bound.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns>The last matching cost detail, or <see langword="null"/>.</returns>
    public static MCostDetail? GetLastTransaction(IDocumentLine model, X_M_Transaction transaction,
        int cAcctSchemaId, int mCostTypeId, int mCostElementId, DateTime? dateAcct, string? costingLevel)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder();
        var orderBy = new StringBuilder();
        if (IsTable(model, "C_LandedCostAllocation") || IsTable(model, "M_MatchInv"))
        {
            if (model.GetReversalLine_ID() != 0)
            {
                var document = GetTransactionDocumentValues(transaction, transaction.Get_TrxName());
                if (model.GetDateAcct() == document.DateAcct)
                {
                    whereClause.Append(COLUMNNAME_M_Transaction_ID).Append("=? AND ");
                    parameters.Add(transaction.M_Transaction_ID);
                }
                else
                {
                    whereClause.Append("DateAcct <= ").Append(ToDateLiteral(dateAcct)).Append(" AND ");
                }
            }
            else
            {
                var document = GetTransactionDocumentValues(transaction, transaction.Get_TrxName());
                var documentDateAcct = document.DateAcct;
                var dt = new MDocType(transaction.GetCtx(), document.C_DocType_ID, transaction.Get_TrxName());
                if (MPeriod.IsOpen(transaction.GetCtx(), documentDateAcct, dt.DocBaseType, transaction.AD_Org_ID))
                {
                    whereClause.Append(COLUMNNAME_M_Transaction_ID).Append("=? AND ");
                    parameters.Add(transaction.M_Transaction_ID);
                }
                else
                {
                    whereClause.Append("DateAcct <= ").Append(ToDateLiteral(documentDateAcct)).Append(" AND ");
                }

                if (IsTable(model, "M_MatchInv"))
                {
                    whereClause.Append(" (M_MatchInv_ID <>? OR M_MatchInv_ID is null) AND ");
                    parameters.Add(model.GetID());
                }
            }
        }
        else
        {
            whereClause.Append("DateAcct <= ").Append(ToDateLiteral(dateAcct)).Append(" AND ");
        }

        orderBy.Append(COLUMNNAME_SeqNo).Append(" DESC");

        whereClause.Append(COLUMNNAME_AD_Client_ID).Append("=? AND ");
        parameters.Add(transaction.AD_Client_ID);

        if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_AD_Org_ID).Append("=? AND ");
            parameters.Add(transaction.AD_Org_ID);
        }

        if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_M_Warehouse_ID).Append("=? AND ");
            parameters.Add(GetWarehouseID(transaction));
        }

        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        parameters.Add(cAcctSchemaId);
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        parameters.Add(transaction.M_Product_ID);

        if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ");
            parameters.Add(transaction.M_AttributeSetInstance_ID);
        }

        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        parameters.Add(mCostElementId);
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        parameters.Add(mCostTypeId);
        whereClause.Append(COLUMNNAME_Processing).Append(" = ? ");
        parameters.Add("N");

        return new Query(transaction.GetCtx(), Table_Name, whereClause.ToString(), transaction.Get_TrxName())
            .SetParameters([.. parameters])
            .SetOrderBy(orderBy.ToString())
            .First<MCostDetail>();
    }

    /// <summary>
    /// Gets the last cost detail of a material transaction and cost dimension, before the transaction's own id.
    /// </summary>
    /// <remarks><c>MTransaction</c> is not ported; the generated <see cref="X_M_Transaction"/> is used instead.
    /// </remarks>
    /// <param name="mtrx">Material transaction.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns>The last matching cost detail, or <see langword="null"/>.</returns>
    public static MCostDetail? GetLastTransaction(X_M_Transaction mtrx, int cAcctSchemaId, int mCostTypeId,
        int mCostElementId, string? costingLevel)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder(COLUMNNAME_AD_Client_ID + "=? AND ");
        parameters.Add(mtrx.AD_Client_ID);
        if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_AD_Org_ID).Append("=? AND ");
            parameters.Add(mtrx.AD_Org_ID);
        }

        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        parameters.Add(cAcctSchemaId);
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        parameters.Add(mtrx.M_Product_ID);
        if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ");
            parameters.Add(mtrx.M_AttributeSetInstance_ID);
        }

        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        parameters.Add(mCostElementId);
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        parameters.Add(mCostTypeId);
        whereClause.Append(COLUMNNAME_M_Transaction_ID).Append("<?  ");
        parameters.Add(mtrx.M_Transaction_ID);

        return new Query(mtrx.GetCtx(), Table_Name, whereClause.ToString(), mtrx.Get_TrxName())
            .SetParameters([.. parameters])
            .SetOrderBy(COLUMNNAME_SeqNo + " DESC")
            .First<MCostDetail>();
    }

    /// <summary>
    /// Detects whether a cost detail is a delayed (earlier) entry for the same cost dimension.
    /// </summary>
    /// <remarks><c>new MTransaction(...)</c> becomes <c>new X_M_Transaction(...)</c> because the class is not
    /// ported.</remarks>
    /// <param name="cd">Cost detail to test.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns><see langword="true"/> when the entry is earlier than the last transaction.</returns>
    public static bool IsEarlierTransaction(MCostDetail cd, int cAcctSchemaId, int mCostTypeId,
        int mCostElementId, string? costingLevel)
    {
        var trx = new X_M_Transaction(cd.GetCtx(), cd.M_Transaction_ID, cd.Get_TrxName());
        var lastCd = GetLastTransaction(trx, cAcctSchemaId, mCostTypeId, mCostElementId, costingLevel);
        if (lastCd is null)
        {
            return false;
        }

        return cd.SeqNo <= lastCd.SeqNo && cd.M_Transaction_ID != lastCd.M_Transaction_ID;
    }

    /// <summary>
    /// Gets the cost detail of a document line and material transaction for a cost dimension.
    /// </summary>
    /// <remarks>
    /// <c>MMatchPO</c>/<c>MMatchInv</c>/<c>MLandedCostAllocation</c> are not ported: their <c>instanceof</c> tests
    /// become table-name comparisons and the class-specific line ids are read generically through
    /// <see cref="GetModelColumn"/> (see the class remarks). <c>MTransaction</c> → <see cref="X_M_Transaction"/>.
    /// </remarks>
    /// <param name="model">Document line.</param>
    /// <param name="mtrx">Material transaction.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <returns>The matching cost detail, or <see langword="null"/>.</returns>
    public static MCostDetail? GetByTransaction(IDocumentLine model, X_M_Transaction mtrx, int cAcctSchemaId,
        int mCostTypeId, int mCostElementId)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder(COLUMNNAME_AD_Client_ID + "=? AND ");
        parameters.Add(mtrx.AD_Client_ID);
        whereClause.Append(COLUMNNAME_AD_Org_ID).Append("=? AND ");
        parameters.Add(mtrx.AD_Org_ID);
        whereClause.Append(COLUMNNAME_M_Warehouse_ID).Append("=? AND ");
        parameters.Add(GetWarehouseID(mtrx));
        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        parameters.Add(cAcctSchemaId);
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        parameters.Add(mtrx.M_Product_ID);
        if (mtrx.M_AttributeSetInstance_ID > 0)
        {
            whereClause.Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=?  AND ");
            parameters.Add(mtrx.M_AttributeSetInstance_ID);
        }

        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        parameters.Add(mCostElementId);
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        parameters.Add(mCostTypeId);
        whereClause.Append(COLUMNNAME_M_Transaction_ID).Append("=? ");
        parameters.Add(mtrx.M_Transaction_ID);

        if (IsTable(model, "M_MatchPO"))
        {
            whereClause.Append(" AND ").Append(COLUMNNAME_C_OrderLine_ID).Append("=? ");
            parameters.Add(GetModelColumn(model, "C_OrderLine_ID"));
        }
        else if (IsTable(model, "M_MatchInv"))
        {
            whereClause.Append(" AND ").Append(COLUMNNAME_C_InvoiceLine_ID).Append("=? AND ");
            parameters.Add(GetModelColumn(model, "C_InvoiceLine_ID"));
            whereClause.Append(COLUMNNAME_Qty).Append("=0 ");
        }
        else if (IsTable(model, "C_LandedCostAllocation"))
        {
            whereClause.Append(" AND ").Append(COLUMNNAME_C_LandedCostAllocation_ID).Append("=? ");
            parameters.Add(model.GetID());
        }
        else
        {
            whereClause.Append(" AND ").Append(model.Get_TableName()).Append("_ID=? AND ");
            parameters.Add(model.GetID());
            whereClause.Append(COLUMNNAME_Qty).Append("<>0 ");
        }

        return new Query(mtrx.GetCtx(), Table_Name, whereClause.ToString(), mtrx.Get_TrxName())
            .SetParameters([.. parameters])
            .SetOrderBy(COLUMNNAME_SeqNo + " DESC")
            .First<MCostDetail>();
    }

    /// <summary>
    /// Gets the cost details of a document line for a cost type, optionally excluding landed-cost entries.
    /// </summary>
    /// <remarks><c>DocLine</c> is not ported; <see cref="IDocumentLine"/> supplies exactly the members the Java code
    /// calls (<c>getTableName</c>, <c>getCtx</c>, <c>getTrxName</c>, <c>getAD_Client_ID</c>,
    /// <c>getM_Product_ID</c>, <c>get_ID</c>).</remarks>
    /// <param name="docLine">Document line.</param>
    /// <param name="accountSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="isExcludeLandedCost">Exclude landed-cost allocations when <see langword="true"/>.</param>
    /// <returns>The matching cost details; empty when none match.</returns>
    public static List<MCostDetail> GetByDocLine(IDocumentLine docLine, int accountSchemaId, int costTypeId,
        bool isExcludeLandedCost)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_AD_Client_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        if (isExcludeLandedCost)
        {
            whereClause.Append(COLUMNNAME_C_LandedCostAllocation_ID).Append(" IS NULL AND ");
        }

        whereClause.Append(docLine.Get_TableName()).Append("_ID=?");
        return new Query(docLine.GetCtx(), Table_Name, whereClause.ToString(), docLine.Get_TrxName())
            .SetParameters(
                docLine.AD_Client_ID,
                accountSchemaId,
                docLine.M_Product_ID,
                costTypeId,
                docLine.GetID())
            .List<MCostDetail>();
    }

    /// <summary>
    /// Gets the cost details that follow a cost detail in sequence order for the same cost dimension.
    /// </summary>
    /// <remarks>Java's <c>Processing = false</c> parameter is the flag string <c>"N"</c> in this port.</remarks>
    /// <param name="costDetail">Reference cost detail.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns>The later cost details, ordered by sequence number; empty when none match.</returns>
    public static List<MCostDetail> GetAfterDate(MCostDetail costDetail, string? costingLevel)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder(COLUMNNAME_C_AcctSchema_ID + "=? AND ");
        parameters.Add(costDetail.C_AcctSchema_ID);
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        parameters.Add(costDetail.M_Product_ID);

        if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_AD_Org_ID).Append("=? AND ");
            parameters.Add(costDetail.AD_Org_ID);
        }

        if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_M_Warehouse_ID).Append("=? AND ");
            parameters.Add(costDetail.M_Warehouse_ID);
        }

        if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            whereClause.Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ");
            parameters.Add(costDetail.M_AttributeSetInstance_ID);
        }

        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        parameters.Add(costDetail.M_CostType_ID);

        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ");
        parameters.Add(costDetail.M_CostElement_ID);

        whereClause.Append(COLUMNNAME_M_CostDetail_ID).Append("<>? AND ");
        parameters.Add(costDetail.M_CostDetail_ID);

        whereClause.Append(COLUMNNAME_M_Transaction_ID).Append("<>? AND ");
        parameters.Add(costDetail.M_Transaction_ID);

        whereClause.Append(COLUMNNAME_SeqNo).Append(">=? AND ");
        parameters.Add(costDetail.SeqNo);
        whereClause.Append(COLUMNNAME_Processing).Append("=? ");
        parameters.Add("N");

        return new Query(costDetail.GetCtx(), Table_Name, whereClause.ToString(), costDetail.Get_TrxName())
            .SetClient_ID()
            .SetParameters([.. parameters])
            .SetOrderBy(COLUMNNAME_SeqNo + " ASC")
            .List<MCostDetail>();
    }

    /// <summary>
    /// Gets a cost detail by an arbitrary where clause, filtered to the primary accounting schema.
    /// </summary>
    /// <remarks>
    /// Deprecated in Java. The <c>C_AcctSchema_ID</c> filter is only added when
    /// <c>MClientInfo.getMAcctSchema1()</c> returns a schema; that ported member currently returns
    /// <see langword="null"/> (its own documented gap), so in practice the filter is not applied. Java logs
    /// <c>SEVERE</c> and swallows <c>SQLException</c>; the port catches <see cref="Exception"/>.
    /// </remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="whereClause">Where clause (its parameters are the id and the attribute-set instance).</param>
    /// <param name="id">First parameter.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The cost detail, or <see langword="null"/>.</returns>
    public static MCostDetail? Get(IDictionary<string, object?> ctx, string? whereClause, int id,
        int mAttributeSetInstanceId, string? trxName)
    {
        var sql = "SELECT * FROM M_CostDetail WHERE " + whereClause;
        var clientInfo = MClientInfo.Get(ctx);
        var primary = clientInfo.GetMAcctSchema1();
        var cAcctSchemaId = primary is not null ? primary.C_AcctSchema_ID : 0;
        if (cAcctSchemaId > 0)
        {
            sql = sql + " AND C_AcctSchema_ID=?";
        }

        MCostDetail? retValue = null;
        try
        {
            var parameters = new List<object?> { id, mAttributeSetInstanceId };
            if (cAcctSchemaId > 0)
            {
                parameters.Add(cAcctSchemaId);
            }

            using var statement = DB.PrepareStatement(sql, parameters, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = new MCostDetail(ctx, reader, trxName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql + " - " + id, e);
        }

        return retValue;
    }

    /// <summary>
    /// Gets a cost detail by where clause, attribute-set instance and accounting schema.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="whereClause">Where clause (its first parameter is the id).</param>
    /// <param name="id">First where-clause parameter.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The cost detail, or <see langword="null"/>.</returns>
    public static MCostDetail? Get(IDictionary<string, object?> ctx, string? whereClause, int id,
        int mAttributeSetInstanceId, int cAcctSchemaId, string? trxName)
    {
        var localWhereClause = whereClause
                               + " AND M_AttributeSetInstance_ID=?"
                               + " AND C_AcctSchema_ID=?";
        return new Query(ctx, Table_Name, localWhereClause, trxName)
            .SetParameters(id, mAttributeSetInstanceId, cAcctSchemaId)
            .First<MCostDetail>();
    }

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <remarks>The commented-out setters of the Java constructor are omitted; the setter calls Java makes are
    /// reproduced with <c>Set_ValueNoCheck</c> for the getter-only columns and with the coercing
    /// <see cref="Amt"/>/<see cref="Qty"/> properties.</remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="mCostDetailId">Record id; 0 creates a new record with zero amounts.</param>
    /// <param name="trxName">Transaction.</param>
    public MCostDetail(IDictionary<string, object?> ctx, int mCostDetailId, string? trxName = null)
        : base(ctx, mCostDetailId, trxName)
    {
        if (mCostDetailId == 0)
        {
            Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, 0);
            Set_ValueNoCheck(COLUMNNAME_Processed, "N");
            Amt = decimal.Zero;
            Qty = decimal.Zero;
            IsSOTrx = "N";
            DeltaAmt = decimal.Zero;
            DeltaQty = decimal.Zero;
        }
    }

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row to load.</param>
    /// <param name="trxName">Transaction.</param>
    public MCostDetail(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// New constructor for a product / attribute-set instance / cost element and cost type.
    /// </summary>
    /// <remarks>The null-to-zero coercion of <c>setAmt</c>/<c>setQty</c> is provided by the hidden
    /// <see cref="Amt"/>/<see cref="Qty"/> properties; the getter-only columns are written with
    /// <c>Set_ValueNoCheck</c> as the Java generated setters do.</remarks>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="mCostElementId">Cost element (optional, e.g. freight).</param>
    /// <param name="amt">Amount.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="description">Optional description.</param>
    /// <param name="trxName">Transaction.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    public MCostDetail(MAcctSchema as_, int adOrgId, int mProductId, int mAttributeSetInstanceId,
        int mCostElementId, decimal? amt, decimal? qty, string? description, string? trxName, int mCostTypeId)
        : this(as_.GetCtx(), 0, trxName)
    {
        SetClientOrg(as_.AD_Client_ID, adOrgId);
        Set_ValueNoCheck(COLUMNNAME_C_AcctSchema_ID, as_.C_AcctSchema_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, mProductId);
        Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        Set_ValueNoCheck(COLUMNNAME_M_CostElement_ID, mCostElementId);
        M_CostType_ID = mCostTypeId;
        var ct = new MCostType(as_.GetCtx(), mCostTypeId, trxName);
        CostingMethod = ct.CostingMethod;
        Amt = amt;
        Qty = qty;
        Description = description;
    }

    /// <summary>
    /// New constructor for a material transaction and cost dimension.
    /// </summary>
    /// <remarks>
    /// <c>MTransaction</c> is not ported; the generated <see cref="X_M_Transaction"/> is used. Java's
    /// <c>transaction.getM_Warehouse_ID()</c> (locator → warehouse) is reproduced by <see cref="GetWarehouseID"/>.
    /// Java assigns <c>CumulatedQty</c> twice; the duplicate assignment is kept for line-for-line fidelity.
    /// </remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="acctSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <param name="amt">Amount.</param>
    /// <param name="amtLL">Amount in the second currency.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="trxName">Transaction.</param>
    public MCostDetail(X_M_Transaction transaction, int acctSchemaId, int costTypeId, int costElementId,
        decimal? amt, decimal? amtLL, decimal? qty, string? trxName)
        : this(transaction.GetCtx(), 0, trxName)
    {
        Set_ValueNoCheck(COLUMNNAME_AD_Client_ID, transaction.AD_Client_ID);
        Set_ValueNoCheck(COLUMNNAME_AD_Org_ID, transaction.AD_Org_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Warehouse_ID, GetWarehouseID(transaction));
        Set_ValueNoCheck(COLUMNNAME_C_AcctSchema_ID, acctSchemaId);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, transaction.M_Product_ID);
        M_CostType_ID = costTypeId;
        Set_ValueNoCheck(COLUMNNAME_M_CostElement_ID, costElementId);
        Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, transaction.M_AttributeSetInstance_ID);
        var ct = new MCostType(transaction.GetCtx(), costTypeId, transaction.Get_TrxName());
        CostingMethod = ct.CostingMethod;
        Amt = amt;
        AmtLL = amtLL;
        Qty = qty;
        CostAmt = decimal.Zero;
        CostAmtLL = decimal.Zero;
        CostAdjustment = decimal.Zero;
        CostAdjustmentLL = decimal.Zero;
        CumulatedQty = decimal.Zero;
        CumulatedAmt = decimal.Zero;
        CumulatedAmtLL = decimal.Zero;
        CurrentQty = decimal.Zero;
        CurrentCostPrice = decimal.Zero;
        CurrentCostPriceLL = decimal.Zero;
        CumulatedQty = decimal.Zero;
    }

    /// <summary>
    /// New constructor for a product / attribute-set instance / cost element.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="mCostElementId">Cost element (optional, e.g. freight).</param>
    /// <param name="amt">Amount.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="description">Optional description.</param>
    /// <param name="trxName">Transaction.</param>
    public MCostDetail(MAcctSchema as_, int adOrgId, int mProductId, int mAttributeSetInstanceId,
        int mCostElementId, decimal? amt, decimal? qty, string? description, string? trxName)
        : this(as_.GetCtx(), 0, trxName)
    {
        SetClientOrg(as_.AD_Client_ID, adOrgId);
        Set_ValueNoCheck(COLUMNNAME_C_AcctSchema_ID, as_.C_AcctSchema_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, mProductId);
        Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        Set_ValueNoCheck(COLUMNNAME_M_CostElement_ID, mCostElementId);
        Amt = amt;
        Qty = qty;
        Description = description;
    }

    /// <summary>
    /// Gets or sets the amount; a <see langword="null"/> value is stored as zero.
    /// </summary>
    /// <remarks>Port of the Java <c>setAmt</c> override, expressed as a hiding property.</remarks>
    public new decimal? Amt
    {
        get => base.Amt;
        set => base.Amt = value ?? decimal.Zero;
    }

    /// <summary>
    /// Gets or sets the quantity; a <see langword="null"/> value is stored as zero.
    /// </summary>
    /// <remarks>Port of the Java <c>setQty</c> override, expressed as a hiding property.</remarks>
    public new decimal? Qty
    {
        get => base.Qty;
        set => base.Qty = value ?? decimal.Zero;
    }

    /// <summary>
    /// Gets whether this cost detail belongs to an order line.
    /// </summary>
    /// <returns><see langword="true"/> when the order line id is not 0.</returns>
    public bool IsOrder() => C_OrderLine_ID != 0;

    /// <summary>
    /// Gets whether this cost detail belongs to an invoice line.
    /// </summary>
    /// <returns><see langword="true"/> when the invoice line id is not 0.</returns>
    public bool IsInvoice() => C_InvoiceLine_ID != 0;

    /// <summary>
    /// Gets whether this cost detail belongs to a sales-order shipment.
    /// </summary>
    /// <remarks>Java's <c>isSOTrx()</c> is the generated <c>IsSOTrx</c> "Y"/"N" flag in this port.</remarks>
    /// <returns><see langword="true"/> for a sales transaction with an in-out line.</returns>
    public bool IsShipment() => "Y".Equals(IsSOTrx, StringComparison.Ordinal) && M_InOutLine_ID != 0;

    /// <summary>
    /// Gets whether this is a delta record (previously processed).
    /// </summary>
    /// <remarks>Null amounts/quantities are treated as zero instead of throwing.</remarks>
    /// <returns><see langword="true"/> when the delta amount or quantity is not zero.</returns>
    public bool IsDelta()
        => !((DeltaAmt ?? decimal.Zero) == decimal.Zero && (DeltaQty ?? decimal.Zero) == decimal.Zero);

    /// <summary>
    /// After save: nothing to do (as in Java).
    /// </summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <param name="success">Whether the save succeeded.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    protected override bool AfterSave(bool newRecord, bool success) => true;

    /// <summary>
    /// Before delete: a processed cost detail cannot be deleted.
    /// </summary>
    /// <returns><see langword="true"/> when the record is not processed.</returns>
    protected override bool BeforeDelete() => !"Y".Equals(Processed, StringComparison.Ordinal);

    /// <summary>
    /// After delete: recalculates the material cost for the affected cost dimension.
    /// </summary>
    /// <remarks>
    /// <c>process</c> is a no-op returning <see langword="true"/> in Java, so the recalculation loop only keeps the
    /// Java control flow. The product may be <see langword="null"/> in this port (<c>MProduct.Get</c> returns a
    /// nullable), so its costing level is read through the null-conditional operator where Java would throw.
    /// </remarks>
    /// <param name="success">Whether the delete succeeded.</param>
    /// <returns>The result of the Java <c>process</c> calls, or the base result when the delete failed.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            // recalculate MCost
            bool ok;
            //	get costing level for product
            var as_ = new MAcctSchema(GetCtx(), C_AcctSchema_ID, null);
            var product = MProduct.Get(GetCtx(), M_Product_ID);
            var costingLevel = product?.GetCostingLevel(as_);
            //	Org Element
            var organizationId = AD_Org_ID;
            var warehouseId = M_Warehouse_ID;
            var attributeSetInstanceId = M_AttributeSetInstance_ID;
            if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
            {
                organizationId = 0;
                warehouseId = 0;
                attributeSetInstanceId = 0;
            }
            else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
            {
                warehouseId = 0;
                attributeSetInstanceId = 0;
            }
            else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
            {
                warehouseId = 0;
                organizationId = 0;
            }

            //	Create Material Cost elements
            if (M_CostElement_ID == 0)
            {
                ok = false;
                foreach (var costElement in MCostElement.GetCostElement(GetCtx(), Get_TrxName()))
                {
                    ok = Process(as_, product, costElement, organizationId, warehouseId, attributeSetInstanceId);
                    if (!ok)
                    {
                        break;
                    }
                }
            } //	Material Cost elements
            else
            {
                var ce = MCostElement.Get(GetCtx(), M_CostElement_ID);
                ok = Process(as_, product, ce, organizationId, warehouseId, attributeSetInstanceId);
            }

            return ok;
        }

        return base.AfterDelete(success);
    }

    /// <summary>
    /// Returns the string representation of this cost detail.
    /// </summary>
    /// <returns>The info string.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MCostDetail[");
        sb.Append(GetID());
        sb.Append(",SeqNo=").Append(SeqNo);
        sb.Append(",AD_Org_ID=").Append(AD_Org_ID);
        sb.Append(",C_AcctSchema_ID=").Append(C_AcctSchema_ID);
        sb.Append(",M_CostType_ID=").Append(M_CostType_ID);
        sb.Append(",M_CostElement_ID=").Append(M_CostElement_ID);
        sb.Append(",M_Transaction_ID=").Append(M_Transaction_ID);
        sb.Append(",DateAcct=").Append(DateAcct);
        if (C_OrderLine_ID != 0)
        {
            sb.Append(",C_OrderLine_ID=").Append(C_OrderLine_ID);
        }

        if (M_InOutLine_ID != 0)
        {
            sb.Append(",M_InOutLine_ID=").Append(M_InOutLine_ID);
        }

        if (C_InvoiceLine_ID != 0)
        {
            sb.Append(",C_InvoiceLine_ID=").Append(C_InvoiceLine_ID);
        }

        if (C_ProjectIssue_ID != 0)
        {
            sb.Append(",C_ProjectIssue_ID=").Append(C_ProjectIssue_ID);
        }

        if (M_MovementLine_ID != 0)
        {
            sb.Append(",M_MovementLine_ID=").Append(M_MovementLine_ID);
        }

        if (M_InventoryLine_ID != 0)
        {
            sb.Append(",M_InventoryLine_ID=").Append(M_InventoryLine_ID);
        }

        if (M_ProductionLine_ID != 0)
        {
            sb.Append(",M_ProductionLine_ID=").Append(M_ProductionLine_ID);
        }

        if (C_LandedCostAllocation_ID != 0)
        {
            sb.Append(",C_LandedCostAllocation_ID=").Append(C_LandedCostAllocation_ID);
        }

        sb.Append(",Cost =").Append(Amt);
        sb.Append(",Cost Amt=").Append(CostAmt);
        sb.Append(",Qty=").Append(Qty);
        sb.Append(",CumulatedQty =").Append(CumulatedQty);
        sb.Append(",Qty Onhand =").Append((Qty ?? decimal.Zero) + (CumulatedQty ?? decimal.Zero));
        sb.Append(",Current Qty =").Append(CurrentQty);
        sb.Append(",Cumulated Amt =").Append(CumulatedAmt);
        sb.Append(",Cumulated Amt LL =").Append(CumulatedAmtLL);
        sb.Append(",Current Price =").Append(CurrentCostPrice);
        sb.Append(",Current Proce TL =").Append(CurrentCostPriceLL);

        if (IsDelta())
        {
            sb.Append(",DeltaAmt=").Append(DeltaAmt)
                .Append(",DeltaQty=").Append(DeltaQty);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Recalculates the material cost of one cost element; a no-op returning <see langword="true"/> in Java.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="product">Product (may be <see langword="null"/> in this port).</param>
    /// <param name="costElement">Cost element.</param>
    /// <param name="orgId">Organization id of the costing dimension.</param>
    /// <param name="warehouseId">Warehouse id of the costing dimension.</param>
    /// <param name="attributeSetInstanceId">Attribute-set instance id of the costing dimension.</param>
    /// <returns>Always <see langword="true"/> (as in Java).</returns>
    private bool Process(MAcctSchema as_, MProduct? product, MCostElement costElement, int orgId,
        int warehouseId, int attributeSetInstanceId) => true;

    /// <summary>
    /// Sets the accounting date from the source document when it is missing or a refresh is forced.
    /// </summary>
    /// <remarks>
    /// Java passes a possibly null <c>sql</c> to <c>DB.getSQLValueTSEx</c> (which logs and returns null); the port
    /// skips the query in that case. The line-to-header joins are plain SQL, so no unported document class is needed.
    /// </remarks>
    /// <param name="force">Re-read the date even when one is already set.</param>
    private void SetDateAcct(bool force)
    {
        var dateAcct = DateAcct;
        if (dateAcct is not null && !force)
        {
            return;
        }

        //
        string? sql = null;
        var param1 = -1;
        if (C_InvoiceLine_ID > 0)
        {
            sql = "SELECT i.DateAcct FROM C_InvoiceLine il"
                  + " INNER JOIN C_Invoice i ON (i.C_Invoice_ID=il.C_Invoice_ID)"
                  + " WHERE il.C_InvoiceLine_ID=?";
            param1 = C_InvoiceLine_ID;
        }
        else if (M_InOutLine_ID > 0)
        {
            sql = "SELECT i.DateAcct FROM M_InOutLine il"
                  + " INNER JOIN M_InOut i ON (i.M_InOut_ID = il.M_InOut_ID)"
                  + " WHERE il.M_InOutLine_ID=?";
            param1 = M_InOutLine_ID;
        }
        else if (C_OrderLine_ID > 0)
        {
            sql = "SELECT i.DateAcct FROM C_OrderLine il"
                  + " INNER JOIN C_Order i ON (i.C_Order_ID = il.C_Order_ID)"
                  + " WHERE il.C_OrderLine_ID=?";
            param1 = C_OrderLine_ID;
        }
        else if (M_InventoryLine_ID > 0)
        {
            sql = "SELECT i.MovementDate FROM M_InventoryLine il"
                  + " INNER JOIN M_Inventory i ON (i.M_Inventory_ID = il.M_Inventory_ID)"
                  + " WHERE il.M_InventoryLine_ID=?";
            param1 = M_InventoryLine_ID;
        }
        else if (M_MovementLine_ID > 0)
        {
            sql = "SELECT i.MovementDate FROM M_MovementLine il"
                  + " INNER JOIN M_Movement i ON (i.M_Movement_ID = il.M_Movement_ID)"
                  + " WHERE il.M_MovementLine_ID=?";
            param1 = M_MovementLine_ID;
        }
        else if (C_LandedCostAllocation_ID > 0)
        {
            sql = "SELECT i.DateAcct FROM C_Invoice i"
                  + " INNER JOIN C_InvoiceLine il ON (i.C_Invoice_ID=il.C_Invoice_ID)"
                  + " INNER JOIN C_LandedCostAllocation la ON (il.C_InvoiceLine_ID=la.C_InvoiceLine_ID)"
                  + " WHERE la.C_LandedCostAllocation_ID=?";
            param1 = C_LandedCostAllocation_ID;
        }

        //
        if (sql is null)
        {
            return;
        }

        dateAcct = DB.GetSQLValueTS(Get_TrxName(), sql, [param1]);
        DateAcct = dateAcct;
    }

    /// <summary>
    /// Restores the posting state of the source document so that it can be posted again.
    /// </summary>
    /// <remarks>
    /// <c>MMatchInv</c>, <c>MInOut</c>, <c>MMatchPO</c>, <c>MInventory</c> and <c>MMovement</c> are not ported; their
    /// table ids come from the generated <c>X_*</c> classes. Java's
    /// <c>DB.executeUpdate(sql, id, trxName)</c> becomes <c>DB.ExecuteUpdate(sql, [id], trxName)</c>. This member is
    /// not called anywhere in the Java class, and is kept here for line-for-line fidelity.
    /// </remarks>
    private void RePosted()
    {
        if (C_InvoiceLine_ID > 0)
        {
            var id = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_MatchInv_ID FROM M_MatchInv WHERE C_InvoiceLine_ID=?", C_InvoiceLine_ID);
            if (id > 0)
            {
                DB.ExecuteUpdate(
                    "UPDATE M_MatchInv SET Posted='N', Processing='N', ProcessedOn=null WHERE M_MatchInv_ID=? AND Processed='Y'",
                    new object?[] { id }, Get_TrxName());
                MFactAcct.DeleteEx(X_M_MatchInv.Table_ID, id, Get_TrxName());
            }
        }
        else if (M_InOutLine_ID > 0)
        {
            var id = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_InOut_ID FROM M_InOutLine WHERE M_InOutLine_ID=? ", M_InOutLine_ID);
            if (id > 0)
            {
                DB.ExecuteUpdate(
                    "UPDATE M_InOut SET Posted='N', Processing='N', ProcessedOn=null WHERE M_InOut_ID=? AND Processed='Y'",
                    new object?[] { id }, Get_TrxName());
                MFactAcct.DeleteEx(X_M_InOut.Table_ID, id, Get_TrxName());
            }
        }
        else if (C_OrderLine_ID > 0)
        {
            var id = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_MatchPO_ID FROM M_MatchPO WHERE C_OrderLine_ID=?", C_OrderLine_ID);
            if (id > 0)
            {
                DB.ExecuteUpdate(
                    "UPDATE M_MatchPO SET Posted='N', Processing='N', ProcessedOn=null WHERE M_MatchPO_ID=? AND Processed='Y'",
                    new object?[] { id }, Get_TrxName());
                MFactAcct.DeleteEx(X_M_MatchPO.Table_ID, id, Get_TrxName());
            }
        }
        else if (M_InventoryLine_ID > 0)
        {
            var id = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_Inventory_ID FROM M_InventoryLine WHERE M_InventoryLine_ID=?", M_InventoryLine_ID);
            if (id > 0)
            {
                DB.ExecuteUpdate(
                    "UPDATE M_Inventory SET Posted='N', Processing='N', ProcessedOn=null WHERE M_Inventory_ID=? AND Processed='Y'",
                    new object?[] { id }, Get_TrxName());
                MFactAcct.DeleteEx(X_M_Inventory.Table_ID, id, Get_TrxName());
            }
        }
        else if (M_MovementLine_ID > 0)
        {
            var id = DB.GetSQLValue(Get_TrxName(),
                "SELECT M_Movement_ID FROM M_MovementLine WHERE M_MovementLine_ID=?", M_MovementLine_ID);
            if (id > 0)
            {
                DB.ExecuteUpdate(
                    "UPDATE M_Movement SET Posted='N', Processing='N', ProcessedOn=null WHERE M_Movement_ID=? AND Processed='Y'",
                    new object?[] { id }, Get_TrxName());
                MFactAcct.DeleteEx(X_M_Movement.Table_ID, id, Get_TrxName());
            }
        }
        else if (C_LandedCostAllocation_ID > 0)
        {
            // Is necessary the logic when exist a landen cost
        }
    }

    /// <summary>
    /// Before save: makes sure the accounting date is set from the source document.
    /// </summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        SetDateAcct(false);
        return true;
    }

    /// <summary>
    /// Gets the cost type of this cost detail.
    /// </summary>
    /// <remarks>
    /// Java's method is an <c>@Override</c> of the generated getter that only forwards to <c>super</c> (with a TODO
    /// asking for a cached method). The port has no generated counterpart to override, so the member is provided
    /// through the cached <see cref="MCostType.Get(IDictionary{string, object?}, int, string?)"/> accessor instead.
    /// </remarks>
    /// <returns>The cost type.</returns>
    public MCostType GetM_CostType() => MCostType.Get(GetCtx(), M_CostType_ID, Get_TrxName());

    /// <summary>
    /// Gets the warehouse of this cost detail, resolved through its material transaction and locator.
    /// </summary>
    /// <remarks>
    /// Java overrides the generated <c>getM_Warehouse_ID()</c> with this query; the port hides the getter-only
    /// generated property with the same name. The generated column is therefore not read through this member.
    /// </remarks>
    public new int M_Warehouse_ID
    {
        get
        {
            const string whereClause = "SELECT l.M_Warehouse_ID FROM M_CostDetail cd "
                                       + "INNER JOIN  M_Transaction t ON (cd.M_Transaction_ID=t.M_Transaction_ID) "
                                       + "INNER JOIN M_Locator l ON (t.M_Locator_ID=l.M_Locator_ID) WHERE cd.M_CostDetail_ID=? ";
            return DB.GetSQLValue(Get_TrxName(), whereClause, M_CostDetail_ID);
        }
    }

    /// <summary>
    /// Gets the summed cost (amounts plus adjustments, in both currencies) of the cost details of a landed-cost
    /// allocation.
    /// </summary>
    /// <remarks><c>MLandedCostAllocation</c> is not ported; the generated <see cref="X_C_LandedCostAllocation"/>
    /// supplies every column this method reads. Java's <c>Query.aggregate(.., AGGREGATE_SUM)</c> becomes
    /// <see cref="SumAggregate"/>.</remarks>
    /// <param name="landedCostAllocation">Landed-cost allocation.</param>
    /// <param name="acctSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <returns>The summed cost, or <see langword="null"/> when no row matches or the query fails.</returns>
    public static decimal? GetByDocLineLandedCost(X_C_LandedCostAllocation landedCostAllocation, int acctSchemaId,
        int costTypeId)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_AD_Client_ID).Append("=? AND ")
            .Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_Product_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_CostType_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_CostElement_ID).Append("=? AND ")
            .Append(COLUMNNAME_C_InvoiceLine_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_InOutLine_ID).Append("=? AND ")
            .Append(COLUMNNAME_C_LandedCostAllocation_ID).Append("=? ");
        return SumAggregate(
            COLUMNNAME_CostAmt + " + " + COLUMNNAME_CostAdjustment + " + " + COLUMNNAME_CostAmtLL + " + "
            + COLUMNNAME_CostAdjustmentLL,
            whereClause.ToString(),
            [
                landedCostAllocation.AD_Client_ID,
                acctSchemaId,
                landedCostAllocation.M_Product_ID,
                landedCostAllocation.M_AttributeSetInstance_ID,
                costTypeId,
                landedCostAllocation.M_CostElement_ID,
                landedCostAllocation.C_InvoiceLine_ID,
                landedCostAllocation.M_InOutLine_ID,
                landedCostAllocation.C_LandedCostAllocation_ID
            ],
            onlyClientId: false,
            landedCostAllocation.GetCtx(),
            landedCostAllocation.Get_TrxName());
    }

    /// <summary>
    /// Gets the summed cost adjustments (in both currencies) of the cost details of an invoice line and in-out line.
    /// </summary>
    /// <remarks><c>MInvoiceLine</c>/<c>MInOutLine</c> are not ported; the generated <see cref="X_C_InvoiceLine"/> and
    /// <see cref="X_M_InOutLine"/> supply every column this method reads. Java's
    /// <c>Query.aggregate(.., AGGREGATE_SUM)</c> becomes <see cref="SumAggregate"/>.</remarks>
    /// <param name="invoiceLine">Invoice line.</param>
    /// <param name="inOutLine">In-out line.</param>
    /// <param name="acctSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <returns>The summed adjustment, or <see langword="null"/> when no row matches or the query fails.</returns>
    public static decimal? GetByDocLineMatchInv(X_C_InvoiceLine invoiceLine, X_M_InOutLine inOutLine,
        int acctSchemaId, int costTypeId)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_AD_Client_ID).Append("=? AND ")
            .Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_Product_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_CostType_ID).Append("=? AND ")
            .Append(COLUMNNAME_C_InvoiceLine_ID).Append("=? AND ")
            .Append(COLUMNNAME_M_InOutLine_ID).Append("=?");

        return SumAggregate(
            COLUMNNAME_CostAdjustment + " + " + COLUMNNAME_CostAdjustmentLL,
            whereClause.ToString(),
            [
                invoiceLine.AD_Client_ID,
                acctSchemaId,
                invoiceLine.M_Product_ID,
                invoiceLine.M_AttributeSetInstance_ID,
                costTypeId,
                invoiceLine.C_InvoiceLine_ID,
                inOutLine.M_InOutLine_ID
            ],
            onlyClientId: false,
            invoiceLine.GetCtx(),
            invoiceLine.Get_TrxName());
    }

    /// <summary>
    /// Reproduces <c>CostEngine.getIDColumnName(IDocumentLine)</c>, which is not ported: the column is
    /// <c>&lt;table name&gt;_ID</c>, except for the match-PO/match-invoice document lines, whose cost details point at
    /// the order line / invoice line.
    /// </summary>
    /// <remarks><c>MMatchPO</c>/<c>MMatchInv</c> are not ported, so their <c>instanceof</c> tests become table-name
    /// comparisons.</remarks>
    /// <param name="model">Document line.</param>
    /// <returns>The id column name.</returns>
    private static string GetIDColumnName(IDocumentLine model)
    {
        var idColumnName = (model.Get_TableName() ?? "") + "_ID";
        if (IsTable(model, "M_MatchPO"))
        {
            idColumnName = COLUMNNAME_C_OrderLine_ID;
        }

        if (IsTable(model, "M_MatchInv"))
        {
            idColumnName = COLUMNNAME_C_InvoiceLine_ID;
        }

        return idColumnName;
    }

    /// <summary>
    /// Gets whether a document line belongs to a table.
    /// </summary>
    /// <remarks>Replacement for the Java <c>instanceof</c> tests against the unported document classes.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="tableName">Table name to compare.</param>
    /// <returns><see langword="true"/> when the table names match.</returns>
    private static bool IsTable(IDocumentLine model, string tableName)
        => string.Equals(model.Get_TableName(), tableName, StringComparison.Ordinal);

    /// <summary>
    /// Reads a column of a document line through the generic <see cref="PO"/> value accessors.
    /// </summary>
    /// <remarks>
    /// Replacement for the class-specific getters of the unported <c>MMatchPO</c>/<c>MMatchInv</c>; returns 0 when the
    /// document line is not a <see cref="PO"/> (Java would not compile in that case, so this branch is unreachable
    /// for the intended models).
    /// </remarks>
    /// <param name="model">Document line.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or 0 when the model is not a persistent object.</returns>
    private static int GetModelColumn(IDocumentLine model, string columnName)
        => model is PO po ? po.Get_ValueAsInt(po.GetColumnIndex(columnName)) : 0;

    /// <summary>
    /// Gets the warehouse of a material transaction through its locator.
    /// </summary>
    /// <remarks>Reproduces <c>MTransaction.getM_Warehouse_ID()</c>, which resolves
    /// <c>getM_Locator().getM_Warehouse_ID()</c>; <c>MTransaction</c> is not ported.</remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <returns>The warehouse id, or 0 when the locator cannot be loaded.</returns>
    private static int GetWarehouseID(X_M_Transaction transaction)
    {
        var locator = MLocator.Get(transaction.GetCtx(), transaction.M_Locator_ID);
        return locator is not null ? locator.M_Warehouse_ID : 0;
    }

    /// <summary>
    /// Reads the accounting date and document type of the document a material transaction belongs to.
    /// </summary>
    /// <remarks>
    /// Replacement for <c>MTransaction.getDocumentLine()</c>, which needs the unported document line classes. The
    /// document line is joined to its header for the in-out, inventory, movement, production and PP cost collector
    /// cases (with <c>DateAcct</c> for in-out/PP and <c>MovementDate</c> for the others, matching
    /// <c>MTransaction.getDateAcct()</c>); <c>C_ProjectIssue</c> has no document type column, so 0 is returned for it.
    /// Any other transaction returns <c>(null, 0)</c>. Failures are logged and treated as "no document", where Java
    /// would propagate a <c>SQLException</c>.
    /// </remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The document accounting date and document type id.</returns>
    private static (DateTime? DateAcct, int C_DocType_ID) GetTransactionDocumentValues(
        X_M_Transaction transaction, string? trxName)
    {
        string? sql = null;
        object?[]? parameters = null;
        if (transaction.M_InOutLine_ID > 0)
        {
            sql = "SELECT i.DateAcct, i.C_DocType_ID FROM M_InOutLine il"
                  + " INNER JOIN M_InOut i ON (i.M_InOut_ID=il.M_InOut_ID)"
                  + " WHERE il.M_InOutLine_ID=?";
            parameters = [transaction.M_InOutLine_ID];
        }
        else if (transaction.M_InventoryLine_ID > 0)
        {
            sql = "SELECT i.MovementDate, i.C_DocType_ID FROM M_InventoryLine il"
                  + " INNER JOIN M_Inventory i ON (i.M_Inventory_ID=il.M_Inventory_ID)"
                  + " WHERE il.M_InventoryLine_ID=?";
            parameters = [transaction.M_InventoryLine_ID];
        }
        else if (transaction.M_MovementLine_ID > 0)
        {
            sql = "SELECT i.MovementDate, i.C_DocType_ID FROM M_MovementLine il"
                  + " INNER JOIN M_Movement i ON (i.M_Movement_ID=il.M_Movement_ID)"
                  + " WHERE il.M_MovementLine_ID=?";
            parameters = [transaction.M_MovementLine_ID];
        }
        else if (transaction.M_ProductionLine_ID > 0)
        {
            sql = "SELECT i.MovementDate, i.C_DocType_ID FROM M_ProductionLine il"
                  + " INNER JOIN M_Production i ON (i.M_Production_ID=il.M_Production_ID)"
                  + " WHERE il.M_ProductionLine_ID=?";
            parameters = [transaction.M_ProductionLine_ID];
        }
        else if (transaction.C_ProjectIssue_ID > 0)
        {
            sql = "SELECT i.MovementDate FROM C_ProjectIssue i WHERE i.C_ProjectIssue_ID=?";
            parameters = [transaction.C_ProjectIssue_ID];
        }
        else if (transaction.PP_Cost_Collector_ID > 0)
        {
            sql = "SELECT i.DateAcct, i.C_DocType_ID FROM PP_Cost_Collector i WHERE i.PP_Cost_Collector_ID=?";
            parameters = [transaction.PP_Cost_Collector_ID];
        }

        if (sql is null)
        {
            return (null, 0);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, trxName);
            using var reader = statement.ExecuteReader();
            if (!reader.Read())
            {
                return (null, 0);
            }

            var dateAcct = reader.IsDBNull(0) ? (DateTime?)null : reader.GetDateTime(0);
            var cDocTypeId = reader.FieldCount > 1 && !reader.IsDBNull(1) ? reader.GetInt32(1) : 0;
            return (dateAcct, cDocTypeId);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
            return (null, 0);
        }
    }

    /// <summary>
    /// Formats a nullable date as an SQL literal.
    /// </summary>
    /// <remarks>Java's <c>DB.TO_DATE(null)</c> yields the literal <c>NULL</c>; the port's
    /// <c>DB.To_Date(DateTime)</c> takes a non-nullable value, so the null case is written here.</remarks>
    /// <param name="date">Date, possibly <see langword="null"/>.</param>
    /// <returns>The SQL literal.</returns>
    private static string ToDateLiteral(DateTime? date)
        => date is { } value ? DB.To_Date(value) : "NULL";

    /// <summary>
    /// Executes the aggregate that Java's <c>Query.sum</c>/<c>Query.aggregate(.., AGGREGATE_SUM)</c> builds.
    /// </summary>
    /// <remarks>
    /// The port's <see cref="Query"/> has no aggregate support, so the same
    /// <c>SELECT SUM(expression) FROM M_CostDetail WHERE (...) [AND AD_Client_ID IN (0, ?)]</c> is built here and
    /// executed through <c>DB.GetSQLValueBDEx</c>; failures are logged and yield <see langword="null"/>, as Java's
    /// query wrapper does.
    /// </remarks>
    /// <param name="aggregateExpression">Expression to sum.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="parameters">Where-clause parameters.</param>
    /// <param name="onlyClientId">Append the client filter of <c>Query.setClient_ID()</c> when
    /// <see langword="true"/>.</param>
    /// <param name="ctx">Context (supplies the client id of the filter).</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The aggregate, or <see langword="null"/> when the query fails.</returns>
    private static decimal? SumAggregate(string aggregateExpression, string whereClause,
        IReadOnlyList<object?> parameters, bool onlyClientId, IDictionary<string, object?> ctx, string? trxName)
    {
        var sql = new StringBuilder("SELECT SUM(").Append(aggregateExpression).Append(") FROM ").Append(Table_Name);
        if (!string.IsNullOrEmpty(whereClause))
        {
            sql.Append(" WHERE (").Append(whereClause).Append(')');
        }

        var values = new List<object?>(parameters);
        if (onlyClientId)
        {
            sql.Append(string.IsNullOrEmpty(whereClause) ? " WHERE " : " AND ").Append("AD_Client_ID IN (0, ?)");
            values.Add(Env.GetAD_Client_ID(ctx));
        }

        try
        {
            return DB.GetSQLValueBDEx(trxName, sql.ToString(), [.. values]);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql.ToString(), e);
            return null;
        }
    }
}
