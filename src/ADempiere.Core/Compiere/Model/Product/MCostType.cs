using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Cost type (defines the costing method for a client).
/// Port of <c>org.compiere.model.MCostType</c>.
/// </summary>
/// <remarks>
/// The <c>COSTINGMETHOD_*</c> constants are taken from <see cref="MAcctSchema"/> (the Java class inherits them from
/// <c>X_M_CostType</c>, whose reference-list constants the generator does not emit).
/// </remarks>
public class MCostType : X_M_CostType
{
    /// <summary>Costing method: standard costing.</summary>
    public const string COSTINGMETHOD_StandardCosting = MAcctSchema.COSTINGMETHOD_StandardCosting;

    /// <summary>Costing method: average PO.</summary>
    public const string COSTINGMETHOD_AveragePO = MAcctSchema.COSTINGMETHOD_AveragePO;

    /// <summary>Costing method: LIFO.</summary>
    public const string COSTINGMETHOD_Lifo = MAcctSchema.COSTINGMETHOD_Lifo;

    /// <summary>Costing method: FIFO.</summary>
    public const string COSTINGMETHOD_Fifo = MAcctSchema.COSTINGMETHOD_Fifo;

    /// <summary>Costing method: last PO price.</summary>
    public const string COSTINGMETHOD_LastPOPrice = MAcctSchema.COSTINGMETHOD_LastPOPrice;

    /// <summary>Costing method: average invoice.</summary>
    public const string COSTINGMETHOD_AverageInvoice = MAcctSchema.COSTINGMETHOD_AverageInvoice;

    /// <summary>Costing method: last invoice.</summary>
    public const string COSTINGMETHOD_LastInvoice = MAcctSchema.COSTINGMETHOD_LastInvoice;

    /// <summary>Costing method: user defined.</summary>
    public const string COSTINGMETHOD_UserDefined = MAcctSchema.COSTINGMETHOD_UserDefined;

    private static readonly CCache<int, MCostType> s_cache = new("MCostType", 3); // 3 accounting schemas
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MCostType));

    /// <summary>The cost type of a schema/product/organization, or throws when none exists.</summary>
    public static MCostType Get(MAcctSchema as_, int mProductId, int adOrgId)
    {
        var product = MProduct.Get(as_.GetCtx(), mProductId);
        var ct = GetByOrg(as_.GetCtx(), adOrgId, as_.Get_TrxName());

        if (product is not null)
        {
            var pca = MProductCategoryAcct.Get(as_.GetCtx(),
                product.Get_ValueAsInt(product.GetColumnIndex("M_Product_Category_ID")),
                as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")), adOrgId, as_.Get_TrxName());

            if (pca is not null && !string.IsNullOrEmpty(pca.CostingMethod))
            {
                ct = GetByMethodCosting(as_, pca.CostingMethod);
            }
            else if (ct is null)
            {
                ct = GetByMethodCosting(as_, as_.CostingMethod);
            }
        }

        if (ct is null)
        {
            throw new InvalidOperationException(
                "A Cost Type does not exist with this Costing method: " + as_.CostingMethod);
        }

        return ct;
    }

    /// <summary>The cached cost type.</summary>
    public static MCostType Get(IDictionary<string, object?> ctx, int mCostTypeId)
        => Get(ctx, mCostTypeId, null);

    /// <summary>The cached cost type (only cached outside a transaction).</summary>
    public static MCostType Get(IDictionary<string, object?> ctx, int mCostTypeId, string? trxName)
    {
        var cached = s_cache.Get(mCostTypeId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MCostType(ctx, mCostTypeId, trxName);
        if (trxName is null)
        {
            s_cache.Put(mCostTypeId, retValue);
        }

        return retValue;
    }

    /// <summary>The active cost types of the client, ordered by id.</summary>
    public static List<MCostType> Get(IDictionary<string, object?> ctx, string? trxName)
        => new Query(ctx, Table_Name, null, trxName)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .SetOrderBy(COLUMNNAME_M_CostType_ID)
            .List<MCostType>();

    /// <summary>The cost type of an organization, or <see langword="null"/>.</summary>
    public static MCostType? GetByOrg(IDictionary<string, object?> ctx, int adOrgId, string? trxName)
        => new Query(ctx, Table_Name, "AD_Org_ID=?", trxName)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .SetParameters(adOrgId)
            .SetOrderBy(COLUMNNAME_M_CostType_ID)
            .First<MCostType>();

    /// <summary>The cost type of a costing method, or <see langword="null"/>.</summary>
    public static MCostType? GetByMethodCosting(MAcctSchema accountSchema, string? costingMethod)
        => new Query(accountSchema.GetCtx(), Table_Name, "AD_Client_ID=? AND CostingMethod=?",
                accountSchema.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(accountSchema.AD_Client_ID, costingMethod)
            .SetOrderBy(COLUMNNAME_CostingMethod)
            .First<MCostType>();

    /// <summary>Loads a cost type by ID.</summary>
    public MCostType(IDictionary<string, object?> ctx, int mCostTypeId, string? trxName = null)
        : base(ctx, mCostTypeId, trxName)
    {
    }

    /// <summary>Creates a cost type from the current reader row.</summary>
    public MCostType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => "MCostType[" + GetID() + "-" + Name + "]";

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        var ass = MAcctSchema.GetClientAcctSchema(GetCtx(), AD_Client_ID);
        foreach (var as_ in ass)
        {
            if (as_.Get_ValueAsInt(as_.GetColumnIndex("M_CostType_ID"))
                == Get_ValueAsInt(GetColumnIndex("M_CostType_ID")))
            {
                Log.SaveError("CannotDelete", Msg.GetElement(GetCtx(), "C_AcctSchema_ID")
                                               + " - " + as_.Name);
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether the costing method is average PO.</summary>
    public bool IsAveragePO() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_AveragePO);

    /// <summary>Whether the costing method is FIFO.</summary>
    public bool IsFifo() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_Fifo);

    /// <summary>Whether the costing method is last invoice.</summary>
    public bool IsLastInvoice() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_LastInvoice);

    /// <summary>Whether the costing method is last PO price.</summary>
    public bool IsLastPOPrice() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_LastPOPrice);

    /// <summary>Whether the costing method is LIFO.</summary>
    public bool IsLifo() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_Lifo);

    /// <summary>Whether the costing method is standard costing.</summary>
    public bool IsStandardCosting() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_StandardCosting);

    /// <summary>Whether the costing method is average invoice.</summary>
    public bool IsAverageInvoice() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_AverageInvoice);

    /// <summary>Whether the costing method is user defined.</summary>
    public bool IsUserDefined() => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_UserDefined);
}
