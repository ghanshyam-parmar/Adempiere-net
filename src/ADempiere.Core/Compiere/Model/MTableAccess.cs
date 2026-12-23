using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Table access rule for a role.
/// Port of <c>org.compiere.model.MTableAccess</c>.
/// </summary>
/// <remarks>
/// The access-type-rule constants are declared here because the generator does not emit reference-list constants for
/// <c>AD_Table_Access.AccessTypeRule</c>; the values match Java's <c>X_AD_Table_Access</c>.
/// </remarks>
public class MTableAccess : X_AD_Table_Access
{
    /// <summary>Accessing rule.</summary>
    public const string ACCESSTYPERULE_Accessing = "A";

    /// <summary>Reporting rule.</summary>
    public const string ACCESSTYPERULE_Reporting = "R";

    /// <summary>Exporting rule.</summary>
    public const string ACCESSTYPERULE_Exporting = "E";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTableAccess));

    private string? m_tableName;

    /// <summary>Creates an empty rule (multi-key table).</summary>
    public MTableAccess(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates a rule from the current reader row.</summary>
    public MTableAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MTableAccess[");
        sb.Append("AD_Role_ID=").Append(AD_Role_ID)
            .Append(",AD_Table_ID=").Append(AD_Table_ID)
            .Append(",Exclude=").Append(IsExclude == "Y")
            .Append(",Type=").Append(AccessTypeRule);

        if (AccessTypeRule == ACCESSTYPERULE_Accessing)
        {
            sb.Append("-ReadOnly=").Append(IsReadOnly == "Y");
        }
        else if (AccessTypeRule == ACCESSTYPERULE_Exporting)
        {
            sb.Append("-CanExport=").Append(IsCanExport == "Y");
        }
        else if (AccessTypeRule == ACCESSTYPERULE_Reporting)
        {
            sb.Append("-CanReport=").Append(IsCanReport == "Y");
        }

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
            .Append('=').Append(GetTableName(ctx));

        if (AccessTypeRule == ACCESSTYPERULE_Accessing)
        {
            sb.Append(" - ").Append(Msg.Translate(ctx, "IsReadOnly")).Append('=').Append(IsReadOnly == "Y");
        }
        else if (AccessTypeRule == ACCESSTYPERULE_Exporting)
        {
            sb.Append(" - ").Append(Msg.Translate(ctx, "IsCanExport")).Append('=').Append(IsCanExport == "Y");
        }
        else if (AccessTypeRule == ACCESSTYPERULE_Reporting)
        {
            sb.Append(" - ").Append(Msg.Translate(ctx, "IsCanReport")).Append('=').Append(IsCanReport == "Y");
        }

        sb.Append(" - ").Append(IsExclude == "Y" ? exclude : include);
        return sb.ToString();
    }

    /// <summary>The table name (translated when possible).</summary>
    public string? GetTableName(IDictionary<string, object?> ctx)
    {
        if (m_tableName is null)
        {
            const string Sql = "SELECT TableName FROM AD_Table WHERE AD_Table_ID=?";
            try
            {
                m_tableName = DB.GetSQLValueStringEx(Get_TrxName(), Sql, AD_Table_ID);
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "getTableName", ex);
            }

            // Get the clear text.
            var realName = Msg.Translate(ctx, m_tableName + "_ID");
            if (realName != m_tableName + "_ID")
            {
                m_tableName = realName;
            }
        }

        return m_tableName;
    }
}
