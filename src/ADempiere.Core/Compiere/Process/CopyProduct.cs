using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process that copies product information such as substitutes, related, prices, downloads etc from another product.
/// Purchase information and accounting is not copied at this moment.
/// Port of <c>org.compiere.process.CopyProduct</c> (273 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>((BigDecimal)parameter).intValue()</c> cast → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; the name
/// comparisons <c>name.equals("…")</c> → <see cref="string.Equals(string?, StringComparison)"/> with
/// <see cref="StringComparison.Ordinal"/> (the same substitution the sibling <c>CopyFromInvoice</c> port uses).</item>
/// <item><c>Query(ctx, tableName, where, trxName)</c> with <c>setParameters/setOnlyActiveRecords/list</c> →
/// <see cref="Query"/> constructed with the same arguments, <see cref="Query.SetParameters(object?[])"/>,
/// <see cref="Query.SetOnlyActiveRecords(bool)"/> and <see cref="Query.List{T}"/>. Java iterates the results with an
/// explicit <c>Iterator</c>; the port iterates the same <see cref="List{T}"/> with <c>foreach</c>.</item>
/// <item>Generated setters whose C# generated property has a setter become property assignments (<c>setName</c> →
/// <c>Name</c>, <c>setLevel_Min</c> → <c>Level_Min</c>, …). The getter-only generated foreign-key columns
/// (<c>M_Product_ID</c>, <c>M_PriceList_Version_ID</c>, <c>Substitute_ID</c>, <c>RelatedProduct_ID</c>,
/// <c>RelatedProductType</c>, <c>M_Warehouse_ID</c>, <c>C_BPartner_ID</c>) are written with
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> — the public equivalent of the Java generated setter, the same
/// substitution <c>AllocationAuto</c>/<c>InvoiceWriteOff</c> document for getter-only generated columns.</item>
/// <item><c>MBPartnerProduct.isManufacturer()</c> (Java's generated boolean accessor over the <c>IsManufacturer</c>
/// column) → the generated <c>IsManufacturer</c> <c>"Y"</c>/<c>"N"</c> string flag, copied verbatim (flags are strings
/// in the port), and <c>setIsManufacturer(boolean)</c> → the same property assignment.</item>
/// <item><c>MProductPrice.setPrices(...)</c> takes non-null <see cref="decimal"/> values in the port, so the nullable
/// generated price columns are passed with <c>?? 0m</c> (Java's generated getters are never null for these NOT NULL
/// columns).</item>
/// <item><c>IllegalArgumentException</c> is mapped to <see cref="AdempiereException"/> by project convention, with the
/// same messages (the same mapping the sibling <c>CopyFrom*</c> process ports use).</item>
/// </list>
/// <para>The two blocks the Java source keeps commented out (purchasing information, Java lines 141-175, and product
/// accounting, Java lines 222-265) are reproduced as comments with the same text, exactly where the Java file has
/// them.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> has no C# counterpart (no Java serialization); the unused
/// <c>java.util.Iterator</c> locals disappear with the <c>foreach</c> substitution.</para>
/// </remarks>
public class CopyProduct : SvrProcess
{
    /// <summary>Source product id (Java <c>m_copyFromId</c>).</summary>
    private int m_copyFromId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do.
            }
            else if ("C_CopyFrom_ID".Equals(name, StringComparison.Ordinal))
            {
                m_copyFromId = para[i].GetParameterAsInt();
            }
            else if ("M_Product_ID".Equals(name, StringComparison.Ordinal))
            {
                m_copyFromId = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var toMProductID = GetRecord_ID();
        log.Info("From M_Product_ID=" + m_copyFromId + " to " + toMProductID);
        if (toMProductID == 0)
        {
            throw new AdempiereException("Target M_Product_ID == 0");
        }

        if (m_copyFromId == 0)
        {
            throw new AdempiereException("Source M_Product_ID == 0");
        }

        //	Get product price from the source product
        var prices = new Query(GetCtx(), MProductPrice.Table_Name, "M_Product_ID=?", Get_TrxName())
            .SetParameters(m_copyFromId)
            .SetOnlyActiveRecords(true)
            .List<MProductPrice>();

        //	Copy prices
        foreach (var priceSrc in prices)
        {
            var priceDst = new MProductPrice(GetCtx(), 0, Get_TrxName());
            priceDst.Set_ValueOfColumn(MProductPrice.COLUMNNAME_M_Product_ID, toMProductID);
            priceDst.Set_ValueOfColumn(MProductPrice.COLUMNNAME_M_PriceList_Version_ID,
                priceSrc.M_PriceList_Version_ID);
            priceDst.SetPrices(priceSrc.PriceList ?? 0m, priceSrc.PriceStd ?? 0m, priceSrc.PriceLimit ?? 0m);
            priceDst.SaveEx(Get_TrxName());
        }

        var count = prices.Count;

        //	Copy substitutes
        var subs = new Query(GetCtx(), X_M_Substitute.Table_Name, "M_Product_ID=? and NOT substitute_ID=?",
                Get_TrxName())
            .SetParameters(m_copyFromId, toMProductID)
            .SetOnlyActiveRecords(true)
            .List<X_M_Substitute>();

        foreach (var subSrc in subs)
        {
            var subDst = new X_M_Substitute(GetCtx(), 0, Get_TrxName());
            subDst.Set_ValueOfColumn(X_M_Substitute.COLUMNNAME_M_Product_ID, toMProductID);
            subDst.Set_ValueOfColumn(X_M_Substitute.COLUMNNAME_Substitute_ID, subSrc.Substitute_ID);
            subDst.Name = subSrc.Name;
            subDst.Description = subSrc.Description;
            subDst.SaveEx(Get_TrxName());
        }

        count += subs.Count;

        //	Copy related
        var related = new Query(GetCtx(), X_M_RelatedProduct.Table_Name,
                "M_Product_ID=? and NOT relatedProduct_ID=?", Get_TrxName())
            .SetParameters(m_copyFromId, toMProductID)
            .SetOnlyActiveRecords(true)
            .List<X_M_RelatedProduct>();

        foreach (var relatedSrc in related)
        {
            var relatedDst = new X_M_RelatedProduct(GetCtx(), 0, Get_TrxName());
            relatedDst.Set_ValueOfColumn(X_M_RelatedProduct.COLUMNNAME_M_Product_ID, toMProductID);
            relatedDst.Set_ValueOfColumn(X_M_RelatedProduct.COLUMNNAME_RelatedProduct_ID,
                relatedSrc.RelatedProduct_ID);
            relatedDst.Set_ValueOfColumn(X_M_RelatedProduct.COLUMNNAME_RelatedProductType,
                relatedSrc.RelatedProductType);
            relatedDst.Name = relatedSrc.Name;
            relatedDst.Description = relatedSrc.Description;
            relatedDst.SaveEx(Get_TrxName());
        }

        count += related.Count;

        //	Copy replenish
        var replenish = new Query(GetCtx(), X_M_Replenish.Table_Name, "M_Product_ID=?", Get_TrxName())
            .SetParameters(m_copyFromId)
            .SetOnlyActiveRecords(true)
            .List<X_M_Replenish>();

        foreach (var replenishSrc in replenish)
        {
            var replenishDst = new X_M_Replenish(GetCtx(), 0, Get_TrxName());
            replenishDst.Set_ValueOfColumn(X_M_Replenish.COLUMNNAME_M_Product_ID, toMProductID);
            replenishDst.Set_ValueOfColumn(X_M_Replenish.COLUMNNAME_M_Warehouse_ID, replenishSrc.M_Warehouse_ID);
            replenishDst.M_WarehouseSource_ID = replenishSrc.M_WarehouseSource_ID;
            replenishDst.ReplenishType = replenishSrc.ReplenishType;
            replenishDst.M_Locator_ID = replenishSrc.M_Locator_ID;
            replenishDst.Level_Min = replenishSrc.Level_Min;
            replenishDst.Level_Max = replenishSrc.Level_Max;
            replenishDst.SaveEx(Get_TrxName());
        }

        count += replenish.Count;

        //	Don't copy purchasing since it demands a unique vendor product no
        /*
        List<MProductPO> poList = new Query(getCtx(), MProductPO.Table_Name, "M_Product_ID=? AND Discontinued='N'", get_TrxName())
                                    .setParameters(new Object[]{m_copyFromId})
                                    .setOnlyActiveRecords(true)
                                    .list();
        MProductPO poSrc;
        MProductPO poDst;
        for (Iterator<MProductPO> it = poList.iterator(); it.hasNext();) {
            poSrc = it.next();
            poDst = new MProductPO(getCtx(), 0, get_TrxName());
            poDst.setM_Product_ID(toMProductID);
            poDst.setC_BPartner_ID(poSrc.getC_BPartner_ID());
            poDst.setC_Currency_ID(poSrc.getC_Currency_ID());
            poDst.setC_UOM_ID(poSrc.getC_UOM_ID());
            poDst.setCostPerOrder(poSrc.getCostPerOrder());
            poDst.setDeliveryTime_Actual(poSrc.getDeliveryTime_Actual());
            poDst.setDeliveryTime_Promised(poSrc.getDeliveryTime_Promised());
            poDst.setIsCurrentVendor(poSrc.isCurrentVendor());
            poDst.setManufacturer(poSrc.getManufacturer());
            poDst.setOrder_Min(poSrc.getOrder_Min());
            poDst.setOrder_Pack(poSrc.getOrder_Pack());
            poDst.setPriceEffective(poSrc.getPriceEffective());
            poDst.setPriceLastInv(poSrc.getPriceLastInv());
            poDst.setPriceLastPO(poSrc.getPriceLastPO());
            poDst.setPriceList(poSrc.getPriceList());
            poDst.setPricePO(poSrc.getPricePO());
            poDst.setQualityRating(poSrc.getQualityRating());
            poDst.setRoyaltyAmt(poSrc.getRoyaltyAmt());
            // Don't set vendor product no or UPC since that's likely to be different
            poDst.setVendorCategory(poSrc.getVendorCategory());
            poDst.saveEx(get_TrxName());
        }

        count += poList.size();
         */

        //	Copy business partner
        var bpList = new Query(GetCtx(), MBPartnerProduct.Table_Name, "M_Product_ID=?", Get_TrxName())
            .SetParameters(m_copyFromId)
            .SetOnlyActiveRecords(true)
            .List<MBPartnerProduct>();

        foreach (var bpSrc in bpList)
        {
            var bpDst = new MBPartnerProduct(GetCtx(), 0, Get_TrxName());
            bpDst.Set_ValueOfColumn(X_C_BPartner_Product.COLUMNNAME_C_BPartner_ID, bpSrc.C_BPartner_ID);
            bpDst.Description = bpSrc.Description;
            bpDst.IsManufacturer = bpSrc.IsManufacturer;
            bpDst.Set_ValueOfColumn(X_C_BPartner_Product.COLUMNNAME_M_Product_ID, toMProductID);
            bpDst.Manufacturer = bpSrc.Manufacturer;
            bpDst.QualityRating = bpSrc.QualityRating;
            bpDst.ShelfLifeMinDays = bpSrc.ShelfLifeMinDays;
            bpDst.ShelfLifeMinPct = bpSrc.ShelfLifeMinPct;
            bpDst.VendorCategory = bpSrc.VendorCategory;
            bpDst.VendorProductNo = bpSrc.VendorProductNo;
            bpDst.SaveEx(Get_TrxName());
        }

        count += bpList.Count;

        //	Copy download
        var dlList = new Query(GetCtx(), MProductDownload.Table_Name, "M_Product_ID=?", Get_TrxName())
            .SetParameters(m_copyFromId)
            .SetOnlyActiveRecords(true)
            .List<MProductDownload>();

        foreach (var dlSrc in dlList)
        {
            var dlDst = new MProductDownload(GetCtx(), 0, Get_TrxName());
            dlDst.Set_ValueOfColumn(X_M_ProductDownload.COLUMNNAME_M_Product_ID, toMProductID);
            dlDst.Name = dlSrc.Name;
            dlDst.DownloadURL = dlSrc.DownloadURL;
            dlDst.SaveEx(Get_TrxName());
        }

        count += dlList.Count;

        //	Don't copy accounting because of constraints.
        /*
        // Delete any current accounting records
        DB.executeUpdate("delete from " + X_M_Product_Acct.Table_Name + " where M_Product_ID=" + toMProductID, get_TrxName());

        // Copy accounting
        List<X_M_Product_Acct> acctList = new Query(getCtx(), X_M_Product_Acct.Table_Name, "M_Product_ID=?", get_TrxName())
                                            .setParameters(new Object[]{m_copyFromId})
                                            .setOnlyActiveRecords(true)
                                            .list();

        X_M_Product_Acct acctSrc;
        X_M_Product_Acct acctDst;
        for (Iterator<X_M_Product_Acct> it = acctList.iterator(); it.hasNext();) {
            acctSrc = it.next();
            acctDst = new X_M_Product_Acct(getCtx(), 0, get_TrxName());
            acctDst.setC_AcctSchema_ID(acctSrc.getC_AcctSchema_ID());
            acctDst.setM_Product_ID(toMProductID);
            acctDst.setP_Asset_Acct(acctSrc.getP_Asset_Acct());
            acctDst.setP_AverageCostVariance_Acct(acctSrc.getP_AverageCostVariance_Acct());
            acctDst.setP_Burden_Acct(acctSrc.getP_Burden_Acct());
            acctDst.setP_COGS_Acct(acctSrc.getP_COGS_Acct());
            acctDst.setP_CostAdjustment_Acct(acctSrc.getP_CostAdjustment_Acct());
            acctDst.setP_CostOfProduction_Acct(acctSrc.getP_CostOfProduction_Acct());
            acctDst.setP_Expense_Acct(acctSrc.getP_Expense_Acct());
            acctDst.setP_FloorStock_Acct(acctSrc.getP_FloorStock_Acct());
            acctDst.setP_InventoryClearing_Acct(acctSrc.getP_InventoryClearing_Acct());
            acctDst.setP_InvoicePriceVariance_Acct(acctSrc.getP_InvoicePriceVariance_Acct());
            acctDst.setP_Labor_Acct(acctSrc.getP_Labor_Acct());
            acctDst.setP_MethodChangeVariance_Acct(acctSrc.getP_MethodChangeVariance_Acct());
            acctDst.setP_MixVariance_Acct(acctSrc.getP_MixVariance_Acct());
            acctDst.setP_OutsideProcessing_Acct(acctSrc.getP_OutsideProcessing_Acct());
            acctDst.setP_Overhead_Acct(acctSrc.getP_Overhead_Acct());
            acctDst.setP_PurchasePriceVariance_Acct(acctSrc.getP_PurchasePriceVariance_Acct());
            acctDst.setP_RateVariance_Acct(acctSrc.getP_RateVariance_Acct());
            acctDst.setP_Revenue_Acct(acctSrc.getP_Revenue_Acct());
            acctDst.setP_Scrap_Acct(acctSrc.getP_Scrap_Acct());
            acctDst.setP_TradeDiscountGrant_Acct(acctSrc.getP_TradeDiscountGrant_Acct());
            acctDst.setP_TradeDiscountRec_Acct(acctSrc.getP_TradeDiscountRec_Acct());
            acctDst.setP_UsageVariance_Acct(acctSrc.getP_UsageVariance_Acct());
            acctDst.setP_WIP_Acct(acctSrc.getP_WIP_Acct());
            acctDst.saveEx(get_TrxName());
        }
        count += acctList.size();
        */

        //	TODO Auto-generated method stub
        return "@Copied@=" + count;
    }
}
