using System.Text;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create the (new) costing information.
/// Port of <c>org.compiere.process.M_Product_CostingUpdate</c> (293 Java lines).
/// </summary>
/// <remarks>
/// <para>Description:</para>
/// <code>
/// - (optionally) update FutureCostPrice according to Parameter
/// - (optionally) set CostStandard to FutureCostPrice
/// - set CurrentCostPrice to cost depending on primary AcctSchema
/// </code>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>DB.executeUpdate(sql, get_TrxName())</c> →
/// <see cref="DB.ExecuteUpdate"/> with <c>parameters: null</c>.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the port's base exception
/// <see cref="AdempiereException"/> is used for it (the same substitution as in the ported <c>CostUpdate</c>).</item>
/// <item><c>DB.rollback(false, get_TrxName())</c> → <see cref="DB.Rollback(bool, string?)"/>; the
/// <c>CLogger.retrieveError()</c> <c>ValueNamePair</c> is the ported <see cref="CLogger.RetrieveError"/> result and
/// <c>pp.getName()</c> is its <see cref="ValueNamePair.Name"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, string?)"/> and a
/// <c>using</c> reader; <c>rs.getString(1)</c> is the 0-based <c>rs.GetString(0)</c> with a SQL-NULL guard, because
/// Java returns <see langword="null"/> for SQL NULL while ADO.NET throws.</item>
/// <item>Java's <c>p_SetFutureCostTo.equals(...)</c>/<c>p_SetStandardCost.equals(...)</c> would throw a
/// <c>NullPointerException</c> when the parameter was not supplied. The fields are normalized to
/// <see cref="string.Empty"/> first (the same pattern as the ported <c>CostUpdate</c>) and compared with
/// <c>string.Equals(..., StringComparison.Ordinal)</c>, which takes Java's <c>else</c> branch instead.</item>
/// <item>Omitted: the Java field <c>p_Record_ID</c>, which is assigned from <c>getRecord_ID()</c> in <c>prepare</c> and
/// never read afterwards (it would be an unused member here). The commented-out SQL block inside the <c>"LL"</c>
/// branch is a Java comment, not part of the built statement, and is therefore not copied.</item>
/// </list>
/// </remarks>
public class M_Product_CostingUpdate : SvrProcess
{
    /// <summary>Client.</summary>
    private int p_AD_Client_ID = -1;

    /// <summary>Product Category.</summary>
    private int p_M_Product_Category_ID = -1;

    /// <summary>Set Future Cost To.</summary>
    private string? p_SetFutureCostTo;

    /// <summary>Price List Version.</summary>
    private int p_M_PriceList_Version_ID = -1;

    /// <summary>Set Standard Cost.</summary>
    private string? p_SetStandardCost;

    /// <summary>Costing Method.</summary>
    private string? v_CostingMethod;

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
            else if ("AD_Client_ID".Equals(name))
            {
                p_AD_Client_ID = para[i].GetParameterAsInt();
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                p_M_Product_Category_ID = para[i].GetParameterAsInt();
            }
            else if ("SetFutureCostTo".Equals(name))
            {
                p_SetFutureCostTo = para[i].GetParameterAsString();
            }
            else if ("M_PriceList_Version_ID".Equals(name))
            {
                p_M_PriceList_Version_ID = para[i].GetParameterAsInt();
            }
            else if ("SetStandardCost".Equals(name))
            {
                p_SetStandardCost = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        //	Java: p_Record_ID = getRecord_ID(); — the field is never read, so it is not ported.
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var no1 = 0;
        var no2 = 0;

        log.Info("Create the (new) costing information");

        // ==========	(1) Set Future Cost To	==========

        p_SetFutureCostTo ??= string.Empty;
        if (string.Equals(p_SetFutureCostTo, "S", StringComparison.Ordinal))
        {
            //	S 	- Standard Cost
            log.Info("Set to Standard Cost");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = CostStandard " +
                "WHERE AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID= " + p_M_Product_Category_ID + " " +
                "AND p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to Standard Cost:ERROR", sql.ToString());
            }
        }
        else if (string.Equals(p_SetFutureCostTo, "DP", StringComparison.Ordinal))
        {
            // DP	- Difference PO
            log.Info("Set to Difference PO");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = CostStandard + (CostStandardPOAmt/CostStandardPOQty) " +
                "WHERE CostStandardPOQty <> 0 AND " +
                "CostStandardPOAmt <> 0 AND " +
                "AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " AND " +
                "p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to Difference PO:ERROR", sql.ToString());
            }
        }
        else if (string.Equals(p_SetFutureCostTo, "DI", StringComparison.Ordinal))
        {
            // DI	- Difference Invoice
            log.Info("Set to Difference Inv");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = CostStandard + (CostStandardCumAmt/CostStandardCumQty) " +
                "WHERE CostStandardCumQty <> 0 AND " +
                "CostStandardCumAmt <> 0 AND " +
                "AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " AND " +
                "p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to Difference Inv:ERROR", sql.ToString());
            }
        }
        else if (string.Equals(p_SetFutureCostTo, "P", StringComparison.Ordinal))
        {
            // P	- Last PO Price
            log.Info("Set to PO Price");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = PriceLastPO " +
                "WHERE PriceLastPO <> 0 AND " +
                "AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " AND " +
                "p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to PO Price:ERROR", sql.ToString());
            }
        }
        else if (string.Equals(p_SetFutureCostTo, "I", StringComparison.Ordinal))
        {
            // L	- Last Inv Price
            log.Info("Set to Inv Price");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = PriceLastInv " +
                "WHERE PriceLastInv <> 0 AND " +
                "AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " AND " +
                "p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to Inv Price:ERROR", sql.ToString());
            }
        }
        else if (string.Equals(p_SetFutureCostTo, "A", StringComparison.Ordinal))
        {
            // A	- Average Cost
            log.Info("Set to Average Cost");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = CostAverage " +
                "WHERE CostAverage <> 0 AND " +
                "AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " AND " +
                "p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to Average Cost:ERROR", sql.ToString());
            }
        }
        else if (string.Equals(p_SetFutureCostTo, "LL", StringComparison.Ordinal) && p_M_PriceList_Version_ID > 0)
        {
            // A	- Average Cost
            log.Info("Set to PriceList " + p_M_PriceList_Version_ID);
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET FutureCostPrice = " +
                "(SELECT pp.PriceLimit " +
                "FROM M_ProductPrice pp " +
                "WHERE pp.M_PriceList_Version_ID=" + p_M_PriceList_Version_ID + " AND " +
                "pp.M_Product_ID=M_Product_Costing.M_Product_ID)" +
                "WHERE	AD_Client_ID=" + p_AD_Client_ID + " " +
                // we have a price
                "AND EXISTS (SELECT * FROM M_ProductPrice pp " +
                "WHERE pp.M_PriceList_Version_ID=" + p_M_PriceList_Version_ID + " " +
                "AND pp.M_Product_ID=M_Product_Costing.M_Product_ID) " +
                // and the same currency
                "AND EXISTS (SELECT * FROM C_AcctSchema a, M_PriceList pl, M_PriceList_Version pv " +
                "WHERE a.C_AcctSchema_ID=M_Product_CostingUpdate.C_AcctSchema_ID " +
                "AND pv.M_PriceList_Version_ID=" + p_M_PriceList_Version_ID + " " +
                "AND pv.M_PriceList_ID=pl.M_PriceList_ID " +
                "AND pl.C_Currency_ID=a.C_Currency_ID) " +
                "AND (" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " " +
                "AND p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                RaiseError("Set to Average Cost:ERROR", sql.ToString());
            }
        }
        else
        {
            log.Info("SetFutureCostTo=" + p_SetFutureCostTo + " ?");
        }

        log.Info(" - Updated: " + no);

        // ==========	(2) SetStandardCost	==========
        p_SetStandardCost ??= string.Empty;
        if (string.Equals(p_SetStandardCost, "Y", StringComparison.Ordinal))
        {
            // A	- Average Cost
            log.Info("Set Standard Cost");
            sql = new StringBuilder(
                "UPDATE M_Product_Costing " +
                "SET CostStandard = FutureCostPrice " +
                "WHERE AD_Client_ID=" + p_AD_Client_ID + " AND " +
                "(" + p_M_Product_Category_ID + " = -1 OR " +
                "EXISTS (SELECT * FROM M_Product p " +
                "WHERE p.M_Product_Category_ID=" + p_M_Product_Category_ID + " AND " +
                "p.M_Product_ID=M_Product_Costing.M_Product_ID))");
            no1 = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no1 == -1)
            {
                RaiseError("Set Standard Cost", sql.ToString());
            }
        }

        // ==========	(3) Update CurrentCostPrice depending on Costing Method ==========
        try
        {
            using var pstmt = DB.PrepareStatement(
                "SELECT a.CostingMethod " +
                "FROM C_AcctSchema a, AD_ClientInfo ci " +
                "WHERE a.C_AcctSchema_ID=ci.C_AcctSchema1_ID AND " +
                "ci.AD_Client_ID=" + p_AD_Client_ID, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                v_CostingMethod = rs.IsDBNull(0) ? null : rs.GetString(0);
            }
        }
        catch (Exception e)
        {
            throw new Exception("select CostingMethod", e);
        }

        // (A)verage (S)tandard
        log.Info("Update Current Cost " + v_CostingMethod);
        log.Info("Set Standard Cost");
        sql = new StringBuilder(
            "UPDATE M_Product_Costing " +
            "SET CurrentCostPrice = " +
            "DECODE ('" + v_CostingMethod + "', 'A', CostAverage, CostStandard) " +
            "WHERE AD_Client_ID=" + p_AD_Client_ID);
        no2 = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no2 == -1)
        {
            RaiseError("Set Standard Cost", sql.ToString());
        }

        log.Info(" - Updated: " + no2);

        return "@Updated@: " + no + "/" + no1;
    }	//	doIt

    /// <summary>
    /// Rollback and raise the user error with the failing SQL.
    /// </summary>
    /// <param name="message">Error message.</param>
    /// <param name="sql">SQL that failed.</param>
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
        throw new AdempiereException(msg);
    }
}	//	M_Product_CostingUpdate
