using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Update Quantity Count with final count plus picked quantity.
/// Port of <c>org.compiere.process.UpdateQuantityCount</c> (93 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> -&gt; <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>for (i ...) { if (para[i].getParameter() == null) ; else ... }</c> loop keeps its shape, and the Java empty
/// statement for a null parameter becomes an empty block with an explanatory comment (CS0642 forbids
/// <c>if (...) ;</c>). <c>log.log(Level.SEVERE, msg)</c> -&gt; <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>; <c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MInventory(ctx, id, trxName)</c>, <c>get_ID()</c>, <c>isProcessed()</c> and the
/// <c>AdempiereSystemError</c> throws -&gt; the ported <see cref="MInventory"/> constructor, <see cref="PO.GetID"/>,
/// the Y/N <c>Processed == "Y"</c> test, and <see cref="AdempiereSystemError"/> (which extends
/// <c>AdempiereException</c> in this port).</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> -&gt; <see cref="DB.ExecuteUpdate"/> with the explicit
/// <c>parameters: null, trxName:</c> arguments. The Java <c>throws Exception</c> declaration has no C# counterpart
/// (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the
/// <c>MInventoryLine m_line</c> field and the <c>MInventoryLine</c> import, which the Java class declares but never
/// assigns or reads (CS0169/CS0414 are errors here).</para>
/// </remarks>
public class UpdateQuantityCount : SvrProcess
{
    /// <summary>Physical Inventory Parameter.</summary>
    private int p_M_Inventory_ID;

    /// <summary>Physical Inventory.</summary>
    private MInventory m_inventory = null!;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java: empty statement (a null parameter value is ignored).
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_M_Inventory_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_Inventory_ID=" + p_M_Inventory_ID);

        m_inventory = new MInventory(GetCtx(), p_M_Inventory_ID, Get_TrxName());
        if (m_inventory.GetID() == 0)
        {
            throw new AdempiereSystemError("Not found: M_Inventory_ID=" + p_M_Inventory_ID);
        }

        if (m_inventory.Processed == "Y")
        {
            throw new AdempiereSystemError("@M_Inventory_ID@ @Processed@");
        }

        //	Update Quantity Count
        var sql1 = "UPDATE M_InventoryLine l "
                   + "SET QtyCount=COALESCE(SecondCountQty,FirstCountQty) + PickedQty "
                   + "WHERE M_Inventory_ID=" + p_M_Inventory_ID;
        var no = DB.ExecuteUpdate(sql1, parameters: null, trxName: Get_TrxName());
        log.Info("Update Quantity Count #" + no);

        //
        return "@M_Inventory_ID@ - #" + no;
    }	//	doIt
}	//	InventoryCountCreate
