using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Product-category accounting (per schema, optionally per organization).
/// Port of <c>org.compiere.model.MProductCategoryAcct</c>.
/// </summary>
public class MProductCategoryAcct : X_M_Product_Category_Acct
{
    private static readonly CCache<string, MProductCategoryAcct> s_cache = new(Table_Name, 40, 5);

    /// <summary>The accounting of a product category and schema, or <see langword="null"/>.</summary>
    public static MProductCategoryAcct? Get(IDictionary<string, object?> ctx, int mProductCategoryId,
        int cAcctSchemaId, string? trxName)
    {
        var key = mProductCategoryId + "#" + cAcctSchemaId;
        var cached = s_cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        const string WhereClause = "M_Product_Category_ID=? AND C_AcctSchema_ID=?";
        var acct = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(mProductCategoryId, cAcctSchemaId)
            .First<MProductCategoryAcct>();
        if (acct is not null)
        {
            s_cache.Put(key, acct);
        }

        return acct;
    }

    /// <summary>The accounting of a product category, schema and organization, or <see langword="null"/>.</summary>
    public static MProductCategoryAcct? Get(IDictionary<string, object?> ctx, int mProductCategoryId,
        int cAcctSchemaId, int adOrgId, string? trxName)
    {
        var as_ = new MAcctSchema(ctx, cAcctSchemaId, trxName);
        if (!MAcctSchema.COSTINGLEVEL_Organization.Equals(as_.CostingLevel))
        {
            return Get(ctx, mProductCategoryId, cAcctSchemaId, trxName);
        }

        var key = mProductCategoryId + "#" + cAcctSchemaId + "#" + adOrgId;
        var cached = s_cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        const string WhereClause = "M_Product_Category_ID=? AND C_AcctSchema_ID=? AND (AD_Org_ID=? OR AD_Org_ID = 0)";
        var acct = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(mProductCategoryId, cAcctSchemaId, adOrgId)
            .SetOrderBy(COLUMNNAME_AD_Org_ID + " DESC")
            .First<MProductCategoryAcct>();
        if (acct is not null)
        {
            s_cache.Put(key, acct);
        }

        return acct;
    }

    /// <summary>Loads the multi-key record (only id 0 is valid).</summary>
    public MProductCategoryAcct(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates the accounting from the current reader row.</summary>
    public MProductCategoryAcct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Ensures the material cost element exists for the configured costing method.</summary>
    public void CheckCosting()
    {
        // Create cost elements.
        if (!string.IsNullOrEmpty(CostingMethod))
        {
            MCostElement.GetMaterialCostElement(this);
        }
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        CheckCosting();
        return success;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MProductCategoryAcct[");
        sb.Append(GetID())
            .Append(",M_Product_Category_ID=").Append(M_Product_Category_ID)
            .Append(",C_AcctSchema_ID=").Append(C_AcctSchema_ID)
            .Append(",CostingLevel=").Append(CostingLevel)
            .Append(",CostingMethod=").Append(CostingMethod)
            .Append(']');
        return sb.ToString();
    }
}
