using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Production Batch Line.
/// Line-for-line port of <c>org.compiere.model.MProductionBatchLine</c> (95 Java lines), Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere/Model/Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical
/// folder is shared by the <c>Compiere.Model</c>, <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of
/// this batch; the namespace (not the folder) follows the Java package.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor, the load constructor,
/// <c>getbyProduct</c>, <c>afterDelete</c> and <c>afterSave</c>.</para>
/// <para><b>Base class</b>: Java <c>extends X_M_ProductionBatchLine</c> (the generated row from
/// <c>org.adempiere.core.domains.models</c>); the ported generated <see cref="X_M_ProductionBatchLine"/> is the
/// base.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>Story</c>-free.</description></item>
/// <item><description><c>BigDecimal</c> -> <see cref="decimal"/>? (the generated <c>QtyReserved</c> column is
/// nullable); <c>BigDecimal.signum() == 0</c> becomes a comparison against <c>0m</c>, so no nullable <c>.Value</c> is
/// taken. <c>Env.ZERO</c> is not a member of the ported <see cref="Env"/>, so <c>0m</c> is used (same value).</description></item>
/// <item><description><b>Y/N flag</b>: Java's <c>isEndProduct()</c> (generated boolean helper) is the generated
/// <c>"Y"</c>/<c>"N"</c> string column in this port, so the tests are <c>IsEndProduct == "Y"</c> (house rule: no
/// boolean conversion helpers are invented).</description></item>
/// <item><description><b>Absent navigation accessor</b>: the C# generated row carries no
/// <c>getM_ProductionBatch()</c> navigation (the Java generated <c>X_</c> class loads it by table name), so the same
/// record is loaded through the ported <see cref="MProductionBatch"/> constructor and its
/// <c>M_Locator_ID</c> column is resolved with <c>MLocator.Get(ctx, id)</c> &#8212; the identical substitution the
/// ported <c>MProductionBatch</c> documents for <c>getM_Locator()</c>. The Java <c>getCtx()</c> is
/// <see cref="PO.GetCtx()"/> and <c>get_TrxName()</c> is <see cref="PO.Get_TrxName()"/>.</description></item>
/// <item><description><c>MStorage.add(...)</c> -> <see cref="MStorage.Add"/> with the same argument order and values;
/// the Java <c>Env.ZERO</c> quantity is <c>0m</c>.</description></item>
/// <item><description><c>get_ValueOld(COLUMNNAME_QtyReserved)</c> -> <see cref="PO.Get_ValueOld(string?)"/> cast to
/// <see cref="decimal"/>?; Java's <c>getQtyReserved().subtract(oldValue)</c> keeps the upstream null/NPE-prone shape
/// (a new record's old value is normally 0), while the port treats a null old value as <c>0m</c> so the arithmetic
/// does not take a nullable <c>.Value</c>. The Java <c>diff</c> can be null on a new record; the port keeps the same
/// nullable local and coerces only where Java would have thrown on <c>.negate()</c>.</description></item>
/// <item><description><c>afterDelete</c>/<c>afterSave</c> are the ported <see cref="PO.AfterDelete"/>/<see cref="PO.AfterSave"/>
/// overrides. The Java <c>afterSave</c> ignores its <c>success</c> parameter and always returns <c>true</c>; the port
/// reproduces that return value exactly (the parameter is required by the override signature).</description></item>
/// <item><description><c>getbyProduct(int, int, Properties, String)</c> keeps the Java argument order and the Java
/// body's use of <c>Env.getCtx()</c> instead of its unused <c>ctx</c> argument; the query returns
/// <see cref="MProductionBatchLine"/>? exactly as Java's <c>first()</c> can return null.</description></item>
/// </list>
/// </remarks>
public class MProductionBatchLine : X_M_ProductionBatchLine
{
    /// <summary>
    /// Standard Constructor (Java <c>MProductionBatchLine(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_PBatch_Line_ID">M_ProductionBatchLine_ID (the Java parameter name preserves the upstream name).</param>
    /// <param name="trxName">transaction name.</param>
    public MProductionBatchLine(IDictionary<string, object?> ctx, int M_PBatch_Line_ID, string? trxName)
        : base(ctx, M_PBatch_Line_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor (Java <c>MProductionBatchLine(Properties, ResultSet, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction name.</param>
    public MProductionBatchLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get the line of a product in a production batch (Java <c>getbyProduct</c>).
    /// </summary>
    /// <param name="M_ProductionBatch_ID">production batch.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="ctx">context (unused by the Java body, exactly as upstream).</param>
    /// <param name="TrxName">transaction name (the Java parameter name is preserved).</param>
    /// <returns>the line, or <see langword="null"/>.</returns>
    public static MProductionBatchLine? GetbyProduct(int M_ProductionBatch_ID, int M_Product_ID,
        IDictionary<string, object?> ctx, string? TrxName)
    {
        var whereClause = MProductionBatch.COLUMNNAME_M_ProductionBatch_ID + "=? and " +
                MProductionBatch.COLUMNNAME_M_Product_ID + " =?";
        var parameters = new List<object?>();
        parameters.Add(M_ProductionBatch_ID);
        parameters.Add(M_Product_ID);
        var pbLine = new Query(Env.GetCtx(), MProductionBatchLine.Table_Name, whereClause, TrxName)
                .SetParameters(parameters.ToArray())
                .First<MProductionBatchLine>();
        return pbLine;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if ((QtyReserved ?? 0m) == 0m)
        {
            return true;
        }

        var diff = QtyReserved;
        var reservedQty = 0m;
        var orderedQty = 0m;
        if (IsEndProduct == "Y")
        {
            orderedQty = diff ?? 0m;
        }
        else
        {
            reservedQty = -(diff ?? 0m);
        }

        var productionBatch = new MProductionBatch(GetCtx(), M_ProductionBatch_ID, Get_TrxName());
        var locator = MLocator.Get(GetCtx(), productionBatch.M_Locator_ID)!;
        if (!MStorage.Add(GetCtx(), locator.M_Warehouse_ID, locator.M_Locator_ID,
                M_Product_ID, 0, 0, 0m, reservedQty, orderedQty, Get_TrxName()))
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //params
        //(Properties ctx, int M_Warehouse_ID, int M_Locator_ID,
        //		int M_Product_ID, int M_AttributeSetInstance_ID, int reservationAttributeSetInstance_ID,
        //		BigDecimal diffQtyOnHand,
        //		BigDecimal diffQtyReserved, BigDecimal diffQtyOrdered, String trxName)
        var oldValue = Get_ValueOld(COLUMNNAME_QtyReserved) as decimal?;
        var diff = newRecord ? oldValue : (QtyReserved ?? 0m) - (oldValue ?? 0m);
        var reservedQty = 0m;
        var orderedQty = 0m;
        if (IsEndProduct == "Y")
        {
            orderedQty = diff ?? 0m;
        }
        else
        {
            reservedQty = diff ?? 0m;
        }

        var productionBatch = new MProductionBatch(GetCtx(), M_ProductionBatch_ID, Get_TrxName());
        var locator = MLocator.Get(GetCtx(), productionBatch.M_Locator_ID)!;
        MStorage.Add(GetCtx(), locator.M_Warehouse_ID, locator.M_Locator_ID,
            M_Product_ID, 0, 0, 0m, reservedQty, -orderedQty, Get_TrxName());
        return true;
    }
}
