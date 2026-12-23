using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Product;

/// <summary>
/// Product master with its resource/expense-type links, cost levels and lifecycle hooks.
/// Port of <c>org.compiere.model.MProduct</c>.
/// </summary>
/// <remarks>
/// The lifecycle hooks are complete, including the costing calls (<c>MCost.Create</c>/<c>MCost.Delete</c>).
/// <c>hasInventoryOrCost</c> queries the <c>M_Transaction</c> table by name because the <c>MTransaction</c> class is not
/// ported.
/// </remarks>
public partial class MProduct : X_M_Product
{
    /// <summary>Product type: item.</summary>
    public const string PRODUCTTYPE_Item = "I";

    /// <summary>Product type: expense type.</summary>
    public const string PRODUCTTYPE_ExpenseType = "E";

    /// <summary>Product type: resource.</summary>
    public const string PRODUCTTYPE_Resource = "R";

    /// <summary>Product type: service.</summary>
    public const string PRODUCTTYPE_Service = "S";

    /// <summary>Product type: online.</summary>
    public const string PRODUCTTYPE_Online = "O";

    private static readonly CCache<int, MProduct> s_cache = new(Table_Name, 40, 5); // 5 minutes
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProduct));

    private MProductDownload[]? m_downloads;
    private int? m_precision;

    /// <summary>The cached product, or <see langword="null"/>.</summary>
    public static MProduct? Get(IDictionary<string, object?> ctx, int mProductId) => Get(ctx, mProductId, null);

    /// <summary>The cached product, or <see langword="null"/>.</summary>
    public static MProduct? Get(IDictionary<string, object?> ctx, int mProductId, string? trxName)
    {
        if (mProductId <= 0)
        {
            return null;
        }

        var cached = s_cache.Get(mProductId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MProduct(ctx, mProductId, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mProductId, retValue);
        }

        return retValue;
    }

    /// <summary>The products matching a where clause.</summary>
    public static MProduct[] Get(IDictionary<string, object?> ctx, string? whereClause, string? trxName)
    {
        var list = new Query(ctx, Table_Name, whereClause, trxName)
            .SetClient_ID()
            .List<MProduct>();
        return [.. list];
    }

    /// <summary>The products with a UPC.</summary>
    public static List<MProduct> GetByUPC(IDictionary<string, object?> ctx, string? upc, string? trxName)
    {
        const string WhereClause = "UPC=?";
        return new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(upc)
            .SetClient_ID()
            .List<MProduct>();
    }

    /// <summary>The product of a resource, or <see langword="null"/>.</summary>
    public static MProduct? ForS_Resource_ID(IDictionary<string, object?> ctx, int sResourceId)
        => ForS_Resource_ID(ctx, sResourceId, null);

    /// <summary>The product of a resource, or <see langword="null"/>.</summary>
    public static MProduct? ForS_Resource_ID(IDictionary<string, object?> ctx, int sResourceId, string? trxName)
    {
        if (sResourceId <= 0)
        {
            return null;
        }

        // Try cache.
        if (trxName is null)
        {
            foreach (var p in s_cache.Values())
            {
                if (p.Get_ValueAsInt(p.GetColumnIndex("S_Resource_ID")) == sResourceId)
                {
                    return p;
                }
            }
        }

        // Load from DB.
        var product = new Query(ctx, Table_Name, COLUMNNAME_S_Resource_ID + "=?", trxName)
            .SetParameters(sResourceId)
            .First<MProduct>();
        if (product is not null && trxName is null)
        {
            s_cache.Put(product.Get_ValueAsInt(product.GetColumnIndex("M_Product_ID")), product);
        }

        return product;
    }

    /// <summary>Whether a product is stocked.</summary>
    public static bool IsProductStocked(IDictionary<string, object?> ctx, int mProductId)
    {
        var product = Get(ctx, mProductId);
        return product?.IsStockedProduct() == true;
    }

    /// <summary>Loads a product by ID.</summary>
    public MProduct(IDictionary<string, object?> ctx, int mProductId, string? trxName = null)
        : base(ctx, mProductId, trxName)
    {
        if (mProductId == 0)
        {
            ProductType = PRODUCTTYPE_Item; // I
            IsBOM = "N"; // N
            IsInvoicePrintDetails = "N";
            IsPickListPrintDetails = "N";
            IsPurchased = "Y"; // Y
            IsSold = "Y"; // Y
            IsStocked = "Y"; // Y
            IsSummary = "N";
            Set_ValueNoCheck("IsVerified", "N"); // N
            IsWebStoreFeatured = "N";
            IsSelfService = "Y";
            IsExcludeAutoDelivery = "N";
            Processing = "N"; // N
            LowLevel = 0;
        }
    }

    /// <summary>Creates a product from the current reader row.</summary>
    public MProduct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a product from an expense type.</summary>
    public MProduct(MExpenseType et)
        : this(et.GetCtx(), 0, et.Get_TrxName())
    {
        ProductType = PRODUCTTYPE_ExpenseType;
        SetExpenseType(et);
    }

    /// <summary>Creates a product from a resource and its type.</summary>
    public MProduct(MResource resource, MResourceType? resourceType)
        : this(resource.GetCtx(), 0, resource.Get_TrxName())
    {
        Set_ValueNoCheck("AD_Org_ID", resource.AD_Org_ID);
        ProductType = MASProductProductTypeResource;
        SetResource(resource);
        if (resourceType is not null)
        {
            SetResource(resourceType);
        }
    }

    /// <summary>Creates a product from an import record.</summary>
    public MProduct(X_I_Product impP)
        : this(impP.GetCtx(), 0, impP.Get_TrxName())
    {
        SetClientOrg(impP);
        Set_ValueNoCheck("UpdatedBy", impP.UpdatedBy);
        //
        Value = impP.Value;
        Name = impP.Name;
        Description = impP.Description;
        DocumentNote = impP.DocumentNote;
        Help = impP.Help;
        UPC = impP.UPC;
        SKU = impP.SKU;
        Set_ValueNoCheck("C_UOM_ID", impP.C_UOM_ID);
        Set_ValueNoCheck("M_Product_Category_ID", impP.M_Product_Category_ID);
        ProductType = impP.ProductType;
        ImageURL = impP.ImageURL;
        DescriptionURL = impP.DescriptionURL;
        Set_ValueNoCheck("M_Product_Class_ID", impP.M_Product_Class_ID);
        Set_ValueNoCheck("M_Product_Classification_ID", impP.M_Product_Classification_ID);
        Set_ValueNoCheck("M_Product_Group_ID", impP.M_Product_Group_ID);
    }

    private const string MASProductProductTypeResource = "R";

    /// <summary>Copies the fields of an expense type into this product, reporting whether anything changed.</summary>
    public bool SetExpenseType(MExpenseType parent)
    {
        var changed = false;
        if (!PRODUCTTYPE_ExpenseType.Equals(ProductType))
        {
            ProductType = PRODUCTTYPE_ExpenseType;
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("S_ExpenseType_ID"))
            != Get_ValueAsInt(GetColumnIndex("S_ExpenseType_ID")))
        {
            Set_ValueNoCheck("S_ExpenseType_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("S_ExpenseType_ID")));
            changed = true;
        }

        if ((parent.IsActive == "Y") != (IsActive == "Y"))
        {
            IsActive = parent.IsActive;
            changed = true;
        }

        //
        if (!(parent.Value ?? "").Equals(Value ?? ""))
        {
            Value = parent.Value;
            changed = true;
        }

        if (!(parent.Name ?? "").Equals(Name ?? ""))
        {
            Name = parent.Name;
            changed = true;
        }

        if ((parent.Description is null && Description is not null)
            || (parent.Description is not null && !parent.Description.Equals(Description)))
        {
            Description = parent.Description;
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("C_UOM_ID"))
            != Get_ValueAsInt(GetColumnIndex("C_UOM_ID")))
        {
            Set_ValueNoCheck("C_UOM_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("C_UOM_ID")));
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("M_Product_Category_ID"))
            != Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")))
        {
            Set_ValueNoCheck("M_Product_Category_ID",
                parent.Get_ValueAsInt(parent.GetColumnIndex("M_Product_Category_ID")));
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxCategory_ID"))
            != Get_ValueAsInt(GetColumnIndex("C_TaxCategory_ID")))
        {
            Set_ValueNoCheck("C_TaxCategory_ID",
                parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxCategory_ID")));
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxType_ID"))
            != Get_ValueAsInt(GetColumnIndex("C_TaxType_ID")))
        {
            Set_ValueNoCheck("C_TaxType_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxType_ID")));
            changed = true;
        }

        //
        return changed;
    }

    /// <summary>Copies the fields of a resource into this product, reporting whether anything changed.</summary>
    public bool SetResource(MResource parent)
    {
        var changed = false;
        if (!MASProductProductTypeResource.Equals(ProductType))
        {
            ProductType = MASProductProductTypeResource;
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("S_Resource_ID"))
            != Get_ValueAsInt(GetColumnIndex("S_Resource_ID")))
        {
            Set_ValueNoCheck("S_Resource_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("S_Resource_ID")));
            changed = true;
        }

        if ((parent.IsActive == "Y") != (IsActive == "Y"))
        {
            IsActive = parent.IsActive;
            changed = true;
        }

        //
        if (!(parent.Value ?? "").Equals(Value ?? ""))
        {
            Value = parent.Value;
            changed = true;
        }

        if (!(parent.Name ?? "").Equals(Name ?? ""))
        {
            Name = parent.Name;
            changed = true;
        }

        if ((parent.Description is null && Description is not null)
            || (parent.Description is not null && !parent.Description.Equals(Description)))
        {
            Description = parent.Description;
            changed = true;
        }

        //
        return changed;
    }

    /// <summary>Copies the fields of a resource type into this product, reporting whether anything changed.</summary>
    public bool SetResource(MResourceType parent)
    {
        var changed = false;
        if (PRODUCTTYPE_Resource.Equals(ProductType))
        {
            ProductType = PRODUCTTYPE_Resource;
            changed = true;
        }

        //
        if (parent.Get_ValueAsInt(parent.GetColumnIndex("C_UOM_ID"))
            != Get_ValueAsInt(GetColumnIndex("C_UOM_ID")))
        {
            Set_ValueNoCheck("C_UOM_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("C_UOM_ID")));
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("M_Product_Category_ID"))
            != Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")))
        {
            Set_ValueNoCheck("M_Product_Category_ID",
                parent.Get_ValueAsInt(parent.GetColumnIndex("M_Product_Category_ID")));
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxCategory_ID"))
            != Get_ValueAsInt(GetColumnIndex("C_TaxCategory_ID")))
        {
            Set_ValueNoCheck("C_TaxCategory_ID",
                parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxCategory_ID")));
            changed = true;
        }

        if (parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxType_ID"))
            != Get_ValueAsInt(GetColumnIndex("C_TaxType_ID")))
        {
            Set_ValueNoCheck("C_TaxType_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("C_TaxType_ID")));
            changed = true;
        }

        //
        return changed;
    }

    /// <summary>Sets the verified flag (cross-instance write helper).</summary>
    public void SetIsVerified(bool isVerified) => Set_ValueNoCheck("IsVerified", isVerified ? "Y" : "N");

    /// <summary>Sets the resource id (cross-instance write helper).</summary>
    public void SetS_Resource_ID(int sResourceId) => Set_ValueNoCheck("S_Resource_ID", sResourceId);

    /// <summary>The UOM precision of the product, or 0 for "EA".</summary>
    public int GetUOMPrecision()
    {
        if (m_precision is null)
        {
            var cUomId = Get_ValueAsInt(GetColumnIndex("C_UOM_ID"));
            if (cUomId == 0)
            {
                return 0; // EA
            }

            m_precision = MUOM.GetPrecision(GetCtx(), cUomId);
        }

        return m_precision.Value;
    }

    /// <summary>The asset group of the product category.</summary>
    public int GetA_Asset_Group_ID()
    {
        var pc = MProductCategory.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")),
            Get_TrxName());
        return pc?.Get_ValueAsInt(pc.GetColumnIndex("A_Asset_Group_ID")) ?? 0;
    }

    /// <summary>Whether an asset is created for the product.</summary>
    public bool IsCreateAsset() => GetA_Asset_Group_ID() != 0;

    /// <summary>The attribute set of the product, or <see langword="null"/>.</summary>
    public MAttributeSet? GetAttributeSet()
        => Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")) != 0
            ? MAttributeSet.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")), Get_TrxName())
            : null;

    /// <summary>Whether the product uses instance attributes.</summary>
    public bool IsInstanceAttribute()
    {
        if (Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")) == 0)
        {
            return false;
        }

        var mas = MAttributeSet.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")),
            Get_TrxName());
        return mas?.IsInstanceAttribute == "Y";
    }

    /// <summary>Whether the asset group defines one asset per UOM.</summary>
    public bool IsOneAssetPerUOM()
    {
        var pc = MProductCategory.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")));
        var assetGroupId = pc?.Get_ValueAsInt(pc.GetColumnIndex("A_Asset_Group_ID")) ?? 0;
        if (assetGroupId == 0)
        {
            return false;
        }

        var assetGroup = MTable.Get(GetCtx(), "A_Asset_Group")?.GetPO(assetGroupId, Get_TrxName());
        return assetGroup?.Get_ValueAsBool(assetGroup.GetColumnIndex("IsOneAssetPerUOM")) ?? false;
    }

    /// <summary>Whether the product is an item.</summary>
    public bool IsItem() => PRODUCTTYPE_Item.Equals(ProductType);

    /// <summary>Whether the product is stocked (an item with the stocked flag).</summary>
    public bool IsStockedProduct() => IsStocked == "Y" && IsItem();

    /// <summary>Whether the product is a service.</summary>
    public bool IsService() => !IsItem();

    /// <summary>The UOM symbol, or "".</summary>
    public string GetUOMSymbol()
    {
        var cUomId = Get_ValueAsInt(GetColumnIndex("C_UOM_ID"));
        return cUomId == 0 ? "" : MUOM.Get(GetCtx(), cUomId).UOMSymbol ?? "";
    }

    /// <summary>The active downloads of the product.</summary>
    public MProductDownload[] GetProductDownloads(bool requery)
    {
        if (m_downloads is not null && !requery)
        {
            return m_downloads;
        }

        //
        var list = new Query(GetCtx(), I_M_ProductDownload.Table_Name, "M_Product_ID=?", Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_M_ProductDownload.COLUMNNAME_Name)
            .SetParameters(GetID())
            .List<MProductDownload>();
        m_downloads = [.. list];
        return m_downloads;
    }

    /// <summary>Whether the product has downloads.</summary>
    public bool HasDownloads() => GetProductDownloads(false).Length > 0;

    /// <inheritdoc />
    public override string ToString() => "MProduct[" + GetID() + "-" + Value + "]";
}

/// <summary>
/// Product master — part B (lifecycle hooks, attribute instances, costing levels).
/// Port of <c>org.compiere.model.MProduct</c>.
/// </summary>
public partial class MProduct
{
    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Check storage.
        if (!newRecord
            && ((Is_ValueChanged("IsActive") && IsActive != "Y") // now not active
                || (Is_ValueChanged("IsStocked") && IsStocked != "Y") // now not stocked
                || (Is_ValueChanged("ProductType") // from item
                    && PRODUCTTYPE_Item.Equals(Get_ValueOld("ProductType")))))
        {
            var storages = MStorage.GetOfProduct(GetCtx(), GetID(), Get_TrxName());
            decimal onHand = 0m;
            decimal ordered = 0m;
            decimal reserved = 0m;
            foreach (var storage in storages)
            {
                onHand += storage.QtyOnHand ?? 0m;
                ordered += storage.QtyOrdered ?? 0m;
                reserved += storage.QtyReserved ?? 0m;
            }

            var errMsg = "";
            if (onHand != 0m)
            {
                errMsg = "@QtyOnHand@ = " + onHand;
            }

            if (ordered != 0m)
            {
                errMsg += " - @QtyOrdered@ = " + ordered;
            }

            if (reserved != 0m)
            {
                errMsg += " - @QtyReserved@" + reserved;
            }

            if (errMsg.Length > 0)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), errMsg));
                return false;
            }
        }

        // Check if UOM has been changed: disallow when the product has inventory or cost.
        if (!newRecord && Is_ValueChanged("C_UOM_ID") && HasInventoryOrCost())
        {
            Log.SaveError("Error", Msg.GetMsg(GetCtx(), "SaveUomError"));
            return false;
        }

        // Reset stocked if not item (AZ Goodwill: bug fix isStocked always returns false).
        if (!PRODUCTTYPE_Item.Equals(ProductType))
        {
            Set_ValueNoCheck("IsStocked", "N");
        }

        // UOM reset.
        if (m_precision is not null && Is_ValueChanged("C_UOM_ID"))
        {
            m_precision = null;
        }

        var attributeSetId = Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID"));
        if (attributeSetId > 0)
        {
            var attributeSet = MAttributeSet.Get(GetCtx(), attributeSetId, Get_TrxName());
            if (attributeSet is not null
                && attributeSet.IsInstanceAttribute != "Y"
                && attributeSet.IsMandatoryAlways()
                && Get_ValueAsInt(GetColumnIndex("M_AttributeSetInstance_ID")) == 0)
            {
                throw new AdempiereException("@M_AttributeSetInstance_ID@ @FillMandatory@ @M_AttributeSetInstance_ID@ : "
                                             + attributeSet.Name);
            }
        }

        // AttributeSetInstance reset.
        if (Is_ValueChanged(COLUMNNAME_M_AttributeSet_ID))
        {
            var asi = new MAttributeSetInstance(GetCtx(),
                Get_ValueAsInt(GetColumnIndex("M_AttributeSetInstance_ID")), Get_TrxName());
            Set_ValueNoCheck("M_AttributeSetInstance_ID", 0);
            // Delete the old attribute-set instance.
            try
            {
                asi.DeleteEx(true, Get_TrxName());
            }
            catch (AdempiereException ex)
            {
                Log.SaveError("Error", "Error deleting the AttributeSetInstance");
                _ = ex;
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether the product has inventory transactions or cost details.</summary>
    protected bool HasInventoryOrCost()
    {
        // Check if it has transactions.
        var hasTrx = new Query(GetCtx(), "M_Transaction",
                "M_Product_ID=?", Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(GetID())
            .Match();
        if (hasTrx)
        {
            return true;
        }

        // Check if it has costs.
        return new Query(GetCtx(), I_M_CostDetail.Table_Name,
                I_M_CostDetail.COLUMNNAME_M_Product_ID + "=?", Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(GetID())
            .Match();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        // Value/name change in account.
        if (!newRecord && (Is_ValueChanged("Value") || Is_ValueChanged("Name")))
        {
            MAccount.UpdateValueDescription(GetCtx(),
                "M_Product_ID=" + Get_ValueAsInt(GetColumnIndex("M_Product_ID")), Get_TrxName());
        }

        // Name/description change in asset (MAsset.setValueNameDescription).
        if (!newRecord && (Is_ValueChanged("Name") || Is_ValueChanged("Description")))
        {
            var sql = "UPDATE A_Asset a "
                      + "SET (Name, Description)="
                      + "(SELECT SUBSTR((SELECT bp.Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=a.C_BPartner_ID) || ' - ' || p.Name,1,60), p.Description "
                      + "FROM M_Product p "
                      + "WHERE p.M_Product_ID=a.M_Product_ID) "
                      + "WHERE IsActive='Y'"
                      // + " AND GuaranteeDate > SysDate"
                      + "  AND M_Product_ID=" + Get_ValueAsInt(GetColumnIndex("M_Product_ID"));
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            Log.Fine("Asset Description updated #" + no);
        }

        // New - accounting, tree, old costing.
        if (newRecord)
        {
            Insert_Accounting("M_Product_Acct", "M_Product_Category_Acct",
                "p.M_Product_Category_ID=" + Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")));
            // Yamel Senih: insert_Tree(X_AD_Tree.TREETYPE_Product) moved to PO.
            //
            var mass = MAcctSchema.GetClientAcctSchema(GetCtx(), AD_Client_ID, Get_TrxName());
            foreach (var as_ in mass)
            {
                // Old.
                var pcOld = new MProductCosting(this, as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")));
                pcOld.SaveEx();
            }
        }

        // New costing.
        if (newRecord || Is_ValueChanged("M_Product_Category_ID"))
        {
            MCost.Create(this);
        }
        return success;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        if (PRODUCTTYPE_Resource.Equals(ProductType) && Get_ValueAsInt(GetColumnIndex("S_Resource_ID")) > 0)
        {
            throw new AdempiereException("@S_Resource_ID@<>0");
        }

        // Check storage.
        if (IsStockedProduct() || PRODUCTTYPE_Item.Equals(ProductType))
        {
            var storages = MStorage.GetOfProduct(GetCtx(), GetID(), Get_TrxName());
            decimal onHand = 0m;
            decimal ordered = 0m;
            decimal reserved = 0m;
            foreach (var storage in storages)
            {
                onHand += storage.QtyOnHand ?? 0m;
                // Upstream bug preserved: Ordered and Reserved accumulate from OnHand.
                ordered = onHand + (storage.QtyOrdered ?? 0m);
                reserved = onHand + (storage.QtyReserved ?? 0m);
            }

            var errMsg = "";
            if (onHand != 0m)
            {
                errMsg = "@QtyOnHand@ = " + onHand;
            }

            if (ordered != 0m)
            {
                errMsg += " - @QtyOrdered@ = " + ordered;
            }

            if (reserved != 0m)
            {
                errMsg += " - @QtyReserved@" + reserved;
            }

            if (errMsg.Length > 0)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), errMsg));
                return false;
            }
        }

        // Delete costing.
        var costings = MProductCosting.GetOfProduct(GetCtx(), GetID(), Get_TrxName());
        foreach (var costing in costings)
        {
            costing.Delete(true, Get_TrxName());
        }

        MCost.Delete(this);

        // @Trifon: delete product UOM conversions.
        const string WhereClause = COLUMNNAME_M_Product_ID + "=?";
        var conversions = new Query(GetCtx(), I_C_UOM_Conversion.Table_Name, WhereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetID())
            .SetOnlyActiveRecords(false)
            .List<MUOMConversion>();
        foreach (var conversion in conversions)
        {
            conversion.DeleteEx(true, Get_TrxName());
        }

        // @Trifon: delete product downloads.
        var downloads = new Query(GetCtx(), I_M_ProductDownload.Table_Name, WhereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetID())
            .SetOnlyActiveRecords(false)
            .List<MProductDownload>();
        foreach (var download in downloads)
        {
            download.DeleteEx(true, Get_TrxName());
        }

        // @Trifon: delete product memos.
        var memos = new Query(GetCtx(), I_AD_Memo.Table_Name, WhereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetID())
            .SetOnlyActiveRecords(false)
            .List<MMemo>();
        foreach (var memo in memos)
        {
            memo.DeleteEx(true, Get_TrxName());
        }

        //
        return Delete_Accounting("M_Product_Acct");
    }

    /// <summary>The instance attribute of the product's attribute-set instance, or <see langword="null"/>.</summary>
    public MAttributeInstance? GetAttributeInstance(string? name, string? trxName)
    {
        MAttributeInstance? instance;
        var table = MTable.Get(Env.GetCtx(), "M_Attribute");
        var attribute = table?.GetPO("Name = ?", [name], trxName) as MAttribute;
        if (attribute is null)
        {
            return null;
        }

        table = MTable.Get(Env.GetCtx(), "M_AttributeInstance");
        instance = table?.GetPO(
            I_M_AttributeInstance.COLUMNNAME_M_AttributeSetInstance_ID + "=?"
            + " and " + I_M_AttributeInstance.COLUMNNAME_M_Attribute_ID + "=?",
            [Get_ValueAsInt(GetColumnIndex("M_AttributeSetInstance_ID")),
                attribute.Get_ValueAsInt(attribute.GetColumnIndex("M_Attribute_ID"))],
            trxName) as MAttributeInstance;
        return instance;
    }

    /// <summary>The material-management policy of the product's category or client.</summary>
    public string? GetMMPolicy()
    {
        var pc = MProductCategory.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")),
            Get_TrxName());
        var mmPolicy = pc?.MMPolicy;
        if (string.IsNullOrEmpty(mmPolicy))
        {
            // Documented substitution: MClient exposes no getMMPolicy(); the client column is read directly.
            var client = MClient.Get(GetCtx());
            mmPolicy = client.Get_ValueAsString(client.GetColumnIndex("MMPolicy"));
        }

        return mmPolicy;
    }

    /// <summary>The costing level of the product for a schema.</summary>
    public string? GetCostingLevel(MAcctSchema as_)
    {
        var pca = MProductCategoryAcct.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")),
            as_.GetID(), Get_TrxName());
        string? costingLevel = null;

        if (pca is not null)
        {
            costingLevel = pca.CostingLevel;
            if (costingLevel is null)
            {
                costingLevel = as_.CostingLevel;
            }
        }

        return costingLevel;
    }

    /// <summary>The costing level of the product for a schema and organization.</summary>
    public string? GetCostingLevel(MAcctSchema as_, int adOrgId)
    {
        var pca = MProductCategoryAcct.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")),
            as_.GetID(), adOrgId, Get_TrxName());
        if (pca is null)
        {
            return GetCostingLevel(as_);
        }

        var costingLevel = pca.CostingLevel;
        if (costingLevel is null)
        {
            costingLevel = as_.CostingLevel;
        }

        return costingLevel;
    }

    /// <summary>The costing method of the product for a schema.</summary>
    public string? GetCostingMethod(MAcctSchema accountSchema)
    {
        var pca = MProductCategoryAcct.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")),
            accountSchema.GetID(), Get_TrxName());
        var costingMethod = pca?.CostingMethod;
        if (costingMethod is null)
        {
            costingMethod = accountSchema.CostingMethod;
        }

        return costingMethod;
    }

    /// <summary>The costing method of the product for a schema and organization.</summary>
    public string? GetCostingMethod(MAcctSchema assetSchema, int adOrgId)
    {
        var pca = MProductCategoryAcct.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")),
            assetSchema.GetID(), adOrgId, Get_TrxName());
        var costingMethod = pca?.CostingMethod;
        if (costingMethod is null)
        {
            costingMethod = assetSchema.CostingMethod;
        }

        return costingMethod;
    }

    /// <summary>The attribute-set instance from the context, or <see langword="null"/>.</summary>
    public int? GetEnvAttributeSetInstance(IDictionary<string, object?> ctx, int windowNo)
    {
        var mAttributeSetInstanceId = 0;

        // Set attribute instance from the context.
        mAttributeSetInstanceId = Env.GetContextAsInt(ctx, windowNo + "|M_AttributeSetInstance_ID");
        // Get model and check if it has a product attribute instance.
        if (Get_ValueAsInt(GetColumnIndex("M_AttributeSetInstance_ID")) > 0)
        {
            // If the product has a product instance associated with it, use it regardless of the context.
            // Product attributes and instance attributes are exclusive.
            mAttributeSetInstanceId = Get_ValueAsInt(GetColumnIndex("M_AttributeSetInstance_ID"));
        }
        else if (Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")) > 0 && mAttributeSetInstanceId > 0)
        {
            // Check compatibility of the instance with the product - they have to use the same set.
            var masi = MAttributeSetInstance.Get(Env.GetCtx(), mAttributeSetInstanceId,
                Get_ValueAsInt(GetColumnIndex("M_Product_ID")));
            if (masi is null
                || masi.Get_ValueAsInt(masi.GetColumnIndex("M_AttributeSet_ID"))
                != Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")))
            {
                mAttributeSetInstanceId = 0;
            }
        }

        return mAttributeSetInstanceId != 0 ? mAttributeSetInstanceId : null;
    }
}
