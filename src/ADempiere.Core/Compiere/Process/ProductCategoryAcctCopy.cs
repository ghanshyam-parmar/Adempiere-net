using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Product Category Default Accounts.
/// Port of <c>org.compiere.process.ProductCategoryAcctCopy</c> (126 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>;
/// <c>AdempiereSystemError</c> → <see cref="AdempiereException"/> with the same message (the Java system-error type is not
/// ported); <c>log.info</c> → <see cref="CLogger.Info(string)"/>.</para>
/// <para><c>MAcctSchema.get(ctx, C_AcctSchema_ID)</c> → <see cref="MAcctSchema.Get(IDictionary{string,object?}, int)"/>
/// (same row, same zero-id "not found" test); <c>DB.executeUpdate(sql, get_TrxName())</c> →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with an explicit <see langword="null"/>
/// parameter list, exactly like the ported <c>AcctSchemaDefaultCopy</c>; the SQL text is copied unchanged (including the
/// literal category/schema ids Java concatenates).</para>
/// <para><c>addLog(0, null, new BigDecimal(updated), "@Updated@")</c> → <see cref="SvrProcess.AddLog(int, DateTime?,
/// decimal?, string?)"/> with the same integer value.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); Java's <c>throws Exception</c>
/// declaration has no C# counterpart (no checked exceptions).</para>
/// </remarks>
public class ProductCategoryAcctCopy : SvrProcess
{
    /// <summary>Product Category.</summary>
    private int p_M_Product_Category_ID;

    /// <summary>Acct Schema.</summary>
    private int p_C_AcctSchema_ID;

    /// <summary>Prepare - e.g., get Parameters.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                p_M_Product_Category_ID = para[i].GetParameterAsInt();
            }
            else if ("C_AcctSchema_ID".Equals(name))
            {
                p_C_AcctSchema_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_AcctSchema_ID=" + p_C_AcctSchema_ID);
        if (p_C_AcctSchema_ID == 0)
        {
            throw new AdempiereException("C_AcctSchema_ID=0");
        }

        //	Java names this local "as"; "as" is a C# keyword, so the same value is held in "acctSchema".
        var acctSchema = MAcctSchema.Get(GetCtx(), p_C_AcctSchema_ID);
        if (acctSchema.GetID() == 0)
        {
            throw new AdempiereException("Not Found - C_AcctSchema_ID=" + p_C_AcctSchema_ID);
        }

        //	Update
        var sql = "UPDATE M_Product_Acct pa "
                  + "SET (P_Revenue_Acct,P_Expense_Acct,P_CostAdjustment_Acct,P_InventoryClearing_Acct,P_Asset_Acct,P_COGS_Acct,"
                  + " P_PurchasePriceVariance_Acct,P_InvoicePriceVariance_Acct,P_AverageCostVariance_Acct,"
                  + " P_TradeDiscountRec_Acct,P_TradeDiscountGrant_Acct,"
                  + " P_WIP_Acct,P_FloorStock_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct,P_RateVariance_Acct,"
                  + " P_MixVariance_Acct,P_Labor_Acct,P_Burden_Acct,P_CostOfProduction_Acct,P_OutsideProcessing_Acct,P_Overhead_Acct,P_Scrap_Acct)="
                  + " (SELECT P_Revenue_Acct,P_Expense_Acct,P_CostAdjustment_Acct,P_InventoryClearing_Acct,P_Asset_Acct,P_COGS_Acct,"
                  + " P_PurchasePriceVariance_Acct,P_InvoicePriceVariance_Acct,P_AverageCostVariance_Acct,"
                  + " P_TradeDiscountRec_Acct,P_TradeDiscountGrant_Acct,"
                  + " P_WIP_Acct,P_FloorStock_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct,P_RateVariance_Acct,"
                  + " P_MixVariance_Acct,P_Labor_Acct,P_Burden_Acct,P_CostOfProduction_Acct,P_OutsideProcessing_Acct,P_Overhead_Acct,P_Scrap_Acct"
                  + " FROM M_Product_Category_Acct pca"
                  + " WHERE pca.M_Product_Category_ID=" + p_M_Product_Category_ID
                  + " AND pca.C_AcctSchema_ID=" + p_C_AcctSchema_ID
                  + "), Updated=SysDate, UpdatedBy=0 "
                  + "WHERE pa.C_AcctSchema_ID=" + p_C_AcctSchema_ID
                  + " AND EXISTS (SELECT * FROM M_Product p "
                  + "WHERE p.M_Product_ID=pa.M_Product_ID"
                  + " AND p.M_Product_Category_ID=" + p_M_Product_Category_ID + ")";
        var updated = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, updated, "@Updated@");

        //	Insert new Products
        sql = "INSERT INTO M_Product_Acct "
              + "(M_Product_ID, C_AcctSchema_ID,"
              + " AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, Updated, UpdatedBy,"
              + " P_Revenue_Acct, P_Expense_Acct, P_CostAdjustment_Acct, P_InventoryClearing_Acct, P_Asset_Acct, P_CoGs_Acct,"
              + " P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, P_AverageCostVariance_Acct,"
              + " P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct, "
              + " P_WIP_Acct,P_FloorStock_Acct, P_MethodChangeVariance_Acct, P_UsageVariance_Acct, P_RateVariance_Acct,"
              + " P_MixVariance_Acct, P_Labor_Acct, P_Burden_Acct, P_CostOfProduction_Acct, P_OutsideProcessing_Acct, P_Overhead_Acct, P_Scrap_Acct) "
              + "SELECT p.M_Product_ID, acct.C_AcctSchema_ID,"
              + " p.AD_Client_ID, p.AD_Org_ID, 'Y', SysDate, 0, SysDate, 0,"
              + " acct.P_Revenue_Acct, acct.P_Expense_Acct, acct.P_CostAdjustment_Acct, acct.P_InventoryClearing_Acct, acct.P_Asset_Acct, acct.P_CoGs_Acct,"
              + " acct.P_PurchasePriceVariance_Acct, acct.P_InvoicePriceVariance_Acct, acct.P_AverageCostVariance_Acct,"
              + " acct.P_TradeDiscountRec_Acct, acct.P_TradeDiscountGrant_Acct, "
              + " acct.P_WIP_Acct, acct.P_FloorStock_Acct, acct.P_MethodChangeVariance_Acct, acct.P_UsageVariance_Acct, acct.P_RateVariance_Acct,"
              + " acct.P_MixVariance_Acct, acct.P_Labor_Acct, acct.P_Burden_Acct, acct.P_CostOfProduction_Acct, acct.P_OutsideProcessing_Acct, acct.P_Overhead_Acct, acct.P_Scrap_Acct "
              + "FROM M_Product p"
              + " INNER JOIN M_Product_Category_Acct acct ON (acct.M_Product_Category_ID=p.M_Product_Category_ID)"
              + "WHERE acct.C_AcctSchema_ID=" + p_C_AcctSchema_ID			//	#
              + " AND p.M_Product_Category_ID=" + p_M_Product_Category_ID	//	#
              + " AND NOT EXISTS (SELECT * FROM M_Product_Acct pa "
              + "WHERE pa.M_Product_ID=p.M_Product_ID"
              + " AND pa.C_AcctSchema_ID=acct.C_AcctSchema_ID)";
        var created = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, created, "@Created@");

        return "@Created@=" + created + ", @Updated@=" + updated;
    }   //	doIt
}   //	ProductCategoryAcctCopy
