using System.Reflection;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Immutable cost dimension: the tuple (client, organization, warehouse, product, attribute set instance, cost type,
/// accounting schema, cost element) that identifies a cost record, normalized to the product's costing level.
/// Port of <c>org.adempiere.engine.CostDimension</c> (386 lines).
/// </summary>
/// <remarks>
/// <para>Java → C# substitutions for this file:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/> to <see cref="object"/>; <c>Env.getCtx()</c> → <see cref="Env.GetCtx"/>.</description></item>
/// <item><description><c>org.compiere.model.MTransaction</c> is not ported; the generated
/// <see cref="X_M_Transaction"/> is used instead (it exposes every column the two <c>isSameCostDimension</c> methods
/// read).</description></item>
/// <item><description><c>MProduct.get(ctx, id)</c> returns a nullable product in this port; a missing product leaves the
/// dimension incomplete exactly like Java's "incomplete specified dimension [SKIP]" branch. The null-forgiving operator
/// is used where Java would throw a <c>NullPointerException</c> instead.</description></item>
/// <item><description><c>Class&lt;?&gt;</c> → <see cref="Type"/> in <see cref="ToQuery(Type, string)"/>; the Java
/// reflection read <c>clazz.getField("Table_Name").get(null)</c> is reproduced with
/// <see cref="Type.GetField(string, BindingFlags)"/>, and any reflection failure is wrapped in an
/// <see cref="AdempiereException"/> as in Java. The port's <see cref="MTable"/> accessor returns a nullable table, so the
/// optional <c>M_CostType_ID</c> condition is skipped when the table cannot be resolved (Java would throw a
/// <c>NullPointerException</c>). <c>Object[] params</c> → <c>object?[]?</c>.</description></item>
/// <item><description><c>Query.setParameters</c> → <see cref="Query.SetParameters"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>ArrayList&lt;Object&gt;</c> → <see cref="List{T}"/> of
/// <see cref="object"/>.</description></item>
/// <item><description>Java overrides <c>Object.clone()</c>; .NET has no <c>Clone</c> member to override, so the same body
/// is provided as a plain protected helper of the same name instead of a language override.</description></item>
/// <item><description>The copy constructor does not copy <c>S_Resource_ID</c> in Java either (it is only assigned by
/// <c>updateForProduct</c>, which the copy constructor does not call); the asymmetry is preserved.</description></item>
/// <item><description>The generated <c>I_*</c> column-name constants of the <c>org.adempiere.core.domains.models</c>
/// interfaces are used unchanged for the where clause.</description></item>
/// </list>
/// </remarks>
public class CostDimension
{
    /// <summary>Wildcard value used for a dimension part that must not filter the query.</summary>
    public const int ANY = -10;

    private int AD_Client_ID;
    private int AD_Org_ID;
    private int M_Warehouse_ID;
    private int M_Product_ID;
    private int S_Resource_ID;
    private int M_AttributeSetInstance_ID;
    private int M_CostType_ID;
    private int C_AcctSchema_ID;
    private int M_CostElement_ID;

    /// <summary>
    /// Creates a cost dimension for a product and accounting schema, then normalizes it to the product's costing level.
    /// </summary>
    /// <remarks>The product may be <see langword="null"/>; in that case, and when it cannot be loaded by id, the
    /// dimension is left as specified (Java's "incomplete specified dimension [SKIP]").</remarks>
    /// <param name="product">Product, or <see langword="null"/> to leave the product part as <see cref="ANY"/> (Java's
    /// incomplete-dimension skip).</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mAsiId">Attribute set instance.</param>
    /// <param name="mCostElementId">Cost element.</param>
    public CostDimension(MProduct? product, MAcctSchema as_, int mCostTypeId, int adOrgId, int mWarehouseId,
        int mAsiId, int mCostElementId)
    {
        AD_Client_ID = as_.GetAD_Client_ID();
        AD_Org_ID = adOrgId;
        M_Warehouse_ID = mWarehouseId;
        M_Product_ID = product is not null ? product.GetID() : ANY;
        M_AttributeSetInstance_ID = mAsiId;
        M_CostType_ID = mCostTypeId;
        C_AcctSchema_ID = as_.GetID();
        M_CostElement_ID = mCostElementId;
        UpdateForProduct(product, as_);
    }

    /// <summary>Creates a cost dimension from raw ids and normalizes it to the product's costing level.</summary>
    /// <param name="clientId">Client.</param>
    /// <param name="orgId">Organization.</param>
    /// <param name="warehouseId">Warehouse.</param>
    /// <param name="productId">Product.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="acctSchemaId">Accounting schema.</param>
    /// <param name="costElementId">Cost element.</param>
    public CostDimension(int clientId, int orgId, int warehouseId, int productId, int attributeSetInstanceId,
        int costTypeId, int acctSchemaId, int costElementId)
    {
        AD_Client_ID = clientId;
        AD_Org_ID = orgId;
        M_Warehouse_ID = warehouseId;
        M_Product_ID = productId;
        M_AttributeSetInstance_ID = attributeSetInstanceId;
        M_CostType_ID = costTypeId;
        C_AcctSchema_ID = acctSchemaId;
        M_CostElement_ID = costElementId;
        //
        UpdateForProduct(null, null);
    }

    /// <summary>Copy constructor.</summary>
    /// <remarks><c>S_Resource_ID</c> is not copied, matching Java (only <c>updateForProduct</c> assigns it and the copy
    /// constructor does not call it).</remarks>
    /// <param name="costDimension">Dimension to copy.</param>
    public CostDimension(CostDimension costDimension)
    {
        AD_Client_ID = costDimension.AD_Client_ID;
        AD_Org_ID = costDimension.AD_Org_ID;
        M_Warehouse_ID = costDimension.M_Warehouse_ID;
        M_Product_ID = costDimension.M_Product_ID;
        M_AttributeSetInstance_ID = costDimension.M_AttributeSetInstance_ID;
        M_CostType_ID = costDimension.M_CostType_ID;
        C_AcctSchema_ID = costDimension.C_AcctSchema_ID;
        M_CostElement_ID = costDimension.M_CostElement_ID;
    }

    /// <summary>The context used by the dimension (Java: <c>Env.getCtx()</c>).</summary>
    /// <returns>The context.</returns>
    private IDictionary<string, object?> GetCtx() => Env.GetCtx(); // TODO

    /// <summary>
    /// Loads the missing product/schema and normalizes the organization and attribute set instance to the product's
    /// costing level.
    /// </summary>
    /// <param name="product">Product, or <see langword="null"/> to load it by <c>M_Product_ID</c>.</param>
    /// <param name="as_">Accounting schema, or <see langword="null"/> to load it by <c>C_AcctSchema_ID</c>.</param>
    private void UpdateForProduct(MProduct? product, MAcctSchema? as_)
    {
        product ??= MProduct.Get(GetCtx(), M_Product_ID);
        if (product is null)
        {
            // incomplete specified dimension [SKIP]
            return;
        }

        as_ ??= MAcctSchema.Get(GetCtx(), C_AcctSchema_ID);
        var costingLevel = product.GetCostingLevel(as_, AD_Org_ID);
        //
        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            AD_Org_ID = 0;
            M_AttributeSetInstance_ID = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            M_AttributeSetInstance_ID = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            M_AttributeSetInstance_ID = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            AD_Org_ID = 0;
        }

        //
        S_Resource_ID = product.S_Resource_ID;
    }

    /// <summary>The client id.</summary>
    /// <returns>The client id.</returns>
    public int GetAD_Client_ID() => AD_Client_ID;

    /// <summary>The organization id.</summary>
    /// <returns>The organization id.</returns>
    public int GetAD_Org_ID() => AD_Org_ID;

    /// <summary>The warehouse id.</summary>
    /// <returns>The warehouse id.</returns>
    public int GetM_Warehouse_ID() => M_Warehouse_ID;

    /// <summary>The product id.</summary>
    /// <returns>The product id.</returns>
    public int GetM_Product_ID() => M_Product_ID;

    /// <summary>The resource id of the product.</summary>
    /// <returns>The resource id, or 0 when the product is not a resource.</returns>
    public int GetS_Resource_ID() => S_Resource_ID;

    /// <summary>Returns a copy of this dimension with another product id, normalized to that product's costing level.</summary>
    /// <param name="mProductId">Product id.</param>
    /// <returns>The new dimension.</returns>
    public CostDimension SetM_Product_ID(int mProductId)
    {
        var costDimension = new CostDimension(this);
        costDimension.M_Product_ID = mProductId;
        costDimension.UpdateForProduct(null, null);
        //
        return costDimension;
    }

    /// <summary>Returns a copy of this dimension with another product, normalized to that product's costing level.</summary>
    /// <param name="product">Product.</param>
    /// <returns>The new dimension.</returns>
    public CostDimension SetM_Product(MProduct product)
    {
        var costDimension = new CostDimension(this);
        costDimension.M_Product_ID = product.GetID();
        costDimension.UpdateForProduct(product, null);
        return costDimension;
    }

    /// <summary>The attribute set instance id.</summary>
    /// <returns>The attribute set instance id.</returns>
    public int GetM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>The cost type id.</summary>
    /// <returns>The cost type id.</returns>
    public int GetM_CostType_ID() => M_CostType_ID;

    /// <summary>The accounting schema id.</summary>
    /// <returns>The accounting schema id.</returns>
    public int GetC_AcctSchema_ID() => C_AcctSchema_ID;

    /// <summary>The cost element id.</summary>
    /// <returns>The cost element id.</returns>
    public int GetM_CostElement_ID() => M_CostElement_ID;

    /// <summary>Builds the query of the records of a table that match this dimension.</summary>
    /// <param name="clazz">Generated PO type whose <c>Table_Name</c> constant names the table.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The dimension query.</returns>
    public Query ToQuery(Type clazz, string? trxName) => ToQuery(clazz, null, null, trxName);

    /// <summary>Builds the query of the records of a table that match this dimension and an additional where clause.</summary>
    /// <remarks>
    /// Java resolves the table name through <c>clazz.getField("Table_Name").get(null)</c>; the same reflection read is
    /// performed here on the generated <c>public const string Table_Name</c>. The optional <c>M_CostType_ID</c>
    /// condition is only added when the table has that column.
    /// </remarks>
    /// <param name="clazz">Generated PO type whose <c>Table_Name</c> constant names the table.</param>
    /// <param name="whereClause">Additional where clause, or <see langword="null"/>.</param>
    /// <param name="parameters">Parameters of the additional where clause, or <see langword="null"/>.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The dimension query.</returns>
    public Query ToQuery(Type clazz, string? whereClause, object?[]? parameters, string? trxName)
    {
        //
        // Get Table_Name by Class
        // TODO: refactor
        string tableName;
        try
        {
            var field = clazz.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static)
                        ?? throw new MissingFieldException(clazz.FullName, "Table_Name");
            tableName = (string)field.GetValue(null)!;
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }
        //
        var ctx = Env.GetCtx();
        var table = MTable.Get(ctx, tableName);
        var finalParameters = new List<object?>();
        var finalWhereClause = new StringBuilder();

        finalWhereClause.Append(I_AD_Client.COLUMNNAME_AD_Client_ID + "=? ");
        finalParameters.Add(AD_Client_ID);
        finalWhereClause.Append(" AND " + I_C_AcctSchema.COLUMNNAME_C_AcctSchema_ID + "=?");
        finalParameters.Add(C_AcctSchema_ID);
        finalWhereClause.Append(" AND " + I_AD_Org.COLUMNNAME_AD_Org_ID + "=?");
        finalParameters.Add(AD_Org_ID);
        finalWhereClause.Append(" AND (").Append(I_M_Warehouse.COLUMNNAME_M_Warehouse_ID).Append(" IS NULL OR ")
            .Append(I_M_Warehouse.COLUMNNAME_M_Warehouse_ID + "=? )");
        finalParameters.Add(M_Warehouse_ID);
        finalWhereClause.Append(" AND " + I_M_Product.COLUMNNAME_M_Product_ID + "=?");
        finalParameters.Add(M_Product_ID);
        finalWhereClause.Append(" AND " + I_M_AttributeInstance.COLUMNNAME_M_AttributeSetInstance_ID + "=?");
        finalParameters.Add(M_AttributeSetInstance_ID);
        if (M_CostElement_ID != ANY)
        {
            finalWhereClause.Append(" AND " + I_M_CostElement.COLUMNNAME_M_CostElement_ID + "=?");
            finalParameters.Add(M_CostElement_ID);
        }

        if (M_CostType_ID != ANY && table?.GetColumn(I_M_CostType.COLUMNNAME_M_CostType_ID) is not null)
        {
            finalWhereClause.Append(" AND " + I_M_CostType.COLUMNNAME_M_CostType_ID + "=?");
            finalParameters.Add(M_CostType_ID);
        }

        if (!global::Compiere.Util.Util.IsEmpty(whereClause, true))
        {
            finalWhereClause.Append(" AND (").Append(whereClause).Append(")");
            if (parameters is { Length: > 0 })
            {
                foreach (var parameter in parameters)
                {
                    finalParameters.Add(parameter);
                }
            }
        }

        return new Query(ctx, tableName, finalWhereClause.ToString(), trxName)
            .SetParameters([.. finalParameters]);
    }

    /// <summary>Returns a copy of this dimension.</summary>
    /// <remarks>Java overrides <c>Object.clone()</c>; .NET has no <c>Clone</c> to override, so this helper carries the
    /// same body without being a language override.</remarks>
    /// <returns>A copy of this dimension.</returns>
    protected object Clone() => new CostDimension(this);

    /// <inheritdoc />
    public override string ToString()
    {
        const string TAB = ";";

        var retValue = "CostDimension{"
                       + "AD_Client_ID = " + AD_Client_ID + TAB
                       + "AD_Org_ID = " + AD_Org_ID + TAB
                       + "M_Warehouse_ID = " + M_Warehouse_ID + TAB
                       + "M_Product_ID = " + M_Product_ID + TAB
                       + "M_AttributeSetInstance_ID = " + M_AttributeSetInstance_ID + TAB
                       + "M_CostType_ID = " + M_CostType_ID + TAB
                       + "C_AcctSchema_ID = " + C_AcctSchema_ID + TAB
                       + "M_CostElement_ID = " + M_CostElement_ID + TAB
                       + "}";

        return retValue;
    }

    /// <summary>
    /// Returns whether two material transactions belong to the same cost dimension under the product's costing level.
    /// </summary>
    /// <remarks>
    /// <c>MTransaction</c> is not ported; the generated <see cref="X_M_Transaction"/> is used instead. A product or
    /// locator that cannot be loaded throws (via the null-forgiving operator) as Java's <c>NullPointerException</c>
    /// would.
    /// </remarks>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="trxFrom">Source material transaction.</param>
    /// <param name="trxTo">Target material transaction.</param>
    /// <returns><see langword="true"/> when organization and attribute set instance coincide at the costing level.</returns>
    public static bool IsSameCostDimension(MAcctSchema as_, X_M_Transaction trxFrom, X_M_Transaction trxTo)
    {
        if (trxFrom.M_Product_ID != trxTo.M_Product_ID)
        {
            throw new AdempiereException("Same product is needed - " + trxFrom + ", " + trxTo);
        }

        var product = MProduct.Get(trxFrom.GetCtx(), trxFrom.M_Product_ID)!;
        var costingLevel = product.GetCostingLevel(as_, trxFrom.AD_Org_ID);
        var locatorFrom = MLocator.Get(trxFrom.GetCtx(), trxFrom.M_Locator_ID)!;
        var locatorTo = MLocator.Get(trxTo.GetCtx(), trxTo.M_Locator_ID)!;
        var orgId = locatorFrom.AD_Org_ID;
        var orgIdTo = locatorTo.AD_Org_ID;
        var asiId = trxFrom.M_AttributeSetInstance_ID;
        var asiIdTo = trxTo.M_AttributeSetInstance_ID;
        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            orgId = 0;
            orgIdTo = 0;
            asiId = 0;
            asiIdTo = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            asiId = 0;
            asiIdTo = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            asiId = 0;
            asiIdTo = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            orgId = 0;
            orgIdTo = 0;
        }

        //
        return orgId == orgIdTo && asiId == asiIdTo;
    }

    /// <summary>
    /// Returns whether a document line stays in the same cost dimension under the product's costing level.
    /// </summary>
    /// <remarks>
    /// Java compares the organization and the attribute set instance of the line with those of its target locator. A
    /// product or locator that cannot be loaded throws (via the null-forgiving operator) as Java's
    /// <c>NullPointerException</c> would. Java assigns the target attribute set instance from the line's own attribute set
    /// instance (not from a "to" column); the upstream behaviour is preserved.
    /// </remarks>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="model">Document line.</param>
    /// <returns><see langword="true"/> when organization and attribute set instance coincide at the costing level.</returns>
    public static bool IsSameCostDimension(MAcctSchema as_, IDocumentLine model)
    {
        var product = MProduct.Get(model.GetCtx(), model.M_Product_ID)!;
        var locator = MLocator.Get(model.GetCtx(), model.M_LocatorTo_ID)!;
        var costingLevel = product.GetCostingLevel(as_, model.AD_Org_ID);
        var orgId = model.AD_Org_ID;
        var orgIdTo = locator.AD_Org_ID;
        var asiId = model.M_AttributeSetInstance_ID;
        var asiIdTo = model.M_AttributeSetInstance_ID;
        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            orgId = 0;
            orgIdTo = 0;
            asiId = 0;
            asiIdTo = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            asiId = 0;
            asiIdTo = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            asiId = 0;
            asiIdTo = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            orgId = 0;
            orgIdTo = 0;
        }

        //
        return orgId == orgIdTo && asiId == asiIdTo;
    }

    /// <summary>The costing method of this dimension's cost type.</summary>
    /// <returns>The costing method, or <see langword="null"/> when the cost type defines none.</returns>
    public string? GetCostingMethod()
    {
        var costType = new MCostType(Env.GetCtx(), GetM_CostType_ID(), null);
        return costType.CostingMethod;
    }
}
