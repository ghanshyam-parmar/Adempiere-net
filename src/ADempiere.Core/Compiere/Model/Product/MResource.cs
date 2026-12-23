using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Manufacturing/business resource, backed by a generated product.
/// Port of <c>org.compiere.model.MResource</c>.
/// </summary>
public class MResource : X_S_Resource
{
    /// <summary>Manufacturing resource type: plant.</summary>
    public const string MANUFACTURINGRESOURCETYPE_Plant = "P";

    private static readonly CCache<int, MResource> s_cache = new(Table_Name, 20);

    private MResourceType? m_resourceType;
    private MProduct? m_product;

    /// <summary>The default plant resource of a warehouse, or <see langword="null"/>.</summary>
    public static MResource? GetDefaultPlant(MWarehouse warehouse)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause
            .Append(COLUMNNAME_IsManufacturingResource).Append("=? AND ")
            .Append(COLUMNNAME_ManufacturingResourceType).Append("= ? AND ")
            .Append(COLUMNNAME_M_Warehouse_ID).Append(" = ? ");
        return new Query(warehouse.GetCtx(), Table_Name, whereClause.ToString(), warehouse.Get_TrxName())
            .SetClient_ID()
            .SetParameters("Y", MANUFACTURINGRESOURCETYPE_Plant,
                warehouse.Get_ValueAsInt(warehouse.GetColumnIndex("M_Warehouse_ID")))
            .First<MResource>();
    }

    /// <summary>The cached resource, or <see langword="null"/>.</summary>
    public static MResource? Get(IDictionary<string, object?> ctx, int sResourceId)
    {
        if (sResourceId <= 0)
        {
            return null;
        }

        var cached = s_cache.Get(sResourceId);
        if (cached is null)
        {
            cached = new MResource(ctx, sResourceId, null);
            if (cached.GetID() == sResourceId)
            {
                s_cache.Put(sResourceId, cached);
            }
        }

        return cached;
    }

    /// <summary>Loads a resource by ID.</summary>
    public MResource(IDictionary<string, object?> ctx, int sResourceId, string? trxName = null)
        : base(ctx, sResourceId, trxName)
    {
    }

    /// <summary>Creates a resource from the current reader row.</summary>
    public MResource(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The resource type of the resource, or <see langword="null"/>.</summary>
    public MResourceType? GetResourceType()
    {
        var resourceTypeId = Get_ValueAsInt(GetColumnIndex("S_ResourceType_ID"));
        // Use cache if we are outside a transaction.
        if (Get_TrxName() is null && resourceTypeId > 0)
        {
            return MResourceType.Get(GetCtx(), resourceTypeId);
        }

        //
        if (m_resourceType is null && resourceTypeId != 0)
        {
            m_resourceType = new MResourceType(GetCtx(), resourceTypeId, Get_TrxName());
        }

        return m_resourceType;
    }

    /// <summary>The product of the resource, or <see langword="null"/>.</summary>
    public MProduct? GetProduct()
    {
        if (m_product is null)
        {
            m_product = MProduct.ForS_Resource_ID(GetCtx(), Get_ValueAsInt(GetColumnIndex("S_Resource_ID")),
                Get_TrxName());
        }
        else
        {
            m_product.Set_TrxName(Get_TrxName());
        }

        return m_product;
    }

    /// <summary>The UOM of the resource's product.</summary>
    public int GetC_UOM_ID() => GetProduct()!.Get_ValueAsInt(GetProduct()!.GetColumnIndex("C_UOM_ID"));

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord)
        {
            if (string.IsNullOrEmpty(Value))
            {
                Value = Name;
            }

            m_product = new MProduct(this, GetResourceType());
            m_product.SaveEx(Get_TrxName());
        }

        //
        // Validate manufacturing resource.
        if (IsManufacturingResource == "Y"
            && MANUFACTURINGRESOURCETYPE_Plant.Equals(ManufacturingResourceType)
            && Get_ValueAsInt(GetColumnIndex("PlanningHorizon")) <= 0)
        {
            throw new AdempiereException("@" + COLUMNNAME_PlanningHorizon + "@ <= @0@ !");
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        var prod = GetProduct();
        if (prod is not null && prod.SetResource(this))
        {
            prod.SaveEx(Get_TrxName());
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        // Delete product.
        var product = GetProduct();
        if (product is not null && product.Get_ValueAsInt(product.GetColumnIndex("M_Product_ID")) > 0)
        {
            product.SetS_Resource_ID(0); // unlink resource
            product.DeleteEx(true, Get_TrxName());
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MResource[" + GetID() + ", Value=" + Value + ", Name=" + Name + "]";
}
