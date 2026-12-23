using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// GL distribution: header whose dimension flags select the fact lines it applies to, plus the distribution lines
/// that carry the percentages/amounts to post.
/// Port of <c>org.compiere.model.MDistribution</c> (626 lines).
/// </summary>
/// <remarks>
/// Java-to-C# mapping used by this port:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>; <c>ResultSet rs</c> → <see cref="DbDataReader"/>; <c>Timestamp</c> →
/// <see cref="DateTime"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?. Java's generated numeric getters return <c>Env.ZERO</c> for a
/// NULL column, so the port writes <c>?? 0m</c> where the generated C# property is null.</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONEHUNDRED</c> are written as <c>0m</c>/<c>100m</c> (the ported
/// <see cref="Env"/> declares no arithmetic constants); <c>BigDecimal.divide(..., RoundingMode.HALF_UP)</c> is
/// <c>Math.Round(..., MidpointRounding.AwayFromZero)</c> (the CLR nearest to HALF_UP).</item>
/// <item><c>java.util.List</c> → <see cref="List{T}"/>; <c>Query.list()</c> → <c>Query.List&lt;T&gt;()</c>;
/// <c>CCache&lt;Integer, List&lt;MDistribution&gt;&gt;</c> → <see cref="CCache{K,V}"/> with an <see cref="int"/>
/// key; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</item>
/// <item>The generated base class is <see cref="X_GL_Distribution"/> (there is no <c>X_M_Distribution</c> in this
/// port). Its boolean dictionary columns are exposed as <see cref="string"/>? <c>"Y"</c>/<c>"N"</c> properties, so
/// Java's <c>isAnyAcct()</c>/<c>isValid()</c>/<c>isActive()</c> become <c>== "Y"</c> comparisons (Java stores the same
/// <c>"Y"</c>/<c>"N"</c> values in its value layer).</item>
/// <item><c>PO.set_ValueNoCheck</c> is never called on another instance; the generated property setters are used
/// throughout.</item>
/// </list>
/// <para>No Java member is omitted. The two absent classes mentioned by the task (<c>MDistributionRun</c>,
/// <c>MBPartner</c>) are not referenced by this class, so no generic dictionary read was needed.</para>
/// </remarks>
public class MDistribution : X_GL_Distribution
{
    /// <summary>The class logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDistribution));

    /// <summary>Distributions by account schema (Java's <c>distributionCache</c>).</summary>
    private static readonly CCache<int, List<MDistribution>> DistributionCache = new("GL_Distribution", 100);

    /// <summary>The lines.</summary>
    private List<MDistributionLine>? m_distributionLines;

    /// <summary>Whether the lines are percentage based (Java's <c>isPercentage</c>).</summary>
    private bool m_isPercentage;

    /// <summary>Whether the lines are amount based (Java's <c>isAmount</c>).</summary>
    private bool m_isAmount;

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="distributionId">GL_Distribution_ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MDistribution(IDictionary<string, object?> ctx, int distributionId, string? trxName = null)
        : base(ctx, distributionId, trxName)
    {
        if (distributionId == 0)
        {
            //	setC_AcctSchema_ID (0);
            //	setName (null);
            //
            AnyAcct = "Y";
            AnyActivity = "Y";
            AnyBPartner = "Y";
            AnyCampaign = "Y";
            AnyLocFrom = "Y";
            AnyLocTo = "Y";
            AnyOrg = "Y";
            AnyOrgTrx = "Y";
            AnyProduct = "Y";
            AnyProject = "Y";
            AnySalesRegion = "Y";
            AnyUser1 = "Y";
            AnyUser2 = "Y";
            //
            IsValid = "N";
            PercentTotal = 0m; //	Env.ZERO
        }
    }

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MDistribution(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Get Distribution for combination.
    /// </summary>
    /// <param name="account">Account (valid combination).</param>
    /// <param name="postingType">Only posting type.</param>
    /// <param name="docTypeId">Only document type.</param>
    /// <param name="accountDate">Account date.</param>
    /// <returns>Array of distributions.</returns>
    public static List<MDistribution>? Get(MAccount account, string? postingType, int docTypeId, DateTime accountDate)
    {
        return Get(account.GetCtx(), account.C_AcctSchema_ID, postingType,
            docTypeId, account.AD_Org_ID, account.Account_ID,
            account.M_Product_ID, account.C_BPartner_ID,
            account.C_Project_ID, account.C_Campaign_ID,
            account.C_Activity_ID, account.AD_OrgTrx_ID,
            account.C_SalesRegion_ID, account.C_LocTo_ID,
            account.C_LocFrom_ID, account.User1_ID, account.User2_ID,
            account.User3_ID, account.User4_ID, accountDate);
    }

    /// <summary>
    /// Get Distributions for combination.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="acctSchemaId">Schema.</param>
    /// <param name="postingType">Posting type.</param>
    /// <param name="docTypeId">Document type.</param>
    /// <param name="orgId">Organization.</param>
    /// <param name="accountId">Account.</param>
    /// <param name="productId">Product.</param>
    /// <param name="partnerId">Business partner.</param>
    /// <param name="projectId">Project.</param>
    /// <param name="campaignId">Campaign.</param>
    /// <param name="activityId">Activity.</param>
    /// <param name="orgTrxId">Transaction organization.</param>
    /// <param name="salesRegionId">Sales region.</param>
    /// <param name="locToId">Location to.</param>
    /// <param name="locFromId">Location from.</param>
    /// <param name="user1Id">User 1.</param>
    /// <param name="user2Id">User 2.</param>
    /// <param name="user3Id">User 3.</param>
    /// <param name="user4Id">User 4.</param>
    /// <param name="accountDate">Account date.</param>
    /// <returns>Array of distributions or <see langword="null"/>.</returns>
    public static List<MDistribution>? Get(IDictionary<string, object?> ctx, int acctSchemaId,
        string? postingType, int docTypeId, int orgId,
        int accountId, int productId, int partnerId,
        int projectId, int campaignId, int activityId,
        int orgTrxId, int salesRegionId, int locToId,
        int locFromId, int user1Id, int user2Id, int user3Id, int user4Id,
        DateTime accountDate)
    {
        var distributions = GetDistributions(ctx, acctSchemaId);
        if (distributions is null || distributions.Count == 0)
            return null;

        var distributionList = new List<MDistribution>();
        foreach (var distribution in distributions)
        {
            if (!distribution.IsValidFromTo(accountDate))
                continue;
            if (distribution.IsActive != "Y" || distribution.IsValid != "Y")
                continue;
            //	Mandatory Acct Schema
            if (distribution.C_AcctSchema_ID != acctSchemaId)
                continue;
            //	Only Posting Type / DocType
            if (distribution.PostingType is not null && distribution.PostingType != postingType)
                continue;
            if (distribution.C_DocType_ID != 0 && distribution.C_DocType_ID != docTypeId)
                continue;
            //	Optional Elements - "non-Any"
            if (distribution.AnyOrg != "Y" && distribution.Org_ID != orgId)
                continue;
            if (distribution.AnyAcct != "Y" && distribution.Account_ID != accountId)
                continue;
            if (distribution.AnyProduct != "Y" && distribution.M_Product_ID != productId)
                continue;
            if (distribution.AnyBPartner != "Y" && distribution.C_BPartner_ID != partnerId)
                continue;
            if (distribution.AnyProject != "Y" && distribution.C_Project_ID != projectId)
                continue;
            if (distribution.AnyCampaign != "Y" && distribution.C_Campaign_ID != campaignId)
                continue;
            if (distribution.AnyActivity != "Y" && distribution.C_Activity_ID != activityId)
                continue;
            if (distribution.AnyOrgTrx != "Y" && distribution.AD_OrgTrx_ID != orgTrxId)
                continue;
            if (distribution.AnySalesRegion != "Y" && distribution.C_SalesRegion_ID != salesRegionId)
                continue;
            if (distribution.AnyLocTo != "Y" && distribution.C_LocTo_ID != locToId)
                continue;
            if (distribution.AnyLocFrom != "Y" && distribution.C_LocFrom_ID != locFromId)
                continue;
            if (distribution.AnyUser1 != "Y" && distribution.User1_ID != user1Id)
                continue;
            if (distribution.AnyUser2 != "Y" && distribution.User2_ID != user2Id)
                continue;
            if (distribution.AnyUser3 != "Y" && distribution.User3_ID != user3Id)
                continue;
            if (distribution.AnyUser4 != "Y" && distribution.User4_ID != user4Id)
                continue;
            //
            distributionList.Add(distribution);
        }	//	for all distributions with acct
        return distributionList;
    }

    /// <summary>
    /// Get Lines and calculate total.
    /// </summary>
    /// <param name="reload">Reload data.</param>
    /// <returns>Array of lines.</returns>
    public List<MDistributionLine> GetLines(bool reload)
    {
        if (m_distributionLines is not null && !reload)
        {
            var lines = m_distributionLines;
            foreach (var distributionLine in lines)
            {
                distributionLine.Set_TrxName(Get_TrxName());
            }

            return lines;
        }

        var percentTotal = 0m; //	Env.ZERO
        //	red1 Query
        const string whereClause = I_GL_DistributionLine.COLUMNNAME_GL_Distribution_ID + "=?";
        var distributionLines = new Query(GetCtx(), I_GL_DistributionLine.Table_Name, whereClause, Get_TrxName())
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(GL_Distribution_ID)
            .SetOrderBy("Line")
            .List<MDistributionLine>();
        m_distributionLines = distributionLines;
        //	red1 Query - end
        var hasNullRemainder = false;

        var amountCreditTotal = 0m; //	BigDecimal.ZERO
        var amountDebitTotal = 0m; //	BigDecimal.ZERO
        foreach (var distributionLine in distributionLines)
        {
            if (distributionLine.IsActive == "Y")
            {
                //	Java's generated getters return Env.ZERO for a NULL column.
                var amountCredit = distributionLine.AmtAcctCr ?? 0m;
                var amountDebit = distributionLine.AmtAcctDr ?? 0m;

                if (amountCredit != 0m)
                {
                    amountCreditTotal += amountCredit;
                    m_isAmount = true;
                }
                else if (amountDebit != 0m)
                {
                    amountDebitTotal += amountDebit;
                    m_isAmount = true;
                }
                else
                {
                    percentTotal += distributionLine.Percent ?? 0m;
                    hasNullRemainder = (distributionLine.Percent ?? 0m) == 0m;

                    m_isPercentage = true;
                }

                distributionLine.SetParent(this);
            }
        }

        //	Update Ratio when saved and difference
        if (hasNullRemainder && m_isPercentage)
            percentTotal = 100m; //	Env.ONEHUNDRED
        if (GetID() != 0 && (percentTotal != (PercentTotal ?? 0m) || m_isAmount))
        {
            PercentTotal = percentTotal;
            SaveEx();
        }

        return distributionLines;
    }

    /// <summary>
    /// Validate Distribution.
    /// </summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    public string? Validate()
    {
        string? retValue = null;
        var distributionLines = GetLines(true);
        if (distributionLines.Count == 0)
            retValue = "@NoLines@";
        else if (m_isPercentage && (PercentTotal ?? 0m) != 100m) //	Env.ONEHUNDRED
            retValue = "@PercentTotal@ <> 100";
        else if (m_isAmount && GetBalance() != 0m)
        {
            retValue = "Debit amount is not equal to credit amount";
        }

        var startDate = ValidFrom;
        var endDate = ValidTo;
        if (startDate is not null && endDate is not null && startDate > endDate)
        {
            retValue = "Invalid Time range";
        }

        var distributions = GetSameDistributions(GetCtx(), C_AcctSchema_ID,
            PostingType, C_DocType_ID, AD_Org_ID,
            Account_ID, M_Product_ID, C_BPartner_ID,
            C_Project_ID, C_Campaign_ID, C_Activity_ID,
            AD_OrgTrx_ID, C_SalesRegion_ID, C_LocTo_ID,
            C_LocFrom_ID, User1_ID, User2_ID, User3_ID, User4_ID);


        if (distributions is not null && distributions.Count > 0)
        {
            for (var i = 0; i < distributions.Count; i++)
            {
                if (distributions[i].GL_Distribution_ID != GetID())
                {

                    var curStartDate = distributions[i].ValidFrom;
                    var curEndDate = distributions[i].ValidTo;

                    if (startDate is not null && endDate is not null && curStartDate is not null && curEndDate is not null
                        && startDate <= curEndDate && curStartDate <= endDate)
                    {
                        retValue = "Current date range Overlapping with GL Distribution :" + distributions[i].Name;
                        break;
                    }
                }
            }
        }

        IsValid = retValue is null ? "Y" : "N";
        return retValue;
    }

    /// <summary>
    /// The debit/credit balance of the lines.
    /// </summary>
    /// <returns>Total debit minus total credit.</returns>
    public decimal GetBalance()
    {
        var totalDebit = GetLines(true).Sum(distributionLine => distributionLine.AmtAcctDr ?? 0m);
        var totalCredit = GetLines(true).Sum(distributionLine => distributionLine.AmtAcctCr ?? 0m);
        return totalDebit - totalCredit;
    }

    /// <summary>
    /// Get distributions with the same dimensions (used for overlap validation).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="acctSchemaId">Schema.</param>
    /// <param name="postingType">Posting type.</param>
    /// <param name="docTypeId">Document type.</param>
    /// <param name="orgId">Organization.</param>
    /// <param name="accountId">Account.</param>
    /// <param name="productId">Product.</param>
    /// <param name="partnerId">Business partner.</param>
    /// <param name="projectId">Project.</param>
    /// <param name="campaignId">Campaign.</param>
    /// <param name="activityId">Activity.</param>
    /// <param name="orgTrxId">Transaction organization.</param>
    /// <param name="salesRegionId">Sales region.</param>
    /// <param name="locToId">Location to.</param>
    /// <param name="locFromId">Location from.</param>
    /// <param name="user1Id">User 1.</param>
    /// <param name="user2Id">User 2.</param>
    /// <param name="user3Id">User 3.</param>
    /// <param name="user4Id">User 4.</param>
    /// <returns>Array of distributions or <see langword="null"/>.</returns>
    public static List<MDistribution>? GetSameDistributions(IDictionary<string, object?> ctx, int acctSchemaId,
        string? postingType, int docTypeId, int orgId,
        int accountId, int productId, int partnerId,
        int projectId, int campaignId, int activityId,
        int orgTrxId, int salesRegionId, int locToId,
        int locFromId, int user1Id, int user2Id, int user3Id, int user4Id)
    {
        var distributions = GetDistributions(ctx, acctSchemaId);
        if (distributions is null || distributions.Count == 0)
            return null;
        //
        var list = new List<MDistribution>();
        foreach (var distribution in distributions)
        {
            if (distribution.IsActive != "Y" || distribution.IsValid != "Y")
                continue;
            if (distribution.PostingType is not null
                && distribution.PostingType != postingType)
                continue;
            if (distribution.C_DocType_ID != 0
                && distribution.C_DocType_ID != docTypeId)
                continue;
            if (distribution.AnyOrg != "Y"
                && distribution.Org_ID != orgId)
                continue;
            if (distribution.AnyAcct != "Y"
                && distribution.Account_ID != accountId)
                continue;
            if (distribution.AnyProduct != "Y"
                && distribution.M_Product_ID != productId)
                continue;
            if (distribution.AnyBPartner != "Y"
                && distribution.C_BPartner_ID != partnerId)
                continue;
            if (distribution.AnyProject != "Y"
                && distribution.C_Project_ID != projectId)
                continue;
            if (distribution.AnyCampaign != "Y"
                && distribution.C_Campaign_ID != campaignId)
                continue;
            if (distribution.AnyActivity != "Y"
                && distribution.C_Activity_ID != activityId)
                continue;
            if (distribution.AnyOrgTrx != "Y"
                && distribution.AD_OrgTrx_ID != orgTrxId)
                continue;
            if (distribution.AnySalesRegion != "Y"
                && distribution.C_SalesRegion_ID != salesRegionId)
                continue;
            if (distribution.AnyLocTo != "Y"
                && distribution.C_LocTo_ID != locToId)
                continue;
            if (distribution.AnyLocFrom != "Y"
                && distribution.C_LocFrom_ID != locFromId)
                continue;
            if (distribution.AnyUser1 != "Y"
                && distribution.User1_ID != user1Id)
                continue;
            if (distribution.AnyUser2 != "Y"
                && distribution.User2_ID != user2Id)
                continue;
            if (distribution.AnyUser3 != "Y"
                && distribution.User3_ID != user3Id)
                continue;
            if (distribution.AnyUser4 != "Y"
                && distribution.User4_ID != user4Id)
                continue;
            //	(NB: Java repeats the User3/User4 tests here; kept for line-for-line parity.)
            if (distribution.AnyUser3 != "Y"
                && distribution.User3_ID != user3Id)
                continue;
            if (distribution.AnyUser4 != "Y"
                && distribution.User4_ID != user4Id)
                continue;

            list.Add(distribution);
        }	//	for all distributions with acct
        return list;
    }

    /// <summary>
    /// Get Distributions for accounting schema.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="acctSchemaId">Schema.</param>
    /// <returns>Array of distributions.</returns>
    /// <remarks>
    /// Java quirk reproduced verbatim: the fresh list is put into the cache, but the method returns the local
    /// <c>retValue</c>, which is still <see langword="null"/> at that point. Java's <c>return retValue;</c> therefore
    /// never returns the loaded list, and <c>Get(...)</c> consequently returns <see langword="null"/> on a cold cache. The port keeps that behaviour (a strict port does
    /// not silently change semantics); changing the last line to <c>return list;</c> would fix it.
    /// </remarks>
    public static List<MDistribution>? GetDistributions(IDictionary<string, object?> ctx, int acctSchemaId)
    {
        var key = acctSchemaId;
        var retValue = DistributionCache.Get(key);
        if (retValue is not null)
            return retValue;
        const string whereClause = "C_AcctSchema_ID=?";

        var list = new Query(ctx, I_GL_Distribution.Table_Name,
                whereClause, null)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(acctSchemaId)
            .List<MDistribution>();
        DistributionCache.Put(key, list);
        return retValue;
    }

    /// <summary>
    /// Distribute Amount to Lines.
    /// </summary>
    /// <param name="account">Account.</param>
    /// <param name="amount">Amount.</param>
    /// <param name="quantity">Quantity.</param>
    /// <param name="currencyId">Currency.</param>
    /// <param name="sign">Sign of the source document amount (Java's <c>signum()</c>).</param>
    /// <remarks>
    /// The Java <c>BigDecimal</c> parameters are dereferenced (a null would raise a <c>NullReferenceException</c>
    /// there); the port writes <c>?? 0m</c> for them, matching the null-to-<c>Env.ZERO</c> convention of the generated
    /// numeric getters.
    /// </remarks>
    public void Distribute(MAccount account, decimal? amount, decimal? quantity, int currencyId, int sign)
    {
        Log.Info("distribute - Amt=" + amount + " - Qty=" + quantity + " - " + account);
        var distributionLines = GetLines(false);
        var precision = MCurrency.GetStdPrecision(GetCtx(), currencyId);
        //	First Round
        var total = 0m; //	BigDecimal.ZERO
        var totalQty = 0m; //	BigDecimal.ZERO
        var indexBiggest = -1;
        var indexZeroPercent = -1;
        //	Java declares a local boolean here that shadows its field of the same name.
        var isPercentage = false;
        for (var i = 0; i < distributionLines.Count; i++)
        {
            var distributionLine = distributionLines[i];
            if (distributionLine.IsActive != "Y")
                continue;

            distributionLine.SetAccount(account);

            //	Calculate Amount
            var amtAcctDr = distributionLine.AmtAcctDr ?? 0m;
            var amtAcctCr = distributionLine.AmtAcctCr ?? 0m;
            if (amtAcctDr != 0m)
            {
                if (sign < 0)
                    distributionLine.SetAmt(amtAcctDr);
                else
                    distributionLine.SetAmt(-amtAcctDr);
            }
            else if (amtAcctCr != 0m)
            {
                if (sign > 0)
                    distributionLine.SetAmt(amtAcctCr);
                else
                    distributionLine.SetAmt(-amtAcctCr);
            }
            else
            {
                if ((distributionLine.Percent ?? 0m) != 0m)
                {
                    //	Calculate Amount
                    distributionLine.CalculateAmt(amount, precision);
                    //	Calculate Quantity
                    distributionLine.CalculateQty(quantity);
                    total += distributionLine.GetAmt() ?? 0m;
                    totalQty += distributionLine.GetQty() ?? 0m;
                    //	Remainder
                    if ((distributionLine.Percent ?? 0m) == 0m)
                        indexZeroPercent = i;
                    if (indexZeroPercent == -1)
                    {
                        if (indexBiggest == -1)
                            indexBiggest = i;
                        else if ((distributionLine.GetAmt() ?? 0m) > (distributionLines[indexBiggest].GetAmt() ?? 0m))
                            indexBiggest = i;
                    }

                    isPercentage = true;
                }
            }
        }

        if (isPercentage)
        {
            //	Adjust Remainder
            var difference = (amount ?? 0m) - total;
            if (difference != 0m)
            {
                if (indexZeroPercent != -1)
                {
                    distributionLines[indexZeroPercent].SetAmt(difference);
                }
                else if (indexBiggest != -1)
                {
                    distributionLines[indexBiggest]
                        .SetAmt((distributionLines[indexBiggest].GetAmt() ?? 0m) + difference);
                }
                else
                {
                    Log.Warning("distribute - Remaining Difference=" + difference);
                }
            }

            //	Adjust Remainder
            var differenceQty = (quantity ?? 0m) - totalQty;
            if (differenceQty != 0m)
            {
                if (indexZeroPercent != -1)
                {
                    distributionLines[indexZeroPercent].SetQty(differenceQty);
                }
                else if (indexBiggest != -1)
                {
                    distributionLines[indexBiggest]
                        .SetQty((distributionLines[indexBiggest].GetQty() ?? 0m) + differenceQty);
                }
                else
                {
                    Log.Warning("distribute - Remaining Qty Difference=" + differenceQty);
                }
            }
        }
        else
        {
            //	Java: stream().filter(...).forEach(...)
            foreach (var distributionLine in distributionLines)
            {
                if (distributionLine.OverwritePostingType == "Y"
                    && distributionLine.PostingType != PostingType)
                {
                    if (distributionLine.InvertAccountSign != "Y")
                    {
                        distributionLine.SetAmt(amount);
                        distributionLine.SetQty(quantity);
                    }
                    else
                    {
                        distributionLine.SetAmt(amount is { } amtValue ? decimal.Negate(amtValue) : (decimal?)null);
                        distributionLine.SetQty(quantity is { } qtyValue ? decimal.Negate(qtyValue) : (decimal?)null);
                    }
                }
            }
        }

        if (CLogMgt.IsLevelFinest())
        {
            foreach (var distributionLine in distributionLines)
            {
                if (distributionLine.IsActive == "Y")
                {
                    Log.Fine("distribute = Amt=" + distributionLine.GetAmt()
                             + " - " + distributionLine.GetAccount());
                }
            }
        }
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>true</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Reset not selected Any
        if (AnyAcct == "Y" && Account_ID != 0)
            Account_ID = 0;
        if (AnyActivity == "Y" && C_Activity_ID != 0)
            C_Activity_ID = 0;
        if (AnyBPartner == "Y" && C_BPartner_ID != 0)
            C_BPartner_ID = 0;
        if (AnyCampaign == "Y" && C_Campaign_ID != 0)
            C_Campaign_ID = 0;
        if (AnyLocFrom == "Y" && C_LocFrom_ID != 0)
            C_LocFrom_ID = 0;
        if (AnyLocTo == "Y" && C_LocTo_ID != 0)
            C_LocTo_ID = 0;
        if (AnyOrg == "Y" && Org_ID != 0)
            Org_ID = 0;
        if (AnyOrgTrx == "Y" && AD_OrgTrx_ID != 0)
            AD_OrgTrx_ID = 0;
        if (AnyProduct == "Y" && M_Product_ID != 0)
            M_Product_ID = 0;
        if (AnyProject == "Y" && C_Project_ID != 0)
            C_Project_ID = 0;
        if (AnySalesRegion == "Y" && C_SalesRegion_ID != 0)
            C_SalesRegion_ID = 0;
        if (AnyUser1 == "Y" && User1_ID != 0)
            User1_ID = 0;
        if (AnyUser2 == "Y" && User2_ID != 0)
            User2_ID = 0;
        if (AnyUser3 == "Y" && User3_ID != 0)
            User3_ID = 0;
        if (AnyUser4 == "Y" && User4_ID != 0)
            User4_ID = 0;
        return true;
    }

    /// <summary>
    /// Copy the lines of another distribution into this one.
    /// </summary>
    /// <param name="fromDistribution">Source distribution.</param>
    /// <returns>Number of lines copied.</returns>
    /// <remarks>
    /// Java calls <c>PO.copyValues(from, to, getAD_Client_ID(), getAD_Org_ID())</c>; that protected overload is not
    /// part of the ported <see cref="PO"/>, so the public <c>PO.CopyValues(from, to)</c> (force = true) is followed by
    /// the same client/organization assignment. <c>setGL_Distribution_ID</c> is written with
    /// <c>Set_ValueOfColumn</c> because the generated <see cref="X_GL_DistributionLine"/> exposes that column
    /// read-only (it is a non-updateable parent column; the target record is new, so Java's <c>set_Value</c> accepts it).
    /// </remarks>
    public int CopyLinesFrom(MDistribution fromDistribution)
    {
        var fromLines = fromDistribution.GetLines(true);
        var count = 0;
        foreach (var distributionLine in fromLines)
        {
            var toLine = new MDistributionLine(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(distributionLine, toLine);
            toLine.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            toLine.Set_ValueOfColumn(X_GL_DistributionLine.COLUMNNAME_GL_Distribution_ID, GL_Distribution_ID);
            if (toLine.Save())
                count++;
        }

        if (fromLines.Count != count)
        {
            Log.Log(LogLevel.Severe, "Line difference - From=" + fromLines.Count + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>
    /// Whether <paramref name="date"/> lies inside the ValidFrom/ValidTo range.
    /// </summary>
    /// <param name="date">Date to test.</param>
    /// <returns>true when inside the range.</returns>
    public bool IsValidFromTo(DateTime date)
    {
        var validFrom = ValidFrom;
        var validTo = ValidTo;

        if (validFrom is not null && date < validFrom)
            return false;
        if (validTo is not null && date > validTo)
            return false;
        return true;
    }
}
