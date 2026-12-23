using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Update existing Inventory Count List with current Book value.
/// Port of <c>org.compiere.process.InventoryCountUpdate</c> (180 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>InventoryCountUpdateAbstract</c>. That abstract class is not on disk as a
/// separate type in the port: its parameter names, fields, getters, setters and <c>prepare()</c> are folded into this class
/// and <see cref="Prepare"/> reads them with the ported <see cref="SvrProcess.GetParameterAsString(string)"/>/
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/> accessors.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over
/// <see cref="System.Data.Common.DbDataReader"/> (disposed by <c>using</c> declarations, which replace Java's explicit
/// <c>close()</c> calls and its finally block).</item>
/// <item><c>DB.executeUpdate</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> (returns
/// <c>-1</c> on failure, like Java). The SQL text is kept verbatim, including the PostgreSQL row-constructor
/// <c>SET (QtyBook,QtyCount) = (SELECT ...)</c>.</item>
/// <item><c>log.info</c>/<c>log.log(Level.SEVERE, sql, e)</c> → <see cref="CLogger.Info(string)"/>/
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><c>AdempiereSystemError</c> is not ported as a separate type; the failure is thrown as
/// <see cref="AdempiereException"/> with the same message (the project convention used by the sibling process ports).</item>
/// <item><c>"Z".equals(getInventoryCountSet())</c> → <see cref="string.Equals(string?, string?, StringComparison)"/>, which
/// is null-safe exactly like Java's constant-first comparison.</item>
/// </list>
/// <para><b>Absent dependency — <c>MInventoryLineMA</c>:</b> the model is not ported, so its two members used here are
/// reproduced over the generated <see cref="X_M_InventoryLineMA"/> row, following the same substitution the ported
/// <see cref="MInventory"/> documents: <c>deleteInventoryMA</c> becomes <see cref="DeleteInventoryMA"/> with Java's SQL (the
/// inventory id bound as a parameter, the project's SQL convention) and Java's parent constructor
/// <c>MInventoryLineMA(MInventoryLine, ASI, MovementQty)</c> becomes <see cref="CreateInventoryLineMA"/>, which writes the
/// client/organization/line/attribute-set columns through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> and the
/// movement quantity through the generated property.</para>
/// <para>Transcription notes: <c>MStorage.getQtyOnHand()</c> is never <see langword="null"/> in Java (column value), while the
/// generated C# column is <see cref="decimal"/>?; it is read once per storage row with a <c>0m</c> fallback, which keeps
/// Java's <c>signum() == 0</c> test. <c>inventoryLine.setQtyBook(onHand)</c> writes the getter-only generated
/// <c>QtyBook</c> column through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (as the ported
/// <see cref="MInventoryLine"/> documents), and <c>setQtyCount</c> is the ported <see cref="MInventoryLine.SetQtyCount"/>
/// method. Java's <c>if (!inventoryLineMA.save()) ;</c> has an empty body and is kept as the plain save call.</para>
/// <para>Omitted Java members: the generated abstract setters (the Java class never calls them);
/// <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class InventoryCountUpdate : SvrProcess
{
    /// <summary>Parameter Name for Set Inventory Count to.</summary>
    private const string INVENTORYCOUNTSET = "InventoryCountSet";

    /// <summary>Parameter Name for Is Update Count Qty.</summary>
    private const string ISUPDATECOUNTQTY = "IsUpdateCountQty";

    /// <summary>Parameter Value for Set Inventory Count to.</summary>
    private string? inventoryCountSet;

    /// <summary>Parameter Value for Is Update Count Qty.</summary>
    private bool isUpdateCountQty;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        //	super.prepare(): the generated InventoryCountUpdateAbstract reads the same parameters.
        inventoryCountSet = GetParameterAsString(INVENTORYCOUNTSET);
        isUpdateCountQty = GetParameterAsBoolean(ISUPDATECOUNTQTY);
    }	//	prepare

    /// <summary>Getter Parameter Value for Set Inventory Count to.</summary>
    /// <returns>Set inventory count to.</returns>
    protected string? GetInventoryCountSet() => inventoryCountSet;

    /// <summary>Getter Parameter Value for Is Update Count Qty.</summary>
    /// <returns>Whether the count quantity is updated.</returns>
    protected bool IsUpdateCountQty() => isUpdateCountQty;

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_Inventory_ID=" + GetRecord_ID());
        var inventory = new MInventory(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (inventory.GetID() == 0)
        {
            //	Java: throw new AdempiereSystemError ("Not found: M_Inventory_ID=" + getRecord_ID());
            throw new AdempiereException("Not found: M_Inventory_ID=" + GetRecord_ID());
        }

        //	Multiple Lines for one item
        var sql = "UPDATE M_InventoryLine SET IsActive='N' "
                  + "WHERE M_Inventory_ID=" + GetRecord_ID()
                  + " AND (M_Product_ID, M_Locator_ID, M_AttributeSetInstance_ID) IN "
                  + "(SELECT M_Product_ID, M_Locator_ID, M_AttributeSetInstance_ID "
                  + "FROM M_InventoryLine "
                  + "WHERE M_Inventory_ID=" + GetRecord_ID()
                  + " GROUP BY M_Product_ID, M_Locator_ID, M_AttributeSetInstance_ID "
                  + "HAVING COUNT(*) > 1)";
        var multiple = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        log.Info("Multiple=" + multiple);

        var deleteInventoryMA = DeleteInventoryMA(GetRecord_ID(), Get_TrxName());
        log.Info("DeletedMA=" + deleteInventoryMA);

        //	ASI
        sql = "UPDATE M_InventoryLine l "
              + "SET (QtyBook,QtyCount) = "
              + "(SELECT QtyOnHand, "
              + (IsUpdateCountQty() ? "s.QtyOnHand" : "l.QtyCount") + " FROM M_Storage s "
              + "WHERE s.M_Product_ID=l.M_Product_ID AND s.M_Locator_ID=l.M_Locator_ID"
              + " AND s.M_AttributeSetInstance_ID=l.M_AttributeSetInstance_ID),"
              + " Updated=SysDate,"
              + " UpdatedBy=" + GetAD_User_ID()
              //
              + " WHERE M_Inventory_ID=" + GetRecord_ID()
              + " AND EXISTS (SELECT * FROM M_Storage s "
              + "WHERE s.M_Product_ID=l.M_Product_ID AND s.M_Locator_ID=l.M_Locator_ID"
              + " AND s.M_AttributeSetInstance_ID=l.M_AttributeSetInstance_ID)";
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        log.Info("Update with ASI=" + no);

        //	No ASI
        var noMA = UpdateWithMA();

        //	Set Count to Zero
        if (IsUpdateCountQty() && string.Equals("Z", GetInventoryCountSet(), StringComparison.Ordinal))
        {
            sql = "UPDATE M_InventoryLine l "
                  + "SET QtyCount=0 "
                  + "WHERE M_Inventory_ID=" + GetRecord_ID();
            no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
            log.Info("Set Count to Zero=" + no);
        }

        if (multiple > 0)
        {
            return "@M_InventoryLine_ID@ - #" + (no + noMA) + " --> @InventoryProductMultiple@";
        }

        return "@M_InventoryLine_ID@ - #" + no;
    }	//	doIt

    /// <summary>
    /// Update Inventory Lines With Material Allocation.
    /// </summary>
    /// <returns>no updated.</returns>
    private int UpdateWithMA()
    {
        var no = 0;
        //
        const string sql = "SELECT * FROM M_InventoryLine WHERE M_Inventory_ID=? AND M_AttributeSetInstance_ID=0";
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, [GetRecord_ID()], Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var inventoryLine = new MInventoryLine(GetCtx(), resultSet, Get_TrxName());
                var onHand = 0m; //	Java: Env.ZERO
                var storages = MStorage.GetAll(GetCtx(), inventoryLine.M_Product_ID, inventoryLine.M_Locator_ID,
                    Get_TrxName());
                X_M_InventoryLineMA? inventoryLineMA = null;
                for (var i = 0; i < storages.Length; i++)
                {
                    var storage = storages[i];
                    //	Java: storage.getQtyOnHand().signum() == 0; the generated column is nullable, Java's is not.
                    var storageQtyOnHand = storage.QtyOnHand ?? 0m;
                    if (storageQtyOnHand == 0m)
                    {
                        continue;
                    }

                    onHand = onHand + storageQtyOnHand;
                    //	No ASI
                    if (storage.M_AttributeSetInstance_ID == 0
                        && storages.Length == 1)
                    {
                        continue;
                    }

                    //	Save ASI
                    inventoryLineMA = CreateInventoryLineMA(inventoryLine,
                        storage.M_AttributeSetInstance_ID, storageQtyOnHand);
                    inventoryLineMA.Save();	//	Java: if (!inventoryLineMA.save()) ;
                }

                //	Java: inventoryLine.setQtyBook(onHand)
                inventoryLine.Set_ValueOfColumn(X_M_InventoryLine.COLUMNNAME_QtyBook, onHand);
                if (IsUpdateCountQty())
                {
                    inventoryLine.SetQtyCount(onHand);
                }

                if (inventoryLine.Save())
                {
                    no++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //
        log.Info("#" + no);
        return no;
    }	//	updateWithMA

    // ---------------------------------------------------------------- substitutes for the absent MInventoryLineMA model

    /// <summary>
    /// Delete all Material Allocation for Inventory (Java <c>MInventoryLineMA.deleteInventoryMA</c>).
    /// </summary>
    /// <param name="mInventoryId">Inventory.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>number of rows deleted or -1 for error.</returns>
    private static int DeleteInventoryMA(int mInventoryId, string? trxName)
    {
        const string sql = "DELETE FROM M_InventoryLineMA ma WHERE EXISTS "
                           + "(SELECT * FROM M_InventoryLine l WHERE l.M_InventoryLine_ID=ma.M_InventoryLine_ID"
                           + " AND M_Inventory_ID=?)";
        return DB.ExecuteUpdate(sql, [mInventoryId], trxName);
    }	//	deleteInventoryMA

    /// <summary>
    /// Creates a material allocation for an inventory line (Java <c>new MInventoryLineMA(line, asi, qty)</c>).
    /// </summary>
    /// <param name="parent">parent inventory line.</param>
    /// <param name="mAttributeSetInstanceId">attribute set instance.</param>
    /// <param name="movementQty">Movement quantity.</param>
    /// <returns>The allocation row (unsaved).</returns>
    private static X_M_InventoryLineMA CreateInventoryLineMA(MInventoryLine parent, int mAttributeSetInstanceId,
        decimal movementQty)
    {
        var ma = new X_M_InventoryLineMA(parent.GetCtx(), 0, parent.Get_TrxName());
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_AD_Client_ID, parent.AD_Client_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_AD_Org_ID, parent.AD_Org_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_M_InventoryLine_ID, parent.M_InventoryLine_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        ma.MovementQty = movementQty;
        return ma;
    }	//	MInventoryLineMA
}	//	InventoryCountUpdate
