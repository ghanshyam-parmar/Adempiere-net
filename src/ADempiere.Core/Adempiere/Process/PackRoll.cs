using System.Globalization;
using System.Text;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Reverse Package Install.
/// Port of <c>org.adempiere.pipo.PackRoll</c> (523 Java lines).
/// </summary>
/// <remarks>
/// The process uninstalls an imported 2pack package: it marks <c>AD_Package_Imp.PK_Status</c> as
/// <c>Uninstalling</c>/<c>Uninstalled</c>, restores files from <c>AD_Package_Imp_Backup</c>, restores the backed-up column
/// values of updated records, inactivates records the package created, and flags the processed backup/detail rows with
/// <c>Uninstall='Y'</c>.
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; the SQL text is concatenated exactly as in Java (including the
/// leading spaces of the Java literals).</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, string?)"/> plus
/// <see cref="System.Data.Common.DbDataReader"/>; Java's <c>rs.getString("X")</c>/<c>rs.getInt("X")</c> use
/// <c>DbDataReader.GetOrdinal</c> once per query, then <see cref="System.Data.Common.DbDataReader.GetString(int)"/> and
/// JDBC-like <see cref="Convert.ToInt32(object?, IFormatProvider)"/>; the
/// <c>try { … } finally { if (pstmt != null) pstmt.close(); }</c> blocks → <c>using</c> declarations.</item>
/// <item><c>DB.executeUpdate(sql, trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with <c>parameters: null</c> (Java passes <c>null</c> there for the auto-commit connection);
/// <c>DB.getSQLValueString(trxName, sql, param)</c> → <see cref="DB.GetSQLValueStringEx(string, string, object?[])"/>.</item>
/// <item><c>java.io.FileInputStream</c>/<c>FileOutputStream</c> → <see cref="FileStream"/>;
/// <c>InputStream</c>/<c>OutputStream</c> → <see cref="FileStream"/>?; <c>System.out.println</c> →
/// <see cref="Console.WriteLine(string)"/>; <c>FileNotFoundException</c> stays <see cref="FileNotFoundException"/>.</item>
/// <item><c>log.log(Level.SEVERE, …)</c> → <c>log.Log(LogLevel.Severe, …)</c>; <c>log.info</c> → <c>log.Info</c>.</item>
/// <item><c>Env.getAD_User_ID(Env.getCtx())</c> → <see cref="Env.GetAD_User_ID(IDictionary{string, object?}?)"/>.</item>
/// <item>Java's package-private fields <c>sql</c>, <c>sqlB</c>, <c>columnIDName</c>, <c>sqlC</c>, <c>sqlD</c> are private
/// here: no other ported class reads them (Java's package visibility has no counterpart user).</item>
/// <item>Java compares strings with <c>compareTo(...) == 0</c>/<c>equals(...)</c>; the port uses ordinal
/// <see cref="string.Equals(string?, string?, StringComparison)"/> and <c>==</c>. The dictionary lookups below return
/// <see langword="null"/> when a row is missing, which Java would dereference with a <c>NullPointerException</c>; the port
/// compares null-safely and documents it here instead of adding a check that Java does not have.</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item><c>private String m_Processing</c>: <c>prepare()</c> assigns it from the <c>Processing</c> parameter and nothing
/// ever reads it. Storing it would be an unused private field (CS0414), so the field is omitted while the
/// <c>"Processing"</c> branch is kept, which preserves the parameter validation (an unknown parameter still logs).</item>
/// <item>The <c>int no</c> results of <c>DB.executeUpdate</c> are assigned and never read by the Java code; they are kept
/// as assignments (the precedent of the sibling process ports) so the line sequence matches.</item>
/// </list>
/// <para>
/// Reuse: <c>PackRoll</c> does not use <c>PackIn</c>/<c>PackOut</c>/<c>PackInHandler</c>. It works directly on the
/// <c>AD_Package_Imp</c>/<c>AD_Package_Imp_Detail</c>/<c>AD_Package_Imp_Backup</c> tables; <c>PackInHandler</c> parses the
/// 2pack XML and keeps its state in private members, and <c>PackOut</c> builds a package, so neither exposes anything this
/// reversal process could reuse (Java's <c>PackRoll</c> reuses nothing either - only <c>DB</c>, <c>Env</c>,
/// <c>SvrProcess</c>). The file copy helpers are local to this class in Java and stay local here.
/// </para>
/// </remarks>
public class PackRoll : SvrProcess
{
    /// <summary>Package from Record.</summary>
    private int m_AD_Package_Imp_ID = 0;

    /// <summary>Detail query (Java <c>sql</c>).</summary>
    private StringBuilder? sql = null;

    /// <summary>Backup query (Java <c>sqlB</c>).</summary>
    private StringBuilder? sqlB = null;

    /// <summary>Key column name of the current table (Java <c>columnIDName</c>).</summary>
    private string? columnIDName = null;

    /// <summary>Restore statement (Java <c>sqlC</c>).</summary>
    private StringBuilder? sqlC = null;

    /// <summary>Uninstall statement (Java <c>sqlD</c>).</summary>
    private StringBuilder? sqlD = null;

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
                //	Java: empty statement
            }
            else if (string.Equals(name, "Processing", StringComparison.Ordinal))
            {
                //	Java stores the value in m_Processing, which it never reads; see the omitted members above.
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        m_AD_Package_Imp_ID = GetRecord_ID();
    } // prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (translated text).</returns>
    protected override string? DoIt()
    {
        sqlB = new StringBuilder("UPDATE AD_Package_Imp "
                                 + "SET PK_Status = 'Uninstalling' "
                                 + "WHERE AD_Package_Imp_ID = " + m_AD_Package_Imp_ID);
        var no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: Get_TrxName());

        log.Info("Starting Package Reversal");
        // select all records that are new or have been updated by package install
        sql = new StringBuilder("SELECT * " + "FROM AD_Package_Imp_Detail "
                                + "WHERE AD_Package_Imp_ID=" + m_AD_Package_Imp_ID
                                + " ORDER BY AD_Package_Imp_Detail_ID DESC");
        log.Info(sql.ToString());
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), trxName: null);
            using var rs = pstmt.ExecuteReader();
            var typeOrdinal = rs.GetOrdinal("Type");
            var detailIdOrdinal = rs.GetOrdinal("AD_Package_Imp_Detail_ID");
            var packageImpIdOrdinal = rs.GetOrdinal("AD_Package_Imp_ID");
            var tableNameOrdinal = rs.GetOrdinal("TableName");
            var originalIdOrdinal = rs.GetOrdinal("AD_Original_ID");
            var actionOrdinal = rs.GetOrdinal("ACTION");

            while (rs.Read())
            {
                if (string.Equals(rs.GetString(typeOrdinal), "file", StringComparison.Ordinal))
                {
                    sqlB = new StringBuilder("SELECT * "
                                             + "FROM AD_Package_Imp_Backup "
                                             + "WHERE AD_Package_Imp_Detail_ID="
                                             + Convert.ToInt32(rs.GetValue(detailIdOrdinal),
                                                 CultureInfo.InvariantCulture)
                                             + " AND AD_Package_Imp_ID="
                                             + Convert.ToInt32(rs.GetValue(packageImpIdOrdinal),
                                                 CultureInfo.InvariantCulture));
                    try
                    {
                        using var pstmt2 = DB.PrepareStatement(sqlB.ToString(), trxName: Get_TrxName());
                        using var rs2 = pstmt2.ExecuteReader();
                        var bckDirOrdinal = rs2.GetOrdinal("AD_Package_Imp_Bck_Dir");
                        var orgDirOrdinal = rs2.GetOrdinal("AD_Package_Imp_Org_Dir");
                        var backupIdOrdinal = rs2.GetOrdinal("AD_Package_Imp_Backup_ID");

                        while (rs2.Read())
                        {
                            if (!rs2.IsDBNull(bckDirOrdinal) && !rs2.IsDBNull(orgDirOrdinal))
                            {
                                CopyFile(rs2.GetString(bckDirOrdinal), rs2.GetString(orgDirOrdinal));
                            }

                            // Update uninstall field for column
                            sqlD = new StringBuilder(
                                "UPDATE AD_Package_Imp_Backup"
                                + " SET Uninstall = 'Y'"
                                + " WHERE AD_Package_Imp_Backup_ID = "
                                + Convert.ToInt32(rs2.GetValue(backupIdOrdinal), CultureInfo.InvariantCulture));
                            no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);

                            // Update uninstall field for record
                            sqlD = new StringBuilder(
                                "UPDATE AD_Package_Imp_Detail"
                                + " SET Uninstall = 'Y'"
                                + " WHERE AD_Package_Imp_Detail_ID = "
                                + Convert.ToInt32(rs.GetValue(detailIdOrdinal), CultureInfo.InvariantCulture));
                            no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);
                        }

                        //	Java closes rs2/pstmt2 here; the using declarations dispose both.
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Severe, "doIt", e);
                    }
                    //	Java's finally closes pstmt2; the using declaration does it.
                }
                else
                {
                    var tableName = rs.GetString(tableNameOrdinal);

                    var recordID = Convert.ToInt32(rs.GetValue(originalIdOrdinal), CultureInfo.InvariantCulture);

                    // determine if record is an update to the original
                    // if record is an update then update record with backup settings
                    // else inactivate record
                    if (string.Equals(rs.GetString(actionOrdinal), "Update", StringComparison.Ordinal))
                    {
                        // select all backed up columns for the record
                        sqlB = new StringBuilder("SELECT * "
                                                 + "FROM AD_Package_Imp_Backup "
                                                 + "WHERE AD_Package_Imp_Detail_ID="
                                                 + Convert.ToInt32(rs.GetValue(detailIdOrdinal),
                                                     CultureInfo.InvariantCulture)
                                                 + " AND AD_Package_Imp_ID="
                                                 + Convert.ToInt32(rs.GetValue(packageImpIdOrdinal),
                                                     CultureInfo.InvariantCulture));
                        try
                        {
                            using var pstmt2 = DB.PrepareStatement(sqlB.ToString(), trxName: Get_TrxName());
                            using var rs2 = pstmt2.ExecuteReader();
                            var columnIdOrdinal = rs2.GetOrdinal("AD_Column_ID");
                            var tableIdOrdinal = rs2.GetOrdinal("AD_Table_ID");
                            var backupIdOrdinal = rs2.GetOrdinal("AD_Package_Imp_Backup_ID");
                            var referenceIdOrdinal = rs2.GetOrdinal("AD_Reference_ID");
                            var colValueOrdinal = rs2.GetOrdinal("ColValue");

                            while (rs2.Read())
                            {
                                sql = new StringBuilder(
                                    "SELECT IsKey FROM AD_Column WHERE AD_Column_ID = ?");
                                var isKey = DB.GetSQLValueStringEx(
                                    Get_TrxName(), sql.ToString(),
                                    Convert.ToInt32(rs2.GetValue(columnIdOrdinal), CultureInfo.InvariantCulture));

                                // Get Table value
                                sql = new StringBuilder(
                                    "SELECT TableName FROM AD_Table WHERE AD_Table_ID = ?");
                                tableName = DB.GetSQLValueStringEx(Get_TrxName(),
                                    sql.ToString(),
                                    Convert.ToInt32(rs2.GetValue(tableIdOrdinal), CultureInfo.InvariantCulture));

                                // Get Column Name
                                sql = new StringBuilder(
                                    "SELECT ColumnName FROM AD_Column WHERE AD_Column_ID = ?");
                                var columnName = DB.GetSQLValueStringEx(
                                    Get_TrxName(), sql.ToString(),
                                    Convert.ToInt32(rs2.GetValue(columnIdOrdinal), CultureInfo.InvariantCulture));
                                // log.info(columnName);

                                // Adjust for Column reference table
                                if (string.Equals(tableName, "AD_Ref_Table", StringComparison.Ordinal))
                                {
                                    columnIDName = "AD_Reference_ID";
                                }
                                else if (string.Equals(tableName, "AD_TreeNodeMM", StringComparison.Ordinal))
                                {
                                    columnIDName = "Node_ID";
                                }
                                else
                                {
                                    //	Java concatenates a null table name as "null".
                                    columnIDName = (tableName ?? "null") + "_ID";
                                }

                                // Update columns for record
                                // TODO make process more efficient!
                                if (string.Equals(isKey, "Y", StringComparison.Ordinal)
                                    || columnName!.StartsWith("Created", StringComparison.Ordinal))
                                {
                                    //	ignore is a Key Column or if it references a Created(By) Column
                                }
                                // Update "Updated" field with current date
                                else if (string.Equals(columnName, "Updated", StringComparison.Ordinal))
                                {
                                    // Format Date
                                    sqlC = new StringBuilder("UPDATE "
                                                             + tableName + " SET " + columnName
                                                             + " = SYSDATE WHERE "
                                                             + columnIDName + " = " + recordID);

                                    no = DB.ExecuteUpdate(sqlC.ToString(), parameters: null, trxName: null);
                                    // Update uninstall field
                                    sqlD = new StringBuilder(
                                        "UPDATE AD_Package_Imp_Backup"
                                        + " SET Uninstall = 'Y'"
                                        + " WHERE AD_Package_Imp_Backup_ID = "
                                        + Convert.ToInt32(rs2.GetValue(backupIdOrdinal), CultureInfo.InvariantCulture));
                                    no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);
                                }
                                // Update "UpdatedBy" field with current user
                                else if (string.Equals(columnName, "UpdatedBy", StringComparison.Ordinal))
                                {
                                    sqlC = new StringBuilder("UPDATE "
                                                             + tableName + " SET " + columnName
                                                             + " = '"
                                                             + Env.GetAD_User_ID(Env.GetCtx())
                                                             + "' WHERE " + columnIDName + " = "
                                                             + recordID);
                                    no = DB.ExecuteUpdate(sqlC.ToString(), parameters: null, trxName: null);

                                    sqlD = new StringBuilder(
                                        "UPDATE AD_Package_Imp_Backup"
                                        + " SET Uninstall = 'Y'"
                                        + " WHERE AD_Package_Imp_Backup_ID = "
                                        + Convert.ToInt32(rs2.GetValue(backupIdOrdinal), CultureInfo.InvariantCulture));
                                    no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);
                                }
                                // Update all other fields with backup information
                                else
                                {
                                    var v_AD_Reference_ID = Convert.ToInt32(rs2.GetValue(referenceIdOrdinal),
                                        CultureInfo.InvariantCulture);
                                    // Update columns that are Strings adjusting for single quotes
                                    if (v_AD_Reference_ID == 10
                                        || v_AD_Reference_ID == 14
                                        || v_AD_Reference_ID == 34
                                        || v_AD_Reference_ID == 17
                                        // Carlos Ruiz globalqss, special treatment for EntityType
                                        // it's a Table reference but must be treated as String
                                        || (v_AD_Reference_ID == 18
                                            && string.Equals(columnName, "EntityType",
                                                StringComparison.OrdinalIgnoreCase)))
                                    {
                                        //	Java dereferences getObject("ColValue"); a NULL column fails there too.
                                        var colValue = rs2.GetValue(colValueOrdinal).ToString()!;
                                        if (colValue == "null")
                                        {
                                            //	Ignore null values (Java leaves sqlC untouched, which the statement
                                            //	below then executes - the behaviour is preserved).
                                        }
                                        else
                                        {
                                            sqlC = new StringBuilder("UPDATE "
                                                                     + tableName
                                                                     + " SET "
                                                                     + columnName
                                                                     + " = "
                                                                     + "'"
                                                                     + colValue.Replace("'", "''") + "'"
                                                                     + " WHERE " + columnIDName
                                                                     + " = " + recordID);
                                        }
                                    }
                                    // Update true/false columns
                                    else if (v_AD_Reference_ID == 20 || v_AD_Reference_ID == 28)
                                    {
                                        sqlC = new StringBuilder("UPDATE "
                                                                 + tableName
                                                                 + " SET "
                                                                 + columnName
                                                                 + " = "
                                                                 + (rs2.GetValue(colValueOrdinal).ToString()! == "true"
                                                                     ? "'Y'"
                                                                     : "'N'") + " WHERE "
                                                                 + columnIDName + " = "
                                                                 + recordID);
                                    }
                                    // Update columns that are Strings adjusting for single quotes
                                    else if (v_AD_Reference_ID == 13
                                             || v_AD_Reference_ID == 18
                                             || v_AD_Reference_ID == 19
                                             || v_AD_Reference_ID == 21
                                             || v_AD_Reference_ID == 25
                                             || v_AD_Reference_ID == 27
                                             || v_AD_Reference_ID == 30
                                             || v_AD_Reference_ID == 31
                                             || v_AD_Reference_ID == 35)
                                    {
                                        sqlC = new StringBuilder("UPDATE "
                                                                 + tableName
                                                                 + " SET "
                                                                 + columnName
                                                                 + " = "
                                                                 + rs2.GetValue(colValueOrdinal).ToString()!
                                                                     .Replace("'", "''")
                                                                 + " WHERE " + columnIDName
                                                                 + " = " + recordID);
                                    }
                                    // Update columns that are numbers
                                    else if (v_AD_Reference_ID == 11
                                             || v_AD_Reference_ID == 12
                                             || v_AD_Reference_ID == 22
                                             || v_AD_Reference_ID == 29)
                                    {
                                        sqlC = new StringBuilder("UPDATE "
                                                                 + tableName
                                                                 + " SET "
                                                                 + columnName
                                                                 + " = "
                                                                 + rs2.GetValue(colValueOrdinal).ToString()!
                                                                     .Replace("'", "''")
                                                                 + " WHERE " + columnIDName
                                                                 + " = " + recordID);
                                    }
                                    // Update columns that are dates
                                    else if (v_AD_Reference_ID == 15 || v_AD_Reference_ID == 16)
                                    {
                                        // TODO Develop portable code to update date columns - ignore
                                    }
                                    else
                                    {
                                        // 23-Binary, 24-Radio, 26-RowID, 32-Image not supported - ignore
                                    }

                                    // execute update (Java would throw for a null sqlC: no statement was built yet)
                                    no = DB.ExecuteUpdate(sqlC!.ToString(), parameters: null, trxName: null);

                                    // Update uninstall field for column
                                    sqlD = new StringBuilder(
                                        "UPDATE AD_Package_Imp_Backup"
                                        + " SET Uninstall = 'Y'"
                                        + " WHERE AD_Package_Imp_Backup_ID = "
                                        + Convert.ToInt32(rs2.GetValue(backupIdOrdinal), CultureInfo.InvariantCulture));
                                    no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);

                                    // Update uninstall field for record
                                    sqlD = new StringBuilder(
                                        "UPDATE AD_Package_Imp_Detail"
                                        + " SET Uninstall = 'Y'"
                                        + " WHERE AD_Package_Imp_Detail_ID = "
                                        + Convert.ToInt32(rs.GetValue(detailIdOrdinal), CultureInfo.InvariantCulture));
                                    no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);
                                }
                            }

                            //	Java closes rs2/pstmt2 here; the using declarations dispose both.
                        }
                        catch (Exception e)
                        {
                            log.Log(LogLevel.Severe, "doIt", e);
                        }
                        //	Java's finally closes pstmt2; the using declaration does it.
                    } // ********* Update Loop
                    // Inactivate new records
                    else if (string.Equals(rs.GetString(actionOrdinal), "New", StringComparison.Ordinal))
                    {
                        if (string.Equals(tableName, "AD_Ref_Table", StringComparison.Ordinal))
                        {
                            columnIDName = "AD_Reference_ID";
                        }
                        else if (string.Equals(tableName, "AD_TreeNodeMM", StringComparison.Ordinal))
                        {
                            columnIDName = "Node_ID";
                        }
                        else
                        {
                            columnIDName = (tableName ?? "null") + "_ID";
                        }

                        sqlC = new StringBuilder("UPDATE " + tableName
                                                 + " SET IsActive = 'N'" + " WHERE "
                                                 + columnIDName + " = " + recordID);

                        // execute update
                        no = DB.ExecuteUpdate(sqlC.ToString(), parameters: null, trxName: null);

                        // Update uninstall field for record
                        sqlD = new StringBuilder("UPDATE AD_Package_Imp_Detail"
                                                 + " SET Uninstall = 'Y'"
                                                 + " WHERE AD_Package_Imp_Detail_ID = "
                                                 + Convert.ToInt32(rs.GetValue(detailIdOrdinal),
                                                     CultureInfo.InvariantCulture));
                        no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: null);
                    }
                }
            }

            //	Java closes rs/pstmt here; the using declarations dispose both.
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "doIt", e);
        }
        //	Java's finally closes pstmt; the using declaration does it.

        // Update uninstall field for package
        sqlD = new StringBuilder("UPDATE AD_Package_Imp"
                                 + " SET Uninstall = 'Y'" + " WHERE AD_Package_Imp_ID = "
                                 + m_AD_Package_Imp_ID);
        no = DB.ExecuteUpdate(sqlD.ToString(), parameters: null, trxName: Get_TrxName());

        sqlB = new StringBuilder("UPDATE AD_Package_Imp "
                                 + " SET PK_Status = 'Uninstalled'"
                                 + " WHERE AD_Package_Imp_ID = " + m_AD_Package_Imp_ID);
        no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: Get_TrxName());

        log.Info("Package Reversal Completed");

        return "";
    } // doIt

    /// <summary>
    /// Open input file for processing.
    /// </summary>
    /// <param name="filePath">File with path.</param>
    /// <returns>The opened stream, or <see langword="null"/> when the file cannot be found.</returns>
    public FileStream? OpenInputfile(string filePath)
    {
        FileStream? fileTarget = null;

        try
        {
            fileTarget = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("Can't find file ");

            return null;
        }

        return fileTarget;
    }

    /// <summary>
    /// Open output file for processing.
    /// </summary>
    /// <param name="filePath">File with path.</param>
    /// <returns>The opened stream, or <see langword="null"/> when the file cannot be created.</returns>
    public FileStream? OpenOutputfile(string filePath)
    {
        FileStream? fileTarget = null;

        try
        {
            fileTarget = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("Can't find file ");

            return null;
        }

        return fileTarget;
    }

    /// <summary>
    /// Copy file.
    /// </summary>
    /// <param name="sourceFile">Source file with path.</param>
    /// <param name="targetFile">Target file with path.</param>
    /// <returns><c>0</c> when the copy succeeded, <c>-1</c> otherwise (Java's <c>success</c>).</returns>
    public int CopyFile(string sourceFile, string targetFile)
    {
        var target = OpenOutputfile(targetFile);
        var source = OpenInputfile(sourceFile);

        var byteCount = 0;
        var success = 0;
        try
        {
            //	Java dereferences the possibly-null streams; a null stream fails the same way inside the catch.
            while (true)
            {
                var data = source!.ReadByte();
                if (data < 0)
                {
                    break;
                }

                target!.WriteByte((byte)data);
                byteCount++;
            }

            //	Java closes the streams through the same references; a null stream fails the same way inside the catch.
            source!.Dispose();
            target!.Dispose();

            Console.WriteLine("Successfully copied " + byteCount + " bytes.");
        }
        catch (Exception e)
        {
            Console.WriteLine("Error occurred while copying.  " + byteCount
                              + " bytes copied.");
            Console.WriteLine(e.ToString());

            success = -1;
        }
        finally
        {
            //	Java leaks the streams on failure; the port releases them here.
            source?.Dispose();
            target?.Dispose();
        }

        return success;
    }

} // PackRoll
