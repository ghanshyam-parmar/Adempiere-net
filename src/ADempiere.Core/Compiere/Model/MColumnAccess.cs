using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Column access rule for a role.
/// Port of <c>org.compiere.model.MColumnAccess</c>.
/// </summary>
public class MColumnAccess : X_AD_Column_Access
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MColumnAccess));

    private string? m_tableName;
    private string? m_columnName;

    /// <summary>Creates an empty rule (multi-key table).</summary>
    public MColumnAccess(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates a rule from the current reader row.</summary>
    public MColumnAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MColumnAccess[");
        sb.Append("AD_Role_ID=").Append(AD_Role_ID)
            .Append(",AD_Table_ID=").Append(AD_Table_ID)
            .Append(",AD_Column_ID=").Append(AD_Column_ID)
            .Append(",Exclude=").Append(IsExclude == "Y");
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>The extended (translated) representation.</summary>
    public string ToStringX(IDictionary<string, object?> ctx)
    {
        var include = Msg.GetMsg(ctx, "Include");
        var exclude = Msg.GetMsg(ctx, "Exclude");
        var sb = new System.Text.StringBuilder();
        sb.Append(Msg.Translate(ctx, "AD_Table_ID"))
            .Append('=').Append(GetTableName(ctx)).Append(", ")
            .Append(Msg.Translate(ctx, "AD_Column_ID"))
            .Append('=').Append(GetColumnName(ctx))
            .Append(" (").Append(Msg.Translate(ctx, "IsReadOnly")).Append('=').Append(IsReadOnly == "Y")
            .Append(") - ").Append(IsExclude == "Y" ? exclude : include);
        return sb.ToString();
    }

    /// <summary>The table name of the rule (translated when possible).</summary>
    public string? GetTableName(IDictionary<string, object?> ctx)
    {
        if (m_tableName is null)
        {
            GetColumnName(ctx);
        }

        return m_tableName;
    }

    /// <summary>The column name of the rule (translated when possible).</summary>
    public string? GetColumnName(IDictionary<string, object?> ctx)
    {
        if (m_columnName is null)
        {
            const string Sql = "SELECT t.TableName,c.ColumnName, t.AD_Table_ID "
                               + "FROM AD_Table t INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID) "
                               + "WHERE AD_Column_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(Sql, new object?[] { AD_Column_ID }, Get_TrxName());
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    m_tableName = reader.GetString(0);
                    m_columnName = reader.GetString(1);
                    if (reader.GetInt32(2) != AD_Table_ID)
                    {
                        Log.Log(LogLevel.Severe,
                            "AD_Table_ID inconsistent - Access=" + AD_Table_ID + " - Table=" + reader.GetInt32(2));
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, Sql, ex);
            }

            // Get the clear text.
            var realName = Msg.Translate(ctx, m_tableName + "_ID");
            if (realName != m_tableName + "_ID")
            {
                m_tableName = realName;
            }

            m_columnName = Msg.Translate(ctx, m_columnName);
        }

        return m_columnName;
    }
}
