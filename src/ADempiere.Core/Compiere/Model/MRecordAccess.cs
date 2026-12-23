using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Record-level access for a role.
/// Port of <c>org.compiere.model.MRecordAccess</c>.
/// </summary>
public class MRecordAccess : X_AD_Record_Access
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRecordAccess));

    private string? m_keyColumnName;
    private string? m_tableName;

    /// <summary>Creates an empty record access (multi-key table).</summary>
    public MRecordAccess(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates a record access from the current reader row.</summary>
    public MRecordAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a record access for a role/table/record.</summary>
    public MRecordAccess(IDictionary<string, object?> ctx, int adRoleId, int adTableId, int recordId, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_Role_ID", adRoleId);
        Set_ValueNoCheck("AD_Table_ID", adTableId);
        Set_ValueNoCheck("Record_ID", recordId);
        IsExclude = "Y";
        IsReadOnly = "N";
        IsDependentEntities = "N";
    }

    /// <summary>The key column name of the table.</summary>
    public string? GetKeyColumnName()
    {
        if (m_keyColumnName is not null)
        {
            return m_keyColumnName;
        }

        const string Sql = "SELECT ColumnName FROM AD_Column WHERE AD_Table_ID=? AND IsKey='Y' AND IsActive='Y'";

        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { AD_Table_ID });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString(0);
                if (m_keyColumnName is null)
                {
                    m_keyColumnName = name;
                }
                else
                {
                    Log.Log(LogLevel.Severe, "More than one key = " + name);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        if (m_keyColumnName is null)
        {
            Log.Log(LogLevel.Severe, "Record Access requires Table with one key column");
        }

        return m_keyColumnName;
    }

    /// <summary>The synonym of the key column, or <see langword="null"/>.</summary>
    public string? GetSynonym()
        => GetKeyColumnName() switch
        {
            "AD_User_ID" => "SalesRep_ID",
            "C_ElementValue_ID" => "Account_ID",
            _ => null
        };

    /// <summary>Whether the key column has a synonym (Java's inverted check).</summary>
    public bool IsSynonym() => GetSynonym() is null;

    /// <summary>Whether the record is read/write (not excluded and not read-only).</summary>
    public bool IsReadWrite() => IsExclude != "Y" && IsReadOnly != "Y";

    /// <summary>The key column name, considering the synonym of the inquired tables.</summary>
    public string? GetKeyColumnName(AccessSqlParser.TableInfo[] tableInfo)
    {
        var columnSyn = GetSynonym();
        if (columnSyn is null)
        {
            return m_keyColumnName;
        }

        // We have a synonym - ignore it if the base table is inquired.
        foreach (var info in tableInfo)
        {
            if (m_keyColumnName == "AD_User_ID" && info.GetTableName() == "AD_User")
            {
                return m_keyColumnName;
            }

            if (m_keyColumnName == "AD_ElementValue_ID" && info.GetTableName() == "AD_ElementValue")
            {
                return m_keyColumnName;
            }
        }

        return columnSyn;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MRecordAccess[AD_Role_ID=" + AD_Role_ID
           + ",AD_Table_ID=" + AD_Table_ID
           + ",Record_ID=" + Record_ID
           + ",Active=" + (IsActive == "Y")
           + ",Exclude=" + (IsExclude == "Y")
           + ",ReadOnly=" + (IsReadOnly == "Y")
           + ",Dependent=" + (IsDependentEntities == "Y")
           + "]";

    /// <summary>The extended representation.</summary>
    public string ToStringX(IDictionary<string, object?> ctx)
    {
        var include = Msg.GetMsg(ctx, "Include");
        var exclude = Msg.GetMsg(ctx, "Exclude");
        var sb = new StringBuilder();
        sb.Append(Msg.Translate(ctx, "AD_Table_ID"))
            .Append('=').Append(GetTableName(ctx)).Append(", ")
            .Append(Msg.Translate(ctx, "Record_ID"))
            .Append('=').Append(Record_ID)
            .Append(" - ").Append(Msg.Translate(ctx, "IsDependentEntities"))
            .Append('=').Append(IsDependentEntities == "Y")
            .Append(" (").Append(Msg.Translate(ctx, "IsReadOnly"))
            .Append('=').Append(IsReadOnly == "Y")
            .Append(") - ").Append(IsExclude == "Y" ? exclude : include);
        return sb.ToString();
    }

    /// <summary>The table name (translated when possible).</summary>
    public string? GetTableName(IDictionary<string, object?> ctx)
    {
        if (m_tableName is null)
        {
            var sql = "SELECT TableName FROM AD_Table WHERE AD_Table_ID=?";
            try
            {
                m_tableName = DB.GetSQLValueStringEx(null, sql, AD_Table_ID);
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, sql, ex);
            }

            // Get clear text.
            var realName = Msg.Translate(ctx, m_tableName + "_ID");
            if (realName != m_tableName + "_ID")
            {
                m_tableName = realName;
            }
        }

        return m_tableName;
    }
}
