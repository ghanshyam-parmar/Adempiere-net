using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Material transaction cross reference: fills <c>T_Transaction</c> with the attribute-set instances of the material
/// transactions that belong to the selected shipment, order or invoice.
/// Port of <c>org.compiere.process.TransactionXRef</c> (141 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the same three parameters (<c>Search_InOut_ID</c>, <c>Search_Order_ID</c>,
/// <c>Search_Invoice_ID</c>), the same three sub-selects, the same "Select one Parameter" error and the same
/// <c>INSERT INTO T_Transaction … SELECT … FROM M_Transaction_v</c> statement with the identical parameter columns.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>getParameterAsInt</c> → <see cref="SvrProcess.GetParameterAsInt(string?)"/>;
/// <c>getAD_PInstance_ID()</c> → <see cref="SvrProcess.GetAD_PInstance_ID"/>.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with a null parameter list (the call shape the ported <c>MInvoiceBatchLine</c> uses);
/// <c>log.fine/log.config</c> → the inherited <see cref="CLogger"/> <c>Fine</c>/<c>Config</c>.</item>
/// <item><c>AdempiereUserError</c> stays <see cref="AdempiereUserError"/>; Java's <c>throws Exception</c> has no C#
/// counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the Java trailing comment
/// <c>// Multi-Level</c> is kept because it documents the unimplemented recursion.</para>
/// </remarks>
public class TransactionXRef : SvrProcess
{
    /// <summary>Search InOut.</summary>
    private int p_Search_InOut_ID = 0;

    /// <summary>Search Order.</summary>
    private int p_Search_Order_ID = 0;

    /// <summary>Search Invoice.</summary>
    private int p_Search_Invoice_ID = 0;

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
                //  Nothing to do
            }
            else if ("Search_InOut_ID".Equals(name))
            {
                p_Search_InOut_ID = para[i].GetParameterAsInt();
            }
            else if ("Search_Order_ID".Equals(name))
            {
                p_Search_Order_ID = para[i].GetParameterAsInt();
            }
            else if ("Search_Invoice_ID".Equals(name))
            {
                p_Search_Invoice_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //  prepare

    /// <summary>
    /// Process it.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("M_InOut_ID=" + p_Search_InOut_ID + ", C_Order_ID=" + p_Search_Order_ID
            + ", C_Invoice_ID=" + p_Search_Invoice_ID);
        //
        if (p_Search_InOut_ID != 0)
        {
            InsertTrx(
                "SELECT NVL(ma.M_AttributeSetInstance_ID,iol.M_AttributeSetInstance_ID) "
                + "FROM M_InOutLine iol"
                + " LEFT OUTER JOIN M_InOutLineMA ma ON (iol.M_InOutLine_ID=ma.M_InOutLine_ID) "
                + "WHERE M_InOut_ID=" + p_Search_InOut_ID
                );
        }
        else if (p_Search_Order_ID != 0)
        {
            InsertTrx(
                "SELECT NVL(ma.M_AttributeSetInstance_ID,iol.M_AttributeSetInstance_ID) "
                + "FROM M_InOutLine iol"
                + " LEFT OUTER JOIN M_InOutLineMA ma ON (iol.M_InOutLine_ID=ma.M_InOutLine_ID) "
                + " INNER JOIN M_InOut io ON (iol.M_InOut_ID=io.M_InOut_ID)"
                + "WHERE io.C_Order_ID=" + p_Search_Order_ID
                );
        }
        else if (p_Search_Invoice_ID != 0)
        {
            InsertTrx(
                "SELECT NVL(ma.M_AttributeSetInstance_ID,iol.M_AttributeSetInstance_ID) "
                + "FROM M_InOutLine iol"
                + " LEFT OUTER JOIN M_InOutLineMA ma ON (iol.M_InOutLine_ID=ma.M_InOutLine_ID) "
                + " INNER JOIN C_InvoiceLine il ON (iol.M_InOutLine_ID=il.M_InOutLine_ID) "
                + "WHERE il.C_Invoice_ID=" + p_Search_Invoice_ID
                );
        }
        else
        {
            throw new AdempiereUserError("Select one Parameter");
        }

        //
        return "";
    }   //  doIt

    /// <summary>
    /// Get Trx.
    /// </summary>
    /// <param name="sqlSubSelect">SQL sub-select.</param>
    private void InsertTrx(string sqlSubSelect)
    {
        var sql = "INSERT INTO T_Transaction "
            + "(AD_PInstance_ID, M_Transaction_ID,"
            + " AD_Client_ID, AD_Org_ID, IsActive, Created,CreatedBy, Updated,UpdatedBy,"
            + " MovementType, M_Locator_ID, M_Product_ID, M_AttributeSetInstance_ID,"
            + " MovementDate, MovementQty,"
            + " M_InOutLine_ID, M_InOut_ID,"
            + " M_MovementLine_ID, M_Movement_ID,"
            + " M_InventoryLine_ID, M_Inventory_ID, "
            + " C_ProjectIssue_ID, C_Project_ID, "
            + " M_ProductionLine_ID, M_Production_ID, "
            + " Search_Order_ID, Search_Invoice_ID, Search_InOut_ID) "
            //	Data
            + "SELECT " + GetAD_PInstance_ID() + ", M_Transaction_ID,"
            + " AD_Client_ID, AD_Org_ID, IsActive, Created,CreatedBy, Updated,UpdatedBy,"
            + " MovementType, M_Locator_ID, M_Product_ID, M_AttributeSetInstance_ID,"
            + " MovementDate, MovementQty,"
            + " M_InOutLine_ID, M_InOut_ID, "
            + " M_MovementLine_ID, M_Movement_ID, "
            + " M_InventoryLine_ID, M_Inventory_ID, "
            + " C_ProjectIssue_ID, C_Project_ID, "
            + " M_ProductionLine_ID, M_Production_ID, "
            //	Parameter
            + p_Search_Order_ID + ", " + p_Search_Invoice_ID + "," + p_Search_InOut_ID + " "
            //
            + "FROM M_Transaction_v "
            + "WHERE M_AttributeSetInstance_ID > 0 AND M_AttributeSetInstance_ID IN ("
            + sqlSubSelect
            + ") ORDER BY M_Transaction_ID";
        //
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        log.Fine(sql);
        log.Config("#" + no);

        //	Multi-Level
    }   //  insertTrx
}   //  TransactionXRef
