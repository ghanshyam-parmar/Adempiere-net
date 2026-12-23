using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Product category.
/// Port of <c>org.compiere.model.MProductCategory</c>.
/// </summary>
/// <remarks>
/// Java's <c>afterSave</c>/<c>beforeDelete</c> call <c>insert_Accounting</c>/<c>delete_Accounting</c>, which the port's
/// <see cref="PO"/> does not provide yet (they are gated on <c>MAcctSchema</c>). Those two overrides are therefore
/// documented deviations rather than stubs; everything else is complete.
/// </remarks>
public class MProductCategory : X_M_Product_Category
{
    /// <summary>Material management policy: FIFO.</summary>
    public const string MMPOLICY_FiFo = "F";

    private static readonly CCache<int, MProductCategory> s_cache = new("M_Product_Category", 20);
    private static readonly CCache<int, int> s_products = new("M_Product", 100);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProductCategory));

    /// <summary>Returns the product category, loading it when needed.</summary>
    public static MProductCategory Get(IDictionary<string, object?> ctx, int mProductCategoryId)
        => Get(ctx, mProductCategoryId, null);

    /// <summary>Returns the product category, loading it when needed.</summary>
    public static MProductCategory Get(IDictionary<string, object?> ctx, int mProductCategoryId, string? trxName)
    {
        var cached = s_cache.Get(mProductCategoryId);
        return cached ?? new MProductCategory(ctx, mProductCategoryId, trxName);
    }

    /// <summary>Whether a product belongs to a category (cached per product).</summary>
    public static bool IsCategory(int mProductCategoryId, int mProductId)
    {
        if (mProductId == 0 || mProductCategoryId == 0)
        {
            return false;
        }

        // Look up.
        if (s_products.ContainsKey(mProductId))
        {
            return s_products.Get(mProductId) == mProductCategoryId;
        }

        const string Sql = "SELECT M_Product_Category_ID FROM M_Product WHERE M_Product_ID=?";
        int? category = null;
        try
        {
            var value = DB.GetSQLValue(null, Sql, mProductId);
            if (value > 0)
            {
                category = value;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        if (category is not null)
        {
            s_products.Put(mProductId, category.Value);
            Log.Fine("M_Product_ID=" + mProductId + "(" + category
                     + ") in M_Product_Category_ID=" + mProductCategoryId
                     + " - " + (category.Value == mProductCategoryId));
            return category.Value == mProductCategoryId;
        }

        Log.Log(LogLevel.Severe, "Not found M_Product_ID=" + mProductId);
        return false;
    }

    /// <summary>Loads a product category by ID.</summary>
    public MProductCategory(IDictionary<string, object?> ctx, int mProductCategoryId, string? trxName = null)
        : base(ctx, mProductCategoryId, trxName)
    {
        if (mProductCategoryId == 0)
        {
            MMPolicy = MMPOLICY_FiFo; // F
            PlannedMargin = 0m;
            IsDefault = "N";
            IsSelfService = "Y";
        }
    }

    /// <summary>Creates a product category from the current reader row.</summary>
    public MProductCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (HasLoopInTree())
        {
            Log.SaveError("Error", Msg.GetMsg(GetCtx(), "ProductCategoryLoopDetected"));
            return false;
        }

        return true;
    }

    /// <summary>Whether the category uses FIFO.</summary>
    public bool IsFiFo() => MMPolicy == MMPOLICY_FiFo;

    /// <summary>Whether the parent chain contains a loop.</summary>
    public bool HasLoopInTree()
    {
        var productCategoryId = Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID"));
        var newParentCategoryId = Get_ValueAsInt(GetColumnIndex("M_Product_Category_Parent_ID"));

        const string Sql = " SELECT M_Product_Category_ID, M_Product_Category_Parent_ID FROM M_Product_Category";
        var categories = new List<SimpleTreeNode>(100);
        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetInt32(0) == productCategoryId)
                {
                    categories.Add(new SimpleTreeNode(reader.GetInt32(0), newParentCategoryId));
                }

                categories.Add(new SimpleTreeNode(reader.GetInt32(0), reader.GetInt32(1)));
            }

            if (HasLoop(newParentCategoryId, categories, productCategoryId))
            {
                return true;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
            return true;
        }

        return false;
    }

    /// <summary>Recursively walks the parent chain looking for the loop indicator.</summary>
    private static bool HasLoop(int parentCategoryId, List<SimpleTreeNode> categories, int loopIndicatorId)
    {
        var ret = false;
        foreach (var node in categories)
        {
            if (node.GetNodeId() == parentCategoryId)
            {
                if (node.GetParentId() == 0)
                {
                    // Root node, all fine.
                    return false;
                }

                if (node.GetNodeId() == loopIndicatorId)
                {
                    // Loop found.
                    return true;
                }

                ret = HasLoop(node.GetParentId(), categories, loopIndicatorId);
            }
        }

        return ret;
    }

    /// <summary>A category's id/parent pair (Java's private <c>SimpleTreeNode</c>).</summary>
    private sealed class SimpleTreeNode : object
    {
        private readonly int nodeId;
        private readonly int parentId;

        public SimpleTreeNode(int nodeId, int parentId)
        {
            this.nodeId = nodeId;
            this.parentId = parentId;
        }

        public int GetNodeId() => nodeId;

        public int GetParentId() => parentId;
    }
}
