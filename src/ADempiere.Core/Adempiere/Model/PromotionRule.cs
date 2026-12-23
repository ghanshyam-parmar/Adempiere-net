using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Applies the promotions of an order: finds the matching <c>M_Promotion</c> records, distributes the ordered
/// quantities over the promotion lines and adds the resulting discount and gift order lines.
/// Port of <c>org.adempiere.model.PromotionRule</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>.
/// <c>LinkedHashMap</c>/<c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/> (insertion order is not part of the
/// <see cref="Dictionary{TKey,TValue}"/> contract; the Java ordering is only relied upon by the explicit sorts, which are
/// reproduced).</item>
/// <item><c>BigDecimal</c> → <see langword="decimal"/>. Java's null <c>BigDecimal</c> results are mapped with
/// <c>?? 0m</c>; <c>BigDecimal.signum()</c> becomes a comparison with <c>0m</c>, <c>compareTo</c> becomes
/// <c>CompareTo</c> and the chained <c>add</c>/<c>subtract</c>/<c>multiply</c>/<c>divide</c> calls become operators.
/// <c>BigDecimal.scale()</c> is <see cref="DecimalScale"/> and <c>setScale(n, RoundingMode.HALF_UP)</c> is
/// <see cref="Math.Round(decimal,int,MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>;
/// <c>divide(divisor, RoundingMode.UP)</c> is <see cref="RoundUp"/> with the dividend's scale, as in
/// <c>MDistributionLine</c>/<c>MProduction</c>.</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONEHUNDRED</c> are written as <c>0m</c>/<c>100m</c> (the ported <see cref="Env"/> has no
/// such constants, the same substitution as elsewhere in the port).</item>
/// <item>The <c>DISTRIBUTIONSORTING_*</c>, <c>DISTRIBUTIONTYPE_*</c> and <c>REWARDTYPE_*</c> constants are declared by the
/// generated Java <c>X_M_PromotionDistribution</c>/<c>X_M_PromotionReward</c> interfaces, which do not emit the
/// <c>AD_Reference</c> constants in this port: the ones used here are redeclared below with the same reference values
/// (<c>"D"</c>, <c>"X"</c>, <c>"I"</c>, <c>"A"</c>, <c>"F"</c>, <c>"P"</c>).</item>
/// <item>The Java reference getters <c>getM_PromotionLine()</c>, <c>getM_Promotion()</c> and
/// <c>getM_PromotionDistribution()</c> (which load the referenced record through the generated <c>getX()</c> helpers) are
/// replaced with explicit <c>new MXxx(ctx, FK, trxName)</c> loads, because the generated C# classes only expose the
/// foreign-key column.</item>
/// <item><c>order.setGrandTotal(value)</c>: the generated <c>X_C_Order.GrandTotal</c> property is read-only in this port
/// and <c>Set_ValueNoCheck</c> is protected, so the value is written with the public
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> (which bypasses the updateable check, exactly like Java's
/// <c>set_ValueNoCheck</c> inside <c>setGrandTotal</c>).</item>
/// <item><c>Order.getC_BPartner().getC_BP_Group_ID()</c> → a fresh <see cref="MBPartner"/> load from
/// <c>C_BPartner_ID</c> (no cached partner getter is exposed by the ported <see cref="MOrder"/>).</item>
/// <item><c>Query.list()</c> → <see cref="Query.List{T}"/>; <c>Query.first()</c>/<c>Query.firstOnly()</c> →
/// <see cref="Query.First{T}"/> (the ported query has no <c>firstOnly</c>, uniqueness is not enforced — as elsewhere);
/// <c>Query.firstId()</c> → the first id of <see cref="Query.GetIDsAsList"/>, or <c>-1</c> when nothing matches (the Java
/// contract of <c>firstId</c>).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>
/// with positional parameters and <see cref="System.Data.Common.DbDataReader"/>; <c>DB.getSQLValueBD</c> →
/// <see cref="DB.GetSQLValueBDEx"/>, <c>DB.getSQLValue</c> → <see cref="DB.GetSQLValue"/>, <c>DB.close(rs, stmt)</c> is
/// replaced by <c>using</c>.</item>
/// <item><c>MOrderLine.save()/saveEx()/delete()/deleteEx()</c> → <see cref="PO.Save()"/>/<see cref="PO.SaveEx()"/>/
/// <see cref="PO.Delete(bool)"/>/<see cref="PO.DeleteEx(bool,string?)"/>; <c>MOrderLine.copyValues</c> is the inherited
/// static <see cref="PO.CopyValues(PO,PO)"/>.</item>
/// <item>Java's checked <c>throws Exception</c> declarations have no C# counterpart and are omitted. The uncaught
/// <c>InterruptedException</c>-style wrapping is not reproduced.</item>
/// <item>The Java code dereferences the possibly-null <c>ol</c> parameter in <c>addDiscountLine</c>/<c>addGiftLine</c>
/// (<c>ol.getC_Order_ID()</c>, <c>ol.getC_UOM_ID()</c>) and therefore throws <c>NullPointerException</c> for the
/// all-distribution reward path; the null-forgiving operator reproduces that failure instead of silently changing the
/// behaviour.</item>
/// </list>
/// </remarks>
public class PromotionRule
{
    private const string DISTRIBUTIONSORTING_Descending = "D";
    private const string DISTRIBUTIONTYPE_Min = "I";
    private const string DISTRIBUTIONTYPE_Max = "X";
    private const string REWARDTYPE_Percentage = "P";
    private const string REWARDTYPE_FlatDiscount = "F";
    private const string REWARDTYPE_AbsoluteAmount = "A";

    /// <summary>Applies all promotions of the given order.</summary>
    public static void applyPromotions(MOrder order)
    {
        //key = C_OrderLine, value = Qty to distribution
        var orderLineQty = new Dictionary<int, decimal>();
        var orderLineIndex = new Dictionary<int, MOrderLine>();
        var lines = order.getLines();
        var hasDeleteLine = false;
        foreach (var ol in lines)
        {
            if (ol.M_Product_ID > 0)
            {
                if ((ol.QtyOrdered ?? 0m) > 0m)
                {
                    orderLineQty[ol.C_OrderLine_ID] = ol.QtyOrdered ?? 0m;
                    orderLineIndex[ol.C_OrderLine_ID] = ol;
                }
            }
            else if (ol.C_Charge_ID > 0)
            {
                var id = ol.Get_Value("M_Promotion_ID");
                if (id is not null && Convert.ToInt32(id, CultureInfo.InvariantCulture) > 0)
                {
                    ol.Delete(false);
                    hasDeleteLine = true;
                }
            }
        }
        if (orderLineQty.Count == 0)
        {
            return;
        }

        //refresh order
        if (hasDeleteLine)
        {
            order.getLines(true, null);
            order.getTaxes(true);
            order.Set_ValueOfColumn("GrandTotal",
                DB.GetSQLValueBDEx(order.Get_TrxName(), "SELECT GrandTotal From C_Order WHERE C_Order_ID = ?", order.C_Order_ID) ?? 0m);
        }

        var promotions = findM_Promotion_ID(order);

        if (promotions.Count == 0)
        {
            return;
        }

        var orderAmount = order.GrandTotal ?? 0m;

        //key = M_PromotionDistribution_ID, value = C_OrderLine_ID and Qty
        var distributions = new Dictionary<int, DistributionSet>();

        //<M_PromotionDistribution_ID, DistributionSorting>
        var sortingType = new Dictionary<int, string?>();
        IComparer<int> olComparator = new OrderLineComparator(orderLineIndex);
        //distribute order lines
        foreach (var entry in promotions)
        {
            var query = new Query(Env.GetCtx(), MTable.Get(order.GetCtx(), I_M_PromotionDistribution.Table_ID)!,
                "M_PromotionDistribution.M_Promotion_ID = ? AND M_PromotionDistribution.IsActive = 'Y'", order.Get_TrxName());
            query.SetParameters(entry.Key);
            query.SetOrderBy("SeqNo");
            var list = query.List<MPromotionDistribution>();

            var rewardQuery = new Query(Env.GetCtx(), MTable.Get(order.GetCtx(), I_M_PromotionReward.Table_ID)!,
                "M_PromotionReward.M_Promotion_ID = ? AND M_PromotionReward.IsActive = 'Y'", order.Get_TrxName());
            rewardQuery.SetParameters(entry.Key);
            rewardQuery.SetOrderBy("SeqNo");
            var rewardList = rewardQuery.List<MPromotionReward>();

            var promotionLines = new List<MPromotionLine>();
            foreach (var M_PromotionLine_ID in entry.Value)
            {
                var promotionLine = new MPromotionLine(order.GetCtx(), M_PromotionLine_ID, order.Get_TrxName());
                promotionLines.Add(promotionLine);
            }
            while (true)
            {
                var hasDistributionSet = false;
                var promotionLineSet = new HashSet<int>();
                var mandatoryLineSet = new HashSet<int>();
                var mandatoryLineNotFound = false;
                var validPromotionLineIDs = new List<int>();
                foreach (var promotionLine in promotionLines)
                {
                    if (promotionLine.M_PromotionGroup_ID == 0 && promotionLine.MinimumAmt is { } minimumAmt && minimumAmt >= 0m)
                    {
                        if (orderAmount >= minimumAmt)
                        {
                            orderAmount -= minimumAmt;
                            validPromotionLineIDs.Add(promotionLine.M_PromotionLine_ID);
                        }
                        else if (promotionLine.IsMandatoryPL == "Y")
                        {
                            mandatoryLineNotFound = true;
                            break;
                        }
                    }
                }
                if (mandatoryLineNotFound)
                {
                    break;
                }
                foreach (var pd in list)
                {
                    if (entry.Value.Contains(pd.M_PromotionLine_ID))
                    {
                        //sort available orderline base on distribution sorting type
                        var orderLineIdList = new List<int>(orderLineQty.Keys);
                        if (pd.DistributionSorting is not null)
                        {
                            var cmp = olComparator;
                            if (pd.DistributionSorting == DISTRIBUTIONSORTING_Descending)
                            {
                                var ascending = olComparator;
                                cmp = Comparer<int>.Create((ol1, ol2) => ascending.Compare(ol2, ol1));
                            }
                            orderLineIdList.Sort(cmp);
                        }
                        distributions.TryGetValue(pd.M_PromotionDistribution_ID, out var prevSet);
                        var distributionSet = calculateDistributionQty(pd, prevSet, validPromotionLineIDs, orderLineQty, orderLineIdList, order.Get_TrxName());
                        if (distributionSet is not null && distributionSet.setQty > 0m)
                        {
                            hasDistributionSet = true;
                            promotionLineSet.Add(pd.M_PromotionLine_ID);
                        }
                        else
                        {
                            if (new MPromotionLine(order.GetCtx(), pd.M_PromotionLine_ID, order.Get_TrxName()).IsMandatoryPL == "Y")
                            {
                                mandatoryLineSet.Add(pd.M_PromotionLine_ID);
                            }
                        }
                        distributions[pd.M_PromotionDistribution_ID] = distributionSet!;
                        sortingType[pd.M_PromotionDistribution_ID] = pd.DistributionSorting;
                    }
                }
                if (!hasDistributionSet)
                {
                    break;
                }

                if (mandatoryLineSet is not null)
                {
                    mandatoryLineNotFound = false;
                    foreach (var id in mandatoryLineSet)
                    {
                        if (!promotionLineSet.Contains(id))
                        {
                            mandatoryLineNotFound = true;
                            break;
                        }
                    }
                    if (mandatoryLineNotFound)
                    {
                        break;
                    }
                }

                foreach (var pr in rewardList)
                {
                    if (pr.IsForAllDistribution == "Y")
                    {
                        var all = distributions.Values;
                        var totalPrice = 0m;
                        foreach (var distributionSet in all)
                        {
                            foreach (var olMap in distributionSet.orderLines)
                            {
                                var qty = olMap.Value;
                                var C_OrderLine_ID = olMap.Key;
                                foreach (var ol in lines)
                                {
                                    if (ol.C_OrderLine_ID == C_OrderLine_ID)
                                    {
                                        totalPrice += (ol.PriceActual ?? 0m) * qty;
                                        break;
                                    }
                                }
                                distributionSet.orderLines[olMap.Key] = 0m;
                            }
                        }
                        var discount = 0m;
                        if (pr.RewardType == REWARDTYPE_AbsoluteAmount)
                        {
                            if ((pr.Amount ?? 0m) < totalPrice)
                            {
                                discount = totalPrice - (pr.Amount ?? 0m);
                            }
                        }
                        else if (pr.RewardType == REWARDTYPE_FlatDiscount)
                        {
                            discount = pr.Amount ?? 0m;
                        }
                        else if (pr.RewardType == REWARDTYPE_Percentage)
                        {
                            discount = (pr.Amount ?? 0m) / 100m * totalPrice;
                        }
                        if (discount > 0m)
                        {
                            addDiscountLine(order, null, discount, 1m, pr.C_Charge_ID,
                                new MPromotion(order.GetCtx(), pr.M_Promotion_ID, order.Get_TrxName()));
                        }
                    }
                    else
                    {
                        var M_PromotionDistribution_ID = pr.M_PromotionDistribution_ID;
                        if (!distributions.ContainsKey(M_PromotionDistribution_ID))
                        {
                            continue;
                        }
                        var targetDistributionID = M_PromotionDistribution_ID;
                        if (pr.IsSameDistribution != "Y")
                        {
                            targetDistributionID = pr.M_TargetDistribution_ID;
                            if (!distributions.ContainsKey(targetDistributionID))
                            {
                                continue;
                            }
                        }
                        var distributionSet = distributions[targetDistributionID];

                        //sort by reward distribution sorting
                        if (pr.DistributionSorting is not null)
                        {
                            IComparer<int> cmp = new OrderLineComparator(orderLineIndex);
                            if (pr.DistributionSorting == DISTRIBUTIONSORTING_Descending)
                            {
                                var ascending = cmp;
                                cmp = Comparer<int>.Create((ol1, ol2) => ascending.Compare(ol2, ol1));
                            }
                            var keySet = distributionSet.orderLines.Keys;
                            var keyList = new List<int>(keySet);
                            keyList.Sort(cmp);
                            var sortedMap = new Dictionary<int, decimal>();
                            foreach (var id in keyList)
                            {
                                sortedMap[id] = distributionSet.orderLines[id];
                            }
                            distributionSet.orderLines = sortedMap;
                        }


                        var setBalance = distributionSet.setQty;
                        var toApply = pr.Qty ?? 0m;
                        if (toApply == 0m)
                        {
                            toApply = -1m;
                        }

                        var totalPrice = 0m;

                        foreach (var olMap in distributionSet.orderLines)
                        {
                            var qty = olMap.Value;
                            var C_OrderLine_ID = olMap.Key;
                            if (qty <= 0m)
                            {
                                continue;
                            }
                            if (qty >= setBalance)
                            {
                                qty = setBalance;
                                setBalance = 0m;
                            }
                            else
                            {
                                setBalance -= qty;
                            }
                            if (toApply > 0m)
                            {
                                if (toApply <= qty)
                                {
                                    qty = toApply;
                                    toApply = 0m;
                                }
                                else
                                {
                                    toApply -= qty;
                                }
                                var newQty = olMap.Value;
                                newQty -= qty;
                                distributionSet.orderLines[olMap.Key] = newQty;
                            }
                            foreach (var ol in lines)
                            {
                                if (ol.C_OrderLine_ID == C_OrderLine_ID)
                                {
                                    if (pr.RewardType == REWARDTYPE_Percentage)
                                    {
                                        var priceActual = ol.PriceActual ?? 0m;
                                        var discount = priceActual * ((pr.Amount ?? 0m) / 100m);
                                        addDiscountLine(order, ol, discount, qty, pr.C_Charge_ID,
                                            new MPromotion(order.GetCtx(), pr.M_Promotion_ID, order.Get_TrxName()));
                                    }
                                    else if (pr.RewardType == REWARDTYPE_FlatDiscount)
                                    {
                                        addDiscountLine(order, ol, pr.Amount ?? 0m, 1m, pr.C_Charge_ID,
                                            new MPromotion(order.GetCtx(), pr.M_Promotion_ID, order.Get_TrxName()));
                                    }
                                    else if (pr.RewardType == REWARDTYPE_AbsoluteAmount)
                                    {
                                        var priceActual = ol.PriceActual ?? 0m;
                                        totalPrice += priceActual * qty;
                                    }
                                    else
                                    {  // : Gift line
                                        var qtyreward = new MPromotionDistribution(order.GetCtx(), pr.M_PromotionDistribution_ID, order.Get_TrxName()).Qty ?? 0m;
                                        var qtymodulo = RoundUp((ol.QtyOrdered ?? 0m) / qtyreward, DecimalScale(ol.QtyOrdered ?? 0m));
                                        addGiftLine(order, ol, pr.Amount ?? 0m, (pr.Qty ?? 0m) * qtymodulo, pr.C_Charge_ID,
                                            new MPromotion(order.GetCtx(), pr.M_Promotion_ID, order.Get_TrxName()));
                                    }
                                }
                            }

                            if (toApply == 0m)
                            {
                                break;
                            }
                            if (setBalance == 0m)
                            {
                                break;
                            }
                        }
                        if (pr.RewardType == REWARDTYPE_AbsoluteAmount)
                        {
                            if ((pr.Amount ?? 0m) < totalPrice)
                            {
                                addDiscountLine(order, null, totalPrice - (pr.Amount ?? 0m), 1m, pr.C_Charge_ID,
                                    new MPromotion(order.GetCtx(), pr.M_Promotion_ID, order.Get_TrxName()));
                            }
                        }
                    }
                }
            }
        }
    }

    private static void addDiscountLine(MOrder order, MOrderLine? ol, decimal discount,
            decimal qty, int C_Charge_ID, MPromotion promotion)
    {
        if (DecimalScale(discount) > 2)
        {
            discount = Math.Round(discount, 2, MidpointRounding.AwayFromZero);
        }
        var description = promotion.Name ?? "";
        if (ol is not null)
        {
            description += (", " + ol.getName());
        }

        //Look for same order line. If found, just update qty
        var nol = new Query(Env.GetCtx(), MTable.Get(order.GetCtx(), MOrderLine.Table_ID)!,
              "C_OrderLine.C_Order_ID=? AND C_Charge_ID=? AND M_Promotion_ID=? AND priceactual=? AND Description='" +
              description + "'" + " AND C_OrderLine.IsActive='Y'", order.Get_TrxName())
            .SetParameters(ol!.C_Order_ID, C_Charge_ID, promotion.M_Promotion_ID, -discount)
            .First<MOrderLine>();

        if (nol is not null)
        {   // just add one to he Order line
            nol.setQty((nol.QtyEntered ?? 0m) + qty);
            nol.SaveEx();
            return;
        }

        // SHW: new order line
        nol = new MOrderLine(order.GetCtx(), 0, order.Get_TrxName());
        nol.setC_Order_ID(order.C_Order_ID);
        nol.setOrder(order);
        nol.setC_Charge_ID(C_Charge_ID);
        nol.setQty(qty);
        nol.setPriceActual(-discount);
        nol.setC_UOM_ID(ol!.C_UOM_ID);  // SHW
        if (ol is not null && ol.Line.ToString(CultureInfo.InvariantCulture).EndsWith("0", StringComparison.Ordinal))
        {
            for (var i = 0; i < 9; i++)
            {
                var line = ol.Line + i + 1;
                var r = DB.GetSQLValue(order.Get_TrxName(), "SELECT C_OrderLine_ID FROM C_OrderLine WHERE C_Order_ID = ? AND Line = ?", order.C_Order_ID, line);
                if (r <= 0)
                {
                    nol.Line = line;
                    break;
                }
            }
        }
        nol.Description = description;
        nol.Set_ValueOfColumn("M_Promotion_ID", promotion.M_Promotion_ID);
        if (promotion.C_Campaign_ID > 0)
        {
            nol.C_Campaign_ID = promotion.C_Campaign_ID;
        }
        if (!nol.Save())
        {
            throw new AdempiereException("Failed to add discount line to order");
        }
    }

    /// <summary>
    /// Finds the promotion ids of the order.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <returns>Map<M_Promotion_ID, List<M_PromotionLine_ID>>.</returns>
    private static Dictionary<int, List<int>> findM_Promotion_ID(MOrder order)
    {
        var select = "SELECT M_Promotion.M_Promotion_ID From M_Promotion Inner Join M_PromotionPreCondition "
            + " ON (M_Promotion.M_Promotion_ID = M_PromotionPreCondition.M_Promotion_ID)";

        var bpFilter = "M_PromotionPreCondition.C_BPartner_ID = ? OR M_PromotionPreCondition.C_BP_Group_ID = ? OR (M_PromotionPreCondition.C_BPartner_ID IS NULL AND M_PromotionPreCondition.C_BP_Group_ID IS NULL)";
        var priceListFilter = "M_PromotionPreCondition.M_PriceList_ID IS NULL OR M_PromotionPreCondition.M_PriceList_ID = ?";
        var warehouseFilter = "M_PromotionPreCondition.M_Warehouse_ID IS NULL OR M_PromotionPreCondition.M_Warehouse_ID = ?";
        var dateFilter = "M_PromotionPreCondition.StartDate <= ? AND (M_PromotionPreCondition.EndDate >= ? OR M_PromotionPreCondition.EndDate IS NULL)";

        //optional promotion code filter
        var promotionCode = order.Get_Value("PromotionCode") as string;

        var sql = new StringBuilder();
        sql.Append(select)
            .Append(" WHERE")
            .Append(" (" + bpFilter + ")")
            .Append(" AND (").Append(priceListFilter).Append(")")
            .Append(" AND (").Append(warehouseFilter).Append(")")
            .Append(" AND (").Append(dateFilter).Append(")");
        if (promotionCode is not null && promotionCode.Trim().Length > 0)
        {
            sql.Append(" AND (M_PromotionPreCondition.PromotionCode = ?)");
        }
        else
        {
            sql.Append(" AND (M_PromotionPreCondition.PromotionCode IS NULL)");
        }

        //optional activity filter
        var C_Activity_ID = order.C_Activity_ID;
        if (C_Activity_ID > 0)
        {
            sql.Append(" AND (M_PromotionPreCondition.C_Activity_ID = ? OR M_PromotionPreCondition.C_Activity_ID IS NULL)");
        }
        else
        {
            sql.Append(" AND (M_PromotionPreCondition.C_Activity_ID IS NULL)");
        }

        sql.Append(" AND (M_Promotion.AD_Client_ID in (0, ?))")
            .Append(" AND (M_Promotion.AD_Org_ID in (0, ?))")
            .Append(" AND (M_Promotion.IsActive = 'Y')")
            .Append(" AND (M_PromotionPreCondition.IsActive = 'Y')")
            .Append(" ORDER BY M_Promotion.PromotionPriority Desc ");

        //Key = M_Promotion_ID, value = List<M_PromotionLine_ID>
        var promotions = new Dictionary<int, List<int>>();
        var parameters = new List<object?>
        {
            order.C_BPartner_ID,
            new MBPartner(order.GetCtx(), order.C_BPartner_ID, order.Get_TrxName()).C_BP_Group_ID,
            order.M_PriceList_ID,
            order.M_Warehouse_ID,
            order.DateOrdered,
            order.DateOrdered,
        };
        if (promotionCode is not null && promotionCode.Trim().Length > 0)
        {
            parameters.Add(promotionCode);
        }
        if (C_Activity_ID > 0)
        {
            parameters.Add(C_Activity_ID);
        }
        parameters.Add(order.GetAD_Client_ID());
        parameters.Add(order.GetAD_Org_ID());

        using var stmt = DB.PrepareStatement(sql.ToString(), parameters, order.Get_TrxName());
        using var rs = stmt.ExecuteReader();
        while (rs.Read())
        {
            var M_Promotion_ID = rs.GetInt32(0);
            var promotionLineIDs = findPromotionLine(M_Promotion_ID, order);
            if (promotionLineIDs.Count > 0)
            {
                promotions[M_Promotion_ID] = promotionLineIDs;
            }
        }

        return promotions;
    }

    /// <summary>
    /// Calculates the quantity to distribute for a promotion distribution.
    /// </summary>
    private static DistributionSet calculateDistributionQty(MPromotionDistribution distribution,
            DistributionSet? prevSet, List<int> validPromotionLineIDs, Dictionary<int, decimal> orderLineQty, List<int> orderLineIdList, string? trxName)
    {
        var sql = "SELECT C_OrderLine.C_OrderLine_ID FROM M_PromotionLine"
            + " INNER JOIN M_PromotionGroup ON (M_PromotionLine.M_PromotionGroup_ID = M_PromotionGroup.M_PromotionGroup_ID AND M_PromotionGroup.IsActive = 'Y')"
            + " INNER JOIN M_PromotionGroupLine ON (M_PromotionGroup.M_PromotionGroup_ID = M_PromotionGroupLine.M_PromotionGroup_ID AND M_PromotionGroupLine.IsActive = 'Y')"
            + " INNER JOIN C_OrderLine ON (M_PromotionGroupLine.M_Product_ID = C_OrderLine.M_Product_ID)"
            + " WHERE M_PromotionLine.M_PromotionLine_ID = ? AND C_OrderLine.C_OrderLine_ID = ?"
            + " AND M_PromotionLine.IsActive = 'Y'";

        var distributionSet = new DistributionSet();
        var eligibleOrderLineIDs = new List<int>();
        if (new MPromotionLine(distribution.GetCtx(), distribution.M_PromotionLine_ID, trxName).M_PromotionGroup_ID == 0)
        {
            if (validPromotionLineIDs.Contains(distribution.M_PromotionLine_ID))
            {
                eligibleOrderLineIDs.AddRange(orderLineIdList);
            }
        }
        else
        {
            foreach (var C_OrderLine_ID in orderLineIdList)
            {
                var availableQty = orderLineQty[C_OrderLine_ID];
                if (availableQty <= 0m)
                {
                    continue;
                }
                using var stmt = DB.PrepareStatement(sql, new object?[] { distribution.M_PromotionLine_ID, C_OrderLine_ID }, trxName);
                using var rs = stmt.ExecuteReader();
                if (rs.Read())
                {
                    eligibleOrderLineIDs.Add(C_OrderLine_ID);
                }
            }
        }

        if (eligibleOrderLineIDs.Count == 0)
        {
            distributionSet.setQty = 0m;
            return distributionSet;
        }

        var compareQty = distribution.Qty ?? 0m;

        var setQty = 0m;
        var totalOrderLineQty = 0m;
        foreach (var C_OrderLine_ID in eligibleOrderLineIDs)
        {
            var availableQty = orderLineQty[C_OrderLine_ID];
            if (availableQty <= 0m)
            {
                continue;
            }
            totalOrderLineQty += availableQty;
        }
        var compare = totalOrderLineQty.CompareTo(compareQty);
        var match = false;
        if (compare <= 0 && "<=" == distribution.Operation)
        {
            match = true;
        }
        else if (compare >= 0 && ">=" == distribution.Operation)
        {
            match = true;
        }
        if (match)
        {
            if (DISTRIBUTIONTYPE_Max == distribution.DistributionType)
            {
                setQty = compare > 0 ? totalOrderLineQty : (distribution.Qty ?? 0m);
            }
            else if (DISTRIBUTIONTYPE_Min == distribution.DistributionType)
            {
                setQty = compare < 0 ? totalOrderLineQty : (distribution.Qty ?? 0m);
            }
            else
            {
                setQty = compare > 0 ? totalOrderLineQty - (distribution.Qty ?? 0m)
                        : (distribution.Qty ?? 0m) - totalOrderLineQty;
            }
            distributionSet.setQty = setQty;
            while (setQty > 0m)
            {
                if (prevSet is not null)
                {
                    var recycleQty = 0m;
                    foreach (var entry in prevSet.orderLines)
                    {
                        if (entry.Value > 0m)
                        {
                            setQty -= entry.Value;
                            distributionSet.orderLines[entry.Key] = entry.Value;
                            recycleQty += entry.Value;
                        }
                    }
                    if (recycleQty > 0m)
                    {
                        foreach (var C_OrderLine_ID in eligibleOrderLineIDs)
                        {
                            var availableQty = orderLineQty[C_OrderLine_ID];
                            if (availableQty <= 0m)
                            {
                                continue;
                            }
                            if (availableQty < recycleQty)
                            {
                                recycleQty -= availableQty;
                                orderLineQty[C_OrderLine_ID] = 0m;
                            }
                            else
                            {
                                availableQty -= recycleQty;
                                orderLineQty[C_OrderLine_ID] = availableQty;
                                recycleQty = 0m;
                            }
                            if (recycleQty <= 0m)
                            {
                                break;
                            }
                        }
                    }
                    if (setQty == 0m)
                    {
                        break;
                    }
                }
                foreach (var C_OrderLine_ID in eligibleOrderLineIDs)
                {
                    var availableQty = orderLineQty[C_OrderLine_ID];
                    if (availableQty <= 0m)
                    {
                        continue;
                    }
                    if (availableQty < setQty)
                    {
                        setQty -= availableQty;
                        distributionSet.orderLines[C_OrderLine_ID] = availableQty;
                        orderLineQty[C_OrderLine_ID] = 0m;
                    }
                    else
                    {
                        availableQty -= setQty;
                        distributionSet.orderLines[C_OrderLine_ID] = setQty;
                        orderLineQty[C_OrderLine_ID] = availableQty;
                        setQty = 0m;
                    }
                    if (setQty <= 0m)
                    {
                        break;
                    }
                }
            }
        }

        return distributionSet;
    }

    /// <summary>
    /// Finds the promotion lines that apply to the order.
    /// </summary>
    private static List<int> findPromotionLine(int promotion_ID, MOrder order)
    {
        var query = new Query(Env.GetCtx(), MTable.Get(order.GetCtx(), I_M_PromotionLine.Table_ID)!,
            " M_PromotionLine.M_Promotion_ID = ? AND M_PromotionLine.IsActive = 'Y'", order.Get_TrxName());
        query.SetParameters(promotion_ID);
        var plist = query.List<MPromotionLine>();
        //List<M_PromotionLine_ID>
        var applicable = new List<int>();
        var lines = order.getLines();
        foreach (var pl in plist)
        {
            var match = false;
            if (pl.M_PromotionGroup_ID > 0)
            {
                var sql = "SELECT DISTINCT C_OrderLine.C_OrderLine_ID FROM M_PromotionGroup INNER JOIN M_PromotionGroupLine"
                    + " ON (M_PromotionGroup.M_PromotionGroup_ID = M_PromotionGroupLine.M_PromotionGroup_ID AND M_PromotionGroupLine.IsActive = 'Y')"
                    + " INNER JOIN C_OrderLine ON (M_PromotionGroupLine.M_Product_ID = C_OrderLine.M_Product_ID)"
                    + " INNER JOIN M_PromotionLine ON (M_PromotionLine.M_PromotionGroup_ID = M_PromotionGroup.M_PromotionGroup_ID)"
                    + " WHERE M_PromotionLine.M_PromotionLine_ID = ? AND C_OrderLine.C_Order_ID = ?"
                    + " AND M_PromotionLine.IsActive = 'Y'"
                    + " AND M_PromotionGroup.IsActive = 'Y'";
                using var stmt = DB.PrepareStatement(sql, new object?[] { pl.M_PromotionLine_ID, order.C_Order_ID }, order.Get_TrxName());
                var orderAmt = 0m;
                using var rs = stmt.ExecuteReader();
                while (rs.Read())
                {
                    if (pl.MinimumAmt is { } lineMinimumAmt && lineMinimumAmt > 0m)
                    {
                        var C_OrderLine_ID = rs.GetInt32(0);
                        foreach (var ol in lines)
                        {
                            if (ol.C_OrderLine_ID == C_OrderLine_ID)
                            {
                                orderAmt += ol.LineNetAmt ?? 0m;
                                break;
                            }
                        }
                        if (orderAmt >= lineMinimumAmt)
                        {
                            match = true;
                            break;
                        }
                    }
                    else
                    {
                        match = true;
                        break;
                    }
                }
            }
            else if (pl.MinimumAmt is { } promotionMinimumAmt && promotionMinimumAmt <= (order.GrandTotal ?? 0m))
            {
                match = true;
            }
            if (!match && pl.IsMandatoryPL == "Y")
            {
                applicable.Clear();
                break;
            }
            if (match)
            {
                applicable.Add(pl.M_PromotionLine_ID);
            }
        }
        return applicable;
    }

    internal class DistributionSet
    {
        //<C_OrderLine_Id, DistributionQty>
        public Dictionary<int, decimal> orderLines = new();
        public decimal setQty = 0m;
    }

    internal class OrderLineComparator : IComparer<int>
    {
        private readonly Dictionary<int, MOrderLine> index;

        public OrderLineComparator(Dictionary<int, MOrderLine> olIndex)
        {
            index = olIndex;
        }

        public int Compare(int ol1, int ol2)
        {
            return (index[ol1].PriceActual ?? 0m).CompareTo(index[ol2].PriceActual ?? 0m);
        }
    }

    /// <summary>
    /// Adds a gift line. Free products are added to the order with a price according to the discount
    /// (the price is calculated from the discount). If there is an order line with the same product and discount, only
    /// the quantity is added.
    /// </summary>
    /// <remarks>
    /// Author: Mario Calderon (SHW); date: 14.07.2013.
    /// <c>C_Charge_ID</c> is not used - just for legacy. Can be refactored later.
    /// </remarks>
    private static void addGiftLine(MOrder order, MOrderLine ol, decimal discount,
            decimal qty, int C_Charge_ID, MPromotion promotion)
    {
        if (DecimalScale(discount) > 2)
        {
            discount = Math.Round(discount, 2, MidpointRounding.AwayFromZero);
        }

        // Calculate discount
        var actualPrice = ol.PriceActual ?? 0m;
        actualPrice = Math.Round(actualPrice, 2, MidpointRounding.AwayFromZero);
        var multiplicator = (100m - discount) / 100m;
        actualPrice *= multiplicator;

        //Look for same product and discount as calculated
        var nol = new Query(Env.GetCtx(), MTable.Get(order.GetCtx(), MOrderLine.Table_ID)!,
            "C_OrderLine.C_Order_ID=? AND C_OrderLine.m_product_id=? " + " AND C_OrderLine.discount=" + discount.ToString(CultureInfo.InvariantCulture) +
            " AND C_OrderLine.IsActive='Y'", order.Get_TrxName())
            .SetParameters(ol.C_Order_ID, ol.M_Product_ID)
            .First<MOrderLine>();

        if (nol is not null)
        {   // just add one to he Order line
            nol.setQty((nol.QtyEntered ?? 0m) + qty);
            nol.SaveEx();
            return;
        }

        // No discounted product before: create a new line
        nol = new MOrderLine(order.GetCtx(), 0, order.Get_TrxName());
        nol.setC_Order_ID(order.C_Order_ID);
        nol.setOrder(order);
        nol.M_Product_ID = ol.M_Product_ID;
        nol.setC_UOM_ID(ol.C_UOM_ID);
        nol.setQty(qty);
        nol.setPriceActual(0m);
        nol.PriceEntered = 0m;
        nol.PriceList = ol.PriceList;
        nol.Discount = discount;  // the discount is actually calculated and thus not needed
        if (ol is not null && ol.Line.ToString(CultureInfo.InvariantCulture).EndsWith("0", StringComparison.Ordinal))
        {
            for (var i = 0; i < 9; i++)
            {
                var line = ol.Line + i + 1;
                var r = DB.GetSQLValue(order.Get_TrxName(), "SELECT C_OrderLine_ID FROM C_OrderLine WHERE C_Order_ID = ? AND Line = ?", order.C_Order_ID, line);
                if (r <= 0)
                {
                    nol.Line = line;
                    break;
                }
            }
        }
        var description = promotion.Name ?? "";
        if (ol is not null)
        {
            description += (", " + ol.getName());
        }
        nol.Description = description + ". Gift.";
        nol.Set_ValueOfColumn("M_Promotion_ID", promotion.M_Promotion_ID);
        if (promotion.C_Campaign_ID > 0)
        {
            nol.C_Campaign_ID = promotion.C_Campaign_ID;
        }
        nol.SaveEx();
    }

    /// <summary>
    /// Applies the promotions of a single order line.
    /// </summary>
    public static void applyPromotionsByLine(MOrder order, MOrderLine ol)
    {
        MOrderLine? bonLine = null;

        var whereClause = "m_product_ID=? and isgiveaway='Y'";
        var oldbonLine = new Query(ol.GetCtx(), MOrderLine.Table_Name, whereClause, ol.Get_TrxName())
            .SetParameters(ol.M_Product_ID)
            .First<MOrderLine>();
        if (oldbonLine is not null)
        {
            oldbonLine.DeleteEx(false, null);
        }
        var pr = new MPromotion(ol.GetCtx(), ol.M_Promotion_ID, ol.Get_TrxName());
        whereClause = "m_promotion_id =? and validfrom<=? and c_bpartner_id =?";
        var promLineIds = new Query(order.GetCtx(), MPromotionLine.Table_Name, whereClause, order.Get_TrxName())
            .SetParameters(pr.M_Promotion_ID, order.DateOrdered, order.C_BPartner_ID)
            .SetOrderBy("validfrom desc")
            .GetIDsAsList();
        var promLine = promLineIds.Count > 0 ? promLineIds[0] : -1;
        if (promLine <= 0)
        {
            whereClause = "m_promotion_id =? and trunc(validfrom)<=? and c_bpartner_id is null";
            promLineIds = new Query(order.GetCtx(), MPromotionLine.Table_Name, whereClause, order.Get_TrxName())
                .SetParameters(pr.M_Promotion_ID, order.DateOrdered)
                .SetOrderBy("validfrom desc")
                .GetIDsAsList();
            promLine = promLineIds.Count > 0 ? promLineIds[0] : -1;
        }
        if (promLine <= 0)
        {
            return;
        }
        whereClause = "m_promotionline_ID=?";
        var pds = new Query(order.GetCtx(), MPromotionDistribution.Table_Name, whereClause, order.Get_TrxName())
            .SetParameters(promLine)
            .SetOrderBy("qty desc")
            .List<MPromotionDistribution>();
        foreach (var dist in pds)
        {
            if ((ol.QtyOrdered ?? 0m) >= (dist.Qty ?? 0m))
            {
                bonLine = new MOrderLine(order);
                PO.CopyValues(ol, bonLine);
                bonLine.setPrice(0m);
                bonLine.Discount = 100m;
                bonLine.setQty(dist.QtyReward);
                bonLine.Description = "Bonificaciones";
                bonLine.Set_ValueOfColumn("isGiveAway", true);
                bonLine.SaveEx();
                break;
            }
        }
    }

    /// <summary>Returns the scale (number of decimal places) of a value, like <c>BigDecimal.scale()</c>.</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Rounds halves away from zero at the given scale (Java's <c>RoundingMode.UP</c>).</summary>
    private static decimal RoundUp(decimal value, int scale)
    {
        var factor = (decimal)Math.Pow(10, scale);
        return value >= 0m
            ? Math.Ceiling(value * factor) / factor
            : Math.Floor(value * factor) / factor;
    }
}
