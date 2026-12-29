using System.Text;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Merge controller: re-points every reference of a "from" record to a "to" record and deletes the obsolete one. Port of
/// <c>org.compiere.apps.form.Merge</c>.
/// </summary>
/// <remarks>
/// <para>Java is a plain controller (no Swing types): the view <c>VMerge</c> drives it. The port keeps the same shape —
/// the table lists, the merge transaction and the post-merge fix-ups.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java's method <c>merge(...)</c> cannot keep its name: C# forbids a member with the same name as its enclosing
/// type, so it is ported as <see cref="MergeRecords"/> (same parameters, same body). <c>mergeTable</c> stays
/// <see cref="MergeTable"/> and <c>postMerge</c> stays <see cref="PostMerge"/>.</item>
/// <item>Java's public fields <c>m_WindowNo</c>, <c>m_totalCount</c>, <c>m_errorLog</c>, <c>m_columnName</c> and
/// <c>m_deleteTables</c> become the properties <see cref="WindowNo"/>, <see cref="TotalCount"/>,
/// <see cref="ErrorLog"/>, <see cref="ColumnNames"/> and <see cref="DeleteTables"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Trx</c> is the ported <see cref="Trx"/>; the Java
/// <c>serialVersionUID</c> (a class that is not serialisable in practice) is kept as a private constant.</item>
/// <item><c>DB.prepareStatement(sql, trxName)</c>/<c>DB.executeUpdate(sql, trxName)</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/> with a parameter list and
/// <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?},string?,int)"/> with a named <c>trxName</c> (Java's
/// 1-based <c>ResultSet</c> ordinals become 0-based reader ordinals; <c>rs.close()</c>/<c>pstmt.close()</c> become
/// <c>using</c> scopes).</item>
/// <item><c>MStorage.Table_Name</c> and the <c>COLUMNNAME_*</c> constants are inherited from the generated
/// <c>X_M_Storage</c> row through the ported <see cref="MStorage"/>, exactly as in Java.</item>
/// <item>The static <c>String</c> constants become <see cref="string"/> constants and the static <c>String[]</c>
/// delete lists become static readonly arrays (their contents are still mutable, as in Java).</item>
/// <item>Java would throw a <see cref="NullReferenceException"/> in <c>mergeTable</c> when
/// <c>updateDeleteTable</c> was never called; the port treats a <see langword="null"/> <see cref="DeleteTables"/> as an
/// empty list instead (documented deviation).</item>
/// </list>
/// <para>The class has no nested type in Java.</para>
/// </remarks>
public class Merge
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 149783846292562740L;

    /// <summary>Logger (Java <c>public static CLogger log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(Merge));

    /// <summary>Organisation column name (Java <c>AD_ORG_ID</c>).</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Business partner column name (Java <c>C_BPARTNER_ID</c>).</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>User column name (Java <c>AD_USER_ID</c>).</summary>
    public const string AD_USER_ID = "AD_User_ID";

    /// <summary>Product column name (Java <c>M_PRODUCT_ID</c>).</summary>
    public const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Tables to delete (not update) for <c>AD_Org</c> (Java <c>s_delete_Org</c>).</summary>
    public static readonly string[] s_delete_Org = ["AD_OrgInfo", "AD_Role_OrgAccess"];

    /// <summary>Tables to delete (not update) for <c>AD_User</c> (Java <c>s_delete_User</c>).</summary>
    public static readonly string[] s_delete_User = ["AD_User_Roles"];

    /// <summary>Tables to delete (not update) for <c>C_BPartner</c> (Java <c>s_delete_BPartner</c>).</summary>
    public static readonly string[] s_delete_BPartner =
        ["C_BP_Employee_Acct", "C_BP_Vendor_Acct", "C_BP_Customer_Acct", "T_Aging"];

    /// <summary>Tables to delete (not update) for <c>M_Product</c> (Java <c>s_delete_Product</c>).</summary>
    public static readonly string[] s_delete_Product =
    [
        "M_Product_PO", "M_Replenish", "T_Replenish",
        "M_ProductPrice", "M_Product_Costing",
        "M_Cost", // teo_sarca [ 1704554 ]
        "M_Product_Trl", "M_Product_Acct", "M_Storage",
    ];

    /// <summary>Transaction of the running merge (Java <c>m_trx</c>).</summary>
    private Trx? m_trx;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int WindowNo { get; set; }

    /// <summary>Total number of changed records (Java <c>m_totalCount</c>).</summary>
    public int TotalCount { get; set; }

    /// <summary>Error log (Java <c>m_errorLog</c>).</summary>
    public StringBuilder ErrorLog { get; set; } = new();

    /// <summary>The column names offered by the form (Java <c>m_columnName</c>).</summary>
    public string[]? ColumnNames { get; set; }

    /// <summary>The tables to delete instead of update, for the selected column (Java <c>m_deleteTables</c>).</summary>
    public string[]? DeleteTables { get; set; }

    /// <summary>
    /// Selects the delete-instead-of-update table list for the merged column (Java <c>updateDeleteTable</c>).
    /// </summary>
    /// <param name="columnName">the merged column name.</param>
    public void UpdateDeleteTable(string columnName)
    {
        //	** Update **
        if (columnName == AD_ORG_ID)
        {
            DeleteTables = s_delete_Org;
        }
        else if (columnName == AD_USER_ID)
        {
            DeleteTables = s_delete_User;
        }
        else if (columnName == C_BPARTNER_ID)
        {
            DeleteTables = s_delete_BPartner;
        }
        else if (columnName == M_PRODUCT_ID)
        {
            DeleteTables = s_delete_Product;
        }
    }

    /// <summary>
    /// Merges the from record into the to record in every table that references the column, then deletes the from record
    /// (Java <c>merge</c>; renamed because a C# member cannot share its type's name).
    /// </summary>
    /// <param name="columnName">the column holding the reference (for example <c>C_BPartner_ID</c>).</param>
    /// <param name="from_ID">the record to merge away.</param>
    /// <param name="to_ID">the record to keep.</param>
    /// <returns>whether the merge committed.</returns>
    public bool MergeRecords(string columnName, int from_ID, int to_ID)
    {
        var tableName = columnName.Substring(0, columnName.Length - 3);
        log.Config(columnName
            + " - From=" + from_ID + ",To=" + to_ID);

        var success = true;
        TotalCount = 0;
        ErrorLog = new StringBuilder();
        var sql = "SELECT t.TableName, c.ColumnName "
            + "FROM AD_Table t"
            + " INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID) "
            + "WHERE t.IsView='N'"
                + " AND t.TableName NOT IN ('C_TaxDeclarationAcct')"
                + " AND ("
                + "(c.ColumnName=? AND c.IsKey='N')"		//	#1 - direct
            + " OR "
                + "c.AD_Reference_Value_ID IN "				//	Table Reference
                    + "(SELECT rt.AD_Reference_ID FROM AD_Ref_Table rt"
                    + " INNER JOIN AD_Column cc ON (rt.AD_Table_ID=cc.AD_Table_ID AND rt.AD_Key=cc.AD_Column_ID) "
                    + "WHERE cc.IsKey='Y' AND cc.ColumnName=?)"	//	#2
            + ") AND c.ColumnSQL IS NULL "
            + "ORDER BY t.LoadSeq DESC";

        try
        {
            var trx = Trx.Get(Trx.CreateTrxName("merge"), true)
                      ?? throw new InvalidOperationException("Could not create the merge transaction.");
            m_trx = trx;
            //
            using (var pstmt = DB.PrepareStatement(sql, new object?[] { columnName, columnName }, Trx.CreateTrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    var tName = rs.GetString(0);
                    var cName = rs.GetString(1);
                    if (!tableName.Equals(tName, StringComparison.Ordinal))	//	to be sure - sql should prevent it
                    {
                        var count = MergeTable(tName, cName, from_ID, to_ID);
                        if (count < 0)
                        {
                            success = false;
                        }
                        else
                        {
                            TotalCount += count;
                        }
                    }
                }
            }

            //
            log.Config("Success=" + success
                + " - " + columnName + " - From=" + from_ID + ",To=" + to_ID);
            if (success)
            {
                sql = "DELETE " + tableName + " WHERE " + columnName + "=" + from_ID;
                if (DB.ExecuteUpdate(sql, trxName: trx.TrxName) < 0)
                {
                    ErrorLog.Append(Env.NL).Append("DELETE ").Append(tableName)
                        .Append(" - ");
                    success = false;
                    log.Config(ErrorLog.ToString());
                    trx.Rollback();
                    return false;
                }
            }

            //
            if (success)
            {
                success = trx.Commit();
            }
            else
            {
                trx.Rollback();
            }

            trx.Close();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, columnName, ex);
            success = false;
        }

        return success;
    }	//	merge

    /// <summary>
    /// Re-points (or deletes) the from record's rows in one table (Java <c>mergeTable</c>).
    /// </summary>
    /// <param name="tableName">the table.</param>
    /// <param name="columnName">the referencing column.</param>
    /// <param name="from_ID">the record to merge away.</param>
    /// <param name="to_ID">the record to keep.</param>
    /// <returns>-1 for an error, otherwise the number of changed rows.</returns>
    public int MergeTable(string tableName, string columnName, int from_ID, int to_ID)
    {
        log.Fine(tableName + "." + columnName + " - From=" + from_ID + ",To=" + to_ID);
        var sql = "UPDATE " + tableName
            + " SET " + columnName + "=" + to_ID
            + " WHERE " + columnName + "=" + from_ID;
        var delete = false;
        foreach (var table in DeleteTables ?? [])
        {
            if (table == tableName)
            {
                delete = true;
                sql = "DELETE " + tableName + " WHERE " + columnName + "=" + from_ID;
            }
        }

        if (delete && MStorage.Table_Name == tableName && M_PRODUCT_ID == columnName)
        {
            sql += " AND " + MStorage.COLUMNNAME_M_AttributeSetInstance_ID + " = 0 "
                + " AND " + MStorage.COLUMNNAME_QtyOnHand + " = 0 "
                + " AND " + MStorage.COLUMNNAME_QtyOrdered + " = 0 "
                + " AND " + MStorage.COLUMNNAME_QtyReserved + " = 0 ";
        }

        // Delete newly created MCost records - teo_sarca [ 1704554 ]
        // With of new cost engine not is necessary delete when all have zero because the cost can be regenerate
        /*
        if (delete && X_M_Cost.Table_Name == TableName && M_PRODUCT_ID == ColumnName)
        {
            sql += " AND " + X_M_Cost.COLUMNNAME_CurrentCostPrice + "=0"
                + " AND " + X_M_Cost.COLUMNNAME_CurrentQty + "=0"
                + " AND " + X_M_Cost.COLUMNNAME_CumulatedAmt + "=0"
                + " AND " + X_M_Cost.COLUMNNAME_CumulatedQty + "=0";
        }
        */

        var count = DB.ExecuteUpdate(sql, trxName: m_trx!.TrxName);

        if (count < 0)
        {
            count = -1;
            ErrorLog.Append(Env.NL)
                .Append(delete ? "DELETE " : "UPDATE ")
                .Append(tableName).Append(" - ")
                .Append(" - ").Append(sql);
            log.Config(ErrorLog.ToString());
            m_trx!.Rollback();
        }

        log.Fine(count
                + (delete ? " -Delete- " : " -Update- ") + tableName);

        return count;
    }	//	mergeTable

    /// <summary>
    /// Fixes the kept record's aggregates after the merge (Java <c>postMerge</c>).
    /// </summary>
    /// <param name="columnName">the merged column.</param>
    /// <param name="to_ID">the kept record.</param>
    public void PostMerge(string columnName, int to_ID)
    {
        if (columnName == AD_ORG_ID)
        {
            //	Nothing to do, as in Java.
        }
        else if (columnName == AD_USER_ID)
        {
            //	Nothing to do, as in Java.
        }
        else if (columnName == C_BPARTNER_ID)
        {
            var bp = new MBPartner(Env.GetCtx(), to_ID, null);
            if (bp.GetID() != 0)
            {
                var payments = MPayment.GetOfBPartner(Env.GetCtx(), bp.C_BPartner_ID, null);
                foreach (var payment in payments)
                {
                    if (payment.TestAllocation())
                    {
                        payment.SaveEx();
                    }
                }

                var invoices = MInvoice.getOfBPartner(Env.GetCtx(), bp.C_BPartner_ID, null);
                foreach (var invoice in invoices)
                {
                    if (invoice.testAllocation())
                    {
                        invoice.SaveEx();
                    }
                }

                bp.SetTotalOpenBalance();
                bp.SetActualLifeTimeValue();
                bp.SaveEx();
            }
        }
        else if (columnName == M_PRODUCT_ID)
        {
            //	Nothing to do, as in Java.
        }
    }	//	postMerge
}
