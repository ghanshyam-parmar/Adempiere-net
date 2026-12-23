using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Storage Engine: creates the inventory transaction(s) and inventory-allocation (<c>*MA</c>) rows of a document line
/// from the material policy and updates the storage quantities.
/// Port of <c>org.adempiere.engine.StorageEngine</c> (329 Java lines).
/// </summary>
/// <remarks>
/// <para>General Java → C# substitutions (house rules):</para>
/// <list type="bullet">
/// <item><description><c>java.math.BigDecimal</c> → <see cref="decimal"/>? (the generated quantities are nullable);
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?.</description></item>
/// <item><description><c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the ported <see cref="Env"/> declares no
/// <c>ZERO</c>); <c>BigDecimal.negate()</c> → the unary minus operator; <c>BigDecimal.signum()</c>/<c>compareTo</c> →
/// comparison with <c>0m</c>.</description></item>
/// <item><description><c>java.util.List.toArray(T[])</c> → a typed array filled in a loop
/// (<see cref="GetMA"/>); the cast to the element type is the same runtime cast Java performs.</description></item>
/// <item><description><c>DB.executeUpdateEx(sql, Object[], trxName)</c> →
/// <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/>; <c>CLogger.config</c>/<c>fine</c> →
/// <see cref="CLogger.Config(string)"/>/<see cref="CLogger.Fine(string)"/>. Java's
/// <c>protected static transient CLogger log</c> loses only the C#-less <c>transient</c> modifier and stays a
/// <see langword="protected"/> <see langword="static"/> field.</description></item>
/// <item><description>Java's <c>String.charAt(int)</c> → the string indexer (<c>MovementType[1]</c>); both throw on a
/// too-short value. Java's <c>String + value</c> concatenation is kept; a <see langword="null"/> table name becomes the
/// empty string in C# where Java would concatenate <c>"null"</c> (only reachable for a line without a table name).</description></item>
/// <item><description><c>PO.get_ColumnIndex(String)</c> is the ported <see cref="PO.GetColumnIndex(string)"/>. The Java
/// parameter named <c>ref</c> of <see cref="SetReferenceLine_ID"/> is renamed <c>referenceLine</c> because <c>ref</c> is
/// a C# keyword.</description></item>
/// </list>
/// <para>Ported collaborators and the substitutions for members they do not expose:</para>
/// <list type="bullet">
/// <item><description><c>MProduct.isStocked()</c> → <see cref="MProduct.IsStockedProduct"/>: the ported member with
/// Java's body (<c>IsStocked == "Y" &amp;&amp; IsItem()</c>).</description></item>
/// <item><description><c>MProduct.getMMPolicy()</c> → <see cref="MProduct.GetMMPolicy"/>: the product-category policy
/// with the client fallback, the ported member whose body is the Java one.</description></item>
/// <item><description><c>MClient.MMPOLICY_FiFo</c> is a constant of the generated <c>X_AD_Client</c>, which the C#
/// generator does not emit; the port uses <see cref="MProductCategory.MMPOLICY_FiFo"/> (same name, same value
/// <c>"F"</c>), the substitution already used by the ported <c>MInOut</c>/<c>InOutGenerate</c>. Java's
/// <c>constant.equals(value)</c> is written <c>constant == value</c>, which is equivalent for a non-null
/// constant.</description></item>
/// <item><description><c>MTable.get(ctx, tableName).getPO(0, trxName)</c> → <see cref="MTable.Get(IDictionary{string,object?}, string?)"/>
/// followed by <see cref="MTable.GetPO(int, string?)"/>; both are nullable in the port and are dereferenced with
/// <c>!</c>, so a missing table/row fails exactly where Java's <c>NullPointerException</c> fires.</description></item>
/// </list>
/// <para>Null handling of Java's never-null <c>BigDecimal</c> columns: the generated C# models expose quantities as
/// <see cref="decimal"/>?, so Java's <c>signum()</c>/<c>compareTo</c> calls on storage quantities are written against
/// <c>value ?? 0m</c> (the substitution of the ported <c>MInOut</c> material-policy code). This turns Java's
/// <c>NullPointerException</c> on a null quantity into a zero quantity; documented once here. The same applies to
/// <c>MovementQty</c> negated with the null-lifted unary minus (Java's <c>negate()</c> would throw on null).</para>
/// <para>Java members kept although unused: the parameters <c>o_M_Warehouse_ID</c> and <c>isSOTrx</c> are never read by
/// the Java body (nor by this port) and are kept for call-site parity; the <see cref="IInventoryAllocation"/> returned by
/// <see cref="CreateMA"/> is likewise unused by Java's callers. <c>serialVersionUID</c> has no C# counterpart.</para>
/// <para>No Java member is omitted.</para>
/// </remarks>
public class StorageEngine
{
    /// <summary>Logger (Java's <c>protected static transient CLogger log</c>).</summary>
    protected static readonly CLogger log = CLogger.GetCLogger(typeof(StorageEngine));

    /// <summary>
    /// Creates the inventory transaction(s) and inventory-allocation rows of a document line and updates the storage
    /// quantities. Port of <c>createTransaction</c> (Java lines 50-123).
    /// </summary>
    /// <param name="docLine">Document line.</param>
    /// <param name="MovementType">Movement type; its second character is <c>'+'</c> for incoming transactions.</param>
    /// <param name="MovementDate">Movement date.</param>
    /// <param name="Qty">Quantity.</param>
    /// <param name="isReversal">Whether this is a reversal (the material policy check is skipped).</param>
    /// <param name="M_Warehouse_ID">Warehouse.</param>
    /// <param name="o_M_AttributeSetInstance_ID">Reservation attribute-set instance.</param>
    /// <param name="o_M_Warehouse_ID">Unused (Java keeps it for signature compatibility).</param>
    /// <param name="isSOTrx">Unused (Java keeps it for signature compatibility).</param>
    /// <exception cref="AdempiereException">A storage update failed (<c>MStorage.Add</c> returned
    /// <see langword="false"/>); Java throws the parameterless exception, reproduced here.</exception>
    public static void CreateTransaction(
        IDocumentLine docLine,
        string MovementType,
        DateTime? MovementDate,
        decimal? Qty,
        bool isReversal,
        int M_Warehouse_ID,
        int o_M_AttributeSetInstance_ID,
        int o_M_Warehouse_ID,
        bool isSOTrx)
    {
        var product = MProduct.Get(docLine.GetCtx(), docLine.M_Product_ID);
        //	Incoming Trx
        var incomingTrx = MovementType[1] == '+';   //	V+ Vendor Receipt

        if (product is not null && product.IsStockedProduct())
        {
            //Ignore the Material Policy when is Reverse Correction
            if (!isReversal)
            {
                CheckMaterialPolicy(docLine, MovementType, MovementDate, M_Warehouse_ID);
            }

            // Reservation ASI
            var reservationAttributeSetInstance_ID = o_M_AttributeSetInstance_ID;
            //
            if (docLine.M_AttributeSetInstance_ID == 0)
            {
                var mas = GetMA(docLine);
                for (var j = 0; j < mas.Length; j++)
                {
                    var ma = mas[j];
                    var QtyMA = ma.GetMovementQty();
                    if (!incomingTrx)   //	C- Customer Shipment - V- Vendor Return
                    {
                        QtyMA = -QtyMA;
                    }

                    //	Update Storage - see also VMatch.createMatchRecord
                    if (!MStorage.Add(docLine.GetCtx(), M_Warehouse_ID,
                            docLine.M_Locator_ID,
                            docLine.M_Product_ID,
                            ma.GetM_AttributeSetInstance_ID(), reservationAttributeSetInstance_ID,
                            QtyMA,
                            decimal.Zero,
                            decimal.Zero,
                            docLine.Get_TrxName()))
                    {
                        throw new AdempiereException(); //Cannot correct Inventory (MA)
                    }

                    Create(docLine, MovementType, MovementDate, ma.GetM_AttributeSetInstance_ID(), QtyMA);
                }
            }
            //	sLine.getM_AttributeSetInstance_ID() != 0
            //if (mtrx == null)
            else
            {
                if (!incomingTrx)   //	C- Customer Shipment - V- Vendor Return
                {
                    Qty = -Qty;
                }

                //	Fallback: Update Storage - see also VMatch.createMatchRecord
                if (!MStorage.Add(docLine.GetCtx(), M_Warehouse_ID,
                        docLine.M_Locator_ID,
                        docLine.M_Product_ID,
                        docLine.M_AttributeSetInstance_ID, reservationAttributeSetInstance_ID,
                        Qty, decimal.Zero, decimal.Zero, docLine.Get_TrxName()))
                {
                    throw new AdempiereException(); //Cannot correct Inventory (MA)
                }

                Create(docLine, MovementType, MovementDate, docLine.M_AttributeSetInstance_ID, Qty);
            }
        }   //	stock movement
    }

    /// <summary>
    /// Checks/applies the material policy of a line and creates its inventory-allocation rows. Port of
    /// <c>checkMaterialPolicy</c> (Java lines 127-220).
    /// </summary>
    /// <param name="line">Document line.</param>
    /// <param name="MovementType">Movement type.</param>
    /// <param name="MovementDate">Movement date.</param>
    /// <param name="M_Warehouse_ID">Warehouse.</param>
    /// <remarks>
    /// Java lines 142-145 are commented out in Java and are kept as comments (the missing-locator branch is therefore
    /// empty, exactly as in Java). Java line 212 is an empty statement in the <c>incomingTrx</c> case and is reproduced
    /// as an empty branch with a comment.
    /// </remarks>
    private static void CheckMaterialPolicy(
        IDocumentLine line,
        string MovementType,
        DateTime? MovementDate,
        int M_Warehouse_ID)
    {
        DeleteMA(line);

        //	Incoming Trx
        var incomingTrx = MovementType[1] == '+';   //	V+ Vendor Receipt
        var product = MProduct.Get(line.GetCtx(), line.M_Product_ID);

        //	Need to have Location
        if (line.M_Locator_ID == 0)
        {
            //MWarehouse w = MWarehouse.get(getCtx(), getM_Warehouse_ID());
            //line.setM_Warehouse_ID(M_Warehouse_ID);
            //line.setM_Locator_ID(getM_Locator_ID(line.getCtx(),line.getM_Warehouse_ID(), line.getM_Product_ID(),line.getM_AttributeSetInstance_ID(), incomingTrx ? Env.ZERO : line.getMovementQty(), line.get_TrxName()));
        }

        //	Attribute Set Instance
        //  Create an  Attribute Set Instance to any receipt FIFO/LIFO
        if (line.M_AttributeSetInstance_ID == 0)
        {
            //Validate Transaction
            if (incomingTrx)
            {
                MAttributeSetInstance? asi = null;
                //auto balance negative on hand
                var storages = MStorage.GetWarehouse(line.GetCtx(), M_Warehouse_ID, line.M_Product_ID, 0,
                    null, MProductCategory.MMPOLICY_FiFo == product!.GetMMPolicy(), false, line.M_Locator_ID,
                    line.Get_TrxName());
                foreach (var storage in storages)
                {
                    if ((storage.QtyOnHand ?? 0m) < 0m)
                    {
                        asi = new MAttributeSetInstance(line.GetCtx(), storage.M_AttributeSetInstance_ID,
                            line.Get_TrxName());
                        break;
                    }
                }

                //always create asi so fifo/lifo work.
                if (asi is null)
                {
                    asi = MAttributeSetInstance.Create(line.GetCtx(), product!, line.Get_TrxName());
                }

                line.M_AttributeSetInstance_ID = asi.M_AttributeSetInstance_ID;
                log.Config("New ASI=" + line);
                CreateMA(line, line.M_AttributeSetInstance_ID, line.GetMovementQty());
            }   // Create consume the Attribute Set Instance using policy FIFO/LIFO
            else
            {
                var MMPolicy = product!.GetMMPolicy();
                var minGuaranteeDate = MovementDate;
                var storages = MStorage.GetWarehouse(line.GetCtx(), M_Warehouse_ID, line.M_Product_ID,
                    line.M_AttributeSetInstance_ID,
                    minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == MMPolicy, true, line.M_Locator_ID,
                    line.Get_TrxName());
                var qtyToDeliver = line.GetMovementQty() ?? 0m;
                foreach (var storage in storages)
                {
                    if ((storage.QtyOnHand ?? 0m) >= qtyToDeliver)
                    {
                        CreateMA(line, storage.M_AttributeSetInstance_ID, qtyToDeliver);
                        qtyToDeliver = 0m;
                    }
                    else
                    {
                        CreateMA(line, storage.M_AttributeSetInstance_ID, storage.QtyOnHand);
                        qtyToDeliver -= storage.QtyOnHand ?? 0m;
                        log.Fine("QtyToDeliver=" + qtyToDeliver);
                    }

                    if (qtyToDeliver == 0m)
                    {
                        break;
                    }
                }

                if (qtyToDeliver != 0m)
                {
                    //deliver using new asi
                    var asi = MAttributeSetInstance.Create(line.GetCtx(), product!, line.Get_TrxName());
                    CreateMA(line, asi.M_AttributeSetInstance_ID, qtyToDeliver);
                }
            }   //	outgoing Trx
        }
        else
        {
            if (incomingTrx)
            {
                //	Java: empty statement.
            }
            else
            {
                CreateMA(line, line.M_AttributeSetInstance_ID, line.GetMovementQty());
            }
        }

        Save(line);
    }

    /// <summary>
    /// Gets the name of the inventory-allocation table of a line's table (Java's <c>getTableNameMA</c>, lines 222-225).
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The line table name followed by <c>MA</c>.</returns>
    private static string GetTableNameMA(IDocumentLine model)
    {
        return model.Get_TableName() + "MA";
    }

    /// <summary>
    /// Deletes the old inventory-allocation rows of a line (Java's <c>deleteMA</c>, lines 227-234).
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The number of deleted rows.</returns>
    private static int DeleteMA(IDocumentLine model)
    {
        var sql = "DELETE FROM " + GetTableNameMA(model) + " WHERE " + model.Get_TableName() + "_ID=?";
        var no = DB.ExecuteUpdateEx(sql, new object?[] { model.GetID() }, model.Get_TrxName());
        if (no > 0)
        {
            log.Config("Delete old #" + no);
        }

        return no;
    }

    /// <summary>
    /// Saves an inventory-allocation row (Java's <c>saveMA</c>, lines 236-239).
    /// </summary>
    /// <param name="ma">Inventory allocation.</param>
    private static void SaveMA(IInventoryAllocation ma)
    {
        ((PO)ma).SaveEx();
    }

    /// <summary>
    /// Saves a document line (Java's <c>save</c>, lines 241-244).
    /// </summary>
    /// <param name="line">Document line.</param>
    private static void Save(IDocumentLine line)
    {
        ((PO)line).SaveEx();
    }

    /// <summary>
    /// Creates and saves the inventory transaction of a line (Java's <c>create</c>, lines 246-255).
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <param name="MovementType">Movement type.</param>
    /// <param name="MovementDate">Movement date.</param>
    /// <param name="M_AttributeSetInstance_ID">Attribute-set instance.</param>
    /// <param name="Qty">Quantity.</param>
    private static void Create(IDocumentLine model, string MovementType, DateTime? MovementDate,
        int M_AttributeSetInstance_ID, decimal? Qty)
    {
        var mtrx = new MTransaction(model.GetCtx(), model.AD_Org_ID,
            MovementType, model.M_Locator_ID,
            model.M_Product_ID, M_AttributeSetInstance_ID,
            Qty, MovementDate, model.Get_TrxName());
        SetReferenceLine_ID(mtrx, model);
        mtrx.SaveEx();
    }

    /// <summary>
    /// Creates and saves an inventory-allocation row (Java's <c>createMA</c>, lines 257-273).
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <param name="M_AttributeSetInstance_ID">Attribute-set instance.</param>
    /// <param name="MovementQty">Movement quantity.</param>
    /// <returns>The created row, as an <see cref="IInventoryAllocation"/> (Java also returns it).</returns>
    /// <remarks>
    /// Java's <c>MTable.get(ctx, tableName).getPO(0, trxName)</c> is split in two statements so the nullable
    /// <see cref="MTable"/> and <see cref="PO"/> results can be asserted (<c>!</c>) exactly where Java would throw.
    /// </remarks>
    private static IInventoryAllocation CreateMA(IDocumentLine model, int M_AttributeSetInstance_ID,
        decimal? MovementQty)
    {
        var ctx = model.GetCtx();
        var tableName = GetTableNameMA(model);
        var trxName = model.Get_TrxName();

        var table = MTable.Get(ctx, tableName);
        IInventoryAllocation ma = (IInventoryAllocation)table!.GetPO(0, trxName)!;
        ma.SetAD_Org_ID(model.AD_Org_ID);
        SetReferenceLine_ID((PO)ma, model);
        ma.SetM_AttributeSetInstance_ID(M_AttributeSetInstance_ID);
        ma.SetMovementQty(MovementQty);

        SaveMA(ma);
        log.Fine("##: " + ma);

        return ma;
    }

    /// <summary>
    /// Reads the inventory-allocation rows of a line (Java's <c>getMA</c>, lines 275-290).
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The allocation rows, ordered by the reference-line column.</returns>
    /// <remarks>
    /// Java's <c>list.toArray(arr)</c> is reproduced with an index loop over the same list; the element cast is the
    /// <see cref="IInventoryAllocation"/> cast Java's generic <c>toArray</c> performs at runtime.
    /// </remarks>
    private static IInventoryAllocation[] GetMA(IDocumentLine model)
    {
        var ctx = model.GetCtx();
        var IDColumnName = model.Get_TableName() + "_ID";
        var tableName = GetTableNameMA(model);
        var trxName = model.Get_TrxName();

        var whereClause = IDColumnName + "=?";
        List<PO> list = new Query(ctx, tableName, whereClause, trxName)
            .SetClient_ID()
            .SetParameters(new object?[] { model.GetID() })
            .SetOrderBy(IDColumnName)
            .List<PO>();
        var arr = new IInventoryAllocation[list.Count];
        for (var i = 0; i < list.Count; i++)
        {
            arr[i] = (IInventoryAllocation)list[i];
        }

        return arr;
    }

    /// <summary>
    /// Sets the reference-line column of an inventory transaction/allocation row (Java's <c>setReferenceLine_ID</c>,
    /// lines 292-301).
    /// </summary>
    /// <param name="model">Inventory transaction or allocation row.</param>
    /// <param name="referenceLine">Document line (Java's <c>ref</c>; renamed because <c>ref</c> is a C# keyword).</param>
    /// <exception cref="AdempiereException">The row has no reference-line column for the document line's table.</exception>
    private static void SetReferenceLine_ID(PO model, IDocumentLine referenceLine)
    {
        var refColumnName = referenceLine.Get_TableName() + "_ID";
        if (model.GetColumnIndex(refColumnName) < 0)
        {
            throw new AdempiereException("Invalid inventory document line " + referenceLine);
        }

        model.Set_ValueOfColumn(refColumnName, referenceLine.GetID());
    }

    /// <summary>
    /// Sets the (default) locator based on the quantity. Port of <c>getM_Locator_ID</c> (Java lines 303-326).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_Warehouse_ID">Warehouse.</param>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="M_AttributeSetInstance_ID">Attribute-set instance.</param>
    /// <param name="Qty">Quantity.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The locator id (0 when neither an existing nor a default locator is found).</returns>
    /// <remarks>
    /// Java's <c>MWarehouse.get(ctx, M_Warehouse_ID)</c> and <c>getDefaultLocator()</c> return the ported
    /// <see cref="MWarehouse"/>? / <see cref="MLocator"/>; a missing warehouse throws where Java throws a
    /// <c>NullPointerException</c>.
    /// </remarks>
    public static int GetM_Locator_ID(
        IDictionary<string, object?> ctx,
        int M_Warehouse_ID,
        int M_Product_ID, int M_AttributeSetInstance_ID,
        decimal? Qty,
        string? trxName)
    {
        //	Get existing Location
        var M_Locator_ID = MStorage.GetM_Locator_ID(M_Warehouse_ID,
            M_Product_ID, M_AttributeSetInstance_ID,
            Qty, trxName);
        //	Get default Location
        if (M_Locator_ID == 0)
        {
            var wh = MWarehouse.Get(ctx, M_Warehouse_ID);
            M_Locator_ID = wh!.GetDefaultLocator().M_Locator_ID;
        }

        return M_Locator_ID;
    }   //	setM_Locator_ID
}
