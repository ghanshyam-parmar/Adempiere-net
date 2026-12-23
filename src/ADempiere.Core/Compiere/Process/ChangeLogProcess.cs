using System.Globalization;
using System.Text;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process Change Logs.
/// Port of <c>org.compiere.process.ChangeLogProcess</c> (412 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>
/// (<c>append</c> → <see cref="StringBuilder.Append(string?)"/>); <c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>PreparedStatement</c> → the ported <see cref="SqlStatement"/> returned by
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/> (<c>next()</c> → <c>Read()</c>);
/// <c>Timestamp</c> → <see cref="DateTime"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>DB.close(rs, pstmt)</c> → the <c>using</c> declarations that dispose both.</para>
/// <para>Substitutions and gaps (nothing was invented; the generated <c>X_*</c> classes supply the data):</para>
/// <list type="bullet">
/// <item><c>MChangeLog.EVENTCHANGELOG_Insert</c> is not emitted by the port's domain generator, so the Java value
/// (<c>"I"</c>, from <c>X_AD_ChangeLog.EVENTCHANGELOG_Insert</c>) is declared as a private constant here.</item>
/// <item>The C# generated <c>X_AD_ChangeLog.Record_ID</c> is a <see cref="string"/> (the column's display type maps to a
/// text value in this dictionary), while Java's <c>getRecord_ID()</c> returns <see cref="int"/>. Every read goes through
/// <see cref="GetRecordId"/>, which resolves the integer value of the same column.</item>
/// <item><c>java.sql.Timestamp.valueOf(String)</c> → <see cref="DateTime.Parse(string, IFormatProvider)"/> with the
/// invariant culture; the accepted layout is the JDBC/Java one (<c>yyyy-MM-dd HH:mm:ss[.f]</c>). Java declares
/// <c>IllegalArgumentException</c>; the port propagates the parse exception.</item>
/// <item><c>DB.TO_DATE(Timestamp)</c> → <see cref="DB.To_Date(DateTime)"/> (day-only, which is what Java's one-argument
/// overload does). <c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>.</item>
/// <item><c>DB.executeUpdate(sql, trxName)</c> → <see cref="DB.ExecuteUpdate"/> with an explicit
/// <c>parameters: null</c> (the port's overload omits Java's unused <c>ignoreError</c> argument).</item>
/// <item><c>AdempiereUserError</c>/<c>AdempiereSystemError</c> are not ported as separate types; the project convention
/// uses the base <see cref="Adempiere.Exceptions.AdempiereException"/> (not needed by this class).</item>
/// </list>
/// </remarks>
public class ChangeLogProcess : SvrProcess
{
    /// <summary>Java's <c>X_AD_ChangeLog.EVENTCHANGELOG_Insert</c> (AD_Reference_ID 53238).</summary>
    private const string EVENTCHANGELOG_Insert = "I";

    /// <summary>The Change Log (when applied directly).</summary>
    private int p_AD_ChangeLog_ID;

    /// <summary>UnDo - Check New Value.</summary>
    private bool? p_CheckNewValue;

    /// <summary>ReDo - Check Old Value.</summary>
    private bool? p_CheckOldValue;

    /// <summary>Set Customization.</summary>
    private bool p_SetCustomization;

    /// <summary>The Update Set Command.</summary>
    private StringBuilder? m_sqlUpdate;

    /// <summary>The Where Clause.</summary>
    private StringBuilder? m_sqlUpdateWhere;

    /// <summary>Is it an insert command.</summary>
    private bool m_isInsert;

    /// <summary>The Insert Command.</summary>
    private StringBuilder? m_sqlInsert;

    /// <summary>The Insert Value clause.</summary>
    private StringBuilder? m_sqlInsertValue;

    /// <summary>The Table.</summary>
    private MTable? m_table;

    /// <summary>The Column.</summary>
    private MColumn? m_column;

    /// <summary>Old Record ID.</summary>
    private int m_oldRecord_ID;

    /// <summary>Key Column Name.</summary>
    private string? m_keyColumn;

    /// <summary>Number of Columns.</summary>
    private int m_numberColumns;

    /// <summary>Array of Columns.</summary>
    private List<string?> m_columns = [];

    /// <summary>Number of Errors.</summary>
    private int m_errors;

    /// <summary>Number of Failures.</summary>
    private int m_checkFailed;

    /// <summary>Number of Successes.</summary>
    private int m_ok;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("CheckNewValue".Equals(name))
            {
                p_CheckNewValue = "Y".Equals(para[i].GetParameter());
            }
            else if ("CheckOldValue".Equals(name))
            {
                p_CheckOldValue = "Y".Equals(para[i].GetParameter());
            }
            else if ("SetCustomization".Equals(name))
            {
                p_SetCustomization = "Y".Equals(para[i].GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_AD_ChangeLog_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        if (p_SetCustomization)
        {
            return SetCustomization();
        }

        log.Info("AD_ChangeLog_ID=" + p_AD_ChangeLog_ID
                 + ", CheckOldValue=" + p_CheckOldValue + ", CheckNewValue=" + p_CheckNewValue);

        //	Single Change or All Customizations
        var sql = "SELECT * FROM AD_ChangeLog WHERE AD_ChangeLog_ID=? "
                  + "ORDER BY AD_Table_ID, Record_ID, AD_Column_ID";
        if (p_AD_ChangeLog_ID == 0)
        {
            sql = "SELECT * FROM AD_ChangeLog WHERE IsCustomization='Y' AND IsActive='Y' "
                  + "ORDER BY AD_Table_ID, AD_ChangeLog_ID, Record_ID, AD_Column_ID";
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                p_AD_ChangeLog_ID != 0 ? new object?[] { p_AD_ChangeLog_ID } : null, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                CreateStatement(new MChangeLog(GetCtx(), rs, Get_TrxName()), Get_TrxName());
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
        //	Java's finally calls DB.close(rs, pstmt); the using declarations dispose both.

        //	final call
        ExecuteStatement();

        return "@OK@: " + m_ok + " - @Errors@: " + m_errors + " - @Failed@: " + m_checkFailed;
    }   //	doIt

    /// <summary>Create Statement.</summary>
    /// <param name="cLog">Change log.</param>
    /// <param name="trxName">Transaction.</param>
    private void CreateStatement(MChangeLog cLog, string? trxName)
    {
        //	New Table
        if (m_table is not null)
        {
            if (cLog.AD_Table_ID != m_table.GetTable_ID())
            {
                ExecuteStatement();
                m_table = null;
            }
        }

        if (m_table is null)
        {
            m_table = new MTable(GetCtx(), cLog.AD_Table_ID, trxName);
        }

        //	New Record
        if (m_sqlUpdate is not null && GetRecordId(cLog) != m_oldRecord_ID)
        {
            ExecuteStatement();
        }

        //	Column Info
        m_column = new MColumn(GetCtx(), cLog.AD_Column_ID, Get_TrxName());
        var columnName = m_column.GetColumnName();
        //	Same Column twice
        if (m_columns.Contains(columnName))
        {
            ExecuteStatement();
        }

        m_columns.Add(columnName);

        //	Create new Statement
        if (m_sqlUpdate is null)
        {
            var tableName = m_table.GetTableName();
            m_keyColumn = tableName + "_ID";
            if (string.Equals(tableName, "AD_Ref_Table", StringComparison.Ordinal))
            {
                m_keyColumn = "AD_Reference_ID";
            }

            //
            m_sqlUpdate = new StringBuilder("UPDATE ")
                .Append(tableName)
                .Append(" SET ");
            //	Single Key Only
            m_sqlUpdateWhere = new StringBuilder(" WHERE ")
                .Append(m_keyColumn).Append("=").Append(GetRecordId(cLog));
            m_oldRecord_ID = GetRecordId(cLog);

            //	Insert - new value is null and UnDo only
            //	m_isInsert = cLog.isNewNull() && p_CheckNewValue != null;
            m_isInsert = EVENTCHANGELOG_Insert.Equals(cLog.EventChangeLog);
            if (m_isInsert)
            {
                m_sqlInsert = new StringBuilder("INSERT INTO ")
                    .Append(tableName).Append("(")
                    .Append(m_keyColumn);
                m_sqlInsertValue = new StringBuilder(") VALUES (")
                    .Append(GetRecordId(cLog));
                if (!string.Equals(m_keyColumn, columnName, StringComparison.Ordinal))
                {
                    m_sqlInsert.Append(",").Append(columnName);
                    m_sqlInsertValue.Append(",").Append(GetSQLValue(cLog.OldValue));
                }
            }

            m_numberColumns = 1;
        }
        //	Just new Column
        else
        {
            m_sqlUpdate.Append(", ");
            //	Insert
            if (m_isInsert)
            {
                m_isInsert = cLog.IsNewNull();
            }

            if (m_isInsert && !string.Equals(m_keyColumn, columnName, StringComparison.Ordinal))
            {
                m_sqlInsert!.Append(",").Append(columnName);
                m_sqlInsertValue!.Append(",").Append(GetSQLValue(cLog.OldValue));
            }

            m_numberColumns++;
        }

        //	Update Set clause -- columnName=value
        m_sqlUpdate!.Append(columnName)
            .Append("=");
        //	UnDo a <- (b)
        if (p_CheckNewValue is not null)
        {
            m_sqlUpdate.Append(GetSQLValue(cLog.OldValue));
            if (p_CheckNewValue == true)
            {
                m_sqlUpdateWhere!.Append(" AND ").Append(columnName);
                var newValue = GetSQLValue(cLog.NewValue);
                if (newValue is null || "NULL".Equals(newValue))
                {
                    m_sqlUpdateWhere.Append(" IS NULL");
                }
                else
                {
                    m_sqlUpdateWhere.Append("=").Append(newValue);
                }
            }
        }
        //	ReDo (a) -> b
        else if (p_CheckOldValue is not null)
        {
            m_sqlUpdate.Append(GetSQLValue(cLog.NewValue));
            if (p_CheckOldValue == true)
            {
                var newValue = GetSQLValue(cLog.OldValue);
                m_sqlUpdateWhere!.Append(" AND ").Append(columnName);
                if (newValue is null || "NULL".Equals(newValue))
                {
                    m_sqlUpdateWhere.Append(" IS NULL");
                }
                else
                {
                    m_sqlUpdateWhere.Append("=").Append(newValue);
                }
            }
        }
    }   //	createStatement

    /// <summary>Java's <c>AD_ChangeLog.getRecord_ID()</c> (int) over the port's text-valued generated column.</summary>
    /// <param name="changeLog">Change log row.</param>
    /// <returns>The record id, or 0.</returns>
    private static int GetRecordId(MChangeLog changeLog)
        => changeLog.Get_ValueAsInt(changeLog.GetColumnIndex(MChangeLog.COLUMNNAME_Record_ID));

    /// <summary>Get SQL Value.</summary>
    /// <param name="value">String value.</param>
    /// <returns>SQL compliant value.</returns>
    private string? GetSQLValue(string? value)
    {
        if (value is null || value.Length == 0 || "NULL".Equals(value))
        {
            return "NULL";
        }

        //	Data Types
        var column = m_column!;
        if (DisplayType.IsNumeric(column.GetAD_Reference_ID())
            || DisplayType.IsID(column.GetAD_Reference_ID()))
        {
            return value;
        }

        if (DisplayType.YesNo == column.GetAD_Reference_ID())
        {
            if ("true".Equals(value))
            {
                return "'Y'";
            }

            return "'N'";
        }

        if (DisplayType.IsDate(column.GetAD_Reference_ID()))
        {
            return DB.To_Date(DateTime.Parse(value, CultureInfo.InvariantCulture));
        }

        //	String, etc.
        return DB.To_String(value);
    }   //	getSQLValue

    /// <summary>Execute Statement.</summary>
    /// <returns>true if OK.</returns>
    private bool ExecuteStatement()
    {
        if (m_sqlUpdate is null)
        {
            return false;
        }

        var no = 0;

        //	Insert SQL
        if (m_isInsert && m_numberColumns > 2)
        {
            m_sqlInsert!.Append(m_sqlInsertValue).Append(")");
            log.Info(m_sqlInsert.ToString());
            //
            no = DB.ExecuteUpdate(m_sqlInsert.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                //	log.warning("Insert failed - " + m_sqlInsert);
                m_errors++;
            }
            else if (no == 0)
            {
                log.Warning("Insert failed - " + m_sqlInsert);
                m_checkFailed++;
            }
            else
            {
                m_ok++;
            }
        }
        else	//	Update SQL
        {
            m_sqlUpdate.Append(m_sqlUpdateWhere);
            log.Info(m_sqlUpdate.ToString());
            //
            no = DB.ExecuteUpdate(m_sqlUpdate.ToString(), parameters: null, trxName: Get_TrxName());
            if (no == -1)
            {
                //	log.warning("Failed - " + m_sqlUpdate);
                m_errors++;
            }
            else if (no == 0)
            {
                log.Warning("Failed - " + m_sqlUpdate);
                m_checkFailed++;
            }
            else
            {
                m_ok++;
            }
        }

        //	Reset
        m_sqlUpdate = null;
        m_sqlUpdateWhere = null;
        m_sqlInsert = null;
        m_sqlInsertValue = null;
        m_columns = [];
        return no > 0;
    }   //	executeStatement

    /// <summary>Set Customization Flag.</summary>
    /// <returns>Summary.</returns>
    private string SetCustomization()
    {
        log.Info("");
        var sql = "UPDATE AD_ChangeLog SET IsCustomization='N' WHERE IsCustomization='Y'";
        var resetNo = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());

        var updateNo = 0;
        //	Get Tables
        sql = "SELECT * FROM AD_Table t "
              //	Table with EntityType
              + "WHERE EXISTS (SELECT * FROM AD_Column c "
              + "WHERE t.AD_Table_ID=c.AD_Table_ID AND c.ColumnName='EntityType')"
              //	Changed Tables
              + " AND EXISTS (SELECT * FROM AD_ChangeLog l "
              + "WHERE t.AD_Table_ID=l.AD_Table_ID)";
        StringBuilder? update = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters: null, trxName: Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var table = new MTable(GetCtx(), rs, Get_TrxName());

                var tableName = table.GetTableName();
                var columnName = tableName + "_ID";
                if (string.Equals(tableName, "AD_Ref_Table", StringComparison.Ordinal))
                {
                    columnName = "AD_Reference_ID";
                }

                update = new StringBuilder("UPDATE AD_ChangeLog SET IsCustomization='Y' "
                                           + "WHERE AD_Table_ID=").Append(table.GetTable_ID());
                update.Append(" AND Record_ID IN (SELECT ")
                    .Append(columnName)
                    .Append(" FROM ").Append(tableName)
                    .Append(" WHERE EntityType IN ('D','C'))");
                var no = DB.ExecuteUpdate(update.ToString(), parameters: null, trxName: Get_TrxName());
                log.Config(table.GetTableName() + " = " + no);
                updateNo += no;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql + " --- " + update, e);
        }
        //	Java's finally calls DB.close(rs, pstmt); the using declarations dispose both.

        return "@Reset@: " + resetNo + " - @Updated@: " + updateNo;
    }   //	setCustomization
}   //	ChangeLogProcess
