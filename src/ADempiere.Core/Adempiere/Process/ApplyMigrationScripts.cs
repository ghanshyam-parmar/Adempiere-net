using System.Data.Common;
using System.Text;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Apply migration scripts (<c>AD_MigrationScript</c> rows flagged <c>IsApply='Y'</c> and <c>Status='IP'</c>).
/// Port of <c>org.adempiere.process.ApplyMigrationScripts</c> (180 Java lines); Java package
/// <c>org.adempiere.process</c> → C# namespace <c>Adempiere.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para>Line-for-line port: the same <c>doIt()</c> (migration-script query, per-row script read, status update,
/// <c>ER</c> abort, <c>return null</c>), the same empty <c>prepare()</c>, and the same public
/// <c>executeScript()</c> line parser (comment skip, statement terminator, block-comment state, per-statement connection
/// commit/rollback and <c>fail-fast</c> return).</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>Statement</c> → the port's
/// <see cref="SqlStatement"/> (wrapping a <see cref="DbCommand"/>) and <see cref="DbDataReader"/>:
/// <c>prepareStatement</c> → <see cref="DB.PrepareStatement(string, string?)"/>,
/// <c>executeQuery</c> → <see cref="SqlStatement.ExecuteReader"/>,
/// <c>executeUpdate</c> → <see cref="SqlStatement.ExecuteUpdate"/>,
/// <c>rs.next</c> → <see cref="DbDataReader.Read"/>, <c>rs.getBytes(2)</c> → the <see cref="DbDataReader"/> indexer cast
/// to <see cref="byte"/>[], <c>rs.getInt(1)</c>/<c>rs.getString(3)</c> → <see cref="DbDataReader.GetInt32(int)"/>/
/// <see cref="DbDataReader.GetString(int)"/>, and <c>close()</c> → <see cref="IDisposable.Dispose"/>/
/// <see cref="DbDataReader.Close"/>.</item>
/// <item><c>java.sql.SQLException</c> → <see cref="DbException"/> (the provider exception the ported statement layer
/// throws); <c>e.printStackTrace()</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/> at
/// <see cref="LogLevel.Severe"/>, which is how the port records stack traces elsewhere.</item>
/// <item>Java's <c>pstmt.setString(1, "CO"|"ER")</c>/<c>pstmt.setInt(2, seqID)</c> parameter binding does not exist on
/// <see cref="SqlStatement"/> (it binds at prepare time), so the values are passed to
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with the same
/// <c>"CO"</c>/<c>"ER"</c> strings and the same <c>ad_migrationscript_id</c>. Java reuses and overwrites the
/// <c>pstmt</c> variable; the port keeps the outer reader statement and prepares the update as its own statement.</item>
/// <item><b>Cannot return from a C# <c>finally</c> block</b> (Java can): where Java does <c>pstmt.close(); return null;</c>
/// inside <c>finally</c>, the port sets the <c>abort</c> flag in the <c>finally</c> and performs the identical
/// <c>return null</c> immediately after the <c>finally</c>; in <c>executeScript()</c> the same pattern is used with the
/// <c>if (!execOk) return false;</c> check moved directly after the <c>finally</c>. Nothing else about the control flow
/// changes.</item>
/// <item><c>Connection conn = DB.getConnectionRW(); conn.setAutoCommit(false)</c> → <see cref="DB.GetConnectionID"/>
/// (a non-auto-commit <see cref="TransactionConnection"/>): the ported <see cref="DB.GetConnectionRW"/> is always
/// auto-commit and <see cref="TransactionConnection.AutoCommit"/> is fixed at creation, so the dedicated non-auto-commit
/// factory is the faithful equivalent. <c>conn.createStatement()</c>+<c>stmt.execute(sql)</c> →
/// <see cref="TransactionConnection.CreateCommand(string)"/>+<see cref="DbCommand.ExecuteNonQuery"/> (the port's command
/// takes its text at creation); <c>conn.commit()</c>/<c>conn.rollback()</c>/<c>conn.close()</c> →
/// <see cref="TransactionConnection.Commit"/>/<see cref="TransactionConnection.Rollback"/>/
/// <see cref="TransactionConnection.Close"/>; <c>conn.setAutoCommit(true)</c> has no counterpart (the flag is fixed) and
/// is dropped before the close, which discards nothing after the explicit commit/rollback.</item>
/// <item><c>BufferedReader(new StringReader(sql))</c> → <see cref="StringReader"/> (it already has
/// <see cref="TextReader.ReadLine"/>); <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>sqlBuf.setLength(0)</c> → <see cref="StringBuilder.Clear"/>; <c>line.substring(0, line.length() - 1)</c> →
/// the range expression <c>line[..^1]</c>; <c>startsWith/endsWith</c> → the <see cref="StringComparison.Ordinal"/>
/// overloads; <c>System.out.print(".")</c> → <see cref="Console.Write(string?)"/>.</item>
/// <item><c>new String(scriptArray)</c> (Java platform default charset) → <see cref="Encoding.UTF8"/>.GetString, the
/// charset the rest of the port uses for migration-script text.</item>
/// <item>The Java <c>private static CLogger log</c> field is not redeclared: it would hide the ported
/// <see cref="SvrProcess"/>'s <c>log</c> (same convention as the already-ported
/// <c>SynchronizeAllTablesAndColumns</c>), which is initialised with this subclass's type by the base constructor.</item>
/// </list>
/// </remarks>
public class ApplyMigrationScripts : SvrProcess
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        // TODO Auto-generated method stub
        log.Info("Applying migrations scripts");
        string sql =
            "select ad_migrationscript_id, script, name from ad_migrationscript where isApply = 'Y' and status = 'IP' order by name, created";
        var pstmt = DB.PrepareStatement(sql, Get_TrxName());
        var rs = pstmt.ExecuteReader();
        var abort = false;
        while (rs.Read())
        {
            var scriptArray = (byte[])rs[1];
            var seqID = rs.GetInt32(0);
            var execOk = true;
            try
            {
                var tmpSql = new StringBuilder();
                tmpSql = new StringBuilder(Encoding.UTF8.GetString(scriptArray));

                if (tmpSql.Length > 0)
                {
                    log.Info("Executing script " + rs.GetString(2));
                    execOk = ExecuteScript(tmpSql.ToString(), rs.GetString(2));
                }
            }
            catch (DbException e)
            {
                execOk = false;
                log.Log(LogLevel.Severe, e.Message, e); // Java: e.printStackTrace()
                log.SaveError("Error", "Script: " + rs.GetString(2) + " - " + e.Message);
                log.Severe(e.Message);
            }
            finally
            {
                sql = "UPDATE ad_migrationscript SET status = ? , isApply = 'N' WHERE ad_migrationscript_id = ? ";
                // Java binds setString(1, "CO"|"ER") / setInt(2, seqID) after preparing; the port binds at prepare time.
                using var updatePstmt = DB.PrepareStatement(sql, [execOk ? "CO" : "ER", seqID], Get_TrxName());
                try
                {
                    updatePstmt.ExecuteUpdate();
                    if (!execOk)
                    {
                        // Java: pstmt.close(); return null; - a C# finally block cannot return, so the same abort is
                        // acted on directly after this finally block.
                        abort = true;
                    }
                }
                catch (DbException e)
                {
                    log.Log(LogLevel.Severe, e.Message, e); // Java: e.printStackTrace()
                    log.SaveError("Error", "Script: " + rs.GetString(2) + " - " + e.Message);
                    log.Severe(e.Message);
                }
            }

            if (abort)
            {
                return null;
            }
        }

        rs.Close();
        pstmt.Dispose();
        return null;
    }

    /// <inheritdoc />
    protected override void Prepare()
    {
        // TODO Auto-generated method stub
    }

    /// <summary>
    /// Executes one migration script, statement by statement.
    /// </summary>
    /// <param name="sql">Script text.</param>
    /// <param name="fileName">Script name (for error messages).</param>
    /// <returns><see langword="true"/> when every statement ran, <see langword="false"/> on the first failure.</returns>
    public bool ExecuteScript(string sql, string fileName)
    {
        var reader = new StringReader(sql);
        var sqlBuf = new StringBuilder();
        string? line;
        var statementReady = false;
        var execOk = true;
        var longComment = false;
        try
        {
            while ((line = reader.ReadLine()) is not null)
            {
                // different continuation for oracle and postgres
                line = line.Trim();
                //Check if it's a comment
                if (line.StartsWith("--", StringComparison.Ordinal) || line.Length == 0)
                {
                    continue;
                }
                else if (line.EndsWith(";", StringComparison.Ordinal) && !longComment)
                {
                    sqlBuf.Append(' ');
                    sqlBuf.Append(line[..^1]);
                    statementReady = true;
                }
                else if (line.StartsWith("/*", StringComparison.Ordinal))
                {
                    longComment = true;
                }
                else if (line.EndsWith("*/", StringComparison.Ordinal))
                {
                    longComment = false;
                }
                else
                {
                    if (longComment)
                    {
                        continue;
                    }

                    sqlBuf.Append(' ');
                    sqlBuf.Append(line);
                    statementReady = false;
                }

                if (statementReady)
                {
                    if (sqlBuf.Length == 0)
                    {
                        continue;
                    }

                    // Java: Connection conn = DB.getConnectionRW(); conn.setAutoCommit(false);
                    // The port's GetConnectionRW() is always auto-commit, so the non-auto-commit factory is used.
                    var conn = DB.GetConnectionID();
                    DbCommand? stmt = null;
                    try
                    {
                        stmt = conn.CreateCommand(sqlBuf.ToString());
                        stmt.ExecuteNonQuery();
                        Console.Write(".");
                    }
                    catch (DbException e)
                    {
                        log.Log(LogLevel.Severe, e.Message, e); // Java: e.printStackTrace()
                        execOk = false;
                        log.SaveError("Error", "Script: " + fileName + " - " + e.Message
                            + ". The line that caused the error is the following ==> " + sqlBuf);
                        log.Severe(e.Message);
                    }
                    finally
                    {
                        stmt?.Dispose();
                        if (execOk)
                        {
                            conn.Commit();
                        }
                        else
                        {
                            conn.Rollback();
                        }

                        // Java: conn.setAutoCommit(true) - the ported TransactionConnection keeps its creation-time flag.
                        conn.Close();
                    }

                    if (!execOk)
                    {
                        return false;
                    }

                    sqlBuf.Clear();
                }
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, e.Message, e); // Java: e.printStackTrace()
        }
        catch (IOException e)
        {
            // TODO Auto-generated catch block
            log.Log(LogLevel.Severe, e.Message, e); // Java: e.printStackTrace()
        }

        return true;
    }
}
