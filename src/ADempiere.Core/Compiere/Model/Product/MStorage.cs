using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Inventory storage model: the on-hand, reserved and ordered quantities of a product in a locator, for one
/// attribute set instance.
/// Port of <c>org.compiere.model.MStorage</c> (778 lines).
/// </summary>
/// <remarks>
/// <para>Staged <c>MProduct</c> closure: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Product</c> together with the rest of the closure, and
/// <c>ADempiere.Core.csproj</c> currently excludes <c>Compiere/Model/Product/**</c> from compilation, so this file is
/// staged rather than built.</para>
/// <para>Substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> → the provider-neutral
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> statement over <see cref="DbDataReader"/>;
/// <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port has no <c>Env.ZERO</c>); <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>;
/// <c>CLogMgt.isLevelFine()</c> → <c>CLogMgt.IsEnabled(LogLevel.Fine)</c>.</para>
/// <para>The generated <see cref="X_M_Storage"/> exposes getter-only properties for the non-updateable columns
/// (<c>M_Locator_ID</c>, <c>M_Product_ID</c>, <c>M_AttributeSetInstance_ID</c>, <c>QtyOnHand</c>,
/// <c>QtyOrdered</c>, <c>QtyReserved</c>), so the writes that Java performs through the generated setters go through
/// <c>PO.Set_ValueNoCheck</c> with the generated <c>COLUMNNAME_*</c> constants — exactly the call the Java generated
/// setters make. The member is <see langword="protected"/> but is reachable here because access happens from inside
/// this derived class on <see cref="MStorage"/> instances only.</para>
/// <para>Gaps and deviations:</para>
/// <list type="bullet">
/// <item>Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule).</item>
/// <item><see cref="Add"/> reads the product's attribute set through <c>MProduct</c>, which is part of the same
/// staged closure and is not in the tree yet; the member is kept as written and is the one known compile dependency
/// that has to land with it (<c>MProduct(ctx, id, trxName)</c> / <c>M_AttributeSet_ID</c>).</item>
/// <item>Java's <c>DB.getSQLValueBD</c> logs and returns <see langword="null"/> on error; the port has only
/// <c>DB.GetSQLValueBDEx</c>, so <see cref="GetQtyAvailable(int, int, int, int, string?)"/> keeps Java's behaviour by
/// catching the exception, logging it and returning <see langword="null"/>.</item>
/// <item>Nullable <see cref="decimal"/> quantities are tested with pattern matching, so a <see langword="null"/>
/// quantity is a no-op instead of Java's <c>NullPointerException</c> (Java has this gap in <see cref="Add"/> itself,
/// where <c>diffQtyOrdered.signum()</c> is called without a null test).</item>
/// <item>The two Java <c>@deprecated</c> entry points (<see cref="GetQtyAvailable(int, int, int, string?)"/> and the
/// <c>M_AttributeSet_ID</c> overload of <c>GetWarehouse</c>)
/// are ported with the Java signature and are documented as deprecated, but are not marked
/// <see cref="ObsoleteAttribute"/>: ported callers still bind to them and CS0618 would be an error here.</item>
/// <item>Java logs SQL failures at <c>SEVERE</c> and swallows them; the port catches <see cref="Exception"/> instead of
/// <c>SQLException</c>, because ADO.NET raises provider-specific exceptions.</item>
/// </list>
/// </remarks>
public class MStorage : X_M_Storage
{
    /// <summary>s_log.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MStorage));

    /// <summary>Warehouse (cached).</summary>
    private int m_M_Warehouse_ID;

    /// <summary>
    /// Gets the storage record for a locator / product / attribute-set-instance combination.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mLocatorId">Locator.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance; 0 also matches a NULL instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The existing record, or <see langword="null"/>.</returns>
    public static MStorage? Get(IDictionary<string, object?> ctx, int mLocatorId,
        int mProductId, int mAttributeSetInstanceId, string? trxName)
    {
        MStorage? retValue = null;
        var sql = "SELECT * FROM M_Storage "
            + "WHERE M_Locator_ID=? AND M_Product_ID=? AND ";
        if (mAttributeSetInstanceId == 0)
        {
            sql += "(M_AttributeSetInstance_ID=? OR M_AttributeSetInstance_ID IS NULL)";
        }
        else
        {
            sql += "M_AttributeSetInstance_ID=?";
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, [mLocatorId, mProductId, mAttributeSetInstanceId], trxName);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = new MStorage(ctx, reader, trxName);
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        if (retValue is null)
        {
            s_log.Fine("Not Found - M_Locator_ID=" + mLocatorId
                + ", M_Product_ID=" + mProductId + ", M_AttributeSetInstance_ID=" + mAttributeSetInstanceId);
        }
        else
        {
            s_log.Fine("M_Locator_ID=" + mLocatorId
                + ", M_Product_ID=" + mProductId + ", M_AttributeSetInstance_ID=" + mAttributeSetInstanceId);
        }

        return retValue;
    } // get

    /// <summary>
    /// Gets the storage record with a non-zero reserved quantity of a product in a warehouse.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="warehouseId">Warehouse.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance; 0 also matches a NULL instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The record with the highest reserved quantity, or <see langword="null"/>.</returns>
    public static MStorage? GetQtyReserved(IDictionary<string, object?> ctx,
        int productId, int warehouseId, int attributeSetInstanceId, string? trxName)
    {
        var whereClause = new StringBuilder();
        whereClause.Append("EXISTS (SELECT 1 FROM M_Locator l WHERE l.M_Locator_ID=M_Storage.M_Locator_ID AND l.M_Warehouse_ID=? ) AND ");
        whereClause.Append(MStorage.COLUMNNAME_M_Product_ID).Append("=? AND ");
        if (attributeSetInstanceId == 0)
        {
            whereClause.Append(MStorage.COLUMNNAME_M_AttributeSetInstance_ID).Append("=? OR ").Append(MStorage.COLUMNNAME_M_AttributeSetInstance_ID).Append(" IS NULL ");
        }
        else
        {
            whereClause.Append(MStorage.COLUMNNAME_M_AttributeSetInstance_ID).Append("=? ");
        }

        whereClause.Append("AND QtyReserved <> 0 ");

        return new Query(ctx, MStorage.Table_Name, whereClause.ToString(), trxName).SetClient_ID()
            .SetParameters(warehouseId, productId, attributeSetInstanceId)
            .SetOrderBy(MStorage.COLUMNNAME_QtyReserved + " Desc")
            .First<MStorage>();
    } // get

    /// <summary>
    /// Gets the storage record with a non-zero ordered quantity of a product in a warehouse.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="warehouseId">Warehouse.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance; 0 also matches a NULL instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The first record with a non-zero ordered quantity, or <see langword="null"/>.</returns>
    public static MStorage? GetQtyOrdered(IDictionary<string, object?> ctx,
        int productId, int warehouseId, int attributeSetInstanceId, string? trxName)
    {
        var whereClause = new StringBuilder();
        whereClause.Append("EXISTS (SELECT 1 FROM M_Locator l WHERE l.M_Locator_ID=M_Storage.M_Locator_ID AND l.M_Warehouse_ID=? ) AND ");
        whereClause.Append(MStorage.COLUMNNAME_M_Product_ID).Append("=? AND ");
        if (attributeSetInstanceId == 0)
        {
            whereClause.Append(MStorage.COLUMNNAME_M_AttributeSetInstance_ID).Append("=? OR ").Append(MStorage.COLUMNNAME_M_AttributeSetInstance_ID).Append(" IS NULL ");
        }
        else
        {
            whereClause.Append(MStorage.COLUMNNAME_M_AttributeSetInstance_ID).Append("=? ");
        }

        whereClause.Append("AND QtyOrdered <> 0 ");

        return new Query(ctx, MStorage.Table_Name, whereClause.ToString(), trxName).SetClient_ID()
            .SetParameters(warehouseId, productId, attributeSetInstanceId)
            .SetOrderBy(MStorage.COLUMNNAME_QtyOrdered)
            .First<MStorage>();
    } // get

    /// <summary>
    /// Gets all storage records of a product in a locator that carry an attribute set instance and a non-zero
    /// on-hand quantity.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mLocatorId">Locator.</param>
    /// <param name="fiFo">First in-first out (ascending instance order) when <see langword="true"/>.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records; empty when none match.</returns>
    public static MStorage[] GetAllWithASI(IDictionary<string, object?> ctx, int mProductId, int mLocatorId,
        bool fiFo, string? trxName)
    {
        var list = new List<MStorage>();
        var sql = "SELECT * FROM M_Storage "
            + "WHERE M_Product_ID=? AND M_Locator_ID=? "
            + "AND M_AttributeSetInstance_ID > 0 "
            + "AND QtyOnHand <> 0 "
            + "ORDER BY M_AttributeSetInstance_ID";
        if (!fiFo)
        {
            sql += " DESC";
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, [mProductId, mLocatorId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MStorage(ctx, reader, trxName));
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    } // getAllWithASI

    /// <summary>
    /// Gets all storage records of a product in a locator with a non-zero on-hand quantity.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mLocatorId">Locator.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records; empty when none match.</returns>
    public static MStorage[] GetAll(IDictionary<string, object?> ctx,
        int mProductId, int mLocatorId, string? trxName)
    {
        var list = new List<MStorage>();
        var sql = "SELECT * FROM M_Storage "
            + "WHERE M_Product_ID=? AND M_Locator_ID=? "
            + "AND QtyOnHand <> 0 "
            + "ORDER BY M_AttributeSetInstance_ID";

        try
        {
            using var statement = DB.PrepareStatement(sql, [mProductId, mLocatorId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MStorage(ctx, reader, trxName));
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    } // getAll

    /// <summary>
    /// Gets all storage records of a product across warehouses.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records; empty when none match.</returns>
    public static MStorage[] GetOfProduct(IDictionary<string, object?> ctx, int mProductId, string? trxName)
    {
        var list = new List<MStorage>();
        var sql = "SELECT * FROM M_Storage "
            + "WHERE M_Product_ID=?";

        try
        {
            using var statement = DB.PrepareStatement(sql, [mProductId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MStorage(ctx, reader, trxName));
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    } // getOfProduct

    /// <summary>
    /// Gets the storage records of a product in a warehouse.
    /// </summary>
    /// <remarks>
    /// Deprecated in Java: the attribute-set arguments are ignored and the call is forwarded to the nine-argument
    /// <c>GetWarehouse</c> overload with <c>positiveOnly = false</c> and <c>M_Locator_ID = 0</c>.
    /// </remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="mAttributeSetId">Ignored (Java keeps it for signature compatibility).</param>
    /// <param name="allAttributeInstances">Ignored (Java keeps it for signature compatibility).</param>
    /// <param name="minGuaranteeDate">Optional minimum guarantee date.</param>
    /// <param name="fiFo">First in-first out when <see langword="true"/>.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records, ordered by locator priority and/or guarantee date.</returns>
    public static MStorage[] GetWarehouse(IDictionary<string, object?> ctx, int mWarehouseId,
        int mProductId, int mAttributeSetInstanceId, int mAttributeSetId,
        bool allAttributeInstances, DateTime? minGuaranteeDate,
        bool fiFo, string? trxName)
    {
        return GetWarehouse(ctx, mWarehouseId, mProductId, mAttributeSetInstanceId,
            minGuaranteeDate, fiFo, false, 0, trxName);
    }

    /// <summary>
    /// Gets the storage records of a product in a warehouse or in a single locator.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mWarehouseId">Warehouse; ignored when <paramref name="mLocatorId"/> is greater than 0.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance; 0 retrieves all instances.</param>
    /// <param name="minGuaranteeDate">Optional minimum guarantee date when all instances are retrieved.</param>
    /// <param name="fiFo">First in-first out when <see langword="true"/>.</param>
    /// <param name="positiveOnly">Only return records with an on-hand quantity greater than 0.</param>
    /// <param name="mLocatorId">Optional locator.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records, ordered by locator priority and/or guarantee date.</returns>
    public static MStorage[] GetWarehouse(IDictionary<string, object?> ctx, int mWarehouseId,
        int mProductId, int mAttributeSetInstanceId, DateTime? minGuaranteeDate,
        bool fiFo, bool positiveOnly, int mLocatorId, string? trxName)
    {
        if ((mWarehouseId == 0 && mLocatorId == 0) || mProductId == 0)
        {
            return [];
        }

        var allAttributeInstances = false;
        if (mAttributeSetInstanceId == 0)
        {
            allAttributeInstances = true;
        }

        var list = new List<MStorage>();
        // Specific Attribute Set Instance
        var sql = "SELECT s.* "
                + " FROM M_Storage s"
                + " INNER JOIN M_Locator l ON (l.M_Locator_ID=s.M_Locator_ID) ";
        if (mLocatorId > 0)
        {
            sql += "WHERE l.M_Locator_ID = ? ";
        }
        else
        {
            sql += "WHERE l.M_Warehouse_ID=? ";
        }

        sql += "AND s.M_Product_ID=? "
             + "AND COALESCE(s.M_AttributeSetInstance_ID,0)=? ";
        if (positiveOnly)
        {
            sql += "AND s.QtyOnHand > 0 ";
        }
        else
        {
            sql += "AND s.QtyOnHand <> 0 ";
        }

        sql += "ORDER BY l.PriorityNo DESC, M_AttributeSetInstance_ID";
        if (!fiFo)
        {
            sql += " DESC";
        }

        // All Attribute Set Instances
        if (allAttributeInstances)
        {
            sql = "SELECT s.* "
                + "FROM M_Storage s"
                + " INNER JOIN M_Locator l ON (l.M_Locator_ID=s.M_Locator_ID)"
                + " LEFT OUTER JOIN M_AttributeSetInstance asi ON (s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID) ";
            if (mLocatorId > 0)
            {
                sql += "WHERE l.M_Locator_ID = ? ";
            }
            else
            {
                sql += "WHERE l.M_Warehouse_ID=? ";
            }

            sql += "AND s.M_Product_ID=? ";
            if (positiveOnly)
            {
                sql += "AND s.QtyOnHand > 0 ";
            }
            else
            {
                sql += "AND s.QtyOnHand <> 0 ";
            }

            if (minGuaranteeDate.HasValue)
            {
                sql += "AND (asi.GuaranteeDate IS NULL OR asi.GuaranteeDate>?) ";
                sql += "ORDER BY l.PriorityNo DESC, " +
                       "asi.GuaranteeDate, M_AttributeSetInstance_ID";
                if (!fiFo)
                {
                    sql += " DESC";
                }

                sql += ", s.QtyOnHand DESC";
            }
            else
            {
                sql += "ORDER BY l.PriorityNo DESC, l.M_Locator_ID, s.M_AttributeSetInstance_ID";
                if (!fiFo)
                {
                    sql += " DESC";
                }

                sql += ", s.QtyOnHand DESC";
            }
        }

        try
        {
            var parameters = new List<object?> { mLocatorId > 0 ? mLocatorId : mWarehouseId, mProductId };
            if (!allAttributeInstances)
            {
                parameters.Add(mAttributeSetInstanceId);
            }
            else if (minGuaranteeDate is { } guaranteeDate)
            {
                parameters.Add(guaranteeDate);
            }

            using var statement = DB.PrepareStatement(sql, parameters, trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetDecimal(reader.GetOrdinal("QtyOnHand")) != 0)
                {
                    list.Add(new MStorage(ctx, reader, trxName));
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    } // getWarehouse

    /// <summary>
    /// Gets the storage record for a locator / product / attribute-set-instance combination, creating it when it does
    /// not exist.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mLocatorId">Locator; must not be 0.</param>
    /// <param name="mProductId">Product; must not be 0.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The existing or new record.</returns>
    /// <exception cref="ArgumentException">The locator or product id is 0, or the locator cannot be loaded.</exception>
    public static MStorage GetCreate(IDictionary<string, object?> ctx, int mLocatorId,
        int mProductId, int mAttributeSetInstanceId, string? trxName)
    {
        if (mLocatorId == 0)
        {
            throw new ArgumentException("M_Locator_ID=0");
        }

        if (mProductId == 0)
        {
            throw new ArgumentException("M_Product_ID=0");
        }

        var retValue = Get(ctx, mLocatorId, mProductId, mAttributeSetInstanceId, trxName);
        if (retValue is not null)
        {
            return retValue;
        }

        // Insert row based on locator
        var locator = new MLocator(ctx, mLocatorId, trxName);
        if (locator.GetID() != mLocatorId)
        {
            throw new ArgumentException("Not found M_Locator_ID=" + mLocatorId);
        }

        //
        retValue = new MStorage(locator, mProductId, mAttributeSetInstanceId);
        retValue.Save(trxName);
        s_log.Fine("New " + retValue);
        return retValue;
    } // getCreate

    /// <summary>
    /// Adds to the on-hand, reserved and ordered quantities of a storage record, splitting the reserved and ordered
    /// parts onto the reservation attribute-set-instance record when the two instances differ.
    /// Called from <c>MProjectIssue</c>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mLocatorId">Locator.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="reservationAttributeSetInstanceId">Reservation attribute set instance.</param>
    /// <param name="diffQtyOnHand">On-hand delta.</param>
    /// <param name="diffQtyReserved">Reserved delta.</param>
    /// <param name="diffQtyOrdered">Ordered delta.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Whether the records were updated.</returns>
    public static bool Add(IDictionary<string, object?> ctx, int mWarehouseId, int mLocatorId,
        int mProductId, int mAttributeSetInstanceId, int reservationAttributeSetInstanceId,
        decimal? diffQtyOnHand,
        decimal? diffQtyReserved, decimal? diffQtyOrdered, string? trxName)
    {
        MStorage? storage = null;
        var diffText = new StringBuilder("(");

        // Get Storage
        if (storage is null)
        {
            storage = GetCreate(ctx, mLocatorId,
                mProductId, mAttributeSetInstanceId, trxName);
        }

        // Verify
        if (storage.M_Locator_ID != mLocatorId
            && storage.M_Product_ID != mProductId
            && storage.M_AttributeSetInstance_ID != mAttributeSetInstanceId)
        {
            s_log.Severe("No Storage found - M_Locator_ID=" + mLocatorId
                + ",M_Product_ID=" + mProductId + ",ASI=" + mAttributeSetInstanceId);
            return false;
        }

        // CarlosRuiz - globalqss - Fix [ 1725383 ] QtyOrdered wrongly updated
        var prd = new MProduct(ctx, mProductId, trxName);
        if (prd.M_AttributeSet_ID == 0)
        {
            // Product doesn't manage attribute set, always reserved with 0
            reservationAttributeSetInstanceId = 0;
        }
        //

        MStorage? storage0 = null;
        if (mAttributeSetInstanceId != reservationAttributeSetInstanceId)
        {
            // consumed the reserved qty storage
            if (diffQtyReserved is { } reservedDiff && reservedDiff != 0)
            {
                storage0 = GetQtyReserved(ctx,
                    mProductId, mWarehouseId, reservationAttributeSetInstanceId, trxName);
            }

            if (diffQtyOrdered is { } orderedDiff && orderedDiff != 0)
            {
                storage0 = GetQtyOrdered(ctx,
                    mProductId, mWarehouseId, reservationAttributeSetInstanceId, trxName);
            }

            if (storage0 is null) // create if not existing - should not happen
            {
                var wh = MWarehouse.Get(ctx, mWarehouseId)!;
                var xM_Locator_ID = wh.GetDefaultLocator().M_Locator_ID;
                storage0 = GetCreate(ctx, xM_Locator_ID,
                    mProductId, reservationAttributeSetInstanceId, trxName);
            }
        }

        var changed = false;
        if (diffQtyOnHand is { } onHandDiff && onHandDiff != 0)
        {
            storage.Set_ValueNoCheck(COLUMNNAME_QtyOnHand, (storage.QtyOnHand ?? decimal.Zero) + onHandDiff);
            diffText.Append("OnHand=").Append(onHandDiff);
            changed = true;
        }

        if (diffQtyReserved is { } qtyReservedDiff && qtyReservedDiff != 0)
        {
            if (storage0 is null)
            {
                storage.Set_ValueNoCheck(COLUMNNAME_QtyReserved, (storage.QtyReserved ?? decimal.Zero) + qtyReservedDiff);
                //Util.assume(storage.getQtyReserved().signum() >= 0, "QtyReserved should be >=0 for " + storage);
            }
            else
            {
                storage0.Set_ValueNoCheck(COLUMNNAME_QtyReserved, (storage0.QtyReserved ?? decimal.Zero) + qtyReservedDiff);
                //Util.assume(storage0.getQtyReserved().signum() >= 0, "QtyReserved should be >=0 for " + storage0);
            }

            diffText.Append(" Reserved=").Append(qtyReservedDiff);
            changed = true;
        }

        if (diffQtyOrdered is { } qtyOrderedDiff && qtyOrderedDiff != 0)
        {
            if (storage0 is null)
            {
                storage.Set_ValueNoCheck(COLUMNNAME_QtyOrdered, (storage.QtyOrdered ?? decimal.Zero) + qtyOrderedDiff);
            }
            else
            {
                storage0.Set_ValueNoCheck(COLUMNNAME_QtyOrdered, (storage0.QtyOrdered ?? decimal.Zero) + qtyOrderedDiff);
            }

            diffText.Append(" Ordered=").Append(qtyOrderedDiff);
            changed = true;
        }

        if (changed)
        {
            diffText.Append(") -> ").Append(storage);
            s_log.Fine(diffText.ToString());
            if (storage0 is not null)
            {
                storage0.Save(trxName); // No AttributeSetInstance (reserved/ordered)
            }

            return storage.Save(trxName);
        }

        return true;
    } // add

    /// <summary>
    /// Gets the locator with the highest locator priority that holds enough on-hand quantity of a product.
    /// </summary>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="qty">Quantity required.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The locator id, or the first locator found, or 0.</returns>
    public static int GetM_Locator_ID(int mWarehouseId,
        int mProductId, int mAttributeSetInstanceId, decimal? qty,
        string? trxName)
    {
        var mLocatorId = 0;
        var firstM_Locator_ID = 0;
        var sql = "SELECT s.M_Locator_ID, s.QtyOnHand "
            + "FROM M_Storage s"
            + " INNER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID)"
            + " INNER JOIN M_Product p ON (s.M_Product_ID=p.M_Product_ID)"
            + " LEFT OUTER JOIN M_AttributeSet mas ON (p.M_AttributeSet_ID=mas.M_AttributeSet_ID) "
            + "WHERE l.M_Warehouse_ID=? "
            + "AND s.M_Product_ID=? "
            + "AND (mas.IsInstanceAttribute IS NULL OR mas.IsInstanceAttribute='N' OR s.M_AttributeSetInstance_ID=?) "
            + "AND l.IsActive='Y' "
            + "ORDER BY l.PriorityNo DESC, s.QtyOnHand DESC";

        try
        {
            using var statement = DB.PrepareStatement(sql,
                [mWarehouseId, mProductId, mAttributeSetInstanceId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                decimal? qtyOnHand = reader.IsDBNull(1) ? null : reader.GetDecimal(1);
                if (qtyOnHand is { } onHand && qty <= onHand)
                {
                    mLocatorId = reader.GetInt32(0);
                    break;
                }

                if (firstM_Locator_ID == 0)
                {
                    firstM_Locator_ID = reader.GetInt32(0);
                }
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        if (mLocatorId != 0)
        {
            return mLocatorId;
        }

        return firstM_Locator_ID;
    } // getM_Locator_ID

    /// <summary>
    /// Gets the available quantity (on-hand minus reserved) of a product in a warehouse.
    /// </summary>
    /// <remarks>
    /// Deprecated in Java (since 331b); use
    /// <see cref="GetQtyAvailable(int, int, int, int, string?)"/>.
    /// The call is accurate only if there is a storage record and assumes that the product is stocked.
    /// </remarks>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The available quantity, or <see langword="null"/> on error.</returns>
    public static decimal? GetQtyAvailable(int mWarehouseId,
        int mProductId, int mAttributeSetInstanceId, string? trxName)
    {
        return GetQtyAvailable(mWarehouseId, 0, mProductId, mAttributeSetInstanceId, trxName);
    }

    /// <summary>
    /// Gets the available quantity (on-hand minus reserved) of a product in a warehouse or in a single locator.
    /// </summary>
    /// <remarks>
    /// The call is accurate only if there is a storage record and assumes that the product is stocked.
    /// Java's <c>DB.getSQLValueBD</c> returns <see langword="null"/> after logging on error; the port has only
    /// <c>DB.GetSQLValueBDEx</c>, so the same behaviour is kept with an explicit catch.
    /// </remarks>
    /// <param name="mWarehouseId">Warehouse; ignored when <paramref name="mLocatorId"/> is not 0.</param>
    /// <param name="mLocatorId">Locator; 0 evaluates the whole warehouse.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The available quantity, or <see langword="null"/> on error.</returns>
    public static decimal? GetQtyAvailable(int mWarehouseId, int mLocatorId,
        int mProductId, int mAttributeSetInstanceId, string? trxName)
    {
        var parameters = new List<object?>();
        var sql = new StringBuilder("SELECT COALESCE(SUM(s.QtyOnHand-s.QtyReserved),0)")
                                .Append(" FROM M_Storage s")
                                .Append(" WHERE s.M_Product_ID=? ");
        parameters.Add(mProductId);
        // Warehouse level
        if (mLocatorId == 0)
        {
            sql.Append("AND EXISTS (SELECT 1 FROM M_Locator l WHERE s.M_Locator_ID=l.M_Locator_ID AND l.M_Warehouse_ID=?) ");
            parameters.Add(mWarehouseId);
        }
        // Locator level
        else
        {
            sql.Append("AND s.M_Locator_ID=? ");
            parameters.Add(mLocatorId);
        }

        // With ASI
        if (mAttributeSetInstanceId != 0)
        {
            sql.Append("AND s.M_AttributeSetInstance_ID=? ");
            parameters.Add(mAttributeSetInstanceId);
        }

        //
        decimal? retValue;
        try
        {
            retValue = DB.GetSQLValueBDEx(trxName, sql.ToString(), [.. parameters]);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql.ToString(), e);
            return null;
        }

        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            s_log.Fine("M_Warehouse_ID=" + mWarehouseId + ", M_Locator_ID=" + mLocatorId
                + ",M_Product_ID=" + mProductId + " = " + retValue);
        }

        return retValue;
    } // getQtyAvailable

    /// <summary>
    /// Persistency constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="storageId">Record id; 0 creates a new record with zero quantities.</param>
    /// <param name="trxName">Transaction.</param>
    public MStorage(IDictionary<string, object?> ctx, int storageId, string? trxName = null)
        : base(ctx, storageId, trxName)
    {
        if (storageId <= 0)
        {
            Set_ValueNoCheck(COLUMNNAME_QtyOnHand, decimal.Zero);
            Set_ValueNoCheck(COLUMNNAME_QtyOrdered, decimal.Zero);
            Set_ValueNoCheck(COLUMNNAME_QtyReserved, decimal.Zero);
        }
    } // MStorage

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row to load.</param>
    /// <param name="trxName">Transaction.</param>
    public MStorage(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MStorage

    /// <summary>
    /// Full NEW constructor: creates a storage record for a locator / product / attribute-set-instance combination.
    /// </summary>
    /// <param name="locator">Parent locator.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    private MStorage(MLocator locator, int mProductId, int mAttributeSetInstanceId)
        : this(locator.GetCtx(), 0, locator.Get_TrxName())
    {
        SetClientOrg(locator);
        Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, locator.M_Locator_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, mProductId);
        Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
    } // MStorage

    /// <summary>
    /// Changes the on-hand quantity.
    /// </summary>
    /// <param name="qty">Quantity.</param>
    /// <param name="add">Add when <see langword="true"/>, subtract otherwise.</param>
    public void ChangeQtyOnHand(decimal? qty, bool add)
    {
        if (qty is null || qty.GetValueOrDefault() == 0)
        {
            return;
        }

        var quantity = qty.GetValueOrDefault();
        if (add)
        {
            Set_ValueNoCheck(COLUMNNAME_QtyOnHand, (QtyOnHand ?? decimal.Zero) + quantity);
        }
        else
        {
            Set_ValueNoCheck(COLUMNNAME_QtyOnHand, (QtyOnHand ?? decimal.Zero) - quantity);
        }
    } // changeQtyOnHand

    /// <summary>
    /// Gets the <c>M_Warehouse_ID</c> of the locator (cached).
    /// </summary>
    /// <returns>The warehouse id.</returns>
    public int GetM_Warehouse_ID()
    {
        if (m_M_Warehouse_ID == 0)
        {
            var loc = MLocator.Get(GetCtx(), M_Locator_ID)!;
            m_M_Warehouse_ID = loc.M_Warehouse_ID;
        }

        return m_M_Warehouse_ID;
    } // getM_Warehouse_ID

    /// <summary>
    /// Returns the string representation of this record.
    /// </summary>
    /// <returns>The info string.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MStorage[")
            .Append("M_Locator_ID=").Append(M_Locator_ID)
            .Append(",M_Product_ID=").Append(M_Product_ID)
            .Append(",M_AttributeSetInstance_ID=").Append(M_AttributeSetInstance_ID)
            .Append(": OnHand=").Append(QtyOnHand)
            .Append(",Reserved=").Append(QtyReserved)
            .Append(",Ordered=").Append(QtyOrdered)
            .Append(']');
        return sb.ToString();
    } // toString
} // MStorage
