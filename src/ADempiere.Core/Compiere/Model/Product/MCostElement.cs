using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Cost element (material, overhead, resource, …) and its costing method.
/// Port of <c>org.compiere.model.MCostElement</c>.
/// </summary>
/// <remarks>
/// The <c>COSTELEMENTTYPE_*</c> and <c>COSTINGMETHOD_*</c> reference-list constants are declared here with the Java values.
/// </remarks>
public class MCostElement : X_M_CostElement
{
    /// <summary>Cost element type: material.</summary>
    public const string COSTELEMENTTYPE_Material = "M";

    /// <summary>Cost element type: overhead.</summary>
    public const string COSTELEMENTTYPE_Overhead = "O";

    /// <summary>Cost element type: burden/material overhead.</summary>
    public const string COSTELEMENTTYPE_BurdenMOverhead = "B";

    /// <summary>Cost element type: outside processing.</summary>
    public const string COSTELEMENTTYPE_OutsideProcessing = "X";

    /// <summary>Cost element type: resource.</summary>
    public const string COSTELEMENTTYPE_Resource = "R";

    /// <summary>Cost element type: landed cost.</summary>
    public const string COSTELEMENTTYPE_LandedCost = "L";

    /// <summary>The cost-element-type reference id.</summary>
    public const int COSTELEMENTTYPE_AD_Reference_ID = 338;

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

    private static readonly CCache<int, MCostElement> s_cache = new("M_CostElement", 20);
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCostElement));

    /// <summary>The default cost elements for an object, creating the material element when needed.</summary>
    public static List<MCostElement> GetDefaultElements(PO po)
    {
        //
        const string WhereClause = "IsDefault=?";
        var elements = new Query(po.GetCtx(), Table_Name, WhereClause, po.Get_TrxName())
            .SetParameters("Y")
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy("AD_Org_ID DESC")
            .List<MCostElement>();

        if (elements.Count > 0)
        {
            return elements;
        }

        var costElement = GetByMaterialCostElementType(po);

        if (costElement is not null)
        {
            if (costElement.IsActive != "Y")
            {
                costElement.IsActive = "Y";
                costElement.SaveEx();
            }
        }
        else
        {
            // Create new.
            costElement = new MCostElement(po.GetCtx(), 0, po.Get_TrxName());
            costElement.SetClientOrg(po.GetAD_Client_ID(), 0);
            costElement.Name = "Material";
            costElement.IsDefault = "Y";
            costElement.IsActive = "Y";
            costElement.CostElementType = COSTELEMENTTYPE_Material;
            costElement.SaveEx();
        }

        elements = [costElement];
        //
        return elements;
    }

    /// <summary>The material cost element, or <see langword="null"/>.</summary>
    public static MCostElement? GetByMaterialCostElementType(PO po)
        => new Query(po.GetCtx(), Table_Name, "CostElementType=?", po.Get_TrxName())
            .SetParameters(COSTELEMENTTYPE_Material)
            .SetClient_ID()
            .SetOrderBy("M_CostElement_ID ,IsDefault, AD_Org_ID DESC")
            .First<MCostElement>();

    /// <summary>The active cost elements of the client, ordered by creation.</summary>
    public static List<MCostElement> GetCostElement(IDictionary<string, object?> ctx, string? trxName)
        => new Query(ctx, Table_Name, null, trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_Created)
            .List<MCostElement>();

    /// <summary>The material cost element of an object, creating it when missing.</summary>
    public static MCostElement GetMaterialCostElement(PO po)
    {
        var costElement = GetByMaterialCostElementType(po);
        if (costElement is not null)
        {
            return costElement;
        }

        // Create new.
        costElement = new MCostElement(po.GetCtx(), 0, po.Get_TrxName());
        costElement.SetClientOrg(po.GetAD_Client_ID(), 0);
        var name = MRefList.GetListName(po.GetCtx(), COSTELEMENTTYPE_AD_Reference_ID, COSTELEMENTTYPE_Material);
        if (string.IsNullOrEmpty(name))
        {
            name = COSTELEMENTTYPE_Material;
        }

        costElement.Name = name;
        costElement.CostElementType = COSTELEMENTTYPE_Material;
        costElement.SaveEx();
        return costElement;
    }

    /// <summary>The cached cost element.</summary>
    public static MCostElement Get(IDictionary<string, object?> ctx, int mCostElementId)
    {
        var cached = s_cache.Get(mCostElementId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MCostElement(ctx, mCostElementId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mCostElementId, retValue);
        }

        return retValue;
    }

    /// <summary>The cost elements of the client with org zero (deprecated in Java).</summary>
    [Obsolete("Use GetCostElement")]
    public static MCostElement[] GetElements(IDictionary<string, object?> ctx, string? trxName)
    {
        const int AdOrgId = 0; // org is always zero - see BeforeSave.
        const string WhereClause = "AD_Client_ID = ? AND AD_Org_ID=?";
        var list = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(Env.GetAD_Client_ID(ctx), AdOrgId)
            .List<MCostElement>();
        return [.. list];
    }

    /// <summary>Loads a cost element by ID.</summary>
    public MCostElement(IDictionary<string, object?> ctx, int mCostElementId, string? trxName = null)
        : base(ctx, mCostElementId, trxName)
    {
        if (mCostElementId == 0)
        {
            CostElementType = COSTELEMENTTYPE_Material;
            IsCalculated = "N";
        }
    }

    /// <summary>Creates a cost element from the current reader row.</summary>
    public MCostElement(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Check unique costing method.
        if ((COSTELEMENTTYPE_Material.Equals(CostElementType)
             || COSTELEMENTTYPE_OutsideProcessing.Equals(CostElementType))
            && (newRecord || Is_ValueChanged(COLUMNNAME_CostingMethod)))
        {
            var sql = "SELECT  COALESCE(MAX(M_CostElement_ID),0) FROM M_CostElement "
                      + "WHERE AD_Client_ID=? AND CostingMethod=? AND CostElementType=?";
            var id = DB.GetSQLValue(Get_TrxName(), sql, AD_Client_ID, CostingMethod, CostElementType);
            if (id > 0 && id != GetID())
            {
                s_log.SaveError("AlreadyExists", Msg.GetElement(GetCtx(), "CostingMethod"));
                return false;
            }
        }

        // Maintain calculated (commented out upstream).
        // if (COSTELEMENTTYPE_Material.equals(getCostElementType())) { ... }

        if (AD_Org_ID != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        var cm = CostingMethod;
        if (cm is null || !COSTELEMENTTYPE_Material.Equals(CostElementType))
        {
            return true;
        }

        // Costing methods on AS level.
        var ass = MAcctSchema.GetClientAcctSchema(GetCtx(), AD_Client_ID);
        foreach (var as_ in ass)
        {
            if (as_.CostingMethod?.Equals(cm) == true)
            {
                s_log.SaveError("CannotDeleteUsed", Msg.GetElement(GetCtx(), "C_AcctSchema_ID")
                                                  + " - " + as_.Name);
                return false;
            }
        }

        // Costing methods on PC level.
        const string WhereClause = "CostingMethod=?";
        var retValue = new Query(GetCtx(), I_M_Product_Category_Acct.Table_Name, WhereClause, null)
            .SetParameters(cm)
            .SetClient_ID()
            .First<MProductCategoryAcct>();
        var mProductCategoryId = retValue?.Get_ValueAsInt(retValue.GetColumnIndex("M_Product_Category_ID")) ?? 0;
        if (mProductCategoryId != 0)
        {
            s_log.SaveError("CannotDeleteUsed", Msg.GetElement(GetCtx(), "M_Product_Category_ID")
                                              + " (ID=" + mProductCategoryId + ")");
            return false;
        }

        return true;
    }

    /// <summary>Whether this element defines a costing method.</summary>
    public bool IsCostingMethod() => COSTELEMENTTYPE_Material.Equals(CostElementType) && CostingMethod is not null;

    /// <summary>Whether the costing method is average invoice.</summary>
    public bool IsAverageInvoice()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_AverageInvoice)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is average PO.</summary>
    public bool IsAveragePO()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_AveragePO)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is FIFO.</summary>
    public bool IsFifo()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_Fifo)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is last invoice.</summary>
    public bool IsLastInvoice()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_LastInvoice)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is last PO price.</summary>
    public bool IsLastPOPrice()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_LastPOPrice)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is LIFO.</summary>
    public bool IsLifo()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_Lifo)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is standard costing.</summary>
    public bool IsStandardCosting()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_StandardCosting)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <summary>Whether the costing method is user defined.</summary>
    public bool IsUserDefined()
        => CostingMethod is not null && CostingMethod.Equals(COSTINGMETHOD_UserDefined)
            && COSTELEMENTTYPE_Material.Equals(CostElementType);

    /// <inheritdoc />
    public override string ToString()
        => "MCostElement[" + GetID() + "-" + Name + ",Type=" + CostElementType + ",Method=" + CostingMethod + "]";
}
