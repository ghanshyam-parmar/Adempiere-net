using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Inventory Valuation Temporary Table.
/// Port of <c>org.compiere.process.T_InventoryValue_Create</c> (237 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the same four parameters, the same <c>prepare()</c>, the same sequence of SQL statements
/// (insert stocked products, constants, quantity on hand, valuation-date adjustment, zero-quantity delete, prices,
/// values), the same error/rollback handling and the same <c>@Created@</c> return value.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Timestamp</c> → <see cref="DateTime"/>?; the cast <c>(Timestamp)para[i].getParameter()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp"/>.</item>
/// <item><c>DB.executeUpdate(sql, trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object}?, string?, int)"/>
/// with <c>parameters: null</c>; it keeps Java's <c>-1</c> on failure, which the error checks test.</item>
/// <item><c>DB.prepareStatement(sql, ResultSet.TYPE_SCROLL_INSENSITIVE, ResultSet.CONCUR_UPDATABLE, trxName)</c> plus the
/// four <c>pstmt.set*</c> calls → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}?, string?, int)"/> binding
/// the same four positional values at prepare time (Java's result-set hints have no ADO.NET counterpart and are not
/// needed: the statement is only updated). <c>DB.close(pstmt)</c> → the <c>using</c> declaration.</item>
/// <item><c>p_DateValue.setHours(23)/setMinutes(59)/setSeconds(0)</c> → a new <see cref="DateTime"/> with the same
/// date at 23:59:00 (milliseconds kept, as Java keeps the nanos); see the remark below.</item>
/// <item><c>DB.commit/DB.rollback</c> → <see cref="DB.Commit"/>/<see cref="DB.Rollback"/>;
/// <c>CLogger.retrieveError()</c> → <see cref="CLogger.RetrieveError"/> (a <see cref="ValueNamePair"/>?);
/// <c>AdempiereUserError</c> → <see cref="AdempiereUserError"/>.</item>
/// </list>
/// <para>Substitution: Java mutates the parameter <c>Timestamp</c> object in place; <see cref="DateTime"/> is immutable,
/// so the field is replaced with the 23:59:00 value. Java would raise a <c>NullPointerException</c> on a missing
/// <c>DateValue</c> (the parameter is effectively mandatory); the port throws <see cref="ArgumentNullException"/> at the
/// same point.</para>
/// <para>Omitted Java members: the private field <c>p_Record_ID</c> (set once from <c>getRecord_ID()</c> and never read
/// in Java - a dead field, which the C# compiler reports as CS0414) and <c>serialVersionUID</c> (no Java
/// serialization). The <c>raiseError</c> parameter named <c>string</c> is renamed to <c>message</c> (a Java type name,
/// not allowed as a C# identifier).</para>
/// </remarks>
public class T_InventoryValue_Create : SvrProcess
{
    /// <summary>The Parameters.</summary>
    private int p_M_PriceList_Version_ID;

    /// <summary>The Parameters.</summary>
    private DateTime? p_DateValue;

    /// <summary>The Parameters.</summary>
    private int p_M_Warehouse_ID;

    /// <summary>The Parameters.</summary>
    private int p_C_Currency_ID;

    /// <summary>The Instance.</summary>
    private int p_PInstance_ID;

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
            else if ("M_PriceList_Version_ID".Equals(name))
            {
                p_M_PriceList_Version_ID = para[i].GetParameterAsInt();
            }
            else if ("DateValue".Equals(name))
            {
                p_DateValue = para[i].GetParameterAsTimestamp();
            }
            else if ("M_Warehouse_ID".Equals(name))
            {
                p_M_Warehouse_ID = para[i].GetParameterAsInt();
            }
            else if ("C_Currency_ID".Equals(name))
            {
                p_C_Currency_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
        p_PInstance_ID = GetAD_PInstance_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        string sqlupd;
        string sqlins;
        var cntu = 0;
        var cnti = 0;

        log.Info("Inventory Valuation Temporary Table");

        // Clear
        //	v_ResultStr := 'ClearTable';
        //	DELETE T_InventoryValue WHERE M_Warehouse_ID=p_M_Warehouse_ID;
        //	COMMIT;

        // Insert Products
        sqlins = "INSERT INTO T_InventoryValue "
                 + "(AD_Client_ID,AD_Org_ID, AD_PInstance_ID, M_Warehouse_ID,M_Product_ID) "
                 + "SELECT AD_Client_ID,AD_Org_ID," + p_PInstance_ID + "," + p_M_Warehouse_ID + ",M_Product_ID "
                 + "FROM M_Product "
                 + "WHERE IsStocked='Y'";
        cnti = DB.ExecuteUpdate(sqlins, parameters: null, trxName: Get_TrxName());
        if (cnti == 0)
        {
            return "@Created@ = 0";
        }
        if (cnti < 0)
        {
            RaiseError("InsertStockedProducts:ERROR", sqlins);
        }

        // Update Constants
        // En Oracle SET DateValue = TRUNC(?) + 0.9993, equivale a sumar 23:59 a la fecha
        if (p_DateValue is not DateTime dateValue)
        {
            throw new ArgumentNullException(nameof(p_DateValue));
        }
        p_DateValue = new DateTime(dateValue.Year, dateValue.Month, dateValue.Day,
            23, 59, 0, dateValue.Millisecond, dateValue.Kind);
        sqlupd = "UPDATE T_InventoryValue "
                 + "SET DateValue = ?, "
                 + "M_PriceList_Version_ID = ? , "
                 + "C_Currency_ID = ? "
                 + "WHERE M_Warehouse_ID = ?";
        try
        {
            using (var pstmt = DB.PrepareStatement(sqlupd,
                       new object?[] { p_DateValue, p_M_PriceList_Version_ID, p_C_Currency_ID, p_M_Warehouse_ID },
                       Get_TrxName()))
            {
                cntu = pstmt.ExecuteUpdate();
                if (cntu < 0)
                {
                    RaiseError("UpdateConstants:ERROR", sqlupd);
                }
            }
        }
        catch (Exception exception)
        {
            log.Severe(exception.Message);
        }
        //  Java's finally calls DB.close(pstmt); the using declaration above disposes it.

        // Get current QtyOnHand
        sqlupd = "UPDATE T_InventoryValue "
                 + "SET QtyOnHand = (SELECT SUM(QtyOnHand) FROM M_Storage s, M_Locator l "
                 + "WHERE T_InventoryValue.M_Product_ID=s.M_Product_ID "
                 + "AND l.M_Locator_ID=s.M_Locator_ID "
                 + "AND l.M_Warehouse_ID=T_InventoryValue.M_Warehouse_ID) "
                 + "WHERE T_InventoryValue.M_Warehouse_ID = " + p_M_Warehouse_ID;
        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu < 0)
        {
            RaiseError("GetQtyOnHand:ERROR", sqlupd);
        }

        // Adjust for Valuation Date
        sqlupd = "UPDATE T_InventoryValue "
                 + "SET QtyOnHand = "
                 + "(SELECT T_InventoryValue.QtyOnHand - NVL(SUM(t.MovementQty), 0) "
                 + "FROM M_Transaction t, M_Locator l "
                 + "WHERE t.M_Product_ID=T_InventoryValue.M_Product_ID "
                 // + "AND t.M_AttributeSetInstance_ID=T_InventoryValue.M_AttributeSetInstance_ID "
                 + "AND t.MovementDate > T_InventoryValue.DateValue "
                 + "AND t.M_Locator_ID=l.M_Locator_ID "
                 + "AND l.M_Warehouse_ID=T_InventoryValue.M_Warehouse_ID) "
                 + "WHERE	T_InventoryValue.M_Warehouse_ID = " + p_M_Warehouse_ID;
        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu < 0)
        {
            RaiseError("AdjustQtyOnHand:ERROR", sqlupd);
        }

        // Delete Records w/o OnHand Qty
        sqlupd = "DELETE T_InventoryValue "
                 + "WHERE QtyOnHand=0 "
                 + "OR QtyOnHand IS NULL";
        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu < 0)
        {
            RaiseError("DeleteZeroQtyOnHand:ERROR", sqlupd);
        }

        // Update Prices
        sqlupd = "UPDATE T_InventoryValue "
                 + "SET PricePO = "
                 + "(SELECT currencyConvert (po.PriceList,po.C_Currency_ID,T_InventoryValue.C_Currency_ID,T_InventoryValue.DateValue, null, T_InventoryValue.AD_Client_ID, T_InventoryValue.AD_Org_ID) "
                 + "FROM M_Product_PO po WHERE po.M_Product_ID=T_InventoryValue.M_Product_ID "
                 + "AND po.IsCurrentVendor='Y' AND po.C_BPartner_ID = (SELECT MIN(po1.C_BPartner_ID) FROM M_Product_PO po1 WHERE po1.M_Product_ID=T_InventoryValue.M_Product_ID AND po1.IsCurrentVendor='Y')), "
                 + "PriceList = "
                 + "(SELECT currencyConvert(pp.PriceList,pl.C_Currency_ID,T_InventoryValue.C_Currency_ID,T_InventoryValue.DateValue, null, T_InventoryValue.AD_Client_ID, T_InventoryValue.AD_Org_ID) "
                 + "FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp "
                 + "WHERE pp.M_Product_ID=T_InventoryValue.M_Product_ID AND pp.M_PriceList_Version_ID=T_InventoryValue.M_PriceList_Version_ID "
                 + "AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_ID "
                 + "AND plv.M_PriceList_ID=pl.M_PriceList_ID), "
                 + "PriceStd = "
                 + "(SELECT currencyConvert(pp.PriceStd,pl.C_Currency_ID,T_InventoryValue.C_Currency_ID,T_InventoryValue.DateValue, null, T_InventoryValue.AD_Client_ID, T_InventoryValue.AD_Org_ID) "
                 + "FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp "
                 + "WHERE pp.M_Product_ID=T_InventoryValue.M_Product_ID AND pp.M_PriceList_Version_ID=T_InventoryValue.M_PriceList_Version_ID "
                 + "AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_ID "
                 + "AND plv.M_PriceList_ID=pl.M_PriceList_ID), "
                 + "PriceLimit = "
                 + "(SELECT currencyConvert(pp.PriceLimit,pl.C_Currency_ID,T_InventoryValue.C_Currency_ID,T_InventoryValue.DateValue, null, T_InventoryValue.AD_Client_ID, T_InventoryValue.AD_Org_ID) "
                 + "FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp "
                 + "WHERE pp.M_Product_ID=T_InventoryValue.M_Product_ID AND pp.M_PriceList_Version_ID=T_InventoryValue.M_PriceList_Version_ID "
                 + "AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_ID "
                 + "AND plv.M_PriceList_ID=pl.M_PriceList_ID), "
                 + "CostStandard = "
                 + "(SELECT currencyConvert(pc.CurrentCostPrice,acs.C_Currency_ID,T_InventoryValue.C_Currency_ID,T_InventoryValue.DateValue, null, T_InventoryValue.AD_Client_ID, T_InventoryValue.AD_Org_ID) "
                 + "FROM AD_ClientInfo ci, C_AcctSchema acs, M_Product_Costing pc "
                 + "WHERE T_InventoryValue.AD_Client_ID=ci.AD_Client_ID AND ci.C_AcctSchema1_ID=acs.C_AcctSchema_ID "
                 + "AND acs.C_AcctSchema_ID=pc.C_AcctSchema_ID "
                 + "AND T_InventoryValue.M_Product_ID=pc.M_Product_ID) "
                 + "WHERE	T_InventoryValue.M_Warehouse_ID = " + p_M_Warehouse_ID;
        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu < 0)
        {
            RaiseError("GetPrices:ERROR", sqlupd);
        }

        // Update Values
        sqlupd = "UPDATE T_InventoryValue "
                 + "SET PricePOAmt = QtyOnHand * PricePO, "
                 + "PriceListAmt = QtyOnHand * PriceList, "
                 + "PriceStdAmt = QtyOnHand * PriceStd, "
                 + "PriceLimitAmt = QtyOnHand * PriceLimit, "
                 + "CostStandardAmt = QtyOnHand * CostStandard "
                 + "WHERE	M_Warehouse_ID = " + p_M_Warehouse_ID;
        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu < 0)
        {
            RaiseError("UpdateValue:ERROR", sqlupd);
        }

        DB.Commit(true, Get_TrxName());
        return "@Created@ = " + cntu;
    }   //	doIt

    /// <summary>
    /// Roll back and throw a user error with the SQL and any saved database error name.
    /// </summary>
    /// <param name="message">Error prefix.</param>
    /// <param name="sql">SQL statement.</param>
    private void RaiseError(string message, string sql)
    {
        DB.Rollback(false, Get_TrxName());
        var msg = message;
        var pp = CLogger.RetrieveError();
        if (pp is not null)
        {
            msg = pp.Name + " - ";
        }
        msg += sql;
        throw new AdempiereUserError(msg);
    }
}   //	T_InventoryValue_Create
