using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Print Format Utilities.
/// - Add Missing Columns for all Print Format.
/// Port of <c>org.compiere.print.PrintFormatUtil</c>.
/// </summary>
/// <remarks>
/// Substitutions: <c>Properties ctx</c> → <see cref="IDictionary{TKey, TValue}"/> of string/object;
/// <c>PreparedStatement</c> → the provider-neutral statement returned by <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}, string?, int)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>. Java's <c>finally { DB.close(rs, pstmt); }</c> is the two <c>using</c> declarations.
/// Java's <c>main(String[])</c> (a developer harness that calls <c>Adempiere.startupEnvironment</c>) is omitted.
/// <para><see cref="MPrintFormatItem.CreateFromColumn"/> answers <see langword="null"/> when the item could not be
/// saved, where Java answers the (unsaved) object; the check <c>pfi.get_ID() != 0</c> is kept as
/// <c>pfi is not null &amp;&amp; pfi.GetID() != 0</c>.</para>
/// <para>Reader note: Java opens the <c>AD_PrintFormat</c> row reader and constructs each <see cref="MPrintFormat"/>
/// (whose constructor loads its items) inside the loop. The ordering is kept verbatim from Java, but ADO.NET providers
/// do not support two active readers on one connection, so this nested load only works when no transaction name is
/// supplied (each <see cref="DB.PrepareStatement"/> then opens its own connection); the deprecated parameterless call
/// passes <see langword="null"/>.</para>
/// </remarks>
public class PrintFormatUtil
{
    /// <summary>
    /// Print Format Utility.
    /// </summary>
    /// <param name="ctx">context.</param>
    public PrintFormatUtil(IDictionary<string, object?> ctx)
    {
        // Java initializes the field with CLogger.getCLogger(getClass()); a field initializer cannot use this.GetType(),
        // so the same value is produced here.
        log = CLogger.GetCLogger(GetType());
        m_ctx = ctx;
    }   //	PrintFormatUtil

    /// <summary>Logger.</summary>
    private readonly CLogger log;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>
    /// Add Missing Columns for all Print Format.
    /// </summary>
    [Obsolete("use AddMissingColumns(string?)")]
    public void AddMissingColumns()
    {
        AddMissingColumns((string?)null);
    }

    /// <summary>
    /// Add Missing Columns for all Print Format.
    /// </summary>
    /// <param name="trxName">transaction.</param>
    public void AddMissingColumns(string? trxName)
    {
        var total = 0;
        const string sql = "SELECT * FROM AD_PrintFormat pf "
                           + "ORDER BY Name";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                total += AddMissingColumns(new MPrintFormat(m_ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Info("Total = " + total);
    }   //	addMissingColumns

    /// <summary>
    /// Add Missing Columns for Print Format.
    /// </summary>
    /// <param name="pf">print format.</param>
    /// <returns>no of columns created.</returns>
    public int AddMissingColumns(MPrintFormat pf)
    {
        log.Config(pf.ToString());
        const string sql = "SELECT c.AD_Column_ID, c.ColumnName "
                           + "FROM AD_Column c "
                           + "WHERE NOT EXISTS "
                           + "(SELECT * "
                           + "FROM AD_PrintFormatItem pfi"
                           + " INNER JOIN AD_PrintFormat pf ON (pfi.AD_PrintFormat_ID=pf.AD_PrintFormat_ID) "
                           + "WHERE pf.AD_Table_ID=c.AD_Table_ID"
                           + " AND pfi.AD_Column_ID=c.AD_Column_ID"
                           + " AND pfi.AD_PrintFormat_ID=?)"	//	1
                           + " AND c.AD_Table_ID=? "			//	2
                           + "ORDER BY c.AD_Column_ID";
        var counter = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [pf.AD_PrintFormat_ID, pf.AD_Table_ID], pf.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var adColumnId = rs.GetInt32(0);
                var columnName = rs.GetString(1);
                var pfi = MPrintFormatItem.CreateFromColumn(pf, adColumnId, 0);
                if (pfi is not null && pfi.GetID() != 0)
                {
                    counter++;
                    log.Fine("#" + counter + " - added " + columnName);
                }
                else
                {
                    log.Warning("Not added: " + columnName);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        if (counter == 0)
        {
            //	Java also concatenates the SQL and the format/table ids here, inside a block comment.
            log.Fine("None");
        }
        else
        {
            log.Fine("Added=" + counter);
        }

        return counter;
    }   //	addMissingColumns
}   //	PrintFormatUtils
