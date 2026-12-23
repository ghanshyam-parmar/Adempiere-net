using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Title: Check BOM Structure (free of cycles).
/// Description: Tree cannot contain BOMs which are already referenced.
/// Port of <c>org.compiere.process.M_Product_BOM_Check</c> (187 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over
/// <see cref="System.Data.Common.DbDataReader"/>; <c>BigDecimal</c>/<c>Timestamp</c> do not appear in this class.</item>
/// <item><c>DB.prepareStatement(...)</c> with a single concatenated SQL text keeps that text unchanged; the statement is
/// disposed by a <c>using</c> declaration (Java's explicit <c>close()</c> calls in the finally path).</item>
/// <item><c>log.info/fine</c>/<c>log.log(Level.SEVERE, msg)</c> → <see cref="CLogger.Info(string)"/>/
/// <see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Log(LogLevel, string)"/>; the process logger is the inherited
/// <see cref="SvrProcess"/> <c>log</c> field.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the failure is thrown as
/// <see cref="AdempiereException"/> with the same message (the project convention used by the sibling process ports).</item>
/// <item><c>xp.setIsVerified(true)</c>: the generated <see cref="X_M_Product.IsVerified"/> column is getter-only in C# (Java's
/// generated setter writes the value layer), so the flag is written through the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the Java flag text <c>"Y"</c>.</item>
/// <item><c>xp.isBOM()</c> (Java's generated boolean accessor over <c>IsBOM</c>) → <c>xp.IsBOM == "Y"</c>; ADempiere stores
/// flags as <c>"Y"</c>/<c>"N"</c> and the project compares them as such.</item>
/// <item><c>DB.executeUpdate</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> (returns
/// <c>-1</c> on failure, like Java); <c>DB.rollback(false, trxName)</c> → <see cref="DB.Rollback(bool, string?)"/>.</item>
/// <item><c>CLogger.retrieveError()</c> → <see cref="CLogger.RetrieveError"/>; <c>ValueNamePair.getName()</c> →
/// <see cref="NamePair.Name"/>.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). The Java <c>prepare()</c> parameter loop's
/// empty <c>if</c> branch is folded into a single null test; the branch bodies are unchanged.</para>
/// </remarks>
public class M_Product_BOM_Check : SvrProcess
{
    /// <summary>The Record.</summary>
    private int p_Record_ID;

    /// <summary>The process instance.</summary>
    private int m_AD_PInstance_ID;

    /// <inheritdoc />
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is not null)
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_Record_ID = GetRecord_ID();
        m_AD_PInstance_ID = GetAD_PInstance_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql1 = null;
        var no = 0;

        log.Info("Check BOM Structure");

        //	Record ID is M_Product_ID of product to be tested
        var xp = new X_M_Product(GetCtx(), p_Record_ID, Get_TrxName());

        if (xp.IsBOM != "Y")
        {
            log.Info("NOT BOM Product");
            // No BOM - should not happen, but no problem
            xp.Set_ValueOfColumn(X_M_Product.COLUMNNAME_IsVerified, "Y"); //	setIsVerified (true)
            xp.Save(Get_TrxName());
            return "OK";
        }

        // Table to put all BOMs - duplicate will cause exception
        sql1 = new StringBuilder("DELETE FROM T_Selection2 WHERE Query_ID = 0 AND AD_PInstance_ID=" + m_AD_PInstance_ID);
        no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
        sql1 = new StringBuilder("INSERT INTO T_Selection2 (AD_PInstance_ID, Query_ID, T_Selection_ID) VALUES ("
                                 + m_AD_PInstance_ID
                                 + ", 0, "
                                 + p_Record_ID + ")");
        no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
        // Table of root modes
        sql1 = new StringBuilder("DELETE FROM T_Selection WHERE AD_PInstance_ID=" + m_AD_PInstance_ID);
        no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
        sql1 = new StringBuilder("INSERT INTO T_Selection (AD_PInstance_ID, T_Selection_ID) VALUES ("
                                 + m_AD_PInstance_ID
                                 + ", "
                                 + p_Record_ID + ")");
        no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());

        while (true)
        {
            //	Get count remaining on t_selection
            var countno = 0;
            try
            {
                using var pstmt = DB.PrepareStatement(
                    "SELECT COUNT(*) FROM T_Selection WHERE AD_PInstance_ID=" + m_AD_PInstance_ID,
                    parameters: null, trxName: Get_TrxName());
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    //	Java: rs.getInt(1); COUNT(*) is a bigint on PostgreSQL, so the value is converted.
                    countno = Convert.ToInt32(rs.GetValue(0), System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            catch (Exception e)
            {
                throw new Exception("count t_selection", e);
            }

            log.Fine("Count T_Selection =" + countno);

            if (countno == 0)
            {
                break;
            }

            try
            {
                // if any command fails (no==-1) break and inform failure
                // Insert BOM Nodes into "All" table
                sql1 = new StringBuilder("INSERT INTO T_Selection2 (AD_PInstance_ID, Query_ID, T_Selection_ID) "
                                         + "SELECT " + m_AD_PInstance_ID
                                         + ", 0, p.M_Product_ID FROM M_Product p WHERE IsBOM='Y' AND EXISTS "
                                         //+ "(SELECT * FROM M_Product_BOM b WHERE p.M_Product_ID=b.M_ProductBOM_ID AND b.M_Product_ID IN "
                                         + "(SELECT * FROM PP_Product_BOM b WHERE p.M_Product_ID=b.M_Product_ID AND b.M_Product_ID IN "
                                         + "(SELECT T_Selection_ID FROM T_Selection WHERE AD_PInstance_ID="
                                         + m_AD_PInstance_ID + "))");
                no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
                if (no == -1)
                {
                    RaiseError("InsertingRoot:ERROR", sql1.ToString());
                }

                // Insert BOM Nodes into temporary table
                sql1 = new StringBuilder("DELETE FROM T_Selection2 WHERE Query_ID = 1 AND AD_PInstance_ID="
                                         + m_AD_PInstance_ID);
                no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
                if (no == -1)
                {
                    RaiseError("InsertingRoot:ERROR", sql1.ToString());
                }

                sql1 = new StringBuilder("INSERT INTO T_Selection2 (AD_PInstance_ID, Query_ID, T_Selection_ID) "
                                         + "SELECT " + m_AD_PInstance_ID
                                         + ", 1, p.M_Product_ID FROM M_Product p WHERE IsBOM='Y' AND EXISTS "
                                         //+ "(SELECT * FROM M_Product_BOM b WHERE p.M_Product_ID=b.M_ProductBOM_ID AND b.M_Product_ID IN "
                                         + "(SELECT * FROM PP_Product_BOM b WHERE p.M_Product_ID=b.M_Product_ID AND b.M_Product_ID IN "
                                         + "(SELECT T_Selection_ID FROM T_Selection WHERE AD_PInstance_ID="
                                         + m_AD_PInstance_ID + "))");
                no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
                if (no == -1)
                {
                    RaiseError("InsertingRoot:ERROR", sql1.ToString());
                }

                // Copy into root table
                sql1 = new StringBuilder("DELETE FROM T_Selection WHERE AD_PInstance_ID=" + m_AD_PInstance_ID);
                no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
                if (no == -1)
                {
                    RaiseError("InsertingRoot:ERROR", sql1.ToString());
                }

                sql1 = new StringBuilder("INSERT INTO T_Selection (AD_PInstance_ID, T_Selection_ID) "
                                         + "SELECT " + m_AD_PInstance_ID + ", T_Selection_ID "
                                         + "FROM T_Selection2 WHERE Query_ID = 1 AND AD_PInstance_ID="
                                         + m_AD_PInstance_ID);
                no = DB.ExecuteUpdate(sql1.ToString(), parameters: null, trxName: Get_TrxName());
                if (no == -1)
                {
                    RaiseError("InsertingRoot:ERROR", sql1.ToString());
                }
            }
            catch (Exception e)
            {
                throw new Exception("root insert", e);
            }
        }

        // Finish process
        xp.Set_ValueOfColumn(X_M_Product.COLUMNNAME_IsVerified, "Y"); //	setIsVerified (true)
        xp.Save(Get_TrxName());
        return "OK";
    }	//	doIt

    /// <summary>
    /// Rolls back and throws the user error with the last logger error prefix and the SQL text.
    /// </summary>
    /// <param name="string1">Message prefix.</param>
    /// <param name="sql">SQL text.</param>
    /// <exception cref="AdempiereException">Always.</exception>
    private void RaiseError(string string1, string sql)
    {
        DB.Rollback(false, Get_TrxName());
        var msg = string1;
        var pp = CLogger.RetrieveError();
        if (pp is not null)
        {
            msg = pp.Name + " - ";
        }

        msg += sql;
        throw new AdempiereException(msg);
    }
}	//	M_Product_BOM_Check
